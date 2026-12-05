using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 CrdMemberDiscountTransactionController.cs, Crd_MemberDiscountTransactionController.cs &amp; Transaction.cs:5057-5631
/// — Tra cứu &amp; kết xuất sổ cái giao dịch chiết khấu dịch vụ (DISCOUNTRO).
/// </summary>
public class CrdMemberDiscountTransactionController(AppDbContext db) : Controller
{
    [HttpGet("/CrdMemberDiscountTransaction")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Giao dịch chiết khấu hội viên (Crd_MemberDiscountTransaction)";
        return View();
    }

    private static object Project(CrdMemberDiscountTransactionEntity x, string memberName, string dlName) => new
    {
        x.AutoId,
        x.RefNo,
        x.NetworkID,
        x.OrgID,
        x.DLCode,
        DLName = dlName,
        x.MemberNo,
        MemberName = memberName,
        x.CardNo,
        x.CardTypeUse,
        x.CardTypeInit,
        x.CardTypeApply,
        x.DealPointType,
        x.PolicyCode,
        x.PolicyDiscountRate,
        x.DLCodeExceptionally,
        x.FlagExceptionally,
        x.EffDateStart,
        x.EffDateEnd,
        x.PointChTotal,
        x.AmountForDC,
        x.CreateDate,
        x.RefCode00,
        x.RefCode01,
        x.RefCode02,
        x.RefCode03,
        x.RefCode04,
        x.RefCode05,
        x.CreateDTimeUTC,
        x.CreateBy,
        x.LUDTimeUTC,
        x.LUBy,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private async Task<(bool Ok, string? ErrorCode, string? ErrorMessage, List<object> Rows)> QueryDiscountAsync(DiscountTxSearchReq req, bool enforceStrictClientGate)
    {
        if (enforceStrictClientGate)
        {
            if (string.IsNullOrWhiteSpace(req.CreateDateFrom))
                return (false, "invalid_CreateDateFrom", "CreateDateFrom là bắt buộc.", []);
            if (string.IsNullOrWhiteSpace(req.MemberNo))
                return (false, "invalid_MemberNo", "MemberNo là bắt buộc.", []);
        }

        var q = db.CrdMemberDiscountTransactions.AsNoTracking()
            .Where(x => x.DealPointType == LoyaltyConst.DealPointType.DiscountRO);

        if (!string.IsNullOrWhiteSpace(req.MemberNo))
            q = q.Where(x => x.MemberNo == req.MemberNo.Trim());
        if (!string.IsNullOrWhiteSpace(req.DLCode))
            q = q.Where(x => x.DLCode == req.DLCode.Trim());
        if (!string.IsNullOrWhiteSpace(req.RefNo))
            q = q.Where(x => x.RefNo == req.RefNo.Trim());
        if (!string.IsNullOrWhiteSpace(req.CardTypeApply))
            q = q.Where(x => x.CardTypeApply == req.CardTypeApply.Trim());
        if (!string.IsNullOrWhiteSpace(req.CreateDateFrom))
        {
            var from = req.CreateDateFrom.Trim().Substring(0, Math.Min(10, req.CreateDateFrom.Trim().Length));
            q = q.Where(x => string.Compare(x.CreateDate, from) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDateTo))
        {
            var to = req.CreateDateTo.Trim().Substring(0, Math.Min(10, req.CreateDateTo.Trim().Length));
            q = q.Where(x => string.Compare(x.CreateDate, to) <= 0);
        }
        if (req.PointChTotalFrom.HasValue)
            q = q.Where(x => (x.PointChTotal ?? 0) >= req.PointChTotalFrom.Value);
        if (req.PointChTotalTo.HasValue)
            q = q.Where(x => (x.PointChTotal ?? 0) <= req.PointChTotalTo.Value);

        var items = await q.OrderByDescending(x => x.CreateDate).ThenByDescending(x => x.AutoId).ToListAsync();
        var memberNos = items.Select(x => x.MemberNo).Distinct().ToList();

        var memberRows = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToListAsync();
        var members = memberRows.ToDictionary(m => $"{m.OrgID}|{m.MemberNo}");
        var membersByNo = memberRows
            .GroupBy(m => m.MemberNo)
            .ToDictionary(g => g.Key, g => g.First());

        var dealers = (await db.MstDealerCps.AsNoTracking().ToListAsync())
            .GroupBy(d => d.DLCPCode)
            .ToDictionary(g => g.Key, g => g.First());

        var rows = new List<object>(items.Count);
        foreach (var x in items)
        {
            members.TryGetValue($"{x.OrgID}|{x.MemberNo}", out var mem);
            if (mem == null) membersByNo.TryGetValue(x.MemberNo, out mem);
            dealers.TryGetValue(x.DLCode, out var dl);
            rows.Add(Project(x, mem?.MemberName ?? "", dl?.DLCPName ?? x.DLCode));
        }
        return (true, null, null, rows);
    }

