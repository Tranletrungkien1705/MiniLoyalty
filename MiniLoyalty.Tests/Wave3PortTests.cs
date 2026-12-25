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

/// <summary>
/// Unit tests cho 6 điểm vá Audit Wave 2 (Crd_Card, Crd_CardTransaction, Crd_CardRank)
/// và toàn bộ Wave 3 (Crd_MemberVoucher, Crd_DealUsePromotion, OSInosController).
/// </summary>
public class Wave3PortTests
{
    private static async Task<(AppDbContext db, SqliteConnection conn)> NewDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, conn);
    }

    private static (int Status, JsonElement Body) ReadResult(IActionResult res)
    {
        int status = 200;
        object? val = null;
        switch (res)
        {
            case OkObjectResult ok: status = ok.StatusCode ?? 200; val = ok.Value; break;
            case BadRequestObjectResult bad: status = bad.StatusCode ?? 400; val = bad.Value; break;
            case NotFoundObjectResult nf: status = nf.StatusCode ?? 404; val = nf.Value; break;
            case ObjectResult obj: status = obj.StatusCode ?? 500; val = obj.Value; break;
        }
        var json = JsonSerializer.Serialize(val);
        return (status, JsonDocument.Parse(json).RootElement);
    }

    // =========================================================================
    // WAVE 2 AUDIT FIXES (6 ĐIỂM VÁ)
    // =========================================================================

    [Fact]
    public async Task Wave2Audit_CrdCard_ApprExceptionMemberGuards_ExactSearch_And31ColExport()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdCardController(db);

            // 1. ApprException guard: Member chưa FINISH -> RegisStatusNotMatched
            var reqRes = ReadResult(await ctrl.RequestException(new CrdCardRequestExceptionReq
            {
                CardNo = "HV000008-01", CardTypeUse = "P", DLCodeExceptionally = "DL002",
                DealerUseExceptions = ["DL002"]
            }));
            Assert.Equal(200, reqRes.Status);
            var newCardNo = reqRes.Body.GetProperty("NewCardNo").GetString()!;

            var mem = await db.CrdMembers.FirstAsync(m => m.MemberNo == "HV000008");
            mem.RegisStatus = LoyaltyConst.RegisStatus.Pending;
            await db.SaveChangesAsync();

            var badRegis = ReadResult(await ctrl.ApprException(new CrdCardActionReq { CardNo = newCardNo }));
            Assert.Equal(400, badRegis.Status);
            Assert.Equal(LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, badRegis.Body.GetProperty("ErrorCode").GetString());

            // 2. ApprException guard: Member FINISH nhưng MemberStatus = CANCEL -> MemberStatusNotMatched
            mem.RegisStatus = LoyaltyConst.RegisStatus.Finish;
            mem.MemberStatus = LoyaltyConst.MemberStatus.Cancel;
            await db.SaveChangesAsync();

            var badStatus = ReadResult(await ctrl.ApprException(new CrdCardActionReq { CardNo = newCardNo }));
            Assert.Equal(400, badStatus.Status);
            Assert.Equal(LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, badStatus.Body.GetProperty("ErrorCode").GetString());

            // 3. Search exact '=' trên MemberNo / VIN / PhoneNo (prefix ngắn không được khớp)
            var partialPhone = ReadResult(await ctrl.Search(new CrdCardSearchReq { PhoneNo = "090888" }));
            Assert.Equal(0, partialPhone.Body.GetProperty("Data").GetProperty("ItemCount").GetInt32());

            var exactPhone = ReadResult(await ctrl.Search(new CrdCardSearchReq { PhoneNo = "0908888888", CardStatus = "APPROVE" }));
            Assert.Equal(1, exactPhone.Body.GetProperty("Data").GetProperty("ItemCount").GetInt32());

            // 3b. EffDateStartFrom/To lọc theo ApproveDTimeUTC (thẻ PENDING chưa duyệt có ApproveDTimeUTC=null không khớp)
            var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            var byApprDate = ReadResult(await ctrl.Search(new CrdCardSearchReq
            {
                PhoneNo = "0908888888", EffDateStartFrom = today, EffDateStartTo = today
            }));
            Assert.Equal(1, byApprDate.Body.GetProperty("Data").GetProperty("ItemCount").GetInt32());

            // 4. Export xuất đủ 31 cột + Gender Nam/Nữ + FlagShow Active/Inactive/None
            var exp = await ctrl.Export(new CrdCardSearchReq { MemberNo = "HV000001" }) as FileContentResult;
            Assert.NotNull(exp);
            var csvText = Encoding.UTF8.GetString(exp!.FileContents);
            var lines = csvText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Assert.True(lines.Length >= 2);
            var headers = lines[0].Trim().Split(',');
            Assert.Equal(31, headers.Length);
            Assert.Contains("\"Nam\"", lines[1]);
            Assert.Contains("\"Active\"", lines[1]);
        }
    }

    [Fact]
    public async Task Wave2Audit_CrdCardTransaction_FlagPointExactAndCardExpiryGuard()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdCardTransactionController(db);

            // 1. FlagPoint = '1' lọc đúng giao dịch có tác động điểm
            var fp = ReadResult(await ctrl.Search(new CrdCardTxSearchReq { FlagPoint = "1" }));
            Assert.Equal(200, fp.Status);
            var list = fp.Body.GetProperty("Data").GetProperty("DataList");
            Assert.True(list.GetArrayLength() >= 1);
            foreach (var item in list.EnumerateArray())
                Assert.Equal("1", item.GetProperty("FlagPoint").GetString());

            // 2. Exact '=' cho MemberNo (prefix 'HV0000' không trả kết quả)
            var partialMember = ReadResult(await ctrl.Search(new CrdCardTxSearchReq { MemberNo = "HV0000" }));
            Assert.Equal(0, partialMember.Body.GetProperty("Data").GetProperty("ItemCount").GetInt32());

            // 3. Create guard hạn hiệu lực thẻ: HV000001-01 hết hạn 2026-01-31 -> InvalidEffDateEndBeforeSysDate
            var expiredTx = ReadResult(await ctrl.Create(new CrdCardTxCreateReq
            {
                CardNo = "HV000001-01", DealPointType = "POINTINCREASE", AmountChTotal = 1_000_000
            }));
            Assert.Equal(400, expiredTx.Status);
            Assert.Equal(LoyaltyErrors.Crd_Card_CheckDB_InvalidEffDateEndBeforeSysDate, expiredTx.Body.GetProperty("ErrorCode").GetString());
        }
    }

    [Fact]
    public async Task Wave2Audit_CrdCardRank_MemberGuardsAndExactFilters()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdCardRankController(db);

            // Exact '=' trên Search (prefix 'HV0000' không khớp)
            var partial = ReadResult(await ctrl.Search(new CrdCardRankSearchReq { MemberNo = "HV0000" }));
            Assert.Equal(0, partial.Body.GetProperty("Data").GetProperty("DataList").GetArrayLength());

            // Guard MemberStatus != APPROVE trên ApproveRankDown
            var mem04 = await db.CrdMembers.FirstAsync(m => m.MemberNo == "HV000004");
            mem04.MemberStatus = LoyaltyConst.MemberStatus.Cancel;
            await db.SaveChangesAsync();

            var badDown = ReadResult(await ctrl.ApproveRankDown(new CrdCardRankApproveReq { CardNo = "HV000004-01" }));
            Assert.Equal(400, badDown.Status);
            Assert.Equal(LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, badDown.Body.GetProperty("ErrorCode").GetString());
        }
    }

    // =========================================================================
    // WAVE 3 TESTS: 1. Crd_MemberVoucher & Crd_MemberVoucherTransaction
    // =========================================================================

    [Fact]
    public async Task Wave3_MemberVoucher_Issue_Get_Use_PartialUpdate_And_Report()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdMemberVoucherController(db);

            // 1. Guard WA_OSCarSv_Crd_MemberVoucher_Get với hội viên không tồn tại -> 404
            var notFound = ReadResult(await ctrl.WA_OSCarSv_Crd_MemberVoucher_Get(new MemberVoucherGetReq { MemberNo = "HV999999" }));
            Assert.Equal(404, notFound.Status);
            Assert.Equal(LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, notFound.Body.GetProperty("ErrorCode").GetString());

            // 2. Issue voucher mới (VOUCHERXM) cho HV000007
            var memBefore = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000007");
            var issueRes = ReadResult(await ctrl.Issue(new MemberVoucherIssueReq
            {
                MemberNo = "HV000007",
                VoucherNo = "VC-W3-TEST-01",
                PointVCTotal = 1200,
                PointVCLimit = 600,
                QtyUseVCLimit = 2,
                DLCode = "DL001"
            }));
            Assert.Equal(200, issueRes.Status);
            Assert.Equal("VC-W3-TEST-01", issueRes.Body.GetProperty("VoucherNo").GetString());

            var memAfterIssue = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000007");
            Assert.Equal((memBefore.PointVoucher ?? 0) + 1200, memAfterIssue.PointVoucher);

            // 3. Guard Use vượt PointVCLimit (600) -> 400 InvalidPointUseOrInvalidQtyUseOrVoucherExpire
            var overLimit = ReadResult(await ctrl.Use(new MemberVoucherUseReq
            {
                MemberNo = "HV000007", VoucherNo = "VC-W3-TEST-01", PointUse = 700
            }));
            Assert.Equal(400, overLimit.Status);
            Assert.Equal(LoyaltyErrors.Crd_MemberVoucherTransaction_Perform_InvalidPointUseOrInvalidQtyUseOrVoucherExpire,
                overLimit.Body.GetProperty("ErrorCode").GetString());

            // 4. Use hợp lệ 500đ -> trừ PointVCRemain (700), QtyUseVCRemain (1), tạo VOUCHERSD + RptPE_MemberVoucherDeCreaseInst
            var useOk = ReadResult(await ctrl.Use(new MemberVoucherUseReq
            {
                MemberNo = "HV000007", VoucherNo = "VC-W3-TEST-01", PointUse = 500, RefNo = "RO-W3-001", DLCode = "DL001"
            }));
            Assert.Equal(200, useOk.Status);
            Assert.Equal(700, useOk.Body.GetProperty("PointVCRemain").GetDouble());
            var dcAutoId = useOk.Body.GetProperty("AutoId").GetInt64();

            var dist = await db.RptPeMemberVoucherDeCreaseInsts.AsNoTracking()
                .FirstOrDefaultAsync(x => x.RefNoDC == dcAutoId && x.VoucherNo == "VC-W3-TEST-01");
            Assert.NotNull(dist);
            Assert.Equal(-500, dist!.PointDeCrease);

            // 5. Partial Update chỉ đổi PointVCLimit=400 -> không wipe PointVCRemain/PointExpireDate
            var vcBeforeUpd = await db.CrdMemberVouchers.AsNoTracking().FirstAsync(v => v.VoucherNo == "VC-W3-TEST-01");
            var upd = ReadResult(await ctrl.Update(new MemberVoucherUpdateReq
            {
                MemberNo = "HV000007", VoucherNo = "VC-W3-TEST-01", PointVCLimit = 400
            }));
            Assert.Equal(200, upd.Status);
            var vcAfterUpd = await db.CrdMemberVouchers.AsNoTracking().FirstAsync(v => v.VoucherNo == "VC-W3-TEST-01");
            Assert.Equal(400, vcAfterUpd.PointVCLimit);
            Assert.Equal(vcBeforeUpd.PointVCRemain, vcAfterUpd.PointVCRemain);
            Assert.Equal(vcBeforeUpd.PointExpireDate, vcAfterUpd.PointExpireDate);

            // 6. Report guard thiếu CreateDTimeUTCFrom -> 400 invalid_CreateDTimeUTCFrom
            var badRpt = ReadResult(await ctrl.Report(new MemberVoucherTxReportReq { CreateDTimeUTCTo = "2027-01-01" }));
            Assert.Equal(400, badRpt.Status);
            Assert.Equal("invalid_CreateDTimeUTCFrom", badRpt.Body.GetProperty("ErrorCode").GetString());

            // 7. ExportRpt CSV 15 cột
            var csvFile = await ctrl.ExportRpt(new MemberVoucherTxReportReq
            {
                CreateDTimeUTCFrom = "2020-01-01", CreateDTimeUTCTo = "2030-01-01", VoucherNo = "VC-W3-TEST-01"
            }) as FileContentResult;
            Assert.NotNull(csvFile);
            var csv = Encoding.UTF8.GetString(csvFile!.FileContents);
            Assert.Contains("VC-W3-TEST-01", csv);
            Assert.Equal(15, csv.Split('\n')[0].Split(',').Length);
        }
    }

    // =========================================================================
    // WAVE 3 TESTS: 2. Crd_DealUsePromotion
    // =========================================================================

    [Fact]
    public async Task Wave3_DealUsePromotion_Lookup_SaveGuards_SideEffects_And_PartialUpdate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdDealUsePromotionController(db);

            // 1. GetByMemberNo HV000007 -> có các chương trình PRM-OIL-2026, PRM-WASH-2026, PRM-CHECK-2026
            var byMem = ReadResult(await ctrl.GetByMemberNo("HV000007"));
            Assert.Equal(200, byMem.Status);
            Assert.True(byMem.Body.GetProperty("Data").GetProperty("Lst_Crd_DealUsePromotionDtl").GetArrayLength() >= 2);

            // 2. Guard Save thiếu Lst_Crd_DealUsePromotionDtl -> 400
            var emptySave = ReadResult(await ctrl.Save(new DealPromoSaveReq { CardNo = "HV000007-01", Lst_Crd_DealUsePromotionDtl = [] }));
            Assert.Equal(400, emptySave.Status);
            Assert.Equal(LoyaltyErrors.Crd_DealUsePromotion_SaveX_Input_Crd_DealUsePromotionDtlTblNotFound,
                emptySave.Body.GetProperty("ErrorCode").GetString());

            // 3. Guard Save QtyPrChTotal <= 0 -> 400 InvalidQtyPrChTotal
            var zeroQty = ReadResult(await ctrl.Save(new DealPromoSaveReq
            {
                CardNo = "HV000007-01", DLCPCode = "DL001",
                Lst_Crd_DealUsePromotionDtl = [new DealPromoDtlItemReq { PrProgramCode = "PRM-OIL-2026", QtyPrChTotal = 0 }]
            }));
            Assert.Equal(400, zeroQty.Status);
            Assert.Equal(LoyaltyErrors.Crd_DealUsePromotion_Save_Input_InvalidQtyPrChTotal, zeroQty.Body.GetProperty("ErrorCode").GetString());

            // 4. Save hợp lệ -> tạo Crd_DealUsePromotion + Crd_DealUsePromotionDtl + Crd_CardTransaction (PRPROGRAM)
            var useTime = DateTime.UtcNow.ToString("yyyy-MM-dd") + " 10:00:00";
            var saveOk = ReadResult(await ctrl.Save(new DealPromoSaveReq
            {
                DealUsePrmNo = "PRM-W3-0001",
                CardNo = "HV000007-01",
                DLCPCode = "DL001",
                UsePrmDTime = useTime,
                Remark = "Thay dầu định kỳ",
                Lst_Crd_DealUsePromotionDtl = [new DealPromoDtlItemReq { PrProgramCode = "PRM-OIL-2026", QtyPrChTotal = 1, Remark = "Lần 1" }]
            }));
            Assert.Equal(200, saveOk.Status);

            var cardTx = await db.CrdCardTransactions.AsNoTracking()
                .FirstOrDefaultAsync(t => t.RefNo == "PRM-W3-0001" && t.DealPointType == LoyaltyConst.DealPointType.PrProgram);
            Assert.NotNull(cardTx);
            Assert.Equal("PRM-OIL-2026", cardTx!.PrProgramCode);
            Assert.Equal(1, cardTx.QtyPrChTotal);

            // 5. Guard 1 lần/ngày: cùng ngày + cùng hội viên + cùng CT -> 400 QtyPrChTotalOver
            var dupSameDay = ReadResult(await ctrl.Save(new DealPromoSaveReq
            {
                DealUsePrmNo = "PRM-W3-0002",
                CardNo = "HV000007-01",
                DLCPCode = "DL001",
                UsePrmDTime = useTime,
                Lst_Crd_DealUsePromotionDtl = [new DealPromoDtlItemReq { PrProgramCode = "PRM-OIL-2026", QtyPrChTotal = 1 }]
            }));
            Assert.Equal(400, dupSameDay.Status);
            Assert.Equal(LoyaltyErrors.Crd_DealUsePromotion_Save_Input_QtyPrChTotalOver, dupSameDay.Body.GetProperty("ErrorCode").GetString());

            // 6. Partial Update chỉ đổi Remark -> giữ nguyên DLCPCode/CardNo
            var upd = ReadResult(await ctrl.Update(new DealPromoUpdateReq { DealUsePrmNo = "PRM-W3-0001", Remark = "Ghi chú mới" }));
            Assert.Equal(200, upd.Status);
            var dealAfter = await db.CrdDealUsePromotions.AsNoTracking().FirstAsync(d => d.DealUsePrmNo == "PRM-W3-0001");
            Assert.Equal("Ghi chú mới", dealAfter.Remark);
            Assert.Equal("DL001", dealAfter.DLCPCode);
            Assert.Equal("HV000007-01", dealAfter.CardNo);
        }
    }

    // =========================================================================
    // WAVE 3 TESTS: 3. OSInosController
    // =========================================================================

    [Fact]
    public async Task Wave3_OSInos_Packages_Org_License_VerifyEmail_OrderLifecycle()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new OSInosController(db);

            // 1. Packages & Solutions
            var pkgs = ReadResult(await ctrl.WA_OS_Inos_Package_Get());
            Assert.Equal(200, pkgs.Status);
            Assert.True(pkgs.Body.GetProperty("Data").GetProperty("Lst_OS_Inos_Package").GetArrayLength() >= 2);

            var sol = ReadResult(await ctrl.WA_OS_Inos_OrgSolution_GetAndSave());
            Assert.Equal(200, sol.Status);
            Assert.True(sol.Body.GetProperty("Data").GetProperty("Lst_OS_Inos_OrgSolution").GetArrayLength() >= 1);

            // 2. Guard Org_Create thiếu Name -> 400
            var badOrg = ReadResult(await ctrl.WA_OS_Inos_Org_Create(new OsInosOrgCreateReq { Name = "" }));
            Assert.Equal(400, badOrg.Status);

            var newOrg = ReadResult(await ctrl.WA_OS_Inos_Org_Create(new OsInosOrgCreateReq
            {
                Name = "Hyundai Long Biên", Email = "lb@hyundai.vn", PhoneNo = "0988777666"
            }));
            Assert.Equal(200, newOrg.Status);
            var orgId = newOrg.Body.GetProperty("Data").GetProperty("Lst_OS_Inos_Org")[0].GetProperty("Id").GetInt64();

            // 3. Verify Email sai mã -> 400; đúng mã -> Verified = true
            var sendCode = ReadResult(await ctrl.WA_OS_Inos_SendEmailVerificationEmail(new OsInosVerifyEmailReq { Email = "lb@hyundai.vn", Code = "111111x" }));
            Assert.Equal(200, sendCode.Status);
            var code = (await db.OsInosUsers.AsNoTracking().SingleAsync(u => u.Email == "lb@hyundai.vn")).VerificationCode!;
            Assert.NotEqual("111111x", code);
            Assert.DoesNotContain(code, sendCode.Body.ToString());
            Assert.DoesNotContain(code, ReadResult(await ctrl.GetUsers()).Body.ToString());

            var badVerify = ReadResult(await ctrl.WA_OS_Inos_VerifyEmail(new OsInosVerifyEmailReq { Email = "lb@hyundai.vn", Code = "000000" }));
            Assert.Equal(400, badVerify.Status);

            var okVerify = ReadResult(await ctrl.WA_OS_Inos_VerifyEmail(new OsInosVerifyEmailReq { Email = "lb@hyundai.vn", Code = code }));
            Assert.Equal(200, okVerify.Status);
            Assert.True(okVerify.Body.GetProperty("EmailVerified").GetBoolean());

            // 3b. Tạo tài khoản kèm mã bịa -> 400; không kèm mã -> tạo được nhưng email chưa xác minh
            var maBia = ReadResult(await ctrl.WA_OS_Inos_User_Create(new OsInosUserCreateReq { Name = "Mã bịa", Email = "bia@hyundai.vn", VerificationCode = "123456" }));
            Assert.Equal(400, maBia.Status);
            var khongMa = ReadResult(await ctrl.WA_OS_Inos_User_Create(new OsInosUserCreateReq { Name = "Không mã", Email = "cho@hyundai.vn" }));
            Assert.Equal(200, khongMa.Status);
            Assert.False((await db.OsInosUsers.AsNoTracking().SingleAsync(u => u.Email == "cho@hyundai.vn")).EmailVerified);

            // 4. CreateOrder với mã giảm giá HTV2026 (10%) -> giảm 10% giá gói 1 (12.000.000 -> 10.800.000) + giảm RemainQty
            var dcBefore = await db.OsInosDiscountCodes.AsNoTracking().FirstAsync(x => x.Code == "HTV2026");
            var ordRes = ReadResult(await ctrl.WA_OS_Inos_OrderService_CreateOrder(new OsInosCreateOrderReq
            {
                OrgId = orgId, PackageId = 1, DiscountCode = "HTV2026", Remark = "Mua mới"
            }));
            Assert.Equal(200, ordRes.Status);
            var orderId = ordRes.Body.GetProperty("Inos_LicOrder").GetProperty("Id").GetInt64();
            Assert.Equal(10_800_000, ordRes.Body.GetProperty("Inos_LicOrder").GetProperty("TotalCost").GetDouble());

            var dcAfter = await db.OsInosDiscountCodes.AsNoTracking().FirstAsync(x => x.Code == "HTV2026");
            Assert.Equal(dcBefore.RemainQty - 1, dcAfter.RemainQty);

            // 5. CheckOrderStatus không tồn tại -> 404; Duyệt đơn -> Approved
            var nfOrder = ReadResult(await ctrl.WA_OS_Inos_OrderService_CheckOrderStatus(999999));
            Assert.Equal(404, nfOrder.Status);

            var apprOrder = ReadResult(await ctrl.WA_OS_Inos_OrderService_CheckOrderStatus(orderId, new OsInosCheckOrderReq { ApproveStatus = "Approved" }));
            Assert.Equal(200, apprOrder.Status);
            Assert.Equal("Approved", apprOrder.Body.GetProperty("Inos_LicOrder").GetProperty("Status").GetString());
        }
    }
}
