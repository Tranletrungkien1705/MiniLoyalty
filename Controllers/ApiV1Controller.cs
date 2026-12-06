using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

/// <summary>
/// API JSON cho SPA React. DTO phẳng. Dashboard cache Redis 20s theo tenant (X-Cache).
/// Khách hàng thân thiết: hội viên + hạng thẻ (tự xếp theo điểm trọn đời), tích/đổi điểm, quà. API POST /api/earn (MiniDMS gọi) giữ nguyên.
/// </summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1Controller(ILoyaltyService svc, ICache cache, ITenantContext tenant, AppDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var key = $"loy:dash:{tenant.OrgId}";
        var hit = await cache.GetAsync<DashDto>(key);
        if (hit != null) { Response.Headers["X-Cache"] = "HIT"; return Ok(hit); }
        var d = await svc.DashboardAsync();
        var dto = new DashDto(d.Members, d.ActivePoints, d.LifetimeIssued,
            d.ByRank.Select(x => new RankCountDto(x.Rank, x.Color, x.Count)).ToList());
        await cache.SetAsync(key, dto, TimeSpan.FromSeconds(20));
        Response.Headers["X-Cache"] = "MISS";
        return Ok(dto);
    }

    [HttpGet("ranks")]
    public async Task<IActionResult> Ranks()
        => Ok((await svc.RanksAsync()).Select(r => new { r.Id, r.Name, r.MinLifetimePoints, r.DiscountPercent, r.ColorHex }));

    [HttpGet("members")]
    public async Task<IActionResult> Members([FromQuery] string? q, [FromQuery] int? rankId)
        => Ok((await svc.MembersAsync(q, rankId)).Select(m => new
        {
            m.Id, m.Code, m.Name, m.Phone, m.Email, m.Points, m.LifetimePoints,
            rank = m.RankTier?.Name, rankColor = m.RankTier?.ColorHex, discount = m.RankTier?.DiscountPercent, m.JoinedAt
        }));

    [HttpGet("members/{id:int}")]
    public async Task<IActionResult> Member(int id)
    {
        var m = await svc.GetAsync(id);
        if (m == null) return NotFound(new { error = "Không tìm thấy hội viên." });
        return Ok(new
        {
            m.Id, m.Code, m.Name, m.Phone, m.Email, m.Dob, m.Points, m.LifetimePoints,
            rank = m.RankTier?.Name, rankColor = m.RankTier?.ColorHex, discount = m.RankTier?.DiscountPercent, m.JoinedAt,
            transactions = m.Transactions.OrderByDescending(t => t.Id).Take(50).Select(t => new { type = t.Type.ToString(), t.Points, t.BalanceAfter, t.Note, t.RefNo, t.CreatedAt })
        });
    }

    [HttpPost("members")]
    public async Task<IActionResult> Create([FromBody] MemberReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return BadRequest(new { error = "Cần tên hội viên." });
        var id = await svc.CreateAsync(new Member { Name = r.Name.Trim(), Phone = r.Phone, Email = r.Email, Dob = r.Dob });
        return Ok(new { id });
    }

    [HttpPost("members/{id:int}/earn")]
    public async Task<IActionResult> Earn(int id, [FromBody] EarnReq r)
    {
        if (r.Amount > 0) { var tx = await svc.EarnFromPurchaseAsync(id, r.Amount, r.RefNo); return Ok(new { points = tx.Points, balance = tx.BalanceAfter }); }
        var t = await svc.EarnAsync(id, r.Points, PointTxType.Adjust, r.Note, r.RefNo);
        return Ok(new { points = t.Points, balance = t.BalanceAfter });
    }

    [HttpPost("members/{id:int}/redeem")]
    public async Task<IActionResult> Redeem(int id, [FromBody] RedeemReq r)
    {
        var (ok, msg) = await svc.RedeemAsync(id, r.RewardId);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    [HttpGet("rewards")]
    public async Task<IActionResult> Rewards()
        => Ok((await svc.RewardsAsync(false)).Select(r => new { r.Id, r.Name, r.PointCost, r.Description, r.Stock, r.IsActive }));

    [HttpPost("auth/login")]
    public async Task<IActionResult> Login([FromBody] LoginReq? req)
    {
        var code = req?.UserCode?.Trim() ?? "";
        var pwd = req?.Password?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(pwd))
            return BadRequest(new { success = false, error = "Vui lòng nhập tài khoản và mật khẩu." });

        var low = code.ToLowerInvariant();
        var user = await db.SysUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => (u.UserCode.ToLower() == low || (u.EMail != null && u.EMail.ToLower() == low)));
        if (user == null)
            return Unauthorized(new { success = false, error = $"Không tìm thấy tài khoản '{code}'." });
        if (user.FlagActive != "1")
            return Unauthorized(new { success = false, error = $"Tài khoản '{code}' đang bị khóa (FlagActive = 0)." });
        if (!string.Equals(user.UserPassword, pwd, StringComparison.Ordinal))
            return Unauthorized(new { success = false, error = "Mật khẩu không chính xác." });

        return Ok(new
        {
            success = true,
            user = new
            {
                user.UserCode,
                user.UserName,
                email = user.EMail,
                user.OrgID,
                user.NetworkID,
                user.DepartmentCode,
                user.Position,
                user.FlagSysAdmin,
                user.FlagDLAdmin,
                user.FlagNNTAdmin,
                dlcpCode = user.mdcpo_DLCPCode,
                dlcpName = user.mdcp_DLCPName
            }
        });
    }

    [HttpGet("auth/users-demo")]
    public async Task<IActionResult> DemoUsers()
    {
        var users = await db.SysUsers.AsNoTracking()
            .Where(u => u.FlagActive == "1")
            .OrderBy(u => u.UserCode)
            .Take(6)
            .Select(u => new { u.UserCode, u.UserName, u.Position, dlcpCode = u.mdcpo_DLCPCode, u.FlagSysAdmin, u.FlagDLAdmin })
            .ToListAsync();
        return Ok(new { success = true, users });
    }

    [HttpGet("loyalty-summary")]
    public async Task<IActionResult> LoyaltySummary()
    {
        var crdMembers = await db.CrdMembers.CountAsync();
        var crdMembersApproved = await db.CrdMembers.CountAsync(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve);
        var crdMembersPending = await db.CrdMembers.CountAsync(m => m.RegisStatus == LoyaltyConst.RegisStatus.Pending || m.RegisStatus == LoyaltyConst.RegisStatus.Approve1 || m.RegisStatus == LoyaltyConst.RegisStatus.Approve2);
        var crdCards = await db.CrdCards.CountAsync();
        var crdCardsApproved = await db.CrdCards.CountAsync(c => c.CardStatus == LoyaltyConst.CardStatus.Approve);
        var totalPointAvail = await db.CrdCards.Where(c => c.CardStatus == LoyaltyConst.CardStatus.Approve).SumAsync(c => c.PointAvail ?? 0);
        var totalPointRank = await db.CrdCards.Where(c => c.CardStatus == LoyaltyConst.CardStatus.Approve).SumAsync(c => c.PointCardRank ?? 0);
        var promotions = await db.MstPromotionPrograms.CountAsync();
        var voucherPrograms = await db.PrmVoucherNewCars.CountAsync();
        var vouchersActive = await db.CrdMemberVouchers.CountAsync(v => v.FlagActive == "1");
        var roDeals = await db.CrdDealSerRos.CountAsync();
        var cardTxCount = await db.CrdCardTransactions.CountAsync();
        var dealers = await db.MstDealerCps.CountAsync();
        var reqRegs = await db.ReqMemberRegisters.CountAsync();
        var sysUsers = await db.SysUsers.CountAsync();

        var cardTypes = await db.MstCardTypes.AsNoTracking().OrderBy(t => t.Value).ToListAsync();
        var cardGroups = await db.CrdCards.AsNoTracking()
            .GroupBy(c => c.CardTypeUse)
            .Select(g => new { CardType = g.Key, Count = g.Count(), PointAvail = g.Sum(x => x.PointAvail ?? 0) })
            .ToListAsync();
        var byCardType = cardTypes.Select(ct =>
        {
            var g = cardGroups.FirstOrDefault(x => string.Equals(x.CardType, ct.CardType, StringComparison.OrdinalIgnoreCase));
            return new { ct.CardType, ct.CardTypeName, count = g?.Count ?? 0, pointAvail = g?.PointAvail ?? 0 };
        }).ToList();

        var recentTx = await db.CrdCardTransactions.AsNoTracking()
            .OrderByDescending(t => t.AutoId)
            .Take(8)
            .Select(t => new { t.AutoId, t.RefNo, t.MemberNo, t.CardNo, t.CardTypeUse, t.DealPointType, t.PointChTotal, t.AmountChTotal, t.DLCode, t.CreateDTimeUTC })
            .ToListAsync();

        return Ok(new
        {
            success = true,
            crdMembers,
            crdMembersApproved,
            crdMembersPending,
            crdCards,
            crdCardsApproved,
            totalPointAvail,
            totalPointRank,
            promotions,
            voucherPrograms,
            vouchersActive,
            roDeals,
            cardTxCount,
            dealers,
            reqRegs,
            sysUsers,
            byCardType,
            recentTx
        });
    }
}

public record DashDto(int Members, int ActivePoints, int LifetimeIssued, List<RankCountDto> ByRank);
public record RankCountDto(string Rank, string Color, int Count);

public class MemberReq { public string Name { get; set; } = ""; public string? Phone { get; set; } public string? Email { get; set; } public DateTime? Dob { get; set; } }
public class EarnReq { public int Points { get; set; } public decimal Amount { get; set; } public string? Note { get; set; } public string? RefNo { get; set; } }
public class RedeemReq { public int RewardId { get; set; } }
public class LoginReq { public string? UserCode { get; set; } public string? Password { get; set; } }
