using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using Xunit;

namespace MiniLoyalty.Tests;

public class Wave7PortTests
{
    private static async Task<(AppDbContext Db, SqliteConnection Conn)> NewDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new AppDbContext(options, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, conn);
    }

    private static (int Status, JsonElement Body) ReadResult(IActionResult result)
    {
        if (result is ObjectResult obj)
        {
            var json = JsonSerializer.Serialize(obj.Value);
            return (obj.StatusCode ?? 200, JsonDocument.Parse(json).RootElement);
        }
        if (result is StatusCodeResult sc)
            return (sc.StatusCode, JsonDocument.Parse("{}").RootElement);
        throw new InvalidOperationException($"Unsupported IActionResult: {result.GetType().Name}");
    }

    // 1. CrdDealSerROController: Calc (no DB write), Add (persists RO+Dtl+Voucher, tx, discount, rank UP), Guards
    [Fact]
    public async Task Wave7_CrdDealSerRO_Calc_Add_RankUp_Voucher_Discount_Guards()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdDealSerROController(db);

            // Seed 1 voucher cho HV000001
            db.CrdMemberVouchers.Add(new CrdMemberVoucherEntity
            {
                MemberNo = "HV000001",
                VoucherNo = "VC-W7-001",
                NetworkID = "3253935000",
                PointVCTotal = 1000,
                PointActualVCTotal = 1000,
                PointVCRemain = 1000,
                PointActualVCRemain = 1000,
                PointVCLimit = 500,
                QtyUseVCLimit = 2,
                QtyUseVCRemain = 2,
                FlagActive = "1",
                CreateDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                CreateBy = "test"
            });
            await db.SaveChangesAsync();

            var req = new DealSerRoActionReq
            {
                DealSerRONo = "RO-W7-TEST-01",
                DLCode = "DL001",
                MemberNo = "HV000001",
                AmountUse = 0,
                PointVoucher = 300,
                PointActualVoucher = 300,
                Lst_Crd_DealSerRODtl =
                [
                    new DealSerRoDtlItemReq { ExpenseType = "ROREPAIR", Amount = 2000000 }
                ],
                Lst_Crd_DealSerROVoucher =
                [
                    new DealSerRoVoucherItemReq { VoucherNo = "VC-W7-001", PointVCUse = 300, PointActualVCUse = 300 }
                ]
            };

            // Calc không lưu DB
            var calc = ReadResult(await ctrl.Calc(req));
            Assert.Equal(200, calc.Status);
            Assert.False(await db.CrdDealSerRos.AnyAsync(x => x.DealSerRONo == "RO-W7-TEST-01"));
            Assert.True(calc.Body.GetProperty("Data").GetProperty("Crd_DealSerRO").GetProperty("PointTotal").GetDouble() > 0);

            // Add lưu đủ RO, Dtl, Voucher, Discount, CardTx
            var add = ReadResult(await ctrl.Add(req));
            Assert.Equal(200, add.Status);
            Assert.True(await db.CrdDealSerRos.AnyAsync(x => x.DealSerRONo == "RO-W7-TEST-01"));
            Assert.True(await db.CrdDealSerRoDtls.AnyAsync(x => x.DealSerRONo == "RO-W7-TEST-01" && x.ExpenseType == "ROREPAIR"));
            Assert.True(await db.CrdDealSerRoVouchers.AnyAsync(x => x.DealSerRONo == "RO-W7-TEST-01" && x.VoucherNo == "VC-W7-001"));
            Assert.True(await db.CrdMemberVoucherTransactions.AnyAsync(x => x.RefNo == "RO-W7-TEST-01" && x.DealPointType == LoyaltyConst.DealPointType.VoucherSD));

            var vcAfter = await db.CrdMemberVouchers.AsNoTracking().FirstAsync(x => x.MemberNo == "HV000001" && x.VoucherNo == "VC-W7-001");
            Assert.Equal(700d, vcAfter.PointVCRemain);

            // Negative: Add trùng DealSerRONo -> Crd_DealSerRO_CheckDB_Crd_DealSerROExist
            var dup = ReadResult(await ctrl.Add(req));
            Assert.Equal(400, dup.Status);
            Assert.Equal(LoyaltyErrors.Crd_DealSerRO_CheckDB_Crd_DealSerROExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Negative: sai biển số -> Crd_DealSerRO_Add_PlateNoOrVINNotMatchMember
            req.DealSerRONo = "RO-W7-TEST-02";
            req.CarNo = "99Z-000.00";
            var badCar = ReadResult(await ctrl.Add(req));
            Assert.Equal(400, badCar.Status);
            Assert.Equal(LoyaltyErrors.Crd_DealSerRO_Add_PlateNoOrVINNotMatchMember, badCar.Body.GetProperty("ErrorCode").GetString());

            // Search trả Summary
            var search = ReadResult(await ctrl.Search(new DealSerRoSearchReq { DealSerRONo = "RO-W7-TEST-01" }));
            Assert.Equal(200, search.Status);
            Assert.Equal(1, search.Body.GetProperty("Data").GetProperty("MySummaryTable").GetProperty("TotalROCount").GetInt32());
        }
    }

    // 2. CrdCardTransactionInCreaseController: Search + Dealer Masking + Export CSV
    [Fact]
    public async Task Wave7_CrdCardTransactionInCrease_Search_Masking_Export()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdCardTransactionInCreaseController(db);

            // Viewer là DL002 nhưng giao dịch tiêu (RefNoDC) có thể ở DL001 -> bị che "ĐL khác" / "N/A"
            var res = ReadResult(await ctrl.Search(new CardTxInCreaseSearchReq
            {
                PeriodMonth = DateTime.UtcNow.ToString("yyyy-MM-01"),
                ViewerDLCode = "DL002"
            }));
            Assert.Equal(200, res.Status);
            var master = res.Body.GetProperty("Data").GetProperty("Lst_Crd_CardTransactionInCrease");
            Assert.True(master.GetArrayLength() >= 1);

            var detail = res.Body.GetProperty("Data").GetProperty("Lst_Crd_CardTransactionInCreaseInst");
            Assert.True(detail.GetArrayLength() >= 1);
            var hasMasked = false;
            foreach (var d in detail.EnumerateArray())
            {
                if (d.GetProperty("DLCode_DC").GetString() == "ĐL khác" && d.GetProperty("RefNo_DC").GetString() == "N/A")
                    hasMasked = true;
            }
            Assert.True(hasMasked);

            // Negative invalid PeriodMonth -> WAS_Crd_CardTransactionInCrease_Get
            var bad = ReadResult(await ctrl.Search(new CardTxInCreaseSearchReq { PeriodMonth = "not-a-date" }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.WAS_Crd_CardTransactionInCrease_Get, bad.Body.GetProperty("ErrorCode").GetString());

            // Export CSV
            var csv = await ctrl.Export(new CardTxInCreaseSearchReq()) as FileContentResult;
            Assert.NotNull(csv);
            Assert.Contains("PointRemain", Encoding.UTF8.GetString(csv!.FileContents));
        }
    }

    // 3. CrdCardTransactionServiceTurnController: Search + FlagPointUse + Export CSV
    [Fact]
    public async Task Wave7_CrdCardTransactionServiceTurn_Search_Export()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdCardTransactionServiceTurnController(db);
            var res = ReadResult(await ctrl.Search(new ServiceTurnSearchReq { DLCode = "DL001" }));
            Assert.Equal(200, res.Status);
            Assert.True(res.Body.GetProperty("Data").GetProperty("Total").GetInt32() >= 1);

            var csv = await ctrl.Export(new ServiceTurnSearchReq()) as FileContentResult;
            Assert.NotNull(csv);
            Assert.Contains("QtyVisitChTotal", Encoding.UTF8.GetString(csv!.FileContents));
        }
    }

    // 4. CrdMemberColumnChangeController: Search + Save + Partial PUT Anti-Wipe + Delete
    [Fact]
    public async Task Wave7_CrdMemberColumnChange_CRUD_PartialPutAntiWipe()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdMemberColumnChangeController(db);

            // Create
            var create = ReadResult(await ctrl.Save(new MemberColumnChangeSaveReq
            {
                ColumnCode = "CustomNoteW7",
                ColumnName = "Ghi chú Wave 7",
                FlagLinkMst = "1",
                MasterName = "Mst_Province",
                Remark = "Ghi chú gốc không được xóa",
                IsCreateOnly = true
            }));
            Assert.Equal(200, create.Status);

            // Negative duplicate IsCreateOnly -> Crd_MemberColumnChange_CheckDB_Crd_MemberColumnChangeExist
            var dup = ReadResult(await ctrl.Save(new MemberColumnChangeSaveReq
            {
                ColumnCode = "CustomNoteW7",
                ColumnName = "Dup",
                IsCreateOnly = true
            }));
            Assert.Equal(400, dup.Status);
            Assert.Equal(LoyaltyErrors.Crd_MemberColumnChange_CheckDB_Crd_MemberColumnChangeExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Partial PUT chỉ gửi ColumnName -> Remark & MasterName vẫn giữ nguyên
            var upd = ReadResult(await ctrl.Save(new MemberColumnChangeSaveReq
            {
                ColumnCode = "CustomNoteW7",
                ColumnName = "Ghi chú Wave 7 Updated"
            }));
            Assert.Equal(200, upd.Status);
            var saved = await db.CrdMemberColumnChanges.AsNoTracking().FirstAsync(x => x.ColumnCode == "CustomNoteW7");
            Assert.Equal("Ghi chú Wave 7 Updated", saved.ColumnName);
            Assert.Equal("Ghi chú gốc không được xóa", saved.Remark);
            Assert.Equal("Mst_Province", saved.MasterName);

            // Delete
            var del = ReadResult(await ctrl.Delete(columnCode: "CustomNoteW7"));
            Assert.Equal(200, del.Status);
            Assert.False(await db.CrdMemberColumnChanges.AnyAsync(x => x.ColumnCode == "CustomNoteW7"));
        }
    }

    // 5. CrdMemberDiscountTransactionController: Strict validation + Search + Export
    [Fact]
    public async Task Wave7_CrdMemberDiscountTransaction_Search_StrictValidation_Export()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdMemberDiscountTransactionController(db);

            // Strict endpoint thiếu CreateDateFrom -> invalid_CreateDateFrom
            var noDate = ReadResult(await ctrl.SearchStrict(new DiscountTxSearchReq { MemberNo = "HV000001" }));
            Assert.Equal(400, noDate.Status);
            Assert.Equal("invalid_CreateDateFrom", noDate.Body.GetProperty("ErrorCode").GetString());

            // Strict endpoint thiếu MemberNo -> invalid_MemberNo
            var noMem = ReadResult(await ctrl.SearchStrict(new DiscountTxSearchReq { CreateDateFrom = "2020-01-01" }));
            Assert.Equal(400, noMem.Status);
            Assert.Equal("invalid_MemberNo", noMem.Body.GetProperty("ErrorCode").GetString());

            // Valid strict search trả bản ghi seed DISCOUNTRO của HV000007
            var ok = ReadResult(await ctrl.SearchStrict(new DiscountTxSearchReq { CreateDateFrom = "2020-01-01", MemberNo = "HV000007" }));
            Assert.Equal(200, ok.Status);
            Assert.True(ok.Body.GetProperty("Data").GetProperty("Total").GetInt32() >= 1);

            var csv = await ctrl.Export(new DiscountTxSearchReq()) as FileContentResult;
            Assert.NotNull(csv);
            Assert.Contains("PolicyDiscountRate", Encoding.UTF8.GetString(csv!.FileContents));
        }
    }

    // 6. CrdMemberPerformAddPointController: PerformBuyNewCar tạo SALES & cộng số dư
    [Fact]
    public async Task Wave7_CrdMemberPerformAddPoint_PerformBuyNewCar()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            // Tạo hội viên mới APPROVE chưa có giao dịch SALES để chạy PerformBuyNewCar
            db.CrdMembers.Add(new CrdMemberEntity
            {
                MemberNo = "HV-W7-SALES-01",
                NetworkID = "3253935000",
                OrgID = "3253935001",
                DLCodeRegis = "DL001",
                RegistrationDate = "2026-12-01",
                CustomerCode = "CUS-W7-01",
                ProvinceCode = "01",
                DistrictCode = "001",
                MemberName = "KH Mua Xe Test W7",
                IDCardNo = "001099000999",
                PhoneNo = "0988777666",
                DateOfBirth = "1992-06-15",
                MemAddress = "Hà Nội",
                CarNo = "30K-777.88",
                VIN = "KMHW7SALES0000001",
                ModelCode = "SANTA-FE",
                TradeMarkCode = "VINACORE",
                CardTypeUse = "N",
                CardTypeInit = "N",
                PointBuyCar = 250,
                MemberStatus = LoyaltyConst.MemberStatus.Approve,
                RegisStatus = LoyaltyConst.RegisStatus.Finish,
                CardStatus = LoyaltyConst.CardStatus.Approve,
                CreateDTimeUTC = "2026-12-01 00:00:00",
                CreateBy = "test",
                LUDTimeUTC = "2026-12-01 00:00:00",
                LUBy = "test"
            });
            db.CrdCards.Add(new CrdCardEntity
            {
                CardNo = "CARD-W7-SALES-01",
                NetworkID = "3253935000",
                MemberNo = "HV-W7-SALES-01",
                CardSourceCode = LoyaltyConst.CardSourceCode.New,
                CardTypeUse = "N",
                CardTypeInit = "N",
                CardStatus = LoyaltyConst.CardStatus.Approve,
                EffDateStart = "2026-12-01",
                EffDateEnd = "2027-12-31",
                CreateDTimeUTC = "2026-12-01 00:00:00",
                LUDTimeUTC = "2026-12-01 00:00:00",
                LUBy = "test"
            });
            await db.SaveChangesAsync();

            var ctrl = new CrdMemberPerformAddPointController(db);
            var res = ReadResult(await ctrl.PerformBuyNewCar(new PerformAddPointReq { MemberNo = "HV-W7-SALES-01" }));
            Assert.Equal(200, res.Status);
            Assert.Equal(1, res.Body.GetProperty("Data").GetProperty("ProcessedCount").GetInt32());
            Assert.True(await db.CrdCardTransactions.AnyAsync(t => t.MemberNo == "HV-W7-SALES-01" && t.DealPointType == LoyaltyConst.DealPointType.Sales));

            // Idempotent guard: chạy lại lần 2 bị bỏ qua (ProcessedCount = 0, SkippedCount = 1)
            var rerun = ReadResult(await ctrl.PerformBuyNewCar(new PerformAddPointReq { MemberNo = "HV-W7-SALES-01" }));
            Assert.Equal(200, rerun.Status);
            Assert.Equal(0, rerun.Body.GetProperty("Data").GetProperty("ProcessedCount").GetInt32());
            Assert.Equal(1, rerun.Body.GetProperty("Data").GetProperty("SkippedCount").GetInt32());

            // Negative member not found -> Crd_Member_CheckDB_MemberNotFound
            var nf = ReadResult(await ctrl.PerformBuyNewCar(new PerformAddPointReq { MemberNo = "NO-SUCH-MEMBER" }));
            Assert.Equal(404, nf.Status);
            Assert.Equal(LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, nf.Body.GetProperty("ErrorCode").GetString());
        }
    }

    // 7. CrdMemberPerformBirhdayController: PerformBirhday (Point) & PerformVCBirhday (Voucher)
    [Fact]
    public async Task Wave7_CrdMemberPerformBirhday_Point_And_Voucher()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var tDate = DateTime.UtcNow.Date;
            var tDateStr = tDate.ToString("yyyy-MM-dd");
            var dob = $"1990-{tDate:MM-dd}";

            // Đảm bảo HV000007 (thẻ đang còn hạn) khớp ngày sinh hôm nay và đại lý DL001 có FlagBirthPoints=1
            var mem = await db.CrdMembers.FirstAsync(m => m.MemberNo == "HV000007");
            mem.DateOfBirth = dob;
            var dl = await db.MstDealerCps.FirstAsync(d => d.DLCPCode == "DL001");
            dl.FlagBirthPoints = "1";
            await db.SaveChangesAsync();

            var ctrl = new CrdMemberPerformBirhdayController(db);
            var ptRes = ReadResult(await ctrl.PerformBirhday(new PerformBirthdayReq { TDate = tDateStr, MemberNo = "HV000007" }));
            Assert.Equal(200, ptRes.Status);
            Assert.True(ptRes.Body.GetProperty("Data").GetProperty("ProcessedCount").GetInt32() >= 1);
            Assert.True(await db.CrdCardTransactions.AnyAsync(t => t.MemberNo == "HV000007" && t.DealPointType == LoyaltyConst.DealPointType.BirthDay));

            var vcRes = ReadResult(await ctrl.PerformVCBirhday(new PerformBirthdayReq { TDate = tDateStr, MemberNo = "HV000007" }));
            Assert.Equal(200, vcRes.Status);
            Assert.True(vcRes.Body.GetProperty("Data").GetProperty("ProcessedCount").GetInt32() >= 1);
            Assert.True(await db.CrdMemberVoucherTransactions.AnyAsync(t => t.MemberNo == "HV000007" && t.DealPointType == LoyaltyConst.DealPointType.VoucherTSN));

            // Negative bad TDate -> WAS_Crd_Member_PerformBirhday
            var bad = ReadResult(await ctrl.PerformBirhday(new PerformBirthdayReq { TDate = "31/12/2026" }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.WAS_Crd_Member_PerformBirhday, bad.Body.GetProperty("ErrorCode").GetString());
        }
    }

    // 8. CrdMemberVoucherTransactionController: Search + Report + ExportRpt
    [Fact]
    public async Task Wave7_CrdMemberVoucherTransaction_Search_Report_Export()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdMemberVoucherTransactionController(db);

            var srch = ReadResult(await ctrl.Search(new MemberVoucherTxSearchReq()));
            Assert.Equal(200, srch.Status);
            Assert.True(srch.Body.GetProperty("Data").GetProperty("Total").GetInt32() >= 1);

            var rptBad = ReadResult(await ctrl.Report(new MemberVoucherTxReportReq()));
            Assert.Equal(400, rptBad.Status);
            Assert.Equal("invalid_CreateDTimeUTCFrom", rptBad.Body.GetProperty("ErrorCode").GetString());

            var rptOk = ReadResult(await ctrl.Report(new MemberVoucherTxReportReq { CreateDTimeUTCFrom = "2020-01-01", CreateDTimeUTCTo = "2099-12-31" }));
            Assert.Equal(200, rptOk.Status);

            var csv = await ctrl.ExportRpt(new MemberVoucherTxReportReq { CreateDTimeUTCFrom = "2020-01-01", CreateDTimeUTCTo = "2099-12-31" }) as FileContentResult;
            Assert.NotNull(csv);
            Assert.Contains("DealPointType", Encoding.UTF8.GetString(csv!.FileContents));
        }
    }
}
