using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;
using Xunit;

namespace MiniLoyalty.Tests;

/// <summary>Thao tác báo xong thì cơ sở dữ liệu phải đổi thật (trước đây 4 chỗ đọc AsNoTracking rồi sửa nên không lưu).</summary>
public class SavedForRealTests
{
    private static async Task<(AppDbContext db, SqliteConnection conn)> NewDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var db = Open(conn);
        await Seeder.SeedAsync(db);
        db.ChangeTracker.Clear();
        return (db, conn);
    }
    private static AppDbContext Open(SqliteConnection conn) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, new TenantContext { OrgId = TenantContext.DefaultOrgId });

    [Fact]
    public async Task TierUpgrade_CancelsOldCard_AndDoesNotRepeat()
    {
        var (db, conn) = await NewDbAsync();
        using var _ = conn;
        var card = await db.CrdCards.FirstAsync(c => c.CardStatus == LoyaltyConst.CardStatus.Approve && c.CardTypeUse == "I");
        card.PointCardRank = 1_000_000; card.QtyVisitAvail = 1_000;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var first = await new FifoPointExpiryService(db).EvaluateAndSyncTiersAsync(true, card.MemberNo, "test");
        Assert.True(first.UpgradedCount >= 1);
        using var check = Open(conn);
        Assert.Equal(LoyaltyConst.CardStatus.Cancel, (await check.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == card.CardNo)).CardStatus);

        var again = await new FifoPointExpiryService(check).EvaluateAndSyncTiersAsync(true, card.MemberNo, "test");
        Assert.Equal(0, again.UpgradedCount);
    }

    [Fact]
    public async Task BatchVoucher_AddsToMemberVoucherBalance()
    {
        var (db, conn) = await NewDbAsync();
        using var _ = conn;
        var m = await db.CrdMembers.AsNoTracking().FirstAsync(x => x.RegisStatus == LoyaltyConst.RegisStatus.Finish && x.MemberStatus == LoyaltyConst.MemberStatus.Approve);
        var res = await new CrdMemberVoucherController(db).BatchIssue(new BatchVoucherIssueReq { MemberNos = [m.MemberNo], PointVCTotal = 300 });
        Assert.IsType<OkObjectResult>(res);
        Assert.Equal((m.PointVoucher ?? 0) + 300, (await Open(conn).CrdMembers.FirstAsync(x => x.MemberNo == m.MemberNo)).PointVoucher);
    }

    [Fact]
    public async Task RoVoid_MarksOriginalTransactionReversed_AndIsApprovedOnce()
    {
        var (db, conn) = await NewDbAsync();
        using var _ = conn;
        var ro = await db.CrdDealSerRos.AsNoTracking().FirstAsync(r => r.DealSerROStatus != "VOIDED" && db.CrdCardTransactions.Any(t => t.RefNo == r.DealSerRONo));
        var ctl = new EnterpriseWorkflowsController(db, new FifoPointExpiryService(db));
        Assert.IsType<OkObjectResult>(await ctl.RequestRoVoid(new RoVoidCreateReq(ro.DealSerRONo, null, null, "maker@test"), default));
        var id = await db.CrdAdjustmentRequests.Where(x => x.RefNo == ro.DealSerRONo).Select(x => x.AdjId).FirstAsync();
        Assert.IsType<OkObjectResult>(await ctl.ApproveRoVoid(new RoVoidActionReq(id, "checker@test", null), default));
        using var check = Open(conn);
        Assert.DoesNotContain(await check.CrdCardTransactions.Where(t => t.RefNo == ro.DealSerRONo).ToListAsync(), t => t.IsReversed != "1");
        Assert.IsType<BadRequestObjectResult>(await new EnterpriseWorkflowsController(check, new FifoPointExpiryService(check)).ApproveRoVoid(new RoVoidActionReq(id, "checker@test", null), default));
    }

    [Fact]
    public async Task NewRecord_AlwaysBelongsToSessionOrg_AndPointLedgerMatchesBalance()
    {
        var (db, conn) = await NewDbAsync();
        using var _ = conn;
        var svc = new LoyaltyService(db);
        var id = await svc.CreateAsync(new Member { Name = "Khách thử", OrgId = Guid.NewGuid() });
        Assert.Equal(TenantContext.DefaultOrgId, (await db.Members.FirstAsync(m => m.Id == id)).OrgId);
        await svc.EarnAsync(id, 50, PointTxType.Adjust, null, null);
        var tx = await svc.EarnAsync(id, -80, PointTxType.Adjust, null, null);
        Assert.Equal((-50, 0), (tx.Points, tx.BalanceAfter));
    }

    [Fact]
    public async Task FifoExpiry_RunsForAllMembers()
    {
        var (db, conn) = await NewDbAsync();
        using var _ = conn;
        Assert.True((await new FifoPointExpiryService(db).RunFifoExpiryAsync("2099-12-31")).Success);
    }
}
