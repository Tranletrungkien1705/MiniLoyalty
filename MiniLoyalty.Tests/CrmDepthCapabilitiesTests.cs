using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
using MiniLoyalty.Models;
using MiniLoyalty.Services;
using VinaCore.Core;
using Xunit;

namespace MiniLoyalty.Tests;

public sealed class CrmDepthCapabilitiesTests
{
    private sealed class DepthTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "CrmDepthTestAuth";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new System.Security.Claims.ClaimsIdentity(
            [
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "admin@htv.vn"),
                new System.Security.Claims.Claim("sub", "admin@htv.vn"),
                new System.Security.Claims.Claim("email", "admin@htv.vn"),
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "Admin")
            ], SchemeName);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new System.Security.Claims.ClaimsPrincipal(identity), SchemeName)));
        }
    }

    private sealed class DepthTestHost : IAsyncDisposable
    {
        private readonly string _dbPath;
        public WebApplication App { get; }
        public HttpClient Client { get; }

        private DepthTestHost(string dbPath, WebApplication app, HttpClient client)
        {
            _dbPath = dbPath;
            App = app;
            Client = client;
        }

        public static async Task<DepthTestHost> CreateAsync()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"ml_crmdepth_{Guid.NewGuid():N}.db");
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
            builder.Services.AddScoped<IDeduplicateService, DeduplicateService>();
            builder.Services.AddScoped<IRoutingAndReengagementService, RoutingAndReengagementService>();
            builder.Services.AddSingleton<ICache, RedisCache>();
            builder.Services.AddDataProtection();
            builder.Services.AddMiniLoyaltyVinaPlatform(connStr);

            static bool IsPublicPath(PathString p) =>
                p.StartsWithSegments("/health") || p.StartsWithSegments("/healthz");

            var requireUserPolicy = new AuthorizationPolicyBuilder()
                .RequireAssertion(c =>
                {
                    if (c.User.Identity?.IsAuthenticated ?? false) return true;
                    var http = c.Resource as HttpContext;
                    if (c.Resource is AuthorizationFilterContext fc) http = fc.HttpContext;
                    return http is not null && IsPublicPath(http.Request.Path);
                })
                .Build();

            builder.Services.AddAuthentication(DepthTestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, DepthTestAuthHandler>(DepthTestAuthHandler.SchemeName, _ => { });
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
            app.MapControllers();
            app.UseVinaCorePlatform();
            await app.StartAsync();

            var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            var client = new HttpClient { BaseAddress = new Uri(addr) };
            return new DepthTestHost(dbPath, app, client);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.StopAsync();
            await App.DisposeAsync();
            SqliteConnection.ClearAllPools();
            if (File.Exists(_dbPath)) File.Delete(_dbPath);
        }
    }

    [Fact]
    public async Task DuplicateDetection_SideBySideMerge_ReconcilesPoints_RelinksVouchersAndOrders_AndAudits()
    {
        await using var host = await DepthTestHost.CreateAsync();

        // 1. Seed a child RO and transaction on loser HV000020 to verify full child relink
        using (var scope = host.App.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.CrdCardTransactions.Add(new CrdCardTransactionEntity
            {
                RefNo = "RO-DUP-TEST-20",
                ProjectCode = "LOYALTY",
                NetworkID = "3253935000",
                OrgID = "3253935002",
                DLCode = "DL002",
                MemberNo = "HV000020",
                CardNo = "HV000020-01",
                DealPointType = LoyaltyConst.DealPointType.PointIncrease,
                PointChTotal = 300,
                FlagViewUI = "1",
                FlagPoint = "1",
                CreateDTimeUTC = "2026-12-01 10:00:00",
                CreateBy = "SYSTEM",
                LUDTimeUTC = "2026-12-01 10:00:00",
                LUBy = "SYSTEM"
            });
            db.CrdDealSerRos.Add(new CrdDealSerRoEntity
            {
                DealSerRONo = "RO-LOSER-20",
                NetworkID = "3253935000",
                OrgID = "3253935002",
                DLCode = "DL002",
                MemberNo = "HV000020",
                CardNo = "HV000020-01",
                AmountTotal = 2500000,
                PointTotal = 250,
                CreateDTimeUTC = "2026-12-01 10:00:00",
                CreateBy = "SYSTEM",
                LUDTimeUTC = "2026-12-01 10:00:00",
                LUBy = "SYSTEM"
            });
            await db.SaveChangesAsync();
        }

        // 2. Scan duplicates
        var dupResp = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/customers/duplicates");
        Assert.True(dupResp.GetProperty("duplicatePairsCount").GetInt32() >= 1);
        var pair = dupResp.GetProperty("pairs").EnumerateArray()
            .First(p => p.GetProperty("winner").GetProperty("code").GetString() == "HV000019");
        Assert.Equal("HV000020", pair.GetProperty("loser").GetProperty("code").GetString());

        // 3. Merge HV000020 into HV000019 with field selection
        var mergeResp = await host.Client.PostAsJsonAsync("/api/v1/customers/merge", new
        {
            winnerId = "HV000019",
            loserId = "HV000020",
            entityType = "Member",
            fieldSelections = new Dictionary<string, string?>
            {
                ["memberName"] = "Phạm Quốc Bảo",
                ["memAddress"] = "102 Trần Duy Hưng, Cầu Giấy, Hà Nội"
            },
            matchReasons = "Trùng SĐT + Trùng CCCD"
        });
        Assert.Equal(HttpStatusCode.OK, mergeResp.StatusCode);
        var mergeJson = await mergeResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(mergeJson.GetProperty("success").GetBoolean());
        Assert.Equal(1200d, mergeJson.GetProperty("winnerPointsBefore").GetDouble());
        Assert.Equal(800d, mergeJson.GetProperty("loserPointsBefore").GetDouble());
        Assert.Equal(2000d, mergeJson.GetProperty("mergedPointsAfter").GetDouble());
        Assert.True(mergeJson.GetProperty("relinkedVouchersCount").GetInt32() >= 1);
        Assert.True(mergeJson.GetProperty("relinkedTransactionsCount").GetInt32() >= 1);
        Assert.True(mergeJson.GetProperty("relinkedOrdersCount").GetInt32() >= 1);

        // 4. Verify DB state: winner has 2000 PointAvail + relinked voucher/RO, loser is CANCEL & 0 pts, audit saved
        using (var scope = host.App.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var winner = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000019");
            var loser = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000020");
            Assert.Equal(2000d, winner.PointAvail);
            Assert.Equal(5000d, winner.PointTotal); // 3200 + 1800
            Assert.Equal(0d, loser.PointAvail);
            Assert.Equal(LoyaltyConst.MemberStatus.Cancel, loser.MemberStatus);

            var relinkedVoucher = await db.CrdMemberVouchers.AsNoTracking()
                .FirstOrDefaultAsync(v => v.MemberNo == "HV000019" && v.VoucherNo == "VC-DUP-2026-01");
            Assert.NotNull(relinkedVoucher);

            var relinkedRo = await db.CrdDealSerRos.AsNoTracking()
                .FirstOrDefaultAsync(r => r.DealSerRONo == "RO-LOSER-20");
            Assert.Equal("HV000019", relinkedRo!.MemberNo);

            var audit = await db.MergeAuditRecords.AsNoTracking()
                .FirstOrDefaultAsync(a => a.WinnerId == "HV000019" && a.LoserId == "HV000020");
            Assert.NotNull(audit);
            Assert.Equal(2000d, audit!.MergedPointsAfter);
        }
    }

    [Fact]
    public async Task EnrichCustomer_ResolvesTaxCarrierDomainAndVehicleProfiles()
    {
        await using var host = await DepthTestHost.CreateAsync();

        var resp = await host.Client.PostAsJsonAsync("/api/v1/customers/HV000001/enrich", new
        {
            taxCode = "0100100001",
            email = "vip@vinacore.vn",
            applyChanges = true
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("success").GetBoolean());
        Assert.True(body.GetProperty("applied").GetBoolean());
        Assert.Equal("MobiFone", body.GetProperty("phoneProfile").GetProperty("carrier").GetString());
        Assert.Equal("B2B_CORPORATE", body.GetProperty("domainProfile").GetProperty("segment").GetString());
        Assert.Equal("TP. Hà Nội", body.GetProperty("vehicleProfile").GetProperty("plateProvince").GetString());

        using var scope = host.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var log = await db.CustomerEnrichmentLogs.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerId == "HV000001");
        Assert.NotNull(log);
        Assert.Equal("vinacore.vn", log!.EmailDomain);
    }

    [Fact]
    public async Task WeightedRoundRobin_TierRoutingForm_And_NoShowAutoRecovery_WorkEndToEnd()
    {
        await using var host = await DepthTestHost.CreateAsync();

        // 1. Evaluate Pre-Qualification Tier Routing Form #1 for Platinum member HV000001
        var evalResp = await host.Client.PostAsJsonAsync("/api/v1/routing-forms/1/evaluate", new
        {
            memberNo = "HV000001",
            autoAssign = true
        });
        Assert.Equal(HttpStatusCode.OK, evalResp.StatusCode);
        var evalJson = await evalResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("PLATINUM_VIP", evalJson.GetProperty("qualificationTier").GetString());
        Assert.Equal("HIGH", evalJson.GetProperty("priority").GetString());
        Assert.False(string.IsNullOrWhiteSpace(evalJson.GetProperty("assignment").GetProperty("advisorUserCode").GetString()));

        // 2. Smooth Weighted Round-Robin across multiple dispatches distributes load proportionally
        var assignedUsers = new List<string>();
        for (int i = 0; i < 4; i++)
        {
            var rrResp = await host.Client.PostAsJsonAsync("/api/v1/assignments/round-robin/next", new
            {
                policyId = 1,
                memberNo = "HV000007",
                reason = $"Round-robin test #{i}"
            });
            Assert.Equal(HttpStatusCode.OK, rrResp.StatusCode);
            var rrJson = await rrResp.Content.ReadFromJsonAsync<JsonElement>();
            assignedUsers.Add(rrJson.GetProperty("advisorUserCode").GetString()!);
        }
        Assert.True(assignedUsers.Distinct().Count() >= 2, "Weighted Round-Robin should rotate across advisors.");

        // 3. Create a booking and mark No-Show -> auto-recovery queue + advisor assignment
        var bkResp = await host.Client.PostAsJsonAsync("/api/v1/bookings", new
        {
            memberNo = "HV000007",
            dealerCode = "DL001",
            referenceCode = "APPT-TEST-900",
            notes = "Bảo dưỡng định kỳ"
        });
        Assert.Equal(HttpStatusCode.OK, bkResp.StatusCode);
        var bkId = (await bkResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("item").GetProperty("id").GetInt64();

        var nsResp = await host.Client.PostAsJsonAsync($"/api/v1/bookings/{bkId}/mark-noshow", new
        {
            reason = "Khách bận công tác",
            bonusPointsOffered = 250
        });
        Assert.Equal(HttpStatusCode.OK, nsResp.StatusCode);
        var nsJson = await nsResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("RECOVERY_QUEUED", nsJson.GetProperty("sequence").GetProperty("status").GetString());
        Assert.Equal(250d, nsJson.GetProperty("sequence").GetProperty("bonusPointsOffered").GetDouble());

        // 4. Scan expired vouchers & idle members + advance recovery to RECOVERED with bonus points
        var scanResp = await host.Client.PostAsJsonAsync("/api/v1/reengagement/scan-and-trigger", new { });
        Assert.Equal(HttpStatusCode.OK, scanResp.StatusCode);
        var scanJson = await scanResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(scanJson.GetProperty("success").GetBoolean());

        var advResp = await host.Client.PostAsJsonAsync($"/api/v1/reengagement/{bkId}/advance", new
        {
            targetStatus = "RECOVERED",
            awardBonusPoints = true
        });
        Assert.Equal(HttpStatusCode.OK, advResp.StatusCode);
        var advJson = await advResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("RECOVERED", advJson.GetProperty("item").GetProperty("status").GetString());
    }

    [Fact]
    public async Task SavedViews_Crud_Segments_And_CardTypeUseFilter_WorkCleanly()
    {
        await using var host = await DepthTestHost.CreateAsync();

        // 1. SavedViews CRUD via /api/v1/saved-views
        var createResp = await host.Client.PostAsJsonAsync("/api/v1/saved-views", new
        {
            appCode = "miniloyalty",
            screenKey = "crd-members",
            name = "VIP Hà Nội",
            filtersJson = "{\"CardTypeUse\":\"G,P\",\"DLCodeRegis\":\"DL001\"}",
            isPinned = true
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var viewId = created.GetProperty("id").GetString()!;

        var listResp = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/saved-views?appCode=miniloyalty&screenKey=crd-members");
        Assert.Contains(listResp.GetProperty("items").EnumerateArray(), x => x.GetProperty("id").GetString() == viewId);

        var pinResp = await host.Client.PatchAsJsonAsync($"/api/v1/saved-views/{viewId}/pin", new { isPinned = false });
        Assert.Equal(HttpStatusCode.OK, pinResp.StatusCode);

        // 2. Segments awareness + custom filter endpoint
        var segResp = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/saved-views/segments?appCode=miniloyalty&screenKey=crd-members");
        Assert.True(segResp.GetProperty("segments").GetArrayLength() >= 4);

        // 3. Crd_Member search respects CardTypeUse="G,P" and MinPointAvail
        var searchResp = await host.Client.PostAsJsonAsync("/api/crd-member/search", new
        {
            CardTypeUse = "G,P",
            MinPointAvail = 1500,
            Ft_PageIndex = 0,
            Ft_PageSize = 50
        });
        Assert.Equal(HttpStatusCode.OK, searchResp.StatusCode);
        var searchJson = await searchResp.Content.ReadFromJsonAsync<JsonElement>();
        var dataList = searchJson.GetProperty("data").GetProperty("dataList").EnumerateArray().ToList();
        Assert.NotEmpty(dataList);
        Assert.All(dataList, row =>
        {
            var rank = row.GetProperty("cardTypeUse").GetString();
            Assert.True(rank is "G" or "P", $"Unexpected rank {rank}");
            Assert.True(row.GetProperty("pointAvail").GetDouble() >= 1500);
        });

        var delResp = await host.Client.DeleteAsync($"/api/v1/saved-views/{viewId}");
        Assert.Equal(HttpStatusCode.OK, delResp.StatusCode);
    }
}
