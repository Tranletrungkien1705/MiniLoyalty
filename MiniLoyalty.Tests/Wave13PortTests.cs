using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using Xunit;

namespace MiniLoyalty.Tests;

public class Wave13PortTests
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

    // 1. MstDisciplineController
    [Fact]
    public async Task Wave13_MstDiscipline_Crud_PartialUpdate_DeleteMultiple()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstDisciplineController(db);

            // Negative: empty DisciplineCode -> 400
            var badCode = ReadResult(await ctrl.Create(new MstDisciplineWriteReq { DisciplineCode = "", DisciplineName = "X" }));
            Assert.Equal(400, badCode.Status);
            Assert.Equal(LoyaltyErrors.Mst_Discipline_CreateX_InvalidDisciplineCode, badCode.Body.GetProperty("ErrorCode").GetString());

            // Negative: empty DisciplineName -> 400
            var badName = ReadResult(await ctrl.Create(new MstDisciplineWriteReq { DisciplineCode = "D1", DisciplineName = "" }));
            Assert.Equal(400, badName.Status);
            Assert.Equal(LoyaltyErrors.Mst_Discipline_CreateX_InvalidDisciplineName, badName.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstDisciplineWriteReq
            {
                Mst_Discipline = new MstDisciplineItemReq { DisciplineCode = "DINHCHI", DisciplineName = "Đình chỉ công tác", DisciplineDesc = "Tạm đình chỉ", NetworkID = "3253935000" }
            }));
            Assert.Equal(200, created.Status);

            // Duplicate -> 409
            var dup = ReadResult(await ctrl.Create(new MstDisciplineWriteReq { DisciplineCode = "DINHCHI", DisciplineName = "Dup" }));
            Assert.Equal(409, dup.Status);
            Assert.Equal(LoyaltyErrors.Mst_Discipline_CheckDB_DisciplineCodeExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Partial Update Ft_Cols_Upd=Mst_Discipline.NetworkID preserves DisciplineName & DisciplineDesc
            var upd = ReadResult(await ctrl.Update(new MstDisciplineWriteReq
            {
                Ft_Cols_Upd = "Mst_Discipline.NetworkID",
                Mst_Discipline = new MstDisciplineItemReq { DisciplineCode = "DINHCHI", DisciplineName = "WipeName", DisciplineDesc = "WipeDesc", NetworkID = "3253939888" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstDisciplines.AsNoTracking().FirstAsync(x => x.DisciplineCode == "DINHCHI");
            Assert.Equal("3253939888", row.NetworkID);
            Assert.Equal("Đình chỉ công tác", row.DisciplineName);
            Assert.Equal("Tạm đình chỉ", row.DisciplineDesc);

            // Get with KeyWord LIKE
            var list = ReadResult(await ctrl.Get(new MstDisciplineSearchReq { KeyWord = "đình chỉ" }));
            Assert.Equal(200, list.Status);
            Assert.Equal(1, list.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            // DeleteMultiple
            var delMulti = ReadResult(await ctrl.DeleteMultiple(new MstDisciplineDeleteMultiReq { DisciplineCodes = ["DINHCHI"] }));
            Assert.Equal(200, delMulti.Status);
            Assert.Equal(1, delMulti.Body.GetProperty("DeletedCount").GetInt32());
            Assert.False(await db.MstDisciplines.AnyAsync(x => x.DisciplineCode == "DINHCHI"));
        }
    }

    // 2. MstEthnicCategoryController
    [Fact]
    public async Task Wave13_MstEthnicCategory_Get_And_KeyWordLike()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstEthnicCategoryController(db);
            var all = ReadResult(await ctrl.Get(new MstEthnicCategorySearchReq { FlagActive = "1" }));
            Assert.Equal(200, all.Status);
            Assert.Equal(4, all.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            var like = ReadResult(await ctrl.Get(new MstEthnicCategorySearchReq { KeyWord = "mường" }));
            Assert.Equal(200, like.Status);
            Assert.Equal(1, like.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
        }
    }

    // 3. MstFamilyStatusController
    [Fact]
    public async Task Wave13_MstFamilyStatus_Get_And_KeyWordLike()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstFamilyStatusController(db);
            var all = ReadResult(await ctrl.Get(new MstFamilyStatusSearchReq { FlagActive = "1" }));
            Assert.Equal(200, all.Status);
            Assert.Equal(3, all.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            var like = ReadResult(await ctrl.Get(new MstFamilyStatusSearchReq { KeyWord = "kết hôn" }));
            Assert.Equal(200, like.Status);
            Assert.Equal(2, like.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            var likeSingle = ReadResult(await ctrl.Get(new MstFamilyStatusSearchReq { KeyWord = "độc thân" }));
            Assert.Equal(200, likeSingle.Status);
            Assert.Equal(1, likeSingle.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
        }
    }

    // 4. MstLeaveDayController
    [Fact]
    public async Task Wave13_MstLeaveDay_Crud_NumericGuards_PartialUpdate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstLeaveDayController(db);

            // Negative: empty LeaveDayCodeSys -> 400
            var badCode = ReadResult(await ctrl.Create(new MstLeaveDayWriteReq { LeaveDayCodeSys = "", NormalLeaveDay = 12, MinDevotedYear = 0, LeaveDaySpecial = 0, LeaveDayJob = 0 }));
            Assert.Equal(400, badCode.Status);
            Assert.Equal(LoyaltyErrors.Mst_LeaveDay_CreateX_InvalidLeaveDayCodeSys, badCode.Body.GetProperty("ErrorCode").GetString());

            // Negative: NormalLeaveDay < 0 -> 400
            var badNormal = ReadResult(await ctrl.Create(new MstLeaveDayWriteReq { LeaveDayCodeSys = "LD_X", NormalLeaveDay = -1, MinDevotedYear = 0, LeaveDaySpecial = 0, LeaveDayJob = 0 }));
            Assert.Equal(400, badNormal.Status);
            Assert.Equal(LoyaltyErrors.Mst_LeaveDay_CreateX_InvalidNormalLeaveDay, badNormal.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstLeaveDayWriteReq
            {
                Mst_LeaveDay = new MstLeaveDayItemReq { LeaveDayCodeSys = "LD_15", NormalLeaveDay = 15, MinDevotedYear = 10, LeaveDaySpecial = 2, LeaveDayJob = 1, Remark = "Thâm niên 10 năm", NetworkID = "3253935000" }
            }));
            Assert.Equal(200, created.Status);

            // Partial Update Ft_Cols_Upd=Mst_LeaveDay.NormalLeaveDay,Mst_LeaveDay.NetworkID preserves Remark & LeaveDaySpecial
            var upd = ReadResult(await ctrl.Update(new MstLeaveDayWriteReq
            {
                Ft_Cols_Upd = "Mst_LeaveDay.NormalLeaveDay,Mst_LeaveDay.NetworkID",
                Mst_LeaveDay = new MstLeaveDayItemReq { LeaveDayCodeSys = "LD_15", NormalLeaveDay = 16, LeaveDaySpecial = 99, Remark = "WipeRemark", NetworkID = "3253939777" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstLeaveDays.AsNoTracking().FirstAsync(x => x.LeaveDayCodeSys == "LD_15");
            Assert.Equal(16, row.NormalLeaveDay);
            Assert.Equal(2, row.LeaveDaySpecial);
            Assert.Equal("Thâm niên 10 năm", row.Remark);
            Assert.Equal("3253939777", row.NetworkID);

            // DeleteMultiple
            var delMulti = ReadResult(await ctrl.DeleteMultiple(new MstLeaveDayDeleteMultiReq { LeaveDayCodeSyss = ["LD_15"] }));
            Assert.Equal(200, delMulti.Status);
            Assert.False(await db.MstLeaveDays.AnyAsync(x => x.LeaveDayCodeSys == "LD_15"));
        }
    }

    // 5. MstMajorGroupController
    [Fact]
    public async Task Wave13_MstMajorGroup_Crud_PartialUpdate_DeleteMultiple()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstMajorGroupController(db);

            // Negative: empty MajorGroupCode -> 400
            var badCode = ReadResult(await ctrl.Create(new MstMajorGroupWriteReq { MajorGroupCode = "", MajorGroupName = "X" }));
            Assert.Equal(400, badCode.Status);
            Assert.Equal(LoyaltyErrors.Mst_MajorGroup_CreateX_InvalidMajorGroupCode, badCode.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstMajorGroupWriteReq
            {
                Mst_MajorGroup = new MstMajorGroupItemReq { MajorGroupCode = "MECH", MajorGroupName = "Cơ khí chế tạo", MajorGroupDesc = "Nhóm cơ khí", NetworkID = "3253935000" }
            }));
            Assert.Equal(200, created.Status);

            // Partial Update Ft_Cols_Upd=Mst_MajorGroup.NetworkID preserves MajorGroupName
            var upd = ReadResult(await ctrl.Update(new MstMajorGroupWriteReq
            {
                Ft_Cols_Upd = "Mst_MajorGroup.NetworkID",
                Mst_MajorGroup = new MstMajorGroupItemReq { MajorGroupCode = "MECH", MajorGroupName = "WipeName", NetworkID = "3253939666" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstMajorGroups.AsNoTracking().FirstAsync(x => x.MajorGroupCode == "MECH");
            Assert.Equal("3253939666", row.NetworkID);
            Assert.Equal("Cơ khí chế tạo", row.MajorGroupName);

            // DeleteMultiple
            var delMulti = ReadResult(await ctrl.DeleteMultiple(new MstMajorGroupDeleteMultiReq { MajorGroupCodes = ["MECH"] }));
            Assert.Equal(200, delMulti.Status);
            Assert.False(await db.MstMajorGroups.AnyAsync(x => x.MajorGroupCode == "MECH"));
        }
    }

    // 6. MstMajorController
    [Fact]
    public async Task Wave13_MstMajor_Crud_MajorGroupGuard_PartialUpdate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstMajorController(db);

            // Negative: unknown MajorGroupCode -> 400 Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound
            var badGroup = ReadResult(await ctrl.Create(new MstMajorWriteReq { MajorCode = "EV", MajorName = "Xe điện", MajorGroupCode = "NO_SUCH_GROUP" }));
            Assert.Equal(400, badGroup.Status);
            Assert.Equal(LoyaltyErrors.Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound, badGroup.Body.GetProperty("ErrorCode").GetString());

            // Negative: inactive MajorGroup -> 400 Mst_MajorGroup_CheckDB_FlagActiveNotMatched
            db.MstMajorGroups.Add(new MstMajorGroupEntity { MajorGroupCode = "INACT", NetworkID = "3253935000", MajorGroupName = "Ngưng", FlagActive = "0" });
            await db.SaveChangesAsync();
            var inactiveGroup = ReadResult(await ctrl.Create(new MstMajorWriteReq { MajorCode = "EV", MajorName = "Xe điện", MajorGroupCode = "INACT" }));
            Assert.Equal(400, inactiveGroup.Status);
            Assert.Equal(LoyaltyErrors.Mst_MajorGroup_CheckDB_FlagActiveNotMatched, inactiveGroup.Body.GetProperty("ErrorCode").GetString());

            // Create valid -> 200
            var created = ReadResult(await ctrl.Create(new MstMajorWriteReq
            {
                Mst_Major = new MstMajorItemReq { MajorCode = "EV_TECH", MajorName = "Kỹ thuật Xe điện", MajorDesc = "EV & Pin", MajorGroupCode = "AUTO", NetworkID = "3253935000" }
            }));
            Assert.Equal(200, created.Status);

            // Partial Update Ft_Cols_Upd=Mst_Major.NetworkID preserves MajorName & MajorGroupCode
            var upd = ReadResult(await ctrl.Update(new MstMajorWriteReq
            {
                Ft_Cols_Upd = "Mst_Major.NetworkID",
                Mst_Major = new MstMajorItemReq { MajorCode = "EV_TECH", MajorName = "Wipe", MajorGroupCode = "IT", NetworkID = "3253939555" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstMajors.AsNoTracking().FirstAsync(x => x.MajorCode == "EV_TECH");
            Assert.Equal("3253939555", row.NetworkID);
            Assert.Equal("Kỹ thuật Xe điện", row.MajorName);
            Assert.Equal("AUTO", row.MajorGroupCode);

            // Delete -> 200
            var del = ReadResult(await ctrl.Delete(new MstMajorWriteReq { MajorCode = "EV_TECH" }));
            Assert.Equal(200, del.Status);
        }
    }

    // 7. MstPersonalBackgroundController
    [Fact]
    public async Task Wave13_MstPersonalBackground_Get_And_KeyWordLike()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstPersonalBackgroundController(db);
            var all = ReadResult(await ctrl.Get(new MstPersonalBackgroundSearchReq { FlagActive = "1" }));
            Assert.Equal(200, all.Status);
            Assert.Equal(3, all.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            var like = ReadResult(await ctrl.Get(new MstPersonalBackgroundSearchReq { KeyWord = "sinh viên" }));
            Assert.Equal(200, like.Status);
            Assert.Equal(1, like.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
        }
    }

    // 8. MstQualificationController
    [Fact]
    public async Task Wave13_MstQualification_Crud_PartialUpdate_DeleteMultiple()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstQualificationController(db);

            // Negative: empty QualificationCode -> 400
            var badCode = ReadResult(await ctrl.Create(new MstQualificationWriteReq { QualificationCode = "", QualificationName = "X" }));
            Assert.Equal(400, badCode.Status);
            Assert.Equal(LoyaltyErrors.Mst_Qualification_CreateX_InvalidQualificationCode, badCode.Body.GetProperty("ErrorCode").GetString());

            // Create -> 200
            var created = ReadResult(await ctrl.Create(new MstQualificationWriteReq
            {
                Mst_Qualification = new MstQualificationItemReq { QualificationCode = "TS", QualificationName = "Tiến sĩ", Remark = "Nghiên cứu sinh", NetworkID = "3253935000" }
            }));
            Assert.Equal(200, created.Status);

            // Partial Update Ft_Cols_Upd=Mst_Qualification.NetworkID preserves QualificationName & Remark
            var upd = ReadResult(await ctrl.Update(new MstQualificationWriteReq
            {
                Ft_Cols_Upd = "Mst_Qualification.NetworkID",
                Mst_Qualification = new MstQualificationItemReq { QualificationCode = "TS", QualificationName = "Wipe", Remark = "Wipe", NetworkID = "3253939444" }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstQualifications.AsNoTracking().FirstAsync(x => x.QualificationCode == "TS");
            Assert.Equal("3253939444", row.NetworkID);
            Assert.Equal("Tiến sĩ", row.QualificationName);
            Assert.Equal("Nghiên cứu sinh", row.Remark);

            // DeleteMultiple
            var delMulti = ReadResult(await ctrl.DeleteMultiple(new MstQualificationDeleteMultiReq { QualificationCodes = ["TS"] }));
            Assert.Equal(200, delMulti.Status);
            Assert.False(await db.MstQualifications.AnyAsync(x => x.QualificationCode == "TS"));
        }
    }

    // 9. W12 Polish Assertions (MstOrg BU recalc + flat OrgLevel, MstGender KeyWord LIKE, MstGrade & MstLeaveType DeleteMultiple)
    [Fact]
    public async Task Wave12_Polish_OrgBURecalc_GenderLike_GradeAndLeaveTypeDeleteMultiple()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            // MstOrg flat Create OrgLevel + OrgParent recalc
            var orgCtrl = new MstOrgController(db);
            var flatOrg = ReadResult(await orgCtrl.Create(new MstOrgWriteReq { OrgID = "3253935088", OrgParent = "3253935000", OrgLevel = 3, Remark = "FlatOrg" }));
            Assert.Equal(200, flatOrg.Status);
            Assert.Equal(3, flatOrg.Body.GetProperty("Mst_Org").GetProperty("OrgLevel").GetInt32());

            var reparent = ReadResult(await orgCtrl.Update(new MstOrgWriteReq
            {
                Ft_Cols_Upd = "Mst_Org.OrgParent",
                Mst_Org = new MstOrgItemReq { OrgID = "3253935088", OrgParent = "3253935001" }
            }));
            Assert.Equal(200, reparent.Status);
            var updatedOrg = await db.MstOrgs.AsNoTracking().FirstAsync(x => x.OrgID == "3253935088");
            Assert.Equal("3253935000.3253935001.3253935088", updatedOrg.OrgBUCode);
            Assert.Equal("3253935000.3253935001.3253935088%", updatedOrg.OrgBUPattern);
            Assert.Equal(3, updatedOrg.OrgLevel);

            // MstGender KeyWord LIKE
            var gdCtrl = new MstGenderController(db);
            var gdLike = ReadResult(await gdCtrl.Get(new MstGenderSearchReq { KeyWord = "nữ" }));
            Assert.Equal(200, gdLike.Status);
            Assert.Equal(1, gdLike.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            // MstGrade DeleteMultiple
            var grCtrl = new MstGradeController(db);
            Assert.Equal(200, ReadResult(await grCtrl.Create(new MstGradeWriteReq { GradeCode = "LV_TMP1", GradeName = "Tmp 1" })).Status);
            Assert.Equal(200, ReadResult(await grCtrl.Create(new MstGradeWriteReq { GradeCode = "LV_TMP2", GradeName = "Tmp 2" })).Status);
            var grDel = ReadResult(await grCtrl.DeleteMultiple(new MstGradeDeleteMultiReq { GradeCodes = ["LV_TMP1", "LV_TMP2"] }));
            Assert.Equal(200, grDel.Status);
            Assert.Equal(2, grDel.Body.GetProperty("DeletedCount").GetInt32());

            // MstLeaveType DeleteMultiple
            var ltCtrl = new MstLeaveTypeController(db);
            Assert.Equal(200, ReadResult(await ltCtrl.Create(new MstLeaveTypeWriteReq { LeaveTypeCode = "LT_TMP1", LeaveType = "Tmp 1", FlagUnPaid = "0", FlagInsurance = "0" })).Status);
            var ltDel = ReadResult(await ltCtrl.DeleteMultiple(new MstLeaveTypeDeleteMultiReq { LeaveTypeCodes = ["LT_TMP1"] }));
            Assert.Equal(200, ltDel.Status);
            Assert.Equal(1, ltDel.Body.GetProperty("DeletedCount").GetInt32());
        }
    }
}
