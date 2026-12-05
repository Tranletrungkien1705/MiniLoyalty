using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 SysObjectController.cs &amp; System.cs:14832-15260 — Sys_Object
/// (WA_Sys_Object_Get / GetAllMenuActive / GetAllMenuButtonActive / GetFunctionActive / GetFunctionByObjectCode).
/// </summary>
public class SysObjectController(AppDbContext db) : Controller
{
    [HttpGet("/SysObject")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục Đối tượng phân quyền (Sys_Object)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(SysObjectEntity x) => new
    {
        x.ObjectCode,
        x.NetworkID,
        x.ObjectName,
        x.ServiceCode,
        x.ObjectType,
        x.FlagExecModal,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // WA_Sys_Object_Get (System.cs:15100)
    [HttpGet("/api/sys-object/get"), HttpPost("/api/sys-object/get"),
     HttpGet("/Sys_Object/Get"), HttpPost("/Sys_Object/Get"),
     HttpGet("/Sys_Object/GetAllMenuActive"), HttpPost("/Sys_Object/GetAllMenuActive"),
     HttpGet("/Sys_Object/GetAllMenuButtonActive"), HttpPost("/Sys_Object/GetAllMenuButtonActive"),
     HttpGet("/Sys_Object/GetFunctionActive"), HttpPost("/Sys_Object/GetFunctionActive"),
     HttpGet("/Sys_Object/GetFunctionByObjectCode"), HttpPost("/Sys_Object/GetFunctionByObjectCode"),
     HttpGet("/Sys_Object/GetAllFunctionBy_ObjectCode"), HttpPost("/Sys_Object/GetAllFunctionBy_ObjectCode"),
     HttpPost("/SysObject/WA_Sys_Object_Get")]
    public async Task<IActionResult> Get([FromBody] SysObjectSearchReq? body = null, [FromQuery] SysObjectSearchReq? query = null)
    {
        var req = body ?? query ?? new SysObjectSearchReq();
        var q = db.SysObjects.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.ObjectCode))
        {
            var oc = req.ObjectCode.Trim();
            q = q.Where(x => x.ObjectCode == oc);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
        }
        if (!string.IsNullOrWhiteSpace(req.ServiceCode))
        {
            var sc = req.ServiceCode.Trim();
            q = q.Where(x => x.ServiceCode == sc);
        }
        if (!string.IsNullOrWhiteSpace(req.ObjectType))
        {
            var types = req.ObjectType.Replace("'", "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (types.Count > 0) q = q.Where(x => types.Contains(x.ObjectType));
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flags = req.FlagActive.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (flags.Count > 0) q = q.Where(x => flags.Contains(x.FlagActive));
        }
        var kw = !string.IsNullOrWhiteSpace(req.KeyWord) ? req.KeyWord : req.ObjectName;
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var pat = LikePat(kw);
            var patRaw = $"%{kw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.ObjectCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ObjectName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ObjectName, patRaw, "\\") ||
                EF.Functions.Like(x.ServiceCode.ToLower(), pat, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.ObjectCode)
            .Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 SysObjectController.cs::WA_Sys_Object_Get — Sys_Object",
            MySummaryTable = new { MyCount = myCount },
            Lst_Sys_Object = projected,
            Data = new { Lst_Sys_Object = projected, Total = myCount }
        });
    }
}

public class SysObjectSearchReq
{
    public string? ObjectCode { get; set; }
    public string? NetworkID { get; set; }
    public string? ObjectName { get; set; }
    public string? ServiceCode { get; set; }
    public string? ObjectType { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}
