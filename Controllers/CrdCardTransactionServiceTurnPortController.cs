using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 CrdCardTransactionServiceTurnController.cs, Crd_CardTransactionServiceTurnController.cs &amp; Report.cs:12527-13010
/// — Báo cáo giao dịch tính lượt dịch vụ (SERVICETURN) kết hợp đối chiếu tiêu điểm RO (POINTUSE) &amp; ngưỡng khả dụng kỳ trước.
/// </summary>
public class CrdCardTransactionServiceTurnController(AppDbContext db) : Controller
{
    [HttpGet("/CrdCardTransactionServiceTurn")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Giao dịch lượt dịch vụ (Crd_CardTransactionServiceTurn)";
        return View();
    }

    private async Task<(bool Ok, string? ErrorCode, string? ErrorMessage, List<object> Rows)> QueryServiceTurnAsync(ServiceTurnSearchReq req)
    {
        var svcQuery = db.CrdCardTransactions.AsNoTracking()
            .Where(t => t.DealPointType == LoyaltyConst.DealPointType.Serviceturn);

        if (!string.IsNullOrWhiteSpace(req.MemberNo))
            svcQuery = svcQuery.Where(t => t.MemberNo == req.MemberNo.Trim());
        if (!string.IsNullOrWhiteSpace(req.DLCode))
            svcQuery = svcQuery.Where(t => t.DLCode == req.DLCode.Trim());
        if (!string.IsNullOrWhiteSpace(req.RefNo))
            svcQuery = svcQuery.Where(t => t.RefNo == req.RefNo.Trim());
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeFrom))
        {
            var from = req.CreateDTimeFrom.Trim().Length == 10 ? req.CreateDTimeFrom.Trim() + " 00:00:00" : req.CreateDTimeFrom.Trim();
            svcQuery = svcQuery.Where(t => string.Compare(t.CreateDTimeUTC, from) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeTo))
        {
            var to = req.CreateDTimeTo.Trim().Length == 10 ? req.CreateDTimeTo.Trim() + " 23:59:59" : req.CreateDTimeTo.Trim();
            svcQuery = svcQuery.Where(t => string.Compare(t.CreateDTimeUTC, to) <= 0);
        }
        if (req.AmountAvailPreviousFrom.HasValue)
            svcQuery = svcQuery.Where(t => (t.AmountAvailPrevious ?? 0) >= req.AmountAvailPreviousFrom.Value);
        if (req.AmountAvailPreviousTo.HasValue)
            svcQuery = svcQuery.Where(t => (t.AmountAvailPrevious ?? 0) <= req.AmountAvailPreviousTo.Value);

        var svcList = await svcQuery.OrderByDescending(t => t.CreateDTimeUTC).ThenByDescending(t => t.AutoId).ToListAsync();
        var refNos = svcList.Select(t => t.RefNo).Distinct().ToList();
        var memberNos = svcList.Select(t => t.MemberNo).Distinct().ToList();

        var dealRows = await db.CrdDealSerRos.AsNoTracking()
            .Where(d => refNos.Contains(d.DealSerRONo))
            .ToListAsync();
        var dealMap = dealRows.ToDictionary(d => $"{d.OrgID}|{d.DealSerRONo}");
        var dealByNo = dealRows
            .GroupBy(d => d.DealSerRONo)
            .ToDictionary(g => g.Key, g => g.First());

        var pointUseRows = await db.CrdCardTransactions.AsNoTracking()
            .Where(t => t.DealPointType == LoyaltyConst.DealPointType.PointUse && refNos.Contains(t.RefNo))
            .ToListAsync();
        var pointUseMap = pointUseRows
            .GroupBy(t => $"{t.OrgID}|{t.RefNo}")
            .ToDictionary(g => g.Key, g => g.Sum(x => Math.Abs(x.AmountChTotal ?? 0)));

        var repairRows = await db.CrdDealSerRoDtls.AsNoTracking()
            .Where(d => refNos.Contains(d.DealSerRONo) && d.ExpenseType == "ROREPAIR")
            .ToListAsync();
        var repairMap = repairRows
            .GroupBy(d => $"{d.OrgID}|{d.DealSerRONo}")
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount ?? 0));

        var memberRows = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToListAsync();
        var memberMap = memberRows.ToDictionary(m => $"{m.OrgID}|{m.MemberNo}");
        var memberByNo = memberRows
            .GroupBy(m => m.MemberNo)
            .ToDictionary(g => g.Key, g => g.First());

        var dealerMap = (await db.MstDealerCps.AsNoTracking().ToListAsync())
            .GroupBy(d => d.DLCPCode)
            .ToDictionary(g => g.Key, g => g.First());

        var rows = new List<object>();
        var flagFilter = req.FlagPointUse?.Trim() ?? "";
        foreach (var tx in svcList)
        {
            dealMap.TryGetValue($"{tx.OrgID}|{tx.RefNo}", out var ro);
            if (ro == null) dealByNo.TryGetValue(tx.RefNo, out ro);

            memberMap.TryGetValue($"{tx.OrgID}|{tx.MemberNo}", out var mem);
            if (mem == null) memberByNo.TryGetValue(tx.MemberNo, out mem);

            dealerMap.TryGetValue(tx.DLCode, out var dl);

            var availPrev = tx.AmountAvailPrevious ?? 0;
            var amountUse = pointUseMap.GetValueOrDefault($"{tx.OrgID}|{tx.RefNo}", ro?.AmountUse ?? 0);
            var roRepairAmt = repairMap.GetValueOrDefault($"{tx.OrgID}|{tx.RefNo}", ro?.TotalAmountRO ?? 0);

            var statusUse = availPrev <= 0
                ? "IsNotAbleToUsePoint"
                : amountUse > 0 ? "IsAbleToUsePoint" : "IsAbleToUsePointNotUse";

            if (!string.IsNullOrEmpty(flagFilter) && !string.Equals(flagFilter, statusUse, StringComparison.OrdinalIgnoreCase))
                continue;

            rows.Add(new
            {
                tx.AutoId,
                tx.RefNo,
                tx.NetworkID,
                tx.OrgID,
                tx.DLCode,
                DLCPName = dl?.DLCPName ?? tx.DLCode,
                tx.MemberNo,
                MemberName = mem?.MemberName ?? "",
                tx.CardNo,
                tx.CardTypeUse,
                tx.CardTypeInit,
                tx.DealPointType,
                tx.QtyVisitChTotal,
                AmountAvailPrevious = availPrev,
                AmountUse = amountUse,
                RO_TotalAmount = ro?.TotalAmountRO ?? roRepairAmt,
                RO_Amount = roRepairAmt,
                RO_AmountRO = ro?.AmountRO ?? 0,
                RO_PointTotal = ro?.PointTotal ?? 0,
                RO_TotalDiscount = ro?.TotalDiscount ?? 0,
                RO_CreateDTimeUTC = ro?.CreateDTimeUTC ?? tx.CreateDTimeUTC,
                tx.CreateDTimeUTC,
                tx.CreateBy,
                FlagPointUseStatus = statusUse,
                tx.FunctionRemark
            });
        }

        return (true, null, null, rows);
    }

    [HttpGet("/api/crd-card-tx-serviceturn/search"), HttpPost("/api/crd-card-tx-serviceturn/search"),
     HttpGet("/Crd_CardTransactionServiceTurn/Search"), HttpPost("/Crd_CardTransactionServiceTurn/Search"),
     HttpPost("/CrdCardTransactionServiceTurn/WA_Crd_CardTransactionServiceTurn_Get")]
    public async Task<IActionResult> Search([FromBody] ServiceTurnSearchReq? body = null, [FromQuery] ServiceTurnSearchReq? query = null)
    {
        var req = body ?? query ?? new ServiceTurnSearchReq();
        var res = await QueryServiceTurnAsync(req);
        if (!res.Ok)
            return BadRequest(new { Success = false, ErrorCode = res.ErrorCode, ErrorMessage = res.ErrorMessage });

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Lst_Crd_CardTransactionServiceTurn = res.Rows,
                Total = res.Rows.Count
            }
        });
    }

    [HttpGet("/api/crd-card-tx-serviceturn/export"), HttpGet("/Crd_CardTransactionServiceTurn/Export"),
     HttpPost("/Crd_CardTransactionServiceTurn/Export"), HttpGet("/CrdCardTransactionServiceTurn/Export")]
    public async Task<IActionResult> Export([FromBody] ServiceTurnSearchReq? body = null, [FromQuery] ServiceTurnSearchReq? query = null)
    {
        var req = body ?? query ?? new ServiceTurnSearchReq();
        var res = await QueryServiceTurnAsync(req);
        if (!res.Ok)
            return BadRequest(new { Success = false, ErrorCode = res.ErrorCode, ErrorMessage = res.ErrorMessage });

        var sb = new StringBuilder();
        sb.AppendLine("AutoId,RefNo,DLCode,DLCPName,MemberNo,MemberName,CardNo,CardTypeUse,QtyVisitChTotal,AmountAvailPrevious,AmountUse,RO_Amount,FlagPointUseStatus,CreateDTimeUTC");
        foreach (dynamic r in res.Rows)
        {
            sb.AppendLine(string.Join(",",
                r.AutoId, Csv(r.RefNo), Csv(r.DLCode), Csv(r.DLCPName), Csv(r.MemberNo), Csv(r.MemberName),
                Csv(r.CardNo), Csv(r.CardTypeUse), r.QtyVisitChTotal, r.AmountAvailPrevious, r.AmountUse,
                r.RO_Amount, Csv(r.FlagPointUseStatus), Csv(r.CreateDTimeUTC)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_CardTransactionServiceTurn_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private static string Csv(object? val)
    {
        var s = Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
        return $"\"{s.Replace("\"", "\"\"")}\"";
    }
}

public class ServiceTurnSearchReq
{
    public string? MemberNo { get; set; }
    public string? DLCode { get; set; }
    public string? RefNo { get; set; }
    public string? CreateDTimeFrom { get; set; }
    public string? CreateDTimeTo { get; set; }
    public double? AmountAvailPreviousFrom { get; set; }
    public double? AmountAvailPreviousTo { get; set; }
    public string? FlagPointUse { get; set; }
}
