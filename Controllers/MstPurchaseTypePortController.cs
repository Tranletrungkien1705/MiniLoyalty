using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstPurchaseTypeController.cs &amp; Master.Loyalty.cs:22016-22315 — Mst_PurchaseType
/// (WA_Mst_PurchaseType_Get / Search / GetAllActive).
/// </summary>
public class MstPurchaseTypeController(AppDbContext db) : Controller
{
    [HttpGet("/MstPurchaseType")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục Loại hình mua xe (Mst_PurchaseType)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MstPurchaseTypeEntity x) => new
    {
        x.PurchaseType,
        x.NetworkID,
        x.PurchaseTypeName,
        x.Remark,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // WA_Mst_PurchaseType_Get (Master.Loyalty.cs:22016)
    [HttpGet("/api/mst-purchase-type/get"), HttpPost("/api/mst-purchase-type/get"),
     HttpGet("/Mst_PurchaseType/Search"), HttpPost("/Mst_PurchaseType/Search"),
     HttpGet("/Mst_PurchaseType/GetAllActive"), HttpPost("/Mst_PurchaseType/GetAllActive"),
     HttpPost("/MstPurchaseType/WA_Mst_PurchaseType_Get")]
    public async Task<IActionResult> Get([FromBody] MstPurchaseTypeSearchReq? body = null, [FromQuery] MstPurchaseTypeSearchReq? query = null)
    {
        var req = body ?? query ?? new MstPurchaseTypeSearchReq();
        var q = db.MstPurchaseTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.PurchaseType))
        {
            var pt = req.PurchaseType.Trim();
            q = q.Where(x => x.PurchaseType == pt);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flags = req.FlagActive.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (flags.Count > 0) q = q.Where(x => flags.Contains(x.FlagActive));
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            var patRaw = $"%{req.KeyWord.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.PurchaseType.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.PurchaseTypeName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.PurchaseTypeName, patRaw, "\\") ||
                (x.Remark != null && EF.Functions.Like(x.Remark.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.PurchaseType)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPurchaseTypeController.cs::WA_Mst_PurchaseType_Get — Mst_PurchaseType",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_PurchaseType = projected,
            Data = new { Lst_Mst_PurchaseType = projected, Total = myCount }
        });
    }
}

public class MstPurchaseTypeSearchReq
{
    public string? PurchaseType { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
