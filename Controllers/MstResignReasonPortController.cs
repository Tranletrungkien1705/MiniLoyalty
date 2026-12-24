using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstResignReasonController.cs &amp; MasterData.cs:24464-25967 — Mst_ResignReason
/// (WA_Mst_ResignReason_Get / Create / Update / Delete / DeleteMultiple + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstResignReasonController(AppDbContext db) : ControllerBase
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

    private static object Project(MstResignReasonEntity x, string? nntFullName = null) => new
    {
        x.ReasonID,
        x.OrgID,
        mnnt_NNTFullName = nntFullName ?? "",
        x.NetworkID,
        x.ResignReason,
        x.ReasonDesc,
        x.FlagActive,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_ResignReason_Get (MasterData.cs:24910)
    [HttpGet("/api/mst-resign-reason/get"), HttpPost("/api/mst-resign-reason/get"),
     HttpGet("/Mst_ResignReason/Search"), HttpPost("/Mst_ResignReason/Search"),
     HttpGet("/Mst_ResignReason/GetByReasonID"), HttpPost("/Mst_ResignReason/GetByReasonID"),
     HttpGet("/Mst_ResignReason/GetAllActive"), HttpPost("/Mst_ResignReason/GetAllActive"),
     HttpPost("/MstResignReason/WA_Mst_ResignReason_Get")]
    public async Task<IActionResult> Get([FromBody] MstResignReasonSearchReq? body = null, [FromQuery] MstResignReasonSearchReq? query = null)
    {
        var req = body ?? query ?? new MstResignReasonSearchReq();
        var q = db.MstResignReasons.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.ReasonID))
        {
            var rid = req.ReasonID.Trim();
            q = q.Where(x => x.ReasonID == rid);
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
            var kwTrim = req.KeyWord.Trim();
            var pat = LikePat(kwTrim);
            var patRaw = $"%{kwTrim.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            var titleKw = kwTrim.Length > 0 ? char.ToUpperInvariant(kwTrim[0]) + kwTrim[1..] : kwTrim;
            var patTitle = $"%{titleKw.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.ReasonID.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ResignReason.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ResignReason, patRaw, "\\") ||
                EF.Functions.Like(x.ResignReason, patTitle, "\\") ||
                (x.ReasonDesc != null && (EF.Functions.Like(x.ReasonDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.ReasonDesc, patTitle, "\\"))) ||
                (x.Remark != null && (EF.Functions.Like(x.Remark.ToLower(), pat, "\\") || EF.Functions.Like(x.Remark, patTitle, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.OrgID).ThenBy(x => x.ReasonID)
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
            Provenance = "port 1:1 MstResignReasonController.cs::WA_Mst_ResignReason_Get — Mst_ResignReason",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_ResignReason = projected,
            Data = new { Lst_Mst_ResignReason = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_ResignReason_Create (MasterData.cs:25272)
    [HttpPost("/api/mst-resign-reason/create"), HttpPost("/Mst_ResignReason/Create"),
     HttpPost("/MstResignReason/WA_Mst_ResignReason_Create")]
    public async Task<IActionResult> Create([FromBody] MstResignReasonWriteReq? req)
    {
        var item = req?.Mst_ResignReason ?? (req != null ? new MstResignReasonItemReq
        {
            OrgID = req.OrgID,
            ReasonID = req.ReasonID,
            NetworkID = req.NetworkID,
            ResignReason = req.ResignReason,
            ReasonDesc = req.ReasonDesc,
            Remark = req.Remark,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var orgId = item?.OrgID?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(orgId))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CreateX_InvalidOrgID, Message = "Thiếu OrgID." });

        var reasonId = item?.ReasonID?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(reasonId) && req?.AutoGenReasonID == true)
            reasonId = $"RR{DateTime.UtcNow:yyMMddHHmmssfff}";
        if (string.IsNullOrWhiteSpace(reasonId))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CreateX_InvalidReasonID, Message = "Thiếu ReasonID." });

        if (await db.MstResignReasons.AnyAsync(x => x.OrgID == orgId && x.ReasonID == reasonId))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CheckDB_ReasonIDExist, Message = $"Lý do nghỉ việc '{orgId}/{reasonId}' đã tồn tại." });

        var org = await db.MstOrgs.AsNoTracking().FirstOrDefaultAsync(x => x.OrgID == orgId);
        if (org == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, Message = $"Không tìm thấy tổ chức '{orgId}'." });
        if (org.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_FlagActiveNotMatched, Message = $"Tổ chức '{orgId}' không hoạt động." });

        var reasonText = item?.ResignReason?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(reasonText))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CreateX_InvalidResignReason, Message = "Thiếu ResignReason." });

        if (await db.MstResignReasons.AnyAsync(x => x.OrgID == orgId && x.ResignReason.ToLower() == reasonText.ToLower()))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CheckDB_ResignReasonExist, Message = $"Lý do nghỉ việc '{reasonText}' đã tồn tại trong OrgID '{orgId}'." });

        var entity = new MstResignReasonEntity
        {
            OrgID = orgId,
            ReasonID = reasonId,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            ResignReason = reasonText,
            ReasonDesc = item?.ReasonDesc?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            Remark = item?.Remark?.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstResignReasons.Add(entity);
        await db.SaveChangesAsync();

        var nntName = await db.MstNnts.AsNoTracking().Where(n => n.OrgID == orgId).Select(n => n.NNTFullName).FirstOrDefaultAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstResignReasonController.cs::WA_Mst_ResignReason_Create — Mst_ResignReason",
            Mst_ResignReason = Project(entity, nntName)
        });
    }

    // 3. WA_Mst_ResignReason_Update (MasterData.cs:25622 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-resign-reason/update"), HttpPut("/api/mst-resign-reason/update"),
     HttpPost("/Mst_ResignReason/Update"), HttpPut("/Mst_ResignReason/Update"),
     HttpPost("/MstResignReason/WA_Mst_ResignReason_Update")]
    public async Task<IActionResult> Update([FromBody] MstResignReasonWriteReq? req)
    {
        var item = req?.Mst_ResignReason ?? (req != null ? new MstResignReasonItemReq
        {
            OrgID = req.OrgID,
            ReasonID = req.ReasonID,
            NetworkID = req.NetworkID,
            ResignReason = req.ResignReason,
            ReasonDesc = req.ReasonDesc,
            Remark = req.Remark,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var orgId = item?.OrgID?.Trim() ?? "";
        var reasonId = item?.ReasonID?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(orgId) || string.IsNullOrWhiteSpace(reasonId))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CheckDB_ReasonIDNotFound, Message = "Thiếu OrgID hoặc ReasonID." });

        var entity = await db.MstResignReasons.FirstOrDefaultAsync(x => x.OrgID == orgId && x.ReasonID == reasonId);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CheckDB_ReasonIDNotFound, Message = $"Không tìm thấy lý do nghỉ việc '{orgId}/{reasonId}'." });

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
            ? (cols.Contains($"MST_RESIGNREASON.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("ResignReason", item?.ResignReason) && item?.ResignReason != null)
        {
            var newReason = item.ResignReason.Trim();
            if (string.IsNullOrWhiteSpace(newReason))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_UpdateX_InvalidResignReason, Message = "ResignReason không được rỗng." });
            if (!string.Equals(newReason, entity.ResignReason, StringComparison.OrdinalIgnoreCase) &&
                await db.MstResignReasons.AnyAsync(x => x.OrgID == orgId && x.ReasonID != reasonId && x.ResignReason.ToLower() == newReason.ToLower()))
            {
                return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CheckDB_ResignReasonExist, Message = $"Lý do nghỉ việc '{newReason}' đã tồn tại." });
            }
            entity.ResignReason = newReason;
        }
        if (ShouldUpd("ReasonDesc", item?.ReasonDesc))
            entity.ReasonDesc = item?.ReasonDesc?.Trim();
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
            Provenance = "port 1:1 MstResignReasonController.cs::WA_Mst_ResignReason_Update — Mst_ResignReason",
            Mst_ResignReason = Project(entity, nntName)
        });
    }

    // 4. WA_Mst_ResignReason_Delete (MasterData.cs:25892)
    [HttpPost("/api/mst-resign-reason/delete"), HttpDelete("/api/mst-resign-reason/delete"),
     HttpPost("/Mst_ResignReason/Delete"),
     HttpPost("/MstResignReason/WA_Mst_ResignReason_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstResignReasonWriteReq? body = null, [FromQuery] string? orgID = null, [FromQuery] string? reasonID = null)
    {
        var orgId = (body?.OrgID ?? body?.Mst_ResignReason?.OrgID ?? orgID)?.Trim() ?? "";
        var reasonId = (body?.ReasonID ?? body?.Mst_ResignReason?.ReasonID ?? reasonID)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(orgId) || string.IsNullOrWhiteSpace(reasonId))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CheckDB_ReasonIDNotFound, Message = "Thiếu OrgID hoặc ReasonID." });

        var org = await db.MstOrgs.AsNoTracking().FirstOrDefaultAsync(x => x.OrgID == orgId);
        if (org == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, Message = $"Không tìm thấy tổ chức '{orgId}'." });
        if (org.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_FlagActiveNotMatched, Message = $"Tổ chức '{orgId}' không hoạt động." });

        var entity = await db.MstResignReasons.FirstOrDefaultAsync(x => x.OrgID == orgId && x.ReasonID == reasonId);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CheckDB_ReasonIDNotFound, Message = $"Không tìm thấy lý do nghỉ việc '{orgId}/{reasonId}'." });

        db.MstResignReasons.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstResignReasonController.cs::WA_Mst_ResignReason_Delete — Mst_ResignReason",
            OrgID = orgId,
            ReasonID = reasonId
        });
    }

    // 5. DeleteMultiple
    [HttpPost("/api/mst-resign-reason/delete-multiple"), HttpPost("/Mst_ResignReason/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] MstResignReasonDeleteMultiReq? req)
    {
        var keys = (req?.Lst_Mst_ResignReason ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x.OrgID) && !string.IsNullOrWhiteSpace(x.ReasonID))
            .Select(x => (OrgID: x.OrgID!.Trim(), ReasonID: x.ReasonID!.Trim()))
            .Distinct()
            .ToList();

        if (keys.Count == 0 && req?.ReasonIDs != null && !string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            keys = req.ReasonIDs
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => (OrgID: oid, ReasonID: r.Trim()))
                .Distinct()
                .ToList();
        }

        if (keys.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CheckDB_ReasonIDNotFound, Message = "Danh sách lý do nghỉ việc rỗng." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var orgIds = keys.Select(k => k.OrgID).Distinct().ToList();
            var candidates = await db.MstResignReasons.Where(x => orgIds.Contains(x.OrgID)).ToListAsync();
            var toDelete = candidates.Where(x => keys.Contains((x.OrgID, x.ReasonID))).ToList();
            if (toDelete.Count == 0)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ResignReason_CheckDB_ReasonIDNotFound, Message = "Không tìm thấy lý do nghỉ việc cần xóa." });
            }
            db.MstResignReasons.RemoveRange(toDelete);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                Success = true,
                Provenance = "port 1:1 MstResignReasonController.cs::DeleteMultiple — Mst_ResignReason",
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

public class MstResignReasonSearchReq
{
    public string? OrgID { get; set; }
    public string? ReasonID { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstResignReasonWriteReq
{
    public string? OrgID { get; set; }
    public string? ReasonID { get; set; }
    public bool? AutoGenReasonID { get; set; }
    public string? NetworkID { get; set; }
    public string? ResignReason { get; set; }
    public string? ReasonDesc { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstResignReasonItemReq? Mst_ResignReason { get; set; }
}

public class MstResignReasonItemReq
{
    public string? OrgID { get; set; }
    public string? ReasonID { get; set; }
    public string? NetworkID { get; set; }
    public string? ResignReason { get; set; }
    public string? ReasonDesc { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstResignReasonDeleteMultiReq
{
    public string? OrgID { get; set; }
    public List<string>? ReasonIDs { get; set; }
    public List<MstResignReasonItemReq>? Lst_Mst_ResignReason { get; set; }
}
