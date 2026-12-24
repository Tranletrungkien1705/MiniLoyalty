using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Services;

/// <summary>
/// Phân bổ số lượng thẻ và tổng điểm khả dụng theo từng hạng thẻ (I/N/S/G/P).
/// </summary>
public sealed record CardTypeBreakdownDto(
    string CardType,
    string CardTypeName,
    int Count,
    double PointAvail);

/// <summary>
/// Chuỗi dữ liệu biến động điểm tích lũy và điểm tiêu dùng theo kỳ/nhóm giao dịch cho biểu đồ cột Dashboard.
/// </summary>
public sealed record PointsFlowItemDto(
    string Label,
    double Earned,
    double Redeemed,
    int TxCount);

/// <summary>
/// Giao dịch điểm thẻ gần nhất kèm tên hội viên phục vụ bảng VIP trên Dashboard.
/// </summary>
public sealed record RecentCardTxDto(
    long AutoId,
    string? RefNo,
    string? MemberNo,
    string? MemberName,
    string? CardNo,
    string? CardTypeUse,
    string? DealPointType,
    double? PointChTotal,
    double? AmountChTotal,
    string? DLCode,
    string? CreateDTimeUTC);

/// <summary>
/// DTO tổng hợp điều hành Hyundai Membership Loyalty trả cho SPA React.
/// </summary>
public sealed record LoyaltyExecutiveSummaryDto(
    bool Success,
    int CrdMembers,
    int CrdMembersApproved,
    int CrdMembersPending,
    int CrdCards,
    int CrdCardsApproved,
    double TotalPointAvail,
    double TotalPointRank,
    int Promotions,
    int VoucherPrograms,
    int VouchersActive,
    int RoDeals,
    int CardTxCount,
    int Dealers,
    int ReqRegs,
    int SysUsers,
    IReadOnlyList<CardTypeBreakdownDto> ByCardType,
    IReadOnlyList<PointsFlowItemDto> PointsFlow,
    IReadOnlyList<RecentCardTxDto> RecentTx);

/// <summary>
/// Dịch vụ tổng hợp KPI điều hành và phân tích dòng điểm Loyalty (SOLID SRP/DIP).
/// </summary>
public interface ILoyaltySummaryService
{
    /// <summary>Truy vấn số liệu KPI, phân bổ hạng thẻ, lưu lượng tích/tiêu điểm và giao dịch VIP gần nhất.</summary>
    Task<LoyaltyExecutiveSummaryDto> GetSummaryAsync(CancellationToken ct = default);
}

/// <summary>
/// Cài đặt <see cref="ILoyaltySummaryService"/> truy vấn dữ liệu chuẩn EF Core (tương thích Postgres &amp; SQLite).
/// </summary>
public sealed class LoyaltySummaryService(AppDbContext db) : ILoyaltySummaryService
{
    /// <inheritdoc />
    public async Task<LoyaltyExecutiveSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var crdMembers = await db.CrdMembers.AsNoTracking().CountAsync(ct);
        var crdMembersApproved = await db.CrdMembers.AsNoTracking().CountAsync(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve, ct);
        var crdMembersPending = await db.CrdMembers.AsNoTracking().CountAsync(m =>
            m.RegisStatus == LoyaltyConst.RegisStatus.Pending ||
            m.RegisStatus == LoyaltyConst.RegisStatus.Approve1 ||
            m.RegisStatus == LoyaltyConst.RegisStatus.Approve2, ct);

        var crdCards = await db.CrdCards.AsNoTracking().CountAsync(ct);
        var crdCardsApproved = await db.CrdCards.AsNoTracking().CountAsync(c => c.CardStatus == LoyaltyConst.CardStatus.Approve, ct);
        var totalPointAvail = await db.CrdCards.AsNoTracking()
            .Where(c => c.CardStatus == LoyaltyConst.CardStatus.Approve)
            .SumAsync(c => c.PointAvail ?? 0, ct);
        var totalPointRank = await db.CrdCards.AsNoTracking()
            .Where(c => c.CardStatus == LoyaltyConst.CardStatus.Approve)
            .SumAsync(c => c.PointCardRank ?? 0, ct);

        var promotions = await db.MstPromotionPrograms.AsNoTracking().CountAsync(ct);
        var voucherPrograms = await db.PrmVoucherNewCars.AsNoTracking().CountAsync(ct);
        var vouchersActive = await db.CrdMemberVouchers.AsNoTracking().CountAsync(v => v.FlagActive == "1", ct);
        var roDeals = await db.CrdDealSerRos.AsNoTracking().CountAsync(ct);
        var cardTxCount = await db.CrdCardTransactions.AsNoTracking().CountAsync(ct);
        var dealers = await db.MstDealerCps.AsNoTracking().CountAsync(ct);
        var reqRegs = await db.ReqMemberRegisters.AsNoTracking().CountAsync(ct);
        var sysUsers = await db.SysUsers.AsNoTracking().CountAsync(ct);

