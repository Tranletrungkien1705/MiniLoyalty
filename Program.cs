using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;
using Serilog;
using VinaCore.Core;
using VinaCore.Core.Auth;

JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

// Npgsql: DateTime (Kind Local/Unspecified) '' timestamp without time zone (khong phai timestamptz)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

FleetObs.ConfigureLogger("miniloyalty");
var builder = WebApplication.CreateBuilder(args);
// Thiếu biến này thì ASP.NET chạy Production, nhưng Seeder lại tưởng là dev và dùng mật khẩu mẫu: ghi lại giá trị thật.
Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName);
builder.Host.UseSerilog();
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var conn = Environment.GetEnvironmentVariable("CONNECTION_STRING")
    ?? Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=miniloyalty.db";
var usePostgres = DbUtil.IsPostgres(conn);
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (usePostgres) o.UseNpgsql(DbUtil.ToNpgsql(conn));
    else o.UseSqlite(conn);
});
builder.Services.AddScoped<ITenantContext, TenantContext>();   // multi-tenant: ngữ cảnh org/request
builder.Services.AddScoped<ILoyaltyService, LoyaltyService>();
builder.Services.AddScoped<ISystemInfoService, SystemInfoService>();
builder.Services.AddScoped<ILoyaltySummaryService, LoyaltySummaryService>();
builder.Services.AddScoped<ILoyaltyExportService, LoyaltyExportService>();
builder.Services.AddScoped<IFifoPointExpiryService, FifoPointExpiryService>();
builder.Services.AddScoped<ILoyaltyBiService, LoyaltyBiService>();
builder.Services.AddScoped<IDeduplicateService, DeduplicateService>();
builder.Services.AddScoped<IRoutingAndReengagementService, RoutingAndReengagementService>();
builder.Services.AddFleetObs();
builder.Services.AddDataProtection();
builder.Services.AddHttpClient();
builder.Services.AddMiniLoyaltyVinaPlatform(conn);

// Khóa toàn bộ API theo mặc định: chỉ health, auth/* và static/SPA được ẩn danh.
static bool IsPublicPath(PathString p) =>
    p.StartsWithSegments("/health") || p.StartsWithSegments("/healthz")
    || p.StartsWithSegments("/api/auth") || p.StartsWithSegments("/api/v1/auth")
    || p.StartsWithSegments("/api/v1/consent/accept") || p.StartsWithSegments("/api/v1/consent/policy"); // màn đăng ký ghi đồng thuận trước khi có phiên; phần dùng chung tự giới hạn lượt và không cho ghi đè của người khác
var requireUserPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
    .RequireAssertion(c =>
    {
        if (c.User.Identity?.IsAuthenticated ?? false) return true;
        var http = c.Resource switch
        {
            HttpContext h => h,
            Microsoft.AspNetCore.Http.Endpoint => null,
            _ => null
        };
        if (c.Resource is Microsoft.AspNetCore.Mvc.Filters.AuthorizationFilterContext fc) http = fc.HttpContext;
        return http is not null && IsPublicPath(http.Request.Path);
    })
    .Build();
builder.Services.AddControllers(o =>
{
    o.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter(requireUserPolicy));
    o.Filters.Add(new RequestGuardFilter());
});

var ssoAuthority = Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso-pw2f.onrender.com";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.Authority = ssoAuthority;
        o.RequireHttpsMetadata = ssoAuthority.StartsWith("https", StringComparison.OrdinalIgnoreCase);
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = ssoAuthority,
            ValidateAudience = false,
            ValidateLifetime = true,
            NameClaimType = "name",
            RoleClaimType = "role"
        };
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                if (string.IsNullOrEmpty(ctx.Token)
                    && ctx.Request.Cookies.TryGetValue("vc_access_token", out var tok)
                    && !string.IsNullOrWhiteSpace(tok))
                {
                    ctx.Token = tok;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = requireUserPolicy;
    // Đăng nhập (JWT/cookie) HOẶC X-Api-Key hợp lệ khớp Org trong DB.
    o.AddPolicy("AuthOrApiKey", p => p.RequireAssertion(c =>
        (c.User.Identity?.IsAuthenticated ?? false)
        || (c.Resource is HttpContext h && h.Items.ContainsKey("ApiKeyOrgValid"))));
});

