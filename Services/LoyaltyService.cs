using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Services;

public record LoyaltyDash(int Members, int ActivePoints, int LifetimeIssued,
    List<(string Rank, string Color, int Count)> ByRank);

public interface ILoyaltyService
{
    Task<List<Member>> MembersAsync(string? q, int? rankId);
    Task<Member?> GetAsync(int id);
    Task<Member?> GetByPhoneAsync(string phone);
    Task<int> CreateAsync(Member m);
    Task<PointTransaction> EarnAsync(int memberId, int points, PointTxType type, string? note, string? refNo);
    Task<PointTransaction> EarnFromPurchaseAsync(int memberId, decimal amount, string? refNo);
    Task<(bool ok, string msg)> RedeemAsync(int memberId, int rewardId);
    Task<List<RankTier>> RanksAsync();
    Task<List<Reward>> RewardsAsync(bool activeOnly = true);
    Task<LoyaltyDash> DashboardAsync();
}

public class LoyaltyService(AppDbContext db) : ILoyaltyService
{
    public const int VndPerPoint = 1000;   // 1 điểm / 1.000đ

    public async Task<List<Member>> MembersAsync(string? q, int? rankId)
    {
        var query = db.Members.AsNoTracking().Include(m => m.RankTier).AsQueryable();
        if (rankId.HasValue) query = query.Where(m => m.RankTierId == rankId.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var escaped = q.Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
            var pat = $"%{escaped}%";
            if (db.Database.IsNpgsql())
            {
                query = query.Where(m =>
                    EF.Functions.ILike(m.Name, pat, "\\") ||
                    EF.Functions.ILike(m.Code, pat, "\\") ||
                    (m.Phone != null && EF.Functions.ILike(m.Phone, pat, "\\")));
            }
            else
            {
                query = query.Where(m =>
                    EF.Functions.Like(m.Name, pat, "\\") ||
                    EF.Functions.Like(m.Code, pat, "\\") ||
                    (m.Phone != null && EF.Functions.Like(m.Phone, pat, "\\")));
            }
        }
        var list = await query.AsNoTracking().ToListAsync();
        return list.OrderByDescending(m => m.LifetimePoints).ToList();
    }

    public Task<Member?> GetAsync(int id) =>
        db.Members.Include(m => m.RankTier).Include(m => m.Transactions).FirstOrDefaultAsync(m => m.Id == id);

    public Task<Member?> GetByPhoneAsync(string phone) =>
        db.Members.Include(m => m.RankTier).FirstOrDefaultAsync(m => m.Phone == phone);

    public async Task<int> CreateAsync(Member m)
    {
        var count = await db.Members.AsNoTracking().CountAsync();
        m.Code = $"HV{DateTime.Now:yy}{count + 1:D5}";
        m.RankTierId = (await LowestRankAsync()).Id;
        db.Members.Add(m);
        await db.SaveChangesAsync();
        return m.Id;
    }

    public async Task<PointTransaction> EarnAsync(int memberId, int points, PointTxType type, string? note, string? refNo)
    {
        // FirstOrDefault (không Find) để áp query filter tenant — chặn tích điểm chéo tổ chức.
        var m = await db.Members.FirstOrDefaultAsync(x => x.Id == memberId) ?? throw new KeyNotFoundException();
        m.Points += points;
        if (m.Points < 0) m.Points = 0;                  // không cho điểm khả dụng âm (vd Adjust trừ quá số dư)
        if (points > 0) m.LifetimePoints += points;     // chỉ điểm dương mới tính xếp hạng
        await RecomputeRankAsync(m);
        var tx = new PointTransaction { MemberId = memberId, Type = type, Points = points, BalanceAfter = m.Points, Note = note, RefNo = refNo };
        db.PointTransactions.Add(tx);
        await db.SaveChangesAsync();
        return tx;
    }

    public Task<PointTransaction> EarnFromPurchaseAsync(int memberId, decimal amount, string? refNo)
    {
        var pts = (int)(amount / VndPerPoint);
        return EarnAsync(memberId, pts, PointTxType.Earn, $"Tích điểm mua hàng {amount:N0}đ", refNo);
    }

