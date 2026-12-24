using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;
using Xunit;

namespace MiniLoyalty.Tests;

public class Wave15PortTests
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

    [Fact]
    public async Task BaoCaoPhanBoDiem_XlsxAndPdf_ProduceMultiSheetWorkbookAndValidPdf()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var exportSvc = new LoyaltyExportService(db);

            var xlsx = await exportSvc.ExportBaoCaoPhanBoDiemXlsxAsync();
            Assert.Equal(new byte[] { (byte)'P', (byte)'K', 0x03, 0x04 }, xlsx[..4]);
            using var ms = new MemoryStream(xlsx);
            using var wb = new XLWorkbook(ms);
            Assert.Equal(4, wb.Worksheets.Count);
            Assert.NotNull(wb.Worksheet("PhanBo_TongHop"));
            Assert.NotNull(wb.Worksheet("BuTru_DaiLy3S"));
            Assert.NotNull(wb.Worksheet("PhanBo_FIFO_GiaoDich"));
            Assert.NotNull(wb.Worksheet("XuHuong_Thang"));
            Assert.True(wb.Worksheet("BuTru_DaiLy3S").RowsUsed().Count() >= 2);

            var pdf = await exportSvc.ExportBaoCaoPhanBoDiemPdfAsync();
            Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));
            Assert.True(pdf.Length > 1500);
        }
    }

    [Fact]
    public async Task MstGovTaxID_Crud_And_PartialUpdate_Works()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstGovTaxIDController(db);
            var seeded = ReadResult(await ctrl.Get(new MstGovTaxIDSearchReq { FlagActive = "1" }));
            Assert.Equal(200, seeded.Status);
            Assert.True(seeded.Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32() >= 5);

            var createRes = ReadResult(await ctrl.Create(new MstGovTaxIDWriteReq
            {
                GovTaxID = "10109",
                GovTaxName = "Chi cục Thuế Quận Nam Từ Liêm",
                ProvinceCode = "01",
                Address = "Đường Hồ Tùng Mậu, Hà Nội"
            }));
            Assert.Equal(200, createRes.Status);

            var dupRes = ReadResult(await ctrl.Create(new MstGovTaxIDWriteReq { GovTaxID = "10109", GovTaxName = "Duplicate" }));
            Assert.Equal(409, dupRes.Status);

            var updRes = ReadResult(await ctrl.Update(new MstGovTaxIDWriteReq
            {
                GovTaxID = "10109",
                Ft_Cols_Upd = "Mst_GovTaxID.ContactPhone",
                ContactPhone = "02437640000",
                GovTaxName = "ShouldNotOverwrite"
            }));
            Assert.Equal(200, updRes.Status);
            var row = await db.MstGovTaxIDs.AsNoTracking().FirstAsync(x => x.GovTaxID == "10109");
            Assert.Equal("02437640000", row.ContactPhone);
            Assert.Equal("Chi cục Thuế Quận Nam Từ Liêm", row.GovTaxName);

            var delRes = ReadResult(await ctrl.Delete(new MstGovTaxIDWriteReq { GovTaxID = "10109" }));
            Assert.Equal(200, delRes.Status);
            Assert.False(await db.MstGovTaxIDs.AnyAsync(x => x.GovTaxID == "10109"));
        }
    }

    [Fact]
    public async Task MstInventoryBlock_MstNNTType_SysModules_Crud_Works()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var blkCtrl = new MstInventoryBlockController(db);
            Assert.True(ReadResult(await blkCtrl.Get(new MstInventoryBlockSearchReq())).Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32() >= 4);
            Assert.Equal(200, ReadResult(await blkCtrl.Create(new MstInventoryBlockWriteReq { InvBlockCode = "BLK-TEST-1", ShelfCode = "SHELF-T1", InvBlockDesc = "Kệ Test", Length = 50, Width = 40, Height = 30 })).Status);
            Assert.Equal(200, ReadResult(await blkCtrl.Update(new MstInventoryBlockWriteReq { InvBlockCode = "BLK-TEST-1", Ft_Cols_Upd = "Remark", Remark = "Updated", ShelfCode = "IGNORE" })).Status);
            var blk = await db.MstInventoryBlocks.AsNoTracking().FirstAsync(x => x.InvBlockCode == "BLK-TEST-1");
            Assert.Equal("Updated", blk.Remark);
            Assert.Equal("SHELF-T1", blk.ShelfCode);
            Assert.Equal(200, ReadResult(await blkCtrl.Delete(new MstInventoryBlockWriteReq { InvBlockCode = "BLK-TEST-1" })).Status);

            var nntTypeCtrl = new MstNNTTypeController(db);
            Assert.True(ReadResult(await nntTypeCtrl.Get(new MstNNTTypeSearchReq())).Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32() >= 5);
            Assert.Equal(200, ReadResult(await nntTypeCtrl.Create(new MstNNTTypeWriteReq { NNTType = "VIPCORP", NNTTypeName = "Khách hàng VIP Doanh nghiệp" })).Status);
            Assert.Equal(200, ReadResult(await nntTypeCtrl.Update(new MstNNTTypeWriteReq { NNTType = "VIPCORP", NNTTypeName = "Đối tác Fleet Doanh nghiệp" })).Status);
            Assert.Equal(200, ReadResult(await nntTypeCtrl.Delete(new MstNNTTypeWriteReq { NNTType = "VIPCORP" })).Status);

            var modCtrl = new SysModulesController(db);
            Assert.True(ReadResult(await modCtrl.Get(new SysModulesSearchReq())).Body.GetProperty("MySummaryTable").GetProperty("MyCount").GetInt32() >= 5);
            Assert.Equal(200, ReadResult(await modCtrl.Create(new SysModulesWriteReq { ModuleCode = "LYL_TEST", ModuleName = "Module Test", QtyInvoice = 1000, ValCapacity = 512 })).Status);
            Assert.Equal(200, ReadResult(await modCtrl.Update(new SysModulesWriteReq { ModuleCode = "LYL_TEST", Ft_Cols_Upd = "ValCapacity", ValCapacity = 1024, ModuleName = "KeepOld" })).Status);
            var mod = await db.SysModules.AsNoTracking().FirstAsync(x => x.ModuleCode == "LYL_TEST");
            Assert.Equal(1024, mod.ValCapacity);
            Assert.Equal("Module Test", mod.ModuleName);
            Assert.Equal(200, ReadResult(await modCtrl.Delete(new SysModulesWriteReq { ModuleCode = "LYL_TEST" })).Status);
        }
    }

    [Fact]
    public async Task MasterServer_And_ReportServer_AllActions_Succeed()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ms = new MasterServerController(db);
            var badLogin = ReadResult(await ms.WA_MstSv_Sys_User_Login(new MasterServerUserReq { UserCode = "admin@htv.vn", UserPassword = "wrong" }));
            Assert.Equal(401, badLogin.Status);

            var goodLogin = ReadResult(await ms.WA_MstSv_Sys_User_Login(new MasterServerUserReq { UserCode = TestCreds.AdminUser, UserPassword = TestCreds.AdminPassword }));
            Assert.Equal(200, goodLogin.Status);
            Assert.True(goodLogin.Body.GetProperty("Success").GetBoolean());
            Assert.False(string.IsNullOrWhiteSpace(goodLogin.Body.GetProperty("AccessToken").GetString()));

            var tok = ReadResult(await ms.WA_MstSv_Sys_User_GetAccessToken(new MasterServerUserReq { UserCode = TestCreds.AdminUser, UserPassword = TestCreds.AdminPassword }));
            Assert.Equal(200, tok.Status);
            Assert.StartsWith("MSTS.", tok.Body.GetProperty("AccessToken").GetString());

            var locked = new SysUserEntity { UserCode = "khoa@htv.vn", UserName = "Đã khóa", FlagActive = "0", NetworkID = "0", OrgID = "0" };
            locked.UserPassword = PasswordSecurity.Hash(locked, TestCreds.AdminPassword);
            db.SysUsers.Add(locked);
            await db.SaveChangesAsync();
            var messages = new HashSet<string>();
            foreach (var (code, pwd, status) in new (string?, string?, int)[] {
                (null, null, 400), (TestCreds.AdminUser, null, 400), (null, TestCreds.AdminPassword, 400),
                (TestCreds.AdminUser, "wrong", 401), ("khong.co@htv.vn", TestCreds.AdminPassword, 401), ("khoa@htv.vn", TestCreds.AdminPassword, 401) })
            {
                var denied = ReadResult(await ms.WA_MstSv_Sys_User_GetAccessToken(new MasterServerUserReq { UserCode = code, UserPassword = pwd }));
                Assert.Equal(status, denied.Status);
                Assert.DoesNotContain("MSTS.", denied.Body.GetRawText());
                if (status == 401) messages.Add(denied.Body.GetRawText());
            }
            Assert.Single(messages); // sai tài khoản, sai mật khẩu, tài khoản khóa: cùng một câu trả lời
            Assert.DoesNotContain(typeof(MasterServerController).GetMethod(nameof(ms.WA_MstSv_Sys_User_GetAccessToken))!.GetCustomAttributes(false), a => a is Microsoft.AspNetCore.Mvc.HttpGetAttribute);
            var seq = ReadResult(await ms.WA_MstSv_Seq_Common_Get(seqType: "MEMBER"));
            Assert.Equal(200, seq.Status);
            Assert.StartsWith("MEM", seq.Body.GetProperty("SeqCommon").GetString());
            Assert.Equal(200, ReadResult(await ms.WA_MstSv_Inos_User_Activate(new MasterServerInosUserReq { Email = "test.ms@htv.vn", Name = "Test MS" })).Status);
            Assert.Equal(200, ReadResult(await ms.WA_MstSv_Inos_Org_BuildAndCreate(new MasterServerInosOrgReq { Name = "Chi nhánh Demo" })).Status);
            Assert.Equal(200, ReadResult(await ms.WA_MstSv_OrgInNetwork_GetOrgIDSln()).Status);
            Assert.Equal(200, ReadResult(await ms.WA_MstSv_OrgInNetwork_GetByOrgIDSln()).Status);
            Assert.Equal(200, ReadResult(await ms.WA_Map_Network_SysOutSide_GetBySysOS()).Status);

            var rs = new ReportServerController(db, new LoyaltyBiService(db));
            Assert.Equal(200, ReadResult(await rs.WA_RptSv_Invoice_Invoice_Get()).Status);
            Assert.Equal(200, ReadResult(await rs.WA_RptSv_Invoice_Invoice_GetByMST(mst: "0100100001")).Status);
            Assert.Equal(200, ReadResult(await rs.WA_RptSv_Mst_NNT_Get()).Status);
            Assert.Equal(200, ReadResult(await rs.WA_RptSv_MstSv_Inos_Org_Get()).Status);
            Assert.Equal(200, ReadResult(await rs.WA_RptSv_MstSv_Inos_User_Get()).Status);
            Assert.Equal(200, ReadResult(await rs.WA_RptSv_Inv_InventoryBalanceSerial_Get()).Status);
            Assert.Equal(200, ReadResult(await rs.WA_RptSv_Rpt_Inv_InventoryBalanceSerialForSearch()).Status);
            Assert.Equal(200, ReadResult(await rs.WA_RptSv_Seq_MST_Get()).Status);
        }
    }
}
