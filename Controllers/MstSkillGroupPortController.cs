using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstSkillGroupController.cs &amp; MasterData.cs:43584-43960 — Mst_SkillGroup
/// (WA_Mst_SkillGroup_Get / Search / GetAllActive).
/// </summary>
public class MstSkillGroupController(AppDbContext db) : Controller
{
    [HttpGet("/MstSkillGroup")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục Nhóm kỹ năng (Mst_SkillGroup)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MstSkillGroupEntity x) => new
    {
        x.SkillGroupCode,
        x.NetworkID,
        x.SkillGroupName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // WA_Mst_SkillGroup_Get (MasterData.cs:43871)
    [HttpGet("/api/mst-skill-group/get"), HttpPost("/api/mst-skill-group/get"),
     HttpGet("/Mst_SkillGroup/Search"), HttpPost("/Mst_SkillGroup/Search"),
     HttpGet("/Mst_SkillGroup/GetAllActive"), HttpPost("/Mst_SkillGroup/GetAllActive"),
     HttpPost("/MstSkillGroup/WA_Mst_SkillGroup_Get")]
    public async Task<IActionResult> Get([FromBody] MstSkillGroupSearchReq? body = null, [FromQuery] MstSkillGroupSearchReq? query = null)
    {
        var req = body ?? query ?? new MstSkillGroupSearchReq();
        var q = db.MstSkillGroups.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.SkillGroupCode))
        {
            var code = req.SkillGroupCode.Trim();
            q = q.Where(x => x.SkillGroupCode == code);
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
                EF.Functions.Like(x.SkillGroupCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.SkillGroupName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.SkillGroupName, patRaw, "\\") ||
                EF.Functions.Like(x.SkillGroupName, patTitle, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.SkillGroupCode)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstSkillGroupController.cs::WA_Mst_SkillGroup_Get — Mst_SkillGroup",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_SkillGroup = projected,
            Data = new { Lst_Mst_SkillGroup = projected, Total = myCount }
        });
    }
}

public class MstSkillGroupSearchReq
{
    public string? SkillGroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
