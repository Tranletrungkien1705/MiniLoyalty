using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstMajorController.cs &amp; MasterData.cs:40346-41440 — Mst_Major
/// (WA_Mst_Major_Get / Create / Update / Delete / DeleteMultiple + kiểm tra FK Mst_MajorGroup active + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstMajorController(AppDbContext db) : ControllerBase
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

    private static object Project(MstMajorEntity x) => new
    {
        x.MajorCode,
        x.NetworkID,
        x.MajorName,
        x.MajorDesc,
        x.MajorGroupCode,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_Major_Get (MasterData.cs:40476)
    [HttpGet("/api/mst-major/get"), HttpPost("/api/mst-major/get"),
     HttpGet("/Mst_Major/Search"), HttpPost("/Mst_Major/Search"),
     HttpGet("/Mst_Major/GetAllActive"), HttpPost("/Mst_Major/GetAllActive"),
     HttpPost("/MstMajor/WA_Mst_Major_Get")]
    public async Task<IActionResult> Get([FromBody] MstMajorSearchReq? body = null, [FromQuery] MstMajorSearchReq? query = null)
    {
        var req = body ?? query ?? new MstMajorSearchReq();
        var q = db.MstMajors.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.MajorCode))
        {
            var code = req.MajorCode.Trim();
            q = q.Where(x => x.MajorCode == code);
        }
        if (!string.IsNullOrWhiteSpace(req.MajorGroupCode))
        {
            var mgc = req.MajorGroupCode.Trim();
            q = q.Where(x => x.MajorGroupCode == mgc);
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
                EF.Functions.Like(x.MajorCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.MajorName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.MajorName, patRaw, "\\") ||
                EF.Functions.Like(x.MajorName, patTitle, "\\") ||
                EF.Functions.Like(x.MajorGroupCode.ToLower(), pat, "\\") ||
                (x.MajorDesc != null && (EF.Functions.Like(x.MajorDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.MajorDesc, patTitle, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.MajorCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstMajorController.cs::WA_Mst_Major_Get — Mst_Major",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Major = projected,
            Data = new { Lst_Mst_Major = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_Major_Create (MasterData.cs:40819)
    [HttpPost("/api/mst-major/create"), HttpPost("/Mst_Major/Create"),
     HttpPost("/MstMajor/WA_Mst_Major_Create")]
    public async Task<IActionResult> Create([FromBody] MstMajorWriteReq? req)
    {
        var item = req?.Mst_Major ?? (req != null ? new MstMajorItemReq
        {
            MajorCode = req.MajorCode,
            NetworkID = req.NetworkID,
            MajorName = req.MajorName,
            MajorDesc = req.MajorDesc,
            MajorGroupCode = req.MajorGroupCode,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.MajorCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CreateX_InvalidMajorCode, Message = "Thiếu MajorCode." });

        if (await db.MstMajors.AnyAsync(x => x.MajorCode == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CheckDB_MajorCodeExist, Message = $"Chuyên ngành '{code}' đã tồn tại." });

        var name = item?.MajorName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CreateX_InvalidMajorName, Message = "Thiếu MajorName." });

        var mgCode = item?.MajorGroupCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(mgCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CreateX_InvalidMajorGroupCode, Message = "Thiếu MajorGroupCode." });

        var mg = await db.MstMajorGroups.AsNoTracking().FirstOrDefaultAsync(x => x.MajorGroupCode == mgCode);
        if (mg == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound, Message = $"Không tìm thấy nhóm chuyên môn '{mgCode}'." });
        if (mg.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_FlagActiveNotMatched, Message = $"Nhóm chuyên môn '{mgCode}' không hoạt động." });

        var entity = new MstMajorEntity
        {
            MajorCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            MajorName = name,
            MajorDesc = item?.MajorDesc?.Trim(),
            MajorGroupCode = mgCode,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstMajors.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstMajorController.cs::WA_Mst_Major_Create — Mst_Major",
            Mst_Major = Project(entity)
        });
    }

    // 3. WA_Mst_Major_Update (MasterData.cs:41125 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-major/update"), HttpPut("/api/mst-major/update"),
     HttpPost("/Mst_Major/Update"), HttpPut("/Mst_Major/Update"),
     HttpPost("/MstMajor/WA_Mst_Major_Update")]
    public async Task<IActionResult> Update([FromBody] MstMajorWriteReq? req)
    {
        var item = req?.Mst_Major ?? (req != null ? new MstMajorItemReq
        {
            MajorCode = req.MajorCode,
            NetworkID = req.NetworkID,
            MajorName = req.MajorName,
            MajorDesc = req.MajorDesc,
            MajorGroupCode = req.MajorGroupCode,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.MajorCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CheckDB_MajorCodeNotFound, Message = "Thiếu MajorCode." });

        var entity = await db.MstMajors.FirstOrDefaultAsync(x => x.MajorCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CheckDB_MajorCodeNotFound, Message = $"Không tìm thấy chuyên ngành '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_MAJOR.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("MajorName", item?.MajorName) && item?.MajorName != null)
        {
            var mn = item.MajorName.Trim();
            if (string.IsNullOrWhiteSpace(mn))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_UpdateX_InvalidMajorName, Message = "MajorName không được rỗng." });
            entity.MajorName = mn;
        }
        if (ShouldUpd("MajorDesc", item?.MajorDesc))
            entity.MajorDesc = item?.MajorDesc?.Trim();
        if (ShouldUpd("MajorGroupCode", item?.MajorGroupCode) && item?.MajorGroupCode != null)
        {
            var mgCode = item.MajorGroupCode.Trim();
            if (string.IsNullOrWhiteSpace(mgCode))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CreateX_InvalidMajorGroupCode, Message = "MajorGroupCode không được rỗng." });
            var mg = await db.MstMajorGroups.AsNoTracking().FirstOrDefaultAsync(x => x.MajorGroupCode == mgCode);
            if (mg == null)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound, Message = $"Không tìm thấy nhóm chuyên môn '{mgCode}'." });
            if (mg.FlagActive != "1")
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_FlagActiveNotMatched, Message = $"Nhóm chuyên môn '{mgCode}' không hoạt động." });
            entity.MajorGroupCode = mgCode;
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
            Provenance = "port 1:1 MstMajorController.cs::WA_Mst_Major_Update — Mst_Major",
            Mst_Major = Project(entity)
        });
    }

    // 4. WA_Mst_Major_Delete (MasterData.cs:41377)
    [HttpPost("/api/mst-major/delete"), HttpDelete("/api/mst-major/delete"),
     HttpPost("/Mst_Major/Delete"),
     HttpPost("/MstMajor/WA_Mst_Major_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstMajorWriteReq? body = null, [FromQuery] string? majorCode = null)
    {
        var code = (body?.MajorCode ?? body?.Mst_Major?.MajorCode ?? majorCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CheckDB_MajorCodeNotFound, Message = "Thiếu MajorCode." });

        var entity = await db.MstMajors.FirstOrDefaultAsync(x => x.MajorCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CheckDB_MajorCodeNotFound, Message = $"Không tìm thấy chuyên ngành '{code}'." });

        db.MstMajors.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstMajorController.cs::WA_Mst_Major_Delete — Mst_Major",
            MajorCode = code
        });
    }

    // 5. DeleteMultiple
    [HttpPost("/api/mst-major/delete-multiple"), HttpPost("/Mst_Major/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] MstMajorDeleteMultiReq? req)
    {
        var codes = (req?.MajorCodes ?? req?.Lst_Mst_Major?.Select(x => x.MajorCode ?? "").ToList() ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (codes.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CheckDB_MajorCodeNotFound, Message = "Danh sách MajorCode rỗng." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var rows = await db.MstMajors.Where(x => codes.Contains(x.MajorCode)).ToListAsync();
            if (rows.Count == 0)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Major_CheckDB_MajorCodeNotFound, Message = "Không tìm thấy chuyên ngành cần xóa." });
            }
            db.MstMajors.RemoveRange(rows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                Success = true,
                Provenance = "port 1:1 MstMajorController.cs::DeleteMultiple — Mst_Major",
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

public class MstMajorSearchReq
{
    public string? MajorCode { get; set; }
    public string? MajorGroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstMajorWriteReq
{
    public string? MajorCode { get; set; }
    public string? NetworkID { get; set; }
    public string? MajorName { get; set; }
    public string? MajorDesc { get; set; }
    public string? MajorGroupCode { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstMajorItemReq? Mst_Major { get; set; }
}

public class MstMajorItemReq
{
    public string? MajorCode { get; set; }
    public string? NetworkID { get; set; }
    public string? MajorName { get; set; }
    public string? MajorDesc { get; set; }
    public string? MajorGroupCode { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstMajorDeleteMultiReq
{
    public List<string>? MajorCodes { get; set; }
    public List<MstMajorItemReq>? Lst_Mst_Major { get; set; }
}
