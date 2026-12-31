using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

/// <summary>New read-only member workspace; legacy routes and write policies remain unchanged.</summary>
[Authorize]
[ApiController]
[Route("api/v1/member360-workspace")]
public sealed class Member360WorkspaceController(AppDbContext db, ITenantContext tenant) : ControllerBase
{
    public const string ScopeHeader = "X-MiniLoyalty-Member360-Scope";

    [HttpGet("context")]
    public async Task<IActionResult> Context(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var scope = await Member360Source.ResolveScopeAsync(HttpContext, tenant, db, ct);
        return scope is null
            ? StatusCode(403, new { error = Member360Source.ScopeUnavailable })
            : Ok(new { scopeHash = scope.Hash, orgCode = scope.OrgCode, mode = "legacy-verified-read" });
    }

    [HttpGet("members/{memberNo}")]
    public async Task<IActionResult> Member(string memberNo, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        if (!Member360Source.IsExactMemberNo(memberNo))
            return BadRequest(new { error = "Cần mã hội viên chính xác." });
        var before = await Member360Source.ResolveScopeAsync(HttpContext, tenant, db, ct);
        if (before is null) return StatusCode(403, new { error = Member360Source.ScopeUnavailable });
        if (!string.Equals(Request.Headers[ScopeHeader].ToString(), before.Hash, StringComparison.Ordinal))
            return Conflict(new { error = Member360Source.ScopeUnavailable });
        var data = await Member360Source.ReadAsync(db, before, memberNo, ct);
        // No data is published if the currently verified actor/legacy org changed
        // while reading. This is not a claim of cross-tab or database-wide atomicity.
        var after = await Member360Source.ResolveScopeAsync(HttpContext, tenant, db, ct);
        if (after is null || !string.Equals(before.Hash, after.Hash, StringComparison.Ordinal))
            return Conflict(new { error = Member360Source.ScopeUnavailable });
        return data is null
            ? NotFound(new { error = "Không xác nhận được mã hội viên trong tổ chức đang chọn." })
            : Ok(data);
    }
}

public sealed record VerifiedMember360Scope(string OrgCode, string Hash);
public sealed record Member360Member(string MemberNo, string MemberName, string? MemberStatus, string? RegisStatus,
    string? CardTypeUse, string? CardTypeInit, string? RegistrationDate, string? DealerCode, string? ModelName,
    double? PointAvail, double? PointTotal, double? PointBlock, double? PointCardRank, string? IsFrozen);
public sealed record Member360Card(string CardNo, string? CardStatus, string? CardTypeUse, string? CardTypeInit,
    string? EffDateStart, string? EffDateEnd, double? PointAvail, double? PointTotal, double? PointBlock);
public sealed record Member360Ledger(long AutoId, string RefNo, string CardNo, string DealPointType, string DealerCode,
    string CreateDTimeUTC, double? PointChTotal, double? AmountChTotal);
public sealed record Member360Voucher(string? VoucherStatus, string? FlagActive,
    string? PointExpireDate, double? PointVCRemain, double? PointActualVCRemain, double? PointVCLimit);
public sealed record Member360Ro(string DealSerRONo, string CardNo, string DealerCode, string? DealSerROStatus,
    string? ApprovalStatus, string CreateDTimeUTC, double? TotalAmountRO, double? PointTotal);
public sealed record Member360Slice<T>(IReadOnlyList<T> Items, bool HasMore, bool Held = false);
public sealed record Member360Snapshot(string ScopeHash, string OrgCode, Member360Member Member,
    Member360Slice<Member360Card> Cards, Member360Slice<Member360Ledger> Ledger,
    Member360Slice<Member360Voucher> Vouchers, Member360Slice<Member360Ro> RepairOrders);

