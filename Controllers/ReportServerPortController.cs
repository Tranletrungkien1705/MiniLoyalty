using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

/// <summary>
/// Port 1:1 ReportServerController.cs — 8 actions truy vấn báo cáo tập trung ReportServer:
/// Invoice_Get, Invoice_GetByMST, Mst_NNT_Get, MstSv_Inos_Org_Get, MstSv_Inos_User_Get,
/// Inv_InventoryBalanceSerial_Get, Rpt_Inv_InventoryBalanceSerialForSearch, Seq_MST_Get.
/// </summary>
[Authorize]
public class ReportServerController(AppDbContext db, ILoyaltyBiService biSvc) : ControllerBase
{
    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    // 1. WA_RptSv_Invoice_Invoice_Get
    [HttpGet("/api/report-server/invoices"), HttpPost("/api/report-server/invoices"),
     HttpPost("/ReportServer/WA_RptSv_Invoice_Invoice_Get")]
    public async Task<IActionResult> WA_RptSv_Invoice_Invoice_Get([FromBody] ReportServerQueryReq? body = null, [FromQuery] ReportServerQueryReq? query = null)
    {
        var req = body ?? query ?? new ReportServerQueryReq();
        var q = db.CrdDealSerRos.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.DLCode))
            q = q.Where(x => x.DLCode == req.DLCode.Trim());
        if (!string.IsNullOrWhiteSpace(req.OrgID))
            q = q.Where(x => x.OrgID == req.OrgID.Trim());
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            q = q.Where(x => EF.Functions.Like(x.DealSerRONo.ToLower(), pat, "\\") || EF.Functions.Like(x.MemberNo.ToLower(), pat, "\\"));
        }

        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var total = await q.CountAsync();
        var ros = await q.OrderByDescending(x => x.CreateDTimeUTC)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var nnts = (await db.MstNnts.AsNoTracking().ToListAsync())
            .GroupBy(n => n.OrgID).ToDictionary(g => g.Key, g => g.First());

        var rows = ros.Select(r =>
        {
            nnts.TryGetValue(r.OrgID, out var nnt);
            return new
            {
                InvoiceNo = r.DealSerRONo,
                MST = nnt?.MST ?? "0100100001",
                NNTFullName = nnt?.NNTFullName ?? "",
                r.OrgID,
                r.DLCode,
                r.MemberNo,
                r.CardNo,
                TotalAmount = r.TotalAmountRO ?? 0,
                AmountUsePoint = r.AmountUse ?? 0,
                PointEarned = r.PointTotal ?? 0,
                r.TotalDiscount,
                Status = r.DealSerROStatus,
                r.CreateDTimeUTC
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            MySummaryTable = new { MyCount = total },
            Lst_Invoice_Invoice = rows,
            Data = new { Lst_Invoice_Invoice = rows, Total = total }
        });
    }

    // 2. WA_RptSv_Invoice_Invoice_GetByMST
    [HttpGet("/api/report-server/invoices-by-mst"), HttpPost("/api/report-server/invoices-by-mst"),
     HttpPost("/ReportServer/WA_RptSv_Invoice_Invoice_GetByMST")]
    public async Task<IActionResult> WA_RptSv_Invoice_Invoice_GetByMST([FromBody] ReportServerQueryReq? body = null, [FromQuery] string? mst = null)
    {
        var targetMst = (body?.MST ?? mst)?.Trim() ?? "";
        var nnt = !string.IsNullOrWhiteSpace(targetMst)
            ? await db.MstNnts.AsNoTracking().FirstOrDefaultAsync(n => n.MST == targetMst)
            : null;
        var q = db.CrdDealSerRos.AsNoTracking().AsQueryable();
        if (nnt != null)
            q = q.Where(x => x.OrgID == nnt.OrgID || (nnt.DLCode != null && x.DLCode == nnt.DLCode));

        var list = await q.OrderByDescending(x => x.CreateDTimeUTC).Take(100)
            .Select(r => new
            {
                InvoiceNo = r.DealSerRONo,
                MST = nnt != null ? nnt.MST : targetMst,
                r.OrgID,
                r.DLCode,
                r.MemberNo,
                TotalAmount = r.TotalAmountRO ?? 0,
                r.DealSerROStatus,
                r.CreateDTimeUTC
            }).AsNoTracking().ToListAsync();

        return Ok(new
        {
            Success = true,
            MST = targetMst,
            Lst_Invoice_Invoice = list,
            Data = new { Lst_Invoice_Invoice = list, Total = list.Count }
        });
    }

    // 3. WA_RptSv_Mst_NNT_Get
    [HttpGet("/api/report-server/mst-nnt"), HttpPost("/api/report-server/mst-nnt"),
     HttpPost("/ReportServer/WA_RptSv_Mst_NNT_Get")]
    public async Task<IActionResult> WA_RptSv_Mst_NNT_Get([FromBody] ReportServerQueryReq? body = null, [FromQuery] string? keyWord = null)
    {
        var kw = (body?.KeyWord ?? keyWord)?.Trim();
        var q = db.MstNnts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var pat = LikePat(kw);
            q = q.Where(n => EF.Functions.Like(n.MST.ToLower(), pat, "\\") || EF.Functions.Like(n.NNTFullName.ToLower(), pat, "\\"));
        }
        var rows = await q.OrderBy(n => n.MSTLevel).ThenBy(n => n.MST).AsNoTracking().ToListAsync();
        return Ok(new { Success = true, MySummaryTable = new { MyCount = rows.Count }, Lst_Mst_NNT = rows, Data = new { Lst_Mst_NNT = rows, Total = rows.Count } });
    }

    // 4. WA_RptSv_MstSv_Inos_Org_Get
    [HttpGet("/api/report-server/inos-org"), HttpPost("/api/report-server/inos-org"),
     HttpPost("/ReportServer/WA_RptSv_MstSv_Inos_Org_Get")]
    public async Task<IActionResult> WA_RptSv_MstSv_Inos_Org_Get([FromBody] ReportServerQueryReq? body = null, [FromQuery] string? keyWord = null)
    {
        var kw = (body?.KeyWord ?? keyWord)?.Trim();
        var q = db.OsInosOrgs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var pat = LikePat(kw);
            q = q.Where(o => EF.Functions.Like(o.Name.ToLower(), pat, "\\"));
        }
        var rows = await q.OrderBy(o => o.Id).AsNoTracking().ToListAsync();
        return Ok(new { Success = true, Lst_MstSv_Inos_Org = rows, Data = new { Lst_MstSv_Inos_Org = rows, Total = rows.Count } });
    }

    // 5. WA_RptSv_MstSv_Inos_User_Get
    [HttpGet("/api/report-server/inos-user"), HttpPost("/api/report-server/inos-user"),
     HttpPost("/ReportServer/WA_RptSv_MstSv_Inos_User_Get")]
    public async Task<IActionResult> WA_RptSv_MstSv_Inos_User_Get([FromBody] ReportServerQueryReq? body = null, [FromQuery] string? keyWord = null)
    {
        var kw = (body?.KeyWord ?? keyWord)?.Trim();
        var q = db.OsInosUsers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var pat = LikePat(kw);
            q = q.Where(u => EF.Functions.Like(u.Email.ToLower(), pat, "\\") || EF.Functions.Like(u.Name.ToLower(), pat, "\\"));
        }
        var rows = await q.OrderBy(u => u.Id).AsNoTracking().ToListAsync();
        return Ok(new { Success = true, Lst_MstSv_Inos_User = rows, Data = new { Lst_MstSv_Inos_User = rows, Total = rows.Count } });
    }

    // 6. WA_RptSv_Inv_InventoryBalanceSerial_Get
    [HttpGet("/api/report-server/inventory-balance"), HttpPost("/api/report-server/inventory-balance"),
     HttpPost("/ReportServer/WA_RptSv_Inv_InventoryBalanceSerial_Get")]
    public async Task<IActionResult> WA_RptSv_Inv_InventoryBalanceSerial_Get([FromBody] ReportServerQueryReq? body = null, [FromQuery] string? periodMonth = null)
    {
        var blocks = await db.MstInventoryBlocks.AsNoTracking().Where(b => b.FlagActive == "1").ToListAsync();
        var vouchers = await db.CrdMemberVouchers.AsNoTracking().ToListAsync();
        var bi = await biSvc.GetLiabilityAndRedemptionAsync(periodMonth ?? body?.PeriodMonth, body?.DLCode);

        var rows = blocks.Select((b, idx) => new
        {
            b.InvBlockCode,
            b.ShelfCode,
            b.InvBlockDesc,
            b.Length,
            b.Width,
            b.Height,
            VoucherStockAllocated = vouchers.Count(v => v.FlagActive == "1") / Math.Max(1, blocks.Count) + (idx == 0 ? vouchers.Count % Math.Max(1, blocks.Count) : 0),
            PointLiabilityBalanceVnd = bi.ByDealer.ElementAtOrDefault(idx)?.LiabilityVnd ?? 0,
            b.FlagActive
        }).ToList();

        return Ok(new { Success = true, Lst_Inv_InventoryBalanceSerial = rows, Data = new { Lst_Inv_InventoryBalanceSerial = rows, Total = rows.Count } });
    }

    // 7. WA_RptSv_Rpt_Inv_InventoryBalanceSerialForSearch
    [HttpGet("/api/report-server/inventory-balance-search"), HttpPost("/api/report-server/inventory-balance-search"),
     HttpPost("/ReportServer/WA_RptSv_Rpt_Inv_InventoryBalanceSerialForSearch")]
    public async Task<IActionResult> WA_RptSv_Rpt_Inv_InventoryBalanceSerialForSearch([FromBody] ReportServerQueryReq? body = null, [FromQuery] string? keyWord = null)
    {
        var kw = (body?.KeyWord ?? keyWord)?.Trim() ?? "";
        var vouchers = await db.CrdMemberVouchers.AsNoTracking().ToListAsync();
        if (!string.IsNullOrWhiteSpace(kw))
            vouchers = vouchers.Where(v => v.VoucherNo.Contains(kw, StringComparison.OrdinalIgnoreCase) || v.MemberNo.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();

        var rows = vouchers.Select(v => new
        {
            SerialNo = v.VoucherNo,
            v.MemberNo,
            v.NetworkID,
            PointVoucher = v.PointVCTotal ?? 0,
            PointRemain = v.PointVCRemain ?? 0,
            PointActualRemain = v.PointActualVCRemain ?? 0,
            v.VoucherStatus,
            v.PointExpireDate,
            v.FlagActive,
            v.CreateDTimeUTC
        }).ToList();

        return Ok(new { Success = true, Lst_Rpt_Inv_InventoryBalanceSerial = rows, Data = new { Lst_Rpt_Inv_InventoryBalanceSerial = rows, Total = rows.Count } });
    }

    // 8. WA_RptSv_Seq_MST_Get
    [HttpGet("/api/report-server/seq-mst"), HttpPost("/api/report-server/seq-mst"),
     HttpPost("/ReportServer/WA_RptSv_Seq_MST_Get")]
    public async Task<IActionResult> WA_RptSv_Seq_MST_Get()
    {
        var count = await db.MstNnts.AsNoTracking().CountAsync() + 1;
        var nextMst = $"010010{count:D4}";
        return Ok(new { Success = true, NextMST = nextMst, Data = new { NextMST = nextMst, CurrentCount = count - 1 } });
    }
}

public class ReportServerQueryReq
{
    public string? KeyWord { get; set; }
    public string? MST { get; set; }
    public string? OrgID { get; set; }
    public string? DLCode { get; set; }
    public string? PeriodMonth { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
