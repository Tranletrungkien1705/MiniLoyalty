using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstFamilyStatusController.cs &amp; MasterData.cs:42702 — Mst_FamilyStatus
/// (WA_Mst_FamilyStatus_Get / Search / GetAllActive).
/// </summary>
public class MstFamilyStatusController(AppDbContext db) : Controller
{
    [HttpGet("/MstFamilyStatus")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục Thành phần gia đình (Mst_FamilyStatus)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MstFamilyStatusEntity x) => new
    {
        x.FamilyStatusCode,
        x.NetworkID,
        x.FamilyStatusName,
        x.FamilyStatusDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // WA_Mst_FamilyStatus_Get (MasterData.cs:42702)
    [HttpGet("/api/mst-family-status/get"), HttpPost("/api/mst-family-status/get"),
     HttpGet("/Mst_FamilyStatus/Search"), HttpPost("/Mst_FamilyStatus/Search"),
     HttpGet("/Mst_FamilyStatus/GetAllActive"), HttpPost("/Mst_FamilyStatus/GetAllActive"),
     HttpPost("/MstFamilyStatus/WA_Mst_FamilyStatus_Get")]
    public async Task<IActionResult> Get([FromBody] MstFamilyStatusSearchReq? body = null, [FromQuery] MstFamilyStatusSearchReq? query = null)
    {
        var req = body ?? query ?? new MstFamilyStatusSearchReq();
        var q = db.MstFamilyStatuses.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.FamilyStatusCode))
        {
            var code = req.FamilyStatusCode.Trim();
            q = q.Where(x => x.FamilyStatusCode == code);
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
                EF.Functions.Like(x.FamilyStatusCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.FamilyStatusName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.FamilyStatusName, patRaw, "\\") ||
                EF.Functions.Like(x.FamilyStatusName, patTitle, "\\") ||
                (x.FamilyStatusDesc != null && (EF.Functions.Like(x.FamilyStatusDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.FamilyStatusDesc, patTitle, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.FamilyStatusCode)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstFamilyStatusController.cs::WA_Mst_FamilyStatus_Get — Mst_FamilyStatus",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_FamilyStatus = projected,
            Data = new { Lst_Mst_FamilyStatus = projected, Total = myCount }
        });
    }
}

public class MstFamilyStatusSearchReq
{
    public string? FamilyStatusCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
