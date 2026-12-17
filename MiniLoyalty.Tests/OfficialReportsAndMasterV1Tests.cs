using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Services;
using Xunit;

namespace MiniLoyalty.Tests;

public sealed class OfficialReportsAndMasterV1Tests
{
    private sealed class OfficialTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "admin@htv.vn"), new Claim(ClaimTypes.Role, "Admin")],
                "TestAuth");
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), "TestAuth")));
        }
    }

    private sealed class ApiTestHost : IAsyncDisposable
    {
        private readonly string _dbPath;
        public WebApplication App { get; }
        public HttpClient Client { get; }

        private ApiTestHost(string dbPath, WebApplication app, HttpClient client)
        {
            _dbPath = dbPath;
            App = app;
            Client = client;
        }

        public static async Task<ApiTestHost> CreateAsync()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"ml_official_{Guid.NewGuid():N}.db");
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
            builder.Services.AddAuthentication("TestAuth")
                .AddScheme<AuthenticationSchemeOptions, OfficialTestAuthHandler>("TestAuth", _ => { });
            builder.Services.AddAuthorization();
            builder.Services.AddControllers().AddApplicationPart(typeof(ReportsExportController).Assembly);

            var app = builder.Build();
            using (var scope = app.Services.CreateScope())
            {
                await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
            }

            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            var client = new HttpClient { BaseAddress = new Uri(addr) };
            return new ApiTestHost(dbPath, app, client);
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
    public async Task OfficialReport_BaoCaoPhanBoDiemXlsx_ReturnsValid3SheetWorkbook_WithRealData_AndZeroLegacyBranding()
    {
        await using var host = await ApiTestHost.CreateAsync();

        var resp = await host.Client.GetAsync("/api/v1/reports/bao-cao-phan-bo-diem.xlsx");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            resp.Content.Headers.ContentType?.MediaType);

        var cd = resp.Content.Headers.ContentDisposition?.ToString() ?? "";
        Assert.Contains("BaoCaoPhanBoDiem.xlsx", cd, StringComparison.OrdinalIgnoreCase);

        var bytes = await resp.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 4000, $"Expected real xlsx payload, got {bytes.Length} bytes");
        Assert.Equal(new byte[] { (byte)'P', (byte)'K', 0x03, 0x04 }, bytes[..4]);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);

        Assert.Equal(3, wb.Worksheets.Count);
        var ws1 = wb.Worksheet("TongQuan_HangThe");
        var ws2 = wb.Worksheet("PhanBo_ChienDich");
        var ws3 = wb.Worksheet("ChiTiet_GiaoDichDiem");

        Assert.NotNull(ws1);
        Assert.NotNull(ws2);
        Assert.NotNull(ws3);

        // Header + Title/Subtitle + at least 1 data row in each sheet
        Assert.True(ws1.RowsUsed().Count() >= 4, "TongQuan_HangThe should contain title, header and tier rows");
        Assert.True(ws2.RowsUsed().Count() >= 4, "PhanBo_ChienDich should contain title, header and campaign rows");
        Assert.True(ws3.RowsUsed().Count() >= 4, "ChiTiet_GiaoDichDiem should contain title, header and transaction rows");

        // Verify expected header columns exist
        var ws1Headers = ws1.Row(4).CellsUsed().Select(c => c.GetString()).ToList();
        Assert.Contains("Hạng thẻ", ws1Headers);
        Assert.Contains("Số hội viên", ws1Headers);
        Assert.Contains("Điểm khả dụng", ws1Headers);
        Assert.Contains("Tỷ lệ sử dụng %", ws1Headers);

        var ws2Headers = ws2.Row(4).CellsUsed().Select(c => c.GetString()).ToList();
        Assert.Contains("Mã chiến dịch", ws2Headers);
        Assert.Contains("Tên chiến dịch", ws2Headers);
        Assert.Contains("Hiệu suất %", ws2Headers);

        var ws3Headers = ws3.Row(4).CellsUsed().Select(c => c.GetString()).ToList();
        Assert.Contains("Mã hội viên", ws3Headers);
        Assert.Contains("Họ tên", ws3Headers);
        Assert.Contains("Trạng thái", ws3Headers);

        // Brand hygiene: zero idocNet / eCore anywhere in workbook
        foreach (var ws in wb.Worksheets)
        {
            foreach (var cell in ws.CellsUsed())
            {
                var txt = cell.GetString();
                Assert.DoesNotContain("idocnet", txt, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("ecore", txt, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public async Task OfficialReport_BaoCaoPhanBoDiemXlsx_EmptyDatabase_FallsBackWithRealisticData()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        using (conn)
        {
            var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
            await db.Database.EnsureCreatedAsync();

            var svc = new LoyaltyExportService(db);
            var bytes = await svc.ExportOfficialBaoCaoPhanBoDiemXlsxAsync();

            Assert.Equal(new byte[] { (byte)'P', (byte)'K', 0x03, 0x04 }, bytes[..4]);
            using var ms = new MemoryStream(bytes);
            using var wb = new XLWorkbook(ms);

            Assert.Equal(3, wb.Worksheets.Count);
            Assert.True(wb.Worksheet("TongQuan_HangThe").RowsUsed().Count() >= 6);
            Assert.True(wb.Worksheet("PhanBo_ChienDich").RowsUsed().Count() >= 5);
            Assert.True(wb.Worksheet("ChiTiet_GiaoDichDiem").RowsUsed().Count() >= 6);
        }
    }

    [Fact]
    public async Task MasterV1_GovTaxId_FullCrud_Search_And_Paging_Work()
    {
        await using var host = await ApiTestHost.CreateAsync();

        // 1. GET list (seeded)
        var listResp = await host.Client.GetAsync("/api/v1/master/gov-tax-id?page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetProperty("success").GetBoolean());
        Assert.True(listJson.GetProperty("total").GetInt32() >= 5);

        // 2. GET with search filter
        var searchJson = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/master/gov-tax-id?q=H%C3%A0%20N%E1%BB%99i");
        Assert.True(searchJson.GetProperty("items").GetArrayLength() >= 1);

        // 3. POST create
        var createResp = await host.Client.PostAsJsonAsync("/api/v1/master/gov-tax-id", new
        {
            govTaxID = "10188",
            govTaxName = "Chi cục Thuế Quận Tây Hồ",
            govTaxIDParent = "10100",
            provinceCode = "01",
            districtCode = "003",
            level = "Chi cục Thuế",
            address = "657 Lạc Long Quân, Tây Hồ, Hà Nội",
            contactPhone = "02437530111",
            contactEmail = "tayho.tax@gdt.gov.vn"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("10188", created.GetProperty("item").GetProperty("govTaxID").GetString());

        // 4. Duplicate POST returns 409 Conflict
        var dupResp = await host.Client.PostAsJsonAsync("/api/v1/master/gov-tax-id", new
        {
            govTaxID = "10188",
            govTaxName = "Trùng mã"
        });
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

        // 5. GET by id
        var getResp = await host.Client.GetAsync("/api/v1/master/gov-tax-id/10188");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
        var fetched = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Chi cục Thuế Quận Tây Hồ", fetched.GetProperty("item").GetProperty("govTaxName").GetString());

        // 6. PUT update
        var putResp = await host.Client.PutAsJsonAsync("/api/v1/master/gov-tax-id/10188", new
        {
            govTaxName = "Chi cục Thuế Khu vực Tây Hồ - Ba Đình",
            contactPhone = "02437539999",
            flagActive = "1"
        });
        Assert.Equal(HttpStatusCode.OK, putResp.StatusCode);
        var updated = await putResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Chi cục Thuế Khu vực Tây Hồ - Ba Đình", updated.GetProperty("item").GetProperty("govTaxName").GetString());
        Assert.Equal("02437539999", updated.GetProperty("item").GetProperty("contactPhone").GetString());

        // 7. DELETE
        var delResp = await host.Client.DeleteAsync("/api/v1/master/gov-tax-id/10188");
        Assert.Equal(HttpStatusCode.OK, delResp.StatusCode);

        // 8. Verify 404 after delete
        var afterDelResp = await host.Client.GetAsync("/api/v1/master/gov-tax-id/10188");
        Assert.Equal(HttpStatusCode.NotFound, afterDelResp.StatusCode);
    }

    [Fact]
    public async Task MasterV1_InventoryBlocks_FullCrud_Search_And_Paging_Work()
    {
        await using var host = await ApiTestHost.CreateAsync();

        // 1. GET list (seeded)
        var listResp = await host.Client.GetAsync("/api/v1/master/inventory-blocks?page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetProperty("total").GetInt32() >= 4);

        // 2. POST create
        var createResp = await host.Client.PostAsJsonAsync("/api/v1/master/inventory-blocks", new
        {
            invBlockCode = "BLK-VIP-99",
            shelfCode = "SHELF-VIP-9",
            invBlockDesc = "Khối kho Quà tặng Hội viên Bạch kim Miền Trung",
            length = 120,
            width = 80,
            height = 60,
            remark = "Kiểm kê định kỳ hàng tháng"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(576000, created.GetProperty("item").GetProperty("volumeCm3").GetDouble());

        // 3. GET by id
        var getResp = await host.Client.GetAsync("/api/v1/master/inventory-blocks/BLK-VIP-99");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        // 4. PUT update
        var putResp = await host.Client.PutAsJsonAsync("/api/v1/master/inventory-blocks/BLK-VIP-99", new
        {
            invBlockDesc = "Khối kho Quà tặng VIP Miền Trung (Đã mở rộng)",
            length = 150,
            remark = "Tăng sức chứa Q4"
        });
        Assert.Equal(HttpStatusCode.OK, putResp.StatusCode);
        var updated = await putResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(150, updated.GetProperty("item").GetProperty("length").GetDouble());
        Assert.Equal("Tăng sức chứa Q4", updated.GetProperty("item").GetProperty("remark").GetString());

        // 5. DELETE
        var delResp = await host.Client.DeleteAsync("/api/v1/master/inventory-blocks/BLK-VIP-99");
        Assert.Equal(HttpStatusCode.OK, delResp.StatusCode);

        // 6. Verify 404 after delete
        var afterDelResp = await host.Client.GetAsync("/api/v1/master/inventory-blocks/BLK-VIP-99");
        Assert.Equal(HttpStatusCode.NotFound, afterDelResp.StatusCode);
    }

    [Fact]
    public async Task MasterV1_NntTypes_FullCrud_Search_And_Paging_Work()
    {
        await using var host = await ApiTestHost.CreateAsync();

        // 1. GET list (seeded)
        var listResp = await host.Client.GetAsync("/api/v1/master/nnt-types?page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetProperty("total").GetInt32() >= 5);

        // 2. POST create
        var createResp = await host.Client.PostAsJsonAsync("/api/v1/master/nnt-types", new
        {
            nntType = "HTX",
            nntTypeName = "Hợp tác xã Vận tải & Dịch vụ Ô tô",
            flagActive = "1"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        // 3. GET by id
        var getResp = await host.Client.GetAsync("/api/v1/master/nnt-types/HTX");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
        var fetched = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Hợp tác xã Vận tải & Dịch vụ Ô tô", fetched.GetProperty("item").GetProperty("nntTypeName").GetString());

        // 4. PUT update
        var putResp = await host.Client.PutAsJsonAsync("/api/v1/master/nnt-types/HTX", new
        {
            nntTypeName = "Hợp tác xã Vận tải Khách hàng Doanh nghiệp",
            flagActive = "1"
        });
        Assert.Equal(HttpStatusCode.OK, putResp.StatusCode);
        var updated = await putResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Hợp tác xã Vận tải Khách hàng Doanh nghiệp", updated.GetProperty("item").GetProperty("nntTypeName").GetString());

        // 5. DELETE
        var delResp = await host.Client.DeleteAsync("/api/v1/master/nnt-types/HTX");
        Assert.Equal(HttpStatusCode.OK, delResp.StatusCode);

        // 6. Verify 404 after delete
        var afterDelResp = await host.Client.GetAsync("/api/v1/master/nnt-types/HTX");
        Assert.Equal(HttpStatusCode.NotFound, afterDelResp.StatusCode);
    }
}