public static partial class Member360Source
{
    public const string ScopeUnavailable = "Chưa xác minh tài khoản và tổ chức của sổ hội viên. Nhờ quản trị viên đối chiếu phạm vi; không mở hồ sơ hoặc thao tác ghi.";
    public const int Limit = 50;

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,49}$", RegexOptions.CultureInvariant)]
    private static partial Regex ExactMemberNo();
    public static bool IsExactMemberNo(string? code) => code is not null && ExactMemberNo().IsMatch(code);

    public static async Task<VerifiedMember360Scope?> ResolveScopeAsync(HttpContext http, ITenantContext tenant,
        AppDbContext db, CancellationToken ct)
    {
        var principal = http.User;
        // Local LoyaltyCookie explicitly obtains tenant from active SysUser.OrgID;
        // no verified mapping exists between MiniSSO organization GUID/name and
        // the legacy ledger's string ownership field. Never infer it.
        if (principal.Identity?.IsAuthenticated != true || principal.Identity.AuthenticationType != "LoyaltyCookie"
            || tenant.OrgId != TenantContext.DefaultOrgId || http.Request.Headers.ContainsKey("X-Api-Key")
            || AccountGate.IsBlocked(principal) || (http.Items.TryGetValue("vc_session_revoked",out var revoked)&&revoked is true)) return null;

        var subs = principal.FindAll("sub").Select(c => c.Value).ToArray();
        var actorIds = principal.FindAll(ClaimTypes.NameIdentifier).Select(c => c.Value).ToArray();
        var orgs = principal.FindAll("tenant").Select(c => c.Value).ToArray();
        if (subs.Length != 1 || actorIds.Length != 1 || orgs.Length != 1 || subs[0] != actorIds[0]) return null;
        var actor = subs[0];
        var legacyOrg = orgs[0];
        if (string.IsNullOrWhiteSpace(actor) || !string.Equals(actor, principal.FindFirstValue(ClaimTypes.NameIdentifier), StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(legacyOrg) || legacyOrg.Length > 50) return null;

        var roles = principal.Claims.Where(c => c.Type is "role" or "roles" or ClaimTypes.Role)
            .SelectMany(c => c.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        // The signed local principal gives Admin for FlagSysAdmin and CRM for
        // FlagSysAdmin/FlagNNTAdmin. Generic fallback CSKH alone does not prove
        // staff authority over other members, so this new scoped read holds.
        var account = await db.SysUsers.AsNoTracking().Where(x => x.UserCode == actor && x.FlagActive == "1")
            .Select(x => new { x.UserCode, x.OrgID, x.FlagSysAdmin, x.FlagNNTAdmin }).SingleOrDefaultAsync(ct);
        if (account is null || !string.Equals(account.UserCode, actor, StringComparison.Ordinal)
            || !string.Equals(account.OrgID, legacyOrg, StringComparison.Ordinal)
            || !(account.FlagSysAdmin == "1" && roles.Contains("Admin")
                 || (account.FlagSysAdmin == "1" || account.FlagNNTAdmin == "1") && roles.Contains("CRM"))) return null;
        // Consistency token for this verified scope, not an authorization credential.
        var material = JsonSerializer.SerializeToUtf8Bytes(new[] { actor, legacyOrg, tenant.OrgId.ToString(),
            account.FlagSysAdmin ?? "", account.FlagNNTAdmin ?? "", string.Join(",", roles.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)) });
        var hash = Convert.ToHexString(SHA256.HashData(material)).ToLowerInvariant();
        return new VerifiedMember360Scope(legacyOrg, hash);
    }

    private static double? Finite(double? value) => value is double d && double.IsFinite(d) ? d : null;
    private static Member360Slice<T> Slice<T>(List<T> rows) => new(rows.Take(Limit).ToArray(), rows.Count > Limit);

    public static async Task<Member360Snapshot?> ReadAsync(AppDbContext db, VerifiedMember360Scope scope, string code,
        CancellationToken ct)
    {
        if (!IsExactMemberNo(code) || string.IsNullOrWhiteSpace(scope.OrgCode)) return null;
        var owner = db.CrdMembers.AsNoTracking().Where(m => m.MemberNo == code && m.OrgID == scope.OrgCode);
        var member = await owner.Select(m => new Member360Member(m.MemberNo, m.MemberName, m.MemberStatus, m.RegisStatus,
            m.CardTypeUse, m.CardTypeInit, m.RegistrationDate, m.DLCodeRegis, m.ModelName,
            m.PointAvail, m.PointTotal, m.PointBlock, m.PointCardRank, m.IsFrozen)).SingleOrDefaultAsync(ct);
        if (member is null || !string.Equals(member.MemberNo, code, StringComparison.Ordinal)) return null;
        member = member with { PointAvail = Finite(member.PointAvail), PointTotal = Finite(member.PointTotal),
            PointBlock = Finite(member.PointBlock), PointCardRank = Finite(member.PointCardRank) };

        // Financial amounts are deliberately withheld in this additive summary; no verified finance entitlement.
        // Card has explicit OrgID. Voucher only has NetworkID and mutable member parent;
        // historical transfer may have changed member owner without preserving org provenance.
        // Until the immutable voucher/ledger owner is proven, never read or expose redeem keys/balances here.
        var cards = await db.CrdCards.AsNoTracking().Where(c => c.MemberNo == code && c.OrgID == scope.OrgCode && owner.Any())
            .OrderByDescending(c => c.CreateDTimeUTC).ThenBy(c => c.CardNo).Take(Limit + 1)
            .Select(c => new Member360Card(c.CardNo, c.CardStatus, c.CardTypeUse, c.CardTypeInit,
                c.EffDateStart, c.EffDateEnd, c.PointAvail, c.PointTotal, c.PointBlock)).ToListAsync(ct);
        var ledger = await db.CrdCardTransactions.AsNoTracking()
            .Where(t => t.MemberNo == code && t.OrgID == scope.OrgCode && owner.Any())
            .OrderByDescending(t => t.CreateDTimeUTC).ThenByDescending(t => t.AutoId).Take(Limit + 1)
            .Select(t => new Member360Ledger(t.AutoId, t.RefNo,
                db.CrdCards.Any(c=>c.CardNo==t.CardNo && c.MemberNo==code && c.OrgID==scope.OrgCode) ? t.CardNo : "", t.DealPointType, t.DLCode,
                t.CreateDTimeUTC, t.PointChTotal, (double?)null)).ToListAsync(ct);
        var vouchers = new Member360Slice<Member360Voucher>(Array.Empty<Member360Voucher>(), false, true);
        var repairOrders = await db.CrdDealSerRos.AsNoTracking()
            .Where(o => o.MemberNo == code && o.OrgID == scope.OrgCode && owner.Any())
            .OrderByDescending(o => o.CreateDTimeUTC).ThenBy(o => o.DealSerRONo).Take(Limit + 1)
            .Select(o => new Member360Ro(o.DealSerRONo,
                db.CrdCards.Any(c=>c.CardNo==o.CardNo && c.MemberNo==code && c.OrgID==scope.OrgCode) ? o.CardNo : "", o.DLCode, o.DealSerROStatus,
                o.ApprovalStatus, o.CreateDTimeUTC, (double?)null, o.PointTotal)).ToListAsync(ct);
        if (!await owner.AnyAsync(ct)) return null;
        return new Member360Snapshot(scope.Hash, scope.OrgCode, member,
            Slice(cards.Select(c => c with { PointAvail = Finite(c.PointAvail), PointTotal = Finite(c.PointTotal), PointBlock = Finite(c.PointBlock) }).ToList()),
            Slice(ledger.Select(t => t with { PointChTotal = Finite(t.PointChTotal), AmountChTotal = Finite(t.AmountChTotal) }).ToList()),
            vouchers,
            Slice(repairOrders.Select(o => o with { TotalAmountRO = Finite(o.TotalAmountRO), PointTotal = Finite(o.PointTotal) }).ToList()));
    }
}
