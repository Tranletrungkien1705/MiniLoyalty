using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using Xunit;

namespace MiniLoyalty.Tests;

public class Wave11PortTests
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

    // 1. MstDistrictController
    [Fact]
    public async Task Wave11_MstDistrict_Crud_Guards_PartialUpdate_AntiWipe()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstDistrictController(db);

            // Negative: empty DistrictCode -> 400 Mst_District_Create_InvalidDistrictCode
            var badCode = ReadResult(await ctrl.Create(new MstDistrictWriteReq { ProvinceCode = "01", DistrictCode = "", DistrictName = "Test" }));
            Assert.Equal(400, badCode.Status);
            Assert.Equal(LoyaltyErrors.Mst_District_Create_InvalidDistrictCode, badCode.Body.GetProperty("ErrorCode").GetString());

            // Negative: unknown ProvinceCode -> 400 Mst_Province_CheckDB_ProvinceNotFound
            var badProv = ReadResult(await ctrl.Create(new MstDistrictWriteReq { ProvinceCode = "NOPE", DistrictCode = "999", DistrictName = "Quận Mới" }));
            Assert.Equal(400, badProv.Status);
            Assert.Equal(LoyaltyErrors.Mst_Province_CheckDB_ProvinceNotFound, badProv.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstDistrictWriteReq
            {
                Mst_District = new MstDistrictItemReq { ProvinceCode = "01", DistrictCode = "019", DistrictName = "Quận Tây Hồ", NetworkID = "3253935000" }
            }));
            Assert.Equal(200, created.Status);

            // Conflict duplicate -> 409 Mst_District_CheckDB_DistrictExist
            var dup = ReadResult(await ctrl.Create(new MstDistrictWriteReq { ProvinceCode = "01", DistrictCode = "019", DistrictName = "Dup" }));
            Assert.Equal(409, dup.Status);
            Assert.Equal(LoyaltyErrors.Mst_District_CheckDB_DistrictExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Partial Update Ft_Cols_Upd=Mst_District.FlagActive preserves DistrictName + NetworkID
            var upd = ReadResult(await ctrl.Update(new MstDistrictWriteReq
            {
                Ft_Cols_Upd = "Mst_District.FlagActive",
                Mst_District = new MstDistrictItemReq { ProvinceCode = "01", DistrictCode = "019", DistrictName = "AttemptWipe", NetworkID = "9999", FlagActive = "0" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstDistricts.AsNoTracking().FirstAsync(x => x.ProvinceCode == "01" && x.DistrictCode == "019");
            Assert.Equal("0", row.FlagActive);
            Assert.Equal("Quận Tây Hồ", row.DistrictName);
            Assert.Equal("3253935000", row.NetworkID);

            // NotFound update -> 404
            var nf = ReadResult(await ctrl.Update(new MstDistrictWriteReq { ProvinceCode = "01", DistrictCode = "NO_SUCH" }));
            Assert.Equal(404, nf.Status);
            Assert.Equal(LoyaltyErrors.Mst_District_CheckDB_DistrictNotFound, nf.Body.GetProperty("ErrorCode").GetString());

            // Delete -> 200
            var del = ReadResult(await ctrl.Delete(new MstDistrictWriteReq { ProvinceCode = "01", DistrictCode = "019" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MstDistricts.AnyAsync(x => x.ProvinceCode == "01" && x.DistrictCode == "019"));
        }
    }

    // 2. MstGovIDTypeController
    [Fact]
    public async Task Wave11_MstGovIDType_Crud_PartialUpdate_AntiWipe()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstGovIDTypeController(db);

            // Negative: empty -> 400
            var bad = ReadResult(await ctrl.Create(new MstGovIDTypeWriteReq { GovIDType = "", GovIDTypeName = "X" }));
            Assert.Equal(400, bad.Status);

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstGovIDTypeWriteReq
            {
                Mst_GovIDType = new MstGovIDTypeItemReq { GovIDType = "MST", GovIDTypeName = "Mã số thuế", Remark = "KeepRemark", NetworkID = "3253935000" }
            }));
            Assert.Equal(200, created.Status);

            // Duplicate -> 409
            var dup = ReadResult(await ctrl.Create(new MstGovIDTypeWriteReq { GovIDType = "MST", GovIDTypeName = "Dup" }));
            Assert.Equal(409, dup.Status);
            Assert.Equal(LoyaltyErrors.Mst_GovIDType_CheckDB_GovIDTypeExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Partial Update Ft_Cols_Upd=Mst_GovIDType.NetworkID preserves GovIDTypeName & Remark
            var upd = ReadResult(await ctrl.Update(new MstGovIDTypeWriteReq
            {
                Ft_Cols_Upd = "Mst_GovIDType.NetworkID",
                Mst_GovIDType = new MstGovIDTypeItemReq { GovIDType = "MST", GovIDTypeName = "Wipe", Remark = "Wipe", NetworkID = "3253939999" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstGovIDTypes.AsNoTracking().FirstAsync(x => x.GovIDType == "MST");
            Assert.Equal("3253939999", row.NetworkID);
            Assert.Equal("Mã số thuế", row.GovIDTypeName);
            Assert.Equal("KeepRemark", row.Remark);

            // NotFound -> 404
            var nf = ReadResult(await ctrl.Update(new MstGovIDTypeWriteReq { GovIDType = "NOPE" }));
            Assert.Equal(404, nf.Status);
            Assert.Equal(LoyaltyErrors.Mst_GovIDType_CheckDB_GovIDTypeNotFound, nf.Body.GetProperty("ErrorCode").GetString());

            // Delete -> 200
            var del = ReadResult(await ctrl.Delete(new MstGovIDTypeWriteReq { GovIDType = "MST" }));
            Assert.Equal(200, del.Status);
        }
    }

    // 3. MstPurchaseTypeController
    [Fact]
    public async Task Wave11_MstPurchaseType_Get_ExactAndLike()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstPurchaseTypeController(db);
            var all = ReadResult(await ctrl.Get(new MstPurchaseTypeSearchReq()));
            Assert.Equal(200, all.Status);
            Assert.Equal(4, all.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            var exact = ReadResult(await ctrl.Get(new MstPurchaseTypeSearchReq { PurchaseType = "BUYNEW" }));
            Assert.Equal(1, exact.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
            Assert.Equal("Mua mới", exact.Body.GetProperty("Lst_Mst_PurchaseType")[0].GetProperty("PurchaseTypeName").GetString());

            var like = ReadResult(await ctrl.Get(new MstPurchaseTypeSearchReq { KeyWord = "Đổi xe" }));
            Assert.Equal(1, like.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
        }
    }

    // 4. MstTempPrintTypeController
    [Fact]
    public async Task Wave11_MstTempPrintType_Get_DescOrderAndFilter()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstTempPrintTypeController(db);
            var all = ReadResult(await ctrl.Get(new MstTempPrintTypeSearchReq()));
            Assert.Equal(200, all.Status);
            var list = all.Body.GetProperty("Lst_Mst_TempPrintType");
            var count = all.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32();
            Assert.True(count >= 2);
            // OrderByDescending(TempPrintType)
            if (list.GetArrayLength() >= 2)
            {
                var first = list[0].GetProperty("TempPrintType").GetString()!;
                var second = list[1].GetProperty("TempPrintType").GetString()!;
                Assert.True(string.CompareOrdinal(first, second) >= 0);
            }
            // Exact filter & LIKE keyword
            var byCode = ReadResult(await ctrl.Get(new MstTempPrintTypeSearchReq { TempPrintType = list[0].GetProperty("TempPrintType").GetString() }));
            Assert.Equal(1, byCode.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
            var empty = ReadResult(await ctrl.Get(new MstTempPrintTypeSearchReq { KeyWord = "NO_SUCH_PRINT_TYPE_XYZ" }));
            Assert.Equal(0, empty.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
        }
    }

    // 5. RptMasterDataController
    [Fact]
    public async Task Wave11_RptMasterData_Guards_Get_And_Perform()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new RptMasterDataController(db);

            // Negative: invalid RptDateType -> 400
            var badType = ReadResult(await ctrl.Get(new RptMasterDataSearchReq { RptDateType = "", RptDateYear = "2026" }));
            Assert.Equal(400, badType.Status);
            Assert.Equal(LoyaltyErrors.Rpt_MasterData_Get_InvalidRptDateType, badType.Body.GetProperty("ErrorCode").GetString());

            // Negative: invalid RptDateYear -> 400
            var badYear = ReadResult(await ctrl.Get(new RptMasterDataSearchReq { RptDateType = "Month", RptDateYear = "abc" }));
            Assert.Equal(400, badYear.Status);
            Assert.Equal(LoyaltyErrors.Rpt_MasterData_Get_InvalidRptDateYear, badYear.Body.GetProperty("ErrorCode").GetString());

            // Negative: invalid RptDateQuarter -> 400
            var badQtr = ReadResult(await ctrl.Get(new RptMasterDataSearchReq { RptDateType = "Quarter", RptDateYear = "2026", RptDateQuarter = "9" }));
            Assert.Equal(400, badQtr.Status);
            Assert.Equal(LoyaltyErrors.Rpt_MasterData_Get_InvalidRptDateQuarter, badQtr.Body.GetProperty("ErrorCode").GetString());

            // Seed transactions in 2026-06 for SALES, INTRODUCTION, POINTCANCEL + Perform(TDate=2026-07-01 -> PeriodMonth=2026-06-01 per Report.cs:8101)
            db.CrdCardTransactions.AddRange(
                new CrdCardTransactionEntity
                {
                    MemberNo = "MEM001", CardNo = "CARD001", NetworkID = "3253935000", DLCode = "DL001",
                    DealPointType = "SALES", CardTypeUse = "S", PointChTotal = 350, AmountRef = 0,
                    CreateDTimeUTC = "2026-06-10 08:00:00", CreateBy = "TEST"
                },
                new CrdCardTransactionEntity
                {
                    MemberNo = "MEM001", CardNo = "CARD001", NetworkID = "3253935000", DLCode = "DL001",
                    DealPointType = "INTRODUCTION", CardTypeUse = "S", PointChTotal = 150, AmountRef = 0,
                    CreateDTimeUTC = "2026-06-12 09:00:00", CreateBy = "TEST"
                },
                new CrdCardTransactionEntity
                {
                    MemberNo = "MEM001", CardNo = "CARD001", NetworkID = "3253935000", DLCode = "DL001",
                    DealPointType = "POINTCANCEL", CardTypeUse = "S", PointChTotal = -80, AmountChTotal = -80,
                    CreateDTimeUTC = "2026-06-20 10:00:00", PointExpiryDTime = "2026-06-30", CreateBy = "TEST"
                }
            );
            await db.SaveChangesAsync();

            // Perform with TDate=2026-07-01 -> computes period 2026-06-01 (Month 6)
            var perf = ReadResult(await ctrl.Perform(new RptMasterDataPerformReq { TDate = "2026-07-01" }));
            Assert.Equal(200, perf.Status);
            Assert.Equal("2026-06-01", perf.Body.GetProperty("PeriodMonth").GetString());
            var perfMaster = perf.Body.GetProperty("Rpt_MasterData");
            Assert.Equal(350d, perfMaster.GetProperty("PointSales").GetDouble());
            Assert.Equal(150d, perfMaster.GetProperty("PointIntroduction").GetDouble());
            Assert.Equal(80d, perfMaster.GetProperty("PointCancel").GetDouble());
            // FlagRoot == "0" excludes HTV & FlagActive=0 DL003 -> only DL001 & DL002
            var perfSpecs = perf.Body.GetProperty("Lst_Rpt_MasterDataSpec");
            for (var i = 0; i < perfSpecs.GetArrayLength(); i++)
                Assert.NotEqual("HTV", perfSpecs[i].GetProperty("DLCPCode").GetString());

            var getM = ReadResult(await ctrl.Get(new RptMasterDataSearchReq { RptDateType = "Month", RptDateYear = "2026", RptDateMonth = "6" }));
            Assert.Equal(200, getM.Status);
            Assert.Equal(1, getM.Body.GetProperty("Lst_Rpt_MasterData").GetArrayLength());
            Assert.Equal(350d, getM.Body.GetProperty("Lst_Rpt_MasterData")[0].GetProperty("PointSales").GetDouble());

            // Get Year -> aggregates
            var getY = ReadResult(await ctrl.Get(new RptMasterDataSearchReq { RptDateType = "Year", RptDateYear = "2026" }));
            Assert.Equal(200, getY.Status);
            Assert.True(getY.Body.GetProperty("Lst_Rpt_MasterData").GetArrayLength() >= 1);
        }
    }

    // 6. SysGroupController
    [Fact]
    public async Task Wave11_SysGroup_Crud_PartialUpdate_TransactionalDelete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new SysGroupController(db);

            // Negative: invalid GroupCode -> 400
            var bad = ReadResult(await ctrl.Create(new SysGroupWriteReq { GroupCode = "", GroupName = "X" }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.Sys_Group_Create_InvalidGroupCode, bad.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new SysGroupWriteReq
            {
                Sys_Group = new SysGroupItemReq { GroupCode = "QA_TEAM", GroupName = "Nhóm QA", MST = "0100100099", NetworkID = "3253935000" }
            }));
            Assert.Equal(200, created.Status);

            // Duplicate -> 409
            var dup = ReadResult(await ctrl.Create(new SysGroupWriteReq { GroupCode = "QA_TEAM", GroupName = "Dup" }));
            Assert.Equal(409, dup.Status);
            Assert.Equal(LoyaltyErrors.Sys_Group_CheckDB_GroupCodeExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Partial Update Ft_Cols_Upd=Sys_Group.NetworkID preserves GroupName & MST
            var upd = ReadResult(await ctrl.Update(new SysGroupWriteReq
            {
                Ft_Cols_Upd = "Sys_Group.NetworkID",
                Sys_Group = new SysGroupItemReq { GroupCode = "QA_TEAM", GroupName = "Wipe", MST = "000", NetworkID = "3253938888" }
            }));
            Assert.Equal(200, upd.Status);
            var grp = await db.SysGroups.AsNoTracking().FirstAsync(x => x.GroupCode == "QA_TEAM");
            Assert.Equal("3253938888", grp.NetworkID);
            Assert.Equal("Nhóm QA", grp.GroupName);
            Assert.Equal("0100100099", grp.MST);

            // Add access row for QA_TEAM then Delete group -> removes both in transaction
            db.SysAccesses.Add(new SysAccessEntity { GroupCode = "QA_TEAM", ObjectCode = "MENU_LOYALTY_MEMBER", NetworkID = "3253938888" });
            await db.SaveChangesAsync();

            var del = ReadResult(await ctrl.Delete(new SysGroupWriteReq { GroupCode = "QA_TEAM" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.SysGroups.AnyAsync(x => x.GroupCode == "QA_TEAM"));
            Assert.False(await db.SysAccesses.AnyAsync(x => x.GroupCode == "QA_TEAM"));

            // DeleteMultiple in transaction
            await ctrl.Create(new SysGroupWriteReq { GroupCode = "QA_M1", GroupName = "Multi 1" });
            await ctrl.Create(new SysGroupWriteReq { GroupCode = "QA_M2", GroupName = "Multi 2" });
            var delMulti = ReadResult(await ctrl.DeleteMultiple([new SysGroupItemReq { GroupCode = "QA_M1" }, new SysGroupItemReq { GroupCode = "QA_M2" }]));
            Assert.Equal(200, delMulti.Status);
            Assert.Equal(2, delMulti.Body.GetProperty("Deleted").GetArrayLength());
            Assert.False(await db.SysGroups.AnyAsync(x => x.GroupCode == "QA_M1" || x.GroupCode == "QA_M2"));
        }
    }

    // 7. SysAccessController
    [Fact]
    public async Task Wave11_SysAccess_ScopedSave_Guards_And_Join()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new SysAccessController(db);

            // Negative: unknown group -> 404
            var badGrp = ReadResult(await ctrl.Save(new SysAccessSaveReq { GroupCode = "NO_GRP", Lst_Sys_Access = [] }));
            Assert.Equal(404, badGrp.Status);
            Assert.Equal(LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, badGrp.Body.GetProperty("ErrorCode").GetString());

            // Negative: Scoped=true empty list without AllowClearAll -> 400 anti-wipe
            var badEmpty = ReadResult(await ctrl.Save(new SysAccessSaveReq { GroupCode = "HTV_OP", Scoped = true, Lst_Sys_Access = [] }));
            Assert.Equal(400, badEmpty.Status);
            Assert.Equal(LoyaltyErrors.Sys_Access_Save_InputTblDtlNotFound, badEmpty.Body.GetProperty("ErrorCode").GetString());

            // Negative: unknown ObjectCode -> 400
            var badObj = ReadResult(await ctrl.Save(new SysAccessSaveReq
            {
                GroupCode = "HTV_OP",
                Scoped = true,
                Lst_Sys_Access = [new SysAccessItemReq { ObjectCode = "NO_SUCH_OBJ" }]
            }));
            Assert.Equal(400, badObj.Status);
            Assert.Equal(LoyaltyErrors.Sys_Object_CheckDB_ObjectCodeNotFound, badObj.Body.GetProperty("ErrorCode").GetString());

            // Save HTV_OP only -> preserves ADMIN access rows
            var adminBefore = await db.SysAccesses.CountAsync(a => a.GroupCode == "ADMIN");
            var saved = ReadResult(await ctrl.Save(new SysAccessSaveReq
            {
                GroupCode = "HTV_OP",
                Scoped = true,
                Lst_Sys_Access = [new SysAccessItemReq { ObjectCode = "MENU_LOYALTY_MEMBER" }, new SysAccessItemReq { ObjectCode = "BTN_MEMBER_APPROVE" }]
            }));
            Assert.Equal(200, saved.Status);
            Assert.Equal(adminBefore, await db.SysAccesses.CountAsync(a => a.GroupCode == "ADMIN"));

            var getOp = ReadResult(await ctrl.Get(new SysAccessSearchReq { GroupCode = "HTV_OP" }));
            Assert.Equal(2, getOp.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
            Assert.Equal("Duyệt hội viên", getOp.Body.GetProperty("Lst_Sys_Access")[0].GetProperty("so_ObjectName").GetString());
        }
    }

    // 8. SysObjectController
    [Fact]
    public async Task Wave11_SysObject_Get_MultiTypeFilter()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new SysObjectController(db);
            var mb = ReadResult(await ctrl.Get(new SysObjectSearchReq { ObjectType = "'MENU','BUTTON'", FlagActive = "1" }));
            Assert.Equal(200, mb.Status);
            Assert.Equal(4, mb.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            var fn = ReadResult(await ctrl.Get(new SysObjectSearchReq { ObjectType = "FUNC" }));
            Assert.Equal(1, fn.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
            Assert.Equal("3253935000", fn.Body.GetProperty("Lst_Sys_Object")[0].GetProperty("NetworkID").GetString());

            // NetworkID exact + KeyWord LIKE + negative empty
            var byNet = ReadResult(await ctrl.Get(new SysObjectSearchReq { NetworkID = "3253935000", KeyWord = "Hội viên" }));
            Assert.True(byNet.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32() >= 1);

            var none = ReadResult(await ctrl.Get(new SysObjectSearchReq { NetworkID = "9999999999" }));
            Assert.Equal(0, none.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
        }
    }
}
