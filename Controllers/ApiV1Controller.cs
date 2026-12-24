using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

/// <summary>
/// API JSON cho ứng dụng SPA React Hyundai Membership Loyalty.
/// DTO phẳng, cache Dashboard 20s theo tenant (X-Cache), tích hợp dịch vụ tổng hợp KPI và cổng thông tin hệ thống.
/// </summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
[Authorize]
public class ApiV1Controller(
    ILoyaltyService svc,
    ILoyaltySummaryService summarySvc,
    ISystemInfoService systemInfoSvc,
    ICache cache,
    ITenantContext tenant,
    AppDbContext db,
    IDataProtectionProvider? dataProtection = null) : ControllerBase
{
    public const string SessionCookieName = "loyalty_session";
    private const string SessionProtectorPurpose = "MiniLoyalty.AuthSession.v1";

    private IDataProtector GetProtector()
    {
        var provider = dataProtection
            ?? HttpContext?.RequestServices?.GetService<IDataProtectionProvider>()
            ?? DataProtectionProvider.Create("MiniLoyalty");
        return provider.CreateProtector(SessionProtectorPurpose);
    }
    /// <summary>Lấy số liệu tổng quan nhanh của phân hệ Loyalty cơ bản (có cache theo tenant).</summary>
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

    /// <summary>Danh sách hạng thẻ Loyalty cơ bản.</summary>
    [HttpGet("ranks")]
    public async Task<IActionResult> Ranks()
        => Ok((await svc.RanksAsync()).Select(r => new { r.Id, r.Name, r.MinLifetimePoints, r.DiscountPercent, r.ColorHex }));

    /// <summary>Tìm kiếm danh sách hội viên nhanh (/api/v1/members).</summary>
    [HttpGet("members")]
    public async Task<IActionResult> Members([FromQuery] string? q, [FromQuery] int? rankId)
        => Ok((await svc.MembersAsync(q, rankId)).Select(m => new
        {
            m.Id, m.Code, m.Name, m.Phone, m.Email, m.Points, m.LifetimePoints,
            rank = m.RankTier?.Name, rankColor = m.RankTier?.ColorHex, discount = m.RankTier?.DiscountPercent, m.JoinedAt
        }));

    /// <summary>Xem chi tiết hội viên và 50 giao dịch gần nhất.</summary>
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

    /// <summary>Tạo mới hội viên Loyalty nhanh.</summary>
    [HttpPost("members")]
    public async Task<IActionResult> Create([FromBody] MemberReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return BadRequest(new { error = "Cần tên hội viên." });
        var id = await svc.CreateAsync(new Member { Name = r.Name.Trim(), Phone = r.Phone, Email = r.Email, Dob = r.Dob });
        return Ok(new { id });
    }

    /// <summary>Tích điểm từ giá trị mua hàng hoặc điều chỉnh điểm thủ công.</summary>
    [HttpPost("members/{id:int}/earn")]
    public async Task<IActionResult> Earn(int id, [FromBody] EarnReq r)
    {
        if (r.Amount > 0) { var tx = await svc.EarnFromPurchaseAsync(id, r.Amount, r.RefNo); return Ok(new { points = tx.Points, balance = tx.BalanceAfter }); }
        var t = await svc.EarnAsync(id, r.Points, PointTxType.Adjust, r.Note, r.RefNo);
        return Ok(new { points = t.Points, balance = t.BalanceAfter });
    }

    /// <summary>Đổi quà tặng bằng điểm khả dụng.</summary>
    [HttpPost("members/{id:int}/redeem")]
    public async Task<IActionResult> Redeem(int id, [FromBody] RedeemReq r)
    {
        var (ok, msg) = await svc.RedeemAsync(id, r.RewardId);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    /// <summary>Danh sách quà tặng đổi điểm.</summary>
    [HttpGet("rewards")]
    public async Task<IActionResult> Rewards()
        => Ok((await svc.RewardsAsync(false)).Select(r => new { r.Id, r.Name, r.PointCost, r.Description, r.Stock, r.IsActive }));

    /// <summary>Đăng nhập xác thực tài khoản Sys_User cho SPA React (xác thực PasswordHasher + cấp signed cookie).</summary>
    [HttpPost("auth/login")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginReq? req)
    {
        var code = req?.UserCode?.Trim() ?? "";
        var pwd = req?.Password?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(pwd))
            return BadRequest(new { success = false, error = "Vui lòng nhập tài khoản và mật khẩu." });

        var low = code.ToLowerInvariant();
        var user = await db.SysUsers
            .FirstOrDefaultAsync(u => u.UserCode.ToLower() == low || (u.EMail != null && u.EMail.ToLower() == low));
        // Cùng một câu cho mọi trường hợp để không dò được tài khoản nào có thật.
        if (user == null || user.FlagActive != "1" || !PasswordSecurity.Verify(user, pwd, out var needsRehash))
            return Unauthorized(new { success = false, error = "Sai tài khoản hoặc mật khẩu." });

        if (needsRehash)
        {
            user.UserPassword = PasswordSecurity.Hash(user, pwd);
            await db.SaveChangesAsync();
        }

        // Cấp signed session cookie qua IDataProtectionProvider
        if (Response != null)
        {
            var expiresAt = DateTimeOffset.UtcNow.AddHours(8);
            var sessionPayload = JsonSerializer.Serialize(new AuthSessionPayload(
                user.UserCode,
                user.OrgID,
                user.FlagSysAdmin,
                user.FlagDLAdmin,
                expiresAt.ToUnixTimeSeconds()));
            var signedCookie = GetProtector().Protect(sessionPayload);
            Response.Cookies.Append(SessionCookieName, signedCookie, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Secure = Request?.IsHttps ?? false,
                Path = "/",
                Expires = expiresAt
            });
        }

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

    /// <summary>Kiểm tra phiên đăng nhập từ signed session cookie.</summary>
    [HttpGet("auth/me")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public async Task<IActionResult> Me()
    {
        if (Request?.Cookies.TryGetValue(SessionCookieName, out var token) != true || string.IsNullOrWhiteSpace(token))
            return Unauthorized(new { success = false, error = "Chưa đăng nhập." });

        AuthSessionPayload? payload;
        try
        {
            var json = GetProtector().Unprotect(token);
            payload = JsonSerializer.Deserialize<AuthSessionPayload>(json);
        }
        catch
        {
            return Unauthorized(new { success = false, error = "Phiên đăng nhập không hợp lệ." });
        }

        if (payload == null || payload.Exp <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            return Unauthorized(new { success = false, error = "Phiên đăng nhập đã hết hạn." });

        var user = await db.SysUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserCode == payload.UserCode && u.FlagActive == "1");
        if (user == null)
            return Unauthorized(new { success = false, error = "Tài khoản không khả dụng." });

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

    /// <summary>Đăng xuất và xóa signed session cookie.</summary>
    [HttpPost("auth/logout")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public IActionResult Logout()
    {
        Response?.Cookies.Delete(SessionCookieName, new CookieOptions { Path = "/" });
        return Ok(new { success = true });
    }

    private sealed record AuthSessionPayload(string UserCode, string? OrgID, string? FlagSysAdmin, string? FlagDLAdmin, long Exp);

    /// <summary>Danh sách tài khoản mẫu hoạt động phục vụ đăng nhập nhanh.</summary>
    [HttpGet("auth/users-demo")]
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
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

    /// <summary>Tổng hợp KPI điều hành, biểu đồ tích/tiêu điểm, phân bổ hạng thẻ và giao dịch VIP gần nhất.</summary>
    [HttpGet("loyalty-summary")]
    public async Task<IActionResult> LoyaltySummary(CancellationToken ct)
        => Ok(await summarySvc.GetSummaryAsync(ct));

    /// <summary>Thông tin giới thiệu nền tảng Hyundai Membership Loyalty (port 1:1 Home/About.cshtml).</summary>
    [HttpGet("system/about")]
    public async Task<IActionResult> SystemAbout(CancellationToken ct)
        => Ok(await systemInfoSvc.GetAboutAsync(ct));

    /// <summary>Thông tin tổng đài hỗ trợ &amp; danh bạ đại lý 3S (port 1:1 Home/Contact.cshtml).</summary>
    [HttpGet("system/contact")]
    public async Task<IActionResult> SystemContact(CancellationToken ct)
        => Ok(await systemInfoSvc.GetContactAsync(ct));

    /// <summary>Thông tin cổng dịch vụ WebAPI &amp; danh mục tích hợp DMS (port 1:1 Home/Index.cshtml).</summary>
    [HttpGet("system/portal")]
    public async Task<IActionResult> SystemPortal(CancellationToken ct)
        => Ok(await systemInfoSvc.GetPortalAsync(ct));

    /// <summary>Gửi phiếu yêu cầu hỗ trợ vận hành hoặc tích hợp API.</summary>
    [HttpPost("system/contact-inquiry")]
    public async Task<IActionResult> SubmitContactInquiry([FromBody] ContactInquiryReq? req, CancellationToken ct)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Subject))
            return BadRequest(new { success = false, error = "Vui lòng nhập đầy đủ Họ tên, Email và Tiêu đề yêu cầu." });
        return Ok(new { success = true, data = await systemInfoSvc.SubmitInquiryAsync(req, User.Identity?.Name, ct) });
    }

    /// <summary>Phiếu hỗ trợ đã gửi: quản trị xem tất cả, người khác chỉ xem phiếu của mình.</summary>
    [HttpGet("system/contact-inquiries")]
    public async Task<IActionResult> ContactInquiries(CancellationToken ct)
    {
        var me = User.Identity?.Name; var all = User.IsInRole("Admin");
        return Ok(await db.ContactInquiries.AsNoTracking().Where(x => all || (me != null && x.CreatedBy == me)).OrderByDescending(x => x.Id).Take(100)
            .Select(x => new { x.TicketCode, x.FullName, x.Email, x.DealerCode, x.Subject, x.Content, x.CreatedAt }).ToListAsync(ct));
    }
}

/// <summary>DTO thống kê dashboard Loyalty cơ bản.</summary>
public record DashDto(int Members, int ActivePoints, int LifetimeIssued, List<RankCountDto> ByRank);
/// <summary>DTO số lượng hội viên theo từng hạng.</summary>
public record RankCountDto(string Rank, string Color, int Count);

/// <summary>DTO tạo hội viên mới qua API v1.</summary>
public class MemberReq { public string Name { get; set; } = ""; public string? Phone { get; set; } public string? Email { get; set; } public DateTime? Dob { get; set; } }
/// <summary>DTO yêu cầu tích điểm hoặc điều chỉnh điểm thủ công.</summary>
public class EarnReq { public int Points { get; set; } public decimal Amount { get; set; } public string? Note { get; set; } public string? RefNo { get; set; } }
/// <summary>DTO yêu cầu đổi quà.</summary>
public class RedeemReq { public int RewardId { get; set; } }
/// <summary>DTO đăng nhập hệ thống.</summary>
public class LoginReq { public string? UserCode { get; set; } public string? Password { get; set; } }
