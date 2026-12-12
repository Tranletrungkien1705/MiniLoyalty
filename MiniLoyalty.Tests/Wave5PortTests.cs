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
/// Unit tests phủ toàn bộ Wave 4 Audit Fix Queue (Rpt_PeriodSummary, Sys_User, Crd_MemberChangeInfo)
/// và toàn bộ Wave 5 (MstCustomerController, MstCustomerGroupController, MstCardTypeController).
/// </summary>
public class Wave5PortTests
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
    // WAVE 4 AUDIT FIX QUEUE TESTS
    // =========================================================================

    [Fact]
    public async Task Wave4Audit_RptPeriodSummary_ExcludesSameDealerExceptionally()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var periodCur = DateTime.UtcNow.ToString("yyyy-MM");
            db.RptPeriodSummaryTransactionExceptionallys.Add(new RptPeriodSummaryTransactionExceptionallyEntity
            {
                PeriodMonth = periodCur,
                AutoID = 9999,
                RefNo = "RO-SAME-DL",
                NetworkID = "3253935000",
                OrgID = "3253935001",
                DealPointType = LoyaltyConst.DealPointType.Sales,
                DLCode = "DL001",
                DLCodeExceptionally = "DL001", // Cùng đại lý -> phải bị loại (Report.cs:6212)
                MemberNo = "HV000005",
                PointChTotal = 100
            });
            await db.SaveChangesAsync();

            var ctrl = new RptPeriodSummaryController(db);
            var exc = ReadResult(await ctrl.SearchTransactionExceptionally(periodCur, "DL001"));
            Assert.Equal(200, exc.Status);
            var items = exc.Body.GetProperty("Data").GetProperty("Lst_Rpt_PeriodSummary_TransactionExceptionally");
            foreach (var item in items.EnumerateArray())
            {
                Assert.NotEqual("RO-SAME-DL", item.GetProperty("RefNo").GetString());
            }
        }
    }

    [Fact]
    public async Task Wave4Audit_SysUser_CanonicalCheckDbErrorCodes()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new SysUserController(db);

            var nf = ReadResult(await ctrl.GetByUserCode("no_such_user@htv.vn"));
            Assert.Equal(404, nf.Status);
            Assert.Equal("ErridnLoyalty.Sys_User_CheckDB_UserCodeNotFound", nf.Body.GetProperty("ErrorCode").GetString());

            var dup = ReadResult(await ctrl.Create(new SysUserSaveReq
            {
                UserCode = "admin@htv.vn",
                UserName = "Duplicate Admin",
                OrgID = "3253935000"
            }));
            Assert.Equal(400, dup.Status);
            Assert.Equal("ErridnLoyalty.Sys_User_CheckDB_UserCodeExist", dup.Body.GetProperty("ErrorCode").GetString());
        }
    }

    [Fact]
    public async Task Wave4Audit_CrdMemberChangeInfo_Guards_ExactFilter_And_ApproveDLCode()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdMemberChangeInfoController(db);

            // 1. Guard: CHANGEINFO với Dtl rỗng -> 400 Crd_MemberChangeInfo_Save_Input_Crd_MemberChangeInfoDtlTblInvalid
            var emptyDtl = ReadResult(await ctrl.Add(new MemberChangeInfoSaveReq
            {
                MemberNo = "HV000001",
                DLCodeRequest = "DL001",
                RequestType = "CHANGEINFO",
                Lst_Crd_MemberChangeInfoDtl = []
            }));
            Assert.Equal(400, emptyDtl.Status);
            Assert.Equal(LoyaltyErrors.Crd_MemberChangeInfo_Save_Input_DtlInvalid, emptyDtl.Body.GetProperty("ErrorCode").GetString());

            // 2. Guard: ColumnCode không tồn tại trong Crd_MemberColumnChange -> 400 Crd_MemberColumnChange_CheckDB_Crd_MemberColumnChangeNotFound
            var badCol = ReadResult(await ctrl.Add(new MemberChangeInfoSaveReq
            {
                MemberNo = "HV000001",
                DLCodeRequest = "DL001",
                RequestType = "CHANGEINFO",
                Lst_Crd_MemberChangeInfoDtl = [new MemberChangeInfoDtlInput { ColumnCode = "NON_EXISTENT_COL", ColumnValueNew = "X" }]
            }));
            Assert.Equal(400, badCol.Status);
            Assert.Equal(LoyaltyErrors.Crd_MemberColumnChange_CheckDB_NotFound, badCol.Body.GetProperty("ErrorCode").GetString());

            // 3. Exact == filter cho MemberNo / RequestNo / CarNo (wildcard % không được match)
            var wildcardSearch = ReadResult(await ctrl.Search(MemberNo: "%HV000%"));
            Assert.Equal(200, wildcardSearch.Status);
            Assert.Equal(0, wildcardSearch.Body.GetProperty("Data").GetProperty("ItemCount").GetInt32());

            var exactSearch = ReadResult(await ctrl.Search(MemberNo: "HV000001", RequestNo: "YCDT-2026-0001", CarNo: "30A-111.11"));
            Assert.Equal(200, exactSearch.Status);
            Assert.Equal(1, exactSearch.Body.GetProperty("Data").GetProperty("ItemCount").GetInt32());

            // 4. ApproveDLCode bỏ qua HTV/SUPPORT và đại lý FlagActive=0, fallback "" nếu không có dòng hợp lệ
            var existingMap = await db.MapQueryDealerMembers.Where(m => m.MemberNo == "HV000004").ToListAsync();
            db.MapQueryDealerMembers.RemoveRange(existingMap);
            db.MapQueryDealerMembers.Add(new MapQueryDealerMemberEntity
            {
                DLCPCode = "HTV", MemberNo = "HV000004", NetworkID = "3253935000", QueryDate = "2099-01-01", FlagActive = "1"
            });
            await db.SaveChangesAsync();

            var addNoDealer = ReadResult(await ctrl.Add(new MemberChangeInfoSaveReq
            {
                MemberNo = "HV000004",
                DLCodeRequest = "DL002",
                RequestType = "CHANGEINFO",
                Lst_Crd_MemberChangeInfoDtl = [new MemberChangeInfoDtlInput { ColumnCode = "PhoneNo", ColumnValueNew = "0904449999" }]
            }));
            Assert.Equal(200, addNoDealer.Status);
            var addedReqNo = addNoDealer.Body.GetProperty("Data").GetProperty("Crd_MemberChangeInfo").GetProperty("RequestNo").GetString()!;
            var dbAdded = await db.CrdMemberChangeInfos.AsNoTracking().FirstAsync(x => x.RequestNo == addedReqNo);
            Assert.Equal("", dbAdded.ApproveDLCode);
            Assert.Equal("HTV", addNoDealer.Body.GetProperty("Data").GetProperty("Crd_MemberChangeInfo").GetProperty("ApproveDLCode").GetString());
        }
    }

    // =========================================================================
    // WAVE 5 TESTS: 1. MstCustomerController
    // =========================================================================

    [Fact]
    public async Task Wave5_MstCustomer_Guards_Save_PartialUpdate_GetForOrder_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstCustomerController(db);

            // 1. Negative: thiếu mã KH -> 400 InvalidCtmCode
            var badCode = ReadResult(await ctrl.Save(new MstCustomerSaveReq { OrgID = "3253935001", CustomerName = "Test" }));
            Assert.Equal(400, badCode.Status);
            Assert.Equal(LoyaltyErrors.Mst_Customer_Create_InvalidCtmCode, badCode.Body.GetProperty("ErrorCode").GetString());

            // 2. Negative: tạo mới thiếu tên KH -> 400 InvalidCtmName
            var badName = ReadResult(await ctrl.Save(new MstCustomerSaveReq { OrgID = "3253935001", CustomerCodeSys = "CTM_W5_01", CustomerCode = "CUS_W5_01" }));
            Assert.Equal(400, badName.Status);
            Assert.Equal(LoyaltyErrors.Mst_Customer_Create_InvalidCtmName, badName.Body.GetProperty("ErrorCode").GetString());

            // 3. Positive: Create full record + child links
            var createRes = ReadResult(await ctrl.Save(new MstCustomerSaveReq
            {
                OrgID = "3253935001",
                CustomerCodeSys = "CTM_W5_01",
                CustomerCode = "CUS_W5_01",
                CustomerName = "Khách hàng Wave 5",
                CustomerType = "CANHAN",
                CustomerGrpCode = "GRP_VIP",
                CustomerMobilePhone = "0911222333",
                CustomerEmail = "w5@hyundai.vn",
                CustomerAddress = "100 Láng Hạ, Hà Nội",
                TaxCode = "0109998887",
                FlagActive = "1",
                Lst_UserOwner_Customer = [new UserOwnerCustomerItemReq { UserCode = "dl001@vinacoredongdo.vn", FlagActive = "1" }]
            }));
            Assert.Equal(200, createRes.Status);

            // 4. Partial Update: chỉ cập nhật CustomerName -> KHÔNG wipe MobilePhone/Email/TaxCode/Address/CustomerGrpCode
            var updRes = ReadResult(await ctrl.Save(new MstCustomerSaveReq
            {
                OrgID = "3253935001",
                CustomerCodeSys = "CTM_W5_01",
                CustomerName = "Khách hàng Wave 5 Đã Sửa"
            }));
            Assert.Equal(200, updRes.Status);
            var reloaded = await db.MstCustomers.AsNoTracking().FirstAsync(x => x.OrgID == "3253935001" && x.CustomerCodeSys == "CTM_W5_01");
            Assert.Equal("Khách hàng Wave 5 Đã Sửa", reloaded.CustomerName);
            Assert.Equal("0911222333", reloaded.CustomerMobilePhone);
            Assert.Equal("w5@hyundai.vn", reloaded.CustomerEmail);
            Assert.Equal("0109998887", reloaded.TaxCode);
            Assert.Equal("100 Láng Hạ, Hà Nội", reloaded.CustomerAddress);
            Assert.Equal("GRP_VIP", reloaded.CustomerGrpCode);

            // 5. GetForOrder chỉ trả FlagActive == "1" (CUS005 FlagActive="0" phải bị loại)
            var forOrder = ReadResult(await ctrl.GetForOrder(new MstCustomerSearchReq { CustomerCode = "CUS005" }));
            Assert.Equal(200, forOrder.Status);
            Assert.Equal(0, forOrder.Body.GetProperty("Lst_Mst_Customer").GetArrayLength());

            // 6. Exact filter == cho CustomerCode & LIKE cho KeyWord
            var getExact = ReadResult(await ctrl.Get(new MstCustomerSearchReq { CustomerCode = "CUS_W5_01" }));
            Assert.Equal(200, getExact.Status);
            Assert.Equal(1, getExact.Body.GetProperty("Lst_Mst_Customer").GetArrayLength());

            // 7. Delete qua FlagIsDelete = "1" + Negative 404 khi xóa lại
            var delOk = ReadResult(await ctrl.Save(new MstCustomerSaveReq
            {
                FlagIsDelete = "1",
                Mst_Customer = new MstCustomerItemReq { OrgID = "3253935001", CustomerCodeSys = "CTM_W5_01" }
            }));
            Assert.Equal(200, delOk.Status);
            Assert.False(await db.MstCustomers.AnyAsync(x => x.CustomerCodeSys == "CTM_W5_01"));
            Assert.False(await db.UserOwnerCustomers.AnyAsync(x => x.CustomerCodeSys == "CTM_W5_01"));

            var delNf = ReadResult(await ctrl.Save(new MstCustomerSaveReq
            {
                FlagIsDelete = "1",
                Mst_Customer = new MstCustomerItemReq { OrgID = "3253935001", CustomerCodeSys = "CTM_W5_01" }
            }));
            Assert.Equal(404, delNf.Status);
            Assert.Equal(LoyaltyErrors.Mst_Customer_CheckDB_CustomerNotFound, delNf.Body.GetProperty("ErrorCode").GetString());
        }
    }

    // =========================================================================
    // WAVE 5 TESTS: 2. MstCustomerGroupController
    // =========================================================================

    [Fact]
    public async Task Wave5_MstCustomerGroup_Guards_Save_Hierarchy_PartialUpdate_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstCustomerGroupController(db);

            // 1. Negative: thiếu CustomerGrpCode -> 400 InvalidOrgID
            var badCode = ReadResult(await ctrl.Save(new MstCustomerGroupSaveReq { OrgID = "3253935000", CustomerGrpName = "Nhóm X" }));
            Assert.Equal(400, badCode.Status);
            Assert.Equal(LoyaltyErrors.Mst_CustomerGroup_Create_InvalidOrgID, badCode.Body.GetProperty("ErrorCode").GetString());

            // 2. Negative: tạo mới thiếu CustomerGrpName -> 400 InvalidOrganName
            var badName = ReadResult(await ctrl.Save(new MstCustomerGroupSaveReq { OrgID = "3253935000", CustomerGrpCode = "GRP_W5" }));
            Assert.Equal(400, badName.Status);
            Assert.Equal(LoyaltyErrors.Mst_CustomerGroup_Create_InvalidOrganName, badName.Body.GetProperty("ErrorCode").GetString());

            // 3. Positive: tạo nhóm con dưới GRP_VIP (Level=3 -> Level=4) + ảnh nhóm
            var createOk = ReadResult(await ctrl.Save(new MstCustomerGroupSaveReq
            {
                OrgID = "3253935000",
                CustomerGrpCode = "GRP_W5_VVIP",
                CustomerGrpCodeParent = "GRP_VIP",
                CustomerGrpName = "Khách hàng Siêu VIP",
                CustomerGrpDesc = "Hạng mục chăm sóc đặc biệt Wave 5",
                FlagActive = "1",
                Lst_Mst_CustomerGroupImages = [new MstCustomerGroupImageItemReq { ImagePath = "/img/vvip.png", ImageName = "vvip.png", FlagPrimaryImage = "1" }]
            }));
            Assert.Equal(200, createOk.Status);
            var created = createOk.Body.GetProperty("Data");
            Assert.Equal(4, created.GetProperty("CustomerGrpLevel").GetInt32());
            Assert.Equal("ALL.GRP_RETAIL.GRP_VIP.GRP_W5_VVIP", created.GetProperty("CustomerGrpBUCode").GetString());

            // 4. Partial Update chỉ đổi tên -> không wipe mô tả & nhóm cha
            var updOk = ReadResult(await ctrl.Save(new MstCustomerGroupSaveReq
            {
                OrgID = "3253935000",
                CustomerGrpCode = "GRP_W5_VVIP",
                CustomerGrpName = "Khách hàng Siêu VIP Updated"
            }));
            Assert.Equal(200, updOk.Status);
            var reloaded = await db.MstCustomerGroups.AsNoTracking().FirstAsync(x => x.CustomerGrpCode == "GRP_W5_VVIP");
            Assert.Equal("Khách hàng Siêu VIP Updated", reloaded.CustomerGrpName);
            Assert.Equal("Hạng mục chăm sóc đặc biệt Wave 5", reloaded.CustomerGrpDesc);
            Assert.Equal("GRP_VIP", reloaded.CustomerGrpCodeParent);

            // 5. Negative: không được xóa nhóm cha khi còn nhóm con
            var delParent = ReadResult(await ctrl.Delete(new MstCustomerGroupDeleteReq { OrgID = "3253935000", CustomerGrpCode = "GRP_VIP" }));
            Assert.Equal(400, delParent.Status);
            Assert.Equal(LoyaltyErrors.Mst_CustomerGroup_CheckDB_FlagActiveNotMatched, delParent.Body.GetProperty("ErrorCode").GetString());

            // 6. Positive: xóa nhóm lá + cascade ảnh; xóa lại -> 404 NotFound
            var delLeaf = ReadResult(await ctrl.Save(new MstCustomerGroupSaveReq
            {
                FlagIsDelete = "1",
                Mst_CustomerGroup = new MstCustomerGroupItemReq { OrgID = "3253935000", CustomerGrpCode = "GRP_W5_VVIP" }
            }));
            Assert.Equal(200, delLeaf.Status);
            Assert.False(await db.MstCustomerGroupImages.AnyAsync(i => i.CustomerGrpCode == "GRP_W5_VVIP"));

            var delNf = ReadResult(await ctrl.Delete(new MstCustomerGroupDeleteReq { OrgID = "3253935000", CustomerGrpCode = "GRP_W5_VVIP" }));
            Assert.Equal(404, delNf.Status);
            Assert.Equal(LoyaltyErrors.Mst_CustomerGroup_CheckDB_OrganNotFound, delNf.Body.GetProperty("ErrorCode").GetString());
        }
    }

    // =========================================================================
    // WAVE 5 TESTS: 3. MstCardTypeController
    // =========================================================================

    [Fact]
    public async Task Wave5_MstCardType_Guards_Create_PartialUpdate_Search_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstCardTypeController(db);

            // 1. Negative: thiếu CardType -> 400 InvalidCardType
            var badCode = ReadResult(await ctrl.Create(new MstCardTypeSaveReq { CardTypeName = "Diamond", Value = 40 }));
            Assert.Equal(400, badCode.Status);
            Assert.Equal(LoyaltyErrors.Mst_CardType_Create_InvalidCardType, badCode.Body.GetProperty("ErrorCode").GetString());

            // 2. Negative: trùng CardType 'P' -> 400 CardTypeExist
            var dupCode = ReadResult(await ctrl.Create(new MstCardTypeSaveReq { CardType = "P", CardTypeName = "Dup P", Value = 99 }));
            Assert.Equal(400, dupCode.Status);
            Assert.Equal(LoyaltyErrors.Mst_CardType_CheckDB_CardTypeExist, dupCode.Body.GetProperty("ErrorCode").GetString());

            // 3. Negative: Value <= 0 -> 400 InvalidValue
            var zeroVal = ReadResult(await ctrl.Create(new MstCardTypeSaveReq { CardType = "D", CardTypeName = "Diamond", Value = 0 }));
            Assert.Equal(400, zeroVal.Status);
            Assert.Equal(LoyaltyErrors.Mst_CardType_Create_InvalidValue, zeroVal.Body.GetProperty("ErrorCode").GetString());

            // 4. Negative: trùng Value (30 đang thuộc hạng P) -> 400 InvalidValue
            var dupVal = ReadResult(await ctrl.Create(new MstCardTypeSaveReq { CardType = "D", CardTypeName = "Diamond", Value = 30 }));
            Assert.Equal(400, dupVal.Status);
            Assert.Equal(LoyaltyErrors.Mst_CardType_Create_InvalidValue, dupVal.Body.GetProperty("ErrorCode").GetString());

            // 5. Positive: Create mới
            var okCreate = ReadResult(await ctrl.Create(new MstCardTypeSaveReq { CardType = "D", CardTypeName = "Kim cương (Diamond)", Value = 40 }));
            Assert.Equal(200, okCreate.Status);

            // 6. Partial Update theo Ft_Cols_Upd chỉ sửa CardTypeName -> KHÔNG wipe Value=40 & FlagActive='1'
            var okUpd = ReadResult(await ctrl.Update(new MstCardTypeSaveReq
            {
                CardType = "D",
                CardTypeName = "Kim cương VIP",
                Value = 0, // bị bỏ qua vì Ft_Cols_Upd chỉ chứa CardTypeName!
                Ft_Cols_Upd = "Mst_CardType.CardTypeName"
            }));
            Assert.Equal(200, okUpd.Status);
            var reloaded = await db.MstCardTypes.AsNoTracking().FirstAsync(x => x.CardType == "D");
            Assert.Equal("Kim cương VIP", reloaded.CardTypeName);
            Assert.Equal(40, reloaded.Value);
            Assert.Equal("1", reloaded.FlagActive);

            // 7. Update Value trùng với hạng S (10) -> 400 InvalidValue
            var badUpdVal = ReadResult(await ctrl.Update(new MstCardTypeSaveReq
            {
                CardType = "D",
                Value = 10,
                Ft_Cols_Upd = "Mst_CardType.Value"
            }));
            Assert.Equal(400, badUpdVal.Status);
            Assert.Equal(LoyaltyErrors.Mst_CardType_Create_InvalidValue, badUpdVal.Body.GetProperty("ErrorCode").GetString());

            // 8. Delete & NotFound
            var delOk = ReadResult(await ctrl.Delete(CardType: "D"));
            Assert.Equal(200, delOk.Status);
            var delNf = ReadResult(await ctrl.Delete(CardType: "D"));
            Assert.Equal(404, delNf.Status);
            Assert.Equal(LoyaltyErrors.Mst_CardType_CheckDB_CardTypeNotFound, delNf.Body.GetProperty("ErrorCode").GetString());

            // 9. Export CSV
            var exp = await ctrl.Export(new MstCardTypeSearchReq()) as FileContentResult;
            Assert.NotNull(exp);
            Assert.Contains("CardTypeName", Encoding.UTF8.GetString(exp!.FileContents));
        }
    }
}
