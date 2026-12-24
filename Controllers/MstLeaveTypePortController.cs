using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstLeaveTypeController.cs &amp; MasterData.cs:31525-32785 — Mst_LeaveType
/// (WA_Mst_LeaveType_Get / Create / Update / Delete / DeleteMultiple + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstLeaveTypeController(AppDbContext db) : ControllerBase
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

    private static object Project(MstLeaveTypeEntity x) => new
    {
        x.LeaveTypeCode,
        x.NetworkID,
        x.LeaveType,
        x.LeaveTypeDesc,
        x.FlagUnPaid,
        x.FlagInsurance,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_LeaveType_Get (MasterData.cs:31878)
    [HttpGet("/api/mst-leave-type/get"), HttpPost("/api/mst-leave-type/get"),
     HttpGet("/Mst_LeaveType/Search"), HttpPost("/Mst_LeaveType/Search"),
     HttpGet("/Mst_LeaveType/GetAllActive"), HttpPost("/Mst_LeaveType/GetAllActive"),
     HttpPost("/MstLeaveType/WA_Mst_LeaveType_Get")]
    public async Task<IActionResult> Get([FromBody] MstLeaveTypeSearchReq? body = null, [FromQuery] MstLeaveTypeSearchReq? query = null)
    {
        var req = body ?? query ?? new MstLeaveTypeSearchReq();
        var q = db.MstLeaveTypes.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.LeaveTypeCode))
        {
            var code = req.LeaveTypeCode.Trim();
            q = q.Where(x => x.LeaveTypeCode == code);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagUnPaid))
        {
            var fup = req.FlagUnPaid.Trim();
            q = q.Where(x => x.FlagUnPaid == fup);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagInsurance))
        {
            var fi = req.FlagInsurance.Trim();
            q = q.Where(x => x.FlagInsurance == fi);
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
                EF.Functions.Like(x.LeaveTypeCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.LeaveType.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.LeaveType, patRaw, "\\") ||
                (x.LeaveTypeDesc != null && EF.Functions.Like(x.LeaveTypeDesc.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.LeaveTypeCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstLeaveTypeController.cs::WA_Mst_LeaveType_Get — Mst_LeaveType",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_LeaveType = projected,
            Data = new { Lst_Mst_LeaveType = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_LeaveType_Create (MasterData.cs:31970)
    [HttpPost("/api/mst-leave-type/create"), HttpPost("/Mst_LeaveType/Create"),
     HttpPost("/MstLeaveType/WA_Mst_LeaveType_Create")]
    public async Task<IActionResult> Create([FromBody] MstLeaveTypeWriteReq? req)
    {
        var item = req?.Mst_LeaveType ?? (req != null ? new MstLeaveTypeItemReq
        {
            LeaveTypeCode = req.LeaveTypeCode,
            NetworkID = req.NetworkID,
            LeaveType = req.LeaveType,
            LeaveTypeDesc = req.LeaveTypeDesc,
            FlagUnPaid = req.FlagUnPaid,
            FlagInsurance = req.FlagInsurance,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.LeaveTypeCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CreateX_InvalidLeaveTypeCode, Message = "Thiếu LeaveTypeCode." });

        if (await db.MstLeaveTypes.AnyAsync(x => x.LeaveTypeCode == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CheckDB_LeaveTypeCodeExist, Message = $"Loại nghỉ phép '{code}' đã tồn tại." });

        var name = item?.LeaveType?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CreateX_InvalidLeaveType, Message = "Thiếu LeaveType." });

        var flagUnPaid = item?.FlagUnPaid?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(flagUnPaid))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CreateX_InvalidFlagUnPaid, Message = "Thiếu FlagUnPaid." });

        var flagInsurance = item?.FlagInsurance?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(flagInsurance))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CreateX_InvalidFlagInsurance, Message = "Thiếu FlagInsurance." });

        var entity = new MstLeaveTypeEntity
        {
            LeaveTypeCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            LeaveType = name,
            LeaveTypeDesc = item?.LeaveTypeDesc?.Trim(),
            FlagUnPaid = flagUnPaid,
            FlagInsurance = flagInsurance,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstLeaveTypes.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstLeaveTypeController.cs::WA_Mst_LeaveType_Create — Mst_LeaveType",
            Mst_LeaveType = Project(entity)
        });
    }

    // 3. WA_Mst_LeaveType_Update (MasterData.cs:32309 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-leave-type/update"), HttpPut("/api/mst-leave-type/update"),
     HttpPost("/Mst_LeaveType/Update"), HttpPut("/Mst_LeaveType/Update"),
     HttpPost("/MstLeaveType/WA_Mst_LeaveType_Update")]
    public async Task<IActionResult> Update([FromBody] MstLeaveTypeWriteReq? req)
    {
        var item = req?.Mst_LeaveType ?? (req != null ? new MstLeaveTypeItemReq
        {
            LeaveTypeCode = req.LeaveTypeCode,
            NetworkID = req.NetworkID,
            LeaveType = req.LeaveType,
            LeaveTypeDesc = req.LeaveTypeDesc,
            FlagUnPaid = req.FlagUnPaid,
            FlagInsurance = req.FlagInsurance,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.LeaveTypeCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CheckDB_LeaveTypeCodeNotFound, Message = "Thiếu LeaveTypeCode." });

        var entity = await db.MstLeaveTypes.FirstOrDefaultAsync(x => x.LeaveTypeCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CheckDB_LeaveTypeCodeNotFound, Message = $"Không tìm thấy loại nghỉ phép '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_LEAVETYPE.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("LeaveType", item?.LeaveType) && item?.LeaveType != null)
        {
            var lt = item.LeaveType.Trim();
            if (string.IsNullOrWhiteSpace(lt))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_UpdateX_InvalidLeaveType, Message = "LeaveType không được rỗng." });
            entity.LeaveType = lt;
        }
        if (ShouldUpd("LeaveTypeDesc", item?.LeaveTypeDesc))
            entity.LeaveTypeDesc = item?.LeaveTypeDesc?.Trim();
        if (ShouldUpd("FlagUnPaid", item?.FlagUnPaid) && item?.FlagUnPaid != null)
        {
            var fup = item.FlagUnPaid.Trim();
            if (string.IsNullOrWhiteSpace(fup))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_UpdateX_InvalidFlagUnPaid, Message = "FlagUnPaid không được rỗng." });
            entity.FlagUnPaid = fup;
        }
        if (ShouldUpd("FlagInsurance", item?.FlagInsurance) && item?.FlagInsurance != null)
        {
            var fi = item.FlagInsurance.Trim();
            if (string.IsNullOrWhiteSpace(fi))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_UpdateX_InvalidFlagInsurance, Message = "FlagInsurance không được rỗng." });
            entity.FlagInsurance = fi;
        }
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
            Provenance = "port 1:1 MstLeaveTypeController.cs::WA_Mst_LeaveType_Update — Mst_LeaveType",
            Mst_LeaveType = Project(entity)
        });
    }

    // 4. WA_Mst_LeaveType_Delete (MasterData.cs:32659)
    [HttpPost("/api/mst-leave-type/delete"), HttpDelete("/api/mst-leave-type/delete"),
     HttpPost("/Mst_LeaveType/Delete"),
     HttpPost("/MstLeaveType/WA_Mst_LeaveType_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstLeaveTypeWriteReq? body = null, [FromQuery] string? leaveTypeCode = null)
    {
        var code = (body?.LeaveTypeCode ?? body?.Mst_LeaveType?.LeaveTypeCode ?? leaveTypeCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CheckDB_LeaveTypeCodeNotFound, Message = "Thiếu LeaveTypeCode." });

        var entity = await db.MstLeaveTypes.FirstOrDefaultAsync(x => x.LeaveTypeCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CheckDB_LeaveTypeCodeNotFound, Message = $"Không tìm thấy loại nghỉ phép '{code}'." });

        db.MstLeaveTypes.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstLeaveTypeController.cs::WA_Mst_LeaveType_Delete — Mst_LeaveType",
            LeaveTypeCode = code
        });
    }

    // 5. DeleteMultiple
    [HttpPost("/api/mst-leave-type/delete-multiple"), HttpPost("/Mst_LeaveType/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] MstLeaveTypeDeleteMultiReq? req)
    {
        var codes = (req?.LeaveTypeCodes ?? req?.Lst_Mst_LeaveType?.Select(x => x.LeaveTypeCode ?? "").ToList() ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (codes.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CheckDB_LeaveTypeCodeNotFound, Message = "Danh sách LeaveTypeCode rỗng." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var rows = await db.MstLeaveTypes.Where(x => codes.Contains(x.LeaveTypeCode)).ToListAsync();
            if (rows.Count == 0)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveType_CheckDB_LeaveTypeCodeNotFound, Message = "Không tìm thấy loại nghỉ phép cần xóa." });
            }
            db.MstLeaveTypes.RemoveRange(rows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                Success = true,
                Provenance = "port 1:1 MstLeaveTypeController.cs::DeleteMultiple — Mst_LeaveType",
                DeletedCount = rows.Count
            });
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }
}

public class MstLeaveTypeSearchReq
{
    public string? LeaveTypeCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagUnPaid { get; set; }
    public string? FlagInsurance { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstLeaveTypeWriteReq
{
    public string? LeaveTypeCode { get; set; }
    public string? NetworkID { get; set; }
    public string? LeaveType { get; set; }
    public string? LeaveTypeDesc { get; set; }
    public string? FlagUnPaid { get; set; }
    public string? FlagInsurance { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstLeaveTypeItemReq? Mst_LeaveType { get; set; }
}

public class MstLeaveTypeItemReq
{
    public string? LeaveTypeCode { get; set; }
    public string? NetworkID { get; set; }
    public string? LeaveType { get; set; }
    public string? LeaveTypeDesc { get; set; }
    public string? FlagUnPaid { get; set; }
    public string? FlagInsurance { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstLeaveTypeDeleteMultiReq
{
    public List<string>? LeaveTypeCodes { get; set; }
    public List<MstLeaveTypeItemReq>? Lst_Mst_LeaveType { get; set; }
}
