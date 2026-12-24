using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// Port 1:1 MstNNTTypeController.cs — Mst_NNTType (Loại hình Đơn vị / NNT + WA_RptSv_Mst_NNTType_Get).
/// </summary>
[Authorize]
public class MstNNTTypeController(AppDbContext db) : ControllerBase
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

    private static object Project(MstNNTTypeEntity x) => new
    {
        x.NNTType,
        x.NNTTypeName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    [HttpGet("/api/mst-nnt-type/get"), HttpPost("/api/mst-nnt-type/get"),
     HttpGet("/Mst_NNTType/Search"), HttpPost("/Mst_NNTType/Search"),
     HttpGet("/Mst_NNTType/GetAllActive"), HttpPost("/Mst_NNTType/GetAllActive"),
     HttpPost("/MstNNTType/WA_Mst_NNTType_Get"), HttpPost("/MstNNTType/WA_RptSv_Mst_NNTType_Get")]
    public async Task<IActionResult> Get([FromBody] MstNNTTypeSearchReq? body = null, [FromQuery] MstNNTTypeSearchReq? query = null)
    {
        var req = body ?? query ?? new MstNNTTypeSearchReq();
        var q = db.MstNNTTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.NNTType))
        {
            var code = req.NNTType.Trim();
            q = q.Where(x => x.NNTType == code);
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
                EF.Functions.Like(x.NNTType.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.NNTTypeName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.NNTTypeName, patRaw, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.NNTType)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_NNTType = projected,
            Data = new { Lst_Mst_NNTType = projected, Total = myCount }
        });
    }

    [HttpPost("/api/mst-nnt-type/create"), HttpPost("/Mst_NNTType/Create"),
     HttpPost("/MstNNTType/WA_Mst_NNTType_Create"), HttpPost("/MstNNTType/WA_RptSv_Mst_NNTType_Create")]
    public async Task<IActionResult> Create([FromBody] MstNNTTypeWriteReq? req)
    {
        var item = req?.Mst_NNTType ?? (req != null ? new MstNNTTypeItemReq
        {
            NNTType = req.NNTType,
            NNTTypeName = req.NNTTypeName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.NNTType?.Trim() ?? "";
        var name = item?.NNTTypeName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNTType_Get, Message = "Thiếu NNTType hoặc NNTTypeName." });

        if (await db.MstNNTTypes.AnyAsync(x => x.NNTType == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNTType_CheckDB_NNTTypeExist, Message = $"Loại hình NNT '{code}' đã tồn tại." });

        var entity = new MstNNTTypeEntity
        {
            NNTType = code,
            NNTTypeName = name,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstNNTTypes.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Mst_NNTType = Project(entity) });
    }

    [HttpPost("/api/mst-nnt-type/update"), HttpPut("/api/mst-nnt-type/update"),
     HttpPost("/Mst_NNTType/Update"), HttpPut("/Mst_NNTType/Update"),
     HttpPost("/MstNNTType/WA_Mst_NNTType_Update"), HttpPost("/MstNNTType/WA_RptSv_Mst_NNTType_Update")]
    public async Task<IActionResult> Update([FromBody] MstNNTTypeWriteReq? req)
    {
        var item = req?.Mst_NNTType ?? (req != null ? new MstNNTTypeItemReq
        {
            NNTType = req.NNTType,
            NNTTypeName = req.NNTTypeName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.NNTType?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNTType_CheckDB_NNTTypeNotFound, Message = "Thiếu NNTType." });

        var entity = await db.MstNNTTypes.FirstOrDefaultAsync(x => x.NNTType == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNTType_CheckDB_NNTTypeNotFound, Message = $"Không tìm thấy loại hình NNT '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_NNTTYPE.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("NNTTypeName", item?.NNTTypeName) && item?.NNTTypeName != null)
        {
            var name = item.NNTTypeName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNTType_Get, Message = "NNTTypeName không được rỗng." });
            entity.NNTTypeName = name;
        }
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Mst_NNTType = Project(entity) });
    }

    [HttpPost("/api/mst-nnt-type/delete"), HttpDelete("/api/mst-nnt-type/delete"),
     HttpPost("/Mst_NNTType/Delete"),
     HttpPost("/MstNNTType/WA_Mst_NNTType_Delete"), HttpPost("/MstNNTType/WA_RptSv_Mst_NNTType_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstNNTTypeWriteReq? body = null, [FromQuery] string? nntType = null)
    {
        var code = (body?.NNTType ?? body?.Mst_NNTType?.NNTType ?? nntType)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNTType_CheckDB_NNTTypeNotFound, Message = "Thiếu NNTType." });

        var entity = await db.MstNNTTypes.FirstOrDefaultAsync(x => x.NNTType == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNTType_CheckDB_NNTTypeNotFound, Message = $"Không tìm thấy loại hình NNT '{code}'." });

        db.MstNNTTypes.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, NNTType = code });
    }
}

public class MstNNTTypeSearchReq
{
    public string? NNTType { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstNNTTypeWriteReq
{
    public string? NNTType { get; set; }
    public string? NNTTypeName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstNNTTypeItemReq? Mst_NNTType { get; set; }
}

public class MstNNTTypeItemReq
{
    public string? NNTType { get; set; }
    public string? NNTTypeName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
