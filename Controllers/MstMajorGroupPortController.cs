using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstMajorGroupController.cs &amp; MasterData.cs:39174-40100 — Mst_MajorGroup
/// (WA_Mst_MajorGroup_Get / Create / Update / Delete / DeleteMultiple + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstMajorGroupController(AppDbContext db) : ControllerBase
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

    private static object Project(MstMajorGroupEntity x) => new
    {
        x.MajorGroupCode,
        x.NetworkID,
        x.MajorGroupName,
        x.MajorGroupDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_MajorGroup_Get (MasterData.cs:39174)
    [HttpGet("/api/mst-major-group/get"), HttpPost("/api/mst-major-group/get"),
     HttpGet("/Mst_MajorGroup/Search"), HttpPost("/Mst_MajorGroup/Search"),
     HttpGet("/Mst_MajorGroup/GetAllActive"), HttpPost("/Mst_MajorGroup/GetAllActive"),
     HttpPost("/MstMajorGroup/WA_Mst_MajorGroup_Get")]
    public async Task<IActionResult> Get([FromBody] MstMajorGroupSearchReq? body = null, [FromQuery] MstMajorGroupSearchReq? query = null)
    {
        var req = body ?? query ?? new MstMajorGroupSearchReq();
        var q = db.MstMajorGroups.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.MajorGroupCode))
        {
            var code = req.MajorGroupCode.Trim();
            q = q.Where(x => x.MajorGroupCode == code);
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
                EF.Functions.Like(x.MajorGroupCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.MajorGroupName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.MajorGroupName, patRaw, "\\") ||
                EF.Functions.Like(x.MajorGroupName, patTitle, "\\") ||
                (x.MajorGroupDesc != null && (EF.Functions.Like(x.MajorGroupDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.MajorGroupDesc, patTitle, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.MajorGroupCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstMajorGroupController.cs::WA_Mst_MajorGroup_Get — Mst_MajorGroup",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_MajorGroup = projected,
            Data = new { Lst_Mst_MajorGroup = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_MajorGroup_Create (MasterData.cs:39488)
    [HttpPost("/api/mst-major-group/create"), HttpPost("/Mst_MajorGroup/Create"),
     HttpPost("/MstMajorGroup/WA_Mst_MajorGroup_Create")]
    public async Task<IActionResult> Create([FromBody] MstMajorGroupWriteReq? req)
    {
        var item = req?.Mst_MajorGroup ?? (req != null ? new MstMajorGroupItemReq
        {
            MajorGroupCode = req.MajorGroupCode,
            NetworkID = req.NetworkID,
            MajorGroupName = req.MajorGroupName,
            MajorGroupDesc = req.MajorGroupDesc,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.MajorGroupCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CreateX_InvalidMajorGroupCode, Message = "Thiếu MajorGroupCode." });

        if (await db.MstMajorGroups.AnyAsync(x => x.MajorGroupCode == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_MajorGroupCodeExist, Message = $"Nhóm chuyên môn '{code}' đã tồn tại." });

        var name = item?.MajorGroupName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CreateX_InvalidMajorGroupName, Message = "Thiếu MajorGroupName." });

        var entity = new MstMajorGroupEntity
        {
            MajorGroupCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            MajorGroupName = name,
            MajorGroupDesc = item?.MajorGroupDesc?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstMajorGroups.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstMajorGroupController.cs::WA_Mst_MajorGroup_Create — Mst_MajorGroup",
            Mst_MajorGroup = Project(entity)
        });
    }

    // 3. WA_Mst_MajorGroup_Update (MasterData.cs:39793 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-major-group/update"), HttpPut("/api/mst-major-group/update"),
     HttpPost("/Mst_MajorGroup/Update"), HttpPut("/Mst_MajorGroup/Update"),
     HttpPost("/MstMajorGroup/WA_Mst_MajorGroup_Update")]
    public async Task<IActionResult> Update([FromBody] MstMajorGroupWriteReq? req)
    {
        var item = req?.Mst_MajorGroup ?? (req != null ? new MstMajorGroupItemReq
        {
            MajorGroupCode = req.MajorGroupCode,
            NetworkID = req.NetworkID,
            MajorGroupName = req.MajorGroupName,
            MajorGroupDesc = req.MajorGroupDesc,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.MajorGroupCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound, Message = "Thiếu MajorGroupCode." });

        var entity = await db.MstMajorGroups.FirstOrDefaultAsync(x => x.MajorGroupCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound, Message = $"Không tìm thấy nhóm chuyên môn '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_MAJORGROUP.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("MajorGroupName", item?.MajorGroupName) && item?.MajorGroupName != null)
        {
            var mgn = item.MajorGroupName.Trim();
            if (string.IsNullOrWhiteSpace(mgn))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_UpdateX_InvalidMajorGroupName, Message = "MajorGroupName không được rỗng." });
            entity.MajorGroupName = mgn;
        }
        if (ShouldUpd("MajorGroupDesc", item?.MajorGroupDesc))
            entity.MajorGroupDesc = item?.MajorGroupDesc?.Trim();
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
            Provenance = "port 1:1 MstMajorGroupController.cs::WA_Mst_MajorGroup_Update — Mst_MajorGroup",
            Mst_MajorGroup = Project(entity)
        });
    }

    // 4. WA_Mst_MajorGroup_Delete (MasterData.cs:40045)
    [HttpPost("/api/mst-major-group/delete"), HttpDelete("/api/mst-major-group/delete"),
     HttpPost("/Mst_MajorGroup/Delete"),
     HttpPost("/MstMajorGroup/WA_Mst_MajorGroup_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstMajorGroupWriteReq? body = null, [FromQuery] string? majorGroupCode = null)
    {
        var code = (body?.MajorGroupCode ?? body?.Mst_MajorGroup?.MajorGroupCode ?? majorGroupCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound, Message = "Thiếu MajorGroupCode." });

        var entity = await db.MstMajorGroups.FirstOrDefaultAsync(x => x.MajorGroupCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound, Message = $"Không tìm thấy nhóm chuyên môn '{code}'." });

        db.MstMajorGroups.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstMajorGroupController.cs::WA_Mst_MajorGroup_Delete — Mst_MajorGroup",
            MajorGroupCode = code
        });
    }

    // 5. DeleteMultiple
    [HttpPost("/api/mst-major-group/delete-multiple"), HttpPost("/Mst_MajorGroup/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] MstMajorGroupDeleteMultiReq? req)
    {
        var codes = (req?.MajorGroupCodes ?? req?.Lst_Mst_MajorGroup?.Select(x => x.MajorGroupCode ?? "").ToList() ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (codes.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound, Message = "Danh sách MajorGroupCode rỗng." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var rows = await db.MstMajorGroups.Where(x => codes.Contains(x.MajorGroupCode)).ToListAsync();
            if (rows.Count == 0)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound, Message = "Không tìm thấy nhóm chuyên môn cần xóa." });
            }
            db.MstMajorGroups.RemoveRange(rows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                Success = true,
                Provenance = "port 1:1 MstMajorGroupController.cs::DeleteMultiple — Mst_MajorGroup",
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

public class MstMajorGroupSearchReq
{
    public string? MajorGroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstMajorGroupWriteReq
{
    public string? MajorGroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? MajorGroupName { get; set; }
    public string? MajorGroupDesc { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstMajorGroupItemReq? Mst_MajorGroup { get; set; }
}

public class MstMajorGroupItemReq
{
    public string? MajorGroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? MajorGroupName { get; set; }
    public string? MajorGroupDesc { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstMajorGroupDeleteMultiReq
{
    public List<string>? MajorGroupCodes { get; set; }
    public List<MstMajorGroupItemReq>? Lst_Mst_MajorGroup { get; set; }
}
