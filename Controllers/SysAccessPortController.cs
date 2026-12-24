using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 SysAccessController.cs &amp; System.cs:514-1365 — Sys_Access
/// (WA_Sys_Access_Get / WA_Sys_Access_Save + anti-wipe Scoped=true + transaction).
/// </summary>
[Authorize]
public class SysAccessController(AppDbContext db) : ControllerBase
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

    // 1. WA_Sys_Access_Get (System.cs:514)
    [HttpGet("/api/sys-access/get"), HttpPost("/api/sys-access/get"),
     HttpGet("/Sys_Access/Search"), HttpPost("/Sys_Access/Search"),
     HttpGet("/Sys_Access/Get"), HttpPost("/Sys_Access/Get"),
     HttpGet("/Sys_Access/GetByGroupCode"), HttpPost("/Sys_Access/GetByGroupCode"),
     HttpGet("/Sys_Access/GetByObjectCode"), HttpPost("/Sys_Access/GetByObjectCode"),
     HttpGet("/Sys_Access/GetAllFunctionBy_ObjectCode"), HttpPost("/Sys_Access/GetAllFunctionBy_ObjectCode"),
     HttpPost("/SysAccess/WA_Sys_Access_Get")]
    public async Task<IActionResult> Get([FromBody] SysAccessSearchReq? body = null, [FromQuery] SysAccessSearchReq? query = null)
    {
        var req = body ?? query ?? new SysAccessSearchReq();
        var q = db.SysAccesses.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.GroupCode))
        {
            var gc = req.GroupCode.Trim();
            q = q.Where(x => x.GroupCode == gc);
        }
        if (!string.IsNullOrWhiteSpace(req.ObjectCode))
        {
            var oc = req.ObjectCode.Trim();
            q = q.Where(x => x.ObjectCode == oc);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            q = q.Where(x =>
                EF.Functions.Like(x.GroupCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ObjectCode.ToLower(), pat, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.GroupCode).ThenBy(x => x.ObjectCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var oCodes = rows.Select(r => r.ObjectCode).Distinct().ToList();
        var oMap = await db.SysObjects.AsNoTracking()
            .Where(o => oCodes.Contains(o.ObjectCode))
            .ToDictionaryAsync(o => o.ObjectCode);

        var projected = rows.Select(r =>
        {
            oMap.TryGetValue(r.ObjectCode, out var so);
            return (object)new
            {
                r.GroupCode,
                r.ObjectCode,
                r.NetworkID,
                r.LogLUDTimeUTC,
                r.LogLUBy,
                so_ObjectCode = so?.ObjectCode ?? r.ObjectCode,
                so_ObjectName = so?.ObjectName ?? "",
                so_ServiceCode = so?.ServiceCode ?? "",
                so_ObjectType = so?.ObjectType ?? "",
                so_FlagExecModal = so?.FlagExecModal ?? "0",
                so_FlagActive = so?.FlagActive ?? "1"
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 SysAccessController.cs::WA_Sys_Access_Get — Sys_Access",
            MySummaryTable = new { MyCount = myCount },
            Lst_Sys_Access = projected,
            Data = new { Lst_Sys_Access = projected, Total = myCount }
        });
    }

    // 2. WA_Sys_Access_Save (System.cs:852, 1057)
    [HttpPost("/api/sys-access/save"), HttpPut("/api/sys-access/save"),
     HttpPost("/Sys_Access/SaveMenuButtonInGroup"), HttpPost("/Sys_Access/SaveFuncInMenu"),
     HttpPost("/SysAccess/WA_Sys_Access_Save")]
    public async Task<IActionResult> Save([FromBody] SysAccessSaveReq? req)
    {
        var groupCode = (req?.Sys_Group?.GroupCode ?? req?.GroupCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(groupCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, Message = "Thiếu GroupCode." });

        var grp = await db.SysGroups.FirstOrDefaultAsync(g => g.GroupCode == groupCode);
        if (grp == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, Message = $"Không tìm thấy nhóm '{groupCode}'." });

        if (req?.Lst_Sys_Access == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Access_Save_InputTblDtlNotFound, Message = "Thiếu bảng Lst_Sys_Access." });

        // Anti-wipe: khi Scoped == true (lưu từ lưới có chọn/lọc), không cho phép ghi đè trắng toàn bộ nếu chưa bật AllowClearAll
        if (req.Scoped && req.Lst_Sys_Access.Count == 0 && !req.AllowClearAll)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Access_Save_InputTblDtlNotFound, Message = "Danh sách Lst_Sys_Access rỗng (Scoped=true)." });

        var distinctCodes = req.Lst_Sys_Access
            .Select(x => x.ObjectCode?.Trim() ?? "")
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var objs = await db.SysObjects.AsNoTracking()
            .Where(o => distinctCodes.Contains(o.ObjectCode))
            .ToDictionaryAsync(o => o.ObjectCode, StringComparer.OrdinalIgnoreCase);

        foreach (var oc in distinctCodes)
        {
            if (!objs.TryGetValue(oc, out var so))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Object_CheckDB_ObjectCodeNotFound, Message = $"Không tìm thấy ObjectCode '{oc}'." });
            if (so.FlagActive != "1")
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Object_CheckDB_FlagActiveNotMatched, Message = $"ObjectCode '{oc}' không hoạt động." });
        }

        var nowUtc = NowUtc();
        var actor = Actor(req.WAUserCode);
        var networkId = string.IsNullOrWhiteSpace(req.NetworkID) ? (string.IsNullOrWhiteSpace(grp.NetworkID) ? "3253935000" : grp.NetworkID) : req.NetworkID.Trim();

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            grp.LogLUDTimeUTC = nowUtc;
            grp.LogLUBy = actor;

            var existing = await db.SysAccesses.Where(a => a.GroupCode == groupCode).ToListAsync();
            if (existing.Count > 0) db.SysAccesses.RemoveRange(existing);
            await db.SaveChangesAsync();

            var newRows = distinctCodes.Select(oc => new SysAccessEntity
            {
                GroupCode = groupCode,
                ObjectCode = objs[oc].ObjectCode,
                NetworkID = networkId,
                LogLUDTimeUTC = nowUtc,
                LogLUBy = actor
            }).ToList();

            if (newRows.Count > 0) db.SysAccesses.AddRange(newRows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 SysAccessController.cs::WA_Sys_Access_Save — Sys_Access",
            GroupCode = groupCode,
            SavedCount = distinctCodes.Count
        });
    }
}

public class SysAccessSearchReq
{
    public string? GroupCode { get; set; }
    public string? ObjectCode { get; set; }
    public string? NetworkID { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class SysAccessSaveReq
{
    public string? GroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? WAUserCode { get; set; }
    public bool Scoped { get; set; }
    public bool AllowClearAll { get; set; }
    public SysAccessGroupRef? Sys_Group { get; set; }
    public List<SysAccessItemReq>? Lst_Sys_Access { get; set; }
}

public class SysAccessGroupRef
{
    public string? GroupCode { get; set; }
}

public class SysAccessItemReq
{
    public string? GroupCode { get; set; }
    public string? ObjectCode { get; set; }
    public string? so_ObjectType { get; set; }
}
