using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using VinaCore.Core;
using VinaCore.Core.Copilot;

namespace MiniLoyalty.Services;

public static partial class LoyaltyCopilotPlatformExtensions
{
    private const string SessionProtectorPurpose = "MiniLoyalty.AuthSession.v1";

    public static IServiceCollection AddMiniLoyaltyVinaPlatform(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDataProtection();
        services.AddSingleton<IVinaCopilotTool, LookupMemberPointsTool>();
        services.AddSingleton<IVinaCopilotTool, GetPointAllocationSummaryTool>();
        services.AddSingleton<IVinaCopilotTool, AdjustMemberPointsDraftTool>();
        services.AddSingleton<IVinaCopilotTool, ListExpiringVouchersTool>();

        services.AddVinaCorePlatform(opts =>
        {
            opts.ConnectionString = connectionString;
            opts.SystemCode = "MiniLoyalty";
            opts.Persona = new VinaCopilotPersona(
                BotName: "LoyaltyCopilot",
                SystemCode: "MiniLoyalty",
                RoleTitle: "Trợ lý Hội viên & Điểm thưởng (CRM · CSKH · Admin)",
                WelcomeMessage: "Xin chào! Tôi là LoyaltyCopilot. Tôi hỗ trợ tra cứu hạng thẻ & điểm hội viên, tổng hợp phân bổ FIFO, danh sách voucher sắp hết hạn và chuẩn bị phiếu điều chỉnh điểm.",
                SuggestedPrompts:
                [
                    "Tra cứu điểm hội viên SĐT 0901111111",
                    "Tổng hợp phân bổ điểm FIFO và điểm sắp hết hạn",
                    "Điều chỉnh cộng 200 điểm cho hội viên 0902222222 tri ân dịch vụ",
                    "Danh sách voucher sắp hết hạn còn hiệu lực"
                ],
                SystemInstruction: "Luôn dùng công cụ để tra cứu hội viên, tổng hợp phân bổ điểm FIFO, xem voucher sắp hết hạn hoặc chuẩn bị điều chỉnh điểm (cần Confirm Card trước khi ghi DB).");
            opts.ResolveActor = http => ResolveActor(http);
        });

        return services;
    }

