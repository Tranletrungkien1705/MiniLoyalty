using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstGradeController.cs &amp; MasterData.cs:35191-36380 — Mst_Grade
/// (WA_Mst_Grade_Get / Create / Update / Delete / DeleteMultiple + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstGradeController(AppDbContext db) : ControllerBase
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

    private static object Project(MstGradeEntity x) => new
    {
        x.GradeCode,
        x.NetworkID,
        x.GradeName,
        x.GradeDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_Grade_Get (MasterData.cs:35544)
    [HttpGet("/api/mst-grade/get"), HttpPost("/api/mst-grade/get"),
     HttpGet("/Mst_Grade/Search"), HttpPost("/Mst_Grade/Search"),
     HttpGet("/Mst_Grade/GetAllActive"), HttpPost("/Mst_Grade/GetAllActive"),
     HttpPost("/MstGrade/WA_Mst_Grade_Get")]
    public async Task<IActionResult> Get([FromBody] MstGradeSearchReq? body = null, [FromQuery] MstGradeSearchReq? query = null)
    {
        var req = body ?? query ?? new MstGradeSearchReq();
        var q = db.MstGrades.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.GradeCode))
        {
            var gc = req.GradeCode.Trim();
            q = q.Where(x => x.GradeCode == gc);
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
                EF.Functions.Like(x.GradeCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.GradeName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.GradeName, patRaw, "\\") ||
                (x.GradeDesc != null && EF.Functions.Like(x.GradeDesc.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.GradeCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstGradeController.cs::WA_Mst_Grade_Get — Mst_Grade",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Grade = projected,
            Data = new { Lst_Mst_Grade = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_Grade_Create (MasterData.cs:35636)
    [HttpPost("/api/mst-grade/create"), HttpPost("/Mst_Grade/Create"),
     HttpPost("/MstGrade/WA_Mst_Grade_Create")]
    public async Task<IActionResult> Create([FromBody] MstGradeWriteReq? req)
    {
        var item = req?.Mst_Grade ?? (req != null ? new MstGradeItemReq
        {
            GradeCode = req.GradeCode,
            NetworkID = req.NetworkID,
            GradeName = req.GradeName,
            GradeDesc = req.GradeDesc,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.GradeCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Grade_CreateX_InvalidGradeCode, Message = "Thiếu GradeCode." });

        if (await db.MstGrades.AnyAsync(x => x.GradeCode == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Grade_CheckDB_GradeCodeExist, Message = $"Trình độ '{code}' đã tồn tại." });

        var name = item?.GradeName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Grade_CreateX_InvalidGradeName, Message = "Thiếu GradeName." });

        var entity = new MstGradeEntity
        {
            GradeCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            GradeName = name,
            GradeDesc = item?.GradeDesc?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstGrades.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstGradeController.cs::WA_Mst_Grade_Create — Mst_Grade",
            Mst_Grade = Project(entity)
        });
    }

    // 3. WA_Mst_Grade_Update (MasterData.cs:35935 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-grade/update"), HttpPut("/api/mst-grade/update"),
     HttpPost("/Mst_Grade/Update"), HttpPut("/Mst_Grade/Update"),
     HttpPost("/MstGrade/WA_Mst_Grade_Update")]
    public async Task<IActionResult> Update([FromBody] MstGradeWriteReq? req)
    {
        var item = req?.Mst_Grade ?? (req != null ? new MstGradeItemReq
        {
            GradeCode = req.GradeCode,
            NetworkID = req.NetworkID,
            GradeName = req.GradeName,
            GradeDesc = req.GradeDesc,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.GradeCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Grade_CheckDB_GradeCodeNotFound, Message = "Thiếu GradeCode." });

        var entity = await db.MstGrades.FirstOrDefaultAsync(x => x.GradeCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Grade_CheckDB_GradeCodeNotFound, Message = $"Không tìm thấy trình độ '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_GRADE.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("GradeName", item?.GradeName) && item?.GradeName != null)
        {
            var name = item.GradeName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Grade_UpdateX_InvalidGradeName, Message = "GradeName không được rỗng." });
            entity.GradeName = name;
        }
        if (ShouldUpd("GradeDesc", item?.GradeDesc))
            entity.GradeDesc = item?.GradeDesc?.Trim();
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
            Provenance = "port 1:1 MstGradeController.cs::WA_Mst_Grade_Update — Mst_Grade",
            Mst_Grade = Project(entity)
        });
    }

    // 4. WA_Mst_Grade_Delete (MasterData.cs:36243)
    [HttpPost("/api/mst-grade/delete"), HttpDelete("/api/mst-grade/delete"),
     HttpPost("/Mst_Grade/Delete"),
     HttpPost("/MstGrade/WA_Mst_Grade_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstGradeWriteReq? body = null, [FromQuery] string? gradeCode = null)
    {
        var code = (body?.GradeCode ?? body?.Mst_Grade?.GradeCode ?? gradeCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Grade_CheckDB_GradeCodeNotFound, Message = "Thiếu GradeCode." });

        var entity = await db.MstGrades.FirstOrDefaultAsync(x => x.GradeCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Grade_CheckDB_GradeCodeNotFound, Message = $"Không tìm thấy trình độ '{code}'." });

        db.MstGrades.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstGradeController.cs::WA_Mst_Grade_Delete — Mst_Grade",
            GradeCode = code
        });
    }

    // 5. DeleteMultiple
    [HttpPost("/api/mst-grade/delete-multiple"), HttpPost("/Mst_Grade/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] MstGradeDeleteMultiReq? req)
    {
        var codes = (req?.GradeCodes ?? req?.Lst_Mst_Grade?.Select(x => x.GradeCode ?? "").ToList() ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (codes.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Grade_CheckDB_GradeCodeNotFound, Message = "Danh sách GradeCode rỗng." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var rows = await db.MstGrades.Where(x => codes.Contains(x.GradeCode)).ToListAsync();
            if (rows.Count == 0)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Grade_CheckDB_GradeCodeNotFound, Message = "Không tìm thấy trình độ cần xóa." });
            }
            db.MstGrades.RemoveRange(rows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                Success = true,
                Provenance = "port 1:1 MstGradeController.cs::DeleteMultiple — Mst_Grade",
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

public class MstGradeSearchReq
{
    public string? GradeCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstGradeWriteReq
{
    public string? GradeCode { get; set; }
    public string? NetworkID { get; set; }
    public string? GradeName { get; set; }
    public string? GradeDesc { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstGradeItemReq? Mst_Grade { get; set; }
}

public class MstGradeItemReq
{
    public string? GradeCode { get; set; }
    public string? NetworkID { get; set; }
    public string? GradeName { get; set; }
    public string? GradeDesc { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstGradeDeleteMultiReq
{
    public List<string>? GradeCodes { get; set; }
    public List<MstGradeItemReq>? Lst_Mst_Grade { get; set; }
}