var app = builder.Build();

static async Task InitializeDatabaseAsync(IServiceProvider services, Microsoft.Extensions.Logging.ILogger logger, string conn)
{
    await using var startupLock = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(conn, "miniloyalty");
    using var scope = services.CreateScope();
    await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    logger.LogInformation("Khởi tạo cơ sở dữ liệu MiniLoyalty hoàn tất.");
}

if (usePostgres && !app.Environment.IsEnvironment("Testing"))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        _ = Task.Run(async () =>
        {
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    await InitializeDatabaseAsync(app.Services, app.Logger, conn);
                    return;
                }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Lỗi khi seed dữ liệu trên nền (lần {Attempt}/2).", attempt);
                    if (attempt < 2)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(3));
                    }
                }
            }
        });
    });
}
else
{
    await InitializeDatabaseAsync(app.Services, app.Logger, conn);
}

var fwdOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
fwdOptions.KnownNetworks.Clear();
fwdOptions.KnownProxies.Clear();
app.UseForwardedHeaders(fwdOptions);

app.UseFleetObs();
// A save that the database refuses is a wrong or repeated request, not a server fault: say so instead of answering 500.
app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (DbUpdateException ex) when (!ctx.Response.HasStarted)
    {
        app.Logger.LogWarning(ex, "Lưu bị từ chối: {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
        ctx.Response.StatusCode = StatusCodes.Status409Conflict;
        await ctx.Response.WriteAsJsonAsync(new { error = "Chưa lưu được: dữ liệu bị trùng hoặc vừa được người khác thay đổi, hãy tải lại rồi thử lại." });
    }
});
FleetObs.ReportLicense(ssoAuthority, "miniloyalty");
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseVinaSsoSilentRefresh();
app.UseAuthentication();
app.Use(async (ctx, next) =>
{
    if (!(ctx.User?.Identity?.IsAuthenticated ?? false))
    {
        var cookieUser = LoyaltyCopilotPlatformExtensions.ResolveCookiePrincipal(ctx);
        if (cookieUser is not null) ctx.User = cookieUser;
    }
    await next();
});

app.UseLegacyReadOnlyGuard();
app.UseAccountAdminGuard();
// Multi-tenant: X-Api-Key → OrgId (đặt TRƯỚC UseAuthorization để chính sách AuthOrApiKey đọc được kết quả).
app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Path.StartsWithSegments("/healthz"))
    {
        var key = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (TenantContext.AcceptsKey(key, app.Environment.IsDevelopment()))
        {
            try
            {
                using var lookup = app.Services.CreateScope();
                var ldb = lookup.ServiceProvider.GetRequiredService<AppDbContext>();
                var org = await ldb.Orgs.FirstOrDefaultAsync(o => o.ApiKey == key);
                if (org != null)
                {
                    ctx.RequestServices.GetRequiredService<ITenantContext>().OrgId = org.Id;
                    ctx.Items["ApiKeyOrgValid"] = true;
                }
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[VinaCore] Suppressed error: {0}", ex.Message); }
        }
    }
    await next();
});
app.UseAuthorization();
app.Use(MiniLoyalty.Services.AccountGate.InvokeAsync);
app.Use(MiniLoyalty.Services.SessionTenant.InvokeAsync);

app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.Redirect("/" + ctx.Request.QueryString.Value, permanent: true);
        return;
    }
    await next();
});
app.MapGet("/healthz", () => "ok").AllowAnonymous();
app.MapGet("/health", () => "ok").AllowAnonymous();

// Đăng ký tổ chức mới (nhận khách) — trả về ApiKey để gọi API với dữ liệu cô lập.
app.MapPost("/api/orgs/register", async (RegisterOrgDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest(new { error = "Cần Name." });
    var apiKey = "lyl_" + Guid.NewGuid().ToString("N");
    var org = new Org { Name = dto.Name.Trim(), ApiKey = apiKey };
    db.Orgs.Add(org);
    await db.SaveChangesAsync();
    return Results.Ok(new { orgId = org.Id, apiKey, note = "Gửi header X-Api-Key khi gọi API để dữ liệu cô lập." });
}).RequireAuthorization();