    public async Task<(bool ok, string msg)> RedeemAsync(int memberId, int rewardId)
    {
        if (!db.Database.IsRelational())
        {
            var mFallback = await db.Members.FirstOrDefaultAsync(x => x.Id == memberId) ?? throw new KeyNotFoundException();
            var rFallback = await db.Rewards.FirstOrDefaultAsync(x => x.Id == rewardId);
            if (rFallback == null || !rFallback.IsActive) return (false, "Quà không khả dụng.");
            if (rFallback.Stock <= 0) return (false, "Quà đã hết.");
            if (mFallback.Points < rFallback.PointCost) return (false, $"Không đủ điểm (cần {rFallback.PointCost}, có {mFallback.Points}).");

            mFallback.Points -= rFallback.PointCost;
            rFallback.Stock--;
            db.PointTransactions.Add(new PointTransaction { MemberId = memberId, Type = PointTxType.Redeem, Points = -rFallback.PointCost, BalanceAfter = mFallback.Points, Note = $"Đổi: {rFallback.Name}" });
            await db.SaveChangesAsync();
            return (true, $"Đã đổi \"{rFallback.Name}\" (-{rFallback.PointCost} điểm).");
        }

        if (!await db.Members.AsNoTracking().AnyAsync(x => x.Id == memberId))
            throw new KeyNotFoundException();

        await using var tx = db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync()
            : null;

        var r = await db.Rewards.AsNoTracking().FirstOrDefaultAsync(x => x.Id == rewardId);
        if (r == null || !r.IsActive) return (false, "Quà không khả dụng.");
        if (r.Stock <= 0) return (false, "Quà đã hết.");

        // Trừ điểm có điều kiện (Points >= cost) ngay trên DB trong transaction để chống TOCTOU double-spend
        var mUpdated = await db.Members
            .Where(x => x.Id == memberId && x.Points >= r.PointCost)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Points, x => x.Points - r.PointCost));
        if (mUpdated == 0)
        {
            var curPoints = await db.Members.AsNoTracking().Where(x => x.Id == memberId).Select(x => x.Points).FirstAsync();
            return (false, $"Không đủ điểm (cần {r.PointCost}, có {curPoints}).");
        }

        // Trừ tồn kho quà có điều kiện (Stock > 0) trong cùng transaction
        var rUpdated = await db.Rewards
            .Where(x => x.Id == rewardId && x.IsActive && x.Stock > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Stock, x => x.Stock - 1));
        if (rUpdated == 0)
            return (false, "Quà đã hết.");

        var newBalance = await db.Members.AsNoTracking().Where(x => x.Id == memberId).Select(x => x.Points).FirstAsync();

        // Đồng bộ lại các entity đang được track trong ChangeTracker (nếu có) tránh đọc giá trị cũ sau ExecuteUpdateAsync
        var trackedMember = db.ChangeTracker.Entries<Member>().FirstOrDefault(e => e.Entity.Id == memberId);
        if (trackedMember != null) await trackedMember.ReloadAsync();
        var trackedReward = db.ChangeTracker.Entries<Reward>().FirstOrDefault(e => e.Entity.Id == rewardId);
        if (trackedReward != null) await trackedReward.ReloadAsync();

        db.PointTransactions.Add(new PointTransaction
        {
            MemberId = memberId,
            Type = PointTxType.Redeem,
            Points = -r.PointCost,
            BalanceAfter = newBalance,
            Note = $"Đổi: {r.Name}"
        });
        await db.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();

        return (true, $"Đã đổi \"{r.Name}\" (-{r.PointCost} điểm).");
    }

    public Task<List<RankTier>> RanksAsync() => db.RankTiers.AsNoTracking().OrderBy(t => t.SortOrder).ToListAsync();
    public Task<List<Reward>> RewardsAsync(bool activeOnly = true) =>
        (activeOnly ? db.Rewards.AsNoTracking().Where(r => r.IsActive) : db.Rewards.AsNoTracking()).OrderBy(r => r.PointCost).ToListAsync();

    public async Task<LoyaltyDash> DashboardAsync()
    {
        var members = await db.Members.AsNoTracking().Include(m => m.RankTier).ToListAsync();
        var byRank = members.GroupBy(m => m.RankTier!)
            .OrderBy(g => g.Key.SortOrder)
            .Select(g => (g.Key.Name, g.Key.ColorHex, g.Count())).ToList();
        return new LoyaltyDash(members.Count, members.Sum(m => m.Points), members.Sum(m => m.LifetimePoints), byRank);
    }

    private async Task<RankTier> LowestRankAsync() =>
        (await db.RankTiers.OrderBy(t => t.SortOrder).FirstAsync());

    private async Task RecomputeRankAsync(Member m)
    {
        var tiers = await db.RankTiers.AsNoTracking().OrderBy(t => t.SortOrder).ToListAsync();
        var newTier = tiers.Last(t => m.LifetimePoints >= t.MinLifetimePoints);
        m.RankTierId = newTier.Id;
    }
}
