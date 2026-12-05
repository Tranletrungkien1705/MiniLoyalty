using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 CrdCardTransactionInCreaseController.cs, Crd_CardTransactionInCreaseController.cs &amp; Report.cs:11903-12523
/// — Tra cứu &amp; kết xuất giao dịch tích điểm theo kỳ phân bổ tiêu điểm &amp; hết hạn điểm.
/// </summary>
public class CrdCardTransactionInCreaseController(AppDbContext db) : Controller
{
    [HttpGet("/CrdCardTransactionInCrease")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Giao dịch tích điểm (Crd_CardTransactionInCrease)";
        return View();
    }

    private static string DefaultPeriodMonth() => new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).ToString("yyyy-MM-dd");

    private static bool TryParseDate(string? raw, out DateTime parsed)
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var s = raw.Trim();
        string[] fmts = ["yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM"];
        return DateTime.TryParseExact(s, fmts, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
            || DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed);
    }

    private static string NormalizeDateBound(string? raw, bool endOfDay, out bool valid)
    {
        valid = true;
        if (string.IsNullOrWhiteSpace(raw)) return "";
        if (!TryParseDate(raw, out var dt))
        {
            valid = false;
            return "";
        }
        return raw.Trim().Length <= 10
            ? dt.ToString("yyyy-MM-dd") + (endOfDay ? " 23:59:59" : " 00:00:00")
            : dt.ToString("yyyy-MM-dd HH:mm:ss");
    }

    private async Task<(bool Ok, string? ErrorCode, string? ErrorMessage, List<object> Master, List<object> Detail, string PeriodMonth)> QueryInCreaseAsync(CardTxInCreaseSearchReq req)
    {
        var periodMonth = DefaultPeriodMonth();
        if (!string.IsNullOrWhiteSpace(req.PeriodMonth))
        {
            if (!TryParseDate(req.PeriodMonth, out var pm))
                return (false, LoyaltyErrors.WAS_Crd_CardTransactionInCrease_Get, "PeriodMonth không hợp lệ (yyyy-MM-dd hoặc yyyy-MM).", [], [], periodMonth);
            periodMonth = new DateTime(pm.Year, pm.Month, 1).ToString("yyyy-MM-dd");
        }

        var pmDate = DateTime.ParseExact(periodMonth, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var periodMonthEnd = new DateTime(pmDate.Year, pmDate.Month, DateTime.DaysInMonth(pmDate.Year, pmDate.Month)).ToString("yyyy-MM-dd") + " 23:59:59";
        var periodMonthLimit = periodMonth + " 23:59:59";

        var fromUtc = NormalizeDateBound(req.CreateDTimeUTCFrom, false, out var okFrom);
        if (!okFrom) return (false, LoyaltyErrors.WAS_Crd_CardTransactionInCrease_Get, "CreateDTimeUTCFrom không hợp lệ.", [], [], periodMonth);
        var toUtc = NormalizeDateBound(req.CreateDTimeUTCTo, true, out var okTo);
        if (!okTo) return (false, LoyaltyErrors.WAS_Crd_CardTransactionInCrease_Get, "CreateDTimeUTCTo không hợp lệ.", [], [], periodMonth);

        var q = db.CrdCardTransactions.AsNoTracking()
            .Where(x => (x.AmountChTotal ?? 0) > 0);

        if (!string.IsNullOrWhiteSpace(req.AutoId) && long.TryParse(req.AutoId.Trim(), out var aid))
            q = q.Where(x => x.AutoId == aid);
        if (!string.IsNullOrWhiteSpace(req.MemberNo))
            q = q.Where(x => x.MemberNo == req.MemberNo.Trim());
        if (!string.IsNullOrWhiteSpace(req.DLCode))
            q = q.Where(x => x.DLCode == req.DLCode.Trim());
        if (!string.IsNullOrWhiteSpace(fromUtc))
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, fromUtc) >= 0);
        if (!string.IsNullOrWhiteSpace(toUtc))
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, toUtc) <= 0);

        var txList = await q.OrderByDescending(x => x.CreateDTimeUTC).ThenByDescending(x => x.AutoId).ToListAsync();
        var autoIdStrings = txList.Select(x => x.AutoId.ToString(CultureInfo.InvariantCulture)).ToList();
        var memberNos = txList.Select(x => x.MemberNo).Distinct().ToList();

        var memberRows = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToListAsync();
        var members = memberRows.ToDictionary(m => $"{m.OrgID}|{m.MemberNo}");
        var membersByNo = memberRows
            .GroupBy(m => m.MemberNo)
            .ToDictionary(g => g.Key, g => g.First());

        var dealerRows = await db.MstDealerCps.AsNoTracking().ToListAsync();
        var dealers = dealerRows.ToDictionary(d => $"{d.NetworkID}|{d.DLCPCode}");
        var dealersByCode = dealerRows
            .GroupBy(d => d.DLCPCode)
            .ToDictionary(g => g.Key, g => g.First());

        var allocs = await db.RptPeCrdTransationDeCreaseInsts.AsNoTracking()
            .Where(a => autoIdStrings.Contains(a.RefNoIC)
                && (string.IsNullOrEmpty(a.PeriodMonth) || string.Compare(a.PeriodMonth, periodMonthLimit) <= 0))
            .ToListAsync();

        var hists = await db.RptPeCrdTransationInCreaseHists.AsNoTracking()
            .Where(h => autoIdStrings.Contains(h.RefNo)
                && (string.IsNullOrEmpty(h.PointExpiryDTime) || string.Compare(h.PointExpiryDTime, periodMonthEnd) <= 0))
            .ToListAsync();

        var usedByIc = allocs.GroupBy(a => a.RefNoIC)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.PointDeCrease ?? 0));
        var histByIc = hists.GroupBy(h => h.RefNo)
            .ToDictionary(g => g.Key, g => g.First());

        var dcAutoIds = allocs
            .Select(a => long.TryParse(a.RefNoDC, out var dcId) ? dcId : -1L)
            .Where(id => id > 0)
            .Distinct()
            .ToList();
        var dcTxMap = await db.CrdCardTransactions.AsNoTracking()
            .Where(t => dcAutoIds.Contains(t.AutoId))
            .ToDictionaryAsync(t => t.AutoId.ToString(CultureInfo.InvariantCulture));

        var viewerDlCode = req.ViewerDLCode?.Trim() ?? "";
        var masterRows = new List<object>();

        foreach (var tx in txList)
        {
            var keyId = tx.AutoId.ToString(CultureInfo.InvariantCulture);
            members.TryGetValue($"{tx.OrgID}|{tx.MemberNo}", out var mem);
            if (mem == null) membersByNo.TryGetValue(tx.MemberNo, out mem);

            dealers.TryGetValue($"{tx.NetworkID}|{tx.DLCode}", out var dl);
            if (dl == null) dealersByCode.TryGetValue(tx.DLCode, out dl);

            var ptUsed = usedByIc.GetValueOrDefault(keyId, 0);
            histByIc.TryGetValue(keyId, out var hist);
            var ptExpiry = hist?.PointExpiry ?? 0;
            var ptInit = tx.AmountChTotal ?? 0;
            var ptRemain = hist != null ? 0 : Math.Round(ptInit - ptUsed, 2);

            if (!string.IsNullOrWhiteSpace(req.StatusPointRemain))
            {
                var st = req.StatusPointRemain.Trim().ToUpperInvariant();
                if (st == "REMAIN" && ptRemain <= 0) continue;
                if (st == "USED" && ptRemain > 0) continue;
            }

            masterRows.Add(new
            {
                AutoId = tx.AutoId,
                tx.RefNo,
                tx.NetworkID,
                tx.OrgID,
                tx.DLCode,
                DLName = dl?.DLCPName ?? tx.DLCode,
                tx.MemberNo,
                MemberName = mem?.MemberName ?? "",
                tx.CardNo,
                tx.CardSourceCode,
                tx.CardTypeUse,
                tx.CardTypeInit,
                tx.DealPointType,
                tx.EffDateStart,
                tx.EffDateEnd,
                tx.PointChTotal,
                AmountChTotal = ptInit,
                PointUsed = Math.Round(ptUsed, 2),
                PointExpiry = Math.Round(ptExpiry, 2),
                PointRemain = ptRemain,
                tx.PointExpiryDTime,
                tx.RefType,
                tx.FunctionName,
                tx.FunctionRemark,
                tx.CreateDTimeUTC,
                tx.CreateBy
            });
        }

        var detailRows = new List<object>();
        var masterIds = txList.ToDictionary(x => x.AutoId.ToString(CultureInfo.InvariantCulture));
        foreach (var a in allocs.OrderByDescending(x => x.CreateDTimeUTC))
        {
            if (!masterIds.TryGetValue(a.RefNoIC, out var icTx)) continue;
            dcTxMap.TryGetValue(a.RefNoDC, out var dcTx);

            var rawDlDc = dcTx?.DLCode ?? "";
            var rawRefDc = dcTx?.RefNo ?? a.RefNoDC;
            var isMasked = !string.IsNullOrEmpty(viewerDlCode)
                && !string.Equals(viewerDlCode, "HTV", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(viewerDlCode, rawDlDc, StringComparison.OrdinalIgnoreCase);

            var dispDlDc = isMasked ? "ĐL khác" : rawDlDc;
            var dispRefDc = isMasked ? "N/A" : rawRefDc;
            dealersByCode.TryGetValue(rawDlDc, out var dlDc);
            var dispDlNameDc = isMasked ? "Đại lý khác" : (dlDc?.DLCPName ?? rawDlDc);

            detailRows.Add(new
            {
                a.RptPEPDCInstNo,
                a.MemberNo,
                a.CardNo,
                a.RefNoIC,
                a.RefNoDC,
                a.NetworkID,
                a.PointDeCrease,
                a.PeriodMonth,
                a.CreateDTimeUTC,
                RefNo_IC = icTx.RefNo,
                DLCode_IC = icTx.DLCode,
                DealPointType_IC = icTx.DealPointType,
                AmountChTotal_IC = icTx.AmountChTotal,
                CreateDTimeUTC_IC = icTx.CreateDTimeUTC,
                DLCode_DC = dispDlDc,
                DLName_DC = dispDlNameDc,
                RefNo_DC = dispRefDc,
                DealPointType_DC = dcTx?.DealPointType ?? "",
                CreateDTimeUTC_DC = dcTx?.CreateDTimeUTC ?? a.CreateDTimeUTC
            });
        }

        return (true, null, null, masterRows, detailRows, periodMonth);
    }

    [HttpGet("/api/crd-card-tx-increase/search"), HttpPost("/api/crd-card-tx-increase/search"),
     HttpGet("/Crd_CardTransactionInCrease/Search"), HttpPost("/Crd_CardTransactionInCrease/Search"),
     HttpPost("/CrdCardTransactionInCrease/WA_Crd_CardTransactionInCrease_Get")]
    public async Task<IActionResult> Search([FromBody] CardTxInCreaseSearchReq? body = null, [FromQuery] CardTxInCreaseSearchReq? query = null)
    {
        var req = body ?? query ?? new CardTxInCreaseSearchReq();
        var res = await QueryInCreaseAsync(req);
        if (!res.Ok)
            return BadRequest(new { Success = false, ErrorCode = res.ErrorCode, ErrorMessage = res.ErrorMessage });

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Lst_Crd_CardTransactionInCrease = res.Master,
                Lst_Crd_CardTransactionInCreaseInst = res.Detail,
                PeriodMonth = res.PeriodMonth,
                TotalMaster = res.Master.Count,
                TotalDetail = res.Detail.Count
            }
        });
    }

    [HttpGet("/api/crd-card-tx-increase/export"), HttpGet("/Crd_CardTransactionInCrease/Export"),
     HttpPost("/Crd_CardTransactionInCrease/Export"), HttpGet("/CrdCardTransactionInCrease/Export")]
    public async Task<IActionResult> Export([FromBody] CardTxInCreaseSearchReq? body = null, [FromQuery] CardTxInCreaseSearchReq? query = null)
    {
        var req = body ?? query ?? new CardTxInCreaseSearchReq();
        var res = await QueryInCreaseAsync(req);
        if (!res.Ok)
            return BadRequest(new { Success = false, ErrorCode = res.ErrorCode, ErrorMessage = res.ErrorMessage });

        var sb = new StringBuilder();
        sb.AppendLine($"# Giao dịch tích điểm kỳ {res.PeriodMonth} (Master: {res.Master.Count}, Phân bổ: {res.Detail.Count})");
        sb.AppendLine("AutoId,RefNo,MemberNo,MemberName,CardNo,DLCode,DealPointType,AmountChTotal,PointUsed,PointExpiry,PointRemain,PointExpiryDTime,CreateDTimeUTC");
        foreach (dynamic m in res.Master)
        {
            sb.AppendLine(string.Join(",",
                m.AutoId, Csv(m.RefNo), Csv(m.MemberNo), Csv(m.MemberName), Csv(m.CardNo),
                Csv(m.DLCode), Csv(m.DealPointType), m.AmountChTotal, m.PointUsed, m.PointExpiry, m.PointRemain,
                Csv(m.PointExpiryDTime), Csv(m.CreateDTimeUTC)));
        }
        sb.AppendLine();
        sb.AppendLine("# Chi tiết phân bổ tiêu điểm");
        sb.AppendLine("RptPEPDCInstNo,MemberNo,CardNo,RefNoIC,RefNoDC,DLCode_DC,RefNo_DC,PointDeCrease,PeriodMonth,CreateDTimeUTC");
        foreach (dynamic d in res.Detail)
        {
            sb.AppendLine(string.Join(",",
                Csv(d.RptPEPDCInstNo), Csv(d.MemberNo), Csv(d.CardNo), Csv(d.RefNoIC), Csv(d.RefNoDC),
                Csv(d.DLCode_DC), Csv(d.RefNo_DC), d.PointDeCrease, Csv(d.PeriodMonth), Csv(d.CreateDTimeUTC)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_CardTransactionInCrease_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private static string Csv(object? val)
    {
        var s = Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
        return $"\"{s.Replace("\"", "\"\"")}\"";
    }
}

public class CardTxInCreaseSearchReq
{
    public string? AutoId { get; set; }
    public string? MemberNo { get; set; }
    public string? DLCode { get; set; }
    public string? ViewerDLCode { get; set; }
    public string? PeriodMonth { get; set; }
    public string? StatusPointRemain { get; set; }
    public string? CreateDTimeUTCFrom { get; set; }
    public string? CreateDTimeUTCTo { get; set; }
}
