using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstQualificationFormController.cs &amp; MasterData.cs:44031-44409 — Mst_QualificationForm
/// (WA_Mst_QualificationForm_Get / Search / GetAllActive).
/// </summary>
public class MstQualificationFormController(AppDbContext db) : Controller
{
    [HttpGet("/MstQualificationForm")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục Hình thức đào tạo (Mst_QualificationForm)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MstQualificationFormEntity x) => new
    {
        x.QualificationFormCode,
        x.NetworkID,
        x.QualificationFormName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // WA_Mst_QualificationForm_Get (MasterData.cs:44318)
    [HttpGet("/api/mst-qualification-form/get"), HttpPost("/api/mst-qualification-form/get"),
     HttpGet("/Mst_QualificationForm/Search"), HttpPost("/Mst_QualificationForm/Search"),
     HttpGet("/Mst_QualificationForm/GetAllActive"), HttpPost("/Mst_QualificationForm/GetAllActive"),
     HttpPost("/MstQualificationForm/WA_Mst_QualificationForm_Get")]
    public async Task<IActionResult> Get([FromBody] MstQualificationFormSearchReq? body = null, [FromQuery] MstQualificationFormSearchReq? query = null)
    {
        var req = body ?? query ?? new MstQualificationFormSearchReq();
        var q = db.MstQualificationForms.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.QualificationFormCode))
        {
            var code = req.QualificationFormCode.Trim();
            q = q.Where(x => x.QualificationFormCode == code);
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
                EF.Functions.Like(x.QualificationFormCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.QualificationFormName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.QualificationFormName, patRaw, "\\") ||
                EF.Functions.Like(x.QualificationFormName, patTitle, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.QualificationFormCode)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstQualificationFormController.cs::WA_Mst_QualificationForm_Get — Mst_QualificationForm",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_QualificationForm = projected,
            Data = new { Lst_Mst_QualificationForm = projected, Total = myCount }
        });
    }
}

public class MstQualificationFormSearchReq
{
    public string? QualificationFormCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
