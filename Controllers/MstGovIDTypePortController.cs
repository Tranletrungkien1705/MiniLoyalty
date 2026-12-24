using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstGovIDTypeController.cs &amp; Master.cs:32284-32600 — Mst_GovIDType
/// (WA_Mst_GovIDType_Get + WebAPI Search/GetByGovIDType/GetAllActive/Create/Update/Delete + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstGovIDTypeController(AppDbContext db) : ControllerBase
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

    private static object Project(MstGovIDTypeEntity x) => new
    {
        x.GovIDType,
        x.NetworkID,
        x.GovIDTypeName,
        x.Remark,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_GovIDType_Get (Master.cs:32284)
    [HttpGet("/api/mst-gov-id-type/get"), HttpPost("/api/mst-gov-id-type/get"),
     HttpGet("/Mst_GovIDType/Search"), HttpPost("/Mst_GovIDType/Search"),
     HttpGet("/Mst_GovIDType/GetByGovIDType"), HttpPost("/Mst_GovIDType/GetByGovIDType"),
     HttpGet("/Mst_GovIDType/GetAllActive"), HttpPost("/Mst_GovIDType/GetAllActive"),
     HttpPost("/MstGovIDType/WA_Mst_GovIDType_Get")]
    public async Task<IActionResult> Get([FromBody] MstGovIDTypeSearchReq? body = null, [FromQuery] MstGovIDTypeSearchReq? query = null)
    {
        var req = body ?? query ?? new MstGovIDTypeSearchReq();
        var q = db.MstGovIDTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.GovIDType))
        {
            var code = req.GovIDType.Trim();
            q = q.Where(x => x.GovIDType == code);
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
                EF.Functions.Like(x.GovIDType.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.GovIDTypeName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.GovIDTypeName, patRaw, "\\") ||
                (x.Remark != null && EF.Functions.Like(x.Remark.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.GovIDType)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstGovIDTypeController.cs::WA_Mst_GovIDType_Get — Mst_GovIDType",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_GovIDType = projected,
            Data = new { Lst_Mst_GovIDType = projected, Total = myCount }
        });
    }

    // 2. Create (WebAPI Mst_GovIDType/Create)
    [HttpPost("/api/mst-gov-id-type/create"), HttpPost("/Mst_GovIDType/Create")]
    public async Task<IActionResult> Create([FromBody] MstGovIDTypeWriteReq? req)
    {
        var item = req?.Mst_GovIDType ?? (req != null ? new MstGovIDTypeItemReq
        {
            GovIDType = req.GovIDType,
            NetworkID = req.NetworkID,
            GovIDTypeName = req.GovIDTypeName,
            Remark = req.Remark,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.GovIDType?.Trim() ?? "";
        var name = item?.GovIDTypeName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovIDType_Get, Message = "Thiếu GovIDType hoặc GovIDTypeName." });

        if (await db.MstGovIDTypes.AnyAsync(x => x.GovIDType == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovIDType_CheckDB_GovIDTypeExist, Message = $"Loại giấy tờ '{code}' đã tồn tại." });

        var entity = new MstGovIDTypeEntity
        {
            GovIDType = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            GovIDTypeName = name,
            Remark = item?.Remark?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstGovIDTypes.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstGovIDTypeController.cs::Create — Mst_GovIDType",
            Mst_GovIDType = Project(entity)
        });
    }

    // 3. Update (WebAPI Mst_GovIDType/Update — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-gov-id-type/update"), HttpPut("/api/mst-gov-id-type/update"),
     HttpPost("/Mst_GovIDType/Update"), HttpPut("/Mst_GovIDType/Update")]
    public async Task<IActionResult> Update([FromBody] MstGovIDTypeWriteReq? req)
    {
        var item = req?.Mst_GovIDType ?? (req != null ? new MstGovIDTypeItemReq
        {
            GovIDType = req.GovIDType,
            NetworkID = req.NetworkID,
            GovIDTypeName = req.GovIDTypeName,
            Remark = req.Remark,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.GovIDType?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovIDType_CheckDB_GovIDTypeNotFound, Message = "Thiếu GovIDType." });

        var entity = await db.MstGovIDTypes.FirstOrDefaultAsync(x => x.GovIDType == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovIDType_CheckDB_GovIDTypeNotFound, Message = $"Không tìm thấy loại giấy tờ '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_GOVIDTYPE.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("GovIDTypeName", item?.GovIDTypeName) && item?.GovIDTypeName != null)
        {
            var name = item.GovIDTypeName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovIDType_Get, Message = "GovIDTypeName không được rỗng." });
            entity.GovIDTypeName = name;
        }
        if (ShouldUpd("Remark", item?.Remark))
            entity.Remark = item?.Remark?.Trim();
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpd("NetworkID", item?.NetworkID) && !string.IsNullOrWhiteSpace(item?.NetworkID))
            entity.NetworkID = item!.NetworkID!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstGovIDTypeController.cs::Update — Mst_GovIDType",
            Mst_GovIDType = Project(entity)
        });
    }

    // 4. Delete (WebAPI Mst_GovIDType/Delete)
    [HttpPost("/api/mst-gov-id-type/delete"), HttpDelete("/api/mst-gov-id-type/delete"),
     HttpPost("/Mst_GovIDType/Delete")]
    public async Task<IActionResult> Delete([FromBody] MstGovIDTypeWriteReq? body = null, [FromQuery] string? govIDType = null)
    {
        var code = (body?.GovIDType ?? body?.Mst_GovIDType?.GovIDType ?? govIDType)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovIDType_CheckDB_GovIDTypeNotFound, Message = "Thiếu GovIDType." });

        var entity = await db.MstGovIDTypes.FirstOrDefaultAsync(x => x.GovIDType == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovIDType_CheckDB_GovIDTypeNotFound, Message = $"Không tìm thấy loại giấy tờ '{code}'." });

        db.MstGovIDTypes.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Provenance = "port 1:1 MstGovIDTypeController.cs::Delete — Mst_GovIDType", GovIDType = code });
    }
}

public class MstGovIDTypeSearchReq
{
    public string? GovIDType { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstGovIDTypeWriteReq
{
    public string? GovIDType { get; set; }
    public string? NetworkID { get; set; }
    public string? GovIDTypeName { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstGovIDTypeItemReq? Mst_GovIDType { get; set; }
}

public class MstGovIDTypeItemReq
{
    public string? GovIDType { get; set; }
    public string? NetworkID { get; set; }
    public string? GovIDTypeName { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
