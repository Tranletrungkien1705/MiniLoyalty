using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstGenderController.cs &amp; MasterData.cs:29670-30110 — Mst_Gender
/// (WA_Mst_Gender_Get / Search / GetAllActive).
/// </summary>
public class MstGenderController(AppDbContext db) : Controller
{
    [HttpGet("/MstGender")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục Giới tính (Mst_Gender)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MstGenderEntity x) => new
    {
        x.GenderCode,
        x.NetworkID,
        x.OrgID,
        x.Gender,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // WA_Mst_Gender_Get (MasterData.cs:29670)
    [HttpGet("/api/mst-gender/get"), HttpPost("/api/mst-gender/get"),
     HttpGet("/Mst_Gender/Search"), HttpPost("/Mst_Gender/Search"),
     HttpGet("/Mst_Gender/GetAllActive"), HttpPost("/Mst_Gender/GetAllActive"),
     HttpPost("/MstGender/WA_Mst_Gender_Get")]
    public async Task<IActionResult> Get([FromBody] MstGenderSearchReq? body = null, [FromQuery] MstGenderSearchReq? query = null)
    {
        var req = body ?? query ?? new MstGenderSearchReq();
        var q = db.MstGenders.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.GenderCode))
        {
            var gc = req.GenderCode.Trim();
            q = q.Where(x => x.GenderCode == gc);
        }
        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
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
            var patRaw = $"%{req.KeyWord.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.GenderCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.Gender.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.Gender, patRaw, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.GenderCode)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstGenderController.cs::WA_Mst_Gender_Get — Mst_Gender",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Gender = projected,
            Data = new { Lst_Mst_Gender = projected, Total = myCount }
        });
    }
}

public class MstGenderSearchReq
{
    public string? GenderCode { get; set; }
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
