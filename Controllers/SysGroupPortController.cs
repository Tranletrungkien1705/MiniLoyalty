using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 SysGroupController.cs &amp; System.cs:2171-3800 + zTemp.cs:1034 — Sys_Group &amp; Sys_UserInGroup
/// (WA_Sys_Group_Get / WA_Sys_Group_Create / WA_Sys_Group_Update / WA_Sys_Group_Delete / DeleteMultiple + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class SysGroupController(AppDbContext db) : ControllerBase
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

    private static object Project(SysGroupEntity x) => new
    {
        x.GroupCode,
        x.NetworkID,
        x.MST,
        x.GroupName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Sys_Group_Get (System.cs:2171)
    [HttpGet("/api/sys-group/get"), HttpPost("/api/sys-group/get"),
     HttpGet("/Sys_Group/Search"), HttpPost("/Sys_Group/Search"),
     HttpGet("/Sys_Group/GetAllActive"), HttpPost("/Sys_Group/GetAllActive"),
     HttpGet("/Sys_Group/GetByGroupCode"), HttpPost("/Sys_Group/GetByGroupCode"),
     HttpPost("/SysGroup/WA_Sys_Group_Get")]
    public async Task<IActionResult> Get([FromBody] SysGroupSearchReq? body = null, [FromQuery] SysGroupSearchReq? query = null)
    {
        var req = body ?? query ?? new SysGroupSearchReq();
        var q = db.SysGroups.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.GroupCode))
        {
            var gc = req.GroupCode.Trim();
            q = q.Where(x => x.GroupCode == gc);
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
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flags = req.FlagActive.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (flags.Count > 0) q = q.Where(x => flags.Contains(x.FlagActive));
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            var patRaw = $"%{req.KeyWord.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.GroupCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.GroupName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.GroupName, patRaw, "\\") ||
                (x.MST != null && EF.Functions.Like(x.MST.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.GroupCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var gCodes = rows.Select(r => r.GroupCode).ToList();
        var gMap = rows.ToDictionary(r => r.GroupCode);
        var seesUsers = VinaCore.Core.Security.VinaScreenRbacEndpoints.IsAdminPrincipal(User); // thành viên nhóm chỉ quản trị xem
        var userInGroups = await db.SysUserInGroups.AsNoTracking()
            .Where(u => seesUsers && gCodes.Contains(u.GroupCode))
            .OrderBy(u => u.GroupCode).ThenBy(u => u.UserCode)
            .ToListAsync();
        var uCodes = userInGroups.Select(u => u.UserCode).Distinct().ToList();
        var uMap = await db.SysUsers.AsNoTracking()
            .Where(u => uCodes.Contains(u.UserCode))
            .ToDictionaryAsync(u => u.UserCode);

        var projectedUsers = userInGroups.Select(u =>
        {
            uMap.TryGetValue(u.UserCode, out var su);
            gMap.TryGetValue(u.GroupCode, out var sg);
            return (object)new
            {
                u.GroupCode,
                u.UserCode,
                u.MST,
                u.LogLUDTimeUTC,
                u.LogLUBy,
                su_UserCode = su?.UserCode ?? u.UserCode,
                su_UserName = su?.UserName ?? "",
                su_FlagSysAdmin = su?.FlagSysAdmin ?? "0",
                su_FlagActive = su?.FlagActive ?? "1",
                sg_GroupCode = sg?.GroupCode ?? u.GroupCode,
                sg_GroupName = sg?.GroupName ?? "",
                sg_FlagActive = sg?.FlagActive ?? "1"
            };
        }).ToList();

        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 SysGroupController.cs::WA_Sys_Group_Get — Sys_Group",
            MySummaryTable = new { MyCount = myCount },
            Lst_Sys_Group = projected,
            Lst_Sys_UserInGroup = projectedUsers,
            Data = new { Lst_Sys_Group = projected, Lst_Sys_UserInGroup = projectedUsers, Total = myCount }
        });
    }

    // 2. WA_Sys_Group_Create (zTemp.cs:1034 / System.cs:2772)
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [HttpPost("/api/sys-group/create"), HttpPost("/Sys_Group/Create"),
     HttpPost("/SysGroup/WA_Sys_Group_Create")]
    public async Task<IActionResult> Create([FromBody] SysGroupWriteReq? req)
    {
        var item = req?.Sys_Group ?? (req != null ? new SysGroupItemReq
        {
            GroupCode = req.GroupCode,
            NetworkID = req.NetworkID,
            MST = req.MST,
            GroupName = req.GroupName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.GroupCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_Create_InvalidGroupCode, Message = "Thiếu GroupCode." });

        if (await db.SysGroups.AnyAsync(x => x.GroupCode == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeExist, Message = $"Nhóm '{code}' đã tồn tại." });

        var name = item?.GroupName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_Create_InvalidGroupName, Message = "Thiếu GroupName." });

        var actor = Actor(req?.WAUserCode ?? item?.LogLUBy);
        var actorUser = await db.SysUsers.AsNoTracking().FirstOrDefaultAsync(u => u.UserCode == actor);

        var entity = new SysGroupEntity
        {
            GroupCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            MST = !string.IsNullOrWhiteSpace(item?.MST) ? item!.MST!.Trim() : actorUser?.MST,
            GroupName = name,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = actor
        };
        db.SysGroups.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 SysGroupController.cs::WA_Sys_Group_Create — Sys_Group",
            Sys_Group = Project(entity)
        });
    }

    // 3. WA_Sys_Group_Update (System.cs:3165 — partial PUT Ft_Cols_Upd anti-wipe)
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [HttpPost("/api/sys-group/update"), HttpPut("/api/sys-group/update"),
     HttpPost("/Sys_Group/Update"), HttpPut("/Sys_Group/Update"),
     HttpPost("/SysGroup/WA_Sys_Group_Update")]
    public async Task<IActionResult> Update([FromBody] SysGroupWriteReq? req)
    {
        var item = req?.Sys_Group ?? (req != null ? new SysGroupItemReq
        {
            GroupCode = req.GroupCode,
            NetworkID = req.NetworkID,
            MST = req.MST,
            GroupName = req.GroupName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.GroupCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_Update_InvalidGroupCode, Message = "Thiếu GroupCode." });

        var entity = await db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, Message = $"Không tìm thấy nhóm '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"SYS_GROUP.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("GroupName", item?.GroupName) && item?.GroupName != null)
        {
            var name = item.GroupName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_Update_InvalidGroupName, Message = "GroupName không được rỗng." });
            entity.GroupName = name;
        }
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpd("NetworkID", item?.NetworkID) && !string.IsNullOrWhiteSpace(item?.NetworkID))
            entity.NetworkID = item!.NetworkID!.Trim();
        if (ShouldUpd("MST", item?.MST))
            entity.MST = item?.MST?.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 SysGroupController.cs::WA_Sys_Group_Update — Sys_Group",
            Sys_Group = Project(entity)
        });
    }

    // 4. WA_Sys_Group_Delete (System.cs:3568 — xóa đồng bộ Sys_UserInGroup + Sys_Access + Sys_Group trong transaction)
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [HttpPost("/api/sys-group/delete"), HttpDelete("/api/sys-group/delete"),
     HttpPost("/Sys_Group/Delete"),
     HttpPost("/SysGroup/WA_Sys_Group_Delete")]
    public async Task<IActionResult> Delete([FromBody] SysGroupWriteReq? body = null, [FromQuery] string? groupCode = null)
    {
        var code = (body?.GroupCode ?? body?.Sys_Group?.GroupCode ?? groupCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, Message = "Thiếu GroupCode." });

        var entity = await db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, Message = $"Không tìm thấy nhóm '{code}'." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var uigs = await db.SysUserInGroups.Where(u => u.GroupCode == code).ToListAsync();
            if (uigs.Count > 0) db.SysUserInGroups.RemoveRange(uigs);

            var accs = await db.SysAccesses.Where(a => a.GroupCode == code).ToListAsync();
            if (accs.Count > 0) db.SysAccesses.RemoveRange(accs);

            db.SysGroups.Remove(entity);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return Ok(new { Success = true, Provenance = "port 1:1 SysGroupController.cs::WA_Sys_Group_Delete — Sys_Group", GroupCode = code });
    }

    // 5. DeleteMultiple (WebAPI Sys_Group/DeleteMultiple)
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [HttpPost("/api/sys-group/delete-multiple"), HttpPost("/Sys_Group/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] List<SysGroupItemReq>? items)
    {
        if (items == null || items.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, Message = "Danh sách GroupCode rỗng." });

        var codes = items.Select(i => i.GroupCode?.Trim() ?? "").Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();
        if (codes.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, Message = "Thiếu GroupCode." });

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var groups = await db.SysGroups.Where(g => codes.Contains(g.GroupCode)).ToListAsync();
            if (groups.Count != codes.Count)
            {
                await tx.RollbackAsync();
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Group_CheckDB_GroupCodeNotFound, Message = "Có GroupCode không tồn tại." });
            }

            var uigs = await db.SysUserInGroups.Where(u => codes.Contains(u.GroupCode)).ToListAsync();
            if (uigs.Count > 0) db.SysUserInGroups.RemoveRange(uigs);
            var accs = await db.SysAccesses.Where(a => codes.Contains(a.GroupCode)).ToListAsync();
            if (accs.Count > 0) db.SysAccesses.RemoveRange(accs);
            db.SysGroups.RemoveRange(groups);

            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return Ok(new { Success = true, Provenance = "port 1:1 SysGroupController.cs::DeleteMultiple — Sys_Group", Deleted = codes });
    }
}

public class SysGroupSearchReq
{
    public string? GroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? MST { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class SysGroupWriteReq
{
    public string? GroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? MST { get; set; }
    public string? GroupName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public SysGroupItemReq? Sys_Group { get; set; }
}

public class SysGroupItemReq
{
    public string? GroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? MST { get; set; }
    public string? GroupName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
