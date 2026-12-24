using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstDepartmentController.cs &amp; Master.cs:29275-30970 — Mst_Department
/// (WA_Mst_Department_Get / Create / Update / Delete / DeleteMultiple + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstDepartmentController(AppDbContext db) : ControllerBase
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

    private static object Project(MstDepartmentEntity x, string? parentName = null) => new
    {
        x.DepartmentCode,
        x.NetworkID,
        x.OrgID,
        x.DepartmentCodeParent,
        md_DepartmentNameParent = parentName ?? "",
        x.DepartmentBUCode,
        x.DepartmentBUPattern,
        x.DepartmentLevel,
        x.MST,
        x.DepartmentName,
        x.DepartmentDesc,
        x.FlagActive,
        ss_QtyStaff = 0,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_Department_Get (Master.cs:29450)
    [HttpGet("/api/mst-department/get"), HttpPost("/api/mst-department/get"),
     HttpGet("/Mst_Department/Search"), HttpPost("/Mst_Department/Search"),
     HttpGet("/Mst_Department/GetAllActive"), HttpPost("/Mst_Department/GetAllActive"),
     HttpGet("/Mst_Department/GetByDepartmentCode"), HttpPost("/Mst_Department/GetByDepartmentCode"),
     HttpPost("/MstDepartment/WA_Mst_Department_Get")]
    public async Task<IActionResult> Get([FromBody] MstDepartmentSearchReq? body = null, [FromQuery] MstDepartmentSearchReq? query = null)
    {
        var req = body ?? query ?? new MstDepartmentSearchReq();
        var q = db.MstDepartments.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.DepartmentCode))
        {
            var dc = req.DepartmentCode.Trim();
            q = q.Where(x => x.DepartmentCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.DepartmentCodeParent))
        {
            var dp = req.DepartmentCodeParent.Trim();
            q = q.Where(x => x.DepartmentCodeParent == dp);
        }
        if (!string.IsNullOrWhiteSpace(req.MST))
        {
            var mst = req.MST.Trim();
            q = q.Where(x => x.MST == mst);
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
                EF.Functions.Like(x.DepartmentCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.DepartmentName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.DepartmentName, patRaw, "\\") ||
                (x.DepartmentDesc != null && EF.Functions.Like(x.DepartmentDesc.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.DepartmentCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var pCodes = rows.Where(r => !string.IsNullOrWhiteSpace(r.DepartmentCodeParent))
            .Select(r => r.DepartmentCodeParent!).Distinct().ToList();
        var pMap = pCodes.Count == 0
            ? new Dictionary<string, string>()
            : await db.MstDepartments.AsNoTracking()
                .Where(d => pCodes.Contains(d.DepartmentCode))
                .ToDictionaryAsync(d => d.DepartmentCode, d => d.DepartmentName);

        var projected = rows.Select(r => Project(r, r.DepartmentCodeParent != null ? pMap.GetValueOrDefault(r.DepartmentCodeParent) : null)).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstDepartmentController.cs::WA_Mst_Department_Get — Mst_Department",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Department = projected,
            Data = new { Lst_Mst_Department = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_Department_Create (Master.cs:30569)
    [HttpPost("/api/mst-department/create"), HttpPost("/Mst_Department/Create"),
     HttpPost("/MstDepartment/WA_Mst_Department_Create")]
    public async Task<IActionResult> Create([FromBody] MstDepartmentWriteReq? req)
    {
        var item = req?.Mst_Department ?? (req != null ? new MstDepartmentItemReq
        {
            DepartmentCode = req.DepartmentCode,
            NetworkID = req.NetworkID,
            OrgID = req.OrgID,
            DepartmentCodeParent = req.DepartmentCodeParent,
            MST = req.MST,
            DepartmentName = req.DepartmentName,
            DepartmentDesc = req.DepartmentDesc,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var dCode = item?.DepartmentCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(dCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_Create_InvalidDepartmentCode, Message = "Thiếu DepartmentCode." });

        if (await db.MstDepartments.AnyAsync(x => x.DepartmentCode == dCode))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentExist, Message = $"Phòng ban '{dCode}' đã tồn tại." });

        var dName = item?.DepartmentName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(dName))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_Create_InvalidDepartmentName, Message = "Thiếu DepartmentName." });

        var orgId = string.IsNullOrWhiteSpace(item?.OrgID) ? (req?.OrgID?.Trim() ?? "3253935000") : item!.OrgID!.Trim();

        // Check trùng DepartmentName trong cùng OrgID (Master.cs:30679)
        if (await db.MstDepartments.AnyAsync(x => x.OrgID == orgId && x.DepartmentName.ToLower() == dName.ToLower()))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentNameExist, Message = $"Tên phòng ban '{dName}' đã tồn tại trong OrgID '{orgId}'." });

        var parentCode = string.IsNullOrWhiteSpace(item?.DepartmentCodeParent) ? null : item!.DepartmentCodeParent!.Trim();
        string? parentName = null;
        var buCode = dCode;
        var level = 1;
        if (parentCode != null)
        {
            var parent = await db.MstDepartments.AsNoTracking().FirstOrDefaultAsync(x => x.DepartmentCode == parentCode);
            if (parent == null)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentNotFound, Message = $"Không tìm thấy phòng ban cấp trên '{parentCode}'." });
            if (parent.FlagActive != "1")
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_FlagActiveNotMatched, Message = $"Phòng ban cấp trên '{parentCode}' không hoạt động." });
            parentName = parent.DepartmentName;
            buCode = string.IsNullOrWhiteSpace(parent.DepartmentBUCode) ? $"{parentCode}.{dCode}" : $"{parent.DepartmentBUCode}.{dCode}";
            level = parent.DepartmentLevel + 1;
        }

        var entity = new MstDepartmentEntity
        {
            DepartmentCode = dCode,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            OrgID = orgId,
            DepartmentCodeParent = parentCode,
            DepartmentBUCode = buCode,
            DepartmentBUPattern = $"{buCode}%",
            DepartmentLevel = level,
            MST = string.IsNullOrWhiteSpace(item?.MST) ? "0100100001" : item!.MST!.Trim(),
            DepartmentName = dName,
            DepartmentDesc = item?.DepartmentDesc?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstDepartments.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstDepartmentController.cs::WA_Mst_Department_Create — Mst_Department",
            Mst_Department = Project(entity, parentName)
        });
    }

    // 3. WA_Mst_Department_Update (Master.cs:30727 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-department/update"), HttpPut("/api/mst-department/update"),
     HttpPost("/Mst_Department/Update"), HttpPut("/Mst_Department/Update"),
     HttpPost("/MstDepartment/WA_Mst_Department_Update")]
    public async Task<IActionResult> Update([FromBody] MstDepartmentWriteReq? req)
    {
        var item = req?.Mst_Department ?? (req != null ? new MstDepartmentItemReq
        {
            DepartmentCode = req.DepartmentCode,
            NetworkID = req.NetworkID,
            OrgID = req.OrgID,
            DepartmentCodeParent = req.DepartmentCodeParent,
            DepartmentBUCode = req.DepartmentBUCode,
            DepartmentBUPattern = req.DepartmentBUPattern,
            DepartmentLevel = req.DepartmentLevel,
            MST = req.MST,
            DepartmentName = req.DepartmentName,
            DepartmentDesc = req.DepartmentDesc,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var dCode = item?.DepartmentCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(dCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentNotFound, Message = "Thiếu DepartmentCode." });

        var entity = await db.MstDepartments.FirstOrDefaultAsync(x => x.DepartmentCode == dCode);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentNotFound, Message = $"Không tìm thấy phòng ban '{dCode}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_DEPARTMENT.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("OrgID", item?.OrgID) && !string.IsNullOrWhiteSpace(item?.OrgID))
            entity.OrgID = item!.OrgID!.Trim();

        if (ShouldUpd("DepartmentCodeParent", item?.DepartmentCodeParent))
        {
            var pCode = string.IsNullOrWhiteSpace(item?.DepartmentCodeParent) ? null : item!.DepartmentCodeParent!.Trim();
            if (pCode != null)
            {
                var parent = await db.MstDepartments.AsNoTracking().FirstOrDefaultAsync(x => x.DepartmentCode == pCode);
                if (parent == null)
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentNotFound, Message = $"Không tìm thấy phòng ban cấp trên '{pCode}'." });
                if (parent.FlagActive != "1")
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_FlagActiveNotMatched, Message = $"Phòng ban cấp trên '{pCode}' không hoạt động." });
            }
            entity.DepartmentCodeParent = pCode;
        }

        if (ShouldUpd("DepartmentName", item?.DepartmentName) && item?.DepartmentName != null)
        {
            var newName = item.DepartmentName.Trim();
            if (string.IsNullOrWhiteSpace(newName))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_UpdateX_InvalidDepartmentName, Message = "DepartmentName không được rỗng." });
            if (!string.Equals(newName, entity.DepartmentName, StringComparison.OrdinalIgnoreCase) &&
                await db.MstDepartments.AnyAsync(x => x.OrgID == entity.OrgID && x.DepartmentCode != dCode && x.DepartmentName.ToLower() == newName.ToLower()))
            {
                return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentNameExist, Message = $"Tên phòng ban '{newName}' đã tồn tại." });
            }
            entity.DepartmentName = newName;
        }

        if (ShouldUpd("DepartmentDesc", item?.DepartmentDesc))
            entity.DepartmentDesc = item?.DepartmentDesc?.Trim();
        if (ShouldUpd("DepartmentBUCode", item?.DepartmentBUCode) && item?.DepartmentBUCode != null)
            entity.DepartmentBUCode = item.DepartmentBUCode.Trim();
        if (ShouldUpd("DepartmentBUPattern", item?.DepartmentBUPattern) && item?.DepartmentBUPattern != null)
            entity.DepartmentBUPattern = item.DepartmentBUPattern.Trim();
        if (ShouldUpd("DepartmentLevel", item?.DepartmentLevel) && item?.DepartmentLevel != null)
            entity.DepartmentLevel = item.DepartmentLevel.Value;
        if (ShouldUpd("MST", item?.MST))
            entity.MST = string.IsNullOrWhiteSpace(item?.MST) ? null : item!.MST!.Trim();
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpd("NetworkID", item?.NetworkID) && !string.IsNullOrWhiteSpace(item?.NetworkID))
            entity.NetworkID = item!.NetworkID!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        var parentName = entity.DepartmentCodeParent != null
            ? await db.MstDepartments.AsNoTracking().Where(d => d.DepartmentCode == entity.DepartmentCodeParent).Select(d => d.DepartmentName).FirstOrDefaultAsync()
            : null;

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstDepartmentController.cs::WA_Mst_Department_Update — Mst_Department",
            Mst_Department = Project(entity, parentName)
        });
    }

    // 4. WA_Mst_Department_Delete (Master.cs:30865)
    [HttpPost("/api/mst-department/delete"), HttpDelete("/api/mst-department/delete"),
     HttpPost("/Mst_Department/Delete"),
     HttpPost("/MstDepartment/WA_Mst_Department_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstDepartmentWriteReq? body = null, [FromQuery] string? departmentCode = null)
    {
        var dCode = (body?.DepartmentCode ?? body?.Mst_Department?.DepartmentCode ?? departmentCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(dCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentNotFound, Message = "Thiếu DepartmentCode." });

        var entity = await db.MstDepartments.FirstOrDefaultAsync(x => x.DepartmentCode == dCode);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentNotFound, Message = $"Không tìm thấy phòng ban '{dCode}'." });

        db.MstDepartments.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstDepartmentController.cs::WA_Mst_Department_Delete — Mst_Department",
            DepartmentCode = dCode
        });
    }

    // 5. DeleteMultiple
    [HttpPost("/api/mst-department/delete-multiple"), HttpPost("/Mst_Department/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] MstDepartmentDeleteMultiReq? req)
    {
        var codes = (req?.DepartmentCodes ?? req?.Lst_Mst_Department?.Select(x => x.DepartmentCode ?? "").ToList() ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (codes.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentNotFound, Message = "Danh sách DepartmentCode rỗng." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var rows = await db.MstDepartments.Where(x => codes.Contains(x.DepartmentCode)).ToListAsync();
            if (rows.Count == 0)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Department_CheckDB_DepartmentNotFound, Message = "Không tìm thấy phòng ban cần xóa." });
            }
            db.MstDepartments.RemoveRange(rows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                Success = true,
                Provenance = "port 1:1 MstDepartmentController.cs::DeleteMultiple — Mst_Department",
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

public class MstDepartmentSearchReq
{
    public string? DepartmentCode { get; set; }
    public string? OrgID { get; set; }
    public string? DepartmentCodeParent { get; set; }
    public string? MST { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstDepartmentWriteReq
{
    public string? DepartmentCode { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? DepartmentCodeParent { get; set; }
    public string? DepartmentBUCode { get; set; }
    public string? DepartmentBUPattern { get; set; }
    public int? DepartmentLevel { get; set; }
    public string? MST { get; set; }
    public string? DepartmentName { get; set; }
    public string? DepartmentDesc { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstDepartmentItemReq? Mst_Department { get; set; }
}

public class MstDepartmentItemReq
{
    public string? DepartmentCode { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? DepartmentCodeParent { get; set; }
    public string? DepartmentBUCode { get; set; }
    public string? DepartmentBUPattern { get; set; }
    public int? DepartmentLevel { get; set; }
    public string? MST { get; set; }
    public string? DepartmentName { get; set; }
    public string? DepartmentDesc { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstDepartmentDeleteMultiReq
{
    public List<string>? DepartmentCodes { get; set; }
    public List<MstDepartmentItemReq>? Lst_Mst_Department { get; set; }
}
