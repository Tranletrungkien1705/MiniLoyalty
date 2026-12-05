using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstEthnicCategoryController.cs &amp; MasterData.cs:41808 — Mst_EthnicCategory
/// (WA_Mst_EthnicCategory_Get / Search / GetAllActive).
/// </summary>
public class MstEthnicCategoryController(AppDbContext db) : Controller
{
    [HttpGet("/MstEthnicCategory")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục Dân tộc (Mst_EthnicCategory)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MstEthnicCategoryEntity x) => new
    {
        x.EthnicCode,
        x.NetworkID,
        x.EthnicName,
        x.EthnicDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // WA_Mst_EthnicCategory_Get (MasterData.cs:41808)
    [HttpGet("/api/mst-ethnic-category/get"), HttpPost("/api/mst-ethnic-category/get"),
     HttpGet("/Mst_EthnicCategory/Search"), HttpPost("/Mst_EthnicCategory/Search"),
     HttpGet("/Mst_EthnicCategory/GetAllActive"), HttpPost("/Mst_EthnicCategory/GetAllActive"),
     HttpPost("/MstEthnicCategory/WA_Mst_EthnicCategory_Get")]
    public async Task<IActionResult> Get([FromBody] MstEthnicCategorySearchReq? body = null, [FromQuery] MstEthnicCategorySearchReq? query = null)
    {
        var req = body ?? query ?? new MstEthnicCategorySearchReq();
        var q = db.MstEthnicCategories.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.EthnicCode))
        {
            var code = req.EthnicCode.Trim();
            q = q.Where(x => x.EthnicCode == code);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
        }
        if (!string.IsNullOrWhiteSpace(flagFilter))
        {
            var flags = flagFilter.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (flags.Count > 0) q = q.Where(x => flags.Contains(x.FlagActive));
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            var kwTrim = req.KeyWord.Trim();
            var patRaw = $"%{kwTrim.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            var titleKw = kwTrim.Length > 0 ? char.ToUpperInvariant(kwTrim[0]) + kwTrim[1..] : kwTrim;
            var patTitle = $"%{titleKw.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.EthnicCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.EthnicName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.EthnicName, patRaw, "\\") ||
                EF.Functions.Like(x.EthnicName, patTitle, "\\") ||
                (x.EthnicDesc != null && (EF.Functions.Like(x.EthnicDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.EthnicDesc, patTitle, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.EthnicCode)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstEthnicCategoryController.cs::WA_Mst_EthnicCategory_Get — Mst_EthnicCategory",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_EthnicCategory = projected,
            Data = new { Lst_Mst_EthnicCategory = projected, Total = myCount }
        });
    }
}

public class MstEthnicCategorySearchReq
{
    public string? EthnicCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