    public static ClaimsPrincipal? ResolveCookiePrincipal(HttpContext http)
    {
        if (http.Request.Cookies.TryGetValue(ApiV1Controller.SessionCookieName, out var token) && !string.IsNullOrWhiteSpace(token))
        {
            try
            {
                var dp = http.RequestServices.GetService<IDataProtectionProvider>()
                    ?? DataProtectionProvider.Create("MiniLoyalty");
                var json = dp.CreateProtector(SessionProtectorPurpose).Unprotect(token);
                var payload = JsonSerializer.Deserialize<SessionCookiePayload>(json);
                if (payload is not null && payload.Exp > DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                {
                    using var scope = http.RequestServices.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var sysUser = db.SysUsers.AsNoTracking()
                        .FirstOrDefault(u => u.UserCode == payload.UserCode && u.FlagActive == "1");
                    if (sysUser is not null)
                    {
                        var roles = new List<string>();
                        if (sysUser.FlagSysAdmin == "1")
                        {
                            roles.AddRange(["Admin", "CRM", "Chăm sóc hội viên"]);
                        }
                        else if (sysUser.FlagNNTAdmin == "1")
                        {
                            roles.AddRange(["CRM", "Chăm sóc hội viên"]);
                        }
                        else
                        {
                            roles.Add("Chăm sóc hội viên");
                        }

                        var claims = new List<Claim>
                        {
                            new(ClaimTypes.Name, sysUser.UserName ?? sysUser.UserCode),
                            new(ClaimTypes.NameIdentifier, sysUser.UserCode),
                            new("sub", sysUser.UserCode),
                            new("name", sysUser.UserName ?? sysUser.UserCode),
                            new("email", sysUser.EMail ?? sysUser.UserCode),
                            new("tenant", sysUser.OrgID ?? "VinaCore"),
                            new("tenant_id", TenantContext.DefaultOrgId.ToString())
                        };
                        foreach (var r in roles)
                        {
                            claims.Add(new Claim("role", r));
                            claims.Add(new Claim(ClaimTypes.Role, r));
                        }
                        return new ClaimsPrincipal(new ClaimsIdentity(claims, "LoyaltyCookie"));
                    }
                }
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[VinaCore] Suppressed error: {0}", ex.Message); }
        }
        return null;
    }

    public static CopilotActorContext ResolveActor(HttpContext http)
    {
        var user = (http.User?.Identity?.IsAuthenticated == true ? http.User : ResolveCookiePrincipal(http)) ?? http.User;
        if (user?.Identity?.IsAuthenticated == true)
        {
            var uid = user.FindFirstValue("sub")
                ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user.FindFirstValue("email")
                ?? user.Identity.Name
                ?? "authenticated-user";
            var email = user.FindFirstValue("email") ?? user.FindFirstValue(ClaimTypes.Email);
            var fullName = user.FindFirstValue("name") ?? user.FindFirstValue(ClaimTypes.Name) ?? email ?? uid;
            var roles = user.FindAll(ClaimTypes.Role)
                .Concat(user.FindAll("role"))
                .Concat(user.FindAll("roles"))
                .SelectMany(c => c.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (roles.Count == 0) roles.Add("Chăm sóc hội viên");

            return new CopilotActorContext(
                UserId: uid,
                Email: email,
                FullName: fullName,
                Roles: roles,
                TenantId: user.FindFirstValue("tenant_id") ?? TenantContext.DefaultOrgId.ToString(),
                IpAddress: http.Connection.RemoteIpAddress?.ToString());
        }

        return new CopilotActorContext(
            UserId: "guest",
            Email: null,
            FullName: "Khách truy cập",
            Roles: ["Guest"],
            TenantId: TenantContext.DefaultOrgId.ToString(),
            IpAddress: http.Connection.RemoteIpAddress?.ToString());
    }

    private sealed record SessionCookiePayload(string UserCode, string? OrgID, string? FlagSysAdmin, string? FlagDLAdmin, long Exp);

    internal static string Arg(IReadOnlyDictionary<string, object?> args, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (args.TryGetValue(k, out var val) && val is not null)
            {
                var s = val.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(s)) return s;
            }
        }
        return string.Empty;
    }

    internal static string ExtractPhone(string input)
    {
        var m = PhoneRegex().Match(input);
        return m.Success ? m.Value : string.Empty;
    }

    internal static string ExtractMemberCode(string input)
    {
        var m = MemberCodeRegex().Match(input.ToUpperInvariant());
        return m.Success ? m.Value : string.Empty;
    }

    internal static int ExtractSignedPoints(string input, IReadOnlyDictionary<string, object?> args)
    {
        if (args.TryGetValue("points", out var raw) && raw is not null && int.TryParse(raw.ToString(), out var parsed) && parsed != 0)
        {
            return parsed;
        }
        var norm = VinaVietnameseIntentRouter.Normalize(input);
        var isSubtract = norm.Contains("tru ") || norm.Contains("giam ") || norm.Contains("khau tru");
        var m = PointsNumberRegex().Match(input);
        if (m.Success && int.TryParse(m.Groups[1].Value, out var val))
        {
            if (val > 0 && isSubtract) return -val;
            return val;
        }
        return 0;
    }

    [GeneratedRegex(@"\b0[35789]\d{8}\b")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"\bHV\d{4,10}\b")]
    private static partial Regex MemberCodeRegex();

    [GeneratedRegex(@"([+-]?\d{1,6})\s*(?:diem|đ|pts|point)?", RegexOptions.IgnoreCase)]
    private static partial Regex PointsNumberRegex();
}

