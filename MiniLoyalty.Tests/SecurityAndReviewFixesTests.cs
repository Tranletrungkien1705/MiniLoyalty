using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;
using Xunit;

namespace MiniLoyalty.Tests;

/// <summary>
/// Kiểm thử các bản vá Senior Code Review:
/// - Tìm kiếm MembersAsync không phân biệt hoa/thường (Like/ILike)
/// - Atomic guard đổi quà (RedeemAsync) và tiêu điểm thẻ (CrdCardTransactionController.Create)
/// - PasswordHasher + tương thích tài khoản mẫu cũ + signed session cookie qua IDataProtectionProvider
/// </summary>
public class SecurityAndReviewFixesTests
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
    public async Task MembersAsync_CaseInsensitive_AndEscapesWildcards()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            ILoyaltyService svc = new LoyaltyService(db);
            await svc.CreateAsync(new Member { Name = "Alpha%Test_User", Phone = "0988776655" });

            var byUpper = await svc.MembersAsync("ALPHA", null);
            Assert.Contains(byUpper, m => m.Name == "Alpha%Test_User");

            var byPercent = await svc.MembersAsync("%Test_", null);
            Assert.Single(byPercent);
            Assert.Equal("Alpha%Test_User", byPercent[0].Name);
        }
    }

    [Fact]
    public async Task RedeemAsync_AtomicGuard_PreventsOverRedeemAndNegativeStock()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            ILoyaltyService svc = new LoyaltyService(db);
            var id = await svc.CreateAsync(new Member { Name = "Redeem Guard", Phone = "0911223344" });
            var reward = new Reward { Name = "Quà giới hạn", PointCost = 200, Stock = 1, IsActive = true };
            db.Rewards.Add(reward);
            await db.SaveChangesAsync();

            await svc.EarnAsync(id, 500, PointTxType.Earn, "seed", null);

            var (ok1, _) = await svc.RedeemAsync(id, reward.Id);
            Assert.True(ok1);

            // Lần 2: đủ điểm (300 >= 200) nhưng Stock == 0 -> phải bị chặn và không trừ điểm
            var (ok2, msg2) = await svc.RedeemAsync(id, reward.Id);
            Assert.False(ok2);
            Assert.Contains("hết", msg2);

            var m = await svc.GetAsync(id);
            Assert.Equal(300, m!.Points);
        }
    }

    [Fact]
    public async Task CrdCardTransaction_PointUse_AtomicGuard_BlocksInsufficientBalance()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdCardTransactionController(db);
            var card = await db.CrdCards.FirstAsync(c => c.CardStatus == LoyaltyConst.CardStatus.Approve);
            card.EffDateStart = "2020-01-01";
            card.EffDateEnd = "2099-12-31";
            card.PointAvail = 150;
            await db.SaveChangesAsync();

            var okRes = await ctrl.Create(new CrdCardTxCreateReq
            {
                CardNo = card.CardNo,
                DealPointType = LoyaltyConst.DealPointType.PointUse,
                PointRef = 100
            }) as OkObjectResult;
            Assert.NotNull(okRes);

            // Còn 50 điểm -> yêu cầu trừ tiếp 100 điểm phải trả BadRequest và giữ nguyên 50 điểm
            var badRes = await ctrl.Create(new CrdCardTxCreateReq
            {
                CardNo = card.CardNo,
                DealPointType = LoyaltyConst.DealPointType.PointUse,
                PointRef = 100
            }) as BadRequestObjectResult;
            Assert.NotNull(badRes);

            var reloaded = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == card.CardNo);
            Assert.Equal(50, reloaded.PointAvail);
        }
    }

    [Fact]
    public async Task ApiV1_Login_UsesPasswordHasher_UpgradesLegacy_AndIssuesSignedCookie()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            // Seeded user đã được hash bằng PasswordHasher
            var admin = await db.SysUsers.AsNoTracking().FirstAsync(u => u.UserCode == "admin@htv.vn");
            Assert.StartsWith("AQAAAA", admin.UserPassword);

            // Tạo thêm user legacy chưa hash để kiểm tra tương thích ngược + tự nâng cấp lên hash
            db.SysUsers.Add(new SysUserEntity
            {
                UserCode = "legacy@htv.vn",
                NetworkID = "3253935000",
                OrgID = "3253935000",
                UserName = "Legacy User",
                UserPassword = "LegacyPass@123",
                EMail = "legacy@htv.vn",
                FlagActive = "1"
            });
            await db.SaveChangesAsync();

            var dp = DataProtectionProvider.Create("MiniLoyalty.Test");
            var cfg = new ConfigurationBuilder().Build();
            var cache = new RedisCache(cfg, NullLogger<RedisCache>.Instance);
            var ctrl = new ApiV1Controller(
                new LoyaltyService(db),
                new LoyaltySummaryService(db),
                new SystemInfoService(db),
                cache,
                new TenantContext { OrgId = TenantContext.DefaultOrgId },
                db,
                dp);

            var http = new DefaultHttpContext();
            ctrl.ControllerContext = new ControllerContext { HttpContext = http };

            // Sai mật khẩu -> Unauthorized
            var wrong = await ctrl.Login(new LoginReq { UserCode = "admin@htv.vn", Password = "wrong" });
            var wrongValue = Assert.IsType<UnauthorizedObjectResult>(wrong).Value!.ToString();

            // Tài khoản không có thật hay đã khóa: cùng câu trả lời với sai mật khẩu
            var locked = new SysUserEntity { UserCode = "khoa@htv.vn", UserName = "Đã khóa", FlagActive = "0", NetworkID = "0", OrgID = "0" };
            locked.UserPassword = PasswordSecurity.Hash(locked, TestCreds.AdminPassword);
            db.SysUsers.Add(locked);
            await db.SaveChangesAsync();
            foreach (var code in new[] { "khong.co@htv.vn", "khoa@htv.vn" })
            {
                var denied = await ctrl.Login(new LoginReq { UserCode = code, Password = TestCreds.AdminPassword });
                Assert.Equal(wrongValue, Assert.IsType<UnauthorizedObjectResult>(denied).Value!.ToString());
            }

            // Đúng mật khẩu seeded (hashed) -> Ok + Set-Cookie signed
            var ok = await ctrl.Login(new LoginReq { UserCode = TestCreds.AdminUser, Password = TestCreds.AdminPassword });
            Assert.IsType<OkObjectResult>(ok);
            var setCookie = http.Response.Headers.SetCookie.ToString();
            Assert.Contains(ApiV1Controller.SessionCookieName + "=", setCookie);

            // Trích xuất token từ Set-Cookie để kiểm tra /auth/me
            var rawPair = setCookie.Split(';')[0];
            var cookieVal = Uri.UnescapeDataString(rawPair[(ApiV1Controller.SessionCookieName.Length + 1)..]);

            var httpMe = new DefaultHttpContext();
            httpMe.Request.Headers["Cookie"] = $"{ApiV1Controller.SessionCookieName}={Uri.EscapeDataString(cookieVal)}";
            ctrl.ControllerContext = new ControllerContext { HttpContext = httpMe };
            var me = await ctrl.Me();
            Assert.IsType<OkObjectResult>(me);

            // Cookie bị giả mạo -> Unauthorized
            var httpTamper = new DefaultHttpContext();
            httpTamper.Request.Headers["Cookie"] = $"{ApiV1Controller.SessionCookieName}=tampered-token";
            ctrl.ControllerContext = new ControllerContext { HttpContext = httpTamper };
            var meTamper = await ctrl.Me();
            Assert.IsType<UnauthorizedObjectResult>(meTamper);

            // Legacy user đăng nhập -> Ok và password được nâng cấp sang AQAAAA hash
            var httpLegacy = new DefaultHttpContext();
            ctrl.ControllerContext = new ControllerContext { HttpContext = httpLegacy };
            var legacyOk = await ctrl.Login(new LoginReq { UserCode = "legacy@htv.vn", Password = "LegacyPass@123" });
            Assert.IsType<OkObjectResult>(legacyOk);
            var upgraded = await db.SysUsers.AsNoTracking().FirstAsync(u => u.UserCode == "legacy@htv.vn");
            Assert.StartsWith("AQAAAA", upgraded.UserPassword);
        }
    }

    [Fact]
    public async Task QuanTri_ChiTaoTuBienMoiTruong_KhoiDongLaiKhongGhiDeTaiKhoanDaCo()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            await Seeder.UpsertGlobalAdminsAsync(db, "quantri@thu.vn", null);
            Assert.False(await db.SysUsers.AnyAsync(x => x.UserCode == "quantri@thu.vn"));

            await Seeder.UpsertGlobalAdminsAsync(db, "QuanTri@thu.vn; quantri@thu.vn", "Mk-ban-dau-1");
            var user = await db.SysUsers.SingleAsync(x => x.UserCode == "quantri@thu.vn");
            Assert.Equal(("1", "1"), (user.FlagSysAdmin, user.FlagActive));
            Assert.True(PasswordSecurity.Verify(user, "Mk-ban-dau-1", out _));
            Assert.True(await db.SysUserInGroups.AnyAsync(g => g.GroupCode == "ADMIN" && g.UserCode == "quantri@thu.vn"));

            user.UserPassword = PasswordSecurity.Hash(user, "Mk-moi-2");
            user.FlagSysAdmin = "0";
            user.FlagActive = "0";
            await db.SaveChangesAsync();
            var before = await db.SysUsers.AsNoTracking().OrderBy(u => u.UserCode).Select(u => u.UserCode + u.UserPassword + u.FlagSysAdmin + u.FlagActive).ToListAsync();
            for (var i = 0; i < 2; i++)
            {
                await Seeder.SeedAsync(db);
                await Seeder.UpsertGlobalAdminsAsync(db, "QuanTri@thu.vn; quantri@thu.vn", "Mk-ban-dau-1");
            }

            Assert.Equal(before, await db.SysUsers.AsNoTracking().OrderBy(u => u.UserCode).Select(u => u.UserCode + u.UserPassword + u.FlagSysAdmin + u.FlagActive).ToListAsync());
            Assert.True(PasswordSecurity.Verify(user, "Mk-moi-2", out _));
        }
    }

    [Fact]
    public async Task SampleApiKey_IsNeverSeeded_AndRefusedOutsideDevelopment()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var key = (await db.Orgs.SingleAsync(o => o.Id == TenantContext.DefaultOrgId)).ApiKey;
            Assert.NotEqual(TenantContext.DefaultApiKey, key);
            Assert.True(key.Length >= 32);
            Assert.True(TenantContext.AcceptsKey(key, isDevelopment: false));
        }
        Assert.False(TenantContext.AcceptsKey(TenantContext.DefaultApiKey, isDevelopment: false));
        Assert.False(TenantContext.AcceptsKey(" ", isDevelopment: true));
        Assert.True(TenantContext.AcceptsKey(TenantContext.DefaultApiKey, isDevelopment: true));
    }
}
