using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Services;
using Xunit;

namespace MiniLoyalty.Tests;

/// <summary>
/// Kiểm thử tích hợp cho 3 màn hình cổng thông tin (About, Contact, Index/ApiPortal),
/// dịch vụ tổng hợp điều hành ILoyaltySummaryService và dữ liệu mẫu doanh nghiệp phong phú.
/// </summary>
public class SystemPortalAndEnterpriseTests
{
    private static async Task<(AppDbContext db, SqliteConnection conn)> NewDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, conn);
    }

    [Fact]
    public async Task SystemInfoService_ReturnsAboutContactPortal_AndInquiry()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            ISystemInfoService svc = new SystemInfoService(db);

            var about = await svc.GetAboutAsync();
            Assert.Equal("VinaCore Membership Loyalty", about.ProductName);
            Assert.True(about.TotalMembers >= 15);
            Assert.True(about.TotalCards >= 15);
            Assert.True(about.ActivePromotions >= 6);

            var contact = await svc.GetContactAsync();
            Assert.NotEmpty(contact.Dealers);
            Assert.Contains("1900", contact.Hotline);

            var portal = await svc.GetPortalAsync();
            Assert.Equal("SQLite Local", portal.DatabaseProvider);
            Assert.True(portal.Directory.Count >= 6);

            var ticket = await svc.SubmitInquiryAsync(new ContactInquiryReq
            {
                FullName = "Nguyễn Văn A",
                Email = "a@vinacore.vn",
                DealerCode = "DL001",
                Subject = "Hỗ trợ đối soát",
                Content = "Kiểm tra kỳ tháng"
            });
            Assert.StartsWith("CSKH-", ticket.TicketCode);
            Assert.Equal("Hỗ trợ đối soát", (await db.ContactInquiries.SingleAsync(x => x.TicketCode == ticket.TicketCode)).Subject); // a ticket code is only given for a saved request
        }
    }

    [Fact]
    public async Task HomeController_AboutContactApiPortal_ReturnJsonOkWithModels()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new HomeController(new SystemInfoService(db));

            var aboutRes = await ctrl.About(CancellationToken.None) as OkObjectResult;
            Assert.NotNull(aboutRes);
            Assert.IsType<SystemAboutDto>(aboutRes!.Value);

            var contactRes = await ctrl.Contact(CancellationToken.None) as OkObjectResult;
            Assert.NotNull(contactRes);
            Assert.IsType<SystemContactDto>(contactRes!.Value);

            var portalRes = await ctrl.ApiPortal(CancellationToken.None) as OkObjectResult;
            Assert.NotNull(portalRes);
            Assert.IsType<SystemPortalDto>(portalRes!.Value);
        }
    }

    [Fact]
    public async Task EnterpriseSeeder_HasRichCounts_AndLoyaltySummaryComputesPointsFlow()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            Assert.True(await db.Members.CountAsync() >= 15);
            Assert.True(await db.CrdMembers.CountAsync() >= 15);
            Assert.True(await db.CrdCards.CountAsync() >= 15);
            Assert.True(await db.CrdCardTransactions.CountAsync() >= 20);
            Assert.True(await db.MstPromotionPrograms.CountAsync() >= 6);
            Assert.True(await db.CrdMemberVouchers.CountAsync() >= 10);
            Assert.True(await db.CrdDealSerRos.CountAsync() >= 8);

            // Đảm bảo idempotent khi chạy SeedAsync lần 2
            await Seeder.SeedAsync(db);
            Assert.True(await db.CrdMembers.CountAsync() >= 15);

            ILoyaltySummaryService sumSvc = new LoyaltySummaryService(db);
            var summary = await sumSvc.GetSummaryAsync();
            Assert.True(summary.Success);
            Assert.True(summary.PointsFlow.Count >= 5);
            Assert.True(summary.ByCardType.Count == 5);
            Assert.NotEmpty(summary.RecentTx);
            Assert.All(summary.RecentTx, tx => Assert.False(string.IsNullOrWhiteSpace(tx.MemberName)));
        }
    }

    [Fact]
    public void AccountAndGroupWrites_NeedAdminRole_AndNoDeleteByLink()
    {
        var types = typeof(MiniLoyalty.Controllers.SysUserController).Assembly.GetTypes().Where(t => typeof(Microsoft.AspNetCore.Mvc.ControllerBase).IsAssignableFrom(t)).ToList();
        foreach (var t in types.Where(t => t.Name is "SysUserController" or "SysGroupController" or "SysUserInGroupController"))
            foreach (var m in t.GetMethods().Where(m => m.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute), true).Cast<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>().Any(a => a.Template?.StartsWith("/api/") == true && System.Text.RegularExpressions.Regex.IsMatch(a.Template, "/(create|create-cp|update|delete|delete-multiple|save)$"))))
                Assert.Contains(m.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true).Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>(), a => a.Roles == "Admin");
        Assert.DoesNotContain(types.SelectMany(t => t.GetMethods()).SelectMany(m => m.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.HttpGetAttribute), true).Cast<Microsoft.AspNetCore.Mvc.HttpGetAttribute>()), a => a.Template?.EndsWith("/Delete") == true);
    }
}