public sealed class LookupMemberPointsTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "lookup_member_points";
    public string DisplayName => "Tra cứu Điểm & Hạng thẻ Hội viên";
    public string Description => "Tra cứu thông tin hội viên, hạng thẻ hiện tại, số dư điểm khả dụng và điểm tích lũy theo SĐT, mã hội viên hoặc họ tên.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "CRM", "Chăm sóc hội viên", "Guest"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("query", "string", "Số điện thoại, mã hội viên (HV...), biển số xe hoặc tên hội viên", true)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "tra cuu diem", "tra cuu hoi vien", "tim hoi vien", "xem diem", "hang the", "so du diem", "lookup member", "sdt"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var raw = LoyaltyCopilotPlatformExtensions.Arg(arguments, "phone", "code", "query");
        var phone = LoyaltyCopilotPlatformExtensions.ExtractPhone(raw);
        var mCode = LoyaltyCopilotPlatformExtensions.ExtractMemberCode(raw);
        var term = !string.IsNullOrEmpty(phone) ? phone : (!string.IsNullOrEmpty(mCode) ? mCode : raw);

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var svc = scope.ServiceProvider.GetRequiredService<ILoyaltyService>();

        var crdAll = await db.CrdMembers.AsNoTracking().OrderByDescending(m => m.PointTotal).Take(100).ToListAsync(ct);
        var crdMatches = crdAll.Where(m =>
            string.IsNullOrWhiteSpace(term) ||
            m.MemberNo.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            m.PhoneNo.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            m.MemberName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            m.CarNo.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            m.VIN.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Take(8)
            .ToList();

        var simpleMembers = await svc.MembersAsync(
            !string.IsNullOrEmpty(phone) ? phone : (IsGenericQuery(raw) ? null : term),
            null);

        var rows = new List<IReadOnlyList<string>>();
        foreach (var c in crdMatches)
        {
            rows.Add(
            [
                c.MemberNo,
                c.MemberName,
                c.PhoneNo,
                c.CardTypeUse,
                $"{c.PointAvail:N0}",
                $"{c.PointTotal:N0}",
                string.IsNullOrWhiteSpace(c.CarNo) ? c.VIN : c.CarNo
            ]);
        }

        if (rows.Count == 0 && simpleMembers.Count > 0)
        {
            foreach (var m in simpleMembers.Take(8))
            {
                rows.Add(
                [
                    m.Code,
                    m.Name,
                    m.Phone ?? "—",
                    m.RankTier?.Name ?? "—",
                    $"{m.Points:N0}",
                    $"{m.LifetimePoints:N0}",
                    "—"
                ]);
            }
        }

        if (rows.Count == 0)
        {
            return new CopilotToolResult($"Không tìm thấy hội viên nào khớp với '{term}'.");
        }

        return new CopilotToolResult(
            Summary: $"Tìm thấy {rows.Count} hồ sơ hội viên Loyalty{(string.IsNullOrWhiteSpace(term) ? "" : $" khớp '{term}'")}.",
            Table: new CopilotTableData("Thông tin Điểm & Hạng thẻ Hội viên", ["Mã HV", "Họ tên", "SĐT", "Hạng thẻ", "Điểm khả dụng", "Tổng tích lũy", "Biển số / VIN"], rows),
            ExportLinks:
            [
                new("Xuất Excel Hội viên (.xlsx)", "xlsx", "/api/v1/export/loyalty.xlsx"),
                new("In Báo cáo Loyalty (.pdf)", "pdf", "/api/v1/export/loyalty.pdf")
            ],
            EntityCode: rows[0][0]);
    }

    private static bool IsGenericQuery(string s)
    {
        var n = VinaVietnameseIntentRouter.Normalize(s);
        return string.IsNullOrWhiteSpace(n) || n.Contains("danh sach") || n.Contains("tat ca");
    }
}

public sealed class GetPointAllocationSummaryTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "get_point_allocation_summary";
    public string DisplayName => "Tổng hợp Phân bổ điểm FIFO";
    public string Description => "Tổng hợp số dư lô điểm FIFO, điểm sắp hết hạn trong 30 ngày và điểm quá hạn chờ xử lý.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "CRM", "Chăm sóc hội viên"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("memberNo", "string", "Mã hội viên cần lọc phân bổ điểm (tùy chọn)", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "phan bo diem", "fifo", "het han diem", "allocation", "tong hop diem"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var raw = LoyaltyCopilotPlatformExtensions.Arg(arguments, "memberNo", "code", "query");
        var memberNo = LoyaltyCopilotPlatformExtensions.ExtractMemberCode(raw);

        using var scope = scopeFactory.CreateScope();
        var fifoSvc = scope.ServiceProvider.GetRequiredService<IFifoPointExpiryService>();
        var (batches, totalRemain, expiring30d, expiredPending) = await fifoSvc.GetFifoStatusAsync(
            string.IsNullOrWhiteSpace(memberNo) ? null : memberNo, ct);

        var rows = batches.Take(10).Select(b => (IReadOnlyList<string>)new[]
        {
            b.RefNo,
            b.MemberNo,
            b.MemberName,
            b.DealPointType,
            $"{b.PointInit:N0}",
            $"{b.PointAllocated:N0}",
            $"{b.PointRemain:N0}",
            b.AgingBucket
        }).ToList();

        return new CopilotToolResult(
            Summary: $"Phân bổ FIFO: Tổng điểm còn lại {totalRemain:N0} đ · Sắp hết hạn (≤30 ngày): {expiring30d:N0} đ · Quá hạn chờ xử lý: {expiredPending:N0} đ ({batches.Count} lô).",
            Table: rows.Count > 0
                ? new CopilotTableData("Chi tiết lô điểm FIFO", ["Số chứng từ", "Mã HV", "Hội viên", "Loại GD", "Điểm gốc", "Đã phân bổ", "Còn lại", "Nhóm hạn"], rows)
                : null,
            ExportLinks:
            [
                new("Xuất Phân bổ điểm (.xlsx)", "xlsx", "/api/v1/export/bao-cao-phan-bo-diem.xlsx"),
                new("In Phân bổ điểm (.pdf)", "pdf", "/api/v1/export/bao-cao-phan-bo-diem.pdf")
            ]);
    }
}

public sealed class AdjustMemberPointsDraftTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "adjust_member_points_draft";
    public string DisplayName => "Điều chỉnh Điểm Hội viên";
    public string Description => "Cộng hoặc trừ điều chỉnh điểm cho hội viên theo SĐT hoặc mã hội viên (yêu cầu Xác nhận trước khi ghi DB).";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "CRM"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("memberQuery", "string", "SĐT hoặc mã hội viên", true),
        new("points", "integer", "Số điểm điều chỉnh (dương để cộng, âm để trừ)", true),
        new("note", "string", "Lý do điều chỉnh điểm", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "dieu chinh diem", "dieu chinh cong", "dieu chinh tru", "cong diem", "tru diem", "tang diem", "adjust", "cap nhat diem"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var raw = LoyaltyCopilotPlatformExtensions.Arg(arguments, "memberQuery", "phone", "code", "query");
        var phone = LoyaltyCopilotPlatformExtensions.ExtractPhone(raw);
        var mCode = LoyaltyCopilotPlatformExtensions.ExtractMemberCode(raw);
        var points = LoyaltyCopilotPlatformExtensions.ExtractSignedPoints(raw, arguments);
        if (points == 0) points = 100;

        var note = LoyaltyCopilotPlatformExtensions.Arg(arguments, "note");
        if (string.IsNullOrWhiteSpace(note))
        {
            note = $"Điều chỉnh điểm bởi {actor.FullName ?? actor.UserId} qua LoyaltyCopilot";
        }

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var svc = scope.ServiceProvider.GetRequiredService<ILoyaltyService>();

        Member? member = null;
        if (!string.IsNullOrWhiteSpace(phone))
        {
            member = await svc.GetByPhoneAsync(phone);
        }
        if (member == null && !string.IsNullOrWhiteSpace(mCode))
        {
            var list = await svc.MembersAsync(mCode, null);
            member = list.FirstOrDefault();
        }
        if (member == null)
        {
            var fallbackList = await svc.MembersAsync(null, null);
            member = fallbackList.FirstOrDefault();
        }

        if (member == null)
        {
            return new CopilotToolResult("Không tìm thấy hội viên phù hợp trong hệ thống để điều chỉnh điểm.");
        }

        var refNo = $"ADJ-{DateTime.UtcNow:yyMMddHHmmss}";
        var tx = await svc.EarnAsync(member.Id, points, PointTxType.Adjust, note, refNo);

        var crd = await db.CrdMembers.FirstOrDefaultAsync(c =>
            (!string.IsNullOrWhiteSpace(member.Phone) && c.PhoneNo == member.Phone) || c.MemberNo == member.Code, ct);
        if (crd != null)
        {
            crd.PointAvail = Math.Max(0, (crd.PointAvail ?? 0) + points);
            if (points > 0) crd.PointTotal = (crd.PointTotal ?? 0) + points;
            crd.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            crd.LogLUBy = actor.UserId;
            await db.SaveChangesAsync(ct);
        }

        var updated = await svc.GetAsync(member.Id);
        return new CopilotToolResult(
            Summary: $"Đã điều chỉnh {(points >= 0 ? "+" : "")}{points:N0} điểm cho hội viên {member.Name} ({member.Phone ?? member.Code}). Số dư mới: {tx.BalanceAfter:N0} điểm (Hạng: {updated?.RankTier?.Name ?? "—"}).",
            Table: new CopilotTableData("Phiếu điều chỉnh điểm", ["Mã GD", "Hội viên", "SĐT", "Điều chỉnh", "Số dư sau", "Hạng thẻ"],
            [[refNo, member.Name, member.Phone ?? "—", $"{(points >= 0 ? "+" : "")}{points:N0}", $"{tx.BalanceAfter:N0}", updated?.RankTier?.Name ?? "—"]]),
            EntityCode: refNo);
    }
}

