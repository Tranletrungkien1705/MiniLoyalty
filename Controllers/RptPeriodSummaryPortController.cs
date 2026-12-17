using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Rpt_PeriodSummaryController.cs — Rpt_PeriodSummary, Rpt_PeriodSummaryDtl,
/// Rpt_PeriodSummaryDtl_01, Rpt_PeriodSummary_Transaction, Rpt_PeriodSummary_TransactionExceptionally,
/// RptPE_CrdTransationDeCreaseInstPeriodDtl (đủ 14 actions báo cáo đối soát &amp; xuất CSV/PDF).
/// </summary>
[Authorize]
public class RptPeriodSummaryController(AppDbContext db) : ControllerBase
{

    private static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
    private static string Fmt(double? v) => (v ?? 0).ToString("0.##");

    private static string? NormFrom(string? d)
    {
        if (string.IsNullOrWhiteSpace(d)) return null;
        var s = d.Trim();
        return s.Length == 10 ? s + " 00:00:00" : s;
    }

    private static string? NormTo(string? d)
    {
        if (string.IsNullOrWhiteSpace(d)) return null;
        var s = d.Trim();
        return s.Length == 10 ? s + " 23:59:59" : s;
    }

    private static string? DateOnlyPrefix(string? d)
    {
        if (string.IsNullOrWhiteSpace(d)) return null;
        var s = d.Trim();
        return s.Length >= 10 ? s[..10] : s;
    }

