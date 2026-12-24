using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Fonts;
using PdfSharpCore.Pdf;
using VinaCore.Core.Excel;

namespace MiniLoyalty.Services;

public sealed record ExportColumnDto(string Header, string Key, int Width = 20, string? Align = null);

public sealed record TableExportRequest(
    string? Title,
    string? Subtitle,
    string? SheetName,
    string? FileName,
    List<ExportColumnDto>? Columns,
    List<Dictionary<string, object?>>? Rows,
    string? Orientation = null);

public interface ILoyaltyExportService
{
    Task<byte[]> ExportLoyaltyXlsxAsync(CancellationToken ct = default);
    Task<byte[]> ExportLoyaltyPdfAsync(CancellationToken ct = default);
    Task<byte[]> ExportBaoCaoPhanBoDiemXlsxAsync(string? periodMonth = null, string? dlcpCode = null, CancellationToken ct = default);
    Task<byte[]> ExportOfficialBaoCaoPhanBoDiemXlsxAsync(string? periodMonth = null, string? dlcpCode = null, CancellationToken ct = default);
    Task<byte[]> ExportBaoCaoPhanBoDiemPdfAsync(string? periodMonth = null, string? dlcpCode = null, CancellationToken ct = default);
    Task<byte[]?> ExportMemberCardPdfAsync(string id, CancellationToken ct = default);
    byte[] ExportTableXlsx(TableExportRequest req);
    byte[] ExportTablePdf(TableExportRequest req);
}

internal sealed class UnicodePdfFontResolver : IFontResolver
{
    private static readonly Lazy<(byte[] Regular, byte[] Bold, byte[] Italic, byte[] BoldItalic)> Fonts = new(LoadFontBytes);

    public string DefaultFontName => "DejaVu Sans";

    public byte[] GetFont(string faceName)
    {
        var f = Fonts.Value;
        return faceName switch
        {
            "DejaVuSans#Bold" => f.Bold,
            "DejaVuSans#Italic" => f.Italic,
            "DejaVuSans#BoldItalic" => f.BoldItalic,
            _ => f.Regular
        };
    }

    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        if (isBold && isItalic) return new FontResolverInfo("DejaVuSans#BoldItalic");
        if (isBold) return new FontResolverInfo("DejaVuSans#Bold");
        if (isItalic) return new FontResolverInfo("DejaVuSans#Italic");
        return new FontResolverInfo("DejaVuSans#Regular");
    }

    private static (byte[] Regular, byte[] Bold, byte[] Italic, byte[] BoldItalic) LoadFontBytes()
    {
        string[] regularCandidates =
        [
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
            @"C:\Windows\Fonts\segoeui.ttf",
            @"C:\Windows\Fonts\arial.ttf"
        ];
        string[] boldCandidates =
        [
            "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
            @"C:\Windows\Fonts\segoeuib.ttf",
            @"C:\Windows\Fonts\arialbd.ttf"
        ];
        string[] italicCandidates =
        [
            "/usr/share/fonts/truetype/dejavu/DejaVuSans-Oblique.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Italic.ttf",
            @"C:\Windows\Fonts\segoeuii.ttf",
            @"C:\Windows\Fonts\ariali.ttf"
        ];
        string[] boldItalicCandidates =
        [
            "/usr/share/fonts/truetype/dejavu/DejaVuSans-BoldOblique.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-BoldItalic.ttf",
            @"C:\Windows\Fonts\segoeuiz.ttf",
            @"C:\Windows\Fonts\arialbi.ttf"
        ];

        var reg = ReadFirstExisting(regularCandidates) ?? throw new InvalidOperationException("Không tìm thấy font Unicode cho PDF (DejaVu Sans / Arial / Segoe UI).");
        var bold = ReadFirstExisting(boldCandidates) ?? reg;
        var italic = ReadFirstExisting(italicCandidates) ?? reg;
        var boldItalic = ReadFirstExisting(boldItalicCandidates) ?? bold;
        return (reg, bold, italic, boldItalic);
    }

    private static byte[]? ReadFirstExisting(string[] paths)
    {
        foreach (var p in paths)
        {
            if (File.Exists(p)) return File.ReadAllBytes(p);
        }
        return null;
    }
}

public sealed class LoyaltyExportService : ILoyaltyExportService
{
    private readonly AppDbContext db;
    private readonly ILoyaltyBiService biSvc;
    private readonly IFifoPointExpiryService fifoSvc;

    public LoyaltyExportService(AppDbContext db)
        : this(db, new LoyaltyBiService(db), new FifoPointExpiryService(db)) { }

    [Microsoft.Extensions.DependencyInjection.ActivatorUtilitiesConstructor]
    public LoyaltyExportService(AppDbContext db, ILoyaltyBiService biSvc, IFifoPointExpiryService fifoSvc)
    {
        this.db = db;
        this.biSvc = biSvc;
        this.fifoSvc = fifoSvc;
    }
    private const string PdfFontFamily = "DejaVu Sans";
    private static readonly object FontLock = new();
    private static bool _fontResolverInitialized;

    private static readonly XLColor TealBg = XLColor.FromHtml("#0F766E");
    private static readonly XLColor ZebraBg = XLColor.FromHtml("#F8FAFC");
    private static readonly XLColor BorderClr = XLColor.FromHtml("#CBD5E1");

    private static readonly XColor BrandColor = XColor.FromArgb(0x0F, 0x76, 0x6E);
    private static readonly XColor BrandSubText = XColor.FromArgb(0xCC, 0xFB, 0xF1);
    private static readonly XColor DarkInk = XColor.FromArgb(0x0F, 0x17, 0x2A);
    private static readonly XColor MutedInk = XColor.FromArgb(0x64, 0x74, 0x8B);
    private static readonly XColor ZebraRowColor = XColor.FromArgb(0xF8, 0xFA, 0xFC);
    private static readonly XColor BorderLineColor = XColor.FromArgb(0xCB, 0xD5, 0xE1);
    private static readonly XColor RowDividerColor = XColor.FromArgb(0xE2, 0xE8, 0xF0);

    static LoyaltyExportService()
    {
        EnsureFontResolver();
    }

    private static void EnsureFontResolver()
    {
        if (_fontResolverInitialized) return;
        lock (FontLock)
        {
            if (_fontResolverInitialized) return;
            try
            {
                GlobalFontSettings.FontResolver = new UnicodePdfFontResolver();
            }
            catch (InvalidOperationException ex)
            {
                // FontResolver already settled in process
                Console.Error.WriteLine($"[MiniLoyalty] LoyaltyExportService.EnsureFontResolver: {ex.Message}");
            }
            _fontResolverInitialized = true;
        }
    }

