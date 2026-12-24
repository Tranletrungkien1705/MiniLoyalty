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
/// Unit tests cho 6 điểm vá Audit Wave 3 (CrdMemberVoucher, CrdDealUsePromotion, OSInos)
/// và toàn bộ Wave 4 (RptPeriodSummary, SysUser, CrdMemberChangeInfo).
/// </summary>
public class Wave4PortTests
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
    // WAVE 3 AUDIT FIXES (6 ĐIỂM VÁ)
    // =========================================================================

    [Fact]
    public async Task Wave3Audit_CrdMemberVoucher_PointActualDeCrease_And_ExportRptJoin()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdMemberVoucherController(db);
            var issue = ReadResult(await ctrl.Issue(new MemberVoucherIssueReq
            {
                MemberNo = "HV000007", VoucherNo = "VC-W4-AUDIT-01",
                PointVCTotal = 1000, PointVCLimit = 500, QtyUseVCLimit = 3, DLCode = "DL001"
            }));
            Assert.Equal(200, issue.Status);

            var use = ReadResult(await ctrl.Use(new MemberVoucherUseReq
            {
                MemberNo = "HV000007", VoucherNo = "VC-W4-AUDIT-01", PointUse = 250, RefNo = "RO-AUD-01", DLCode = "DL001"
            }));
            Assert.Equal(200, use.Status);
            var dcAutoId = use.Body.GetProperty("AutoId").GetInt64();

            // 1. PointActualDeCrease = -250
            var dist = await db.RptPeMemberVoucherDeCreaseInsts.AsNoTracking()
                .FirstOrDefaultAsync(x => x.RefNoDC == dcAutoId);
            Assert.NotNull(dist);
            Assert.Equal(-250, dist!.PointDeCrease);
            Assert.Equal(-250, dist.PointActualDeCrease);

            // 2. ExportRpt lọc theo VoucherNo qua RptPE_MemberVoucherDeCreaseInst -> chỉ lấy dòng VOUCHERSD
            var csvAll = await ctrl.ExportRpt(new MemberVoucherTxReportReq
            {
                CreateDTimeUTCFrom = "2020-01-01", CreateDTimeUTCTo = "2030-01-01", RefNo = "VC-W4-AUDIT-01"
            }) as FileContentResult;
            Assert.NotNull(csvAll);
            var csvXm = Encoding.UTF8.GetString(csvAll!.FileContents);
            var xmLine = csvXm.Split('\n', StringSplitOptions.RemoveEmptyEntries)[1];
            // Cột 12 (index 11) của dòng VOUCHERXM phải rỗng ""
            Assert.Equal("\"\"", xmLine.Split(',')[11].Trim());

            var csvSdFile = await ctrl.ExportRpt(new MemberVoucherTxReportReq
            {
                CreateDTimeUTCFrom = "2020-01-01", CreateDTimeUTCTo = "2030-01-01", VoucherNo = "VC-W4-AUDIT-01"
            }) as FileContentResult;
            Assert.NotNull(csvSdFile);
            var csvSd = Encoding.UTF8.GetString(csvSdFile!.FileContents);
            Assert.Contains("VOUCHERSD", csvSd);
            Assert.DoesNotContain("VOUCHERXM", csvSd);
        }
    }

    [Fact]
    public async Task Wave3Audit_DealUsePromotion_FlagShow_ExpiryGuard_And_DealerSpecGuard()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdDealUsePromotionController(db);

            // 3. FlagShow = "1" khi đang trong hạn hiệu lực
            var byMem = ReadResult(await ctrl.GetByMemberNo("HV000007"));
            Assert.Equal(200, byMem.Status);
            var firstDtl = byMem.Body.GetProperty("Data").GetProperty("Lst_Crd_DealUsePromotionDtl")[0];
            Assert.Equal("1", firstDtl.GetProperty("FlagShow").GetString());

            // 4a. Guard hiệu lực ngày -> 400 Mst_BirthPolicy_CheckDB_FlagShowNotMatched
            db.MstPromotionPrograms.Add(new MstPromotionProgramEntity
            {
                PrProgramCode = "PRM-EXPIRED", NetworkID = "3253935000", OrgID = "3253935000",
                PrProgramName = "CT Đã Hết Hạn", EffDateStart = "2020-01-01", EffDateEnd = "2020-12-31",
                FlagActive = "1", FlagAllDL = "1"
            });
            db.MstPromotionProgramDtls.Add(new MstPromotionProgramDtlEntity
            {
                PrProgramCode = "PRM-EXPIRED", CardType = "G", NetworkID = "3253935000", OrgID = "3253935000", Qty = 2, FlagActive = "1"
            });
            await db.SaveChangesAsync();

            var expiredRes = ReadResult(await ctrl.Save(new DealPromoSaveReq
            {
                CardNo = "HV000007-01", DLCPCode = "DL001",
                Lst_Crd_DealUsePromotionDtl = [new DealPromoDtlItemReq { PrProgramCode = "PRM-EXPIRED", QtyPrChTotal = 1 }]
            }));
            Assert.Equal(400, expiredRes.Status);
            Assert.Equal(LoyaltyErrors.Mst_BirthPolicy_CheckDB_FlagShowNotMatched, expiredRes.Body.GetProperty("ErrorCode").GetString());

            // 4b. Guard đại lý ngoài Mst_PromotionProgramSpec khi FlagAllDL != "1" (PRM-WASH-2026 chỉ cho DL001, DL002; DL003 active nhưng ngoài Spec)
            var outSpec = ReadResult(await ctrl.Save(new DealPromoSaveReq
            {
                CardNo = "HV000007-01", DLCPCode = "DL003",
                Lst_Crd_DealUsePromotionDtl = [new DealPromoDtlItemReq { PrProgramCode = "PRM-WASH-2026", QtyPrChTotal = 1 }]
            }));
            Assert.Equal(400, outSpec.Status);
            Assert.Equal(LoyaltyErrors.Crd_DealUsePromotion_Save, outSpec.Body.GetProperty("ErrorCode").GetString());
        }
    }

    [Fact]
    public async Task Wave3Audit_OSInos_DiscountExpiry_IsDiscountable_And_OrgSolutionSave()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new OSInosController(db);

            // 5a. Mã giảm giá hết hạn -> 400
            db.OsInosDiscountCodes.Add(new OsInosDiscountCodeEntity
            {
                Code = "OLD2020", RemainQty = 10, DiscountType = "Amount", DiscountAmount = 100000,
                Enabled = true, EffectDateFrom = "2020-01-01", EffectDateTo = "2020-12-31"
            });
            // 5b. Gói IsDiscountable = false -> 400
            var noDiscPkg = new OsInosPackageEntity
            {
                Name = "No Discount Pkg", Price = 5000000, FlagActive = "1", IsDiscountable = false
            };
            db.OsInosPackages.Add(noDiscPkg);
            await db.SaveChangesAsync();

            var expOrd = ReadResult(await ctrl.WA_OS_Inos_OrderService_CreateOrder(new OsInosCreateOrderReq
            {
                OrgId = 1, PackageId = 1, DiscountCode = "OLD2020"
            }));
            Assert.Equal(400, expOrd.Status);
            Assert.Equal(LoyaltyErrors.Inos_OrderService_GetDiscountCode, expOrd.Body.GetProperty("ErrorCode").GetString());

            var notDiscOrd = ReadResult(await ctrl.WA_OS_Inos_OrderService_CreateOrder(new OsInosCreateOrderReq
            {
                OrgId = 1, PackageId = noDiscPkg.Id, DiscountCode = "HTV2026"
            }));
            Assert.Equal(400, notDiscOrd.Status);
            Assert.Equal(LoyaltyErrors.Inos_OrderService_GetDiscountCode, notDiscOrd.Body.GetProperty("ErrorCode").GetString());

            // 6. OrgSolution_GetAndSave nhánh Save với LicId, PackageId, Domain
            var saveSol = ReadResult(await ctrl.WA_OS_Inos_OrgSolution_GetAndSave(new OsInosOrgSolutionReq
            {
                OrgID = "3253935001", LicId = 1, PackageId = 1, Domain = "dl001.loyalty.vn", Name = "DL001 Loyalty"
            }));
            Assert.Equal(200, saveSol.Status);
            var savedSol = await db.OsInosOrgSolutions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.OrgID == "3253935001" && s.Domain == "dl001.loyalty.vn");
            Assert.NotNull(savedSol);
            Assert.Equal(1, savedSol!.PackageId);
            Assert.Equal(1, savedSol.LicId);
        }
    }

    // =========================================================================
    // WAVE 4 TESTS: 1. Rpt_PeriodSummaryController
    // =========================================================================

    [Fact]
    public async Task Wave4_RptPeriodSummary_Search_Details_Export_And_PrintGuard()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new RptPeriodSummaryController(db);
            var periodCur = DateTime.UtcNow.ToString("yyyy-MM");

            // 1. Search exact
            var s = ReadResult(await ctrl.Search("DL001", periodCur));
            Assert.Equal(200, s.Status);
            Assert.Equal(1, s.Body.GetProperty("Data").GetProperty("Lst_Rpt_PeriodSummary").GetArrayLength());

            var dtl = ReadResult(await ctrl.SearchDetail("DL001", periodCur));
            Assert.Equal(200, dtl.Status);
            Assert.True(dtl.Body.GetProperty("Data").GetProperty("Lst_Rpt_PeriodSummaryDtl").GetArrayLength() >= 1);

            var dtl01 = ReadResult(await ctrl.SearchDetail01("DL001", periodCur));
            Assert.Equal(200, dtl01.Status);
            Assert.True(dtl01.Body.GetProperty("Data").GetProperty("Lst_Rpt_PeriodSummaryDtl_01").GetArrayLength() >= 1);

            var tx = ReadResult(await ctrl.SearchTransaction("DL001", periodCur));
            Assert.Equal(200, tx.Status);
            Assert.True(tx.Body.GetProperty("Data").GetProperty("Lst_Rpt_PeriodSummary_Transaction").GetArrayLength() >= 1);

            var exc = ReadResult(await ctrl.SearchTransactionExceptionally(periodCur, "DL001"));
            Assert.Equal(200, exc.Status);
            Assert.True(exc.Body.GetProperty("Data").GetProperty("Lst_Rpt_PeriodSummary_TransactionExceptionally").GetArrayLength() >= 1);

            // 2. SearchTransactionDetail ánh xạ PointIncrease AmountChTotal = PointChRankTotal
            var txDtl = ReadResult(await ctrl.SearchTransactionDetail(null, "DL001", "POINTINCREASE", null, null));
            Assert.Equal(200, txDtl.Status);
            var txItems = txDtl.Body.GetProperty("Data").GetProperty("Lst_Crd_CardTransaction");
            Assert.True(txItems.GetArrayLength() >= 1);
            Assert.Equal(2000, txItems[0].GetProperty("AmountChTotal").GetDouble());

            // 3. SearchRptPECrdTransationDeCreaseInstPeriodDtl
            var pe = ReadResult(await ctrl.SearchRptPECrdTransationDeCreaseInstPeriodDtl("DL002", periodCur, null, null));
            Assert.Equal(200, pe.Status);
            Assert.True(pe.Body.GetProperty("Data").GetProperty("Lst_RptPE_CrdTransationDeCreaseInstPeriodDtl").GetArrayLength() >= 1);

            // 4. PrintPDFRptDtl guard không có dữ liệu -> 400 invalid_Rpt_PeriodSummaryDtl; có dữ liệu -> 200
            var badPdf = ReadResult(await ctrl.PrintPDFRptDtl("UNKNOWN_DL", "1999-01"));
            Assert.Equal(400, badPdf.Status);
            Assert.Equal(LoyaltyErrors.Rpt_PeriodSummaryDtl_Invalid, badPdf.Body.GetProperty("ErrorCode").GetString());

            var okPdf = ReadResult(await ctrl.PrintPDFRptDtl("DL001", periodCur));
            Assert.Equal(200, okPdf.Status);

            // 5. ExportExcelRpt -> CSV UTF-8
            var csvFile = await ctrl.ExportExcelRpt("DL001", periodCur) as FileContentResult;
            Assert.NotNull(csvFile);
            var csvText = Encoding.UTF8.GetString(csvFile!.FileContents);
            Assert.Contains("DL001", csvText);
        }
    }

    // =========================================================================
    // WAVE 4 TESTS: 2. Sys_UserController
    // =========================================================================

    [Fact]
    public async Task Wave4_SysUser_Search_DuplicateGuard_CreateCP_PartialUpdate_Import_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new SysUserController(db)
            {
                // Quản trị viên mới thấy đủ trường tài khoản; vai khác chỉ thấy mã và tên (AccountAdminGuardTests).
                ControllerContext = new ControllerContext
                {
                    HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
                    {
                        User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([new System.Security.Claims.Claim("role", "Admin")], "Test", "name", "role"))
                    }
                }
            };

            // 1. Search LIKE KeyWord + exact OrgID/FlagActive
            var s = ReadResult(await ctrl.Search("3253935001", "Đông Đô", "1"));
            Assert.Equal(200, s.Status);
            Assert.Equal(1, s.Body.GetProperty("Data").GetProperty("ItemCount").GetInt32());

            // 2. CheckUserExistAccCenter guard email trống -> 400 invalid_email
            var badEmail = ReadResult(await ctrl.CheckUserExistAccCenter(""));
            Assert.Equal(400, badEmail.Status);
            Assert.Equal(LoyaltyErrors.Sys_User_InvalidEmail, badEmail.Body.GetProperty("ErrorCode").GetString());

            // 3. CreateCP tự tra MST từ DLCPCode = DL002
            var createOk = ReadResult(await ctrl.CreateCP(new SysUserSaveReq
            {
                UserCode = "w4user@hyundaigiadinh.vn",
                UserName = "Nhân viên Wave 4",
                PhoneNo = "0988111222",
                mdcpo_DLCPCode = "DL002",
                FlagActive = "1"
            }));
            Assert.Equal(200, createOk.Status);
            Assert.Equal("0100100001-002", createOk.Body.GetProperty("Data").GetProperty("MST").GetString());

            // 4. Duplicate UserCode -> 400 duplicate_user_code
            var dup = ReadResult(await ctrl.Create(new SysUserSaveReq
            {
                EMail = "w4user@hyundaigiadinh.vn",
                OrgID = "3253935002",
                UserName = "Trùng Mã"
            }));
            Assert.Equal(400, dup.Status);
            Assert.Equal(LoyaltyErrors.Sys_User_DuplicateUserCode, dup.Body.GetProperty("ErrorCode").GetString());

            // 5. Partial Update chỉ đổi UserName -> KHÔNG wipe MST/PhoneNo/OrgID
            var upd = ReadResult(await ctrl.Update(new SysUserUpdateReq
            {
                UserCode = "w4user@hyundaigiadinh.vn",
                UserName = "Nhân viên Wave 4 Updated"
            }));
            Assert.Equal(200, upd.Status);
            var afterUpd = await db.SysUsers.AsNoTracking().FirstAsync(u => u.UserCode == "w4user@hyundaigiadinh.vn");
            Assert.Equal("Nhân viên Wave 4 Updated", afterUpd.UserName);
            Assert.Equal("0988111222", afterUpd.PhoneNo);
            Assert.Equal("0100100001-002", afterUpd.MST);
            Assert.Equal("3253935002", afterUpd.OrgID);

            // 6. Import với mã ĐL không hợp lệ -> 400 invalid_DLCPCode
            var badImp = ReadResult(await ctrl.Import([new SysUserImportRow
            {
                UserCode = "imp1@htv.vn", UserName = "Imp 1", UserPassword = "123", mdcpo_DLCPCode = "NO_SUCH_DL"
            }]));
            Assert.Equal(400, badImp.Status);
            Assert.Equal(LoyaltyErrors.Sys_User_InvalidDLCPCode, badImp.Body.GetProperty("ErrorCode").GetString());

            // 7. Export CSV & ExportTemplate
            var csvExp = await ctrl.Export("3253935002", null, "1") as FileContentResult;
            Assert.NotNull(csvExp);
            Assert.Contains("w4user@hyundaigiadinh.vn", Encoding.UTF8.GetString(csvExp!.FileContents));

            // 8. Delete
            var del = ReadResult(await ctrl.Delete("w4user@hyundaigiadinh.vn"));
            Assert.Equal(200, del.Status);
            Assert.False(await db.SysUsers.AnyAsync(u => u.UserCode == "w4user@hyundaigiadinh.vn"));
        }
    }

    // =========================================================================
    // WAVE 4 TESTS: 3. Crd_MemberChangeInfoController
    // =========================================================================

    [Fact]
    public async Task Wave4_CrdMemberChangeInfo_Lifecycle_Approve_Finish_SideEffect_And_Reject()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdMemberChangeInfoController(db);

            // 1. GetCountNewRequest + GetMemberColumnChange
            var cntRes = ReadResult(await ctrl.GetCountNewRequest());
            Assert.Equal(200, cntRes.Status);
            Assert.True(cntRes.Body.GetProperty("Data").GetProperty("Count").GetInt32() >= 1);

            var colsRes = ReadResult(await ctrl.GetMemberColumnChange());
            Assert.Equal(200, colsRes.Status);
            Assert.True(colsRes.Body.GetProperty("Data").GetProperty("Lst_Crd_MemberColumnChange").GetArrayLength() >= 10);

            // 2. Guard Add với RequestType không hợp lệ -> 400
            var badType = ReadResult(await ctrl.Add(new MemberChangeInfoSaveReq
            {
                MemberNo = "HV000001", DLCodeRequest = "DL001", RequestType = "INVALID_TYPE"
            }));
            Assert.Equal(400, badType.Status);
            Assert.Equal(LoyaltyErrors.Crd_MemberChangeInfo_SaveX_InvalidRequestType, badType.Body.GetProperty("ErrorCode").GetString());

            // 3. Add đề nghị đổi SĐT & Địa chỉ cho HV000001
            var addOk = ReadResult(await ctrl.Add(new MemberChangeInfoSaveReq
            {
                MemberNo = "HV000001",
                DLCodeRequest = "DL001",
                RequestType = "CHANGEINFO",
                Remark = "Khách đổi SĐT",
                Lst_Crd_MemberChangeInfoDtl =
                [
                    new MemberChangeInfoDtlInput { ColumnCode = "PhoneNo", ColumnValueNew = "0909888777", Remark = "Xác nhận CCCD" },
                    new MemberChangeInfoDtlInput { ColumnCode = "MemAddress", ColumnValueNew = "99 Phố Huế, Hà Nội" }
                ]
            }));
            Assert.Equal(200, addOk.Status);
            var reqNo = addOk.Body.GetProperty("Data").GetProperty("Crd_MemberChangeInfo").GetProperty("RequestNo").GetString()!;

            // 4. Finish khi đang PENDING -> 400 RequestStatusNotMatched
            var prematureFinish = ReadResult(await ctrl.Finish(new MemberChangeInfoActionReq { RequestNo = reqNo }));
            Assert.Equal(400, prematureFinish.Status);
            Assert.Equal(LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_RequestStatusNotMatched, prematureFinish.Body.GetProperty("ErrorCode").GetString());

            // 5. Approve (PENDING -> APPROVE)
            var apprOk = ReadResult(await ctrl.Approve(new MemberChangeInfoApproveReq { RequestNo = reqNo, RemarkHTV = "OK" }));
            Assert.Equal(200, apprOk.Status);
            Assert.Equal("APPROVE", apprOk.Body.GetProperty("Data").GetProperty("Crd_MemberChangeInfo").GetProperty("RequestStatus").GetString());

            // 6. Finish (APPROVE -> FINISH) -> Side-effect cập nhật trực tiếp Crd_Member!
            var finOk = ReadResult(await ctrl.Finish(new MemberChangeInfoActionReq { RequestNo = reqNo, RemarkHTV = "Hoàn tất" }));
            Assert.Equal(200, finOk.Status);
            Assert.Equal("FINISH", finOk.Body.GetProperty("Data").GetProperty("Crd_MemberChangeInfo").GetProperty("RequestStatus").GetString());

            var updatedMem = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000001");
            Assert.Equal("0909888777", updatedMem.PhoneNo);
            Assert.Equal("99 Phố Huế, Hà Nội", updatedMem.MemAddress);

            // 7. GetHistoryByMember trả về đề nghị vừa Finish
            var hist = ReadResult(await ctrl.GetHistoryByMember("HV000001"));
            Assert.Equal(200, hist.Status);
            Assert.True(hist.Body.GetProperty("Data").GetProperty("Lst_Crd_MemberChangeInfoDtl").GetArrayLength() >= 2);

            // 8. Reject đề nghị mới tạo -> CANCEL
            var addReject = ReadResult(await ctrl.Add(new MemberChangeInfoSaveReq
            {
                MemberNo = "HV000002", DLCodeRequest = "DL001", RequestType = "CHANGEINFO",
                Lst_Crd_MemberChangeInfoDtl = [new MemberChangeInfoDtlInput { ColumnCode = "PhoneNo", ColumnValueNew = "0902000000" }]
            }));
            var reqRejectNo = addReject.Body.GetProperty("Data").GetProperty("Crd_MemberChangeInfo").GetProperty("RequestNo").GetString()!;
            var rejOk = ReadResult(await ctrl.Reject(new MemberChangeInfoActionReq { RequestNo = reqRejectNo, RemarkHTV = "Thiếu hồ sơ" }));
            Assert.Equal(200, rejOk.Status);
            Assert.Equal("CANCEL", rejOk.Body.GetProperty("Data").GetProperty("Crd_MemberChangeInfo").GetProperty("RequestStatus").GetString());

            // 9. Export CSV 14 cột
            var exp = await ctrl.Export(MemberNo: "HV000001") as FileContentResult;
            Assert.NotNull(exp);
            var csv = Encoding.UTF8.GetString(exp!.FileContents);
            Assert.Contains(reqNo, csv);
            Assert.Equal(14, csv.Split('\n')[0].Split(',').Length);
        }
    }
}
