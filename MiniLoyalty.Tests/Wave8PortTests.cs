using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using Xunit;

namespace MiniLoyalty.Tests;

public class Wave8PortTests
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

    // 1. CustomerDynamicFieldController
    [Fact]
    public async Task Wave8_CustomerDynamicField_Get_Save_PartialAntiWipe_Delete_Guards()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CustomerDynamicFieldController(db);

            // Negative: null payload -> TblNotFound
            var badNull = ReadResult(await ctrl.Save(null));
            Assert.Equal(400, badNull.Status);
            Assert.Equal(LoyaltyErrors.Customer_DynamicField_SaveX_Input_TblNotFound, badNull.Body.GetProperty("ErrorCode").GetString());

            // Negative: empty OrgID -> InvalidOrgID
            var badOrg = ReadResult(await ctrl.Save(new CustomerDynamicFieldSaveReq
            {
                Lst_Customer_DynamicField = [new CustomerDynamicFieldItemReq { OrgID = "" }]
            }));
            Assert.Equal(400, badOrg.Status);
            Assert.Equal(LoyaltyErrors.Customer_DynamicField_Create_InvalidOrgID, badOrg.Body.GetProperty("ErrorCode").GetString());

            // Positive Create
            var detailJson = "[{\"Code\":\"VipNote\",\"Title\":\"Ghi chú VIP\",\"DataType\":1,\"ControlType\":1,\"DefaultValue\":\"\"}]";
            var create = ReadResult(await ctrl.Save(new CustomerDynamicFieldSaveReq
            {
                Lst_Customer_DynamicField =
                [
                    new CustomerDynamicFieldItemReq { OrgID = "3253935099", NetworkID = "3253935000", Detail = detailJson, FlagActive = "1" }
                ]
            }));
            Assert.Equal(200, create.Status);

            // Partial PUT anti-wipe: chỉ đổi FlagActive="0", không gửi Detail -> Detail vẫn giữ nguyên
            var patch = ReadResult(await ctrl.Save(new CustomerDynamicFieldSaveReq
            {
                Lst_Customer_DynamicField =
                [
                    new CustomerDynamicFieldItemReq { OrgID = "3253935099", FlagActive = "0" }
                ]
            }));
            Assert.Equal(200, patch.Status);

            var reloaded = await db.CustomerDynamicFields.AsNoTracking().FirstAsync(x => x.OrgID == "3253935099");
            Assert.Equal("0", reloaded.FlagActive);
            Assert.Equal(detailJson, reloaded.Detail);

            // Get exact OrgID
            var get = ReadResult(await ctrl.Get(new CustomerDynamicFieldSearchReq { OrgID = "3253935099" }));
            Assert.Equal(200, get.Status);
            Assert.Equal(1, get.Body.GetProperty("Lst_Customer_DynamicField").GetArrayLength());

            // Delete
            var del = ReadResult(await ctrl.Save(new CustomerDynamicFieldSaveReq
            {
                FlagIsDelete = "1",
                Lst_Customer_DynamicField = [new CustomerDynamicFieldItemReq { OrgID = "3253935099" }]
            }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.CustomerDynamicFields.AnyAsync(x => x.OrgID == "3253935099"));
        }
    }

    // 2. InvFTempPrintController
    [Fact]
    public async Task Wave8_InvFTempPrint_Get_Save_PartialAntiWipe_Delete_Guards()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new InvFTempPrintController(db);

            // Negative missing IF_TempPrintNo
            var bad = ReadResult(await ctrl.Save(new InvFTempPrintSaveReq { IF_TempPrintName = "No Key" }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.InvF_TempPrint_Get, bad.Body.GetProperty("ErrorCode").GetString());

            // Create
            var create = ReadResult(await ctrl.Save(new InvFTempPrintSaveReq
            {
                IF_TempPrintNo = "TP-W8-001",
                OrgID = "3253935001",
                TempPrintType = "RO",
                IF_TempPrintName = "Mẫu in W8",
                TempPrintBody = "<div>{{DealSerRONo}}</div>",
                NNTName = "Hyundai Đông Đô",
                Remark = "Init"
            }));
            Assert.Equal(200, create.Status);

            // Partial PUT anti-wipe: chỉ sửa Remark -> giữ nguyên TempPrintBody & NNTName
            var upd = ReadResult(await ctrl.Save(new InvFTempPrintSaveReq
            {
                IF_TempPrintNo = "TP-W8-001",
                Remark = "Updated Remark"
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.InvFTempPrints.AsNoTracking().FirstAsync(x => x.IF_TempPrintNo == "TP-W8-001");
            Assert.Equal("Updated Remark", reloaded.Remark);
            Assert.Equal("<div>{{DealSerRONo}}</div>", reloaded.TempPrintBody);
            Assert.Equal("Hyundai Đông Đô", reloaded.NNTName);

            // Get
            var get = ReadResult(await ctrl.Get(new InvFTempPrintSearchReq { IF_TempPrintNo = "TP-W8-001" }));
            Assert.Equal(200, get.Status);
            Assert.Equal(1, get.Body.GetProperty("Lst_InvF_TempPrint").GetArrayLength());

            // Delete
            var del = ReadResult(await ctrl.Delete(new InvFTempPrintKeyReq { IF_TempPrintNo = "TP-W8-001" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.InvFTempPrints.AnyAsync(x => x.IF_TempPrintNo == "TP-W8-001"));
        }
    }

    // 3. MapDealerCPOrgController
    [Fact]
    public async Task Wave8_MapDealerCPOrg_Get_Save_DuplicateGuard_PartialPut_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MapDealerCPOrgController(db);

            // Negative null
            var badNull = ReadResult(await ctrl.Save(null));
            Assert.Equal(400, badNull.Status);
            Assert.Equal(LoyaltyErrors.Map_DealerCP_Org_Save_InputTblDtlNotFound, badNull.Body.GetProperty("ErrorCode").GetString());

            // Negative duplicate (DL001, 3253935001)
            var dup = ReadResult(await ctrl.Save(new MapDealerCpOrgBatchSaveReq
            {
                Lst_Map_DealerCP_Org = [new MapDealerCpOrgEntryReq { DLCPCode = "DL001", OrgID = "3253935001" }]
            }));
            Assert.Equal(400, dup.Status);
            Assert.Equal(LoyaltyErrors.Map_DealerCP_Org_Save_InvalidValue, dup.Body.GetProperty("ErrorCode").GetString());

            // Create new mapping DL088 -> 3253935088
            var create = ReadResult(await ctrl.Save(new MapDealerCpOrgBatchSaveReq
            {
                Lst_Map_DealerCP_Org = [new MapDealerCpOrgEntryReq { DLCPCode = "DL088", OrgID = "3253935088" }]
            }));
            Assert.Equal(200, create.Status);

            // Partial update FlagActive="0" without wiping DL001
            var patch = ReadResult(await ctrl.Save(new MapDealerCpOrgBatchSaveReq
            {
                IsPartialUpdate = true,
                Lst_Map_DealerCP_Org = [new MapDealerCpOrgEntryReq { DLCPCode = "DL088", OrgID = "3253935088", FlagActive = "0" }]
            }));
            Assert.Equal(200, patch.Status);
            Assert.True(await db.MapDealerCpOrgs.AnyAsync(x => x.DLCPCode == "DL001" && x.FlagActive == "1"));

            // Get
            var get = ReadResult(await ctrl.Get(new MapDealerCpOrgGetReq { DLCPCode = "DL001" }));
            Assert.Equal(200, get.Status);
            Assert.Equal("0100100001-001", get.Body.GetProperty("Lst_Map_DealerCP_Org")[0].GetProperty("mnnt_MST").GetString());

            // Delete
            var del = ReadResult(await ctrl.Delete(new MapDealerCpOrgEntryReq { DLCPCode = "DL088", OrgID = "3253935088" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MapDealerCpOrgs.AnyAsync(x => x.DLCPCode == "DL088"));
        }
    }

    // 4. MapDealerDiscountController
    [Fact]
    public async Task Wave8_MapDealerDiscount_Get_Save_PartialAntiWipe_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MapDealerDiscountController(db);

            // Negative
            var bad = ReadResult(await ctrl.Save(new MapDealerDiscountSaveReq { DLCode = "DL001" }));
            Assert.Equal(400, bad.Status);

            // Create + Update
            var create = ReadResult(await ctrl.Save(new MapDealerDiscountSaveReq { DLCode = "DL003", DiscountCode = "DC_W8", FlagActive = "1" }));
            Assert.Equal(200, create.Status);

            var upd = ReadResult(await ctrl.Save(new MapDealerDiscountSaveReq { DLCode = "DL003", DiscountCode = "DC_W8", FlagActive = "0" }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MapDealerDiscounts.AsNoTracking().FirstAsync(x => x.DLCode == "DL003" && x.DiscountCode == "DC_W8");
            Assert.Equal("0", reloaded.FlagActive);

            // Get exact
            var get = ReadResult(await ctrl.Get(new MapDealerDiscountSearchReq { DLCode = "DL003", DiscountCode = "DC_W8" }));
            Assert.Equal(200, get.Status);
            Assert.Equal(1, get.Body.GetProperty("Lst_Map_DealerDiscount").GetArrayLength());

            // Delete
            var del = ReadResult(await ctrl.Delete(new MapDealerDiscountKeyReq { DLCode = "DL003", DiscountCode = "DC_W8" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MapDealerDiscounts.AnyAsync(x => x.DLCode == "DL003" && x.DiscountCode == "DC_W8"));
        }
    }

    // 5. MapQueryDealerMemberController
    [Fact]
    public async Task Wave8_MapQueryDealerMember_Create_Guards_PartialPut_Get_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MapQueryDealerMemberController(db);

            // Negative: member not found
            var noMem = ReadResult(await ctrl.Create(new MapQueryDealerMemberCreateReq { DLCPCode = "DL002", MemberNo = "HV999999", PhoneNo = "0901111111" }));
            Assert.Equal(400, noMem.Status);
            Assert.Equal(LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, noMem.Body.GetProperty("ErrorCode").GetString());

            // Negative: wrong PhoneNo
            var badPhone = ReadResult(await ctrl.Create(new MapQueryDealerMemberCreateReq { DLCPCode = "DL002", MemberNo = "HV000001", PhoneNo = "0999999999" }));
            Assert.Equal(400, badPhone.Status);
            Assert.Equal(LoyaltyErrors.Map_QueryDealer_Member_Create_InvalidPhoneNo, badPhone.Body.GetProperty("ErrorCode").GetString());

            // Positive Create (DL002 truy vấn HV000001 với đúng SĐT 0901111111)
            var create = ReadResult(await ctrl.Create(new MapQueryDealerMemberCreateReq
            {
                DLCPCode = "DL002", MemberNo = "HV000001", PhoneNo = "0901111111", Remark = "Khách bảo dưỡng"
            }));
            Assert.Equal(200, create.Status);

            // Partial PUT chỉ cập nhật FlagActive="0" -> giữ nguyên Remark & QueryDate
            var patch = ReadResult(await ctrl.SavePartial(new MapQueryDealerMemberCreateReq
            {
                DLCPCode = "DL002", MemberNo = "HV000001", FlagActive = "0"
            }));
            Assert.Equal(200, patch.Status);
            var reloaded = await db.MapQueryDealerMembers.AsNoTracking().FirstAsync(x => x.DLCPCode == "DL002" && x.MemberNo == "HV000001");
            Assert.Equal("Khách bảo dưỡng", reloaded.Remark);
            Assert.Equal("0", reloaded.FlagActive);

            // Get enriched
            var get = ReadResult(await ctrl.Get(new MapQueryDealerMemberGetReq { DLCPCode = "DL002", MemberNo = "HV000001" }));
            Assert.Equal(200, get.Status);
            Assert.Equal("Nguyễn Văn An", get.Body.GetProperty("Lst_Map_QueryDealer_Member")[0].GetProperty("MemberName").GetString());

            // Delete
            var del = ReadResult(await ctrl.Delete(new MapQueryDealerMemberKeyReq { DLCPCode = "DL002", MemberNo = "HV000001" }));
            Assert.Equal(200, del.Status);
        }
    }

    // 6. MapUserInNotifyTypeController (Uncheck-all + Anti-Wipe hidden user + ManageNotify)
    [Fact]
    public async Task Wave8_MapUserInNotifyType_UncheckAll_AntiWipeHiddenUser_ManageNotify()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MapUserInNotifyTypeController(db);

            // Negative: null request -> TblNotFound
            var badNull = ReadResult(await ctrl.Save(null));
            Assert.Equal(400, badNull.Status);
            Assert.Equal(LoyaltyErrors.Map_UserInNotifyType_SaveX_Input_InvoiceTblNotFound, badNull.Body.GetProperty("ErrorCode").GetString());

            // Negative: empty list without TargetUserCode -> TblInvalid
            var badEmpty = ReadResult(await ctrl.Save(new MapUserInNotifyTypeSaveReq { Lst_Map_UserInNotifyType = [] }));
            Assert.Equal(400, badEmpty.Status);
            Assert.Equal(LoyaltyErrors.Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid, badEmpty.Body.GetProperty("ErrorCode").GetString());

            // CreateManageNotify auto-seeds Map_UserInNotifyType
            var createMgr = ReadResult(await ctrl.CreateManageNotify(new MstManageNotifyCreateReq
            {
                UserCode = "cskh_w8@htv.vn",
                UserName = "CSKH Wave 8"
            }));
            Assert.Equal(200, createMgr.Status);
            Assert.True(await db.MapUserInNotifyTypes.AnyAsync(x => x.UserCode == "cskh_w8@htv.vn" && x.NotifyType == "MemberApproved" && x.FlagNotify == "1"));

            // Uncheck-all cho admin@htv.vn: KHÔNG được wipe dl001@vinacoredongdo.vn (user ẩn)
            var uncheck = ReadResult(await ctrl.Save(new MapUserInNotifyTypeSaveReq
            {
                TargetUserCode = "admin@htv.vn",
                FlagUncheckAll = "1",
                AllowUncheckAll = true,
                Lst_Map_UserInNotifyType = []
            }));
            Assert.Equal(200, uncheck.Status);

            var adminRows = await db.MapUserInNotifyTypes.AsNoTracking().Where(x => x.UserCode == "admin@htv.vn").ToListAsync();
            Assert.NotEmpty(adminRows);
            Assert.All(adminRows, r => Assert.Equal("0", r.FlagNotify));

            // User ẩn dl001@vinacoredongdo.vn vẫn nguyên vẹn FlagNotify = "1"
            var hiddenUserRows = await db.MapUserInNotifyTypes.AsNoTracking().Where(x => x.UserCode == "dl001@vinacoredongdo.vn").ToListAsync();
            Assert.NotEmpty(hiddenUserRows);
            Assert.Contains(hiddenUserRows, r => r.FlagNotify == "1");

            // Delete manage notify
            var delMgr = ReadResult(await ctrl.DeleteManageNotify(new MstManageNotifyKeyReq { UserCode = "cskh_w8@htv.vn" }));
            Assert.Equal(200, delMgr.Status);
            Assert.False(await db.MapUserInNotifyTypes.AnyAsync(x => x.UserCode == "cskh_w8@htv.vn"));
        }
    }

    // 7. MstAgentController
    [Fact]
    public async Task Wave8_MstAgent_Create_DuplicateGuard_PartialUpdate_Get_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstAgentController(db);

            // Negative duplicate
            var dup = ReadResult(await ctrl.Create(new MstAgentReq { AgentCode = "AG001", AgentName = "Dup" }));
            Assert.Equal(400, dup.Status);
            Assert.Equal(LoyaltyErrors.Mst_Agent_CheckDB_AgentCodeExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Create
            var create = ReadResult(await ctrl.Create(new MstAgentReq
            {
                AgentCode = "AG099",
                ProvinceCode = "79",
                DistrictCode = "760",
                AgentName = "Agent Q1 W8",
                AgentAddress = "10 Nguyễn Huệ"
            }));
            Assert.Equal(200, create.Status);

            // Partial Update via Ft_Cols_Upd -> giữ nguyên AgentAddress
            var upd = ReadResult(await ctrl.Update(new MstAgentReq
            {
                AgentCode = "AG099",
                AgentName = "Agent Q1 Updated",
                AgentAddress = "IGNORED_ADDR",
                Ft_Cols_Upd = "Mst_Agent.AgentName"
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstAgents.AsNoTracking().FirstAsync(x => x.AgentCode == "AG099");
            Assert.Equal("Agent Q1 Updated", reloaded.AgentName);
            Assert.Equal("10 Nguyễn Huệ", reloaded.AgentAddress);

            // Get enriched
            var get = ReadResult(await ctrl.Get(new MstAgentSearchReq { AgentCode = "AG099" }));
            Assert.Equal(200, get.Status);
            Assert.Equal("Quận 1", get.Body.GetProperty("Lst_Mst_Agent")[0].GetProperty("md_DistrictName").GetString());

            // Delete
            var del = ReadResult(await ctrl.Delete(new MstAgentReq { AgentCode = "AG099" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MstAgents.AnyAsync(x => x.AgentCode == "AG099"));
        }
    }

    // 8. MstAreaController (Multi-org key + Self-cycle & Ancestor-cycle guard + Partial PUT)
    [Fact]
    public async Task Wave8_MstArea_MultiOrg_SelfCycleGuard_PartialAntiWipe_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstAreaController(db);

            // Multi-org Get: có 2 bản ghi NORTH ở OrgID 3253935000 và 3253935001
            var multiGet = ReadResult(await ctrl.Get(new MstAreaSearchReq { AreaCode = "NORTH" }));
            Assert.Equal(200, multiGet.Status);
            Assert.Equal(2, multiGet.Body.GetProperty("Lst_Mst_Area").GetArrayLength());

            // Create child HN under NORTH in Org 3253935000
            var create = ReadResult(await ctrl.Save(new MstAreaSaveReq
            {
                Lst_Mst_Area = [new MstAreaItemReq { OrgID = "3253935000", AreaCode = "HN", AreaCodeParent = "NORTH", AreaName = "Hà Nội", AreaDesc = "Thủ đô" }]
            }));
            Assert.Equal(200, create.Status);
            var hn = await db.MstAreas.AsNoTracking().FirstAsync(x => x.OrgID == "3253935000" && x.AreaCode == "HN");
            Assert.Equal("ALL.NORTH.HN", hn.AreaBUCode);
            Assert.Equal(3, hn.AreaLevel);

            // Negative: Self-cycle (HN -> HN)
            var selfCycle = ReadResult(await ctrl.Save(new MstAreaSaveReq
            {
                Lst_Mst_Area = [new MstAreaItemReq { OrgID = "3253935000", AreaCode = "HN", AreaCodeParent = "HN", AreaName = "Hà Nội" }]
            }));
            Assert.Equal(400, selfCycle.Status);
            Assert.Equal(LoyaltyErrors.Mst_Area_Save, selfCycle.Body.GetProperty("ErrorCode").GetString());

            // Negative: Ancestor cycle (ALL -> HN while HN -> NORTH -> ALL)
            var hopCycle = ReadResult(await ctrl.Save(new MstAreaSaveReq
            {
                Lst_Mst_Area = [new MstAreaItemReq { OrgID = "3253935000", AreaCode = "ALL", AreaCodeParent = "HN", AreaName = "Toàn quốc" }]
            }));
            Assert.Equal(400, hopCycle.Status);
            Assert.Equal(LoyaltyErrors.Mst_Area_Save, hopCycle.Body.GetProperty("ErrorCode").GetString());

            // Partial PUT anti-wipe: chỉ sửa AreaDesc -> giữ nguyên AreaName & AreaCodeParent
            var patch = ReadResult(await ctrl.Save(new MstAreaSaveReq
            {
                Lst_Mst_Area = [new MstAreaItemReq { OrgID = "3253935000", AreaCode = "HN", AreaDesc = "Vùng Hà Nội mở rộng" }]
            }));
            Assert.Equal(200, patch.Status);
            var reloaded = await db.MstAreas.AsNoTracking().FirstAsync(x => x.OrgID == "3253935000" && x.AreaCode == "HN");
            Assert.Equal("Vùng Hà Nội mở rộng", reloaded.AreaDesc);
            Assert.Equal("Hà Nội", reloaded.AreaName);
            Assert.Equal("NORTH", reloaded.AreaCodeParent);

            // Delete
            var del = ReadResult(await ctrl.Save(new MstAreaSaveReq
            {
                FlagIsDelete = "1",
                Lst_Mst_Area = [new MstAreaItemReq { OrgID = "3253935000", AreaCode = "HN" }]
            }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MstAreas.AnyAsync(x => x.OrgID == "3253935000" && x.AreaCode == "HN"));
        }
    }

    // 9. Wave 7 Audit Fix Queue: CrdDealSerRO (AmountUse > 0, CardTypeUse != CardTypeInit, Card.FlagExceptionally, POINTINCREASE, Map_QueryDealer_Member)
    [Fact]
    public async Task Wave7Fix_CrdDealSerRO_AmountUse_CardTypeUseVsApply_PointIncrease_MapQuery()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            // HV000001 có CardTypeUse="P", CardTypeInit="P", AmountAvail=85,000,000.
            // Chỉnh thẻ HV000001-01 thành đặc cách FlagExceptionally="1" với CardTypeInit="I", CardTypeUse="G"
            // và cho member.FlagExceptionally="0" để kiểm chứng controller check card.FlagExceptionally chứ không phải member!
            var mem = await db.CrdMembers.FirstAsync(m => m.MemberNo == "HV000001");
            mem.FlagExceptionally = "0";
            var card = await db.CrdCards.FirstAsync(c => c.CardNo == "HV000001-01");
            card.FlagExceptionally = "1";
            card.CardTypeInit = "I"; // DiscountRate = 0%
            card.CardTypeUse = "G";  // ConvertPoint = 3/1000đ, DiscountRate = 8%
            var amtBefore = card.AmountAvail ?? 0;
            var amtTotBefore = card.AmountTotal ?? 0;
            await db.SaveChangesAsync();

            var ctrl = new CrdDealSerROController(db);
            // DL002 KHÔNG nằm trong Crd_CardDealerUseException -> CardTypeApply = CardTypeInit ("I", 0% CK), còn tích điểm dùng CardTypeUse ("G", 3đ/1000đ)
            var res = ReadResult(await ctrl.Add(new DealSerRoActionReq
            {
                DealSerRONo = "RO-W7FIX-001",
                DLCode = "DL002",
                MemberNo = "HV000001",
                AmountUse = 100000,
                Lst_Crd_DealSerRODtl = [new DealSerRoDtlItemReq { ExpenseType = "ROREPAIR", Amount = 1000000 }]
            }));
            Assert.Equal(200, res.Status);

            var ro = await db.CrdDealSerRos.AsNoTracking().FirstAsync(r => r.DealSerRONo == "RO-W7FIX-001");
            // Điểm dùng CardTypeUse ("G" = 3đ/1000đ => 3000đ)
            Assert.Equal(3000d, ro.PointTotal);
            // Chiết khấu dùng CardTypeApply ("I" = 0%) => TotalDiscount = 0
            Assert.Equal(0d, ro.TotalDiscount);

            // POINTUSE ghi PointChTotal = 0.0, AmountChTotal = -100000
            var ptUseTx = await db.CrdCardTransactions.AsNoTracking()
                .FirstAsync(t => t.RefNo == "RO-W7FIX-001" && t.DealPointType == LoyaltyConst.DealPointType.PointUse);
            Assert.Equal(0d, ptUseTx.PointChTotal);
            Assert.Equal(-100000d, ptUseTx.AmountChTotal);

            // Card.AmountTotal trừ AmountUse (AmountGifted - AmountUse; UNITPOINTTOMONEY = 1)
            var cardAfter = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == "HV000001-01");
            Assert.Equal(amtTotBefore + 3000d - 100000d, cardAfter.AmountTotal);
            Assert.Equal(amtBefore + 3000d - 100000d, cardAfter.AmountAvail);

            // POINTINCREASE tách dòng riêng (PointExpiryDTime = null), CONSUMPTION dùng StdDateEndMonthOfNextYear
            var ptIncTx = await db.CrdCardTransactions.AsNoTracking()
                .FirstOrDefaultAsync(t => t.RefNo == "RO-W7FIX-001" && t.DealPointType == LoyaltyConst.DealPointType.PointIncrease);
            Assert.NotNull(ptIncTx);
            Assert.Null(ptIncTx!.PointExpiryDTime);
            Assert.Equal(3000d, ptIncTx.PointChRankTotal);

            var consTx = await db.CrdCardTransactions.AsNoTracking()
                .FirstAsync(t => t.RefNo == "RO-W7FIX-001" && t.DealPointType == LoyaltyConst.DealPointType.Consumption);
            Assert.Equal(LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow), consTx.PointExpiryDTime);

            // Auto-insert Map_QueryDealer_Member khi phát sinh SERVICETURN
            Assert.True(await db.MapQueryDealerMembers.AnyAsync(mq => mq.DLCPCode == "DL002" && mq.MemberNo == "HV000001"));
        }
    }

    // 10. Wave 7 Audit Fix Queue: CrdMemberPerformBirhday (CardActiveDate guard + chia đều đa đại lý Round(-3)) & VoucherTx CreateDate
    [Fact]
    public async Task Wave7Fix_CrdMemberPerformBirhday_CardActiveDateGuard_And_EqualSplit_And_VoucherTxCreateDate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var tDate = new DateTime(2026, 6, 15);
            var tDateStr = "2026-06-15";

            // Tạo 2 hội viên sinh ngày 06-15:
            // - HV-BD-01: CardActiveDate == tDateStr -> PerformVCBirhday phải loại
            // - HV-BD-02: CardActiveDate != tDateStr, có SERVICETURN ở DL001 (3 lượt) và DL002 (1 lượt), Rank G (Point=1000 hoặc chỉnh BP-2026 G=2500 để test Round -3)
            var dtlG = await db.MstBirthPolicyDtls.FirstAsync(d => d.BirthPolicyNo == "BP-2026" && d.CardType == "G");
            dtlG.Point = 5000;

            db.CrdMembers.AddRange(
                new CrdMemberEntity
                {
                    MemberNo = "HV-BD-01", NetworkID = "3253935000", OrgID = "3253935001", DLCodeRegis = "DL001",
                    DateOfBirth = "1990-06-15", MemberName = "Active Today", PhoneNo = "0908000001",
                    CardTypeInit = "G", CardTypeUse = "G", MemberStatus = "APPROVE", RegisStatus = "FINISH"
                },
                new CrdMemberEntity
                {
                    MemberNo = "HV-BD-02", NetworkID = "3253935000", OrgID = "3253935001", DLCodeRegis = "DL001",
                    DateOfBirth = "1991-06-15", MemberName = "Multi Dealer", PhoneNo = "0908000002",
                    CardTypeInit = "G", CardTypeUse = "G", MemberStatus = "APPROVE", RegisStatus = "FINISH"
                }
            );
            db.CrdCards.AddRange(
                new CrdCardEntity
                {
                    CardNo = "HV-BD-01-01", MemberNo = "HV-BD-01", NetworkID = "3253935000", OrgID = "3253935001",
                    CardSourceCode = "NEW", CardTypeInit = "G", CardTypeUse = "G", CardStatus = "APPROVE",
                    CardActiveDate = tDateStr, EffDateStart = "2026-06-15", EffDateEnd = "2027-06-30"
                },
                new CrdCardEntity
                {
                    CardNo = "HV-BD-02-01", MemberNo = "HV-BD-02", NetworkID = "3253935000", OrgID = "3253935001",
                    CardSourceCode = "NEW", CardTypeInit = "G", CardTypeUse = "G", CardStatus = "APPROVE",
                    CardActiveDate = "2025-01-10", EffDateStart = "2025-01-10", EffDateEnd = "2027-01-31"
                }
            );
            // SERVICETURN cho HV-BD-02: DL001 (Qty=3) và DL002 (Qty=1)
            db.CrdCardTransactions.AddRange(
                new CrdCardTransactionEntity
                {
                    RefNo = "ST-BD-1", ProjectCode = "LOYALTY", NetworkID = "3253935000", OrgID = "3253935001",
                    DLCode = "DL001", MemberNo = "HV-BD-02", CardNo = "HV-BD-02-01", CardSourceCode = "NEW",
                    CardTypeUse = "G", CardTypeInit = "G", DealPointType = LoyaltyConst.DealPointType.Serviceturn,
                    QtyVisitChTotal = 3, CreateDTimeUTC = "2026-01-15 10:00:00"
                },
                new CrdCardTransactionEntity
                {
                    RefNo = "ST-BD-2", ProjectCode = "LOYALTY", NetworkID = "3253935000", OrgID = "3253935001",
                    DLCode = "DL002", MemberNo = "HV-BD-02", CardNo = "HV-BD-02-01", CardSourceCode = "NEW",
                    CardTypeUse = "G", CardTypeInit = "G", DealPointType = LoyaltyConst.DealPointType.Serviceturn,
                    QtyVisitChTotal = 1, CreateDTimeUTC = "2026-02-15 10:00:00"
                }
            );
            await db.SaveChangesAsync();

            var bdCtrl = new CrdMemberPerformBirhdayController(db);

            // 1. PerformVCBirhday phải bỏ qua HV-BD-01 (CardActiveDate == tDateStr) và chỉ tặng cho HV-BD-02
            var vcRes = ReadResult(await bdCtrl.PerformVCBirhday(new PerformBirthdayReq { TDate = tDateStr }));
            Assert.Equal(200, vcRes.Status);
            Assert.False(await db.CrdMemberVouchers.AnyAsync(v => v.MemberNo == "HV-BD-01"));
            Assert.True(await db.CrdMemberVouchers.AnyAsync(v => v.MemberNo == "HV-BD-02"));

            // 2. PerformBirhday chia đều theo TotalDealer=2: Round(2500, -3) = 3000 cho DL001, phần dư 5000-3000 = 2000 cho DLCode lớn nhất (DL002)
            var ptRes = ReadResult(await bdCtrl.PerformBirhday(new PerformBirthdayReq { TDate = tDateStr, MemberNo = "HV-BD-02" }));
            Assert.Equal(200, ptRes.Status);
            var txDl1 = await db.CrdCardTransactions.AsNoTracking().FirstAsync(t => t.MemberNo == "HV-BD-02" && t.DealPointType == LoyaltyConst.DealPointType.BirthDay && t.DLCode == "DL001");
            var txDl2 = await db.CrdCardTransactions.AsNoTracking().FirstAsync(t => t.MemberNo == "HV-BD-02" && t.DealPointType == LoyaltyConst.DealPointType.BirthDay && t.DLCode == "DL002");
            Assert.Equal(3000d, txDl1.PointChTotal);
            Assert.Equal(2000d, txDl2.PointChTotal);
            Assert.Equal(LoyaltyConst.StdDateEndMonthOfNextYear(tDate), txDl1.PointExpiryDTime);

            // 3. CrdMemberVoucherTransaction Report lọc theo CreateDate
            var vtxCtrl = new CrdMemberVoucherTransactionController(db);
            var rptRes = ReadResult(await vtxCtrl.Report(new MemberVoucherTxReportReq
            {
                CreateDTimeUTCFrom = tDateStr,
                CreateDTimeUTCTo = tDateStr,
                DealPointType = LoyaltyConst.DealPointType.VoucherTSN
            }));
            Assert.Equal(200, rptRes.Status);
            Assert.Equal(1, rptRes.Body.GetProperty("Data").GetProperty("Total").GetInt32());
        }
    }
}
