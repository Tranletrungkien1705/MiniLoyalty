using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 CrdMemberVoucherTransactionController.cs, Crd_MemberVoucherTransactionController.cs &amp; Transaction.cs
/// — Trang chuyên biệt &amp; API tra cứu/báo cáo/kết xuất giao dịch tích/sử dụng voucher (VOUCHERXM/VOUCHERSD/VOUCHERTSN).
/// </summary>
public class CrdMemberVoucherTransactionController(AppDbContext db) : Controller
{
    [HttpGet("/CrdMemberVoucherTransaction")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Giao dịch Voucher hội viên (Crd_MemberVoucherTransaction)";
        return View();
    }

    private async Task<List<object>> ProjectRowsAsync(List<CrdMemberVoucherTransactionEntity> rows)
    {
        var mNos = rows.Select(x => x.MemberNo).Distinct().ToList();
        var members = (await db.CrdMembers.AsNoTracking()
            .Where(m => mNos.Contains(m.MemberNo))
            .ToListAsync())
            .GroupBy(m => m.MemberNo)
            .ToDictionary(g => g.Key, g => g.First());
        var dealers = (await db.MstDealerCps.AsNoTracking().ToListAsync())
            .GroupBy(d => d.DLCPCode)
            .ToDictionary(g => g.Key, g => g.First());

        var res = new List<object>(rows.Count);
        foreach (var x in rows)
        {
            members.TryGetValue(x.MemberNo, out var m);
            dealers.TryGetValue(x.DLCode, out var dl);
            res.Add(new
            {
                x.AutoId,
                x.RefNo,
                x.NetworkID,
                x.OrgID,
                x.DLCode,
                DLName = dl?.DLCPName ?? x.DLCode,
                x.MemberNo,
                MemberName = m?.MemberName ?? "",
                x.CardNo,
                x.CardTypeUse,
                x.CardTypeInit,
                x.DealPointType,
                x.PrmVoucherCode,
                x.EffDateStart,
                x.EffDateEnd,
                x.PointChTotal,
                x.PointActualChTotal,
                x.PointVCRemain,
                x.PointActualVCRemain,
                x.PointVCLimit,
                x.PointExpiryDate,
                x.PointVCMemberRemain,
                x.PointActualVCMemberRM,
                x.PointVCRO,
                x.PointActualVCRO,
                x.QtyUseVCLimit,
                x.QtyUseVCRemain,
                x.RefCode00,
                x.RefCode01,
                x.RefCode02,
                x.RefCode03,
                x.RefCode04,
                x.RefCode05,
                x.CreateDate,
                x.CreateDTimeUTC,
                x.CreateBy,
                x.LUDTimeUTC,
                x.LUBy,
                x.LogLUDTimeUTC,
                x.LogLUBy
            });
        }
        return res;
    }