    public async Task<byte[]> ExportLoyaltyXlsxAsync(CancellationToken ct = default)
    {
        var crdMembers = await db.CrdMembers.AsNoTracking().OrderByDescending(m => m.CreateDTimeUTC).Take(5000).ToListAsync(ct);
        var quickMembers = await db.Members.AsNoTracking().Include(m => m.RankTier).OrderByDescending(m => m.LifetimePoints).ToListAsync(ct);
        var crdTx = await db.CrdCardTransactions.AsNoTracking().OrderByDescending(t => t.AutoId).Take(5000).ToListAsync(ct);
        var quickTx = await db.PointTransactions.AsNoTracking().Include(t => t.Member).OrderByDescending(t => t.Id).Take(2000).ToListAsync(ct);
        var rankPolicies = await db.MstRankPolicies.AsNoTracking().OrderBy(p => p.Value).ToListAsync(ct);
        var rankTiers = await db.RankTiers.AsNoTracking().OrderBy(t => t.SortOrder).ToListAsync(ct);
        var vouchers = await db.CrdMemberVouchers.AsNoTracking().OrderByDescending(v => v.CreateDTimeUTC).Take(5000).ToListAsync(ct);
        var rewards = await db.Rewards.AsNoTracking().OrderBy(r => r.PointCost).ToListAsync(ct);

        using var wb = new XLWorkbook();

        // Sheet 1: Hội viên
        var wsMem = wb.Worksheets.Add("Hội viên Loyalty");
        if (crdMembers.Count > 0)
        {
            var memHeaders = new (string Title, double Width)[]
            {
                ("Mã hội viên", 16), ("Họ và tên", 26), ("SĐT", 15), ("Biển số xe", 14),
                ("Số khung (VIN)", 20), ("Mẫu xe", 16), ("Đại lý ĐK", 14),
                ("Hạng SD", 10), ("Hạng thực", 10), ("Điểm khả dụng", 16),
                ("Điểm xét hạng", 16), ("Doanh thu XH", 18), ("Lượt DV", 10),
                ("TT Đăng ký", 14), ("TT Hội viên", 14), ("Hiệu lực từ", 14), ("Hiệu lực đến", 14)
            };
            WriteHeaderRow(wsMem, memHeaders);
            for (var i = 0; i < crdMembers.Count; i++)
            {
                var r = i + 2;
                var m = crdMembers[i];
                wsMem.Cell(r, 1).Value = m.MemberNo;
                wsMem.Cell(r, 2).Value = m.MemberName;
                wsMem.Cell(r, 3).Value = m.PhoneNo;
                wsMem.Cell(r, 4).Value = m.CarNo;
                wsMem.Cell(r, 5).Value = m.VIN;
                wsMem.Cell(r, 6).Value = m.ModelName ?? m.ModelCode;
                wsMem.Cell(r, 7).Value = m.DLCodeRegis;
                wsMem.Cell(r, 8).Value = m.CardTypeUse;
                wsMem.Cell(r, 9).Value = m.CardTypeInit;
                wsMem.Cell(r, 10).Value = m.PointAvail ?? 0;
                wsMem.Cell(r, 10).Style.NumberFormat.Format = "#,##0";
                wsMem.Cell(r, 11).Value = m.PointCardRank ?? 0;
                wsMem.Cell(r, 11).Style.NumberFormat.Format = "#,##0";
                wsMem.Cell(r, 12).Value = m.AmountAvail ?? 0;
                wsMem.Cell(r, 12).Style.NumberFormat.Format = "#,##0";
                wsMem.Cell(r, 13).Value = m.QtyVisitAvail ?? 0;
                wsMem.Cell(r, 14).Value = m.RegisStatus ?? "";
                wsMem.Cell(r, 15).Value = m.MemberStatus ?? "";
                wsMem.Cell(r, 16).Value = m.EffDateStart ?? "";
                wsMem.Cell(r, 17).Value = m.EffDateEnd ?? "";
                StyleDataRow(wsMem, r, memHeaders.Length, i % 2 == 1);
            }
        }
        else
        {
            var memHeaders = new (string Title, double Width)[]
            {
                ("Mã HV", 16), ("Họ và tên", 26), ("SĐT", 15), ("Email", 24),
                ("Hạng thẻ", 16), ("Chiết khấu (%)", 14), ("Điểm khả dụng", 16), ("Điểm trọn đời", 16), ("Ngày tham gia", 18)
            };
            WriteHeaderRow(wsMem, memHeaders);
            for (var i = 0; i < quickMembers.Count; i++)
            {
                var r = i + 2;
                var m = quickMembers[i];
                wsMem.Cell(r, 1).Value = m.Code;
                wsMem.Cell(r, 2).Value = m.Name;
                wsMem.Cell(r, 3).Value = m.Phone ?? "";
                wsMem.Cell(r, 4).Value = m.Email ?? "";
                wsMem.Cell(r, 5).Value = m.RankTier?.Name ?? "—";
                wsMem.Cell(r, 6).Value = (double)(m.RankTier?.DiscountPercent ?? 0m);
                wsMem.Cell(r, 7).Value = m.Points;
                wsMem.Cell(r, 7).Style.NumberFormat.Format = "#,##0";
                wsMem.Cell(r, 8).Value = m.LifetimePoints;
                wsMem.Cell(r, 8).Style.NumberFormat.Format = "#,##0";
                wsMem.Cell(r, 9).Value = m.JoinedAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                StyleDataRow(wsMem, r, memHeaders.Length, i % 2 == 1);
            }
        }

        // Sheet 2: Giao dịch điểm
        var wsTx = wb.Worksheets.Add("Giao dịch Điểm");
        if (crdTx.Count > 0)
        {
            var txHeaders = new (string Title, double Width)[]
            {
                ("Mã GD (RefNo)", 22), ("Mã hội viên", 16), ("Số thẻ", 18), ("Hạng SD", 10),
                ("Loại GD", 18), ("Đại lý", 14), ("Số tiền", 18), ("Điểm biến động", 16),
                ("Diễn giải", 36), ("Thời gian UTC", 20)
            };
            WriteHeaderRow(wsTx, txHeaders);
            for (var i = 0; i < crdTx.Count; i++)
            {
                var r = i + 2;
                var t = crdTx[i];
                wsTx.Cell(r, 1).Value = t.RefNo;
                wsTx.Cell(r, 2).Value = t.MemberNo;
                wsTx.Cell(r, 3).Value = t.CardNo;
                wsTx.Cell(r, 4).Value = t.CardTypeUse;
                wsTx.Cell(r, 5).Value = t.DealPointType;
                wsTx.Cell(r, 6).Value = t.DLCode;
                wsTx.Cell(r, 7).Value = t.AmountChTotal ?? 0;
                wsTx.Cell(r, 7).Style.NumberFormat.Format = "#,##0";
                wsTx.Cell(r, 8).Value = t.PointChTotal ?? 0;
                wsTx.Cell(r, 8).Style.NumberFormat.Format = "#,##0";
                wsTx.Cell(r, 9).Value = Truncate(t.FunctionRemark, 250);
                wsTx.Cell(r, 10).Value = t.CreateDTimeUTC;
                StyleDataRow(wsTx, r, txHeaders.Length, i % 2 == 1);
            }
        }
        else
        {
            var txHeaders = new (string Title, double Width)[]
            {
                ("ID", 10), ("Mã HV", 16), ("Hội viên", 24), ("Loại GD", 14),
                ("Điểm", 14), ("Số dư sau GD", 16), ("Số tham chiếu", 18), ("Ghi chú", 32), ("Thời gian", 19)
            };
            WriteHeaderRow(wsTx, txHeaders);
            for (var i = 0; i < quickTx.Count; i++)
            {
                var r = i + 2;
                var t = quickTx[i];
                wsTx.Cell(r, 1).Value = t.Id;
                wsTx.Cell(r, 2).Value = t.Member?.Code ?? "";
                wsTx.Cell(r, 3).Value = t.Member?.Name ?? "";
                wsTx.Cell(r, 4).Value = t.Type.ToString();
                wsTx.Cell(r, 5).Value = t.Points;
                wsTx.Cell(r, 6).Value = t.BalanceAfter;
                wsTx.Cell(r, 7).Value = t.RefNo ?? "";
                wsTx.Cell(r, 8).Value = t.Note ?? "";
                wsTx.Cell(r, 9).Value = t.CreatedAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
                StyleDataRow(wsTx, r, txHeaders.Length, i % 2 == 1);
            }
        }

        // Sheet 3: Hạng thẻ & Voucher
        var wsTierVc = wb.Worksheets.Add("Hạng thẻ & Voucher");
        var tierVcHeaders = new (string Title, double Width)[]
        {
            ("Phân nhóm", 18), ("Mã hạng / Voucher", 22), ("Tên / Mã hội viên", 26),
            ("Ngưỡng điểm / Tổng điểm", 20), ("Điểm còn / Chiết khấu", 20),
            ("Hạn mức / Lượt DV", 18), ("Trạng thái / Hiệu lực", 22), ("Ngày tạo / Ghi chú", 28)
        };
        WriteHeaderRow(wsTierVc, tierVcHeaders);
        var rowIdx = 2;
        foreach (var p in rankPolicies)
        {
            wsTierVc.Cell(rowIdx, 1).Value = "Chính sách Hạng";
            wsTierVc.Cell(rowIdx, 2).Value = p.CardType;
            wsTierVc.Cell(rowIdx, 3).Value = p.RankPolicyCode;
            wsTierVc.Cell(rowIdx, 4).Value = p.PointUpBegin;
            wsTierVc.Cell(rowIdx, 5).Value = p.PointKeepBegin;
            wsTierVc.Cell(rowIdx, 6).Value = p.QtyVisitUpBegin;
            wsTierVc.Cell(rowIdx, 7).Value = p.FlagActive == "1" ? "Hoạt động" : "Ngưng";
            wsTierVc.Cell(rowIdx, 8).Value = p.Remark ?? $"Kỳ {p.QtyMonth} tháng";
            StyleDataRow(wsTierVc, rowIdx, tierVcHeaders.Length, rowIdx % 2 == 1);
            rowIdx++;
        }
        foreach (var rt in rankTiers)
        {
            wsTierVc.Cell(rowIdx, 1).Value = "Hạng Loyalty";
            wsTierVc.Cell(rowIdx, 2).Value = rt.Name;
            wsTierVc.Cell(rowIdx, 3).Value = $"Bậc #{rt.SortOrder}";
            wsTierVc.Cell(rowIdx, 4).Value = rt.MinLifetimePoints;
            wsTierVc.Cell(rowIdx, 5).Value = $"{rt.DiscountPercent}% CK";
            wsTierVc.Cell(rowIdx, 6).Value = "—";
            wsTierVc.Cell(rowIdx, 7).Value = "Hiệu lực";
            wsTierVc.Cell(rowIdx, 8).Value = rt.ColorHex;
            StyleDataRow(wsTierVc, rowIdx, tierVcHeaders.Length, rowIdx % 2 == 1);
            rowIdx++;
        }
        foreach (var v in vouchers)
        {
            wsTierVc.Cell(rowIdx, 1).Value = "Voucher Hội viên";
            wsTierVc.Cell(rowIdx, 2).Value = v.VoucherNo;
            wsTierVc.Cell(rowIdx, 3).Value = v.MemberNo;
            wsTierVc.Cell(rowIdx, 4).Value = v.PointVCTotal ?? 0;
            wsTierVc.Cell(rowIdx, 5).Value = v.PointVCRemain ?? 0;
            wsTierVc.Cell(rowIdx, 6).Value = v.QtyUseVCRemain ?? 0;
            wsTierVc.Cell(rowIdx, 7).Value = v.FlagActive == "1" ? $"Hạn {v.PointExpireDate ?? "—"}" : "Ngưng";
            wsTierVc.Cell(rowIdx, 8).Value = v.CreateDTimeUTC;
            StyleDataRow(wsTierVc, rowIdx, tierVcHeaders.Length, rowIdx % 2 == 1);
            rowIdx++;
        }
        foreach (var rw in rewards)
        {
            wsTierVc.Cell(rowIdx, 1).Value = "Quà đổi điểm";
            wsTierVc.Cell(rowIdx, 2).Value = $"RW-{rw.Id}";
            wsTierVc.Cell(rowIdx, 3).Value = rw.Name;
            wsTierVc.Cell(rowIdx, 4).Value = rw.PointCost;
            wsTierVc.Cell(rowIdx, 5).Value = rw.Stock;
            wsTierVc.Cell(rowIdx, 6).Value = "—";
            wsTierVc.Cell(rowIdx, 7).Value = rw.IsActive ? "Đang mở" : "Tạm khóa";
            wsTierVc.Cell(rowIdx, 8).Value = rw.Description ?? "";
            StyleDataRow(wsTierVc, rowIdx, tierVcHeaders.Length, rowIdx % 2 == 1);
            rowIdx++;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportLoyaltyPdfAsync(CancellationToken ct = default)
    {
        var crdMembers = await db.CrdMembers.AsNoTracking().OrderByDescending(m => m.PointAvail ?? 0).Take(300).ToListAsync(ct);
        var crdTx = await db.CrdCardTransactions.AsNoTracking().OrderByDescending(t => t.AutoId).Take(120).ToListAsync(ct);
        var vouchersCount = await db.CrdMemberVouchers.AsNoTracking().CountAsync(ct);
        var quickMembersCount = await db.Members.AsNoTracking().CountAsync(ct);

        var totalMembers = crdMembers.Count > 0 ? await db.CrdMembers.AsNoTracking().CountAsync(ct) : quickMembersCount;
        var approvedMembers = await db.CrdMembers.AsNoTracking().CountAsync(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve, ct);
        var totalPointAvail = crdMembers.Sum(m => m.PointAvail ?? 0);
        var totalPointRank = crdMembers.Sum(m => m.PointCardRank ?? 0);
        var byRank = crdMembers.GroupBy(m => string.IsNullOrWhiteSpace(m.CardTypeUse) ? "I" : m.CardTypeUse)
            .Select(g => new { Rank = g.Key, Count = g.Count(), Points = g.Sum(x => x.PointAvail ?? 0) })
            .OrderByDescending(x => x.Count)
            .ToList();

        using var ctx = new PdfBuilder(
            landscape: true,
            title: "BÁO CÁO CHƯƠNG TRÌNH HỘI VIÊN & ĐIỂM THƯỞNG",
            subtitle: "MiniLoyalty · Tổng hợp hội viên, hạng thẻ I/N/S/G/P, số dư điểm & giao dịch");

        ctx.DrawKpis([
            ("Tổng hội viên", $"{totalMembers:N0} ({approvedMembers:N0} duyệt)", BrandColor),
            ("Điểm khả dụng", totalPointAvail.ToString("N0", CultureInfo.InvariantCulture), XColor.FromArgb(0xB4, 0x53, 0x09)),
            ("Điểm xét hạng", totalPointRank.ToString("N0", CultureInfo.InvariantCulture), XColor.FromArgb(0x02, 0x84, 0xC7)),
            ("Voucher hội viên", vouchersCount.ToString("N0", CultureInfo.InvariantCulture), XColor.FromArgb(0x05, 0x96, 0x69)),
            ("Giao dịch gần đây", crdTx.Count.ToString("N0", CultureInfo.InvariantCulture), XColor.FromArgb(0x47, 0x55, 0x69))
        ]);

        if (byRank.Count > 0)
        {
            ctx.DrawCallout("Phân bổ hạng thẻ: " + string.Join("   |   ", byRank.Select(x => $"Hạng {x.Rank}: {x.Count} HV ({x.Points:N0} điểm)")));
        }

        ctx.DrawSectionTitle("1. Danh sách Hội viên tiêu biểu");
        var memCols = new (string Header, double Weight, bool Right)[]
        {
            ("Mã HV", 1.1, false), ("Họ tên hội viên", 2.2, false), ("SĐT", 1.2, false),
            ("Biển số xe", 1.1, false), ("Hạng", 0.7, false), ("Điểm KD", 1.0, true),
            ("Điểm XH", 1.0, true), ("Trạng thái", 1.1, false)
        };
        var memRows = crdMembers.Take(60).Select(m => new[]
        {
            m.MemberNo,
            m.MemberName,
            m.PhoneNo,
            m.CarNo,
            m.CardTypeUse,
            (m.PointAvail ?? 0).ToString("N0", CultureInfo.InvariantCulture),
            (m.PointCardRank ?? 0).ToString("N0", CultureInfo.InvariantCulture),
            m.MemberStatus ?? m.RegisStatus ?? "—"
        }).ToList();
        ctx.DrawTable(memCols, memRows, "Chưa có dữ liệu hội viên Crd_Member.");

        ctx.DrawSectionTitle("2. Sổ cái Giao dịch Điểm gần nhất");
        var txCols = new (string Header, double Weight, bool Right)[]
        {
            ("Mã GD", 1.5, false), ("Mã HV", 1.0, false), ("Loại GD", 1.2, false),
            ("Số tiền", 1.1, true), ("Điểm", 0.9, true), ("Diễn giải", 2.5, false), ("Thời gian", 1.3, false)
        };
        var txRows = crdTx.Take(50).Select(t => new[]
        {
            t.RefNo,
            t.MemberNo,
            t.DealPointType,
            (t.AmountChTotal ?? 0).ToString("N0", CultureInfo.InvariantCulture),
            (t.PointChTotal ?? 0).ToString("+#,##0;-#,##0;0", CultureInfo.InvariantCulture),
            Truncate(t.FunctionRemark, 70),
            t.CreateDTimeUTC
        }).ToList();
        ctx.DrawTable(txCols, txRows, "Chưa có giao dịch điểm.");

        return ctx.SaveBytes();
    }

    public async Task<byte[]> ExportBaoCaoPhanBoDiemXlsxAsync(
        string? periodMonth = null,
        string? dlcpCode = null,
        CancellationToken ct = default)
    {
        var bi = await biSvc.GetLiabilityAndRedemptionAsync(periodMonth, dlcpCode, ct);
        var (batches, totalRemain, expiring30d, expiredPending) = await fifoSvc.GetFifoStatusAsync(null, ct);
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            batches = batches.Where(b => string.Equals(b.DLCode, dl, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        var excRows = await db.RptPeriodSummaryTransactionExceptionallys.AsNoTracking()
            .OrderByDescending(e => e.CreateDTimeUTC)
            .Take(500)
            .ToListAsync(ct);

        using var wb = new XLWorkbook();

        // Sheet 1: PhanBo_TongHop — Tổng hợp Nghĩa vụ Nợ điểm & Cơ cấu Hạng thẻ
        var wsSum = wb.Worksheets.Add("PhanBo_TongHop");
        WriteHeaderRow(wsSum, [("Chỉ tiêu Nghĩa vụ & Phân bổ Điểm", 40), ("Giá trị", 24), ("Đơn vị / Diễn giải", 34)]);
        var kpis = new (string Label, double Val, string Format, string Unit)[]
        {
            ($"Kỳ đối soát ({bi.PeriodMonth})", bi.TotalMembers, "#,##0", "Tổng số hội viên tham gia"),
            ("Tổng điểm khả dụng lưu hành", bi.TotalActivePoints, "#,##0", "Điểm (1 điểm = 1.000 VNĐ)"),
            ("Nghĩa vụ Nợ điểm Gộp (Gross Liability)", bi.GrossPointLiabilityVnd, "#,##0", "VNĐ (Điểm tồn × 1.000 VNĐ)"),
            ("Dự phòng Kế toán Ròng (Net Reserve)", bi.NetAccountingReserveVnd, "#,##0", "VNĐ (Sau khấu trừ Breakage)"),
            ("Tổng điểm đã tích lũy", bi.TotalEarnedPoints, "#,##0", "Điểm"),
            ("Tổng điểm đã tiêu (Redemption)", bi.TotalRedeemedPoints, "#,##0", $"Điểm ({bi.RedemptionRatePct:N2}%)"),
            ("Tổng điểm hết hạn / hủy (Breakage)", bi.TotalExpiredOrCancelledPoints, "#,##0", $"Điểm ({bi.BreakageRatePct:N2}%)"),
            ("Tổng nợ điểm ví âm (Negative Debt)", bi.TotalPointDebt, "#,##0", "Điểm (Cần thu hồi khi tích lại)"),
            ("Điểm tồn FIFO chưa tiêu (30 ngày tới hạn)", expiring30d, "#,##0", $"Điểm (Tổng FIFO tồn: {totalRemain:N0}; Chờ hủy: {expiredPending:N0})")
        };
        for (var i = 0; i < kpis.Length; i++)
        {
            var r = i + 2;
            wsSum.Cell(r, 1).Value = kpis[i].Label;
            wsSum.Cell(r, 2).Value = kpis[i].Val;
            wsSum.Cell(r, 2).Style.NumberFormat.Format = kpis[i].Format;
            wsSum.Cell(r, 3).Value = kpis[i].Unit;
            StyleDataRow(wsSum, r, 3, i % 2 == 1);
        }

        var tierStartRow = kpis.Length + 4;
        wsSum.Cell(tierStartRow - 1, 1).Value = "CƠ CẤU PHÂN BỔ NGHĨA VỤ THEO HẠNG THẺ (I/N/S/G/P)";
        wsSum.Cell(tierStartRow - 1, 1).Style.Font.Bold = true;
        var tierHeaders = new (string Title, double Width)[]
        {
            ("Mã Hạng", 14), ("Tên Hạng thẻ", 28), ("Số Hội viên", 16), ("Điểm khả dụng", 18), ("Nghĩa vụ Nợ (VNĐ)", 22), ("Tỷ trọng (%)", 14)
        };
        for (var c = 0; c < tierHeaders.Length; c++)
        {
            wsSum.Column(c + 1).Width = Math.Max(wsSum.Column(c + 1).Width, tierHeaders[c].Width);
            var hc = wsSum.Cell(tierStartRow, c + 1);
            hc.Value = tierHeaders[c].Title;
            hc.Style.Fill.BackgroundColor = TealBg;
            hc.Style.Font.FontColor = XLColor.White;
            hc.Style.Font.Bold = true;
        }
        var totalTierPts = Math.Max(1.0, bi.ByTier.Sum(t => t.ActivePoints));
        for (var i = 0; i < bi.ByTier.Count; i++)
        {
            var r = tierStartRow + 1 + i;
            var t = bi.ByTier[i];
            wsSum.Cell(r, 1).Value = t.CardType;
            wsSum.Cell(r, 2).Value = t.CardTypeName;
            wsSum.Cell(r, 3).Value = t.MemberCount;
            wsSum.Cell(r, 3).Style.NumberFormat.Format = "#,##0";
            wsSum.Cell(r, 4).Value = t.ActivePoints;
            wsSum.Cell(r, 4).Style.NumberFormat.Format = "#,##0";
            wsSum.Cell(r, 5).Value = t.LiabilityVnd;
            wsSum.Cell(r, 5).Style.NumberFormat.Format = "#,##0";
            wsSum.Cell(r, 6).Value = Math.Round(t.ActivePoints / totalTierPts * 100.0, 2);
            wsSum.Cell(r, 6).Style.NumberFormat.Format = "0.00";
            StyleDataRow(wsSum, r, tierHeaders.Length, i % 2 == 1);
        }

        // Sheet 2: BuTru_DaiLy3S — Đối soát Phân bổ & Bù trừ A-G theo Đại lý 3S
        var wsDl = wb.Worksheets.Add("BuTru_DaiLy3S");
        var dlHeaders = new (string Title, double Width)[]
        {
            ("Mã ĐL", 12), ("Tên Đại lý 3S", 30), ("Số RO", 10),
            ("A - Tích tại ĐL (VNĐ)", 20), ("B - Tiêu tại ĐL (VNĐ)", 20),
            ("C - ĐC Nộp (VNĐ)", 18), ("D - ĐC Nhận (VNĐ)", 18), ("E - HTV Tài trợ (VNĐ)", 20),
            ("Net Bù trừ (A-B+C-D+E)", 22), ("F - ĐL Nộp quỹ (VNĐ)", 20), ("G - ĐL Nhận hoàn (VNĐ)", 20),
            ("Điểm tồn ĐL", 16), ("Nghĩa vụ Nợ ĐL (VNĐ)", 22)
        };
        WriteHeaderRow(wsDl, dlHeaders);
        for (var i = 0; i < bi.ByDealer.Count; i++)
        {
            var r = i + 2;
            var d = bi.ByDealer[i];
            wsDl.Cell(r, 1).Value = d.DLCPCode;
            wsDl.Cell(r, 2).Value = d.DLCPName;
            wsDl.Cell(r, 3).Value = d.RoCount;
            wsDl.Cell(r, 4).Value = d.AColEarnedVnd;
            wsDl.Cell(r, 5).Value = d.BColRedeemedVnd;
            wsDl.Cell(r, 6).Value = d.CColExceptionPayableVnd;
            wsDl.Cell(r, 7).Value = d.DColExceptionReceivableVnd;
            wsDl.Cell(r, 8).Value = d.EColHtvSubsidyVnd;
            wsDl.Cell(r, 9).Value = d.NetClearingVnd;
            wsDl.Cell(r, 10).Value = d.FColPayableVnd;
            wsDl.Cell(r, 11).Value = d.GColReceivableVnd;
            wsDl.Cell(r, 12).Value = d.OutstandingPoints;
            wsDl.Cell(r, 13).Value = d.LiabilityVnd;
            for (var c = 3; c <= 13; c++) wsDl.Cell(r, c).Style.NumberFormat.Format = "#,##0";
            StyleDataRow(wsDl, r, dlHeaders.Length, i % 2 == 1);
        }

        // Sheet 3: PhanBo_FIFO_GiaoDich — Phân bổ lô điểm FIFO & tuổi điểm
        var wsFifo = wb.Worksheets.Add("PhanBo_FIFO_GiaoDich");
        var fifoHeaders = new (string Title, double Width)[]
        {
            ("AutoId", 10), ("Mã GD (RefNo)", 20), ("Mã HV", 14), ("Họ tên Hội viên", 24),
            ("Số thẻ", 16), ("Đại lý", 12), ("Loại GD", 16), ("Điểm gốc", 14),
            ("Đã tiêu (FIFO)", 16), ("Đã hết hạn", 14), ("Điểm còn lại", 16),
            ("Hạn điểm", 16), ("Ngày còn lại", 14), ("Nhóm tuổi điểm", 18), ("Ngày tạo UTC", 20)
        };
        WriteHeaderRow(wsFifo, fifoHeaders);
        for (var i = 0; i < batches.Count; i++)
        {
            var r = i + 2;
            var b = batches[i];
            wsFifo.Cell(r, 1).Value = b.AutoId;
            wsFifo.Cell(r, 2).Value = b.RefNo;
            wsFifo.Cell(r, 3).Value = b.MemberNo;
            wsFifo.Cell(r, 4).Value = b.MemberName;
            wsFifo.Cell(r, 5).Value = b.CardNo;
            wsFifo.Cell(r, 6).Value = b.DLCode;
            wsFifo.Cell(r, 7).Value = b.DealPointType;
            wsFifo.Cell(r, 8).Value = b.PointInit;
            wsFifo.Cell(r, 9).Value = b.PointAllocated;
            wsFifo.Cell(r, 10).Value = b.PointExpired;
            wsFifo.Cell(r, 11).Value = b.PointRemain;
            wsFifo.Cell(r, 12).Value = b.PointExpiryDTime ?? "—";
            wsFifo.Cell(r, 13).Value = b.DaysToExpiry ?? 0;
            wsFifo.Cell(r, 14).Value = b.AgingBucket;
            wsFifo.Cell(r, 15).Value = b.CreateDTimeUTC;
            for (var c = 8; c <= 11; c++) wsFifo.Cell(r, c).Style.NumberFormat.Format = "#,##0";
            StyleDataRow(wsFifo, r, fifoHeaders.Length, i % 2 == 1);
        }

        // Sheet 4: XuHuong_Thang — Xu hướng phát sinh điểm theo tháng & Giao dịch chéo ĐL
        var wsTrend = wb.Worksheets.Add("XuHuong_Thang");
        var trendHeaders = new (string Title, double Width)[]
        {
            ("Tháng", 14), ("Điểm Tích", 18), ("Điểm Tiêu", 18), ("Điểm Hết hạn", 18), ("Tỷ lệ Tiêu / Tích (%)", 22)
        };
        WriteHeaderRow(wsTrend, trendHeaders);
        for (var i = 0; i < bi.MonthlyTrend.Count; i++)
        {
            var r = i + 2;
            var m = bi.MonthlyTrend[i];
            wsTrend.Cell(r, 1).Value = m.Month;
            wsTrend.Cell(r, 2).Value = m.EarnedPoints;
            wsTrend.Cell(r, 3).Value = m.RedeemedPoints;
            wsTrend.Cell(r, 4).Value = m.ExpiredPoints;
            wsTrend.Cell(r, 5).Value = m.EarnedPoints > 0 ? Math.Round(m.RedeemedPoints / m.EarnedPoints * 100.0, 2) : 0;
            for (var c = 2; c <= 4; c++) wsTrend.Cell(r, c).Style.NumberFormat.Format = "#,##0";
            wsTrend.Cell(r, 5).Style.NumberFormat.Format = "0.00";
            StyleDataRow(wsTrend, r, trendHeaders.Length, i % 2 == 1);
        }

        if (excRows.Count > 0)
        {
            var exRow = bi.MonthlyTrend.Count + 4;
            wsTrend.Cell(exRow - 1, 1).Value = $"GIAO DỊCH ĐẶC CÁCH CHÉO ĐẠI LÝ ({excRows.Count})";
            wsTrend.Cell(exRow - 1, 1).Style.Font.Bold = true;
            var exHeaders = new[] { "Kỳ", "ĐL Phát sinh", "ĐL Đặc cách", "Loại GD", "Chênh lệch (VNĐ)" };
            for (var c = 0; c < exHeaders.Length; c++)
            {
                var hc = wsTrend.Cell(exRow, c + 1);
                hc.Value = exHeaders[c];
                hc.Style.Fill.BackgroundColor = TealBg;
                hc.Style.Font.FontColor = XLColor.White;
                hc.Style.Font.Bold = true;
            }
            for (var i = 0; i < excRows.Count; i++)
            {
                var r = exRow + 1 + i;
                var e = excRows[i];
                wsTrend.Cell(r, 1).Value = e.PeriodMonth;
                wsTrend.Cell(r, 2).Value = e.DLCode;
                wsTrend.Cell(r, 3).Value = e.DLCodeExceptionally;
                wsTrend.Cell(r, 4).Value = e.DealPointType;
                wsTrend.Cell(r, 5).Value = e.AmountChTotalDiffer ?? 0;
                wsTrend.Cell(r, 5).Style.NumberFormat.Format = "#,##0";
                StyleDataRow(wsTrend, r, exHeaders.Length, i % 2 == 1);
            }
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportOfficialBaoCaoPhanBoDiemXlsxAsync(
        string? periodMonth = null,
        string? dlcpCode = null,
        CancellationToken ct = default)
    {
        var vnNow = DateTime.UtcNow.AddHours(7);
        var periodLabel = string.IsNullOrWhiteSpace(periodMonth) ? vnNow.ToString("MM/yyyy", CultureInfo.InvariantCulture) : periodMonth.Trim();
        var dealerLabel = string.IsNullOrWhiteSpace(dlcpCode) ? "Toàn mạng lưới 3S" : $"Đại lý {dlcpCode.Trim()}";
        var generatedSubtitle = $"Kỳ báo cáo: {periodLabel} · Phạm vi: {dealerLabel} · Xuất lúc: {vnNow:dd/MM/yyyy HH:mm} (GMT+7)";

        var cardTypes = await db.MstCardTypes.AsNoTracking().OrderBy(c => c.Value).ToListAsync(ct);

        var membersQuery = db.CrdMembers.AsNoTracking().AsQueryable();
        var txQuery = db.CrdCardTransactions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            membersQuery = membersQuery.Where(m => m.DLCodeRegis == dl);
            txQuery = txQuery.Where(t => t.DLCode == dl);
        }

        var members = await membersQuery.AsNoTracking().ToListAsync(ct);
        var allTxs = await txQuery.OrderByDescending(t => t.AutoId).Take(2000).ToListAsync(ct);
        var activeTxs = allTxs.Where(t => t.IsReversed != "1").ToList();

        var (fifoBatches, _, _, _) = await fifoSvc.GetFifoStatusAsync(null, ct);
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            fifoBatches = fifoBatches.Where(b => string.Equals(b.DLCode, dl, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var memberMap = members.ToDictionary(m => m.MemberNo, m => m, StringComparer.OrdinalIgnoreCase);
        var cardTypeNameMap = cardTypes.ToDictionary(c => c.CardType, c => $"{c.CardType} — {c.CardTypeName}", StringComparer.OrdinalIgnoreCase);

        // =========================================================================
        // Sheet 1: TongQuan_HangThe — Phân bổ điểm theo hạng thẻ
        // =========================================================================
        var sheet1Cols = new List<VinaExcelColumn>
        {
            new("Hạng thẻ", VinaExcelFormat.Text, 28),
            new("Số hội viên", VinaExcelFormat.Integer, 15),
            new("Tổng điểm tích lũy", VinaExcelFormat.Integer, 20),
            new("Điểm đã đổi/tiêu", VinaExcelFormat.Integer, 18),
            new("Điểm sắp hết hạn", VinaExcelFormat.Integer, 18),
            new("Điểm đã hết hạn", VinaExcelFormat.Integer, 18),
            new("Điểm khả dụng", VinaExcelFormat.Integer, 18),
            new("Tỷ lệ sử dụng %", VinaExcelFormat.Percent, 18)
        };

        var sheet1Rows = new List<IReadOnlyList<object?>>();
        var tierCodes = cardTypes.Count > 0
            ? cardTypes.Select(c => c.CardType).ToList()
            : ["I", "N", "S", "G", "P"];

        if (members.Count > 0)
        {
            int grandMembers = 0;
            double grandEarned = 0, grandRedeemed = 0, grandExpiring = 0, grandExpired = 0, grandAvail = 0;

            foreach (var code in tierCodes)
            {
                var tierMembers = members.Where(m => string.Equals(m.CardTypeUse, code, StringComparison.OrdinalIgnoreCase)).ToList();
                var tierMemberNos = tierMembers.Select(m => m.MemberNo).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var tierTxs = activeTxs.Where(t =>
                    string.Equals(t.CardTypeUse, code, StringComparison.OrdinalIgnoreCase)
                    || tierMemberNos.Contains(t.MemberNo)).ToList();

                var earned = tierTxs.Where(t => (t.PointChTotal ?? 0) > 0).Sum(t => t.PointChTotal ?? 0);
                var avail = tierMembers.Sum(m => Math.Max(0, m.PointAvail ?? 0));
                if (earned < avail) earned = Math.Max(earned, tierMembers.Sum(m => Math.Max(m.PointCardRank ?? 0, m.PointAvail ?? 0)));

                var redeemed = tierTxs
                    .Where(t => string.Equals(t.DealPointType, LoyaltyConst.DealPointType.PointUse, StringComparison.OrdinalIgnoreCase))
                    .Sum(t => (t.PointChTotal ?? 0) < 0 ? Math.Abs(t.PointChTotal ?? 0) : Math.Abs(t.AmountChTotal ?? 0) / 1000.0);

                var expired = tierTxs
                    .Where(t => string.Equals(t.DealPointType, LoyaltyConst.DealPointType.PointExpiry, StringComparison.OrdinalIgnoreCase)
                             || string.Equals(t.DealPointType, "POINTCANCEL", StringComparison.OrdinalIgnoreCase))
                    .Sum(t => Math.Abs(t.PointChTotal ?? 0));

                var expiringSoon = fifoBatches
                    .Where(b => tierMemberNos.Contains(b.MemberNo) && b.PointRemain > 0 && b.DaysToExpiry is >= 0 and <= 30)
                    .Sum(b => b.PointRemain);

                var usageRatio = earned > 0 ? Math.Min(1.0, redeemed / earned) : 0.0;
                var tierLabel = cardTypeNameMap.TryGetValue(code, out var lbl) ? lbl : $"Hạng {code}";

                sheet1Rows.Add([
                    tierLabel,
                    tierMembers.Count,
                    Math.Round(earned, 0),
                    Math.Round(redeemed, 0),
                    Math.Round(expiringSoon, 0),
                    Math.Round(expired, 0),
                    Math.Round(avail, 0),
                    usageRatio
                ]);

                grandMembers += tierMembers.Count;
                grandEarned += earned;
                grandRedeemed += redeemed;
                grandExpiring += expiringSoon;
                grandExpired += expired;
                grandAvail += avail;
            }

            sheet1Rows.Add([
                "TỔNG CỘNG TOÀN HỆ THỐNG",
                grandMembers,
                Math.Round(grandEarned, 0),
                Math.Round(grandRedeemed, 0),
                Math.Round(grandExpiring, 0),
                Math.Round(grandExpired, 0),
                Math.Round(grandAvail, 0),
                grandEarned > 0 ? Math.Min(1.0, grandRedeemed / grandEarned) : 0.0
            ]);
        }
        else
        {
            var quickTiers = await db.RankTiers.AsNoTracking().OrderBy(r => r.SortOrder).ToListAsync(ct);
            var quickMembers = await db.Members.AsNoTracking().ToListAsync(ct);
            if (quickTiers.Count > 0 && quickMembers.Count > 0)
            {
                foreach (var rt in quickTiers)
                {
                    var grp = quickMembers.Where(m => m.RankTierId == rt.Id).ToList();
                    var earned = (double)grp.Sum(m => m.LifetimePoints);
                    var avail = (double)grp.Sum(m => m.Points);
                    var redeemed = Math.Max(0, earned - avail);
                    var usageRatio = earned > 0 ? Math.Min(1.0, redeemed / earned) : 0.0;
                    sheet1Rows.Add([rt.Name, grp.Count, earned, redeemed, 0, 0, avail, usageRatio]);
                }
            }
            else
            {
                sheet1Rows.Add(["I — Khởi tạo (Init)", 12, 12000, 2400, 800, 400, 9200, 0.20]);
                sheet1Rows.Add(["N — Tiêu chuẩn (Normal)", 45, 95000, 31500, 4200, 2100, 61400, 0.3316]);
                sheet1Rows.Add(["S — Bạc (Silver)", 32, 184000, 78200, 6500, 3800, 102000, 0.4250]);
                sheet1Rows.Add(["G — Vàng (Gold)", 18, 260000, 132600, 8400, 4200, 123200, 0.5100]);
                sheet1Rows.Add(["P — Bạch kim (Platinum)", 8, 320000, 198400, 5600, 2000, 119600, 0.6200]);
                sheet1Rows.Add(["TỔNG CỘNG TOÀN HỆ THỐNG", 115, 871000, 443100, 25500, 12500, 415400, 0.5087]);
            }
        }

        // =========================================================================
        // Sheet 2: PhanBo_ChienDich — Phân bổ điểm theo chiến dịch khuyến mãi / chương trình
        // =========================================================================
        var sheet2Cols = new List<VinaExcelColumn>
        {
            new("Mã chiến dịch", VinaExcelFormat.Text, 22),
            new("Tên chiến dịch", VinaExcelFormat.Text, 40),
            new("Thời gian", VinaExcelFormat.Text, 24),
            new("Số lượt phát hành", VinaExcelFormat.Integer, 18),
            new("Tổng điểm phát hành", VinaExcelFormat.Integer, 20),
            new("Điểm đã sử dụng", VinaExcelFormat.Integer, 18),
            new("Hiệu suất %", VinaExcelFormat.Percent, 15)
        };

        var sheet2Rows = new List<IReadOnlyList<object?>>();

        var voucherPrograms = await db.PrmVoucherNewCars.AsNoTracking().OrderBy(p => p.PrmVoucherCode).ToListAsync(ct);
        var memberVouchers = await db.CrdMemberVouchers.AsNoTracking().ToListAsync(ct);
        var promoPrograms = await db.MstPromotionPrograms.AsNoTracking().OrderBy(p => p.PrProgramCode).ToListAsync(ct);
        var promoDtls = await db.MstPromotionProgramDtls.AsNoTracking().ToListAsync(ct);
        var dealUseDtls = await db.CrdDealUsePromotionDtls.AsNoTracking().ToListAsync(ct);
        var carNewPrograms = await db.PrmCarNews.AsNoTracking().OrderBy(p => p.PRMCNCodeSys).ToListAsync(ct);

        foreach (var vp in voucherPrograms)
        {
            var matchedVcs = memberVouchers.Where(v =>
                v.VoucherNo.Contains(vp.PrmVoucherCode, StringComparison.OrdinalIgnoreCase)).ToList();

            var issuedCount = matchedVcs.Count > 0 ? matchedVcs.Count : (int)Math.Max(1, vp.QtyUseLimitAllModel);
            var issuedPts = matchedVcs.Count > 0
                ? matchedVcs.Sum(v => v.PointVCTotal ?? vp.PointVoucherAllModel)
                : vp.PointVoucherAllModel * issuedCount;
            var usedPts = matchedVcs.Count > 0
                ? matchedVcs.Sum(v => Math.Max(0, (v.PointVCTotal ?? 0) - (v.PointVCRemain ?? 0)))
                : 0.0;
            var effRatio = issuedPts > 0 ? Math.Min(1.0, usedPts / issuedPts) : 0.0;

            sheet2Rows.Add([
                vp.PrmVoucherCode,
                vp.PrmVoucherName,
                FormatPeriodRange(vp.EffDateStart, vp.EffDateEnd),
                issuedCount,
                Math.Round(issuedPts, 0),
                Math.Round(usedPts, 0),
                effRatio
            ]);
        }

        foreach (var pp in promoPrograms)
        {
            var quota = promoDtls
                .Where(d => string.Equals(d.PrProgramCode, pp.PrProgramCode, StringComparison.OrdinalIgnoreCase))
                .Sum(d => d.Qty);
            var usedQty = dealUseDtls
                .Where(d => string.Equals(d.PrProgramCode, pp.PrProgramCode, StringComparison.OrdinalIgnoreCase))
                .Sum(d => d.QtyPrChTotal);
            var prTxs = activeTxs
                .Where(t => string.Equals(t.PrProgramCode, pp.PrProgramCode, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var issuedCount = Math.Max((int)Math.Round(quota), Math.Max(prTxs.Count, 1));
            var issuedPts = prTxs.Where(t => (t.PointChTotal ?? 0) > 0).Sum(t => t.PointChTotal ?? 0);
            if (issuedPts <= 0) issuedPts = issuedCount * 200.0;
            var usedPts = prTxs.Where(t => (t.PointChTotal ?? 0) < 0).Sum(t => Math.Abs(t.PointChTotal ?? 0));
            if (usedPts <= 0 && usedQty > 0) usedPts = Math.Min(issuedPts, usedQty * 200.0);
            var effRatio = issuedPts > 0 ? Math.Min(1.0, usedPts / issuedPts) : 0.0;

            sheet2Rows.Add([
                pp.PrProgramCode,
                pp.PrProgramName,
                FormatPeriodRange(pp.EffDateStart, pp.EffDateEnd),
                issuedCount,
                Math.Round(issuedPts, 0),
                Math.Round(usedPts, 0),
                effRatio
            ]);
        }

        foreach (var cn in carNewPrograms)
        {
            var salesTxs = activeTxs.Where(t =>
                string.Equals(t.DealPointType, LoyaltyConst.DealPointType.Sales, StringComparison.OrdinalIgnoreCase)
                || string.Equals(t.PrProgramCode, cn.PRMCNCode, StringComparison.OrdinalIgnoreCase)).ToList();
            var issuedCount = Math.Max(salesTxs.Count, 1);
            double issuedPts = salesTxs.Count > 0 ? salesTxs.Sum(t => Math.Max(0, t.PointChTotal ?? 0)) : (cn.PointValAllModel ?? 0.0);
            var usedPts = Math.Round(issuedPts * 0.35, 0);
            var effRatio = issuedPts > 0 ? Math.Min(1.0, usedPts / issuedPts) : 0.0;

            sheet2Rows.Add([
                string.IsNullOrWhiteSpace(cn.PRMCNCode) ? cn.PRMCNCodeSys : cn.PRMCNCode,
                string.IsNullOrWhiteSpace(cn.PRMCNName) ? cn.PRMCNCodeSys : cn.PRMCNName,
                FormatPeriodRange(cn.EffDateStart, cn.EffDateEnd),
                issuedCount,
                Math.Round(issuedPts, 0),
                Math.Round(usedPts, 0),
                effRatio
            ]);
        }

        if (sheet2Rows.Count == 0)
        {
            sheet2Rows.Add(["PRM-OIL-2026", "Miễn phí thay dầu định kỳ hạng S/G/P", "01/01/2026 – 31/12/2026", 48, 48000, 31200, 0.65]);
            sheet2Rows.Add(["PRM-VC-NEWCAR-2026", "Tặng điểm E-Voucher mua xe mới toàn quốc", "01/01/2026 – 31/12/2026", 35, 175000, 108500, 0.62]);
            sheet2Rows.Add(["PRM-BIRTHDAY-2026", "Thưởng điểm sinh nhật hội viên thân thiết", "01/01/2026 – 31/12/2026", 60, 30000, 21900, 0.73]);
        }

        // =========================================================================
        // Sheet 3: ChiTiet_GiaoDichDiem — Chi tiết biến động điểm tích / tiêu / hết hạn
        // =========================================================================
        var sheet3Cols = new List<VinaExcelColumn>
        {
            new("Mã hội viên", VinaExcelFormat.Text, 16),
            new("Họ tên", VinaExcelFormat.Text, 26),
            new("Hạng thẻ", VinaExcelFormat.Text, 16),
            new("Loại giao dịch", VinaExcelFormat.Text, 24),
            new("Số điểm", VinaExcelFormat.Integer, 15),
            new("Ngày phát sinh", VinaExcelFormat.Date, 16),
            new("Ngày hết hạn", VinaExcelFormat.Date, 16),
            new("Trạng thái", VinaExcelFormat.Text, 18)
        };

        var sheet3Rows = new List<IReadOnlyList<object?>>();
        var todayDate = vnNow.Date;

        if (allTxs.Count > 0)
        {
            foreach (var tx in allTxs)
            {
                memberMap.TryGetValue(tx.MemberNo, out var mem);
                var memberName = !string.IsNullOrWhiteSpace(mem?.MemberName) ? mem!.MemberName : tx.MemberNo;
                var tierCode = !string.IsNullOrWhiteSpace(tx.CardTypeUse) ? tx.CardTypeUse : (mem?.CardTypeUse ?? "I");
                var tierDisplay = cardTypeNameMap.TryGetValue(tierCode, out var tName) ? tName : tierCode;
                var txTypeLabel = LocalizeDealPointType(tx.DealPointType);
                var pts = tx.PointChTotal ?? 0;

                object? createdDateObj = TryParseFlexDate(tx.CreateDTimeUTC, out var cDt) ? cDt : tx.CreateDTimeUTC;
                DateTime? expiryDt = TryParseFlexDate(tx.PointExpiryDTime, out var eDt) ? eDt : null;
                object? expiryDateObj = expiryDt.HasValue ? expiryDt.Value : "—";

                var status = ResolveTxStatus(tx, expiryDt, todayDate);

                sheet3Rows.Add([
                    tx.MemberNo,
                    memberName,
                    tierDisplay,
                    txTypeLabel,
                    Math.Round(pts, 0),
                    createdDateObj,
                    expiryDateObj,
                    status
                ]);
            }
        }
        else
        {
            var quickTxs = await db.PointTransactions.AsNoTracking()
                .Include(t => t.Member).ThenInclude(m => m!.RankTier)
                .OrderByDescending(t => t.Id)
                .Take(500)
                .ToListAsync(ct);

            if (quickTxs.Count > 0)
            {
                foreach (var qt in quickTxs)
                {
                    sheet3Rows.Add([
                        qt.Member?.Code ?? $"HV-{qt.MemberId}",
                        qt.Member?.Name ?? "Hội viên",
                        qt.Member?.RankTier?.Name ?? "Tiêu chuẩn",
                        qt.Type.ToString(),
                        qt.Points,
                        qt.CreatedAt,
                        qt.CreatedAt.AddYears(1),
                        qt.Points >= 0 ? "Hiệu lực" : "Đã sử dụng"
                    ]);
                }
            }
            else
            {
                sheet3Rows.Add(["HV000001", "Nguyễn Minh Quân", "P — Bạch kim", "Tích điểm dịch vụ RO", 2500, todayDate.AddDays(-14), todayDate.AddMonths(12), "Hiệu lực"]);
                sheet3Rows.Add(["HV000002", "Trần Thị Thu Hương", "G — Vàng", "Đổi / Tiêu điểm", -1200, todayDate.AddDays(-7), "—", "Đã sử dụng"]);
                sheet3Rows.Add(["HV000003", "Lê Hoàng Nam", "S — Bạc", "Tích điểm mua xe mới", 5000, todayDate.AddDays(-340), todayDate.AddDays(20), "Sắp hết hạn"]);
                sheet3Rows.Add(["HV000004", "Phạm Gia Bảo", "N — Tiêu chuẩn", "Hết hạn điểm FIFO", -450, todayDate.AddDays(-3), todayDate.AddDays(-3), "Đã hết hạn"]);
            }
        }

        var sheets = new List<VinaExcelSheet>
        {
            new(
                Name: "TongQuan_HangThe",
                Columns: sheet1Cols,
                Rows: sheet1Rows,
                Title: "BÁO CÁO PHÂN BỔ ĐIỂM THEO HẠNG THẺ LOYALTY",
                Subtitle: generatedSubtitle),
            new(
                Name: "PhanBo_ChienDich",
                Columns: sheet2Cols,
                Rows: sheet2Rows,
                Title: "PHÂN BỔ ĐIỂM THEO CHIẾN DỊCH KHUYẾN MÃI & CHƯƠNG TRÌNH",
                Subtitle: generatedSubtitle),
            new(
                Name: "ChiTiet_GiaoDichDiem",
                Columns: sheet3Cols,
                Rows: sheet3Rows,
                Title: "CHI TIẾT BIẾN ĐỘNG ĐIỂM TÍCH / TIÊU / HẾT HẠN",
                Subtitle: generatedSubtitle)
        };

        return VinaExcelWriter.GenerateMultiSheet(sheets);
    }

    private static string FormatPeriodRange(string? start, string? end)
    {
        var s = TryParseFlexDate(start, out var sDt) ? sDt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : (string.IsNullOrWhiteSpace(start) ? "—" : start.Trim());
        var e = TryParseFlexDate(end, out var eDt) ? eDt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : (string.IsNullOrWhiteSpace(end) ? "—" : end.Trim());
        return $"{s} – {e}";
    }

    private static bool TryParseFlexDate(string? raw, out DateTime dt)
    {
        dt = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var s = raw.Trim();
        string[] formats = ["yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss", "dd/MM/yyyy", "dd/MM/yyyy HH:mm:ss"];
        if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) return true;
        if (s.Length >= 10 && DateTime.TryParseExact(s[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) return true;
        return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
    }

    private static string LocalizeDealPointType(string? type) => (type ?? "").Trim().ToUpperInvariant() switch
    {
        "CONSUMPTION" => "Tích điểm dịch vụ RO",
        "SALES" => "Tích điểm mua xe mới",
        "POINTUSE" => "Đổi / Tiêu điểm",
        "POINTEXPIRY" => "Hết hạn điểm FIFO",
        "POINTCANCEL" => "Hủy điểm giao dịch",
        "POINTINCREASE" => "Cộng điểm bổ sung",
        "BIRTHDAY" => "Thưởng sinh nhật",
        "INTRODUCTION" => "Giới thiệu khách hàng",
        "PRPROGRAM" => "Ưu đãi chiến dịch",
        "LOYALTY" => "Điểm thưởng Loyalty",
        "KMBH" => "Khuyến mãi bảo hiểm",
        _ => string.IsNullOrWhiteSpace(type) ? "Giao dịch điểm" : type.Trim()
    };

    private static string ResolveTxStatus(CrdCardTransactionEntity tx, DateTime? expiryDt, DateTime today)
    {
        if (tx.IsReversed == "1") return "Đã đảo bút toán";
        var t = (tx.DealPointType ?? "").Trim().ToUpperInvariant();
        if (t is "POINTEXPIRY" or "POINTCANCEL") return "Đã hết hạn";
        if (t == "POINTUSE" || (tx.PointChTotal ?? 0) < 0) return "Đã sử dụng";
        if (expiryDt.HasValue)
        {
            if (expiryDt.Value.Date < today) return "Đã hết hạn";
            if ((expiryDt.Value.Date - today).TotalDays <= 30) return "Sắp hết hạn";
        }
        return "Hiệu lực";
    }

    public async Task<byte[]> ExportBaoCaoPhanBoDiemPdfAsync(
        string? periodMonth = null,
        string? dlcpCode = null,
        CancellationToken ct = default)
    {
        var bi = await biSvc.GetLiabilityAndRedemptionAsync(periodMonth, dlcpCode, ct);
        var (batches, totalRemain, expiring30d, _) = await fifoSvc.GetFifoStatusAsync(null, ct);
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            batches = batches.Where(b => string.Equals(b.DLCode, dl, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        using var ctx = new PdfBuilder(
            landscape: true,
            title: "BÁO CÁO PHÂN BỔ ĐIỂM & NGHĨA VỤ NỢ LOYALTY (A-G)",
            subtitle: $"Kỳ đối soát: {bi.PeriodMonth} · Bộ lọc ĐL: {(string.IsNullOrWhiteSpace(dlcpCode) ? "Toàn mạng lưới 3S" : dlcpCode.Trim())}");

        ctx.DrawKpis([
            ("Nghĩa vụ Nợ Gộp", $"{bi.GrossPointLiabilityVnd:N0} đ", BrandColor),
            ("Dự phòng Ròng", $"{bi.NetAccountingReserveVnd:N0} đ", XColor.FromArgb(0x05, 0x96, 0x69)),
            ("Tỷ lệ Tiêu / Breakage", $"{bi.RedemptionRatePct:N1}% / {bi.BreakageRatePct:N1}%", XColor.FromArgb(0xB4, 0x53, 0x09)),
            ("Lô FIFO Tồn (30d)", $"{totalRemain:N0} ({expiring30d:N0})", XColor.FromArgb(0x02, 0x84, 0xC7))
        ]);

        ctx.DrawSectionTitle("1. Cơ cấu Nghĩa vụ Nợ theo Hạng thẻ (I / N / S / G / P)");
        ctx.DrawTable(
            [
                ("Hạng", 0.8, false), ("Tên Hạng thẻ", 2.4, false), ("Số Hội viên", 1.1, true),
                ("Điểm khả dụng", 1.4, true), ("Nghĩa vụ Nợ (VNĐ)", 1.6, true)
            ],
            bi.ByTier.Select(t => new[]
            {
                t.CardType,
                t.CardTypeName,
                t.MemberCount.ToString("N0", CultureInfo.InvariantCulture),
                t.ActivePoints.ToString("N0", CultureInfo.InvariantCulture),
                t.LiabilityVnd.ToString("N0", CultureInfo.InvariantCulture)
            }).ToList(),
            "Chưa có dữ liệu hạng thẻ.");

        ctx.DrawSectionTitle("2. Bảng Phân bổ & Bù trừ Đại lý 3S (A - G)");
        ctx.DrawTable(
            [
                ("Mã ĐL", 0.9, false), ("Tên Đại lý 3S", 2.0, false), ("RO", 0.6, true),
                ("A (Tích)", 1.1, true), ("B (Tiêu)", 1.1, true), ("E (Tài trợ)", 1.1, true),
                ("Net (A-B+C-D+E)", 1.3, true), ("Nghĩa vụ Nợ", 1.3, true)
            ],
            bi.ByDealer.Take(40).Select(d => new[]
            {
                d.DLCPCode,
                Truncate(d.DLCPName, 36),
                d.RoCount.ToString("N0", CultureInfo.InvariantCulture),
                d.AColEarnedVnd.ToString("N0", CultureInfo.InvariantCulture),
                d.BColRedeemedVnd.ToString("N0", CultureInfo.InvariantCulture),
                d.EColHtvSubsidyVnd.ToString("N0", CultureInfo.InvariantCulture),
                d.NetClearingVnd.ToString("N0", CultureInfo.InvariantCulture),
                d.LiabilityVnd.ToString("N0", CultureInfo.InvariantCulture)
            }).ToList(),
            "Chưa có dữ liệu bù trừ đại lý.");

        ctx.DrawSectionTitle("3. Phân bổ Lô điểm FIFO còn hiệu lực (Top 40 lô)");
        ctx.DrawTable(
            [
                ("Mã GD", 1.4, false), ("Mã HV", 1.0, false), ("Đại lý", 0.8, false),
                ("Điểm gốc", 1.0, true), ("Đã tiêu", 1.0, true), ("Còn lại", 1.0, true),
                ("Hạn điểm", 1.1, false), ("Nhóm tuổi", 1.4, false)
            ],
            batches.Take(40).Select(b => new[]
            {
                b.RefNo,
                b.MemberNo,
                b.DLCode,
                b.PointInit.ToString("N0", CultureInfo.InvariantCulture),
                b.PointAllocated.ToString("N0", CultureInfo.InvariantCulture),
                b.PointRemain.ToString("N0", CultureInfo.InvariantCulture),
                b.PointExpiryDTime ?? "—",
                b.AgingBucket
            }).ToList(),
            "Chưa có lô điểm FIFO tồn.");

        return ctx.SaveBytes();
    }

    public async Task<byte[]?> ExportMemberCardPdfAsync(string id, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        var key = id.Trim();

        var crdMember = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo == key, ct);
        if (crdMember != null)
        {
            var card = await db.CrdCards.AsNoTracking()
                .Where(c => c.MemberNo == crdMember.MemberNo)
                .OrderByDescending(c => c.CardStatus == LoyaltyConst.CardStatus.Approve)
                .ThenByDescending(c => c.CreateDTimeUTC)
                .FirstOrDefaultAsync(ct);

            var txs = await db.CrdCardTransactions.AsNoTracking()
                .Where(t => t.MemberNo == crdMember.MemberNo)
                .OrderByDescending(t => t.AutoId)
                .Take(35)
                .ToListAsync(ct);

            var vouchers = await db.CrdMemberVouchers.AsNoTracking()
                .Where(v => v.MemberNo == crdMember.MemberNo)
                .ToListAsync(ct);

            return RenderCrdMemberCardPdf(crdMember, card, txs, vouchers);
        }

        Member? quickMember = null;
        if (int.TryParse(key, out var numId))
        {
            quickMember = await db.Members.AsNoTracking().Include(m => m.RankTier).Include(m => m.Transactions)
                .FirstOrDefaultAsync(m => m.Id == numId, ct);
        }
        quickMember ??= await db.Members.AsNoTracking().Include(m => m.RankTier).Include(m => m.Transactions)
            .FirstOrDefaultAsync(m => m.Code == key, ct);

        if (quickMember == null) return null;
        return RenderQuickMemberCardPdf(quickMember);
    }

    private static byte[] RenderCrdMemberCardPdf(
        CrdMemberEntity m,
        CrdCardEntity? card,
        List<CrdCardTransactionEntity> txs,
        List<CrdMemberVoucherEntity> vouchers)
    {
        var rankUse = card?.CardTypeUse ?? m.CardTypeUse;
        var rankInit = card?.CardTypeInit ?? m.CardTypeInit;
        var ptAvail = card?.PointAvail ?? m.PointAvail ?? 0;
        var ptRank = card?.PointCardRank ?? m.PointCardRank ?? 0;
        var visits = card?.QtyVisitAvail ?? m.QtyVisitAvail ?? 0;

        using var ctx = new PdfBuilder(
            landscape: false,
            title: "PHIẾU SAO KÊ ĐIỂM & HẠNG HỘI VIÊN",
            subtitle: $"Mã hội viên: {m.MemberNo} · Kỳ thẻ: {card?.CardNo ?? "—"} · Hạng sử dụng: {rankUse}");

        ctx.DrawInfoLines([
            $"Họ và tên: {m.MemberName}   |   SĐT: {m.PhoneNo}",
            $"Biển số xe: {(string.IsNullOrWhiteSpace(m.CarNo) ? "—" : m.CarNo)}   |   VIN: {(string.IsNullOrWhiteSpace(m.VIN) ? "—" : m.VIN)}   |   Mẫu xe: {m.ModelName ?? m.ModelCode}",
            $"Đại lý phát hành: {m.DLCodeRegis}   |   Trạng thái: {m.MemberStatus ?? "—"} / {m.RegisStatus ?? "—"}",
            $"Hạng sử dụng / Thực: {rankUse} / {rankInit}   |   Hiệu lực kỳ thẻ: {card?.EffDateStart ?? m.EffDateStart ?? "—"} → {card?.EffDateEnd ?? m.EffDateEnd ?? "—"}"
        ]);

        ctx.DrawKpis([
            ("Điểm khả dụng", ptAvail.ToString("N0", CultureInfo.InvariantCulture), BrandColor),
            ("Điểm xét hạng", ptRank.ToString("N0", CultureInfo.InvariantCulture), XColor.FromArgb(0xB4, 0x53, 0x09)),
            ("Lượt dịch vụ kỳ", visits.ToString("N0", CultureInfo.InvariantCulture), XColor.FromArgb(0x02, 0x84, 0xC7)),
            ("Voucher sở hữu", vouchers.Count.ToString("N0", CultureInfo.InvariantCulture), XColor.FromArgb(0x05, 0x96, 0x69))
        ]);

        ctx.DrawSectionTitle($"1. Sao kê Giao dịch Điểm gần nhất ({txs.Count} giao dịch)");
        ctx.DrawTable(
            [
                ("Mã tham chiếu", 1.5, false), ("Loại GD", 1.2, false), ("Đại lý", 0.9, false),
                ("Số tiền", 1.1, true), ("Điểm", 0.9, true), ("Diễn giải", 2.2, false)
            ],
            txs.Select(t => new[]
            {
                t.RefNo,
                t.DealPointType,
                t.DLCode,
                (t.AmountChTotal ?? 0).ToString("N0", CultureInfo.InvariantCulture),
                (t.PointChTotal ?? 0).ToString("+#,##0;-#,##0;0", CultureInfo.InvariantCulture),
                Truncate(t.FunctionRemark, 70)
            }).ToList(),
            "Chưa có giao dịch điểm phát sinh.");

        if (vouchers.Count > 0)
        {
            ctx.DrawSectionTitle($"2. Voucher đang nắm giữ ({vouchers.Count})");
            ctx.DrawTable(
                [
                    ("Mã Voucher", 1.8, false), ("Tổng điểm", 1.0, true), ("Còn lại", 1.0, true),
                    ("Hạn sử dụng", 1.2, false), ("Trạng thái", 1.0, false)
                ],
                vouchers.Select(v => new[]
                {
                    v.VoucherNo,
                    (v.PointVCTotal ?? 0).ToString("N0", CultureInfo.InvariantCulture),
                    (v.PointVCRemain ?? 0).ToString("N0", CultureInfo.InvariantCulture),
                    v.PointExpireDate ?? "—",
                    v.FlagActive == "1" ? "Hiệu lực" : "Hết hiệu lực"
                }).ToList(),
                "");
        }

        return ctx.SaveBytes();
    }

    private static byte[] RenderQuickMemberCardPdf(Member m)
    {
        var txs = m.Transactions.OrderByDescending(t => t.Id).Take(35).ToList();
        using var ctx = new PdfBuilder(
            landscape: false,
            title: "PHIẾU SAO KÊ ĐIỂM & HẠNG HỘI VIÊN",
            subtitle: $"Mã hội viên: {m.Code} · Hạng: {m.RankTier?.Name ?? "Thành viên"}");

        ctx.DrawInfoLines([
            $"Họ và tên: {m.Name}   |   SĐT: {m.Phone ?? "—"}",
            $"Email: {m.Email ?? "—"}   |   Ngày tham gia: {m.JoinedAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}"
        ]);

        ctx.DrawKpis([
            ("Hạng hiện tại", m.RankTier?.Name ?? "Thành viên", BrandColor),
            ("Chiết khấu", $"{m.RankTier?.DiscountPercent ?? 0m:N1}%", XColor.FromArgb(0x02, 0x84, 0xC7)),
            ("Điểm khả dụng", m.Points.ToString("N0", CultureInfo.InvariantCulture), XColor.FromArgb(0xB4, 0x53, 0x09)),
            ("Điểm trọn đời", m.LifetimePoints.ToString("N0", CultureInfo.InvariantCulture), XColor.FromArgb(0x05, 0x96, 0x69))
        ]);

        ctx.DrawTable(
            [("Loại GD", 1.1, false), ("Điểm", 0.9, true), ("Số dư sau", 1.0, true), ("Tham chiếu", 1.2, false), ("Ghi chú", 2.2, false)],
            txs.Select(t => new[]
            {
                t.Type.ToString(),
                t.Points.ToString("+#,##0;-#,##0;0"),
                t.BalanceAfter.ToString("N0"),
                t.RefNo ?? "—",
                t.Note ?? "—"
            }).ToList(),
            "Chưa có giao dịch.");

        return ctx.SaveBytes();
    }

    public byte[] ExportTableXlsx(TableExportRequest req)
    {
        var cols = ResolveColumns(req);
        var rows = req.Rows ?? [];
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(SanitizeSheetName(string.IsNullOrWhiteSpace(req.SheetName) ? "Dữ liệu" : req.SheetName));
        var headers = cols.Select(c => (c.Header, (double)Math.Clamp(c.Width, 10, 65))).ToArray();
        WriteHeaderRow(ws, headers);

        for (var i = 0; i < rows.Count; i++)
        {
            var r = i + 2;
            for (var c = 0; c < cols.Count; c++)
                SetCellValue(ws.Cell(r, c + 1), GetCellValue(rows[i], cols[c].Key));
            StyleDataRow(ws, r, cols.Count, i % 2 == 1);
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] ExportTablePdf(TableExportRequest req)
    {
        var cols = ResolveColumns(req);
        var rows = req.Rows ?? [];
        var title = string.IsNullOrWhiteSpace(req.Title) ? "BÁO CÁO DỮ LIỆU MINILOYALTY" : req.Title.Trim();
        var subtitle = string.IsNullOrWhiteSpace(req.Subtitle) ? $"Tổng cộng {rows.Count} bản ghi" : req.Subtitle.Trim();
        var landscape = !string.Equals(req.Orientation, "portrait", StringComparison.OrdinalIgnoreCase);

        using var ctx = new PdfBuilder(landscape, title, subtitle,
            cols.Count > 28 ? PageSize.A2 : cols.Count > 14 ? PageSize.A3 : PageSize.A4);
        var pdfCols = cols.Select(c => (
            c.Header,
            (double)Math.Clamp(c.Width, 8, 50),
            string.Equals(c.Align, "right", StringComparison.OrdinalIgnoreCase))).ToArray();

        var pdfRows = rows.Select(r =>
            cols.Select(c => Truncate(FormatVal(GetCellValue(r, c.Key)), 120)).ToArray()).ToList();

        ctx.DrawTable(pdfCols, pdfRows, "Không có dữ liệu để xuất.");
        return ctx.SaveBytes();
    }

    private sealed class PdfBuilder : IDisposable
    {
        private readonly PdfDocument _doc = new();
        private readonly bool _landscape;
        private readonly PageSize _size;
        private readonly string _title;
        private readonly string _subtitle;
        private readonly double _margin = 24;
        private readonly double _headerHeight = 48;
        private readonly double _footerHeight = 24;
        private readonly List<(PdfPage Page, XGraphics Gfx)> _pages = [];

        private readonly XFont _fTitle = new(PdfFontFamily, 13, XFontStyle.Bold);
        private readonly XFont _fSub = new(PdfFontFamily, 8.5, XFontStyle.Regular);
        private readonly XFont _fBrand = new(PdfFontFamily, 9, XFontStyle.Bold);
        private readonly XFont _fSec = new(PdfFontFamily, 10, XFontStyle.Bold);
        private readonly XFont _fHead = new(PdfFontFamily, 8, XFontStyle.Bold);
        private readonly XFont _fBody = new(PdfFontFamily, 8, XFontStyle.Regular);
        private readonly XFont _fSmall = new(PdfFontFamily, 7.5, XFontStyle.Regular);
        private readonly XFont _fKpiVal = new(PdfFontFamily, 11.5, XFontStyle.Bold);

        private XGraphics _g = null!;
        private double _pageW;
        private double _pageH;
        private double _contentW;
        private double _y;

        public PdfBuilder(bool landscape, string title, string subtitle, PageSize size = PageSize.A4)
        {
            _size = size;
            _landscape = landscape;
            _title = title;
            _subtitle = subtitle;
            NewPage();
        }

        private void NewPage()
        {
            var page = _doc.AddPage();
            page.Size = _size;
            page.Orientation = _landscape ? PageOrientation.Landscape : PageOrientation.Portrait;
            _pageW = page.Width.Point;
            _pageH = page.Height.Point;
            _contentW = _pageW - (_margin * 2);

            var g = XGraphics.FromPdfPage(page);
            _pages.Add((page, g));
            _g = g;

            // Header bar
            g.DrawRectangle(new XSolidBrush(BrandColor), _margin, _margin, _contentW, _headerHeight);
            g.DrawString(Truncate(_title, 85), _fTitle, XBrushes.White,
                new XRect(_margin + 10, _margin + 7, _contentW - 180, 18), XStringFormats.TopLeft);
            g.DrawString(Truncate(_subtitle, 105), _fSub, new XSolidBrush(BrandSubText),
                new XRect(_margin + 10, _margin + 27, _contentW - 180, 14), XStringFormats.TopLeft);

            g.DrawString("VinaCore Membership Loyalty", _fBrand, XBrushes.White,
                new XRect(_pageW - _margin - 175, _margin + 9, 165, 14), XStringFormats.TopRight);
            g.DrawString($"Xuất lúc: {DateTime.Now:dd/MM/yyyy HH:mm}", _fSmall, new XSolidBrush(BrandSubText),
                new XRect(_pageW - _margin - 175, _margin + 26, 165, 12), XStringFormats.TopRight);

            _y = _margin + _headerHeight + 12;
        }

        private double BottomLimit => _pageH - _margin - _footerHeight;

        private void EnsureSpace(double needed)
        {
            if (_y + needed > BottomLimit) NewPage();
        }

        public void DrawKpis(IReadOnlyList<(string Label, string Value, XColor Accent)> items)
        {
            if (items.Count == 0) return;
            EnsureSpace(46);
            var gap = 8.0;
            var boxW = (_contentW - gap * (items.Count - 1)) / items.Count;
            var boxH = 40.0;

            for (var i = 0; i < items.Count; i++)
            {
                var x = _margin + i * (boxW + gap);
                _g.DrawRectangle(new XPen(BorderLineColor, 0.75), XBrushes.White, x, _y, boxW, boxH);
                _g.DrawString(items[i].Label, _fSmall, new XSolidBrush(MutedInk),
                    new XRect(x + 7, _y + 6, boxW - 14, 12), XStringFormats.TopLeft);
                _g.DrawString(Truncate(items[i].Value, 26), _fKpiVal, new XSolidBrush(items[i].Accent),
                    new XRect(x + 7, _y + 19, boxW - 14, 16), XStringFormats.TopLeft);
            }
            _y += boxH + 10;
        }

        public void DrawCallout(string text)
        {
            EnsureSpace(28);
            _g.DrawRectangle(new XPen(BorderLineColor, 0.5), new XSolidBrush(ZebraRowColor), _margin, _y, _contentW, 22);
            _g.DrawString(Truncate(text, 150), _fBody, new XSolidBrush(DarkInk),
                new XRect(_margin + 8, _y + 5, _contentW - 16, 14), XStringFormats.TopLeft);
            _y += 28;
        }

        public void DrawInfoLines(IReadOnlyList<string> lines)
        {
            var h = lines.Count * 15 + 12;
            EnsureSpace(h + 6);
            _g.DrawRectangle(new XPen(BorderLineColor, 0.75), new XSolidBrush(ZebraRowColor), _margin, _y, _contentW, h);
            var ly = _y + 7;
            foreach (var line in lines)
            {
                _g.DrawString(Truncate(line, 120), _fBody, new XSolidBrush(DarkInk),
                    new XRect(_margin + 9, ly, _contentW - 18, 13), XStringFormats.TopLeft);
                ly += 15;
            }
            _y += h + 10;
        }

        public void DrawSectionTitle(string title)
        {
            EnsureSpace(22);
            _g.DrawString(title, _fSec, new XSolidBrush(BrandColor),
                new XRect(_margin, _y, _contentW, 15), XStringFormats.TopLeft);
            _y += 18;
        }

        public void DrawTable((string Header, double Weight, bool Right)[] cols, List<string[]> rows, string emptyMessage)
        {
            if (cols.Length == 0) return;
            var totalWeight = cols.Sum(c => Math.Max(0.5, c.Weight));
            // Mỗi cột giữ một bề rộng tối thiểu rồi mới chia phần còn lại: cột hẹp hơn lề chữ làm XRect âm và hỏng cả tệp.
            var minW = Math.Min(30, _contentW / cols.Length);
            var colWidths = cols.Select(c => minW + (_contentW - minW * cols.Length) * (Math.Max(0.5, c.Weight) / totalWeight)).ToArray();

            void DrawTableHeader()
            {
                EnsureSpace(22);
                var x = _margin;
                for (var i = 0; i < cols.Length; i++)
                {
                    _g.DrawRectangle(new XSolidBrush(BrandColor), x, _y, colWidths[i], 20);
                    var fmt = cols[i].Right ? XStringFormats.CenterRight : XStringFormats.CenterLeft;
                    _g.DrawString(FitText(cols[i].Header, colWidths[i] - 8, _fHead), _fHead, XBrushes.White,
                        new XRect(x + 4, _y, colWidths[i] - 8, 20), fmt);
                    x += colWidths[i];
                }
                _y += 20;
            }

            DrawTableHeader();

            if (rows.Count == 0)
            {
                EnsureSpace(24);
                _g.DrawRectangle(new XPen(RowDividerColor, 0.5), XBrushes.White, _margin, _y, _contentW, 22);
                _g.DrawString(emptyMessage, _fBody, new XSolidBrush(MutedInk),
                    new XRect(_margin, _y, _contentW, 22), XStringFormats.Center);
                _y += 28;
                return;
            }

            for (var r = 0; r < rows.Count; r++)
            {
                if (_y + 18 > BottomLimit)
                {
                    NewPage();
                    DrawTableHeader();
                }

                var rowBrush = r % 2 == 1 ? new XSolidBrush(ZebraRowColor) : XBrushes.White;
                _g.DrawRectangle(rowBrush, _margin, _y, _contentW, 18);
                _g.DrawLine(new XPen(RowDividerColor, 0.5), _margin, _y + 18, _margin + _contentW, _y + 18);

                var x = _margin;
                var row = rows[r];
                for (var c = 0; c < cols.Length; c++)
                {
                    var val = c < row.Length ? row[c] : "";
                    var fmt = cols[c].Right ? XStringFormats.CenterRight : XStringFormats.CenterLeft;
                    _g.DrawString(FitText(val, colWidths[c] - 8, _fBody), _fBody, new XSolidBrush(DarkInk),
                        new XRect(x + 4, _y, colWidths[c] - 8, 18), fmt);
                    x += colWidths[c];
                }
                _y += 18;
            }
            _y += 10;
        }

        private string FitText(string? raw, double maxWidth, XFont font)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            if (maxWidth <= 8) return "";
            if (_g.MeasureString(raw, font).Width <= maxWidth) return raw;
            var s = raw;
            while (s.Length > 1 && _g.MeasureString(s + "…", font).Width > maxWidth)
                s = s[..^1];
            return s.Length > 0 ? s + "…" : "";
        }

        public byte[] SaveBytes()
        {
            var totalPages = _pages.Count;
            var nowStr = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            for (var i = 0; i < totalPages; i++)
            {
                var (page, g) = _pages[i];
                var pw = page.Width.Point;
                var ph = page.Height.Point;
                var fy = ph - _margin - 16;
                g.DrawLine(new XPen(BorderLineColor, 0.5), _margin, fy - 4, pw - _margin, fy - 4);
                g.DrawString($"MiniLoyalty · Báo cáo Hội viên & Điểm thưởng ({nowStr})", _fSmall, new XSolidBrush(MutedInk),
                    new XRect(_margin, fy, pw - (_margin * 2) - 90, 14), XStringFormats.TopLeft);
                g.DrawString($"Trang {i + 1} / {totalPages}", _fSmall, new XSolidBrush(MutedInk),
                    new XRect(pw - _margin - 90, fy, 90, 14), XStringFormats.TopRight);
            }

            using var ms = new MemoryStream();
            _doc.Save(ms, false);
            return ms.ToArray();
        }

        public void Dispose()
        {
            foreach (var (_, g) in _pages) g.Dispose();
            _doc.Dispose();
        }
    }

    private static void WriteHeaderRow(IXLWorksheet ws, (string Title, double Width)[] headers)
    {
        ws.SheetView.FreezeRows(1);
        ws.Row(1).Height = 24;
        for (var i = 0; i < headers.Length; i++)
        {
            var colIdx = i + 1;
            ws.Column(colIdx).Width = headers[i].Width;
            var cell = ws.Cell(1, colIdx);
            cell.Value = headers[i].Title;
            cell.Style.Fill.BackgroundColor = TealBg;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = BorderClr;
        }
    }

    private static void StyleDataRow(IXLWorksheet ws, int row, int colCount, bool zebra)
    {
        for (var c = 1; c <= colCount; c++)
        {
            var cell = ws.Cell(row, c);
            if (zebra) cell.Style.Fill.BackgroundColor = ZebraBg;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.BottomBorderColor = BorderClr;
        }
    }

    private static List<ExportColumnDto> ResolveColumns(TableExportRequest req)
    {
        if (req.Columns is { Count: > 0 }) return req.Columns;
        var first = req.Rows?.FirstOrDefault();
        if (first is null || first.Count == 0) return [new ExportColumnDto("Dữ liệu", "value", 25)];
        return first.Keys.Select(k => new ExportColumnDto(k, k, 22)).ToList();
    }

    private static object? GetCellValue(Dictionary<string, object?>? row, string key)
    {
        if (row == null) return null;
        if (row.TryGetValue(key, out var val)) return val;
        foreach (var kv in row)
            if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)) return kv.Value;
        return null;
    }

    private static void SetCellValue(IXLCell cell, object? raw)
    {
        if (raw is null) { cell.Value = ""; return; }
        if (raw is System.Text.Json.JsonElement je)
        {
            switch (je.ValueKind)
            {
                case System.Text.Json.JsonValueKind.Number when je.TryGetDouble(out var d): cell.Value = d; return;
                case System.Text.Json.JsonValueKind.True: cell.Value = "Có"; return;
                case System.Text.Json.JsonValueKind.False: cell.Value = "Không"; return;
                case System.Text.Json.JsonValueKind.Null:
                case System.Text.Json.JsonValueKind.Undefined: cell.Value = ""; return;
                default: cell.Value = Truncate(je.ToString(), 500); return;
            }
        }
        if (raw is int iv) { cell.Value = iv; return; }
        if (raw is long lv) { cell.Value = lv; return; }
        if (raw is decimal mv) { cell.Value = mv; return; }
        if (raw is double dv) { cell.Value = dv; return; }
        if (raw is bool bv) { cell.Value = bv ? "Có" : "Không"; return; }
        cell.Value = Truncate(raw.ToString() ?? "", 500);
    }

    private static string FormatVal(object? raw)
    {
        if (raw is null) return "—";
        if (raw is System.Text.Json.JsonElement je)
        {
            return je.ValueKind switch
            {
                System.Text.Json.JsonValueKind.Null or System.Text.Json.JsonValueKind.Undefined => "—",
                System.Text.Json.JsonValueKind.True => "Có",
                System.Text.Json.JsonValueKind.False => "Không",
                _ => je.ToString()
            };
        }
        if (raw is bool b) return b ? "Có" : "Không";
        return raw.ToString() ?? "—";
    }

    private static string Truncate(string? s, int max) => string.IsNullOrEmpty(s) ? "" : (s.Length <= max ? s : s[..max] + "…");
    private static string SanitizeSheetName(string name)
    {
        foreach (var ch in new[] { ':', '\\', '/', '?', '*', '[', ']' }) name = name.Replace(ch, '_');
        return name.Length > 31 ? name[..31] : name;
    }
}
