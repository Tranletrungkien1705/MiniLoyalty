using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstOrgController.cs &amp; MasterData.Org.cs:29-1055 — Mst_Org
/// (WA_Mst_Org_Get / Search / GetAllActive / GetAllOrg / GetOrgsNotInSolution + Create / Update / Delete).
/// </summary>
[Authorize]
public class MstOrgController(AppDbContext db) : ControllerBase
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

    private static object Project(MstOrgEntity x, string? nntFullName = null) => new
    {
        x.OrgID,
        x.NetworkID,
        x.OrgParent,
        x.OrgBUCode,
        x.OrgBUPattern,
        x.OrgLevel,
        x.MST,
        mnnt_NNTFullName = nntFullName ?? "",
        x.Remark,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_Org_Get (MasterData.Org.cs:835)
    [HttpGet("/api/mst-org/get"), HttpPost("/api/mst-org/get"),
     HttpGet("/Mst_Org/Search"), HttpPost("/Mst_Org/Search"),
     HttpGet("/Mst_Org/GetAllActive"), HttpPost("/Mst_Org/GetAllActive"),
     HttpGet("/Mst_Org/GetAllOrg"), HttpPost("/Mst_Org/GetAllOrg"),
     HttpGet("/Mst_Org/GetOrgsNotInSolution"), HttpPost("/Mst_Org/GetOrgsNotInSolution"),
     HttpPost("/MstOrg/WA_Mst_Org_Get")]
    public async Task<IActionResult> Get([FromBody] MstOrgSearchReq? body = null, [FromQuery] MstOrgSearchReq? query = null)
    {
        var req = body ?? query ?? new MstOrgSearchReq();
        var q = db.MstOrgs.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.OrgParent))
        {
            var op = req.OrgParent.Trim();
            q = q.Where(x => x.OrgParent == op);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
        }
        if (!string.IsNullOrWhiteSpace(req.MST))
        {
            var mst = req.MST.Trim();
            q = q.Where(x => x.MST == mst);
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
                EF.Functions.Like(x.OrgID.ToLower(), pat, "\\") ||
                (x.MST != null && EF.Functions.Like(x.MST.ToLower(), pat, "\\")) ||
                (x.Remark != null && (EF.Functions.Like(x.Remark.ToLower(), pat, "\\") || EF.Functions.Like(x.Remark, patRaw, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.OrgID)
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
            Provenance = "port 1:1 MstOrgController.cs::WA_Mst_Org_Get — Mst_Org",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Org = projected,
            Data = new { Lst_Mst_Org = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_Org_Create (MasterData.Org.cs:95)
    [HttpPost("/api/mst-org/create"), HttpPost("/Mst_Org/Create"),
     HttpPost("/MstOrg/WA_Mst_Org_Create")]
    public async Task<IActionResult> Create([FromBody] MstOrgWriteReq? req)
    {
        var item = req?.Mst_Org ?? (req != null ? new MstOrgItemReq
        {
            OrgID = req.OrgID,
            NetworkID = req.NetworkID,
            OrgParent = req.OrgParent,
            OrgBUCode = req.OrgBUCode,
            OrgBUPattern = req.OrgBUPattern,
            OrgLevel = req.OrgLevel,
            MST = req.MST,
            Remark = req.Remark,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var orgId = item?.OrgID?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(orgId))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_Create_InvalidOrgID, Message = "Thiếu OrgID." });

        if (await db.MstOrgs.AnyAsync(x => x.OrgID == orgId))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgExist, Message = $"Tổ chức '{orgId}' đã tồn tại." });

        var parentId = string.IsNullOrWhiteSpace(item?.OrgParent) ? null : item!.OrgParent!.Trim();
        var buCode = orgId;
        var level = 1;
        if (parentId != null)
        {
            var parent = await db.MstOrgs.AsNoTracking().FirstOrDefaultAsync(x => x.OrgID == parentId);
            if (parent == null)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, Message = $"Không tìm thấy tổ chức cha '{parentId}'." });
            if (parent.FlagActive != "1")
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_FlagActiveNotMatched, Message = $"Tổ chức cha '{parentId}' không hoạt động." });
            buCode = string.IsNullOrWhiteSpace(parent.OrgBUCode) ? $"{parentId}.{orgId}" : $"{parent.OrgBUCode}.{orgId}";
            level = parent.OrgLevel + 1;
        }

        var entity = new MstOrgEntity
        {
            OrgID = orgId,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            OrgParent = parentId,
            OrgBUCode = buCode,
            OrgBUPattern = $"{buCode}%",
            OrgLevel = item?.OrgLevel ?? level,
            MST = string.IsNullOrWhiteSpace(item?.MST) ? null : item!.MST!.Trim(),
            Remark = item?.Remark?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstOrgs.Add(entity);
        await db.SaveChangesAsync();

        var nntName = await db.MstNnts.AsNoTracking().Where(n => n.OrgID == orgId).Select(n => n.NNTFullName).FirstOrDefaultAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstOrgController.cs::WA_Mst_Org_Create — Mst_Org",
            Mst_Org = Project(entity, nntName)
        });
    }

    // 3. WA_Mst_Org_Update (partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-org/update"), HttpPut("/api/mst-org/update"),
     HttpPost("/Mst_Org/Update"), HttpPut("/Mst_Org/Update"),
     HttpPost("/MstOrg/WA_Mst_Org_Update")]
    public async Task<IActionResult> Update([FromBody] MstOrgWriteReq? req)
    {
        var item = req?.Mst_Org ?? (req != null ? new MstOrgItemReq
        {
            OrgID = req.OrgID,
            NetworkID = req.NetworkID,
            OrgParent = req.OrgParent,
            OrgBUCode = req.OrgBUCode,
            OrgBUPattern = req.OrgBUPattern,
            OrgLevel = req.OrgLevel,
            MST = req.MST,
            Remark = req.Remark,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var orgId = item?.OrgID?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(orgId))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, Message = "Thiếu OrgID." });

        var entity = await db.MstOrgs.FirstOrDefaultAsync(x => x.OrgID == orgId);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, Message = $"Không tìm thấy tổ chức '{orgId}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_ORG.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("OrgParent", item?.OrgParent))
        {
            var newParent = string.IsNullOrWhiteSpace(item?.OrgParent) ? null : item!.OrgParent!.Trim();
            if (newParent != null)
            {
                if (newParent == orgId)
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_Create_InvalidOrgID, Message = "OrgParent không thể trùng OrgID." });
                var parent = await db.MstOrgs.AsNoTracking().FirstOrDefaultAsync(x => x.OrgID == newParent);
                if (parent == null)
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, Message = $"Không tìm thấy tổ chức cha '{newParent}'." });
                if (parent.FlagActive != "1")
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_FlagActiveNotMatched, Message = $"Tổ chức cha '{newParent}' không hoạt động." });
                var buCode = string.IsNullOrWhiteSpace(parent.OrgBUCode) ? $"{newParent}.{orgId}" : $"{parent.OrgBUCode}.{orgId}";
                entity.OrgBUCode = buCode;
                entity.OrgBUPattern = $"{buCode}%";
                entity.OrgLevel = parent.OrgLevel + 1;
            }
            else
            {
                entity.OrgBUCode = orgId;
                entity.OrgBUPattern = $"{orgId}%";
                entity.OrgLevel = 1;
            }
            entity.OrgParent = newParent;
        }
        if (ShouldUpd("OrgBUCode", item?.OrgBUCode) && item?.OrgBUCode != null)
            entity.OrgBUCode = item.OrgBUCode.Trim();
        if (ShouldUpd("OrgBUPattern", item?.OrgBUPattern) && item?.OrgBUPattern != null)
            entity.OrgBUPattern = item.OrgBUPattern.Trim();
        if (ShouldUpd("OrgLevel", item?.OrgLevel) && item?.OrgLevel != null)
            entity.OrgLevel = item.OrgLevel.Value;
        if (ShouldUpd("MST", item?.MST))
            entity.MST = string.IsNullOrWhiteSpace(item?.MST) ? null : item!.MST!.Trim();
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
            Provenance = "port 1:1 MstOrgController.cs::WA_Mst_Org_Update — Mst_Org",
            Mst_Org = Project(entity, nntName)
        });
    }

    // 4. Delete
    [HttpPost("/api/mst-org/delete"), HttpDelete("/api/mst-org/delete"),
     HttpPost("/Mst_Org/Delete"),
     HttpPost("/MstOrg/WA_Mst_Org_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstOrgWriteReq? body = null, [FromQuery] string? orgID = null)
    {
        var orgId = (body?.OrgID ?? body?.Mst_Org?.OrgID ?? orgID)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(orgId))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, Message = "Thiếu OrgID." });

        var entity = await db.MstOrgs.FirstOrDefaultAsync(x => x.OrgID == orgId);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Org_CheckDB_OrgNotFound, Message = $"Không tìm thấy tổ chức '{orgId}'." });

        db.MstOrgs.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstOrgController.cs::WA_Mst_Org_Delete — Mst_Org",
            OrgID = orgId
        });
    }
}

public class MstOrgSearchReq
{
    public string? OrgID { get; set; }
    public string? OrgParent { get; set; }
    public string? NetworkID { get; set; }
    public string? MST { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstOrgWriteReq
{
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgParent { get; set; }
    public string? OrgBUCode { get; set; }
    public string? OrgBUPattern { get; set; }
    public int? OrgLevel { get; set; }
    public string? MST { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstOrgItemReq? Mst_Org { get; set; }
}

public class MstOrgItemReq
{
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgParent { get; set; }
    public string? OrgBUCode { get; set; }
    public string? OrgBUPattern { get; set; }
    public int? OrgLevel { get; set; }
    public string? MST { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