    [HttpGet("/Crd_MemberDiscountTransaction/Search"), HttpPost("/Crd_MemberDiscountTransaction/Search"),
     HttpPost("/CrdMemberDiscountTransaction/WA_Crd_MemberDiscountTransaction_Get")]
    public async Task<IActionResult> SearchStrict([FromBody] DiscountTxSearchReq? body = null, [FromQuery] DiscountTxSearchReq? query = null)
    {
        var req = body ?? query ?? new DiscountTxSearchReq();
        var res = await QueryDiscountAsync(req, enforceStrictClientGate: true);
        if (!res.Ok)
            return BadRequest(new { Success = false, ErrorCode = res.ErrorCode, ErrorMessage = res.ErrorMessage });

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Lst_Crd_MemberDiscountTransaction = res.Rows,
                Total = res.Rows.Count
            }
        });
    }

    [HttpGet("/api/crd-member-discount-tx/search"), HttpPost("/api/crd-member-discount-tx/search"),
     HttpGet("/api/crd-member-discount-tx/list")]
    public async Task<IActionResult> Search([FromBody] DiscountTxSearchReq? body = null, [FromQuery] DiscountTxSearchReq? query = null)
    {
        var req = body ?? query ?? new DiscountTxSearchReq();
        var res = await QueryDiscountAsync(req, enforceStrictClientGate: false);
        return Ok(new
        {
            Success = true,
            Data = new
            {
                Lst_Crd_MemberDiscountTransaction = res.Rows,
                Total = res.Rows.Count
            }
        });
    }

    [HttpGet("/api/crd-member-discount-tx/export"), HttpGet("/Crd_MemberDiscountTransaction/Export"),
     HttpPost("/Crd_MemberDiscountTransaction/Export"), HttpGet("/CrdMemberDiscountTransaction/Export")]
    public async Task<IActionResult> Export([FromBody] DiscountTxSearchReq? body = null, [FromQuery] DiscountTxSearchReq? query = null)
    {
        var req = body ?? query ?? new DiscountTxSearchReq();
        var res = await QueryDiscountAsync(req, enforceStrictClientGate: false);
        var sb = new StringBuilder();
        sb.AppendLine("AutoId,RefNo,DLCode,DLName,MemberNo,MemberName,CardNo,CardTypeUse,CardTypeInit,CardTypeApply,PolicyCode,PolicyDiscountRate,AmountForDC,PointChTotal,CreateDate,CreateDTimeUTC");
        foreach (dynamic r in res.Rows)
        {
            sb.AppendLine(string.Join(",",
                r.AutoId, Csv(r.RefNo), Csv(r.DLCode), Csv(r.DLName), Csv(r.MemberNo), Csv(r.MemberName),
                Csv(r.CardNo), Csv(r.CardTypeUse), Csv(r.CardTypeInit), Csv(r.CardTypeApply), Csv(r.PolicyCode),
                r.PolicyDiscountRate, r.AmountForDC, r.PointChTotal, Csv(r.CreateDate), Csv(r.CreateDTimeUTC)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_MemberDiscountTransaction_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private static string Csv(object? val)
    {
        var s = Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
        return $"\"{s.Replace("\"", "\"\"")}\"";
    }
}

public class DiscountTxSearchReq
{
    public string? MemberNo { get; set; }
    public string? DLCode { get; set; }
    public string? RefNo { get; set; }
    public string? CardTypeApply { get; set; }
    public string? CreateDateFrom { get; set; }
    public string? CreateDateTo { get; set; }
    public double? PointChTotalFrom { get; set; }
    public double? PointChTotalTo { get; set; }
}
