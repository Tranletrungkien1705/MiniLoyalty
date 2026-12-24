using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Services;
using Xunit;

namespace MiniLoyalty.Tests;

public class ExportServiceTests
{
    private static (AppDbContext db, ILoyaltyExportService svc, SqliteConnection conn) NewExportSvc()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        return (db, new LoyaltyExportService(db), conn);
    }

    [Fact]
    public async Task ExportLoyaltyXlsx_ProducesValidWorkbook_WithThreeSheets()
    {
        var (db, svc, conn) = NewExportSvc();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var bytes = await svc.ExportLoyaltyXlsxAsync();

            Assert.Equal(new byte[] { (byte)'P', (byte)'K', 0x03, 0x04 }, bytes[..4]);
            using var ms = new MemoryStream(bytes);
            using var wb = new XLWorkbook(ms);
            Assert.Equal(3, wb.Worksheets.Count);
            var ws1 = wb.Worksheet(1);
            Assert.Equal(1, ws1.SheetView.SplitRow);
            Assert.True(ws1.Cell(1, 1).Style.Font.Bold);
            Assert.True(ws1.RowsUsed().Count() > 1);
        }
    }

    [Fact]
    public async Task ExportLoyaltyPdf_And_MemberCardPdf_ProduceValidPdfs_And_ReturnNullIfNotFound()
    {
        var (db, svc, conn) = NewExportSvc();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            var summaryPdf = await svc.ExportLoyaltyPdfAsync();
            Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(summaryPdf, 0, 5));

            var memberNo = await db.CrdMembers.Select(m => m.MemberNo).FirstOrDefaultAsync()
                ?? (await db.Members.Select(m => m.Id.ToString()).FirstAsync());
            var cardPdf = await svc.ExportMemberCardPdfAsync(memberNo);
            Assert.NotNull(cardPdf);
            Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(cardPdf!, 0, 5));

            var missing = await svc.ExportMemberCardPdfAsync("NON_EXISTENT_999999");
            Assert.Null(missing);
        }
    }

    [Theory]
    [InlineData(24)]
    [InlineData(50)]
    public void ExportTablePdf_ManyColumns_ShortOnesNextToLongOnes(int count)
    {
        var (_, svc, conn) = NewExportSvc();
        using (conn)
        {
            var cols = Enumerable.Range(0, count).Select(i => new ExportColumnDto($"Cột {i}", $"c{i}", i % 5 == 0 ? 8 : 50)).ToList();
            var row = cols.ToDictionary(c => c.Key, c => (object?)$"Giá trị {c.Key}");
            var pdf = svc.ExportTablePdf(new TableExportRequest("Bảng nhiều cột", null, null, null, cols, [row]));
            Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));
        }
    }

    [Fact]
    public void ExportTable_UniversalEndpoints_ProduceValidXlsxAndPdf()
    {
        var (_, svc, conn) = NewExportSvc();
        using (conn)
        {
            var req = new TableExportRequest(
                "Bảng kiểm thử Loyalty",
                "Hội viên VIP",
                "LoyaltyTest",
                "loyalty-test.xlsx",
                [new ExportColumnDto("Mã HV", "code", 16), new ExportColumnDto("Điểm", "pts", 14, "right")],
                [new() { ["code"] = "HV000001", ["pts"] = 5200 }]
            );

            var xlsx = svc.ExportTableXlsx(req);
            Assert.Equal(new byte[] { (byte)'P', (byte)'K', 0x03, 0x04 }, xlsx[..4]);
            using var ms = new MemoryStream(xlsx);
            using var wb = new XLWorkbook(ms);
            Assert.Equal("HV000001", wb.Worksheet(1).Cell(2, 1).GetString());

            var pdf = svc.ExportTablePdf(req);
            Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));
        }
    }
}
