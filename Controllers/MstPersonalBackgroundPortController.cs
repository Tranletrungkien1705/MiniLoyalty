using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstPersonalBackgroundController.cs &amp; MasterData.cs:45212 — Mst_PersonalBackground
/// (WA_Mst_PersonalBackground_Get / Search / GetAllActive).
/// </summary>
public class MstPersonalBackgroundController(AppDbContext db) : Controller
{
    [HttpGet("/MstPersonalBackground")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục Thành phần bản thân (Mst_PersonalBackground)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MstPersonalBackgroundEntity x) => new
    {
        x.PersonalBGCode,
        x.NetworkID,
        x.PersonalBGName,
        x.PersonalBGDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // WA_Mst_PersonalBackground_Get (MasterData.cs:45212)
    [HttpGet("/api/mst-personal-background/get"), HttpPost("/api/mst-personal-background/get"),
     HttpGet("/Mst_PersonalBackground/Search"), HttpPost("/Mst_PersonalBackground/Search"),
     HttpGet("/Mst_PersonalBackground/GetAllActive"), HttpPost("/Mst_PersonalBackground/GetAllActive"),
     HttpPost("/MstPersonalBackground/WA_Mst_PersonalBackground_Get")]
    public async Task<IActionResult> Get([FromBody] MstPersonalBackgroundSearchReq? body = null, [FromQuery] MstPersonalBackgroundSearchReq? query = null)
    {
        var req = body ?? query ?? new MstPersonalBackgroundSearchReq();
        var q = db.MstPersonalBackgrounds.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.PersonalBGCode))
        {
            var code = req.PersonalBGCode.Trim();
            q = q.Where(x => x.PersonalBGCode == code);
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
                EF.Functions.Like(x.PersonalBGCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.PersonalBGName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.PersonalBGName, patRaw, "\\") ||
                EF.Functions.Like(x.PersonalBGName, patTitle, "\\") ||
                (x.PersonalBGDesc != null && (EF.Functions.Like(x.PersonalBGDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.PersonalBGDesc, patTitle, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.PersonalBGCode)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPersonalBackgroundController.cs::WA_Mst_PersonalBackground_Get — Mst_PersonalBackground",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_PersonalBackground = projected,
            Data = new { Lst_Mst_PersonalBackground = projected, Total = myCount }
        });
    }
}

public class MstPersonalBackgroundSearchReq
{
    public string? PersonalBGCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
