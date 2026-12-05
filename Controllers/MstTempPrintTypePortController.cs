using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstTempPrintTypeController.cs &amp; MasterData.cs:45736-46050 — Mst_TempPrintType
/// (WA_Mst_TempPrintType_Get / Search / GetAllActive).
/// </summary>
public class MstTempPrintTypeController(AppDbContext db) : Controller
{
    [HttpGet("/MstTempPrintType")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục Loại mẫu in (Mst_TempPrintType)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MstTempPrintTypeEntity x) => new
    {
        x.TempPrintType,
        x.NetworkID,
        x.TempPrintName,
        x.Remark,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // WA_Mst_TempPrintType_Get (MasterData.cs:45736, order by TempPrintType desc)
    [HttpGet("/api/mst-temp-print-type/get"), HttpPost("/api/mst-temp-print-type/get"),
     HttpGet("/Mst_TempPrintType/Search"), HttpPost("/Mst_TempPrintType/Search"),
     HttpGet("/Mst_TempPrintType/GetAllActive"), HttpPost("/Mst_TempPrintType/GetAllActive"),
     HttpPost("/MstTempPrintType/WA_Mst_TempPrintType_Get")]
    public async Task<IActionResult> Get([FromBody] MstTempPrintTypeSearchReq? body = null, [FromQuery] MstTempPrintTypeSearchReq? query = null)
    {
        var req = body ?? query ?? new MstTempPrintTypeSearchReq();
        var q = db.MstTempPrintTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.TempPrintType))
        {
            var t = req.TempPrintType.Trim();
            q = q.Where(x => x.TempPrintType == t);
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
                EF.Functions.Like(x.TempPrintType.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.TempPrintName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.TempPrintName, patRaw, "\\") ||
                (x.Remark != null && EF.Functions.Like(x.Remark.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderByDescending(x => x.TempPrintType)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstTempPrintTypeController.cs::WA_Mst_TempPrintType_Get — Mst_TempPrintType",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_TempPrintType = projected,
            Data = new { Lst_Mst_TempPrintType = projected, Total = myCount }
        });
    }
}

public class MstTempPrintTypeSearchReq
{
    public string? TempPrintType { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
