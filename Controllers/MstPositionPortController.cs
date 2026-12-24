using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstPositionController.cs &amp; MasterData.cs:22912-24450 — Mst_Position
/// (WA_Mst_Position_Get / Create / Update / Delete / DeleteMultiple + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstPositionController(AppDbContext db) : ControllerBase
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

    private static object Project(MstPositionEntity x, string? nntFullName = null) => new
    {
        x.PositionCode,
        x.OrgID,
        mnnt_NNTFullName = nntFullName ?? "",
        x.NetworkID,
        x.PositionName,
        x.PositionDesc,
        x.FlagActive,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_Position_Get (MasterData.cs:23357)
    [HttpGet("/api/mst-position/get"), HttpPost("/api/mst-position/get"),
     HttpGet("/Mst_Position/Search"), HttpPost("/Mst_Position/Search"),
     HttpGet("/Mst_Position/GetByPositionCode"), HttpPost("/Mst_Position/GetByPositionCode"),
     HttpGet("/Mst_Position/GetAllActive"), HttpPost("/Mst_Position/GetAllActive"),
     HttpPost("/MstPosition/WA_Mst_Position_Get")]
    public async Task<IActionResult> Get([FromBody] MstPositionSearchReq? body = null, [FromQuery] MstPositionSearchReq? query = null)
    {
        var req = body ?? query ?? new MstPositionSearchReq();
        var q = db.MstPositions.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.PositionCode))
        {
            var pc = req.PositionCode.Trim();
            q = q.Where(x => x.PositionCode == pc);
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
                EF.Functions.Like(x.PositionCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.PositionName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.PositionName, patRaw, "\\") ||
                (x.PositionDesc != null && EF.Functions.Like(x.PositionDesc.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.OrgID).ThenBy(x => x.PositionCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var orgIds = rows.Select(r => r.OrgID).Distinct().ToList();
        var nntMap = await db.MstNnts.AsNoTracking()
            .Where(n => n.OrgID != null && orgIds.Contains(n.OrgID))
            .GroupBy(n => n.OrgID!)
            .ToDictionaryAsync(g => g.Key, g => g.First().NNTFullName);

        var projected = rows.Select(r => Project(r, nntMap.GetValueOrDefault(r.OrgID))).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPositionController.cs::WA_Mst_Position_Get — Mst_Position",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Position = projected,
            Data = new { Lst_Mst_Position = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_Position_Create (MasterData.cs:23452)
    [HttpPost("/api/mst-position/create"), HttpPost("/Mst_Position/Create"),
     HttpPost("/MstPosition/WA_Mst_Position_Create")]
    public async Task<IActionResult> Create([FromBody] MstPositionWriteReq? req)
    {
        var item = req?.Mst_Position ?? (req != null ? new MstPositionItemReq
        {
            OrgID = req.OrgID,
            PositionCode = req.PositionCode,
            NetworkID = req.NetworkID,
            PositionName = req.PositionName,
            PositionDesc = req.PositionDesc,
            Remark = req.Remark,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var orgId = item?.OrgID?.Trim() ?? "";
        var posCode = item?.PositionCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(orgId))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CreateX_InvalidOrgID, Message = "Thiếu OrgID." });
        if (string.IsNullOrWhiteSpace(posCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CreateX_InvalidPositionCode, Message = "Thiếu PositionCode." });

        if (await db.MstPositions.AnyAsync(x => x.OrgID == orgId && x.PositionCode == posCode))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CheckDB_PositionCodeExist, Message = $"Chức danh '{orgId}/{posCode}' đã tồn tại." });

        var org = await db.MstOrgs.AsNoTracking().FirstOrDefaultAsync(x => x.OrgID == orgId);
        if (org == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, Message = $"Không tìm thấy tổ chức '{orgId}'." });
        if (org.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_FlagActiveNotMatched, Message = $"Tổ chức '{orgId}' không hoạt động." });

        var posName = item?.PositionName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(posName))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CreateX_InvalidPositionName, Message = "Thiếu PositionName." });

        if (await db.MstPositions.AnyAsync(x => x.OrgID == orgId && x.PositionName.ToLower() == posName.ToLower()))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CheckDB_PositionNameExist, Message = $"Tên chức danh '{posName}' đã tồn tại trong OrgID '{orgId}'." });

        var entity = new MstPositionEntity
        {
            OrgID = orgId,
            PositionCode = posCode,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            PositionName = posName,
            PositionDesc = item?.PositionDesc?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            Remark = item?.Remark?.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstPositions.Add(entity);
        await db.SaveChangesAsync();

        var nntName = await db.MstNnts.AsNoTracking().Where(n => n.OrgID == orgId).Select(n => n.NNTFullName).FirstOrDefaultAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPositionController.cs::WA_Mst_Position_Create — Mst_Position",
            Mst_Position = Project(entity, nntName)
        });
    }

    // 3. WA_Mst_Position_Update (MasterData.cs:23798 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-position/update"), HttpPut("/api/mst-position/update"),
     HttpPost("/Mst_Position/Update"), HttpPut("/Mst_Position/Update"),
     HttpPost("/MstPosition/WA_Mst_Position_Update")]
    public async Task<IActionResult> Update([FromBody] MstPositionWriteReq? req)
    {
        var item = req?.Mst_Position ?? (req != null ? new MstPositionItemReq
        {
            OrgID = req.OrgID,
            PositionCode = req.PositionCode,
            NetworkID = req.NetworkID,
            PositionName = req.PositionName,
            PositionDesc = req.PositionDesc,
            Remark = req.Remark,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var orgId = item?.OrgID?.Trim() ?? "";
        var posCode = item?.PositionCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(orgId) || string.IsNullOrWhiteSpace(posCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CheckDB_PositionCodeNotFound, Message = "Thiếu OrgID hoặc PositionCode." });

        var entity = await db.MstPositions.FirstOrDefaultAsync(x => x.OrgID == orgId && x.PositionCode == posCode);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CheckDB_PositionCodeNotFound, Message = $"Không tìm thấy chức danh '{orgId}/{posCode}'." });

        var org = await db.MstOrgs.AsNoTracking().FirstOrDefaultAsync(x => x.OrgID == orgId);
        if (org == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, Message = $"Không tìm thấy tổ chức '{orgId}'." });
        if (org.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_FlagActiveNotMatched, Message = $"Tổ chức '{orgId}' không hoạt động." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_POSITION.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("PositionName", item?.PositionName) && item?.PositionName != null)
        {
            var newName = item.PositionName.Trim();
            if (string.IsNullOrWhiteSpace(newName))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_UpdateX_InvalidPositionName, Message = "PositionName không được rỗng." });
            if (!string.Equals(newName, entity.PositionName, StringComparison.OrdinalIgnoreCase) &&
                await db.MstPositions.AnyAsync(x => x.OrgID == orgId && x.PositionCode != posCode && x.PositionName.ToLower() == newName.ToLower()))
            {
                return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CheckDB_PositionNameExist, Message = $"Tên chức danh '{newName}' đã tồn tại." });
            }
            entity.PositionName = newName;
        }
        if (ShouldUpd("PositionDesc", item?.PositionDesc))
            entity.PositionDesc = item?.PositionDesc?.Trim();
        if (ShouldUpd("Remark", item?.Remark))
            entity.Remark = item?.Remark?.Trim();
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpd("NetworkID", item?.NetworkID) && !string.IsNullOrWhiteSpace(item?.NetworkID))
            entity.NetworkID = item!.NetworkID!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        var nntName = await db.MstNnts.AsNoTracking().Where(n => n.OrgID == orgId).Select(n => n.NNTFullName).FirstOrDefaultAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPositionController.cs::WA_Mst_Position_Update — Mst_Position",
            Mst_Position = Project(entity, nntName)
        });
    }

    // 4. WA_Mst_Position_Delete (MasterData.cs:24151)
    [HttpPost("/api/mst-position/delete"), HttpDelete("/api/mst-position/delete"),
     HttpPost("/Mst_Position/Delete"),
     HttpPost("/MstPosition/WA_Mst_Position_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstPositionWriteReq? body = null, [FromQuery] string? orgID = null, [FromQuery] string? positionCode = null)
    {
        var orgId = (body?.OrgID ?? body?.Mst_Position?.OrgID ?? orgID)?.Trim() ?? "";
        var posCode = (body?.PositionCode ?? body?.Mst_Position?.PositionCode ?? positionCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(orgId) || string.IsNullOrWhiteSpace(posCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CheckDB_PositionCodeNotFound, Message = "Thiếu OrgID hoặc PositionCode." });

        var entity = await db.MstPositions.FirstOrDefaultAsync(x => x.OrgID == orgId && x.PositionCode == posCode);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CheckDB_PositionCodeNotFound, Message = $"Không tìm thấy chức danh '{orgId}/{posCode}'." });

        db.MstPositions.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPositionController.cs::WA_Mst_Position_Delete — Mst_Position",
            OrgID = orgId,
            PositionCode = posCode
        });
    }

    // 5. DeleteMultiple
    [HttpPost("/api/mst-position/delete-multiple"), HttpPost("/Mst_Position/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] MstPositionDeleteMultiReq? req)
    {
        var keys = (req?.Lst_Mst_Position ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x.OrgID) && !string.IsNullOrWhiteSpace(x.PositionCode))
            .Select(x => (OrgID: x.OrgID!.Trim(), PositionCode: x.PositionCode!.Trim()))
            .Distinct()
            .ToList();

        if (keys.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CheckDB_PositionCodeNotFound, Message = "Danh sách chức danh rỗng." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var orgIds = keys.Select(k => k.OrgID).Distinct().ToList();
            var candidates = await db.MstPositions.Where(x => orgIds.Contains(x.OrgID)).ToListAsync();
            var toDelete = candidates.Where(x => keys.Contains((x.OrgID, x.PositionCode))).ToList();
            if (toDelete.Count == 0)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Position_CheckDB_PositionCodeNotFound, Message = "Không tìm thấy chức danh cần xóa." });
            }
            db.MstPositions.RemoveRange(toDelete);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                Success = true,
                Provenance = "port 1:1 MstPositionController.cs::DeleteMultiple — Mst_Position",
                DeletedCount = toDelete.Count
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

public class MstPositionSearchReq
{
    public string? OrgID { get; set; }
    public string? PositionCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstPositionWriteReq
{
    public string? OrgID { get; set; }
    public string? PositionCode { get; set; }
    public string? NetworkID { get; set; }
    public string? PositionName { get; set; }
    public string? PositionDesc { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstPositionItemReq? Mst_Position { get; set; }
}

public class MstPositionItemReq
{
    public string? OrgID { get; set; }
    public string? PositionCode { get; set; }
    public string? NetworkID { get; set; }
    public string? PositionName { get; set; }
    public string? PositionDesc { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstPositionDeleteMultiReq
{
    public List<MstPositionItemReq>? Lst_Mst_Position { get; set; }
}
