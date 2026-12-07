using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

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

public sealed class LoyaltyExportService(AppDbContext db) : ILoyaltyExportService
{
    private static readonly string PdfFont = OperatingSystem.IsLinux() ? "DejaVu Sans" : "Arial";
    private static readonly XLColor TealBg = XLColor.FromHtml("#0F766E");
    private static readonly XLColor ZebraBg = XLColor.FromHtml("#F8FAFC");
    private static readonly XLColor BorderClr = XLColor.FromHtml("#CBD5E1");

    static LoyaltyExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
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

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(22);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8.5f).FontColor(Color.FromHex("#0F172A")));

                page.Header().Element(c => BuildPdfHeader(c, "BÁO CÁO CHƯƠNG TRÌNH HỘI VIÊN & ĐIỂM THƯỞNG", "MiniLoyalty · Tổng hợp hội viên, hạng thẻ I/N/S/G/P, số dư điểm & giao dịch"));

                page.Content().PaddingTop(10).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Row(row =>
                    {
                        row.Spacing(8);
                        KpiBox(row.RelativeItem(), "Tổng hội viên", $"{totalMembers:N0} ({approvedMembers:N0} duyệt)", "#0F766E");
                        KpiBox(row.RelativeItem(), "Điểm khả dụng", totalPointAvail.ToString("N0", CultureInfo.InvariantCulture), "#B45309");
                        KpiBox(row.RelativeItem(), "Điểm xét hạng", totalPointRank.ToString("N0", CultureInfo.InvariantCulture), "#0284C7");
                        KpiBox(row.RelativeItem(), "Voucher hội viên", vouchersCount.ToString("N0", CultureInfo.InvariantCulture), "#059669");
                        KpiBox(row.RelativeItem(), "Giao dịch gần đây", crdTx.Count.ToString("N0", CultureInfo.InvariantCulture), "#475569");
                    });

                    if (byRank.Count > 0)
                    {
                        col.Item().Background(Color.FromHex("#F8FAFC")).Border(0.5f).BorderColor(Color.FromHex("#CBD5E1")).Padding(8).Text(t =>
                        {
                            t.Span("Phân bổ hạng thẻ: ").Bold().FontColor(Color.FromHex("#0F766E"));
                            t.Span(string.Join("   |   ", byRank.Select(x => $"Hạng {x.Rank}: {x.Count} HV ({x.Points:N0} điểm)")));
                        });
                    }

                    col.Item().Text("1. Danh sách Hội viên tiêu biểu").Bold().FontSize(10).FontColor(Color.FromHex("#0F766E"));

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(80);
                            cols.RelativeColumn(1.6f);
                            cols.ConstantColumn(82);
                            cols.ConstantColumn(75);
                            cols.ConstantColumn(55);
                            cols.ConstantColumn(75);
                            cols.ConstantColumn(75);
                            cols.ConstantColumn(68);
                        });

                        table.Header(h =>
                        {
                            foreach (var hdr in new[] { "Mã HV", "Họ tên hội viên", "SĐT", "Biển số xe", "Hạng", "Điểm KD", "Điểm XH", "Trạng thái" })
                            {
                                h.Cell().Background(Color.FromHex("#0F766E")).Padding(5)
                                    .Text(hdr).FontColor(Colors.White).Bold().FontSize(8);
                            }
                        });

                        var topMem = crdMembers.Take(60).ToList();
                        if (topMem.Count == 0)
                        {
                            table.Cell().ColumnSpan(8).Padding(10).AlignCenter().Text("Chưa có dữ liệu hội viên Crd_Member.").Italic().FontColor(Color.FromHex("#64748B"));
                        }

                        for (var i = 0; i < topMem.Count; i++)
                        {
                            var m = topMem[i];
                            var bg = i % 2 == 1 ? Color.FromHex("#F8FAFC") : Colors.White;
                            foreach (var val in new[]
                            {
                                m.MemberNo,
                                m.MemberName,
                                m.PhoneNo,
                                m.CarNo,
                                m.CardTypeUse,
                                (m.PointAvail ?? 0).ToString("N0", CultureInfo.InvariantCulture),
                                (m.PointCardRank ?? 0).ToString("N0", CultureInfo.InvariantCulture),
                                m.MemberStatus ?? m.RegisStatus ?? "—"
                            })
                            {
                                table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Color.FromHex("#E2E8F0")).Padding(4).Text(val).FontSize(8);
                            }
                        }
                    });

                    col.Item().Text("2. Sổ cái Giao dịch Điểm gần nhất").Bold().FontSize(10).FontColor(Color.FromHex("#0F766E"));

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(110);
                            cols.ConstantColumn(75);
                            cols.ConstantColumn(85);
                            cols.ConstantColumn(75);
                            cols.ConstantColumn(70);
                            cols.RelativeColumn(1.6f);
                            cols.ConstantColumn(90);
                        });

                        table.Header(h =>
                        {
                            foreach (var hdr in new[] { "Mã GD", "Mã HV", "Loại GD", "Số tiền", "Điểm", "Diễn giải", "Thời gian" })
                            {
                                h.Cell().Background(Color.FromHex("#0F766E")).Padding(5)
                                    .Text(hdr).FontColor(Colors.White).Bold().FontSize(8);
                            }
                        });

                        for (var i = 0; i < Math.Min(50, crdTx.Count); i++)
                        {
                            var t = crdTx[i];
                            var bg = i % 2 == 1 ? Color.FromHex("#F8FAFC") : Colors.White;
                            foreach (var val in new[]
                            {
                                t.RefNo,
                                t.MemberNo,
                                t.DealPointType,
                                (t.AmountChTotal ?? 0).ToString("N0", CultureInfo.InvariantCulture),
                                (t.PointChTotal ?? 0).ToString("+#,##0;-#,##0;0", CultureInfo.InvariantCulture),
                                Truncate(t.FunctionRemark, 70),
                                t.CreateDTimeUTC
                            })
                            {
                                table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Color.FromHex("#E2E8F0")).Padding(4).Text(val).FontSize(8);
                            }
                        }
                    });
                });

                page.Footer().Element(BuildPdfFooter);
            });
        });

        return doc.GeneratePdf();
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

    private byte[] RenderCrdMemberCardPdf(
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

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(9).FontColor(Color.FromHex("#0F172A")));

                page.Header().Element(c => BuildPdfHeader(c, "PHIẾU SAO KÊ ĐIỂM & HẠNG HỘI VIÊN", $"Mã hội viên: {m.MemberNo} · Kỳ thẻ: {card?.CardNo ?? "—"} · Hạng sử dụng: {rankUse}"));

                page.Content().PaddingTop(12).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Border(0.75f).BorderColor(Color.FromHex("#CBD5E1")).Background(Color.FromHex("#F8FAFC")).Padding(10).Column(info =>
                    {
                        info.Spacing(4);
                        info.Item().Text(t => { t.Span("Họ và tên: ").Bold(); t.Span(m.MemberName); t.Span("   |   SĐT: ").Bold(); t.Span(m.PhoneNo); });
                        info.Item().Text(t => { t.Span("Biển số xe: ").Bold(); t.Span(string.IsNullOrWhiteSpace(m.CarNo) ? "—" : m.CarNo); t.Span("   |   VIN: ").Bold(); t.Span(string.IsNullOrWhiteSpace(m.VIN) ? "—" : m.VIN); t.Span("   |   Mẫu xe: ").Bold(); t.Span(m.ModelName ?? m.ModelCode); });
                        info.Item().Text(t => { t.Span("Đại lý phát hành: ").Bold(); t.Span(m.DLCodeRegis); t.Span("   |   Trạng thái: ").Bold(); t.Span($"{m.MemberStatus ?? "—"} / {m.RegisStatus ?? "—"}"); });
                        info.Item().Text(t => { t.Span("Hạng sử dụng / Thực: ").Bold(); t.Span($"{rankUse} / {rankInit}"); t.Span("   |   Hiệu lực kỳ thẻ: ").Bold(); t.Span($"{card?.EffDateStart ?? m.EffDateStart ?? "—"} → {card?.EffDateEnd ?? m.EffDateEnd ?? "—"}"); });
                    });

                    col.Item().Row(row =>
                    {
                        row.Spacing(8);
                        KpiBox(row.RelativeItem(), "Điểm khả dụng", ptAvail.ToString("N0", CultureInfo.InvariantCulture), "#0F766E");
                        KpiBox(row.RelativeItem(), "Điểm xét hạng", ptRank.ToString("N0", CultureInfo.InvariantCulture), "#B45309");
                        KpiBox(row.RelativeItem(), "Lượt dịch vụ kỳ", visits.ToString("N0", CultureInfo.InvariantCulture), "#0284C7");
                        KpiBox(row.RelativeItem(), "Voucher sở hữu", vouchers.Count.ToString("N0", CultureInfo.InvariantCulture), "#059669");
                    });

                    col.Item().Text($"1. Sao kê Giao dịch Điểm gần nhất ({txs.Count} giao dịch)").Bold().FontSize(10).FontColor(Color.FromHex("#0F766E"));

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(100);
                            cols.ConstantColumn(80);
                            cols.ConstantColumn(60);
                            cols.ConstantColumn(70);
                            cols.ConstantColumn(60);
                            cols.RelativeColumn(1.5f);
                        });

                        table.Header(h =>
                        {
                            foreach (var hdr in new[] { "Mã tham chiếu", "Loại GD", "Đại lý", "Số tiền", "Điểm", "Diễn giải" })
                            {
                                h.Cell().Background(Color.FromHex("#0F766E")).Padding(5)
                                    .Text(hdr).FontColor(Colors.White).Bold().FontSize(8);
                            }
                        });

                        if (txs.Count == 0)
                        {
                            table.Cell().ColumnSpan(6).Padding(10).AlignCenter().Text("Chưa có giao dịch điểm phát sinh.").Italic().FontColor(Color.FromHex("#64748B"));
                        }

                        for (var i = 0; i < txs.Count; i++)
                        {
                            var t = txs[i];
                            var bg = i % 2 == 1 ? Color.FromHex("#F8FAFC") : Colors.White;
                            foreach (var val in new[]
                            {
                                t.RefNo,
                                t.DealPointType,
                                t.DLCode,
                                (t.AmountChTotal ?? 0).ToString("N0", CultureInfo.InvariantCulture),
                                (t.PointChTotal ?? 0).ToString("+#,##0;-#,##0;0", CultureInfo.InvariantCulture),
                                Truncate(t.FunctionRemark, 80)
                            })
                            {
                                table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Color.FromHex("#E2E8F0")).Padding(4).Text(val).FontSize(8);
                            }
                        }
                    });

                    if (vouchers.Count > 0)
                    {
                        col.Item().Text($"2. Voucher đang nắm giữ ({vouchers.Count})").Bold().FontSize(10).FontColor(Color.FromHex("#0F766E"));
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(1.2f);
                                cols.ConstantColumn(80);
                                cols.ConstantColumn(80);
                                cols.ConstantColumn(90);
                                cols.ConstantColumn(75);
                            });
                            table.Header(h =>
                            {
                                foreach (var hdr in new[] { "Mã Voucher", "Tổng điểm", "Còn lại", "Hạn sử dụng", "Trạng thái" })
                                {
                                    h.Cell().Background(Color.FromHex("#0F766E")).Padding(5)
                                        .Text(hdr).FontColor(Colors.White).Bold().FontSize(8);
                                }
                            });
                            foreach (var v in vouchers)
                            {
                                foreach (var val in new[]
                                {
                                    v.VoucherNo,
                                    (v.PointVCTotal ?? 0).ToString("N0", CultureInfo.InvariantCulture),
                                    (v.PointVCRemain ?? 0).ToString("N0", CultureInfo.InvariantCulture),
                                    v.PointExpireDate ?? "—",
                                    v.FlagActive == "1" ? "Hiệu lực" : "Hết hiệu lực"
                                })
                                {
                                    table.Cell().BorderBottom(0.5f).BorderColor(Color.FromHex("#E2E8F0")).Padding(4).Text(val).FontSize(8);
                                }
                            }
                        });
                    }
                });

                page.Footer().Element(BuildPdfFooter);
            });
        });

        return doc.GeneratePdf();
    }

    private byte[] RenderQuickMemberCardPdf(Member m)
    {
        var txs = m.Transactions.OrderByDescending(t => t.Id).Take(35).ToList();
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(9).FontColor(Color.FromHex("#0F172A")));

                page.Header().Element(c => BuildPdfHeader(c, "PHIẾU SAO KÊ ĐIỂM & HẠNG HỘI VIÊN", $"Mã hội viên: {m.Code} · Hạng: {m.RankTier?.Name ?? "Thành viên"}"));

                page.Content().PaddingTop(12).Column(col =>
                {
                    col.Spacing(10);
                    col.Item().Border(0.75f).BorderColor(Color.FromHex("#CBD5E1")).Background(Color.FromHex("#F8FAFC")).Padding(10).Column(info =>
                    {
                        info.Spacing(4);
                        info.Item().Text(t => { t.Span("Họ và tên: ").Bold(); t.Span(m.Name); t.Span("   |   SĐT: ").Bold(); t.Span(m.Phone ?? "—"); });
                        info.Item().Text(t => { t.Span("Email: ").Bold(); t.Span(m.Email ?? "—"); t.Span("   |   Ngày tham gia: ").Bold(); t.Span(m.JoinedAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)); });
                    });

                    col.Item().Row(row =>
                    {
                        row.Spacing(8);
                        KpiBox(row.RelativeItem(), "Hạng hiện tại", m.RankTier?.Name ?? "Thành viên", "#0F766E");
                        KpiBox(row.RelativeItem(), "Chiết khấu", $"{m.RankTier?.DiscountPercent ?? 0m:N1}%", "#0284C7");
                        KpiBox(row.RelativeItem(), "Điểm khả dụng", m.Points.ToString("N0", CultureInfo.InvariantCulture), "#B45309");
                        KpiBox(row.RelativeItem(), "Điểm trọn đời", m.LifetimePoints.ToString("N0", CultureInfo.InvariantCulture), "#059669");
                    });

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(80);
                            cols.ConstantColumn(65);
                            cols.ConstantColumn(75);
                            cols.ConstantColumn(85);
                            cols.RelativeColumn(1.6f);
                        });
                        table.Header(h =>
                        {
                            foreach (var hdr in new[] { "Loại GD", "Điểm", "Số dư sau", "Tham chiếu", "Ghi chú" })
                                h.Cell().Background(Color.FromHex("#0F766E")).Padding(5).Text(hdr).FontColor(Colors.White).Bold().FontSize(8);
                        });
                        for (var i = 0; i < txs.Count; i++)
                        {
                            var t = txs[i];
                            var bg = i % 2 == 1 ? Color.FromHex("#F8FAFC") : Colors.White;
                            foreach (var val in new[] { t.Type.ToString(), t.Points.ToString("+#,##0;-#,##0;0"), t.BalanceAfter.ToString("N0"), t.RefNo ?? "—", t.Note ?? "—" })
                                table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Color.FromHex("#E2E8F0")).Padding(4).Text(val).FontSize(8);
                        }
                    });
                });

                page.Footer().Element(BuildPdfFooter);
            });
        });
        return doc.GeneratePdf();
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

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                page.Margin(22);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8.5f).FontColor(Color.FromHex("#0F172A")));

                page.Header().Element(c => BuildPdfHeader(c, title, subtitle));

                page.Content().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(def =>
                    {
                        foreach (var col in cols) def.RelativeColumn(Math.Clamp(col.Width, 8, 50));
                    });

                    table.Header(h =>
                    {
                        foreach (var col in cols)
                        {
                            var txt = h.Cell().Background(Color.FromHex("#0F766E")).Padding(5).Text(col.Header).FontColor(Colors.White).Bold().FontSize(8);
                            if (string.Equals(col.Align, "right", StringComparison.OrdinalIgnoreCase)) txt.AlignRight();
                        }
                    });

                    if (rows.Count == 0)
                    {
                        table.Cell().ColumnSpan((uint)Math.Max(1, cols.Count)).Padding(14).AlignCenter()
                            .Text("Không có dữ liệu để xuất.").Italic().FontColor(Color.FromHex("#64748B"));
                    }

                    for (var i = 0; i < rows.Count; i++)
                    {
                        var bg = i % 2 == 1 ? Color.FromHex("#F8FAFC") : Colors.White;
                        for (var c = 0; c < cols.Count; c++)
                        {
                            var val = FormatVal(GetCellValue(rows[i], cols[c].Key));
                            var txt = table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Color.FromHex("#E2E8F0")).Padding(4).Text(Truncate(val, 140)).FontSize(8);
                            if (string.Equals(cols[c].Align, "right", StringComparison.OrdinalIgnoreCase)) txt.AlignRight();
                        }
                    }
                });

                page.Footer().Element(BuildPdfFooter);
            });
        });

        return doc.GeneratePdf();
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

    private static void BuildPdfHeader(IContainer container, string title, string subtitle)
    {
        container.Background(Color.FromHex("#0F766E")).Padding(10).Row(r =>
        {
            r.RelativeItem().Column(left =>
            {
                left.Item().Text(title).FontColor(Colors.White).Bold().FontSize(13);
                left.Item().PaddingTop(2).Text(subtitle).FontColor(Color.FromHex("#CCFBF1")).FontSize(8.5f);
            });
            r.ConstantItem(165).AlignRight().AlignMiddle().Column(right =>
            {
                right.Item().AlignRight().Text("Hyundai Membership Loyalty").FontColor(Colors.White).Bold().FontSize(9);
                right.Item().AlignRight().Text($"Xuất lúc: {DateTime.Now:dd/MM/yyyy HH:mm}").FontColor(Color.FromHex("#CCFBF1")).FontSize(7.5f);
            });
        });
    }

    private static void BuildPdfFooter(IContainer container)
    {
        container.PaddingTop(6).BorderTop(0.5f).BorderColor(Color.FromHex("#CBD5E1")).Row(row =>
        {
            row.RelativeItem().Text($"MiniLoyalty · Báo cáo Hội viên & Điểm thưởng ({DateTime.Now:dd/MM/yyyy HH:mm:ss})").FontSize(7.5f).FontColor(Color.FromHex("#64748B"));
            row.ConstantItem(90).AlignRight().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(7.5f).FontColor(Color.FromHex("#64748B")));
                t.Span("Trang ");
                t.CurrentPageNumber();
                t.Span(" / ");
                t.TotalPages();
            });
        });
    }

    private static void KpiBox(IContainer container, string label, string value, string accentHex)
    {
        container.Border(0.75f).BorderColor(Color.FromHex("#CBD5E1")).Background(Color.FromHex("#FFFFFF")).Padding(7).Column(c =>
        {
            c.Item().Text(label).FontSize(7.5f).FontColor(Color.FromHex("#64748B"));
            c.Item().PaddingTop(2).Text(value).FontSize(12).Bold().FontColor(Color.FromHex(accentHex));
        });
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
