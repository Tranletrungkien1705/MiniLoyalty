using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;
using VinaCore.Core;
using Xunit;

namespace MiniLoyalty.Tests;

public sealed class CopilotAndConsentTests
{
    private sealed class PlatformTestHost : IAsyncDisposable
    {
        private readonly string _dbPath;
        public WebApplication App { get; }
        public HttpClient Client { get; }

        private PlatformTestHost(string dbPath, WebApplication app, HttpClient client)
        {
            _dbPath = dbPath;
            App = app;
            Client = client;
        }

        public static async Task<PlatformTestHost> CreateAsync()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"ml_copilot_{Guid.NewGuid():N}.db");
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
            builder.Services.AddControllers().AddApplicationPart(typeof(ApiV1Controller).Assembly);

            var app = builder.Build();
            using (var scope = app.Services.CreateScope())
            {
                await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
            }

            app.MapControllers();
            app.UseVinaCorePlatform();
            await app.StartAsync();

            var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            var handler = new HttpClientHandler { CookieContainer = new CookieContainer(), UseCookies = true };
            var client = new HttpClient(handler) { BaseAddress = new Uri(addr) };
            return new PlatformTestHost(dbPath, app, client);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.StopAsync();
            await App.DisposeAsync();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(_dbPath)) File.Delete(_dbPath);
        }
    }

    [Fact]
    public async Task ConsentEndpoints_ReturnPolicy_Enforce400_AndAccept200()
    {
        await using var host = await PlatformTestHost.CreateAsync();

        var policyResp = await host.Client.GetAsync("/api/v1/consent/policy");
        Assert.Equal(HttpStatusCode.OK, policyResp.StatusCode);
        Assert.Contains("2026.1", await policyResp.Content.ReadAsStringAsync());

        var badResp = await host.Client.PostAsJsonAsync("/api/v1/consent/accept", new
        {
            userId = "dl001@vinacoredongdo.vn",
            email = "dl001@vinacoredongdo.vn",
            fullName = "Nguyễn Thu Hà",
            consentProfileAndLogin = false,
            consentPreferencesAndAiHistory = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);

        var okResp = await host.Client.PostAsJsonAsync("/api/v1/consent/accept", new
        {
            userId = "dl001@vinacoredongdo.vn",
            email = "dl001@vinacoredongdo.vn",
            fullName = "Nguyễn Thu Hà",
            role = "CRM",
            consentProfileAndLogin = true,
            consentPreferencesAndAiHistory = true
        });
        Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
        Assert.Contains("MiniLoyalty", await okResp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task LoyaltyCopilot_Meta_ReadTools_Rbac_And_ConfirmBeforeWrite_WorkAgainstRealDb()
    {
        await using var host = await PlatformTestHost.CreateAsync();

        // 1. Unauthenticated Guest meta + blocked (401/403) by logged-out chatbot security gate
        var meta = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/copilot/meta");
        Assert.Equal("LoyaltyCopilot", meta.GetProperty("persona").GetProperty("botName").GetString());
        Assert.Equal(0, meta.GetProperty("allowedTools").GetArrayLength());

        var guestAlloc = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tổng hợp phân bổ điểm FIFO" });
        Assert.True(guestAlloc.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);
        var guestAdjust = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Điều chỉnh cộng 200 điểm cho hội viên 0902222222" });
        Assert.True(guestAdjust.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);

        // 2. CSKH user (dl002@vinacoregiadinh.vn, FlagNNTAdmin=0) can lookup member, vouchers & FIFO summary, but blocked on point adjustment!
        var cskhLogin = await host.Client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "dl002@vinacoregiadinh.vn", password = TestCreds.AdminPassword });
        Assert.Equal(HttpStatusCode.OK, cskhLogin.StatusCode);

        var memberLookup = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tra cứu điểm hội viên SĐT 0901111111" });
        Assert.Equal(HttpStatusCode.OK, memberLookup.StatusCode);
        var memberJson = await memberLookup.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("lookup_member_points", memberJson.GetProperty("toolExecuted").GetString());
        Assert.Contains("Nguyễn Văn An", memberJson.ToString());

        var voucherResp = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Danh sách voucher sắp hết hạn" });
        Assert.Equal(HttpStatusCode.OK, voucherResp.StatusCode);
        Assert.Equal("list_expiring_vouchers", (await voucherResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("toolExecuted").GetString());

        var cskhAlloc = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tổng hợp phân bổ điểm FIFO" });
        Assert.Equal(HttpStatusCode.OK, cskhAlloc.StatusCode);
        Assert.Equal("get_point_allocation_summary", (await cskhAlloc.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("toolExecuted").GetString());

        var cskhAdjustBlocked = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Điều chỉnh cộng 200 điểm cho hội viên 0902222222" });
        Assert.Equal(HttpStatusCode.Forbidden, cskhAdjustBlocked.StatusCode);

        // 4. CRM/Admin user (admin@htv.vn): adjust_member_points_draft stages PendingAction without DB write until Confirm!
        var adminLogin = await host.Client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = TestCreds.AdminUser, password = TestCreds.AdminPassword });
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);

        int ptsBefore;
        using (var s1 = host.App.Services.CreateScope())
        {
            var m = await s1.ServiceProvider.GetRequiredService<AppDbContext>().Members.FirstAsync(x => x.Phone == "0902222222");
            ptsBefore = m.Points;
        }

        var draft = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Điều chỉnh cộng 250 điểm cho hội viên 0902222222 tri ân khách hàng" });
        Assert.Equal(HttpStatusCode.OK, draft.StatusCode);
        var actionId = (await draft.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("pendingAction").GetProperty("actionId").GetString()!;

        using (var s2 = host.App.Services.CreateScope())
        {
            var m = await s2.ServiceProvider.GetRequiredService<AppDbContext>().Members.AsNoTracking().FirstAsync(x => x.Phone == "0902222222");
            Assert.Equal(ptsBefore, m.Points);
        }

        var confirm = await host.Client.PostAsync($"/api/v1/copilot/confirm/{actionId}", null);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);

        using (var s3 = host.App.Services.CreateScope())
        {
            var m = await s3.ServiceProvider.GetRequiredService<AppDbContext>().Members.AsNoTracking().FirstAsync(x => x.Phone == "0902222222");
            Assert.Equal(ptsBefore + 250, m.Points);
        }
    }
}