// API tích điểm từ đơn hàng (MiniDMS gọi): theo SĐT hoặc mã hội viên.
app.MapPost("/api/earn", async (EarnDto dto, ILoyaltyService svc) =>
{
    Member? m = dto.Phone is { Length: > 0 } p ? await svc.GetByPhoneAsync(p) : null;
    if (m == null && dto.MemberId is { } mid) m = await svc.GetAsync(mid);
    if (m == null) return Results.NotFound(new { error = "Không tìm thấy hội viên" });
    var tx = await svc.EarnFromPurchaseAsync(m.Id, dto.Amount, dto.RefNo);
    var member = await svc.GetAsync(m.Id);
    return Results.Ok(new { memberCode = member!.Code, earned = tx.Points, balance = member.Points, rank = member.RankTier?.Name });
}).RequireAuthorization("AuthOrApiKey");

// API tích hợp: mua xe / sửa xe → tự tạo hội viên nếu chưa có (theo SĐT) rồi tích điểm.
app.MapPost("/api/ext/auto-earn", async (AutoEarnDto dto, ILoyaltyService svc) =>
{
    if (string.IsNullOrWhiteSpace(dto.Phone)) return Results.BadRequest(new { error = "Cần số điện thoại." });
    if (dto.Amount <= 0) return Results.BadRequest(new { error = "Số tiền phải > 0." });
    var m = await svc.GetByPhoneAsync(dto.Phone.Trim());
    var enrolled = false;
    if (m == null)
    {
        var id = await svc.CreateAsync(new Member { Name = dto.Name ?? "Khách hàng", Phone = dto.Phone.Trim() });
        m = await svc.GetAsync(id); enrolled = true;
    }
    var tx = await svc.EarnFromPurchaseAsync(m!.Id, dto.Amount, dto.RefNo);
    var member = await svc.GetAsync(m.Id);
    return Results.Ok(new { memberCode = member!.Code, enrolled, earned = tx.Points, balance = member.Points, rank = member.RankTier?.Name });
}).RequireAuthorization("AuthOrApiKey");

// Import members thật từ DB nguồn (dedupe theo Phone)
app.MapPost("/api/import/members", async (List<ImportMemberDto> rows, AppDbContext db, ITenantContext tc) =>
{
    if (rows == null || rows.Count == 0) return Results.BadRequest(new { error = "Không có dữ liệu import." });
    int added = 0, skipped = 0;
    var orgId = tc.OrgId != Guid.Empty ? tc.OrgId : db.Orgs.Select(o => o.Id).FirstOrDefault();
    var defaultRank = db.RankTiers.OrderBy(r => r.MinLifetimePoints).FirstOrDefault()?.Id ?? 1;
    foreach (var row in rows)
    {
        if (string.IsNullOrWhiteSpace(row.Phone)) { skipped++; continue; }
        var phone = row.Phone.Trim();
        if (await db.Members.AnyAsync(m => m.OrgId == orgId && m.Phone == phone)) { skipped++; continue; }
        db.Members.Add(new Member
        {
            OrgId = orgId, Code = row.Code ?? ("M" + Guid.NewGuid().ToString("N")[..8].ToUpper()),
            Name = row.Name?.Trim() ?? "Hội viên", Phone = phone,
            Dob = row.Dob.HasValue ? row.Dob.Value : null,
            Points = row.Points, LifetimePoints = row.LifetimePoints, RankTierId = defaultRank
        });
        added++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { added, skipped, total = added + skipped });
}).RequireAuthorization("AuthOrApiKey");

app.MapControllers();
MiniLoyalty.Endpoints.RecordMediaEndpoints.MapRecordMedia(app);
app.MapVinaSsoAuthEndpoints(o =>
{
    o.Authority = ssoAuthority;
});
app.UseVinaCorePlatform();
app.MapFallbackToFile("index.html").AllowAnonymous();
app.Run();

record EarnDto(string? Phone, int? MemberId, decimal Amount, string? RefNo);
record AutoEarnDto(string? Phone, string? Name, decimal Amount, string? RefNo);
record RegisterOrgDto(string Name);
record ImportMemberDto(string? Code, string? Name, string? Phone, DateTime? Dob, int Points, int LifetimePoints);

public partial class Program { }
