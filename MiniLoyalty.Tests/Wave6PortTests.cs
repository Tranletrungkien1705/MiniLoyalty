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
/// Unit tests phủ Wave 5 Audit Fix Queue (Mst_Customer / Mst_CustomerGroup multi-org dictionary key)
/// và toàn bộ 5 controller Wave 6: MstDealerCP, ReqMemberRegister, PrmVoucherNewCar, PrmCarRecommend, PrmCarNew.
/// </summary>
public class Wave6PortTests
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
    // WAVE 5 AUDIT FIX QUEUE: Multi-org ToDictionary key ($"{OrgID}|{CustomerGrpCode}")
    // =========================================================================

    [Fact]
    public async Task Wave5Audit_MstCustomerAndGroup_MultiOrgSameCustomerGrpCode_NoDuplicateKeyThrow()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            db.MstCustomerGroups.AddRange(
                new MstCustomerGroupEntity
                {
                    OrgID = "3253935001", CustomerGrpCode = "GRP_MULTI", NetworkID = "3253935000",
                    CustomerGrpName = "Nhóm Multi Org 1", FlagActive = "1", LogLUDTimeUTC = now, LogLUBy = "test"
                },
                new MstCustomerGroupEntity
                {
                    OrgID = "3253935002", CustomerGrpCode = "GRP_MULTI", NetworkID = "3253935000",
                    CustomerGrpName = "Nhóm Multi Org 2", FlagActive = "1", LogLUDTimeUTC = now, LogLUBy = "test"
                });
            db.MstCustomers.Add(new MstCustomerEntity
            {
                OrgID = "3253935002", CustomerCodeSys = "CTM_MULTI_2", NetworkID = "3253935000",
                CustomerCode = "CUS_MULTI_2", CustomerName = "KH Multi Org 2", CustomerGrpCode = "GRP_MULTI",
                FlagActive = "1", LogLUDTimeUTC = now, LogLUBy = "test"
            });
            db.MstCustomerInCustomerGroups.Add(new MstCustomerInCustomerGroupEntity
            {
                OrgID = "3253935002", CustomerCodeSys = "CTM_MULTI_2", CustomerGrpCode = "GRP_MULTI",
                NetworkID = "3253935000", LogLUDTimeUTC = now, LogLUBy = "test"
            });
            await db.SaveChangesAsync();

            var ctmCtrl = new MstCustomerController(db);
            var grpCtrl = new MstCustomerGroupController(db);

            var ctmGet = ReadResult(await ctmCtrl.Get(new MstCustomerSearchReq { CustomerCode = "CUS_MULTI_2" }));
            Assert.Equal(200, ctmGet.Status);
            Assert.Equal("Nhóm Multi Org 2",
                ctmGet.Body.GetProperty("Lst_Mst_Customer")[0].GetProperty("mcg_CustomerGrpName").GetString());

            var grpGet = ReadResult(await grpCtrl.Get(new MstCustomerGroupSearchReq { CustomerGrpCode = "GRP_MULTI" }));
            Assert.Equal(200, grpGet.Status);
            Assert.Equal(2, grpGet.Body.GetProperty("Lst_Mst_CustomerGroup").GetArrayLength());
        }
    }

    // =========================================================================
    // WAVE 6.1: MstDealerCPController
    // =========================================================================

    [Fact]
    public async Task Wave6_MstDealerCP_Create_PartialUpdate_MapOrg_GetByOrgID_Delete_Export()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstDealerCPController(db);

            // 1. Negative: thiếu DLCPCode -> 400
            var badEmpty = ReadResult(await ctrl.Create(new MstDealerCpCreateReq { DLCPName = "No Code" }));
            Assert.Equal(400, badEmpty.Status);
            Assert.Equal(LoyaltyErrors.Mst_DealerCP_Create_InvalidDLCPCode, badEmpty.Body.GetProperty("ErrorCode").GetString());

            // 2. Negative: trùng DLCPCode DL001 đã seed -> 400
            var dup = ReadResult(await ctrl.Create(new MstDealerCpCreateReq { DLCPCode = "DL001", DLCPName = "Dup" }));
            Assert.Equal(400, dup.Status);
            Assert.Equal(LoyaltyErrors.Mst_DealerCP_CheckDB_DLExist, dup.Body.GetProperty("ErrorCode").GetString());

            // 3. Positive: Create đại lý mới (tự sinh Mst_NNT + Map_DealerCP_Org + BU tree level 2)
            var created = ReadResult(await ctrl.Create(new MstDealerCpCreateReq
            {
                DLCPCode = "DL099",
                DLCPCodeParent = "HO",
                DLCPName = "Hyundai Test 99",
                DLCPPhoneNo = "0988999000",
                FlagBirthPoints = "1",
                Remark = "Ghi chú ban đầu",
                MST = "0109990099",
                NNTFullName = "Công ty TNHH Hyundai Test 99",
                ContactEmail = "dl099@hyundai.vn"
            }));
            Assert.Equal(200, created.Status);
            var dl = await db.MstDealerCps.AsNoTracking().FirstAsync(x => x.DLCPCode == "DL099");
            Assert.Equal("HO.DL099", dl.DLCPBUCode);
            Assert.Equal(2, dl.DLCPLevel);
            Assert.True(await db.MapDealerCpOrgs.AnyAsync(m => m.DLCPCode == "DL099"));

            // 4. Partial Update: Ft_Cols_Upd chỉ sửa DLCPName -> KHÔNG wipe Phone/Remark/FlagBirthPoints
            var upd = ReadResult(await ctrl.Update(new MstDealerCpUpdateReq
            {
                DLCPCode = "DL099",
                DLCPName = "Hyundai Test 99 Updated",
                Remark = "Không được ghi đè",
                Ft_Cols_Upd = "Mst_DealerCP.DLCPName"
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstDealerCps.AsNoTracking().FirstAsync(x => x.DLCPCode == "DL099");
            Assert.Equal("Hyundai Test 99 Updated", reloaded.DLCPName);
            Assert.Equal("Ghi chú ban đầu", reloaded.Remark);
            Assert.Equal("0988999000", reloaded.DLCPPhoneNo);
            Assert.Equal("1", reloaded.FlagBirthPoints);

            // 5. MapOrgSave + GetByOrgID
            var mapSave = ReadResult(await ctrl.MapOrgSave(new MapDealerCpOrgSaveReq
            {
                Lst_Map_DealerCP_Org = [new MapDealerCpOrgItemReq { DLCPCode = "DL099", OrgID = "3253935099" }]
            }));
            Assert.Equal(200, mapSave.Status);
            var byOrg = ReadResult(await ctrl.GetByOrgID("3253935099"));
            Assert.Equal(200, byOrg.Status);
            Assert.Equal("DL099", byOrg.Body.GetProperty("Data").GetProperty("DLCPCode").GetString());

            // 6. Export CSV
            var exp = await ctrl.Export(new MstDealerCpSearchReq { DLCPCode = "DL099" }) as FileContentResult;
            Assert.NotNull(exp);
            Assert.Contains("DL099", Encoding.UTF8.GetString(exp!.FileContents));

            // 6b. Audit W6 #1: GetByOrgID không có OrgID trả 200 Data=null; Import rỗng trả Mst_DealerCP_Create_InvalidDLCPCode
            var nfOrg = ReadResult(await ctrl.GetByOrgID(null));
            Assert.Equal(200, nfOrg.Status);
            Assert.Equal(System.Text.Json.JsonValueKind.Null, nfOrg.Body.GetProperty("Data").ValueKind);

            var impEmpty = ReadResult(await ctrl.Import([]));
            Assert.Equal(400, impEmpty.Status);
            Assert.Equal(LoyaltyErrors.Mst_DealerCP_Create_InvalidDLCPCode, impEmpty.Body.GetProperty("ErrorCode").GetString());

            // 7. Delete + Negative 404
            var delOk = ReadResult(await ctrl.Delete(DLCPCode: "DL099"));
            Assert.Equal(200, delOk.Status);
            var delNf = ReadResult(await ctrl.Delete(DLCPCode: "DL099"));
            Assert.Equal(404, delNf.Status);
            Assert.Equal(LoyaltyErrors.Mst_DealerCP_CheckDB_DLNotFound, delNf.Body.GetProperty("ErrorCode").GetString());
        }
    }

    // =========================================================================
    // WAVE 6.2: ReqMemberRegisterController
    // =========================================================================

    [Fact]
    public async Task Wave6_ReqMemberRegister_Save_ApproveGuard_Finish_SyncCarSV_RejectCancel()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new ReqMemberRegisterController(db);

            // Lấy 1 VIN/CarNo đang active ở Crd_Member để test guard Approve trùng xe
            var activeMember = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve && !string.IsNullOrEmpty(m.VIN));

            // 1. Save yêu cầu mới với VIN trùng hội viên active
            var saveDupVin = ReadResult(await ctrl.Save(new ReqMemberRegisterSaveReq
            {
                Req_MemberRegister = new ReqMemberRegisterInput
                {
                    ReqMemberRegisterCodeSys = "RMR.TEST.0001",
                    DLCodeRegis = "DL001",
                    VIN = activeMember.VIN,
                    CarNo = "30H-999.88",
                    ModelName = "SANTA-FE",
                    CustomerName = "Nguyễn Văn Test",
                    CustomerPhoneNo = "0901999888",
                    CustomerIDNo = "001090009999",
                    Remark = "ĐK test guard"
                },
                Lst_Req_MemberRegisterIDAttachFile = [new ReqAttachFileInput { Idx = 1, FileType = "CCCD", FileName = "cccd.jpg", FilePath = "/uploads/cccd.jpg" }]
            }));
            Assert.Equal(200, saveDupVin.Status);
            Assert.Equal("PENDING", saveDupVin.Body.GetProperty("Data").GetProperty("ReqMemberRegisterStatus").GetString());

            // 2. Negative: Approve khi VIN trùng hội viên active -> 400 InvalidMemberExist
            var apprBlocked = ReadResult(await ctrl.Approve(new ReqMemberRegisterActionReq { ReqMemberRegisterCodeSys = "RMR.TEST.0001" }));
            Assert.Equal(400, apprBlocked.Status);
            Assert.Equal(LoyaltyErrors.Req_MemberRegister_Appr_InvalidMemberExist, apprBlocked.Body.GetProperty("ErrorCode").GetString());

            // 3. Partial Update sửa VIN thành VIN mới chưa có hội viên, giữ nguyên CustomerName/CustomerPhoneNo
            var updVin = ReadResult(await ctrl.Save(new ReqMemberRegisterSaveReq
            {
                Req_MemberRegister = new ReqMemberRegisterInput
                {
                    ReqMemberRegisterCodeSys = "RMR.TEST.0001",
                    VIN = "KMHNEWVIN00009991"
                }
            }));
            Assert.Equal(200, updVin.Status);
            var afterUpd = await db.ReqMemberRegisters.AsNoTracking().FirstAsync(x => x.ReqMemberRegisterCodeSys == "RMR.TEST.0001");
            Assert.Equal("KMHNEWVIN00009991", afterUpd.VIN);
            Assert.Equal("Nguyễn Văn Test", afterUpd.CustomerName);
            Assert.Equal("0901999888", afterUpd.CustomerPhoneNo);

            // 4. Negative: Finish khi đang PENDING (chưa APPROVE) -> 400
            var finishEarly = ReadResult(await ctrl.Finish(new ReqMemberRegisterActionReq { ReqMemberRegisterCodeSys = "RMR.TEST.0001" }));
            Assert.Equal(400, finishEarly.Status);
            Assert.Equal(LoyaltyErrors.Req_MemberRegister_CheckDB_ReqMemberRegisterStatusNotMatched, finishEarly.Body.GetProperty("ErrorCode").GetString());

            // 5. Positive: Approve -> Finish -> SyncCarSV
            var apprOk = ReadResult(await ctrl.Approve(new ReqMemberRegisterActionReq
            {
                ReqMemberRegisterCodeSys = "RMR.TEST.0001",
                Remark = "Hồ sơ hợp lệ"
            }));
            Assert.Equal(200, apprOk.Status);
            Assert.Equal("APPROVE", apprOk.Body.GetProperty("Data").GetProperty("ReqMemberRegisterStatus").GetString());

            var finishOk = ReadResult(await ctrl.Finish(new ReqMemberRegisterActionReq { ReqMemberRegisterCodeSys = "RMR.TEST.0001" }));
            Assert.Equal(200, finishOk.Status);
            Assert.Equal("FINISH", finishOk.Body.GetProperty("Data").GetProperty("ReqMemberRegisterStatus").GetString());

            var syncOk = ReadResult(await ctrl.SyncCarSV(new ReqMemberRegisterActionReq { ReqMemberRegisterCodeSys = "RMR.TEST.0001" }));
            Assert.Equal(200, syncOk.Status);
            Assert.Equal("1", syncOk.Body.GetProperty("Data").GetProperty("FlagIsSyncDMS").GetString());

            // 6. Negative: Reject/Cancel bắt buộc Remark + Save/Delete tạo rồi Reject
            var saveForReject = ReadResult(await ctrl.Save(new ReqMemberRegisterSaveReq
            {
                Req_MemberRegister = new ReqMemberRegisterInput
                {
                    ReqMemberRegisterCodeSys = "RMR.TEST.0002",
                    DLCodeRegis = "DL001",
                    VIN = "KMHNEWVIN00009992",
                    CarNo = "30H-999.89",
                    CustomerName = "KH Reject Test",
                    CustomerPhoneNo = "0901999889"
                }
            }));
            Assert.Equal(200, saveForReject.Status);

            var apprForReject = ReadResult(await ctrl.Approve(new ReqMemberRegisterActionReq { ReqMemberRegisterCodeSys = "RMR.TEST.0002" }));
            Assert.Equal(200, apprForReject.Status);

            var rejNoRemark = ReadResult(await ctrl.Reject(new ReqMemberRegisterActionReq { ReqMemberRegisterCodeSys = "RMR.TEST.0002" }));
            Assert.Equal(400, rejNoRemark.Status);
            Assert.Equal(LoyaltyErrors.Req_MemberRegister_Reject_InvalidRemark, rejNoRemark.Body.GetProperty("ErrorCode").GetString());

            var rejOk = ReadResult(await ctrl.Reject(new ReqMemberRegisterActionReq
            {
                ReqMemberRegisterCodeSys = "RMR.TEST.0002",
                Remark = "Ảnh mờ",
                Lst_Req_MemberRegisterAttachFile =
                [
                    new ReqAttachFileInput { FileName = "reject-note.jpg", FilePath = "/uploads/reject-note.jpg", FileType = "jpg" }
                ]
            }));
            Assert.Equal(200, rejOk.Status);
            Assert.Equal("REJECT", rejOk.Body.GetProperty("Data").GetProperty("ReqMemberRegisterStatus").GetString());
            Assert.True(await db.ReqMemberRegisterAttachFiles.AnyAsync(a => a.ReqMemberRegisterCodeSys == "RMR.TEST.0002" && a.FileName == "reject-note.jpg"));

            // 7. Negative Cancel empty Remark on PENDING
            var saveForCancel = ReadResult(await ctrl.Save(new ReqMemberRegisterSaveReq
            {
                Req_MemberRegister = new ReqMemberRegisterInput
                {
                    ReqMemberRegisterCodeSys = "RMR.TEST.0003",
                    DLCodeRegis = "DL001",
                    VIN = "KMHNEWVIN00009993",
                    CarNo = "30H-999.90",
                    CustomerName = "KH Delete Test",
                    CustomerPhoneNo = "0901999890"
                }
            }));
            Assert.Equal(200, saveForCancel.Status);
            var cancelNoRemark = ReadResult(await ctrl.Cancel(new ReqMemberRegisterActionReq { ReqMemberRegisterCodeSys = "RMR.TEST.0003" }));
            Assert.Equal(400, cancelNoRemark.Status);
            Assert.Equal(LoyaltyErrors.Req_MemberRegister_Cancel_InvalidRemark, cancelNoRemark.Body.GetProperty("ErrorCode").GetString());

            // Delete khi PENDING
            var delOk = ReadResult(await ctrl.Save(new ReqMemberRegisterSaveReq
            {
                FlagIsDelete = "1",
                Req_MemberRegister = new ReqMemberRegisterInput { ReqMemberRegisterCodeSys = "RMR.TEST.0003" }
            }));
            Assert.Equal(200, delOk.Status);
            Assert.False(await db.ReqMemberRegisters.AnyAsync(x => x.ReqMemberRegisterCodeSys == "RMR.TEST.0003"));
        }
    }

    // =========================================================================
    // WAVE 6.3: PrmVoucherNewCarController
    // =========================================================================

    [Fact]
    public async Task Wave6_PrmVoucherNewCar_Guards_Save_Approve_FinishClosesPrev_CalcPrm()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new PrmVoucherNewCarController(db);
            var tomorrow = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd");
            var nextYear = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd");

            // 1. Negative: EffDateStart < Today -> 400
            var pastStart = ReadResult(await ctrl.Save(new PrmVoucherNewCarSaveReq
            {
                Prm_VoucherNewCar = new PrmVoucherNewCarMasterInput
                {
                    PrmVoucherCode = "PRM-VNC-TEST-BAD1",
                    PrmVoucherName = "Past Date",
                    EffDateStart = "2020-01-01",
                    FlagAllModel = "1",
                    PointVoucherAllModel = 1000,
                    PointUseLimitAllModel = 500
                }
            }));
            Assert.Equal(400, pastStart.Status);
            Assert.Equal(LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidEffDateStartBeforeEffSysDate, pastStart.Body.GetProperty("ErrorCode").GetString());

            // 2. Negative: PointUseLimitAllModel > PointVoucherAllModel -> 400
            var badLimit = ReadResult(await ctrl.Save(new PrmVoucherNewCarSaveReq
            {
                Prm_VoucherNewCar = new PrmVoucherNewCarMasterInput
                {
                    PrmVoucherCode = "PRM-VNC-TEST-BAD2",
                    PrmVoucherName = "Bad Limit",
                    EffDateStart = tomorrow,
                    EffDateEnd = nextYear,
                    FlagAllModel = "1",
                    PointVoucherAllModel = 500,
                    PointUseLimitAllModel = 1000
                }
            }));
            Assert.Equal(400, badLimit.Status);
            Assert.Equal(LoyaltyErrors.PointUseLimitAllModelLimitMustLessThanPointVoucherAllModel, badLimit.Body.GetProperty("ErrorCode").GetString());

            // 3. Positive: Create với Dtl + Spec, Approve, Finish (tự đóng EffDateEnd của chương trình trước đó nếu EffDateEnd trước là 2999-12-31)
            var saveOk = ReadResult(await ctrl.Save(new PrmVoucherNewCarSaveReq
            {
                Prm_VoucherNewCar = new PrmVoucherNewCarMasterInput
                {
                    PrmVoucherCode = "PRM-VNC-TEST-01",
                    PrmVoucherName = "Voucher Test 2026",
                    EffDateStart = tomorrow,
                    EffDateEnd = "",
                    QtyDayLimitFDlvDate = 30,
                    ValidityPeriod = 6,
                    FlagAllModel = "0",
                    Remark = "Test Voucher"
                },
                Lst_Prm_VoucherNewCarDtl = [new PrmVoucherNewCarDtlInput { Idx = 1, PointVoucher = 4000, PointUseLimit = 1000, Remark = "All Test" }],
                Lst_Prm_VoucherNewCarSpec = [new PrmVoucherNewCarSpecInput { Idx = 1, ModelCode = "ACCENT" }]
            }));
            Assert.Equal(200, saveOk.Status);

            var appr = ReadResult(await ctrl.Approve(new PrmVoucherActionReq { PrmVoucherCode = "PRM-VNC-TEST-01" }));
            Assert.Equal(200, appr.Status);
            Assert.Equal("APPROVE", appr.Body.GetProperty("Data").GetProperty("PrmVoucherStatus").GetString());

            var fin = ReadResult(await ctrl.Finish(new PrmVoucherActionReq { PrmVoucherCode = "PRM-VNC-TEST-01" }));
            Assert.Equal(200, fin.Status);
            Assert.Equal("FINISH", fin.Body.GetProperty("Data").GetProperty("PrmVoucherStatus").GetString());

            // Audit W6 #3: Finish với EffDateStart == tomorrow (> today) KHÔNG được đóng chương trình cũ đang hiệu lực
            var prevAfterFuture = await db.PrmVoucherNewCars.AsNoTracking().FirstAsync(x => x.PrmVoucherCode == "PRM-VNC-2026-01");
            Assert.Equal(LoyaltyConst.DateTimeSpecial.DateMax, prevAfterFuture.EffDateEnd);

            // Audit W6 #3: Search theo PrmVoucherName dùng exact == (chuỗi con không khớp, đúng tên mới khớp)
            var searchPartial = ReadResult(await ctrl.Search(new PrmVoucherNewCarSearchReq { PrmVoucherName = "Voucher Test" }));
            Assert.Equal(0, searchPartial.Body.GetProperty("Data").GetProperty("ItemCount").GetInt32());
            var searchExact = ReadResult(await ctrl.Search(new PrmVoucherNewCarSearchReq { PrmVoucherName = "Voucher Test 2026" }));
            Assert.Equal(1, searchExact.Body.GetProperty("Data").GetProperty("ItemCount").GetInt32());

            // 4. CalcPrm trên PRM-VNC-2026-01 (đang hiệu lực hôm nay, SANTA-FE = 3000đ)
            var calcMatch = ReadResult(await ctrl.CalcPrm(VIN: "KMH_NEW_TEST_VIN", ModelCode: "SANTA-FE"));
            Assert.Equal(200, calcMatch.Status);
            Assert.Equal(3000d, calcMatch.Body.GetProperty("Data").GetProperty("PointVoucherCalc").GetDouble());

            // Audit W6 #3: Finish CT có EffDateStart == today (<= today) -> tự đóng EffDateEnd của CT trước về yesterday
            var saveToday = ReadResult(await ctrl.Save(new PrmVoucherNewCarSaveReq
            {
                Prm_VoucherNewCar = new PrmVoucherNewCarMasterInput
                {
                    PrmVoucherCode = "PRM-VNC-TODAY-01",
                    PrmVoucherName = "Voucher Hôm Nay",
                    EffDateStart = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    FlagAllModel = "1",
                    PointVoucherAllModel = 2500,
                    PointUseLimitAllModel = 1000
                }
            }));
            Assert.Equal(200, saveToday.Status);
            Assert.Equal(200, ReadResult(await ctrl.Approve(new PrmVoucherActionReq { PrmVoucherCode = "PRM-VNC-TODAY-01" })).Status);
            Assert.Equal(200, ReadResult(await ctrl.Finish(new PrmVoucherActionReq { PrmVoucherCode = "PRM-VNC-TODAY-01" })).Status);
            var prevClosed = await db.PrmVoucherNewCars.AsNoTracking().FirstAsync(x => x.PrmVoucherCode == "PRM-VNC-2026-01");
            Assert.Equal(DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd"), prevClosed.EffDateEnd);

            // 5. Nếu VIN + DealNo đã nhận voucher xe mới (Crd_Member FINISH + PointVoucherNewCar > 0) -> CalcPrm trả 0
            db.CrdMembers.Add(new CrdMemberEntity
            {
                MemberNo = "HV-VOUCHER-EXIST-01",
                NetworkID = "3253935000",
                OrgID = "3253935001",
                DLCodeRegis = "DL001",
                DealNo = "DL-VOUCHER-EXIST-01",
                VIN = "KMH_USED_VOUCHER",
                CarNo = "30H-888.99",
                ModelCode = "SANTA-FE",
                MemberName = "KH Đã Nhận Voucher",
                RegisStatus = LoyaltyConst.RegisStatus.Finish,
                MemberStatus = LoyaltyConst.MemberStatus.Approve,
                PointVoucherNewCar = 2000,
                LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                LogLUBy = "test"
            });
            await db.SaveChangesAsync();
            var calcUsed = ReadResult(await ctrl.CalcPrm(DealNo: "DL-VOUCHER-EXIST-01", VIN: "KMH_USED_VOUCHER", ModelCode: "SANTA-FE"));
            Assert.Equal(200, calcUsed.Status);
            Assert.Equal(0d, calcUsed.Body.GetProperty("Data").GetProperty("PointVoucherCalc").GetDouble());

            // 6. Negative: trùng EffDateStart (tomorrow) với CT đã FINISH -> 400 InvalidDuplicateEffDateStart
            var dupStart = ReadResult(await ctrl.Save(new PrmVoucherNewCarSaveReq
            {
                Prm_VoucherNewCar = new PrmVoucherNewCarMasterInput
                {
                    PrmVoucherCode = "PRM-VNC-DUP-01",
                    PrmVoucherName = "Dup Start",
                    EffDateStart = tomorrow,
                    FlagAllModel = "1",
                    PointVoucherAllModel = 1000,
                    PointUseLimitAllModel = 200
                }
            }));
            Assert.Equal(400, dupStart.Status);
            Assert.Equal(LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidDuplicateEffDateStart, dupStart.Body.GetProperty("ErrorCode").GetString());

            // 7. Save + FlagIsDelete trên bản PENDING (ngày khác tomorrow)
            var dayAfter = DateTime.UtcNow.AddDays(2).ToString("yyyy-MM-dd");
            var saveDel = ReadResult(await ctrl.Save(new PrmVoucherNewCarSaveReq
            {
                Prm_VoucherNewCar = new PrmVoucherNewCarMasterInput
                {
                    PrmVoucherCode = "PRM-VNC-DEL-01",
                    PrmVoucherName = "To Delete",
                    EffDateStart = dayAfter,
                    FlagAllModel = "1",
                    PointVoucherAllModel = 1000,
                    PointUseLimitAllModel = 200
                }
            }));
            Assert.Equal(200, saveDel.Status);

            var delOk = ReadResult(await ctrl.Save(new PrmVoucherNewCarSaveReq
            {
                FlagIsDelete = "1",
                Prm_VoucherNewCar = new PrmVoucherNewCarMasterInput { PrmVoucherCode = "PRM-VNC-DEL-01" }
            }));
            Assert.Equal(200, delOk.Status);
            Assert.False(await db.PrmVoucherNewCars.AnyAsync(x => x.PrmVoucherCode == "PRM-VNC-DEL-01"));
        }
    }

    // =========================================================================
    // WAVE 6.4: PrmCarRecommendController
    // =========================================================================

    [Fact]
    public async Task Wave6_PrmCarRecommend_Save_Approve_Finish_CalcPrm_Guards()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new PrmCarRecommendController(db);
            var tomorrow = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd");

            // 1. Negative: PointValAllModel <= 0 khi FlagAllModel = 1 -> 400
            var badVal = ReadResult(await ctrl.Save(new PrmCarRecommendSaveReq
            {
                Prm_CarRecommend = new PrmCarRecommendMasterInput
                {
                    PRMCRCodeSys = "PRMCR.BAD.001",
                    DLCPCode = "DL001",
                    PRMCRName = "Bad Zero",
                    EffDateStart = tomorrow,
                    FlagAllModel = "1",
                    PointValAllModel = 0
                }
            }));
            Assert.Equal(400, badVal.Status);
            Assert.Equal(LoyaltyErrors.Prm_CarRecommend_Save_Input_InvalidValue, badVal.Body.GetProperty("ErrorCode").GetString());

            // 2. Positive: Save -> Approve -> Finish -> CalcPrm (trên seed active DL001 + SANTA-FE = 1500)
            var saveOk = ReadResult(await ctrl.Save(new PrmCarRecommendSaveReq
            {
                Prm_CarRecommend = new PrmCarRecommendMasterInput
                {
                    PRMCRCodeSys = "PRMCR.TEST.001",
                    DLCPCode = "DL001",
                    PRMCRCode = "GT-TEST-01",
                    PRMCRName = "Giới thiệu xe Test",
                    EffDateStart = tomorrow,
                    FlagAllModel = "0",
                    Remark = "Test CR"
                },
                Lst_Prm_CarRecommendDtl = [new PrmCarModelDtlInput { Idx = 1, PointVal = 1800, Remark = "Accent" }],
                Lst_Prm_CarRecommendSpec = [new PrmCarModelSpecInput { Idx = 1, ModelCode = "ACCENT" }]
            }));
            Assert.Equal(200, saveOk.Status);

            // Negative: Finish khi đang PENDING -> 400
            var finEarly = ReadResult(await ctrl.Finish(new PrmCarRecommendActionReq { PRMCRCodeSys = "PRMCR.TEST.001" }));
            Assert.Equal(400, finEarly.Status);
            Assert.Equal(LoyaltyErrors.Prm_CarRecommend_CheckDB_StatusNotMatched, finEarly.Body.GetProperty("ErrorCode").GetString());

            var appr = ReadResult(await ctrl.Approve(new PrmCarRecommendActionReq { PRMCRCodeSys = "PRMCR.TEST.001" }));
            Assert.Equal(200, appr.Status);
            var fin = ReadResult(await ctrl.Finish(new PrmCarRecommendActionReq { PRMCRCodeSys = "PRMCR.TEST.001" }));
            Assert.Equal(200, fin.Status);
            Assert.Equal("FINISH", fin.Body.GetProperty("Data").GetProperty("PRMCRStatus").GetString());

            // CalcPrm trên bản active hôm nay (PRMCR.2026.0001 của DL001, SANTA-FE = 1500)
            var calc = ReadResult(await ctrl.CalcPrm(DLCPCode: "DL001", ModelCode: "SANTA-FE"));
            Assert.Equal(200, calc.Status);
            Assert.Equal(1500d, calc.Body.GetProperty("Data").GetProperty("PointVal").GetDouble());

            // Delete bản PENDING PRMCR.2026.0002
            var delOk = ReadResult(await ctrl.Save(new PrmCarRecommendSaveReq
            {
                FlagIsDelete = "1",
                Prm_CarRecommend = new PrmCarRecommendMasterInput { PRMCRCodeSys = "PRMCR.2026.0002" }
            }));
            Assert.Equal(200, delOk.Status);
            Assert.False(await db.PrmCarRecommends.AnyAsync(x => x.PRMCRCodeSys == "PRMCR.2026.0002"));
        }
    }

    // =========================================================================
    // WAVE 6.5: PrmCarNewController
    // =========================================================================

    [Fact]
    public async Task Wave6_PrmCarNew_Save_Approve_Finish_CalcPrm_Guards()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new PrmCarNewController(db);
            var tomorrow = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd");

            // 1. Negative: thiếu EffDateStart hoặc < today -> 400
            var badDate = ReadResult(await ctrl.Save(new PrmCarNewSaveReq
            {
                Prm_CarNew = new PrmCarNewMasterInput
                {
                    PRMCNCodeSys = "PRMCN.BAD.001",
                    DLCPCode = "DL001",
                    PRMCNName = "Bad Date",
                    EffDateStart = "2020-01-01",
                    FlagAllModel = "1",
                    PointValAllModel = 1000
                }
            }));
            Assert.Equal(400, badDate.Status);
            Assert.Equal(LoyaltyErrors.Prm_CarNew_Save_InvalidEffDateStartBeforeEffSysDate, badDate.Body.GetProperty("ErrorCode").GetString());

            // 2. Positive: Save -> Approve -> Finish
            var saveOk = ReadResult(await ctrl.Save(new PrmCarNewSaveReq
            {
                Prm_CarNew = new PrmCarNewMasterInput
                {
                    PRMCNCodeSys = "PRMCN.TEST.001",
                    DLCPCode = "DL001",
                    PRMCNCode = "XM-TEST-01",
                    PRMCNName = "Mua xe mới Test",
                    EffDateStart = tomorrow,
                    FlagAllModel = "0",
                    Remark = "Test CN"
                },
                Lst_Prm_CarNewDtl = [new PrmCarModelDtlInput { Idx = 1, PointVal = 2500, Remark = "Palisade" }],
                Lst_Prm_CarNewSpec = [new PrmCarModelSpecInput { Idx = 1, ModelCode = "PALISADE" }]
            }));
            Assert.Equal(200, saveOk.Status);

            var appr = ReadResult(await ctrl.Approve(new PrmCarNewActionReq { PRMCNCodeSys = "PRMCN.TEST.001" }));
            Assert.Equal(200, appr.Status);
            var fin = ReadResult(await ctrl.Finish(new PrmCarNewActionReq { PRMCNCodeSys = "PRMCN.TEST.001" }));
            Assert.Equal(200, fin.Status);
            Assert.Equal("FINISH", fin.Body.GetProperty("Data").GetProperty("PRMCNStatus").GetString());

            // Negative: không thể Cancel chương trình đã FINISH -> 400
            var cancelFinished = ReadResult(await ctrl.Cancel(new PrmCarNewActionReq { PRMCNCodeSys = "PRMCN.TEST.001", Remark = "Dừng thử nghiệm" }));
            Assert.Equal(400, cancelFinished.Status);
            Assert.Equal(LoyaltyErrors.Prm_CarNew_CheckDB_StatusNotMatched, cancelFinished.Body.GetProperty("ErrorCode").GetString());

            // Positive: Cancel trên bản PENDING PRMCN.2026.0002? Tạo bản PENDING khác để Cancel, giữ PRMCN.2026.0002 cho Delete
            var saveForCancel = ReadResult(await ctrl.Save(new PrmCarNewSaveReq
            {
                Prm_CarNew = new PrmCarNewMasterInput
                {
                    PRMCNCodeSys = "PRMCN.TEST.CANCEL",
                    DLCPCode = "DL002",
                    PRMCNCode = "XM-TEST-CANCEL",
                    PRMCNName = "CT Test Cancel",
                    EffDateStart = tomorrow,
                    FlagAllModel = "1",
                    PointValAllModel = 500
                }
            }));
            Assert.Equal(200, saveForCancel.Status);
            var cancelOk = ReadResult(await ctrl.Cancel(new PrmCarNewActionReq { PRMCNCodeSys = "PRMCN.TEST.CANCEL", Remark = "Dừng thử nghiệm" }));
            Assert.Equal(200, cancelOk.Status);
            Assert.Equal("CANCEL", cancelOk.Body.GetProperty("Data").GetProperty("PRMCNStatus").GetString());

            // CalcPrm trên bản active hôm nay (PRMCN.2026.0001 của DL001, TUCSON = 2000)
            var calc = ReadResult(await ctrl.CalcPrm(DLCPCode: "DL001", ModelCode: "TUCSON"));
            Assert.Equal(200, calc.Status);
            Assert.Equal(2000d, calc.Body.GetProperty("Data").GetProperty("PointVal").GetDouble());

            // Delete bản PENDING PRMCN.2026.0002
            var delOk = ReadResult(await ctrl.Save(new PrmCarNewSaveReq
            {
                FlagIsDelete = "1",
                Prm_CarNew = new PrmCarNewMasterInput { PRMCNCodeSys = "PRMCN.2026.0002" }
            }));
            Assert.Equal(200, delOk.Status);
            Assert.False(await db.PrmCarNews.AnyAsync(x => x.PRMCNCodeSys == "PRMCN.2026.0002"));
        }
    }
}