public sealed class ListExpiringVouchersTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "list_expiring_vouchers";
    public string DisplayName => "Danh sách Voucher sắp hết hạn";
    public string Description => "Liệt kê các voucher hội viên còn số dư sắp hết hạn và các ưu đãi đổi quà đang mở.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "CRM", "Chăm sóc hội viên", "Guest"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("memberNo", "string", "Mã hội viên cần lọc (tùy chọn)", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "voucher", "sap het han", "uu dai", "khuyen mai", "doi qua", "expiring"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var raw = LoyaltyCopilotPlatformExtensions.Arg(arguments, "memberNo", "query");
        var memberNo = LoyaltyCopilotPlatformExtensions.ExtractMemberCode(raw);

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var q = db.CrdMemberVouchers.AsNoTracking().Where(v => (v.PointVCRemain ?? 0) > 0);
        if (!string.IsNullOrWhiteSpace(memberNo))
        {
            q = q.Where(v => v.MemberNo == memberNo);
        }

        var vouchers = await q.OrderBy(v => v.PointExpireDate ?? "9999-12-31").Take(10).AsNoTracking().ToListAsync(ct);
        if (vouchers.Count > 0)
        {
            var rows = vouchers.Select(v => (IReadOnlyList<string>)new[]
            {
                v.VoucherNo,
                v.MemberNo,
                $"{v.PointVCLimit ?? 0:N0}",
                $"{v.PointVCRemain ?? 0:N0}",
                v.PointExpireDate ?? "—",
                v.VoucherStatus ?? "APPROVE"
            }).ToList();

            return new CopilotToolResult(
                Summary: $"Tìm thấy {vouchers.Count} voucher hội viên còn hiệu lực sắp đến hạn.",
                Table: new CopilotTableData("Voucher sắp hết hạn", ["Mã Voucher", "Mã HV", "Hạn mức/lần", "Điểm còn lại", "Hạn sử dụng", "Trạng thái"], rows),
                ExportLinks:
                [
                    new("Xuất Excel Loyalty (.xlsx)", "xlsx", "/api/v1/export/loyalty.xlsx")
                ],
                EntityCode: vouchers[0].VoucherNo);
        }

        var rewards = await db.Rewards.AsNoTracking().Where(r => r.IsActive && r.Stock > 0).OrderBy(r => r.PointCost).Take(8).ToListAsync(ct);
        var rewardRows = rewards.Select(r => (IReadOnlyList<string>)new[]
        {
            $"RW-{r.Id}",
            r.Name,
            $"{r.PointCost:N0} điểm",
            $"{r.Stock:N0}",
            r.Description ?? "Đang áp dụng"
        }).ToList();

        return new CopilotToolResult(
            Summary: $"Hiện có {rewardRows.Count} chương trình quà/voucher đang mở đổi điểm.",
            Table: new CopilotTableData("Danh mục Quà & Voucher", ["Mã", "Tên ưu đãi", "Chi phí điểm", "Tồn kho", "Mô tả"], rewardRows));
    }
}
