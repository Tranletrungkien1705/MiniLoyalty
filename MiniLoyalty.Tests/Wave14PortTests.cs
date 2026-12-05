using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using Xunit;

namespace MiniLoyalty.Tests;

public class Wave14PortTests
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

    // 1. MstQualificationFormController
    [Fact]
    public async Task Wave14_MstQualificationForm_Get_ExactCode_And_KeyWordLike()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstQualificationFormController(db);

            // Get all active seeded rows
            var all = ReadResult(await ctrl.Get(new MstQualificationFormSearchReq { FlagActive = "1" }));
            Assert.Equal(200, all.Status);
            Assert.Equal(3, all.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            // Exact code lookup (no partial match)
            var exactMiss = ReadResult(await ctrl.Get(new MstQualificationFormSearchReq { QualificationFormCode = "CHINH" }));
            Assert.Equal(200, exactMiss.Status);
            Assert.Equal(0, exactMiss.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            var exactHit = ReadResult(await ctrl.Get(new MstQualificationFormSearchReq { QualificationFormCode = "CHINHQUY" }));
            Assert.Equal(200, exactHit.Status);
            Assert.Equal(1, exactHit.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            // KeyWord LIKE with Vietnamese Đ/đ
            var like = ReadResult(await ctrl.Get(new MstQualificationFormSearchReq { KeyWord = "đào tạo" }));
            Assert.Equal(200, like.Status);
            Assert.Equal(1, like.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
        }
    }

    // 2. MstReligionCategoryController
    [Fact]
    public async Task Wave14_MstReligionCategory_Get_ExactCode_And_KeyWordLike()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstReligionCategoryController(db);

            var all = ReadResult(await ctrl.Get(new MstReligionCategorySearchReq { FlagActive = "1" }));
            Assert.Equal(200, all.Status);
            Assert.Equal(3, all.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            // Exact code lookup
            var exactMiss = ReadResult(await ctrl.Get(new MstReligionCategorySearchReq { ReligionCode = "PHAT_X" }));
            Assert.Equal(0, exactMiss.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            // KeyWord LIKE
            var like = ReadResult(await ctrl.Get(new MstReligionCategorySearchReq { KeyWord = "phật giáo" }));
            Assert.Equal(200, like.Status);
            Assert.Equal(1, like.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
        }
    }

    // 3. MstResignReasonController
    [Fact]
    public async Task Wave14_MstResignReason_Crud_Guards_PartialUpdate_DeleteMultiple()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstResignReasonController(db);

            // Negative: empty OrgID -> 400
            var badOrg = ReadResult(await ctrl.Create(new MstResignReasonWriteReq { OrgID = "", ReasonID = "RR_1", ResignReason = "Test" }));
            Assert.Equal(400, badOrg.Status);
            Assert.Equal(LoyaltyErrors.Mst_ResignReason_CreateX_InvalidOrgID, badOrg.Body.GetProperty("ErrorCode").GetString());

            // Negative: empty ReasonID without AutoGen -> 400
            var badReasonId = ReadResult(await ctrl.Create(new MstResignReasonWriteReq { OrgID = "3253935000", ReasonID = "", ResignReason = "Test" }));
            Assert.Equal(400, badReasonId.Status);
            Assert.Equal(LoyaltyErrors.Mst_ResignReason_CreateX_InvalidReasonID, badReasonId.Body.GetProperty("ErrorCode").GetString());

            // Negative: unknown OrgID -> 400 Mst_Org_CheckDB_OrgNotFound
            var missingOrg = ReadResult(await ctrl.Create(new MstResignReasonWriteReq { OrgID = "9999999999", ReasonID = "RR_1", ResignReason = "Test" }));
            Assert.Equal(400, missingOrg.Status);
            Assert.Equal(LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, missingOrg.Body.GetProperty("ErrorCode").GetString());

            // Negative: inactive Org -> 400 Mst_Org_CheckDB_FlagActiveNotMatched
            db.MstOrgs.Add(new MstOrgEntity { OrgID = "3253935999", NetworkID = "3253935000", OrgParent = "3253935000", OrgBUCode = "3253935000.3253935999", OrgBUPattern = "3253935000.3253935999%", OrgLevel = 2, FlagActive = "0" });
            await db.SaveChangesAsync();
            var inactiveOrg = ReadResult(await ctrl.Create(new MstResignReasonWriteReq { OrgID = "3253935999", ReasonID = "RR_1", ResignReason = "Test" }));
            Assert.Equal(400, inactiveOrg.Status);
            Assert.Equal(LoyaltyErrors.Mst_Org_CheckDB_FlagActiveNotMatched, inactiveOrg.Body.GetProperty("ErrorCode").GetString());

            // Negative: empty ResignReason -> 400
            var badText = ReadResult(await ctrl.Create(new MstResignReasonWriteReq { OrgID = "3253935000", ReasonID = "RR_1", ResignReason = "" }));
            Assert.Equal(400, badText.Status);
            Assert.Equal(LoyaltyErrors.Mst_ResignReason_CreateX_InvalidResignReason, badText.Body.GetProperty("ErrorCode").GetString());

            // Create valid -> 200
            var created = ReadResult(await ctrl.Create(new MstResignReasonWriteReq
            {
                Mst_ResignReason = new MstResignReasonItemReq
                {
                    OrgID = "3253935000",
                    ReasonID = "RR_RELOC",
                    NetworkID = "3253935000",
                    ResignReason = "Chuyển nơi cư trú",
                    ReasonDesc = "Chuyển chỗ ở sang tỉnh khác",
                    Remark = "Giữ nguyên Remark"
                }
            }));
            Assert.Equal(200, created.Status);

            // Negative: duplicate composite PK -> 409
            var dupPk = ReadResult(await ctrl.Create(new MstResignReasonWriteReq { OrgID = "3253935000", ReasonID = "RR_RELOC", ResignReason = "Lý do khác" }));
            Assert.Equal(409, dupPk.Status);
            Assert.Equal(LoyaltyErrors.Mst_ResignReason_CheckDB_ReasonIDExist, dupPk.Body.GetProperty("ErrorCode").GetString());

            // Negative: duplicate ResignReason within same OrgID -> 409
            var dupName = ReadResult(await ctrl.Create(new MstResignReasonWriteReq { OrgID = "3253935000", ReasonID = "RR_RELOC2", ResignReason = "chuyển nơi cư trú" }));
            Assert.Equal(409, dupName.Status);
            Assert.Equal(LoyaltyErrors.Mst_ResignReason_CheckDB_ResignReasonExist, dupName.Body.GetProperty("ErrorCode").GetString());

            // Partial Update Ft_Cols_Upd=Mst_ResignReason.NetworkID preserves ResignReason, ReasonDesc, Remark
            var upd = ReadResult(await ctrl.Update(new MstResignReasonWriteReq
            {
                Ft_Cols_Upd = "Mst_ResignReason.NetworkID",
                Mst_ResignReason = new MstResignReasonItemReq
                {
                    OrgID = "3253935000",
                    ReasonID = "RR_RELOC",
                    NetworkID = "3253939333",
                    ResignReason = "WipeReason",
                    ReasonDesc = "WipeDesc",
                    Remark = "WipeRemark"
                }
            }));
            Assert.Equal(200, upd.Status);
            var row = await db.MstResignReasons.AsNoTracking().FirstAsync(x => x.OrgID == "3253935000" && x.ReasonID == "RR_RELOC");
            Assert.Equal("3253939333", row.NetworkID);
            Assert.Equal("Chuyển nơi cư trú", row.ResignReason);
            Assert.Equal("Chuyển chỗ ở sang tỉnh khác", row.ReasonDesc);
            Assert.Equal("Giữ nguyên Remark", row.Remark);

            // Negative: Update with empty ResignReason when included in Ft_Cols_Upd -> 400
            var badUpd = ReadResult(await ctrl.Update(new MstResignReasonWriteReq
            {
                Ft_Cols_Upd = "Mst_ResignReason.ResignReason",
                Mst_ResignReason = new MstResignReasonItemReq { OrgID = "3253935000", ReasonID = "RR_RELOC", ResignReason = "" }
            }));
            Assert.Equal(400, badUpd.Status);
            Assert.Equal(LoyaltyErrors.Mst_ResignReason_UpdateX_InvalidResignReason, badUpd.Body.GetProperty("ErrorCode").GetString());

            // KeyWord LIKE
            var list = ReadResult(await ctrl.Get(new MstResignReasonSearchReq { OrgID = "3253935000", KeyWord = "cư trú" }));
            Assert.Equal(200, list.Status);
            Assert.Equal(1, list.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            // AutoGenReasonID + DeleteMultiple
            var autoCreated = ReadResult(await ctrl.Create(new MstResignReasonWriteReq
            {
                AutoGenReasonID = true,
                Mst_ResignReason = new MstResignReasonItemReq { OrgID = "3253935000", ResignReason = "Nghỉ hưu theo chế độ" }
            }));
            Assert.Equal(200, autoCreated.Status);
            var genId = autoCreated.Body.GetProperty("Mst_ResignReason").GetProperty("ReasonID").GetString()!;
            Assert.StartsWith("RR", genId);

            // Negative: DeleteMultiple with empty list -> 400
            var badDelMulti = ReadResult(await ctrl.DeleteMultiple(new MstResignReasonDeleteMultiReq()));
            Assert.Equal(400, badDelMulti.Status);
            Assert.Equal(LoyaltyErrors.Mst_ResignReason_CheckDB_ReasonIDNotFound, badDelMulti.Body.GetProperty("ErrorCode").GetString());

            // DeleteMultiple valid composite keys
            var delMulti = ReadResult(await ctrl.DeleteMultiple(new MstResignReasonDeleteMultiReq
            {
                Lst_Mst_ResignReason =
                [
                    new MstResignReasonItemReq { OrgID = "3253935000", ReasonID = "RR_RELOC" },
                    new MstResignReasonItemReq { OrgID = "3253935000", ReasonID = genId }
                ]
            }));
            Assert.Equal(200, delMulti.Status);
            Assert.Equal(2, delMulti.Body.GetProperty("DeletedCount").GetInt32());
            Assert.False(await db.MstResignReasons.AnyAsync(x => x.OrgID == "3253935000" && x.ReasonID == "RR_RELOC"));
        }
    }

    // 4. MstSkillGroupController
    [Fact]
    public async Task Wave14_MstSkillGroup_Get_ExactCode_And_KeyWordLike()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstSkillGroupController(db);

            var all = ReadResult(await ctrl.Get(new MstSkillGroupSearchReq { FlagActive = "1" }));
            Assert.Equal(200, all.Status);
            Assert.Equal(3, all.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            // Exact code lookup
            var exactHit = ReadResult(await ctrl.Get(new MstSkillGroupSearchReq { SkillGroupCode = "TECH" }));
            Assert.Equal(200, exactHit.Status);
            Assert.Equal(1, exactHit.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());

            // KeyWord LIKE
            var like = ReadResult(await ctrl.Get(new MstSkillGroupSearchReq { KeyWord = "chăm sóc" }));
            Assert.Equal(200, like.Status);
            Assert.Equal(1, like.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32());
        }
    }
}
