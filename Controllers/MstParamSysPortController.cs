using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstParamSysController.cs &amp; Master.Loyalty.cs:12603-12690 — Mst_ParamSys
/// (WA_Mst_ParamSys_Get + Save / Partial PUT Update Ft_Cols_Upd).
/// </summary>
[Authorize]
public class MstParamSysController(AppDbContext db) : ControllerBase
{

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MstParamSysEntity x) => new
    {
        x.ParamCode,
        x.NetworkID,
        x.ParamValue,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_ParamSys_Get (Master.Loyalty.cs:12603)
    [HttpGet("/api/mst-param-sys/get"), HttpPost("/api/mst-param-sys/get"),
     HttpGet("/Mst_ParamSys/Search"), HttpPost("/Mst_ParamSys/Search"),
     HttpGet("/Mst_ParamSys/GetAllActive"), HttpPost("/Mst_ParamSys/GetAllActive"),
     HttpGet("/Mst_ParamSys/GetByParamCode"), HttpPost("/Mst_ParamSys/GetByParamCode"),
     HttpPost("/MstParamSys/WA_Mst_ParamSys_Get")]
    public async Task<IActionResult> Get([FromBody] MstParamSysSearchReq? body = null, [FromQuery] MstParamSysSearchReq? query = null)
    {
        var req = body ?? query ?? new MstParamSysSearchReq();
        var q = db.MstParamSyss.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.ParamCode))
        {
            var pc = req.ParamCode.Trim();
            q = q.Where(x => x.ParamCode == pc);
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
                EF.Functions.Like(x.ParamCode.ToLower(), pat, "\\") ||
                (x.ParamValue != null && (EF.Functions.Like(x.ParamValue.ToLower(), pat, "\\") || EF.Functions.Like(x.ParamValue, patRaw, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.ParamCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstParamSysController.cs::WA_Mst_ParamSys_Get — Mst_ParamSys",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_ParamSys = projected,
            Data = new { Lst_Mst_ParamSys = projected, Total = myCount }
        });
    }

    // 2. Save (Create/Upsert)
    [HttpPost("/api/mst-param-sys/save"), HttpPost("/Mst_ParamSys/Save")]
    public async Task<IActionResult> Save([FromBody] MstParamSysWriteReq? req)
    {
        var item = req?.Mst_ParamSys ?? (req != null ? new MstParamSysItemReq
        {
            ParamCode = req.ParamCode,
            NetworkID = req.NetworkID,
            ParamValue = req.ParamValue,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.ParamCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_ParamSys_Get, Message = "Thiếu ParamCode." });

        var now = NowUtc();
        var actor = Actor(req?.WAUserCode ?? item?.LogLUBy);
        var entity = await db.MstParamSyss.FirstOrDefaultAsync(x => x.ParamCode == code);
        if (entity == null)
        {
            entity = new MstParamSysEntity
            {
                ParamCode = code,
                NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
                ParamValue = item?.ParamValue?.Trim() ?? "",
                FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.MstParamSyss.Add(entity);
        }
        else
        {
            if (item?.ParamValue != null) entity.ParamValue = item.ParamValue.Trim();
            if (!string.IsNullOrWhiteSpace(item?.FlagActive)) entity.FlagActive = item!.FlagActive!.Trim();
            entity.LogLUDTimeUTC = now;
            entity.LogLUBy = actor;
        }
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstParamSysController.cs::Save — Mst_ParamSys",
            Mst_ParamSys = Project(entity)
        });
    }

    // 3. Partial PUT Update (Ft_Cols_Upd)
    [HttpPost("/api/mst-param-sys/update"), HttpPut("/api/mst-param-sys/update"),
     HttpPost("/Mst_ParamSys/Update"), HttpPut("/Mst_ParamSys/Update")]
    public async Task<IActionResult> Update([FromBody] MstParamSysWriteReq? req)
    {
        var item = req?.Mst_ParamSys ?? (req != null ? new MstParamSysItemReq
        {
            ParamCode = req.ParamCode,
            NetworkID = req.NetworkID,
            ParamValue = req.ParamValue,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.ParamCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_ParamSys_Get, Message = "Thiếu ParamCode." });

        var entity = await db.MstParamSyss.FirstOrDefaultAsync(x => x.ParamCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ParamSys_Get, Message = $"Không tìm thấy tham số '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpdate(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_PARAMSYS.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpdate("ParamValue", item?.ParamValue) && item?.ParamValue != null)
            entity.ParamValue = item.ParamValue.Trim();
        if (ShouldUpdate("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstParamSysController.cs::Update — Mst_ParamSys",
            Mst_ParamSys = Project(entity)
        });
    }
}

public class MstParamSysSearchReq
{
    public string? ParamCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstParamSysWriteReq
{
    public string? ParamCode { get; set; }
    public string? NetworkID { get; set; }
    public string? ParamValue { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstParamSysItemReq? Mst_ParamSys { get; set; }
}

public class MstParamSysItemReq
{
    public string? ParamCode { get; set; }
    public string? NetworkID { get; set; }
    public string? ParamValue { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
