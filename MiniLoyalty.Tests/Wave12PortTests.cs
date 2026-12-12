using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using Xunit;

namespace MiniLoyalty.Tests;

public class Wave12PortTests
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

    // 1. SysUserInGroupController
    [Fact]
    public async Task Wave12_SysUserInGroup_Get_And_Save_ScopedAntiWipe()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new SysUserInGroupController(db);

            // Get seeded
            var list = ReadResult(await ctrl.Get(new SysUserInGroupSearchReq { GroupCode = "SYSADMIN" }));
            Assert.Equal(200, list.Status);
            Assert.Equal(1, list.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            // Negative: Scoped=true & empty list -> 400 Sys_UserInGroup_Save_InputTblDtlNotFound
            var emptyScoped = ReadResult(await ctrl.Save(new SysUserInGroupSaveReq
            {
                GroupCode = "HTV_OP",
                Scoped = true,
                AllowClearAll = false,
                Lst_Sys_UserInGroup = []
            }));
            Assert.Equal(400, emptyScoped.Status);
            Assert.Equal(LoyaltyErrors.Sys_UserInGroup_Save_InputTblDtlNotFound, emptyScoped.Body.GetProperty("ErrorCode").GetString());

            // Negative: unknown UserCode -> 400 Sys_User_CheckDB_UserCodeNotFound
            var badUser = ReadResult(await ctrl.Save(new SysUserInGroupSaveReq
            {
                GroupCode = "HTV_OP",
                Scoped = true,
                Lst_Sys_UserInGroup = [new SysUserInGroupItemReq { UserCode = "ghost@htv.vn" }]
            }));
            Assert.Equal(400, badUser.Status);
            Assert.Equal(LoyaltyErrors.Sys_User_CheckDB_UserCodeNotFound, badUser.Body.GetProperty("ErrorCode").GetString());

            // Save valid -> 200
            var ok = ReadResult(await ctrl.Save(new SysUserInGroupSaveReq
            {
                GroupCode = "HTV_OP",
                Scoped = true,
                NetworkID = "3253939000",
                MST = "0100100999",
                Lst_Sys_UserInGroup = [new SysUserInGroupItemReq { UserCode = "dl001@vinacoredongdo.vn" }]
            }));
            Assert.Equal(200, ok.Status);
            var saved = await db.SysUserInGroups.AsNoTracking().FirstAsync(x => x.GroupCode == "HTV_OP");
            Assert.Equal("dl001@vinacoredongdo.vn", saved.UserCode);
            Assert.Equal("3253939000", saved.NetworkID);
            Assert.Equal("0100100999", saved.MST);
        }
    }

    // 2. MstWardController
    [Fact]
    public async Task Wave12_MstWard_Crud_Guards_PartialUpdate_AntiWipe()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstWardController(db);

            // Negative: empty WardCode -> 400 Mst_Ward_Create_InvalidWardCode
            var bad = ReadResult(await ctrl.Create(new MstWardWriteReq { WardCode = "", ProvinceCode = "01", DistrictCode = "005", WardName = "X" }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.Mst_Ward_Create_InvalidWardCode, bad.Body.GetProperty("ErrorCode").GetString());

            // Negative: unknown DistrictCode -> 400 Mst_District_CheckDB_DistrictNotFound
            var badDist = ReadResult(await ctrl.Create(new MstWardWriteReq { WardCode = "99999", ProvinceCode = "01", DistrictCode = "NOPE", WardName = "Phường Test" }));
            Assert.Equal(400, badDist.Status);
            Assert.Equal(LoyaltyErrors.Mst_District_CheckDB_DistrictNotFound, badDist.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstWardWriteReq
            {
                Mst_Ward = new MstWardItemReq { WardCode = "00099", ProvinceCode = "01", DistrictCode = "005", WardName = "Phường Nghĩa Tân", NetworkID = "3253935000" }
            }));
            Assert.Equal(200, created.Status);

            // Duplicate -> 409
            var dup = ReadResult(await ctrl.Create(new MstWardWriteReq { WardCode = "00099", ProvinceCode = "01", DistrictCode = "005", WardName = "Dup" }));
            Assert.Equal(409, dup.Status);
            Assert.Equal(LoyaltyErrors.Mst_Ward_CheckDB_WardExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Partial Update Ft_Cols_Upd=Mst_Ward.NetworkID preserves WardName & FlagActive
            var upd = ReadResult(await ctrl.Update(new MstWardWriteReq
            {
                Ft_Cols_Upd = "Mst_Ward.NetworkID",
                Mst_Ward = new MstWardItemReq { WardCode = "00099", WardName = "WipeName", NetworkID = "3253939888", FlagActive = "0" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstWards.AsNoTracking().FirstAsync(x => x.WardCode == "00099");
            Assert.Equal("3253939888", row.NetworkID);
            Assert.Equal("Phường Nghĩa Tân", row.WardName);
            Assert.Equal("1", row.FlagActive);

            // Delete -> 200
            var del = ReadResult(await ctrl.Delete(new MstWardWriteReq { WardCode = "00099" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MstWards.AnyAsync(x => x.WardCode == "00099"));
        }
    }

    // 3. MstOrgController
    [Fact]
    public async Task Wave12_MstOrg_Crud_And_PartialUpdate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstOrgController(db);

            // Negative: empty OrgID -> 400 Mst_Org_Create_InvalidOrgID
            var bad = ReadResult(await ctrl.Create(new MstOrgWriteReq { OrgID = "" }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.Mst_Org_Create_InvalidOrgID, bad.Body.GetProperty("ErrorCode").GetString());

            // Create child org -> 200 (OrgLevel = 2)
            var created = ReadResult(await ctrl.Create(new MstOrgWriteReq
            {
                Mst_Org = new MstOrgItemReq { OrgID = "3253935099", OrgParent = "3253935000", MST = "0100100099", Remark = "Đại lý Test" }
            }));
            Assert.Equal(200, created.Status);
            Assert.Equal(2, created.Body.GetProperty("Mst_Org").GetProperty("OrgLevel").GetInt32());

            // Partial Update Ft_Cols_Upd=Mst_Org.MST preserves Remark
            var upd = ReadResult(await ctrl.Update(new MstOrgWriteReq
            {
                Ft_Cols_Upd = "Mst_Org.MST",
                Mst_Org = new MstOrgItemReq { OrgID = "3253935099", MST = "0100100888", Remark = "WipeRemark" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstOrgs.AsNoTracking().FirstAsync(x => x.OrgID == "3253935099");
            Assert.Equal("0100100888", row.MST);
            Assert.Equal("Đại lý Test", row.Remark);

            // Delete -> 200
            var del = ReadResult(await ctrl.Delete(new MstOrgWriteReq { OrgID = "3253935099" }));
            Assert.Equal(200, del.Status);
        }
    }

    // 4. MstDepartmentController
    [Fact]
    public async Task Wave12_MstDepartment_Crud_PartialUpdate_DeleteMultiple()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstDepartmentController(db);

            // Negative: empty DepartmentCode -> 400
            var bad = ReadResult(await ctrl.Create(new MstDepartmentWriteReq { DepartmentCode = "", DepartmentName = "X" }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.Mst_Department_Create_InvalidDepartmentCode, bad.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstDepartmentWriteReq
            {
                Mst_Department = new MstDepartmentItemReq
                {
                    DepartmentCode = "MKT",
                    OrgID = "3253935000",
                    DepartmentCodeParent = "HO",
                    MST = "0100100001",
                    DepartmentName = "Phòng Marketing",
                    DepartmentDesc = "Truyền thông"
                }
            }));
            Assert.Equal(200, created.Status);

            // Negative: duplicate DepartmentName in same OrgID -> 409
            var dupName = ReadResult(await ctrl.Create(new MstDepartmentWriteReq
            {
                DepartmentCode = "MKT2",
                OrgID = "3253935000",
                DepartmentName = "Phòng Marketing"
            }));
            Assert.Equal(409, dupName.Status);
            Assert.Equal(LoyaltyErrors.Mst_Department_CheckDB_DepartmentNameExist, dupName.Body.GetProperty("ErrorCode").GetString());

            // Partial Update Ft_Cols_Upd=Mst_Department.MST preserves DepartmentName & DepartmentDesc
            var upd = ReadResult(await ctrl.Update(new MstDepartmentWriteReq
            {
                Ft_Cols_Upd = "Mst_Department.MST",
                Mst_Department = new MstDepartmentItemReq { DepartmentCode = "MKT", MST = "0100100777", DepartmentName = "Wipe", DepartmentDesc = "Wipe" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstDepartments.AsNoTracking().FirstAsync(x => x.DepartmentCode == "MKT");
            Assert.Equal("0100100777", row.MST);
            Assert.Equal("Phòng Marketing", row.DepartmentName);
            Assert.Equal("Truyền thông", row.DepartmentDesc);

            // DeleteMultiple -> 200
            var delMulti = ReadResult(await ctrl.DeleteMultiple(new MstDepartmentDeleteMultiReq { DepartmentCodes = ["MKT"] }));
            Assert.Equal(200, delMulti.Status);
            Assert.False(await db.MstDepartments.AnyAsync(x => x.DepartmentCode == "MKT"));
        }
    }

    // 5. MstPositionController
    [Fact]
    public async Task Wave12_MstPosition_Crud_PartialUpdate_DeleteMultiple()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstPositionController(db);

            // Negative: missing OrgID -> 400
            var badOrg = ReadResult(await ctrl.Create(new MstPositionWriteReq { OrgID = "", PositionCode = "P1", PositionName = "N1" }));
            Assert.Equal(400, badOrg.Status);
            Assert.Equal(LoyaltyErrors.Mst_Position_CreateX_InvalidOrgID, badOrg.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstPositionWriteReq
            {
                Mst_Position = new MstPositionItemReq
                {
                    OrgID = "3253935000",
                    PositionCode = "LEAD",
                    PositionName = "Trưởng nhóm",
                    PositionDesc = "Nhóm nghiệp vụ",
                    Remark = "KeepPosRemark"
                }
            }));
            Assert.Equal(200, created.Status);

            // Partial Update Ft_Cols_Upd=Mst_Position.PositionDesc preserves PositionName & Remark
            var upd = ReadResult(await ctrl.Update(new MstPositionWriteReq
            {
                Ft_Cols_Upd = "Mst_Position.PositionDesc",
                Mst_Position = new MstPositionItemReq { OrgID = "3253935000", PositionCode = "LEAD", PositionName = "Wipe", PositionDesc = "UpdatedDesc", Remark = "Wipe" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstPositions.AsNoTracking().FirstAsync(x => x.OrgID == "3253935000" && x.PositionCode == "LEAD");
            Assert.Equal("UpdatedDesc", row.PositionDesc);
            Assert.Equal("Trưởng nhóm", row.PositionName);
            Assert.Equal("KeepPosRemark", row.Remark);

            // DeleteMultiple -> 200
            var del = ReadResult(await ctrl.DeleteMultiple(new MstPositionDeleteMultiReq
            {
                Lst_Mst_Position = [new MstPositionItemReq { OrgID = "3253935000", PositionCode = "LEAD" }]
            }));
            Assert.Equal(200, del.Status);
        }
    }

    // 6. MstGenderController
    [Fact]
    public async Task Wave12_MstGender_Get_ExactAndLike()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstGenderController(db);
            var all = ReadResult(await ctrl.Get(new MstGenderSearchReq()));
            Assert.Equal(200, all.Status);
            Assert.Equal(3, all.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            var exact = ReadResult(await ctrl.Get(new MstGenderSearchReq { GenderCode = "FEMALE" }));
            Assert.Equal(1, exact.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
            Assert.Equal("Nữ", exact.Body.GetProperty("Lst_Mst_Gender")[0].GetProperty("Gender").GetString());
        }
    }

    // 7. MstGradeController
    [Fact]
    public async Task Wave12_MstGrade_Crud_PartialUpdate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstGradeController(db);

            // Negative: empty GradeCode -> 400
            var bad = ReadResult(await ctrl.Create(new MstGradeWriteReq { GradeCode = "", GradeName = "X" }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.Mst_Grade_CreateX_InvalidGradeCode, bad.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstGradeWriteReq
            {
                Mst_Grade = new MstGradeItemReq { GradeCode = "LV9", GradeName = "Cố vấn cao cấp", GradeDesc = "KeepGradeDesc" }
            }));
            Assert.Equal(200, created.Status);

            // Partial Update Ft_Cols_Upd=Mst_Grade.FlagActive preserves GradeName & GradeDesc
            var upd = ReadResult(await ctrl.Update(new MstGradeWriteReq
            {
                Ft_Cols_Upd = "Mst_Grade.FlagActive",
                Mst_Grade = new MstGradeItemReq { GradeCode = "LV9", GradeName = "Wipe", GradeDesc = "Wipe", FlagActive = "0" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstGrades.AsNoTracking().FirstAsync(x => x.GradeCode == "LV9");
            Assert.Equal("0", row.FlagActive);
            Assert.Equal("Cố vấn cao cấp", row.GradeName);
            Assert.Equal("KeepGradeDesc", row.GradeDesc);

            // Delete -> 200
            var del = ReadResult(await ctrl.Delete(new MstGradeWriteReq { GradeCode = "LV9" }));
            Assert.Equal(200, del.Status);
        }
    }

    // 8. MstLeaveTypeController
    [Fact]
    public async Task Wave12_MstLeaveType_Crud_PartialUpdate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstLeaveTypeController(db);

            // Negative: missing FlagUnPaid -> 400
            var bad = ReadResult(await ctrl.Create(new MstLeaveTypeWriteReq { LeaveTypeCode = "LT1", LeaveType = "Test", FlagUnPaid = "", FlagInsurance = "0" }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.Mst_LeaveType_CreateX_InvalidFlagUnPaid, bad.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstLeaveTypeWriteReq
            {
                Mst_LeaveType = new MstLeaveTypeItemReq
                {
                    LeaveTypeCode = "MATERNITY",
                    LeaveType = "Nghỉ thai sản",
                    LeaveTypeDesc = "Theo quy định BHXH",
                    FlagUnPaid = "0",
                    FlagInsurance = "1"
                }
            }));
            Assert.Equal(200, created.Status);

            // Partial Update Ft_Cols_Upd=Mst_LeaveType.NetworkID preserves LeaveType & FlagInsurance
            var upd = ReadResult(await ctrl.Update(new MstLeaveTypeWriteReq
            {
                Ft_Cols_Upd = "Mst_LeaveType.NetworkID",
                Mst_LeaveType = new MstLeaveTypeItemReq { LeaveTypeCode = "MATERNITY", LeaveType = "Wipe", FlagInsurance = "0", NetworkID = "3253939111" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstLeaveTypes.AsNoTracking().FirstAsync(x => x.LeaveTypeCode == "MATERNITY");
            Assert.Equal("3253939111", row.NetworkID);
            Assert.Equal("Nghỉ thai sản", row.LeaveType);
            Assert.Equal("1", row.FlagInsurance);

            // Delete -> 200
            var del = ReadResult(await ctrl.Delete(new MstLeaveTypeWriteReq { LeaveTypeCode = "MATERNITY" }));
            Assert.Equal(200, del.Status);
        }
    }
}