        var cardTypes = await db.MstCardTypes.AsNoTracking().OrderBy(t => t.Value).ToListAsync(ct);
        var cardGroups = await db.CrdCards.AsNoTracking()
            .Where(c => c.CardStatus == LoyaltyConst.CardStatus.Approve)
            .GroupBy(c => c.CardTypeUse)
            .Select(g => new { CardType = g.Key, Count = g.Count(), PointAvail = g.Sum(x => x.PointAvail ?? 0) })
            .ToListAsync(ct);

        var byCardType = cardTypes.Select(ctItem =>
        {
            var g = cardGroups.FirstOrDefault(x => string.Equals(x.CardType, ctItem.CardType, StringComparison.OrdinalIgnoreCase));
            return new CardTypeBreakdownDto(ctItem.CardType, ctItem.CardTypeName, g?.Count ?? 0, g?.PointAvail ?? 0);
        }).ToList();

        var txAgg = await db.CrdCardTransactions.AsNoTracking()
            .GroupBy(t => t.DealPointType)
            .Select(g => new
            {
                DealPointType = g.Key,
                Earned = g.Where(t => (t.PointChTotal ?? 0) > 0).Sum(t => t.PointChTotal ?? 0),
                Redeemed = g.Where(t => (t.PointChTotal ?? 0) < 0).Sum(t => -(t.PointChTotal ?? 0)),
                TxCount = g.Count()
            })
            .AsNoTracking().ToListAsync(ct);

        var flowGroups = new (string Code, string Label)[]
        {
            (LoyaltyConst.DealPointType.Sales, "Mua xe"),
            (LoyaltyConst.DealPointType.PointIncrease, "Tích DV"),
            (LoyaltyConst.DealPointType.Consumption, "Dịch vụ RO"),
            (LoyaltyConst.DealPointType.Introduction, "Giới thiệu"),
            (LoyaltyConst.DealPointType.BirthDay, "Sinh nhật"),
            (LoyaltyConst.DealPointType.PointUse, "Tiêu điểm"),
            (LoyaltyConst.DealPointType.PrProgram, "Ưu đãi"),
        };

        var pointsFlow = flowGroups.Select(fg =>
        {
            var matched = txAgg.Where(t => string.Equals(t.DealPointType, fg.Code, StringComparison.OrdinalIgnoreCase)).ToList();
            var earned = matched.Sum(t => t.Earned);
            var redeemed = matched.Sum(t => t.Redeemed);
            var count = matched.Sum(t => t.TxCount);
            return new PointsFlowItemDto(fg.Label, Math.Round(earned, 0), Math.Round(redeemed, 0), count);
        }).ToList();

        var recentRaw = await db.CrdCardTransactions.AsNoTracking()
            .OrderByDescending(t => t.AutoId)
            .Take(10)
            .Select(t => new { t.AutoId, t.RefNo, t.MemberNo, t.CardNo, t.CardTypeUse, t.DealPointType, t.PointChTotal, t.AmountChTotal, t.DLCode, t.CreateDTimeUTC })
            .ToListAsync(ct);

        var memberNos = recentRaw.Select(r => r.MemberNo).Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().ToList();
        var memberNames = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .Select(m => new { m.MemberNo, m.MemberName })
            .ToDictionaryAsync(m => m.MemberNo, m => m.MemberName, ct);

        var recentTx = recentRaw.Select(t => new RecentCardTxDto(
            t.AutoId,
            t.RefNo,
            t.MemberNo,
            t.MemberNo != null && memberNames.TryGetValue(t.MemberNo, out var nm) ? nm : t.MemberNo,
            t.CardNo,
            t.CardTypeUse,
            t.DealPointType,
            t.PointChTotal,
            t.AmountChTotal,
            t.DLCode,
            t.CreateDTimeUTC)).ToList();

        return new LoyaltyExecutiveSummaryDto(
            Success: true,
            CrdMembers: crdMembers,
            CrdMembersApproved: crdMembersApproved,
            CrdMembersPending: crdMembersPending,
            CrdCards: crdCards,
            CrdCardsApproved: crdCardsApproved,
            TotalPointAvail: totalPointAvail,
            TotalPointRank: totalPointRank,
            Promotions: promotions,
            VoucherPrograms: voucherPrograms,
            VouchersActive: vouchersActive,
            RoDeals: roDeals,
            CardTxCount: cardTxCount,
            Dealers: dealers,
            ReqRegs: reqRegs,
            SysUsers: sysUsers,
            ByCardType: byCardType,
            PointsFlow: pointsFlow,
            RecentTx: recentTx);
    }
}