    private IQueryable<CrdMemberVoucherTransactionEntity> ApplySearchFilter(MemberVoucherTxSearchReq req)
    {
        var q = db.CrdMemberVoucherTransactions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(req.MemberNo))
            q = q.Where(x => x.MemberNo == req.MemberNo.Trim());
        if (!string.IsNullOrWhiteSpace(req.CardNo))
            q = q.Where(x => x.CardNo == req.CardNo.Trim());
        if (!string.IsNullOrWhiteSpace(req.VoucherNo))
        {
            var vNo = req.VoucherNo.Trim();
            q = q.Where(x => x.RefNo == vNo || x.RefCode01 == vNo);
        }
        if (!string.IsNullOrWhiteSpace(req.TransactionNo ?? req.RefNo))
        {
            var tNo = (req.TransactionNo ?? req.RefNo)!.Trim();
            q = q.Where(x => x.RefNo == tNo);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDateFrom))
        {
            var d = req.CreateDateFrom.Trim();
            q = q.Where(x => string.Compare(x.CreateDate, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDateTo))
        {
            var d = req.CreateDateTo.Trim();
            q = q.Where(x => string.Compare(x.CreateDate, d) <= 0);
        }
        if (req.PointChTotalFrom.HasValue)
            q = q.Where(x => (x.PointChTotal ?? 0) >= req.PointChTotalFrom.Value);
        if (req.PointChTotalTo.HasValue)
            q = q.Where(x => (x.PointChTotal ?? 0) <= req.PointChTotalTo.Value);
        if (!string.IsNullOrWhiteSpace(req.DealPointType))
        {
            var types = req.DealPointType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (types.Count > 0)
                q = q.Where(x => types.Contains(x.DealPointType));
        }
        return q;
    }

    private IQueryable<CrdMemberVoucherTransactionEntity> ApplyReportFilter(MemberVoucherTxReportReq req)
    {
        var q = db.CrdMemberVoucherTransactions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeUTCFrom))
        {
            var from = req.CreateDTimeUTCFrom.Trim().Length == 10 ? req.CreateDTimeUTCFrom.Trim() + " 00:00:00" : req.CreateDTimeUTCFrom.Trim();
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, from) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeUTCTo))
        {
            var to = req.CreateDTimeUTCTo.Trim().Length == 10 ? req.CreateDTimeUTCTo.Trim() + " 23:59:59" : req.CreateDTimeUTCTo.Trim();
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, to) <= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.RefNo))
            q = q.Where(x => x.RefNo == req.RefNo.Trim());
        if (!string.IsNullOrWhiteSpace(req.VoucherNo))
        {
            var vNo = req.VoucherNo.Trim();
            q = q.Where(x => x.RefNo == vNo || x.RefCode01 == vNo);
        }
        if (req.AutoId.HasValue)
            q = q.Where(x => x.AutoId == req.AutoId.Value);
        if (!string.IsNullOrWhiteSpace(req.DLCode))
            q = q.Where(x => x.DLCode == req.DLCode.Trim());
        if (!string.IsNullOrWhiteSpace(req.DealPointType))
        {
            var types = req.DealPointType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (types.Count > 0)
                q = q.Where(x => types.Contains(x.DealPointType));
        }
        return q;
    }

    [HttpGet("/api/crd-member-voucher-transaction/search"), HttpPost("/api/crd-member-voucher-transaction/search"),
     HttpGet("/Crd_MemberVoucherTransaction/Search"), HttpPost("/Crd_MemberVoucherTransaction/Search"),
     HttpPost("/CrdMemberVoucherTransaction/WA_Crd_MemberVoucherTransaction_Get")]
    public async Task<IActionResult> Search([FromBody] MemberVoucherTxSearchReq? body = null, [FromQuery] MemberVoucherTxSearchReq? query = null)
    {
        var req = body ?? query ?? new MemberVoucherTxSearchReq();
        var rows = await ApplySearchFilter(req).OrderByDescending(x => x.AutoId).Take(300).ToListAsync();
        var projected = await ProjectRowsAsync(rows);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 CrdMemberVoucherTransactionController.cs — Crd_MemberVoucherTransaction",
            Data = new
            {
                DataList = projected,
                Lst_Crd_MemberVoucherTransaction = projected,
                Total = projected.Count
            }
        });
    }

    [HttpGet("/api/crd-member-voucher-transaction/report"), HttpPost("/api/crd-member-voucher-transaction/report"),
     HttpGet("/Crd_MemberVoucherTransaction/Report"), HttpPost("/Crd_MemberVoucherTransaction/Report"),
     HttpPost("/CrdMemberVoucherTransaction/WA_Crd_MemberVoucherTransaction_Report")]
    public async Task<IActionResult> Report([FromBody] MemberVoucherTxReportReq? body = null, [FromQuery] MemberVoucherTxReportReq? query = null)
    {
        var req = body ?? query ?? new MemberVoucherTxReportReq();
        if (string.IsNullOrWhiteSpace(req.CreateDTimeUTCFrom))
            return BadRequest(new { Success = false, ErrorCode = "invalid_CreateDTimeUTCFrom", ErrorMessage = "CreateDTimeUTCFrom là bắt buộc." });
        if (string.IsNullOrWhiteSpace(req.CreateDTimeUTCTo))
            return BadRequest(new { Success = false, ErrorCode = "invalid_CreateDTimeUTCTo", ErrorMessage = "CreateDTimeUTCTo là bắt buộc." });

        var rows = await ApplyReportFilter(req).OrderBy(x => x.AutoId).Take(500).ToListAsync();
        var projected = await ProjectRowsAsync(rows);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 CrdMemberVoucherTransactionController.cs — Crd_MemberVoucherTransaction",
            Data = new { DataList = projected, Total = projected.Count }
        });
    }

    [HttpGet("/api/crd-member-voucher-transaction/export-rpt"), HttpGet("/Crd_MemberVoucherTransaction/ExportRpt"),
     HttpGet("/CrdMemberVoucherTransaction/ExportRpt")]
    public async Task<IActionResult> ExportRpt([FromQuery] MemberVoucherTxReportReq? query = null)
    {
        var req = query ?? new MemberVoucherTxReportReq();
        if (string.IsNullOrWhiteSpace(req.CreateDTimeUTCFrom))
            return BadRequest(new { Success = false, ErrorCode = "invalid_CreateDTimeUTCFrom", ErrorMessage = "CreateDTimeUTCFrom là bắt buộc." });
        if (string.IsNullOrWhiteSpace(req.CreateDTimeUTCTo))
            return BadRequest(new { Success = false, ErrorCode = "invalid_CreateDTimeUTCTo", ErrorMessage = "CreateDTimeUTCTo là bắt buộc." });

        var rows = await ApplyReportFilter(req).OrderBy(x => x.AutoId).ToListAsync();
        var projected = await ProjectRowsAsync(rows);
        var sb = new StringBuilder();
        sb.AppendLine("AutoId,RefNo,DLCode,DLName,MemberNo,MemberName,CardNo,CardTypeUse,CardTypeInit,DealPointType,PrmVoucherCode,PointChTotal,PointActualChTotal,PointVCRemain,PointExpiryDate,CreateDate,CreateDTimeUTC");
        foreach (dynamic r in projected)
        {
            sb.AppendLine(string.Join(",",
                r.AutoId, Csv(r.RefNo), Csv(r.DLCode), Csv(r.DLName), Csv(r.MemberNo), Csv(r.MemberName),
                Csv(r.CardNo), Csv(r.CardTypeUse), Csv(r.CardTypeInit), Csv(r.DealPointType), Csv(r.PrmVoucherCode),
                r.PointChTotal, r.PointActualChTotal, r.PointVCRemain, Csv(r.PointExpiryDate), Csv(r.CreateDate), Csv(r.CreateDTimeUTC)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_MemberVoucherTransaction_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private static string Csv(object? val)
    {
        var s = Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
        return $"\"{s.Replace("\"", "\"\"")}\"";
    }
}
