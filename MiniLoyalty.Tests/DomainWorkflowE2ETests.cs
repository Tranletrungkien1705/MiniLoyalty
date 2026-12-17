using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Services;
using VinaCore.Core;
using Xunit;

namespace MiniLoyalty.Tests;

/// <summary>
/// Full HTTP End-to-End Business Workflow tests for MiniLoyalty:
/// Guest 401 Gate -> Auth Login -> Member Enroll -> Earn Points -> Tier Upgrade -> Voucher Redeem -> Void/Reverse -> Export (XLSX & PDF).
/// </summary>
public sealed class DomainWorkflowE2ETests
{
    private sealed class LoyaltyCookieAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "LoyaltySessionTest";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var principal = LoyaltyCopilotPlatformExtensions.ResolveCookiePrincipal(Context);
            if (principal?.Identity?.IsAuthenticated == true)
            {
                return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
            }
            return Task.FromResult(AuthenticateResult.NoResult());
        }
    }

    private sealed class LoyaltyE2EHost : IAsyncDisposable
    {
        private readonly string _dbPath;
        public WebApplication App { get; }
        public HttpClient GuestClient { get; }
        public HttpClient AuthClient { get; }

        private LoyaltyE2EHost(string dbPath, WebApplication app, HttpClient guestClient, HttpClient authClient)
        {
            _dbPath = dbPath;
            App = app;
            GuestClient = guestClient;
            AuthClient = authClient;
        }

        public static async Task<LoyaltyE2EHost> CreateAsync()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"ml_e2e_{Guid.NewGuid():N}.db");
            var connStr = $"Data Source={dbPath}";

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connStr));
            builder.Services.AddScoped<ITenantContext, TenantContext>();
            builder.Services.AddScoped<ILoyaltyService, LoyaltyService>();
            builder.Services.AddScoped<ISystemInfoService, SystemInfoService>();
            builder.Services.AddScoped<ILoyaltySummaryService, LoyaltySummaryService>();
            builder.Services.AddScoped<ILoyaltyExportService, LoyaltyExportService>();
            builder.Services.AddScoped<IFifoPointExpiryService, FifoPointExpiryService>();
            builder.Services.AddScoped<ILoyaltyBiService, LoyaltyBiService>();
            builder.Services.AddSingleton<ICache, RedisCache>();
            builder.Services.AddDataProtection();
            builder.Services.AddMiniLoyaltyVinaPlatform(connStr);

            static bool IsPublicPath(PathString p) =>
                p.StartsWithSegments("/health") || p.StartsWithSegments("/healthz")
                || p.StartsWithSegments("/api/auth") || p.StartsWithSegments("/api/v1/auth");

            var requireUserPolicy = new AuthorizationPolicyBuilder()
                .RequireAssertion(c =>
                {
                    if (c.User.Identity?.IsAuthenticated ?? false) return true;
                    var http = c.Resource as HttpContext;
                    if (c.Resource is AuthorizationFilterContext fc) http = fc.HttpContext;
                    return http is not null && IsPublicPath(http.Request.Path);
                })
                .Build();

            builder.Services.AddAuthentication(LoyaltyCookieAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, LoyaltyCookieAuthHandler>(LoyaltyCookieAuthHandler.SchemeName, _ => { });
            builder.Services.AddAuthorization(o => o.FallbackPolicy = requireUserPolicy);
            builder.Services.AddControllers(o => o.Filters.Add(new AuthorizeFilter(requireUserPolicy)))
                .AddApplicationPart(typeof(ApiV1Controller).Assembly);

            var app = builder.Build();
            using (var scope = app.Services.CreateScope())
            {
                await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
            }

            app.UseAuthentication();
            app.UseAuthorization();
            app.MapGet("/healthz", () => "ok").AllowAnonymous();
            app.MapControllers();
            app.UseVinaCorePlatform();
            await app.StartAsync();

            var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            var guestClient = new HttpClient { BaseAddress = new Uri(addr) };
            var authHandler = new HttpClientHandler { CookieContainer = new CookieContainer(), UseCookies = true };
            var authClient = new HttpClient(authHandler) { BaseAddress = new Uri(addr) };
            return new LoyaltyE2EHost(dbPath, app, guestClient, authClient);
        }

        public async ValueTask DisposeAsync()
        {
            GuestClient.Dispose();
            AuthClient.Dispose();
            await App.StopAsync();
            await App.DisposeAsync();
            SqliteConnection.ClearAllPools();
            if (File.Exists(_dbPath)) File.Delete(_dbPath);
        }
    }

    [Fact]
    public async Task LoyaltyWorkflow_Enroll_Earn_TierUpgrade_VoucherRedeem_VoidReverse_Export_AndGuest401()
    {
        await using var host = await LoyaltyE2EHost.CreateAsync();

        // 0. Guest 401 gate & public healthz
        Assert.Equal(HttpStatusCode.OK, (await host.GuestClient.GetAsync("/healthz")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.GuestClient.GetAsync("/api/v1/members")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.GuestClient.GetAsync("/api/v1/export/loyalty.xlsx")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.GuestClient.PostAsJsonAsync("/api/crd-member/save-and-approve", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.GuestClient.PostAsJsonAsync("/api/crd-card-transaction/create", new { })).StatusCode);

        // Authenticate via real login endpoint (PasswordHasher + DataProtection signed cookie)
        var loginResp = await host.AuthClient.PostAsJsonAsync("/api/v1/auth/login", new
        {
            UserCode = TestCreds.AdminUser,
            Password = TestCreds.AdminPassword
        });
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);

        // 1. Member Enroll (SaveAndApprove creates active Crd_Member + Crd_Card)
        var vin = "KMHE2E20260009901";
        var plate = "30K-990.01";
        var enrollResp = await host.AuthClient.PostAsJsonAsync("/api/crd-member/save-and-approve", new
        {
            DLCodeRegis = "DL001",
            MemberName = "Nguyễn E2E Loyalty",
            PhoneNo = "0988112233",
            IDCardNo = "001090009901",
            CarNo = plate,
            VIN = vin,
            ModelCode = "IONIQ5",
            ModelName = "Hyundai IONIQ 5",
            CardTypeUse = "I",
            CardTypeInit = "I",
            SourceRegisType = "OFF",
            PurchaseType = "BUYNEW",
            Actor = TestCreds.AdminUser
        });
        Assert.Equal(HttpStatusCode.OK, enrollResp.StatusCode);
        var enrollJson = await enrollResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(Prop(enrollJson, "Success").GetBoolean());

        var memberObj = Prop(Prop(enrollJson, "Data"), "Crd_Member");
        var memberNo = Prop(memberObj, "MemberNo").GetString()!;
        var cardNo = Prop(memberObj, "cc_CardNo").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(memberNo));
        Assert.False(string.IsNullOrWhiteSpace(cardNo));

        // 2. Earn Points (exceed Silver/Gold threshold via POINTINCREASE)
        var earnResp = await host.AuthClient.PostAsJsonAsync("/api/crd-card-transaction/create", new
        {
            CardNo = cardNo,
            DealPointType = "POINTINCREASE",
            PointRef = 15000,
            QtyVisitChTotal = 10,
            DLCode = "DL001",
            Remark = "E2E service earn",
            Actor = TestCreds.AdminUser
        });
        Assert.Equal(HttpStatusCode.OK, earnResp.StatusCode);
        var earnJson = await earnResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(Prop(earnJson, "Success").GetBoolean());
        var txAutoId = Prop(Prop(Prop(earnJson, "Data"), "Crd_CardTransaction"), "AutoId").GetInt64();
        Assert.True(txAutoId > 0);

        // 3. Tier Upgrade via Tier Rules Sync & Apply
        var tierResp = await host.AuthClient.PostAsJsonAsync("/api/v1/tier-rules/sync-and-apply", new
        {
            ApplyUpgrades = true,
            MemberNo = memberNo,
            Actor = TestCreds.AdminUser
        });
        Assert.Equal(HttpStatusCode.OK, tierResp.StatusCode);
        var tierJson = await tierResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(Prop(tierJson, "Success").GetBoolean());
        Assert.True(Prop(tierJson, "UpgradedCount").GetInt32() >= 1);

        var memberAfterTierResp = await host.AuthClient.GetAsync($"/api/crd-member/by-member-no?memberNo={Uri.EscapeDataString(memberNo)}");
        Assert.Equal(HttpStatusCode.OK, memberAfterTierResp.StatusCode);
        var memberAfterTierJson = await memberAfterTierResp.Content.ReadFromJsonAsync<JsonElement>();
        var upgradedTier = Prop(Prop(Prop(memberAfterTierJson, "Data"), "Crd_Member"), "CardTypeUse").GetString();
        Assert.NotEqual("I", upgradedTier);

        // 4. Voucher Issue & Redeem
        var voucherNo = $"VC-E2E-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var issueResp = await host.AuthClient.PostAsJsonAsync("/api/crd-member-voucher/issue", new
        {
            MemberNo = memberNo,
            VoucherNo = voucherNo,
            PointVCTotal = 500,
            PointVCLimit = 500,
            QtyUseVCLimit = 2,
            DLCode = "DL001",
            Actor = TestCreds.AdminUser
        });
        Assert.Equal(HttpStatusCode.OK, issueResp.StatusCode);

        var useResp = await host.AuthClient.PostAsJsonAsync("/api/crd-member-voucher/use", new
        {
            MemberNo = memberNo,
            VoucherNo = voucherNo,
            PointUse = 200,
            DLCode = "DL001",
            Actor = TestCreds.AdminUser
        });
        Assert.Equal(HttpStatusCode.OK, useResp.StatusCode);
        var useJson = await useResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(Prop(useJson, "Success").GetBoolean());
        Assert.Equal(300, Prop(useJson, "PointVCRemain").GetDouble());

        // 5. Void / Reverse Point Transaction
        var revResp = await host.AuthClient.PostAsJsonAsync("/api/v1/points-ledger/reverse-tx", new
        {
            AutoId = txAutoId,
            Reason = "E2E void/reverse test",
            Actor = TestCreds.AdminUser
        });
        Assert.Equal(HttpStatusCode.OK, revResp.StatusCode);
        var revJson = await revResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(Prop(revJson, "Success").GetBoolean());
        Assert.True(Prop(revJson, "ReversalAutoId").GetInt64() > 0);
        Assert.Equal(0, Prop(revJson, "MemberPointAvail").GetDouble());

        // 6. Export XLSX & PDF
        var xlsxResp = await host.AuthClient.GetAsync("/api/v1/export/loyalty.xlsx");
        Assert.Equal(HttpStatusCode.OK, xlsxResp.StatusCode);
        var xlsxBytes = await xlsxResp.Content.ReadAsByteArrayAsync();
        Assert.True(xlsxBytes.Length > 1000);
        Assert.Equal(new byte[] { 0x50, 0x4B, 0x03, 0x04 }, xlsxBytes[..4]);
        using (var wb = new XLWorkbook(new MemoryStream(xlsxBytes)))
        {
            Assert.True(wb.Worksheets.Count >= 1);
        }

        var pdfResp = await host.AuthClient.GetAsync("/api/v1/export/loyalty.pdf");
        Assert.Equal(HttpStatusCode.OK, pdfResp.StatusCode);
        var pdfBytes = await pdfResp.Content.ReadAsByteArrayAsync();
        Assert.True(pdfBytes.Length > 500);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
    }

    private static JsonElement Prop(JsonElement obj, string name)
    {
        foreach (var p in obj.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                return p.Value;
        }
        throw new KeyNotFoundException($"Property '{name}' not found in JSON: {obj}");
    }
}
