using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstDisciplineController.cs &amp; MasterData.cs:34241-35170 — Mst_Discipline
/// (WA_Mst_Discipline_Get / Create / Update / Delete / DeleteMultiple + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstDisciplineController(AppDbContext db) : ControllerBase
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

    private static object Project(MstDisciplineEntity x) => new
    {
        x.DisciplineCode,
        x.NetworkID,
        x.DisciplineName,
        x.DisciplineDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_Discipline_Get (MasterData.cs:34241)
    [HttpGet("/api/mst-discipline/get"), HttpPost("/api/mst-discipline/get"),
     HttpGet("/Mst_Discipline/Search"), HttpPost("/Mst_Discipline/Search"),
     HttpGet("/Mst_Discipline/GetByDisciplineCode"), HttpPost("/Mst_Discipline/GetByDisciplineCode"),
     HttpGet("/Mst_Discipline/GetAllActive"), HttpPost("/Mst_Discipline/GetAllActive"),
     HttpPost("/MstDiscipline/WA_Mst_Discipline_Get")]
    public async Task<IActionResult> Get([FromBody] MstDisciplineSearchReq? body = null, [FromQuery] MstDisciplineSearchReq? query = null)
    {
        var req = body ?? query ?? new MstDisciplineSearchReq();
        var q = db.MstDisciplines.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.DisciplineCode))
        {
            var code = req.DisciplineCode.Trim();
            q = q.Where(x => x.DisciplineCode == code);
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
                EF.Functions.Like(x.DisciplineCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.DisciplineName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.DisciplineName, patRaw, "\\") ||
                EF.Functions.Like(x.DisciplineName, patTitle, "\\") ||
                (x.DisciplineDesc != null && (EF.Functions.Like(x.DisciplineDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.DisciplineDesc, patTitle, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.DisciplineCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstDisciplineController.cs::WA_Mst_Discipline_Get — Mst_Discipline",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Discipline = projected,
            Data = new { Lst_Mst_Discipline = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_Discipline_Create (MasterData.cs:34555)
    [HttpPost("/api/mst-discipline/create"), HttpPost("/Mst_Discipline/Create"),
     HttpPost("/MstDiscipline/WA_Mst_Discipline_Create")]
    public async Task<IActionResult> Create([FromBody] MstDisciplineWriteReq? req)
    {
        var item = req?.Mst_Discipline ?? (req != null ? new MstDisciplineItemReq
        {
            DisciplineCode = req.DisciplineCode,
            NetworkID = req.NetworkID,
            DisciplineName = req.DisciplineName,
            DisciplineDesc = req.DisciplineDesc,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.DisciplineCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Discipline_CreateX_InvalidDisciplineCode, Message = "Thiếu DisciplineCode." });

        if (await db.MstDisciplines.AnyAsync(x => x.DisciplineCode == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Discipline_CheckDB_DisciplineCodeExist, Message = $"Hình thức kỷ luật '{code}' đã tồn tại." });

        var name = item?.DisciplineName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Discipline_CreateX_InvalidDisciplineName, Message = "Thiếu DisciplineName." });

        var entity = new MstDisciplineEntity
        {
            DisciplineCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            DisciplineName = name,
            DisciplineDesc = item?.DisciplineDesc?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstDisciplines.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstDisciplineController.cs::WA_Mst_Discipline_Create — Mst_Discipline",
            Mst_Discipline = Project(entity)
        });
    }

    // 3. WA_Mst_Discipline_Update (MasterData.cs:34861 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-discipline/update"), HttpPut("/api/mst-discipline/update"),
     HttpPost("/Mst_Discipline/Update"), HttpPut("/Mst_Discipline/Update"),
     HttpPost("/MstDiscipline/WA_Mst_Discipline_Update")]
    public async Task<IActionResult> Update([FromBody] MstDisciplineWriteReq? req)
    {
        var item = req?.Mst_Discipline ?? (req != null ? new MstDisciplineItemReq
        {
            DisciplineCode = req.DisciplineCode,
            NetworkID = req.NetworkID,
            DisciplineName = req.DisciplineName,
            DisciplineDesc = req.DisciplineDesc,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.DisciplineCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Discipline_CheckDB_DisciplineCodeNotFound, Message = "Thiếu DisciplineCode." });

        var entity = await db.MstDisciplines.FirstOrDefaultAsync(x => x.DisciplineCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Discipline_CheckDB_DisciplineCodeNotFound, Message = $"Không tìm thấy hình thức kỷ luật '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_DISCIPLINE.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("DisciplineName", item?.DisciplineName) && item?.DisciplineName != null)
        {
            var dn = item.DisciplineName.Trim();
            if (string.IsNullOrWhiteSpace(dn))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Discipline_UpdateX_InvalidDisciplineName, Message = "DisciplineName không được rỗng." });
            entity.DisciplineName = dn;
        }
        if (ShouldUpd("DisciplineDesc", item?.DisciplineDesc))
            entity.DisciplineDesc = item?.DisciplineDesc?.Trim();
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
            Provenance = "port 1:1 MstDisciplineController.cs::WA_Mst_Discipline_Update — Mst_Discipline",
            Mst_Discipline = Project(entity)
        });
    }

    // 4. WA_Mst_Discipline_Delete (MasterData.cs:35000)
    [HttpPost("/api/mst-discipline/delete"), HttpDelete("/api/mst-discipline/delete"),
     HttpPost("/Mst_Discipline/Delete"),
     HttpPost("/MstDiscipline/WA_Mst_Discipline_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstDisciplineWriteReq? body = null, [FromQuery] string? disciplineCode = null)
    {
        var code = (body?.DisciplineCode ?? body?.Mst_Discipline?.DisciplineCode ?? disciplineCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Discipline_CheckDB_DisciplineCodeNotFound, Message = "Thiếu DisciplineCode." });

        var entity = await db.MstDisciplines.FirstOrDefaultAsync(x => x.DisciplineCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Discipline_CheckDB_DisciplineCodeNotFound, Message = $"Không tìm thấy hình thức kỷ luật '{code}'." });

        db.MstDisciplines.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstDisciplineController.cs::WA_Mst_Discipline_Delete — Mst_Discipline",
            DisciplineCode = code
        });
    }

    // 5. DeleteMultiple
    [HttpPost("/api/mst-discipline/delete-multiple"), HttpPost("/Mst_Discipline/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] MstDisciplineDeleteMultiReq? req)
    {
        var codes = (req?.DisciplineCodes ?? req?.Lst_Mst_Discipline?.Select(x => x.DisciplineCode ?? "").ToList() ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (codes.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Discipline_CheckDB_DisciplineCodeNotFound, Message = "Danh sách DisciplineCode rỗng." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var rows = await db.MstDisciplines.Where(x => codes.Contains(x.DisciplineCode)).ToListAsync();
            if (rows.Count == 0)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Discipline_CheckDB_DisciplineCodeNotFound, Message = "Không tìm thấy hình thức kỷ luật cần xóa." });
            }
            db.MstDisciplines.RemoveRange(rows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                Success = true,
                Provenance = "port 1:1 MstDisciplineController.cs::DeleteMultiple — Mst_Discipline",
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

public class MstDisciplineSearchReq
{
    public string? DisciplineCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstDisciplineWriteReq
{
    public string? DisciplineCode { get; set; }
    public string? NetworkID { get; set; }
    public string? DisciplineName { get; set; }
    public string? DisciplineDesc { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstDisciplineItemReq? Mst_Discipline { get; set; }
}

public class MstDisciplineItemReq
{
    public string? DisciplineCode { get; set; }
    public string? NetworkID { get; set; }
    public string? DisciplineName { get; set; }
    public string? DisciplineDesc { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstDisciplineDeleteMultiReq
{
    public List<string>? DisciplineCodes { get; set; }
    public List<MstDisciplineItemReq>? Lst_Mst_Discipline { get; set; }
}
