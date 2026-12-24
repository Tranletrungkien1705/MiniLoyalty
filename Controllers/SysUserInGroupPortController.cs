using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 SysUserInGroupController.cs &amp; zTemp.cs:1255-1476 — Sys_UserInGroup
/// (WA_Sys_UserInGroup_Get / WA_Sys_UserInGroup_Save + anti-wipe Scoped=true + transaction).
/// </summary>
[Authorize]
public class SysUserInGroupController(AppDbContext db) : ControllerBase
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

    // 1. Get / Search Sys_UserInGroup
    [HttpGet("/api/sys-user-in-group/get"), HttpPost("/api/sys-user-in-group/get"),
     HttpGet("/Sys_UserInGroup/Search"), HttpPost("/Sys_UserInGroup/Search"),
     HttpGet("/Sys_UserInGroup/Get"), HttpPost("/Sys_UserInGroup/Get"),
     HttpGet("/Sys_UserInGroup/GetByGroupCode"), HttpPost("/Sys_UserInGroup/GetByGroupCode"),
     HttpPost("/SysUserInGroup/WA_Sys_UserInGroup_Get")]
    public async Task<IActionResult> Get([FromBody] SysUserInGroupSearchReq? body = null, [FromQuery] SysUserInGroupSearchReq? query = null)
    {
        var req = body ?? query ?? new SysUserInGroupSearchReq();
        var q = db.SysUserInGroups.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.GroupCode))
        {
            var gc = req.GroupCode.Trim();
            q = q.Where(x => x.GroupCode == gc);
        }
        if (!string.IsNullOrWhiteSpace(req.UserCode))
        {
            var uc = req.UserCode.Trim();
            q = q.Where(x => x.UserCode == uc);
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
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            q = q.Where(x =>
                EF.Functions.Like(x.GroupCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.UserCode.ToLower(), pat, "\\") ||
                (x.MST != null && EF.Functions.Like(x.MST.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.GroupCode).ThenBy(x => x.UserCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var uCodes = rows.Select(r => r.UserCode).Distinct().ToList();
        var gCodes = rows.Select(r => r.GroupCode).Distinct().ToList();
        var uMap = await db.SysUsers.AsNoTracking().Where(u => uCodes.Contains(u.UserCode)).ToDictionaryAsync(u => u.UserCode);
        var gMap = await db.SysGroups.AsNoTracking().Where(g => gCodes.Contains(g.GroupCode)).ToDictionaryAsync(g => g.GroupCode);

        var projected = rows.Select(r =>
        {
            uMap.TryGetValue(r.UserCode, out var su);
            gMap.TryGetValue(r.GroupCode, out var sg);
            return (object)new
            {
                r.GroupCode,
                r.UserCode,
                r.NetworkID,
                r.MST,
                r.LogLUDTimeUTC,
                r.LogLUBy,
                su_UserCode = su?.UserCode ?? r.UserCode,
                su_UserName = su?.UserName ?? "",
                su_FlagSysAdmin = su?.FlagSysAdmin ?? "0",
                su_FlagActive = su?.FlagActive ?? "1",
                sg_GroupName = sg?.GroupName ?? "",
                sg_FlagActive = sg?.FlagActive ?? "1"
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 SysUserInGroupController.cs::WA_Sys_UserInGroup_Get — Sys_UserInGroup",
            MySummaryTable = new { MyCount = myCount },
            Lst_Sys_UserInGroup = projected,
            Data = new { Lst_Sys_UserInGroup = projected, Total = myCount }
        });
    }

    // 2. WA_Sys_UserInGroup_Save (zTemp.cs:1255 — Sys_UserInGroup_Save_New20191102)
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [HttpPost("/api/sys-user-in-group/save"), HttpPut("/api/sys-user-in-group/save"),
     HttpPost("/Sys_UserInGroup/Save"), HttpPut("/Sys_UserInGroup/Save"),
     HttpPost("/SysUserInGroup/WA_Sys_UserInGroup_Save")]
    public async Task<IActionResult> Save([FromBody] SysUserInGroupSaveReq? req)
    {
        var groupCode = (req?.Sys_Group?.GroupCode ?? req?.GroupCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(groupCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, Message = "Thiếu GroupCode." });

        var grp = await db.SysGroups.FirstOrDefaultAsync(g => g.GroupCode == groupCode);
        if (grp == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, Message = $"Không tìm thấy nhóm '{groupCode}'." });

        if (req?.Lst_Sys_UserInGroup == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_UserInGroup_Save_InputTblDtlNotFound, Message = "Thiếu bảng Lst_Sys_UserInGroup." });

        // Anti-wipe: khi Scoped == true (lưu từ lưới có chọn/lọc), chặn ghi đè trắng khi rỗng nếu chưa bật AllowClearAll
        if (req.Scoped && req.Lst_Sys_UserInGroup.Count == 0 && !req.AllowClearAll)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_UserInGroup_Save_InputTblDtlNotFound, Message = "Danh sách Lst_Sys_UserInGroup rỗng (Scoped=true)." });

        var distinctUsers = req.Lst_Sys_UserInGroup
            .Select(x => x.UserCode?.Trim() ?? "")
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var usersMap = await db.SysUsers.AsNoTracking()
            .Where(u => distinctUsers.Contains(u.UserCode))
            .ToDictionaryAsync(u => u.UserCode, StringComparer.OrdinalIgnoreCase);

        foreach (var uc in distinctUsers)
        {
            if (!usersMap.TryGetValue(uc, out var su))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_CheckDB_UserCodeNotFound, Message = $"Không tìm thấy người dùng '{uc}'." });
            if (su.FlagActive != "1")
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_CheckDB_FlagActiveNotMatched, Message = $"Người dùng '{uc}' không hoạt động." });
        }

        var nowUtc = NowUtc();
        var actor = Actor(req.WAUserCode);
        var actorEntity = await db.SysUsers.AsNoTracking().FirstOrDefaultAsync(u => u.UserCode == actor);
        var mst = !string.IsNullOrWhiteSpace(req.MST) ? req.MST.Trim() : (actorEntity?.MST ?? grp.MST ?? "0100100001");
        var networkId = !string.IsNullOrWhiteSpace(req.NetworkID) ? req.NetworkID.Trim() : (string.IsNullOrWhiteSpace(grp.NetworkID) ? "3253935000" : grp.NetworkID);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            grp.MST = mst;
            grp.LogLUDTimeUTC = nowUtc;
            grp.LogLUBy = actor;

            var existing = await db.SysUserInGroups.Where(u => u.GroupCode == groupCode).ToListAsync();
            if (existing.Count > 0) db.SysUserInGroups.RemoveRange(existing);
            await db.SaveChangesAsync();

            var newRows = distinctUsers.Select(uc => new SysUserInGroupEntity
            {
                GroupCode = groupCode,
                UserCode = usersMap[uc].UserCode,
                NetworkID = networkId,
                MST = mst,
                LogLUDTimeUTC = nowUtc,
                LogLUBy = actor
            }).ToList();

            if (newRows.Count > 0) db.SysUserInGroups.AddRange(newRows);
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
            Provenance = "port 1:1 SysUserInGroupController.cs::WA_Sys_UserInGroup_Save — Sys_UserInGroup",
            GroupCode = groupCode,
            SavedCount = distinctUsers.Count
        });
    }
}

public class SysUserInGroupSearchReq
{
    public string? GroupCode { get; set; }
    public string? UserCode { get; set; }
    public string? NetworkID { get; set; }
    public string? MST { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class SysUserInGroupSaveReq
{
    public string? GroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? MST { get; set; }
    public string? WAUserCode { get; set; }
    public bool Scoped { get; set; }
    public bool AllowClearAll { get; set; }
    public SysUserInGroupRef? Sys_Group { get; set; }
    public List<SysUserInGroupItemReq>? Lst_Sys_UserInGroup { get; set; }
}

public class SysUserInGroupRef
{
    public string? GroupCode { get; set; }
}

public class SysUserInGroupItemReq
{
    public string? GroupCode { get; set; }
    public string? UserCode { get; set; }
}
