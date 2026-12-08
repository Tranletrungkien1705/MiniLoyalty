using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Fonts;
using PdfSharpCore.Pdf;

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

public sealed class LoyaltyExportService(AppDbContext db) : ILoyaltyExportService
{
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
            if (GlobalFontSettings.FontResolver is not UnicodePdfFontResolver)
            {
                GlobalFontSettings.FontResolver = new UnicodePdfFontResolver();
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

        using var ctx = new PdfBuilder(landscape, title, subtitle);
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

        public PdfBuilder(bool landscape, string title, string subtitle)
        {
            _landscape = landscape;
            _title = title;
            _subtitle = subtitle;
            NewPage();
        }

        private void NewPage()
        {
            var page = _doc.AddPage();
            page.Size = PageSize.A4;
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

            g.DrawString("Hyundai Membership Loyalty", _fBrand, XBrushes.White,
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
            var colWidths = cols.Select(c => _contentW * (Math.Max(0.5, c.Weight) / totalWeight)).ToArray();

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

    private static object? GetCellValue(Dictionary<string, object?> row, string key)
    {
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
