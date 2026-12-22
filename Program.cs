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
builder.Services.AddScoped<ITenantContext, TenantContext>();   // multi-tenant: ngá»¯ cáº£nh org/request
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

// KhĂ³a toĂ n bá»™ API theo máº·c Ä‘á»‹nh: chá»‰ health, auth/* vĂ  static/SPA Ä‘Æ°á»£c áº©n danh.
static bool IsPublicPath(PathString p) =>
    p.StartsWithSegments("/health") || p.StartsWithSegments("/healthz")
    || p.StartsWithSegments("/api/auth") || p.StartsWithSegments("/api/v1/auth");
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
    o.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter(requireUserPolicy)));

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
    // ÄÄƒng nháº­p (JWT/cookie) HOáº¶C X-Api-Key há»£p lá»‡ khá»›p Org trong DB.
    o.AddPolicy("AuthOrApiKey", p => p.RequireAssertion(c =>
        (c.User.Identity?.IsAuthenticated ?? false)
        || (c.Resource is HttpContext h && h.Items.ContainsKey("ApiKeyOrgValid"))));
});

var app = builder.Build();

static async Task InitializeDatabaseAsync(IServiceProvider services, Microsoft.Extensions.Logging.ILogger logger)
{
    using var scope = services.CreateScope();
    await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    logger.LogInformation("Khá»Ÿi táº¡o cÆ¡ sá»Ÿ dá»¯ liá»‡u MiniLoyalty hoĂ n táº¥t.");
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
                    await InitializeDatabaseAsync(app.Services, app.Logger);
                    return;
                }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Lá»—i khi seed dá»¯ liá»‡u trĂªn ná»n (láº§n {Attempt}/2).", attempt);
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
    await InitializeDatabaseAsync(app.Services, app.Logger);
}

var fwdOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
fwdOptions.KnownNetworks.Clear();
fwdOptions.KnownProxies.Clear();
app.UseForwardedHeaders(fwdOptions);

app.UseFleetObs();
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

// Multi-tenant: X-Api-Key â†’ OrgId (Ä‘áº·t TRÆ¯á»C UseAuthorization Ä‘á»ƒ chĂ­nh sĂ¡ch AuthOrApiKey Ä‘á»c Ä‘Æ°á»£c káº¿t quáº£).
app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Path.StartsWithSegments("/healthz"))
    {
        var key = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(key))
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

// ÄÄƒng kĂ½ tá»• chá»©c má»›i (nháº­n khĂ¡ch) â€” tráº£ vá» ApiKey Ä‘á»ƒ gá»i API vá»›i dá»¯ liá»‡u cĂ´ láº­p.
app.MapPost("/api/orgs/register", async (RegisterOrgDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest(new { error = "Cáº§n Name." });
    var apiKey = "lyl_" + Guid.NewGuid().ToString("N");
    var org = new Org { Name = dto.Name.Trim(), ApiKey = apiKey };
    db.Orgs.Add(org);
    await db.SaveChangesAsync();
    return Results.Ok(new { orgId = org.Id, apiKey, note = "Gá»­i header X-Api-Key khi gá»i API Ä‘á»ƒ dá»¯ liá»‡u cĂ´ láº­p." });
}).RequireAuthorization();

// API tĂ­ch Ä‘iá»ƒm tá»« Ä‘Æ¡n hĂ ng (MiniDMS gá»i): theo SÄT hoáº·c mĂ£ há»™i viĂªn.
app.MapPost("/api/earn", async (EarnDto dto, ILoyaltyService svc) =>
{
    Member? m = dto.Phone is { Length: > 0 } p ? await svc.GetByPhoneAsync(p) : null;
    if (m == null && dto.MemberId is { } mid) m = await svc.GetAsync(mid);
    if (m == null) return Results.NotFound(new { error = "KhĂ´ng tĂ¬m tháº¥y há»™i viĂªn" });
    var tx = await svc.EarnFromPurchaseAsync(m.Id, dto.Amount, dto.RefNo);
    var member = await svc.GetAsync(m.Id);
    return Results.Ok(new { memberCode = member!.Code, earned = tx.Points, balance = member.Points, rank = member.RankTier?.Name });
}).RequireAuthorization("AuthOrApiKey");

// API tĂ­ch há»£p: mua xe / sá»­a xe â†’ tá»± táº¡o há»™i viĂªn náº¿u chÆ°a cĂ³ (theo SÄT) rá»“i tĂ­ch Ä‘iá»ƒm.
app.MapPost("/api/ext/auto-earn", async (AutoEarnDto dto, ILoyaltyService svc) =>
{
    if (string.IsNullOrWhiteSpace(dto.Phone)) return Results.BadRequest(new { error = "Cáº§n sá»‘ Ä‘iá»‡n thoáº¡i." });
    if (dto.Amount <= 0) return Results.BadRequest(new { error = "Sá»‘ tiá»n pháº£i > 0." });
    var m = await svc.GetByPhoneAsync(dto.Phone.Trim());
    var enrolled = false;
    if (m == null)
    {
        var id = await svc.CreateAsync(new Member { Name = dto.Name ?? "KhĂ¡ch hĂ ng", Phone = dto.Phone.Trim() });
        m = await svc.GetAsync(id); enrolled = true;
    }
    var tx = await svc.EarnFromPurchaseAsync(m!.Id, dto.Amount, dto.RefNo);
    var member = await svc.GetAsync(m.Id);
    return Results.Ok(new { memberCode = member!.Code, enrolled, earned = tx.Points, balance = member.Points, rank = member.RankTier?.Name });
}).RequireAuthorization("AuthOrApiKey");

// Import members tháº­t tá»« DB nguá»“n (dedupe theo Phone)
app.MapPost("/api/import/members", async (List<ImportMemberDto> rows, AppDbContext db, ITenantContext tc) =>
{
    if (rows == null || rows.Count == 0) return Results.BadRequest(new { error = "KhĂ´ng cĂ³ dá»¯ liá»‡u import." });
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
            Name = row.Name?.Trim() ?? "Há»™i viĂªn", Phone = phone,
            Dob = row.Dob.HasValue ? row.Dob.Value : null,
            Points = row.Points, LifetimePoints = row.LifetimePoints, RankTierId = defaultRank
        });
        added++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { added, skipped, total = added + skipped });
}).RequireAuthorization("AuthOrApiKey");

app.MapControllers();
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
