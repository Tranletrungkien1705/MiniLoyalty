using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;
using Xunit;

namespace MiniLoyalty.Tests;

public class Phase1BWorkflowTests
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
    public async Task BrandPurge_SeededUsers_VerifyWithAdminAt123()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var admin = await db.SysUsers.AsNoTracking().FirstAsync(u => u.UserCode == "admin@htv.vn");
            Assert.True(PasswordSecurity.Verify(admin, "Admin@123", out _));
            Assert.False(PasswordSecurity.Verify(admin, "WrongPass@123", out _));
        }
    }

    [Fact]
    public async Task FifoPointExpiryEngine_AllocatesFifo_ExpiresExpiredBatch_AndReversesTxWithDebt()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var member = await db.CrdMembers.FirstAsync(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve);
            var card = await db.CrdCards.FirstAsync(c => c.MemberNo == member.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve);

            var initAvail = member.PointAvail ?? 0;
            // Add two positive batches with different expiry dates and one consumption decrease
            var b1 = new CrdCardTransactionEntity
            {
                RefNo = "FIFO-B1", NetworkID = member.NetworkID, OrgID = member.OrgID, DLCode = member.DLCodeRegis,
                MemberNo = member.MemberNo, CardNo = card.CardNo, CardSourceCode = card.CardSourceCode,
                CardTypeUse = card.CardTypeUse, CardTypeInit = card.CardTypeInit,
                DealPointType = LoyaltyConst.DealPointType.Consumption,
                EffDateStart = "2024-01-01", EffDateEnd = "2026-12-31",
                PointChTotal = 100, AmountChTotal = 100000, PointExpiryDTime = "2025-06-30",
                CreateDTimeUTC = "2024-01-10 00:00:00", CreateBy = "TEST", LUDTimeUTC = "2024-01-10 00:00:00", LUBy = "TEST"
            };
            var b2 = new CrdCardTransactionEntity
            {
                RefNo = "FIFO-B2", NetworkID = member.NetworkID, OrgID = member.OrgID, DLCode = member.DLCodeRegis,
                MemberNo = member.MemberNo, CardNo = card.CardNo, CardSourceCode = card.CardSourceCode,
                CardTypeUse = card.CardTypeUse, CardTypeInit = card.CardTypeInit,
                DealPointType = LoyaltyConst.DealPointType.Consumption,
                EffDateStart = "2024-01-01", EffDateEnd = "2026-12-31",
                PointChTotal = 80, AmountChTotal = 80000, PointExpiryDTime = "2029-12-31",
                CreateDTimeUTC = "2024-02-10 00:00:00", CreateBy = "TEST", LUDTimeUTC = "2024-02-10 00:00:00", LUBy = "TEST"
            };
            member.PointAvail = initAvail + 180;
            card.PointAvail = initAvail + 180;
            db.CrdCardTransactions.AddRange(b1, b2);
            await db.SaveChangesAsync();

            var svc = new FifoPointExpiryService(db);
            var run = await svc.RunFifoExpiryAsync(cutoffDate: "2026-01-01", memberNo: member.MemberNo, actor: "TEST");
            Assert.True(run.Success);
            Assert.True(run.ExpiredBatchCount >= 1);
            Assert.True(run.TotalExpiredPoints >= 100);
            Assert.Contains(await db.CrdCardTransactions.AsNoTracking().ToListAsync(),
                t => t.MemberNo == member.MemberNo && t.DealPointType == LoyaltyConst.DealPointType.PointExpiry && (t.PointChTotal ?? 0) < 0);

            // Reversal test that pushes into negative balance -> PointDebtBalance > 0
            member.PointAvail = 20;
            card.PointAvail = 20;
            await db.SaveChangesAsync();

            var (ok, err, revId, newAvail, debt) = await svc.ReverseTransactionAsync(b2.AutoId, "Hoàn tác test", "admin@htv.vn");
            Assert.True(ok, err);
            Assert.NotNull(revId);
            Assert.Equal(0, newAvail);
            Assert.Equal(60, debt);
        }
    }

    [Fact]
    public async Task TierSyncAndUpgrade_SyncsCardAndMember_AndCreatesRankHistory()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var member = await db.CrdMembers.FirstAsync(m => m.CardTypeUse == "I" && m.MemberStatus == LoyaltyConst.MemberStatus.Approve);
            var card = await db.CrdCards.FirstAsync(c => c.MemberNo == member.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve);

            // Intentionally set card out of sync with member and above Silver threshold
            card.PointCardRank = 15000;
            card.QtyVisitAvail = 10;
            member.PointCardRank = 100;
            member.QtyVisitAvail = 1;
            await db.SaveChangesAsync();

            var svc = new FifoPointExpiryService(db);
            var res = await svc.EvaluateAndSyncTiersAsync(applyUpgrades: true, memberNo: member.MemberNo, actor: "admin@htv.vn");
            Assert.True(res.Success);
            Assert.True(res.SyncedCards >= 1);
            Assert.True(res.UpgradedCount >= 1);

            var updatedMember = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == member.MemberNo);
            Assert.NotEqual("I", updatedMember.CardTypeUse);
            Assert.True(await db.CrdCardRanks.AsNoTracking().AnyAsync(r => r.FunctionName == "TierRuleEvalSync"));
        }
    }

    [Fact]
    public async Task RoSettlement_IdempotencyKey_And_MakerCheckerVoidReversal()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var member = await db.CrdMembers.FirstAsync(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve && m.RegisStatus == LoyaltyConst.RegisStatus.Finish);
            var card = await db.CrdCards.FirstAsync(c => c.MemberNo == member.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve);
            card.EffDateStart = "2020-01-01";
            card.EffDateEnd = "2099-12-31";
            card.PointAvail = 500;
            member.PointAvail = 500;
            await db.SaveChangesAsync();

            var roCtrl = new CrdDealSerROController(db);
            var req = new DealSerRoActionReq
            {
                DealSerRONo = "RO-IDEM-9001",
                IdempotencyKey = "KEY-RO-IDEM-9001",
                DLCode = member.DLCodeRegis,
                MemberNo = member.MemberNo,
                CardNo = card.CardNo,
                AmountUse = 0,
                Lst_Crd_DealSerRODtl = [new DealSerRoDtlItemReq { ExpenseType = "ROREPAIR", Amount = 2000000 }]
            };

            var res1 = await roCtrl.Add(req) as OkObjectResult;
            Assert.NotNull(res1);
            var pointsAfterFirst = (await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == member.MemberNo)).PointAvail ?? 0;
            Assert.True(pointsAfterFirst > 500);

            // Second call with same IdempotencyKey -> replay without double posting
            var res2 = await roCtrl.Add(req) as OkObjectResult;
            Assert.NotNull(res2);
            var json2 = System.Text.Json.JsonSerializer.Serialize(res2!.Value);
            Assert.Contains("IsDuplicateReplay", json2);
            var pointsAfterSecond = (await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == member.MemberNo)).PointAvail ?? 0;
            Assert.Equal(pointsAfterFirst, pointsAfterSecond);

            // Maker submits Void request
            var wfCtrl = new EnterpriseWorkflowsController(db, new FifoPointExpiryService(db));
            var voidReqRes = await wfCtrl.RequestRoVoid(new RoVoidCreateReq("RO-IDEM-9001", "ERR_BILLING", "Sai hóa đơn", "maker@dl001.vn"), CancellationToken.None) as OkObjectResult;
            Assert.NotNull(voidReqRes);
            var adj = await db.CrdAdjustmentRequests.AsNoTracking().FirstAsync(x => x.RefNo == "RO-IDEM-9001");

            // Self-approval by Maker -> 403 Forbidden
            var selfApprove = await wfCtrl.ApproveRoVoid(new RoVoidActionReq(adj.AdjId, "maker@dl001.vn", "Self"), CancellationToken.None) as ObjectResult;
            Assert.NotNull(selfApprove);
            Assert.Equal(403, selfApprove!.StatusCode);

            // Checker approves Void -> Reverses earned points back to 500
            var checkerApprove = await wfCtrl.ApproveRoVoid(new RoVoidActionReq(adj.AdjId, "checker@htv.vn", "Duyệt hủy"), CancellationToken.None) as OkObjectResult;
            Assert.NotNull(checkerApprove);

            var roAfterVoid = await db.CrdDealSerRos.AsNoTracking().FirstAsync(r => r.DealSerRONo == "RO-IDEM-9001");
            Assert.Equal("VOIDED", roAfterVoid.DealSerROStatus);
            Assert.Equal("VOIDED", roAfterVoid.ApprovalStatus);

            var pointsAfterVoid = (await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == member.MemberNo)).PointAvail ?? 0;
            Assert.Equal(500, pointsAfterVoid);
        }
    }

    [Fact]
    public async Task BatchVoucher_And_BiLiabilityAndPeriodClearing_And_PdfSharpExport()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var vcCtrl = new CrdMemberVoucherController(db);
            var batchRes = await vcCtrl.BatchIssue(new BatchVoucherIssueReq
            {
                PointVCTotal = 300,
                PointVCLimit = 300,
                QtyUseVCLimit = 1,
                PrmVoucherCode = "PRM-TEST-BATCH"
            }) as OkObjectResult;
            Assert.NotNull(batchRes);

            var biSvc = new LoyaltyBiService(db);
            var biCtrl = new BiAnalyticsController(db, biSvc);
            var clearingRes = await biCtrl.RunPeriodClearing(new RunPeriodClearingReq("2026-12"), CancellationToken.None) as OkObjectResult;
            Assert.NotNull(clearingRes);

            var report = await biSvc.GetLiabilityAndRedemptionAsync("2026-12");
            Assert.True(report.Success);
            Assert.True(report.TotalMembers > 0);
            Assert.True(report.GrossPointLiabilityVnd >= 0);
            Assert.NotEmpty(report.ByDealer);

            var expSvc = new LoyaltyExportService(db);
            var xlsx = await expSvc.ExportLoyaltyXlsxAsync();
            Assert.Equal(new byte[] { (byte)'P', (byte)'K', 0x03, 0x04 }, xlsx[..4]);
            using var ms = new MemoryStream(xlsx);
            using var wb = new XLWorkbook(ms);
            Assert.Equal(3, wb.Worksheets.Count);

            var pdf = await expSvc.ExportLoyaltyPdfAsync();
            Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));
        }
    }
}