    private IQueryable<RptPeriodSummaryEntity> QuerySummary(string? dlcpCode, string? periodMonth)
    {
        var q = db.RptPeriodSummaries.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            q = q.Where(x => x.DLCPCode == dl);
        }
        if (!string.IsNullOrWhiteSpace(periodMonth))
        {
            var pm = periodMonth.Trim();
            q = q.Where(x => x.PeriodMonth == pm);
        }
        return q;
    }

    private IQueryable<RptPeriodSummaryDtlEntity> QueryDtl(string? dlcpCode, string? periodMonth)
    {
        var q = db.RptPeriodSummaryDtls.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            q = q.Where(x => x.DLCPCode == dl);
        }
        if (!string.IsNullOrWhiteSpace(periodMonth))
        {
            var pm = periodMonth.Trim();
            q = q.Where(x => x.PeriodMonth == pm);
        }
        return q;
    }

    private IQueryable<RptPeriodSummaryDtl01Entity> QueryDtl01(string? dlcpCode, string? periodMonth)
    {
        var q = db.RptPeriodSummaryDtl01s.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            q = q.Where(x => x.DLCPCode == dl);
        }
        if (!string.IsNullOrWhiteSpace(periodMonth))
        {
            var pm = periodMonth.Trim();
            q = q.Where(x => x.PeriodMonth == pm);
        }
        return q;
    }

    private IQueryable<RptPeriodSummaryTransactionEntity> QueryTransaction(string? dlcpCode, string? periodMonth, string? dealPointType = null, string? dlCodeExceptionally = null)
    {
        var q = db.RptPeriodSummaryTransactions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            q = q.Where(x => x.DLCode == dl);
        }
        if (!string.IsNullOrWhiteSpace(periodMonth))
        {
            var pm = periodMonth.Trim();
            q = q.Where(x => x.PeriodMonth == pm);
        }
        if (!string.IsNullOrWhiteSpace(dlCodeExceptionally))
        {
            var dle = dlCodeExceptionally.Trim();
            q = q.Where(x => x.DLCodeExceptionally == dle);
        }
        if (!string.IsNullOrWhiteSpace(dealPointType))
        {
            var types = dealPointType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (types.Length > 0)
                q = q.Where(x => types.Contains(x.DealPointType));
        }
        return q;
    }

    private IQueryable<RptPeriodSummaryTransactionExceptionallyEntity> QueryTransactionExceptionally(string? periodMonth, string? dlCodeExceptionally, string? dealPointType = null)
    {
        var q = db.RptPeriodSummaryTransactionExceptionallys.AsNoTracking()
            .Where(x => x.DLCode != x.DLCodeExceptionally);
        if (!string.IsNullOrWhiteSpace(periodMonth))
        {
            var pm = periodMonth.Trim();
            q = q.Where(x => x.PeriodMonth == pm);
        }
        if (!string.IsNullOrWhiteSpace(dlCodeExceptionally))
        {
            var dle = dlCodeExceptionally.Trim();
            q = q.Where(x => x.DLCodeExceptionally == dle);
        }
        if (!string.IsNullOrWhiteSpace(dealPointType))
        {
            var types = dealPointType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (types.Length > 0)
                q = q.Where(x => types.Contains(x.DealPointType));
        }
        return q;
    }

    // =========================================================================
    // 1. Search (Rpt_PeriodSummaryController.cs:35)
    // =========================================================================
    [HttpGet("/api/rpt-period-summary/search"), HttpPost("/api/rpt-period-summary/search"),
     HttpGet("/Rpt_PeriodSummary/Search"), HttpPost("/Rpt_PeriodSummary/Search")]
    public async Task<IActionResult> Search([FromQuery] string? DLCPCode = null, [FromQuery] string? PeriodMonth = null)
    {
        var listSummary = await QuerySummary(DLCPCode, PeriodMonth)
            .OrderByDescending(x => x.PeriodMonth).ThenBy(x => x.DLCPCode).AsNoTracking().ToListAsync();
        var listDtl = await QueryDtl(DLCPCode, PeriodMonth)
            .OrderByDescending(x => x.PeriodMonthDay).ThenBy(x => x.DLCPCode).ToListAsync();
        var listTx = await QueryTransaction(DLCPCode, PeriodMonth)
            .OrderByDescending(x => x.AutoID).ToListAsync();
        var listExc = await QueryTransactionExceptionally(PeriodMonth, DLCPCode)
            .OrderByDescending(x => x.AutoID).AsNoTracking().ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Rpt_PeriodSummaryController.cs::Search — Rpt_PeriodSummary",
            Data = new
            {
                Lst_Rpt_PeriodSummary = listSummary,
                Lst_Rpt_PeriodSummaryDtl = listDtl,
                Lst_Rpt_PeriodSummary_Transaction = listTx,
                Lst_Rpt_PeriodSummary_TransactionExceptionally = listExc
            }
        });
    }

    // =========================================================================
    // 2. SearchDetail (Rpt_PeriodSummaryController.cs:136)
    // =========================================================================
    [HttpGet("/api/rpt-period-summary/detail"), HttpPost("/api/rpt-period-summary/detail"),
     HttpGet("/Rpt_PeriodSummary/SearchDetail"), HttpPost("/Rpt_PeriodSummary/SearchDetail")]
    public async Task<IActionResult> SearchDetail([FromQuery] string? DLCPCode = null, [FromQuery] string? PeriodMonth = null)
    {
        var list = await QueryDtl(DLCPCode, PeriodMonth)
            .OrderByDescending(x => x.PeriodMonthDay).ThenBy(x => x.DLCPCode).AsNoTracking().ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Rpt_PeriodSummaryController.cs::SearchDetail — Rpt_PeriodSummaryDtl",
            Data = new { Lst_Rpt_PeriodSummaryDtl = list }
        });
    }

    // =========================================================================
    // 3. SearchDetail01 (Rpt_PeriodSummaryController.cs:212)
    // =========================================================================
    [HttpGet("/api/rpt-period-summary/detail-01"), HttpPost("/api/rpt-period-summary/detail-01"),
     HttpGet("/Rpt_PeriodSummary/SearchDetail01"), HttpPost("/Rpt_PeriodSummary/SearchDetail01")]
    public async Task<IActionResult> SearchDetail01([FromQuery] string? DLCPCode = null, [FromQuery] string? PeriodMonth = null)
    {
        var list = await QueryDtl01(DLCPCode, PeriodMonth)
            .OrderByDescending(x => x.PeriodMonthDay).ThenBy(x => x.DLCPCode).AsNoTracking().ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Rpt_PeriodSummaryController.cs::SearchDetail01 — Rpt_PeriodSummaryDtl_01",
            Data = new { Lst_Rpt_PeriodSummaryDtl_01 = list }
        });
    }

    // =========================================================================
    // 4. SearchTransaction (Rpt_PeriodSummaryController.cs:288)
    // =========================================================================
    [HttpGet("/api/rpt-period-summary/transaction"), HttpPost("/api/rpt-period-summary/transaction"),
     HttpGet("/Rpt_PeriodSummary/SearchTransaction"), HttpPost("/Rpt_PeriodSummary/SearchTransaction")]
    public async Task<IActionResult> SearchTransaction([FromQuery] string? DLCPCode = null, [FromQuery] string? PeriodMonth = null)
    {
        var list = await QueryTransaction(DLCPCode, PeriodMonth)
            .OrderByDescending(x => x.AutoID).AsNoTracking().ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Rpt_PeriodSummaryController.cs::SearchTransaction — Rpt_PeriodSummary_Transaction",
            Data = new { Lst_Rpt_PeriodSummary_Transaction = list }
        });
    }

    // =========================================================================
    // 5. SearchTransactionExceptionally (Rpt_PeriodSummaryController.cs:365)
    // =========================================================================
    [HttpGet("/api/rpt-period-summary/transaction-exceptionally"), HttpPost("/api/rpt-period-summary/transaction-exceptionally"),
     HttpGet("/Rpt_PeriodSummary/SearchTransactionExceptionally"), HttpPost("/Rpt_PeriodSummary/SearchTransactionExceptionally")]
    public async Task<IActionResult> SearchTransactionExceptionally([FromQuery] string? PeriodMonth = null, [FromQuery] string? DLCodeExceptionally = null)
    {
        var list = await QueryTransactionExceptionally(
                PeriodMonth,
                DLCodeExceptionally,
                "INTRODUCTION,CONSUMPTION,BIRTHDAY,SALES,POINTUSE")
            .OrderByDescending(x => x.AutoID).AsNoTracking().ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Rpt_PeriodSummaryController.cs::SearchTransactionExceptionally — Rpt_PeriodSummary_TransactionExceptionally",
            Data = new { Lst_Rpt_PeriodSummary_TransactionExceptionally = list }
        });
    }

    // =========================================================================
    // 6. SearchTransactionDetail (Rpt_PeriodSummaryController.cs:445)
    // =========================================================================
    private async Task<List<RptTxDetailDto>> LoadTransactionDetailsAsync(string? dlCode, string? dealPointType, string? fromDTime, string? toDTime)
    {
        var q = db.CrdCardTransactions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dlCode))
        {
            var dl = dlCode.Trim();
            q = q.Where(x => x.DLCode == dl);
        }
        if (!string.IsNullOrWhiteSpace(dealPointType))
        {
            var types = dealPointType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (types.Length > 0)
                q = q.Where(x => types.Contains(x.DealPointType));
        }
        var dtFrom = NormFrom(fromDTime);
        if (!string.IsNullOrWhiteSpace(dtFrom))
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, dtFrom) >= 0);
        var dtTo = NormTo(toDTime);
        if (!string.IsNullOrWhiteSpace(dtTo))
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, dtTo) <= 0);

        var rows = await q.OrderByDescending(x => x.AutoId).AsNoTracking().ToListAsync();
        if (rows.Count == 0) return [];

        var memberNos = rows.Select(r => r.MemberNo).Distinct().ToList();
        var members = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);

        return rows.Select(t =>
        {
            members.TryGetValue(t.MemberNo, out var cm);
            // Port 1:1 line 505-508: PointIncrease ánh xạ AmountChTotal = PointChRankTotal
            var amtTotal = string.Equals(t.DealPointType, LoyaltyConst.DealPointType.PointIncrease, StringComparison.OrdinalIgnoreCase)
                ? (t.PointChRankTotal ?? t.AmountChTotal)
                : t.AmountChTotal;
            var amtInit = t.AmountChTotalInit ?? t.PointChTotalInit ?? 0;
            return new RptTxDetailDto
            {
                AutoID = t.AutoId,
                DLCode = t.DLCode,
                RefNo = t.RefNo,
                MemberNo = t.MemberNo,
                MemberName = cm?.MemberName ?? "",
                CardTypeUse = t.CardTypeUse,
                CardTypeInit = t.CardTypeInit,
                DealPointType = t.DealPointType,
                DLCodeExceptionally = cm?.DLCodeExceptionally ?? "",
                PointChTotal = t.PointChTotal,
                AmountChTotal = amtTotal,
                AmountChTotalInit = amtInit,
                AmountChTotalDiffer = (amtTotal ?? 0) - amtInit,
                PointExpiryDTime = t.PointExpiryDTime,
                CreateDTimeUTC = t.CreateDTimeUTC,
                CardNo = t.CardNo,
                CarNo = cm?.CarNo ?? "",
                DiscountRate = 0.0,
                DiscountAmount = 0.0,
                DiscountRevenue = 0.0
            };
        }).ToList();
    }

    [HttpGet("/api/rpt-period-summary/transaction-detail"), HttpPost("/api/rpt-period-summary/transaction-detail"),
     HttpGet("/Rpt_PeriodSummary/SearchTransactionDetail"), HttpPost("/Rpt_PeriodSummary/SearchTransactionDetail")]
    public async Task<IActionResult> SearchTransactionDetail(
        [FromQuery] string? PeriodMonth = null,
        [FromQuery] string? DLCode = null,
        [FromQuery] string? DealPointType = null,
        [FromQuery] string? CreateDTimeUTCFrom = null,
        [FromQuery] string? CreateDTimeUTCTo = null)
    {
        var list = await LoadTransactionDetailsAsync(DLCode, DealPointType, CreateDTimeUTCFrom, CreateDTimeUTCTo);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Rpt_PeriodSummaryController.cs::SearchTransactionDetail — Crd_CardTransaction",
            Data = new { Lst_Crd_CardTransaction = list }
        });
    }

    // =========================================================================
    // 7. SearchRptPECrdTransationDeCreaseInstPeriodDtl (Rpt_PeriodSummaryController.cs:532)
    // =========================================================================
    [HttpGet("/api/rpt-period-summary/decrease-inst"), HttpPost("/api/rpt-period-summary/decrease-inst"),
     HttpGet("/Rpt_PeriodSummary/SearchRptPECrdTransationDeCreaseInstPeriodDtl"), HttpPost("/Rpt_PeriodSummary/SearchRptPECrdTransationDeCreaseInstPeriodDtl")]
    public async Task<IActionResult> SearchRptPECrdTransationDeCreaseInstPeriodDtl(
        [FromQuery] string? DLCPCode = null,
        [FromQuery] string? PeriodMonth = null,
        [FromQuery] string? CreateDTimeUTCFrom = null,
        [FromQuery] string? CreateDTimeUTCTo = null)
    {
        var q = db.RptPeCrdTransationDeCreaseInstPeriodDtls.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(DLCPCode))
        {
            var dl = DLCPCode.Trim();
            q = q.Where(x => x.DLCodeTranDC == dl);
        }
        if (!string.IsNullOrWhiteSpace(PeriodMonth))
        {
            var pm = PeriodMonth.Trim();
            q = q.Where(x => x.PeriodMonth == pm);
        }
        var dFrom = DateOnlyPrefix(CreateDTimeUTCFrom);
        if (!string.IsNullOrWhiteSpace(dFrom))
            q = q.Where(x => x.CreateDateUTCDC != null && string.Compare(x.CreateDateUTCDC, dFrom) >= 0);
        var dTo = DateOnlyPrefix(CreateDTimeUTCTo);
        if (!string.IsNullOrWhiteSpace(dTo))
            q = q.Where(x => x.CreateDateUTCDC != null && string.Compare(x.CreateDateUTCDC, dTo) <= 0);

        var list = await q.OrderByDescending(x => x.CreateDateUTCDC).ThenBy(x => x.RptPEPDCInstNo).AsNoTracking().ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Rpt_PeriodSummaryController.cs::SearchRptPECrdTransationDeCreaseInstPeriodDtl — RptPE_CrdTransationDeCreaseInstPeriodDtl",
            Data = new { Lst_RptPE_CrdTransationDeCreaseInstPeriodDtl = list }
        });
    }

    // =========================================================================
    // 8-13. Export Excel/CSV actions (Rpt_PeriodSummaryController.cs:794-1515)
    // =========================================================================
    [HttpGet("/api/rpt-period-summary/export"), HttpPost("/api/rpt-period-summary/export"),
     HttpGet("/Rpt_PeriodSummary/ExportExcelRpt"), HttpPost("/Rpt_PeriodSummary/ExportExcelRpt")]
    public async Task<IActionResult> ExportExcelRpt([FromQuery] string? DLCPCode = null, [FromQuery] string? PeriodMonth = null)
    {
        var list = await QuerySummary(DLCPCode, PeriodMonth).OrderByDescending(x => x.PeriodMonth).ThenBy(x => x.DLCPCode).AsNoTracking().ToListAsync();
        if (list.Count == 0) return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_PeriodSummary_NoData, Message = "Không có dữ liệu" });

        var sb = new StringBuilder();
        sb.AppendLine("Đại lý,Số điểm HV tích tại ĐL trong kỳ,Số điểm HV sử dụng tại ĐL trong kỳ,Số điểm ĐL chuyển vào quỹ HV vì đặc cách HV,Số điểm ĐL được nhận từ quỹ HV theo HV đặc cách của ĐL khác,Điểm ĐL chuyển vào quỹ chung tích từ HTV,Tổng số điểm ĐL chuyển vào quỹ chung,Tổng số điểm hết hiệu lực của tháng đối soát,Tổng số điểm hết hiệu lực lũy kế năm tính đến tháng đối soát,Điểm tiêu dùng của hội viên hủy trong tháng đối soát");
        foreach (var r in list)
        {
            sb.AppendLine(string.Join(",",
                Csv(r.DLCPCode), Csv(Fmt(r.ACol)), Csv(Fmt(r.BCol)), Csv(Fmt(r.CCol)),
                Csv(Fmt(r.DCol)), Csv(Fmt(r.ECol)), Csv(Fmt(r.FCol)), Csv(Fmt(r.HCol)),
                Csv(Fmt(r.JCol)), Csv(Fmt(r.KCol))));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Rpt_PeriodSummary_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("/api/rpt-period-summary/export-dtl"), HttpPost("/api/rpt-period-summary/export-dtl"),
     HttpGet("/Rpt_PeriodSummary/ExportExcelRptDtl"), HttpPost("/Rpt_PeriodSummary/ExportExcelRptDtl")]
    public async Task<IActionResult> ExportExcelRptDtl([FromQuery] string? DLCPCode = null, [FromQuery] string? PeriodMonth = null, [FromQuery] string? DLCodeExceptionally = null)
    {
        var dtl = await QueryDtl(DLCPCode, PeriodMonth).OrderByDescending(x => x.PeriodMonthDay).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Ngày giao dịch,Mã đại lý,Số điểm HV tích tại ĐL trong kỳ,Số điểm HV sử dụng tại ĐL trong kỳ,Số điểm ĐL chuyển vào quỹ HV vì đặc cách HV,Số điểm ĐL được nhận từ quỹ HV theo HV đặc cách của ĐL khác,Tổng số điểm ĐL chuyển vào quỹ HV,Tổng số điểm quỹ HV chuyển cho ĐL,Tổng số điểm hết hiệu lực của tháng đối soát,Tổng số điểm hết hiệu lực lũy kế năm tính đến tháng đối soát,Điểm tiêu dùng của hội viên hủy trong tháng đối soát,Số điểm ĐL chuyển vào quỹ HV theo DV ưu đãi do Bán hạng HV từ ĐL khác,Số điểm ĐL nhận được từ quỹ HV theo DV ưu đãi do Bán hạng HV từ ĐL khác");
        foreach (var r in dtl)
        {
            sb.AppendLine(string.Join(",",
                Csv(r.PeriodMonthDay), Csv(r.DLCPCode), Csv(Fmt(r.ACol)), Csv(Fmt(r.BCol)),
                Csv(Fmt(r.CCol)), Csv(Fmt(r.DCol)), Csv(Fmt(r.PCol)), Csv(Fmt(r.QCol)),
                Csv(Fmt(r.HCol)), Csv(Fmt(r.JCol)), Csv(Fmt(r.KCol)), Csv(Fmt(r.K1Col)), Csv(Fmt(r.K2Col))));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Rpt_PeriodSummaryDtl_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("/api/rpt-period-summary/export-dtl-01"), HttpPost("/api/rpt-period-summary/export-dtl-01"),
     HttpGet("/Rpt_PeriodSummary/ExportExcelRptDtl_New20230317"), HttpPost("/Rpt_PeriodSummary/ExportExcelRptDtl_New20230317")]
    public async Task<IActionResult> ExportExcelRptDtl_New20230317([FromQuery] string? DLCPCode = null, [FromQuery] string? PeriodMonth = null, [FromQuery] string? DLCodeExceptionally = null)
    {
        var dtl01 = await QueryDtl01(DLCPCode, PeriodMonth).OrderByDescending(x => x.PeriodMonthDay).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Ngày giao dịch,Mã đại lý,Điểm tích DV tại ĐL,Điểm tích ngoài DV tại ĐL,Tổng điểm tích,Điểm tiêu từ DV tại ĐL,Điểm tiêu ngoài DV tại ĐL,Điểm tiêu từ ĐL khác,Điểm tiêu từ HTV (KMDV),Điểm tiêu từ HTV (KMBH),Điểm tiêu từ HTV (KMMT),Tổng điểm tiêu ĐL,Chuyển quỹ vì đặc cách,Chuyển quỹ vì bán hạng,Chuyển quỹ DV ưu đãi,Nhận từ đặc cách ĐL khác,Nhận từ bán hạng ĐL khác,Nhận DV ưu đãi ĐL khác,Tổng ĐL chuyển vào quỹ HV,Tổng quỹ HV chuyển cho ĐL,Kết quả đối soát,Điểm hết HL tháng,Điểm hết hạn hủy thẻ,Điểm hết HL lũy kế năm");
        foreach (var r in dtl01)
        {
            sb.AppendLine(string.Join(",",
                Csv(r.PeriodMonthDay), Csv(r.DLCPCode), Csv(Fmt(r.ACol)), Csv(Fmt(r.BCol)), Csv(Fmt(r.DCol)),
                Csv(Fmt(r.ECol)), Csv(Fmt(r.FCol)), Csv(Fmt(r.MCol)), Csv(Fmt(r.M1Col)), Csv(Fmt(r.M2Col)),
                Csv(Fmt(r.M3Col)), Csv(Fmt(r.GCol)), Csv(Fmt(r.HCol)), Csv(Fmt(r.H1Col)), Csv(Fmt(r.K1Col)),
                Csv(Fmt(r.ICol)), Csv(Fmt(r.I1Col)), Csv(Fmt(r.K2Col)), Csv(Fmt(r.QCol)), Csv(Fmt(r.RCol)),
                Csv(Fmt(r.SCol)), Csv(Fmt(r.TCol)), Csv(Fmt(r.UCol)), Csv(Fmt(r.WCol))));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Rpt_PeriodSummaryDtl_01_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("/api/rpt-period-summary/export-transaction"), HttpPost("/api/rpt-period-summary/export-transaction"),
     HttpGet("/Rpt_PeriodSummary/ExportExcelTransaction"), HttpPost("/Rpt_PeriodSummary/ExportExcelTransaction")]
    public async Task<IActionResult> ExportExcelTransaction([FromQuery] string? DLCPCode = null, [FromQuery] string? PeriodMonth = null)
    {
        var list = await QueryTransaction(DLCPCode, PeriodMonth).OrderByDescending(x => x.AutoID).AsNoTracking().ToListAsync();
        if (list.Count == 0) return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_PeriodSummary_NoData, Message = "Không có dữ liệu" });

        var sb = new StringBuilder();
        sb.AppendLine("Số giao dịch,Mã Đại lý,Số tham chiếu,Mã hội viên,Họ và tên,Hạng sử dụng,Hạng thực,Loại điểm,Đại lý yêu cầu đặc cách,Số điểm hạng sử dụng,Số điểm hạng thực,Số điểm chênh hạng,Ngày hết hạn sử dụng điểm,Ngày giao dịch");
        foreach (var t in list)
        {
            sb.AppendLine(string.Join(",",
                Csv(t.AutoID.ToString()), Csv(t.DLCode), Csv(t.RefNo), Csv(t.MemberNo), Csv(t.MemberName),
                Csv(t.CardTypeUse), Csv(t.CardTypeInit), Csv(t.DealPointType), Csv(t.DLCodeExceptionally),
                Csv(Fmt(t.AmountChTotal)), Csv(Fmt(t.AmountChTotalInit)), Csv(Fmt(t.AmountChTotalDiffer)),
                Csv(t.PointExpiryDTime), Csv(t.CreateDTimeUTC)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Rpt_PeriodSummary_Transaction_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("/api/rpt-period-summary/export-transaction-detail"), HttpPost("/api/rpt-period-summary/export-transaction-detail"),
     HttpGet("/Rpt_PeriodSummary/ExportExcelTransactionDetail"), HttpPost("/Rpt_PeriodSummary/ExportExcelTransactionDetail")]
    public async Task<IActionResult> ExportExcelTransactionDetail(
        [FromQuery] string? CreateDTimeUTCFrom = null,
        [FromQuery] string? CreateDTimeUTCTo = null,
        [FromQuery] string? DLCode = null,
        [FromQuery] string? DealPointType = null)
    {
        var list = await LoadTransactionDetailsAsync(DLCode, DealPointType, CreateDTimeUTCFrom, CreateDTimeUTCTo);
        if (list.Count == 0) return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_PeriodSummary_NoData, Message = "Không có dữ liệu" });

        var sb = new StringBuilder();
        sb.AppendLine("Số giao dịch,Mã đại lý,Số tham chiếu,Mã hội viên,Họ và tên,Hạng sử dụng,Hạng thực,Loại điểm,Đại lý yêu cầu đặc cách,Số điểm hạng sử dụng,Số điểm hạng thực,Số điểm chênh hạng,Ngày hết hạn sử dụng điểm,Ngày giao dịch,Mã kỳ xét hạng,Biển số,% chiết khấu,Tổng tiền chiết khấu,Doanh thu chiết khấu");
        foreach (var t in list)
        {
            sb.AppendLine(string.Join(",",
                Csv(t.AutoID.ToString()), Csv(t.DLCode), Csv(t.RefNo), Csv(t.MemberNo), Csv(t.MemberName),
                Csv(t.CardTypeUse), Csv(t.CardTypeInit), Csv(t.DealPointType), Csv(t.DLCodeExceptionally),
                Csv(Fmt(t.AmountChTotal)), Csv(Fmt(t.AmountChTotalInit)), Csv(Fmt(t.AmountChTotalDiffer)),
                Csv(t.PointExpiryDTime), Csv(t.CreateDTimeUTC), Csv(t.CardNo), Csv(t.CarNo),
                Csv(Fmt(t.DiscountRate)), Csv(Fmt(t.DiscountAmount)), Csv(Fmt(t.DiscountRevenue))));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_CardTransaction_Detail_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("/api/rpt-period-summary/export-transaction-exceptionally"), HttpPost("/api/rpt-period-summary/export-transaction-exceptionally"),
     HttpGet("/Rpt_PeriodSummary/ExportExcelTransactionExceptionally"), HttpPost("/Rpt_PeriodSummary/ExportExcelTransactionExceptionally")]
    public async Task<IActionResult> ExportExcelTransactionExceptionally([FromQuery] string? PeriodMonth = null, [FromQuery] string? DLCodeExceptionally = null)
    {
        var list = await QueryTransactionExceptionally(PeriodMonth, DLCodeExceptionally).OrderByDescending(x => x.AutoID).AsNoTracking().ToListAsync();
        if (list.Count == 0) return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_PeriodSummary_NoData, Message = "Không có dữ liệu" });

        var sb = new StringBuilder();
        sb.AppendLine("Số giao dịch,Mã Đại lý,Số tham chiếu,Mã hội viên,Họ và tên,Hạng sử dụng,Hạng thực,Loại điểm,Đại lý yêu cầu đặc cách,Số điểm hạng sử dụng,Số điểm hạng thực,Số điểm chênh hạng,Ngày hết hạn sử dụng điểm,Ngày giao dịch");
        foreach (var t in list)
        {
            sb.AppendLine(string.Join(",",
                Csv(t.AutoID.ToString()), Csv(t.DLCode), Csv(t.RefNo), Csv(t.MemberNo), Csv(t.MemberName),
                Csv(t.CardTypeUse), Csv(t.CardTypeInit), Csv(t.DealPointType), Csv(t.DLCodeExceptionally),
                Csv(Fmt(t.AmountChTotal)), Csv(Fmt(t.AmountChTotalInit)), Csv(Fmt(t.AmountChTotalDiffer)),
                Csv(t.PointExpiryDTime), Csv(t.CreateDTimeUTC)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Rpt_PeriodSummary_TransactionExceptionally_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    // =========================================================================
    // 14. PrintPDFRptDtl (Rpt_PeriodSummaryController.cs:1683)
    // =========================================================================
    [HttpGet("/api/rpt-period-summary/print-pdf-dtl"), HttpPost("/api/rpt-period-summary/print-pdf-dtl"),
     HttpGet("/Rpt_PeriodSummary/PrintPDFRptDtl"), HttpPost("/Rpt_PeriodSummary/PrintPDFRptDtl")]
    public async Task<IActionResult> PrintPDFRptDtl([FromQuery] string? DLCPCode = null, [FromQuery] string? PeriodMonth = null)
    {
        var list = await QueryDtl(DLCPCode, PeriodMonth).OrderBy(x => x.PeriodMonthDay).AsNoTracking().ToListAsync();
        if (list.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_PeriodSummaryDtl_Invalid, Message = "invalid_Rpt_PeriodSummaryDtl" });

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Rpt_PeriodSummaryController.cs::PrintPDFRptDtl — Rpt_PeriodSummaryDtl",
            TempPrintType = "BAOCAODOISOATCT",
            Linkpdf = $"/RptPeriodSummary?DLCPCode={Uri.EscapeDataString(DLCPCode ?? "")}&PeriodMonth={Uri.EscapeDataString(PeriodMonth ?? "")}&print=1",
            Data = new { Lst_Rpt_PeriodSummaryDtl = list }
        });
    }
}

public class RptTxDetailDto
{
    public long AutoID { get; set; }
    public string DLCode { get; set; } = "";
    public string RefNo { get; set; } = "";
    public string MemberNo { get; set; } = "";
    public string MemberName { get; set; } = "";
    public string CardTypeUse { get; set; } = "";
    public string CardTypeInit { get; set; } = "";
    public string DealPointType { get; set; } = "";
    public string DLCodeExceptionally { get; set; } = "";
    public double? PointChTotal { get; set; }
    public double? AmountChTotal { get; set; }
    public double? AmountChTotalInit { get; set; }
    public double? AmountChTotalDiffer { get; set; }
    public string? PointExpiryDTime { get; set; }
    public string? CreateDTimeUTC { get; set; }
    public string? CardNo { get; set; }
    public string? CarNo { get; set; }
    public double DiscountRate { get; set; }
    public double DiscountAmount { get; set; }
    public double DiscountRevenue { get; set; }
}
