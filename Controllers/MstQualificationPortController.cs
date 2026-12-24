using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstQualificationController.cs &amp; MasterData.cs:36846-37780 — Mst_Qualification
/// (WA_Mst_Qualification_Get / Create / Update / Delete / DeleteMultiple + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstQualificationController(AppDbContext db) : ControllerBase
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

    private static object Project(MstQualificationEntity x) => new
    {
        x.QualificationCode,
        x.NetworkID,
        x.QualificationName,
        x.FlagActive,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_Qualification_Get (MasterData.cs:36846)
    [HttpGet("/api/mst-qualification/get"), HttpPost("/api/mst-qualification/get"),
     HttpGet("/Mst_Qualification/Search"), HttpPost("/Mst_Qualification/Search"),
     HttpGet("/Mst_Qualification/GetAllActive"), HttpPost("/Mst_Qualification/GetAllActive"),
     HttpPost("/MstQualification/WA_Mst_Qualification_Get")]
    public async Task<IActionResult> Get([FromBody] MstQualificationSearchReq? body = null, [FromQuery] MstQualificationSearchReq? query = null)
    {
        var req = body ?? query ?? new MstQualificationSearchReq();
        var q = db.MstQualifications.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.QualificationCode))
        {
            var code = req.QualificationCode.Trim();
            q = q.Where(x => x.QualificationCode == code);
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
            var kwTrim = req.KeyWord.Trim();
            var patRaw = $"%{kwTrim.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            var titleKw = kwTrim.Length > 0 ? char.ToUpperInvariant(kwTrim[0]) + kwTrim[1..] : kwTrim;
            var patTitle = $"%{titleKw.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.QualificationCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.QualificationName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.QualificationName, patRaw, "\\") ||
                EF.Functions.Like(x.QualificationName, patTitle, "\\") ||
                (x.Remark != null && (EF.Functions.Like(x.Remark.ToLower(), pat, "\\") || EF.Functions.Like(x.Remark, patTitle, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.QualificationCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstQualificationController.cs::WA_Mst_Qualification_Get — Mst_Qualification",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Qualification = projected,
            Data = new { Lst_Mst_Qualification = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_Qualification_Create (MasterData.cs:37159)
    [HttpPost("/api/mst-qualification/create"), HttpPost("/Mst_Qualification/Create"),
     HttpPost("/MstQualification/WA_Mst_Qualification_Create")]
    public async Task<IActionResult> Create([FromBody] MstQualificationWriteReq? req)
    {
        var item = req?.Mst_Qualification ?? (req != null ? new MstQualificationItemReq
        {
            QualificationCode = req.QualificationCode,
            NetworkID = req.NetworkID,
            QualificationName = req.QualificationName,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.QualificationCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Qualification_CreateX_InvalidQualificationCode, Message = "Thiếu QualificationCode." });

        if (await db.MstQualifications.AnyAsync(x => x.QualificationCode == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Qualification_CheckDB_QualificationCodeExist, Message = $"Trình độ học vấn '{code}' đã tồn tại." });

        var name = item?.QualificationName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Qualification_CreateX_InvalidQualificationName, Message = "Thiếu QualificationName." });

        var entity = new MstQualificationEntity
        {
            QualificationCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            QualificationName = name,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            Remark = item?.Remark?.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstQualifications.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstQualificationController.cs::WA_Mst_Qualification_Create — Mst_Qualification",
            Mst_Qualification = Project(entity)
        });
    }

    // 3. WA_Mst_Qualification_Update (MasterData.cs:37464 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-qualification/update"), HttpPut("/api/mst-qualification/update"),
     HttpPost("/Mst_Qualification/Update"), HttpPut("/Mst_Qualification/Update"),
     HttpPost("/MstQualification/WA_Mst_Qualification_Update")]
    public async Task<IActionResult> Update([FromBody] MstQualificationWriteReq? req)
    {
        var item = req?.Mst_Qualification ?? (req != null ? new MstQualificationItemReq
        {
            QualificationCode = req.QualificationCode,
            NetworkID = req.NetworkID,
            QualificationName = req.QualificationName,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.QualificationCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Qualification_CheckDB_QualificationCodeNotFound, Message = "Thiếu QualificationCode." });

        var entity = await db.MstQualifications.FirstOrDefaultAsync(x => x.QualificationCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Qualification_CheckDB_QualificationCodeNotFound, Message = $"Không tìm thấy trình độ học vấn '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_QUALIFICATION.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("QualificationName", item?.QualificationName) && item?.QualificationName != null)
        {
            var qn = item.QualificationName.Trim();
            if (string.IsNullOrWhiteSpace(qn))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Qualification_UpdateX_InvalidQualificationName, Message = "QualificationName không được rỗng." });
            entity.QualificationName = qn;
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
            Provenance = "port 1:1 MstQualificationController.cs::WA_Mst_Qualification_Update — Mst_Qualification",
            Mst_Qualification = Project(entity)
        });
    }

    // 4. WA_Mst_Qualification_Delete (MasterData.cs:37716)
    [HttpPost("/api/mst-qualification/delete"), HttpDelete("/api/mst-qualification/delete"),
     HttpPost("/Mst_Qualification/Delete"),
     HttpPost("/MstQualification/WA_Mst_Qualification_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstQualificationWriteReq? body = null, [FromQuery] string? qualificationCode = null)
    {
        var code = (body?.QualificationCode ?? body?.Mst_Qualification?.QualificationCode ?? qualificationCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Qualification_CheckDB_QualificationCodeNotFound, Message = "Thiếu QualificationCode." });

        var entity = await db.MstQualifications.FirstOrDefaultAsync(x => x.QualificationCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Qualification_CheckDB_QualificationCodeNotFound, Message = $"Không tìm thấy trình độ học vấn '{code}'." });

        db.MstQualifications.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstQualificationController.cs::WA_Mst_Qualification_Delete — Mst_Qualification",
            QualificationCode = code
        });
    }

    // 5. DeleteMultiple
    [HttpPost("/api/mst-qualification/delete-multiple"), HttpPost("/Mst_Qualification/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] MstQualificationDeleteMultiReq? req)
    {
        var codes = (req?.QualificationCodes ?? req?.Lst_Mst_Qualification?.Select(x => x.QualificationCode ?? "").ToList() ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (codes.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Qualification_CheckDB_QualificationCodeNotFound, Message = "Danh sách QualificationCode rỗng." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var rows = await db.MstQualifications.Where(x => codes.Contains(x.QualificationCode)).ToListAsync();
            if (rows.Count == 0)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Qualification_CheckDB_QualificationCodeNotFound, Message = "Không tìm thấy trình độ học vấn cần xóa." });
            }
            db.MstQualifications.RemoveRange(rows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                Success = true,
                Provenance = "port 1:1 MstQualificationController.cs::DeleteMultiple — Mst_Qualification",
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

public class MstQualificationSearchReq
{
    public string? QualificationCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstQualificationWriteReq
{
    public string? QualificationCode { get; set; }
    public string? NetworkID { get; set; }
    public string? QualificationName { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstQualificationItemReq? Mst_Qualification { get; set; }
}

public class MstQualificationItemReq
{
    public string? QualificationCode { get; set; }
    public string? NetworkID { get; set; }
    public string? QualificationName { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstQualificationDeleteMultiReq
{
    public List<string>? QualificationCodes { get; set; }
    public List<MstQualificationItemReq>? Lst_Mst_Qualification { get; set; }
}
