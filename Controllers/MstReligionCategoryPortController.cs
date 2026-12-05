using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstReligionCategoryController.cs &amp; MasterData.cs:41968-42340 — Mst_ReligionCategory
/// (WA_Mst_ReligionCategory_Get / Search / GetAllActive).
/// </summary>
public class MstReligionCategoryController(AppDbContext db) : Controller
{
    [HttpGet("/MstReligionCategory")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục Tôn giáo (Mst_ReligionCategory)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MstReligionCategoryEntity x) => new
    {
        x.ReligionCode,
        x.NetworkID,
        x.ReligionName,
        x.ReligionDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // WA_Mst_ReligionCategory_Get (MasterData.cs:42255)
    [HttpGet("/api/mst-religion-category/get"), HttpPost("/api/mst-religion-category/get"),
     HttpGet("/Mst_ReligionCategory/Search"), HttpPost("/Mst_ReligionCategory/Search"),
     HttpGet("/Mst_ReligionCategory/GetAllActive"), HttpPost("/Mst_ReligionCategory/GetAllActive"),
     HttpPost("/MstReligionCategory/WA_Mst_ReligionCategory_Get")]
    public async Task<IActionResult> Get([FromBody] MstReligionCategorySearchReq? body = null, [FromQuery] MstReligionCategorySearchReq? query = null)
    {
        var req = body ?? query ?? new MstReligionCategorySearchReq();
        var q = db.MstReligionCategories.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.ReligionCode))
        {
            var code = req.ReligionCode.Trim();
            q = q.Where(x => x.ReligionCode == code);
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
            var kwTrim = req.KeyWord.Trim();
            var pat = LikePat(kwTrim);
            var patRaw = $"%{kwTrim.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            var titleKw = kwTrim.Length > 0 ? char.ToUpperInvariant(kwTrim[0]) + kwTrim[1..] : kwTrim;
            var patTitle = $"%{titleKw.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.ReligionCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ReligionName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ReligionName, patRaw, "\\") ||
                EF.Functions.Like(x.ReligionName, patTitle, "\\") ||
                (x.ReligionDesc != null && (EF.Functions.Like(x.ReligionDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.ReligionDesc, patTitle, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.ReligionCode)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstReligionCategoryController.cs::WA_Mst_ReligionCategory_Get — Mst_ReligionCategory",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_ReligionCategory = projected,
            Data = new { Lst_Mst_ReligionCategory = projected, Total = myCount }
        });
    }
}

public class MstReligionCategorySearchReq
{
    public string? ReligionCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
