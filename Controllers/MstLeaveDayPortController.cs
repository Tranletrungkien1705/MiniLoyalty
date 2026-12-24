using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstLeaveDayController.cs &amp; MasterData.cs:30323-31520 — Mst_LeaveDay
/// (WA_Mst_LeaveDay_Get / Create / Update / Delete / DeleteMultiple + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstLeaveDayController(AppDbContext db) : ControllerBase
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

    private static object Project(MstLeaveDayEntity x) => new
    {
        x.LeaveDayCodeSys,
        x.NetworkID,
        x.NormalLeaveDay,
        x.MinDevotedYear,
        x.LeaveDaySpecial,
        x.LeaveDayJob,
        x.FlagActive,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_LeaveDay_Get (MasterData.cs:30453)
    [HttpGet("/api/mst-leave-day/get"), HttpPost("/api/mst-leave-day/get"),
     HttpGet("/Mst_LeaveDay/Search"), HttpPost("/Mst_LeaveDay/Search"),
     HttpGet("/Mst_LeaveDay/GetAllActive"), HttpPost("/Mst_LeaveDay/GetAllActive"),
     HttpPost("/MstLeaveDay/WA_Mst_LeaveDay_Get")]
    public async Task<IActionResult> Get([FromBody] MstLeaveDaySearchReq? body = null, [FromQuery] MstLeaveDaySearchReq? query = null)
    {
        var req = body ?? query ?? new MstLeaveDaySearchReq();
        var q = db.MstLeaveDays.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.LeaveDayCodeSys))
        {
            var code = req.LeaveDayCodeSys.Trim();
            q = q.Where(x => x.LeaveDayCodeSys == code);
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
            var kw = req.KeyWord.Trim();
            var pat = LikePat(kw);
            var patRaw = $"%{kw.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            var titleKw = kw.Length > 0 ? char.ToUpperInvariant(kw[0]) + kw[1..] : kw;
            var patTitle = $"%{titleKw.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            if (double.TryParse(kw, out var num))
            {
                q = q.Where(x =>
                    x.NormalLeaveDay == num ||
                    x.MinDevotedYear == num ||
                    EF.Functions.Like(x.LeaveDayCodeSys.ToLower(), pat, "\\") ||
                    (x.Remark != null && (EF.Functions.Like(x.Remark.ToLower(), pat, "\\") || EF.Functions.Like(x.Remark, patTitle, "\\"))));
            }
            else
            {
                q = q.Where(x =>
                    EF.Functions.Like(x.LeaveDayCodeSys.ToLower(), pat, "\\") ||
                    (x.Remark != null && (EF.Functions.Like(x.Remark.ToLower(), pat, "\\") || EF.Functions.Like(x.Remark, patRaw, "\\") || EF.Functions.Like(x.Remark, patTitle, "\\"))));
            }
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.LeaveDayCodeSys)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstLeaveDayController.cs::WA_Mst_LeaveDay_Get — Mst_LeaveDay",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_LeaveDay = projected,
            Data = new { Lst_Mst_LeaveDay = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_LeaveDay_Create (MasterData.cs:30824)
    [HttpPost("/api/mst-leave-day/create"), HttpPost("/Mst_LeaveDay/Create"),
     HttpPost("/MstLeaveDay/WA_Mst_LeaveDay_Create")]
    public async Task<IActionResult> Create([FromBody] MstLeaveDayWriteReq? req)
    {
        var item = req?.Mst_LeaveDay ?? (req != null ? new MstLeaveDayItemReq
        {
            LeaveDayCodeSys = req.LeaveDayCodeSys,
            NetworkID = req.NetworkID,
            NormalLeaveDay = req.NormalLeaveDay,
            MinDevotedYear = req.MinDevotedYear,
            LeaveDaySpecial = req.LeaveDaySpecial,
            LeaveDayJob = req.LeaveDayJob,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.LeaveDayCodeSys?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CreateX_InvalidLeaveDayCodeSys, Message = "Thiếu LeaveDayCodeSys." });

        if (await db.MstLeaveDays.AnyAsync(x => x.LeaveDayCodeSys == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CheckDB_LeaveDayCodeSysExist, Message = $"Cấu hình ngày phép '{code}' đã tồn tại." });

        if (item?.NormalLeaveDay == null || item.NormalLeaveDay < 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CreateX_InvalidNormalLeaveDay, Message = "NormalLeaveDay không hợp lệ." });
        if (item.MinDevotedYear == null || item.MinDevotedYear < 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CreateX_InvalidMinDevotedYear, Message = "MinDevotedYear không hợp lệ." });
        if (item.LeaveDaySpecial == null || item.LeaveDaySpecial < 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CreateX_InvalidLeaveDaySpecial, Message = "LeaveDaySpecial không hợp lệ." });
        if (item.LeaveDayJob == null || item.LeaveDayJob < 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CreateX_InvalidLeaveDayJob, Message = "LeaveDayJob không hợp lệ." });

        var entity = new MstLeaveDayEntity
        {
            LeaveDayCodeSys = code,
            NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item.NetworkID.Trim(),
            NormalLeaveDay = item.NormalLeaveDay.Value,
            MinDevotedYear = item.MinDevotedYear.Value,
            LeaveDaySpecial = item.LeaveDaySpecial.Value,
            LeaveDayJob = item.LeaveDayJob.Value,
            FlagActive = string.IsNullOrWhiteSpace(item.FlagActive) ? "1" : item.FlagActive.Trim(),
            Remark = item.Remark?.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item.LogLUBy)
        };
        db.MstLeaveDays.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstLeaveDayController.cs::WA_Mst_LeaveDay_Create — Mst_LeaveDay",
            Mst_LeaveDay = Project(entity)
        });
    }

    // 3. WA_Mst_LeaveDay_Update (MasterData.cs:31192 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-leave-day/update"), HttpPut("/api/mst-leave-day/update"),
     HttpPost("/Mst_LeaveDay/Update"), HttpPut("/Mst_LeaveDay/Update"),
     HttpPost("/MstLeaveDay/WA_Mst_LeaveDay_Update")]
    public async Task<IActionResult> Update([FromBody] MstLeaveDayWriteReq? req)
    {
        var item = req?.Mst_LeaveDay ?? (req != null ? new MstLeaveDayItemReq
        {
            LeaveDayCodeSys = req.LeaveDayCodeSys,
            NetworkID = req.NetworkID,
            NormalLeaveDay = req.NormalLeaveDay,
            MinDevotedYear = req.MinDevotedYear,
            LeaveDaySpecial = req.LeaveDaySpecial,
            LeaveDayJob = req.LeaveDayJob,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.LeaveDayCodeSys?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CheckDB_LeaveDayCodeSysNotFound, Message = "Thiếu LeaveDayCodeSys." });

        var entity = await db.MstLeaveDays.FirstOrDefaultAsync(x => x.LeaveDayCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CheckDB_LeaveDayCodeSysNotFound, Message = $"Không tìm thấy cấu hình ngày phép '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_LEAVEDAY.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("NormalLeaveDay", item?.NormalLeaveDay))
        {
            if (item?.NormalLeaveDay == null || item.NormalLeaveDay < 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_UpdateX_InvalidNormalLeaveDay, Message = "NormalLeaveDay không hợp lệ." });
            entity.NormalLeaveDay = item.NormalLeaveDay.Value;
        }
        if (ShouldUpd("MinDevotedYear", item?.MinDevotedYear))
        {
            if (item?.MinDevotedYear == null || item.MinDevotedYear < 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_UpdateX_InvalidMinDevotedYear, Message = "MinDevotedYear không hợp lệ." });
            entity.MinDevotedYear = item.MinDevotedYear.Value;
        }
        if (ShouldUpd("LeaveDaySpecial", item?.LeaveDaySpecial))
        {
            if (item?.LeaveDaySpecial == null || item.LeaveDaySpecial < 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_UpdateX_InvalidLeaveDaySpecial, Message = "LeaveDaySpecial không hợp lệ." });
            entity.LeaveDaySpecial = item.LeaveDaySpecial.Value;
        }
        if (ShouldUpd("LeaveDayJob", item?.LeaveDayJob))
        {
            if (item?.LeaveDayJob == null || item.LeaveDayJob < 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_UpdateX_InvalidLeaveDayJob, Message = "LeaveDayJob không hợp lệ." });
            entity.LeaveDayJob = item.LeaveDayJob.Value;
        }
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpd("Remark", item?.Remark))
            entity.Remark = item?.Remark?.Trim();
        if (ShouldUpd("NetworkID", item?.NetworkID) && !string.IsNullOrWhiteSpace(item?.NetworkID))
            entity.NetworkID = item!.NetworkID!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstLeaveDayController.cs::WA_Mst_LeaveDay_Update — Mst_LeaveDay",
            Mst_LeaveDay = Project(entity)
        });
    }

    // 4. WA_Mst_LeaveDay_Delete (MasterData.cs:31447)
    [HttpPost("/api/mst-leave-day/delete"), HttpDelete("/api/mst-leave-day/delete"),
     HttpPost("/Mst_LeaveDay/Delete"),
     HttpPost("/MstLeaveDay/WA_Mst_LeaveDay_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstLeaveDayWriteReq? body = null, [FromQuery] string? leaveDayCodeSys = null)
    {
        var code = (body?.LeaveDayCodeSys ?? body?.Mst_LeaveDay?.LeaveDayCodeSys ?? leaveDayCodeSys)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CheckDB_LeaveDayCodeSysNotFound, Message = "Thiếu LeaveDayCodeSys." });

        var entity = await db.MstLeaveDays.FirstOrDefaultAsync(x => x.LeaveDayCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CheckDB_LeaveDayCodeSysNotFound, Message = $"Không tìm thấy cấu hình ngày phép '{code}'." });

        db.MstLeaveDays.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstLeaveDayController.cs::WA_Mst_LeaveDay_Delete — Mst_LeaveDay",
            LeaveDayCodeSys = code
        });
    }

    // 5. DeleteMultiple
    [HttpPost("/api/mst-leave-day/delete-multiple"), HttpPost("/Mst_LeaveDay/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] MstLeaveDayDeleteMultiReq? req)
    {
        var codes = (req?.LeaveDayCodeSyss ?? req?.Lst_Mst_LeaveDay?.Select(x => x.LeaveDayCodeSys ?? "").ToList() ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (codes.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CheckDB_LeaveDayCodeSysNotFound, Message = "Danh sách LeaveDayCodeSys rỗng." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var rows = await db.MstLeaveDays.Where(x => codes.Contains(x.LeaveDayCodeSys)).ToListAsync();
            if (rows.Count == 0)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_LeaveDay_CheckDB_LeaveDayCodeSysNotFound, Message = "Không tìm thấy cấu hình ngày phép cần xóa." });
            }
            db.MstLeaveDays.RemoveRange(rows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                Success = true,
                Provenance = "port 1:1 MstLeaveDayController.cs::DeleteMultiple — Mst_LeaveDay",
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

public class MstLeaveDaySearchReq
{
    public string? LeaveDayCodeSys { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstLeaveDayWriteReq
{
    public string? LeaveDayCodeSys { get; set; }
    public string? NetworkID { get; set; }
    public double? NormalLeaveDay { get; set; }
    public double? MinDevotedYear { get; set; }
    public double? LeaveDaySpecial { get; set; }
    public double? LeaveDayJob { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstLeaveDayItemReq? Mst_LeaveDay { get; set; }
}

public class MstLeaveDayItemReq
{
    public string? LeaveDayCodeSys { get; set; }
    public string? NetworkID { get; set; }
    public double? NormalLeaveDay { get; set; }
    public double? MinDevotedYear { get; set; }
    public double? LeaveDaySpecial { get; set; }
    public double? LeaveDayJob { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstLeaveDayDeleteMultiReq
{
    public List<string>? LeaveDayCodeSyss { get; set; }
    public List<MstLeaveDayItemReq>? Lst_Mst_LeaveDay { get; set; }
}
