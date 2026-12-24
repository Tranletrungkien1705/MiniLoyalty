using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MapUserInNotifyTypeController.cs &amp; Master.cs:37689-40138 — Map_UserInNotifyType, Mst_ManageNotify &amp; Mst_NotifyType
/// (WA_Map_UserInNotifyType_Get / WA_Map_UserInNotifyType_Save hỗ trợ uncheck-all &amp; chống wipe user ẩn / WA_Mst_ManageNotify_Create).
/// </summary>
[Authorize]
public class MapUserInNotifyTypeController(AppDbContext db) : ControllerBase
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

    // 1. WA_Map_UserInNotifyType_Get (Master.cs:39113)
    [HttpGet("/api/map-user-in-notify-type/get"), HttpPost("/api/map-user-in-notify-type/get"),
     HttpGet("/Map_UserInNotifyType/Get"), HttpPost("/Map_UserInNotifyType/Get"),
     HttpPost("/MapUserInNotifyType/WA_Map_UserInNotifyType_Get")]
    public async Task<IActionResult> Get([FromBody] MapUserInNotifyTypeGetReq? body = null, [FromQuery] MapUserInNotifyTypeGetReq? query = null)
    {
        var req = body ?? query ?? new MapUserInNotifyTypeGetReq();
        var q = db.MapUserInNotifyTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.UserCode))
        {
            var uc = req.UserCode.Trim();
            q = q.Where(x => x.UserCode == uc);
        }
        if (!string.IsNullOrWhiteSpace(req.NotifyType))
        {
            var nt = req.NotifyType.Trim();
            q = q.Where(x => x.NotifyType == nt);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagNotify))
        {
            var fn = req.FlagNotify.Trim();
            q = q.Where(x => x.FlagNotify == fn);
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            q = q.Where(x =>
                EF.Functions.Like(x.UserCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.NotifyType.ToLower(), pat, "\\"));
        }

        var rows = await q.OrderBy(x => x.UserCode).ThenBy(x => x.NotifyType).AsNoTracking().ToListAsync();
        var notifyTypes = await db.MstNotifyTypes.AsNoTracking().OrderBy(x => x.NotifyType).ToListAsync();
        var manageUsers = await db.MstManageNotifies.AsNoTracking().OrderBy(x => x.UserCode).ToListAsync();

        var ntMap = notifyTypes.ToDictionary(n => n.NotifyType, n => n.NotifyDesc ?? n.NotifyType, StringComparer.OrdinalIgnoreCase);
        var userMap = manageUsers.ToDictionary(u => u.UserCode, u => u.UserName ?? u.UserCode, StringComparer.OrdinalIgnoreCase);

        var projected = rows.Select(r => new
        {
            r.UserCode,
            UserName = userMap.TryGetValue(r.UserCode, out var un) ? un : r.UserCode,
            r.NotifyType,
            NotifyDesc = ntMap.TryGetValue(r.NotifyType, out var nd) ? nd : r.NotifyType,
            r.FlagNotify,
            r.LogLUDTimeUTC,
            r.LogLUBy
        }).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MapUserInNotifyTypeController.cs::WA_Map_UserInNotifyType_Get — Map_UserInNotifyType",
            MySummaryTable = new { MyCount = projected.Count },
            Lst_Map_UserInNotifyType = projected,
            Lst_Mst_NotifyType = notifyTypes,
            Lst_Mst_ManageNotify = manageUsers,
            Data = new
            {
                Lst_Map_UserInNotifyType = projected,
                Lst_Mst_NotifyType = notifyTypes,
                Lst_Mst_ManageNotify = manageUsers,
                Total = projected.Count
            }
        });
    }

    // 2. WA_Map_UserInNotifyType_Save (Master.cs:39804-40138)
    // Hỗ trợ uncheck-all cho UserCode mục tiêu & tuyệt đối KHÔNG wipe dữ liệu của các user ẩn khác!
    [HttpPost("/api/map-user-in-notify-type/save"), HttpPut("/api/map-user-in-notify-type/save"),
     HttpPost("/Map_UserInNotifyType/Save"), HttpPut("/Map_UserInNotifyType/Save"),
     HttpPost("/MapUserInNotifyType/WA_Map_UserInNotifyType_Save")]
    public async Task<IActionResult> Save([FromBody] MapUserInNotifyTypeSaveReq? req)
    {
        if (req == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_UserInNotifyType_SaveX_Input_InvoiceTblNotFound, Message = "Thiếu payload Map_UserInNotifyType." });

        var targetUser = (req.TargetUserCode ?? req.UserCode)?.Trim();
        var list = req.Lst_Map_UserInNotifyType;

        if (list == null && string.IsNullOrWhiteSpace(targetUser))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_UserInNotifyType_SaveX_Input_InvoiceTblNotFound, Message = "Thiếu bảng Lst_Map_UserInNotifyType." });

        if (req.Scoped && (list == null || list.Count == 0))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid, Message = "Danh sách Lst_Map_UserInNotifyType rỗng khi scoped=true." });

        var isDelete = string.Equals(req.FlagIsDelete?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "Y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

        var hasItems = list != null && list.Count > 0;
        var isUncheckAll = string.Equals(req.FlagUncheckAll?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
            || (req.AllowUncheckAll && !hasItems);

        if (!isUncheckAll && !hasItems)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid, Message = "Danh sách Lst_Map_UserInNotifyType rỗng." });

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? req.LogLUBy);
        var affected = new List<MapUserInNotifyTypeEntity>();

        if (isUncheckAll && !string.IsNullOrWhiteSpace(targetUser))
        {
            // Uncheck-all chỉ tác động lên đúng targetUser — giữ nguyên toàn bộ user ẩn khác!
            var userRows = await db.MapUserInNotifyTypes.Where(x => x.UserCode == targetUser).ToListAsync();
            if (isDelete)
            {
                db.MapUserInNotifyTypes.RemoveRange(userRows);
            }
            else
            {
                if (userRows.Count == 0)
                {
                    var allTypes = await db.MstNotifyTypes.AsNoTracking().ToListAsync();
                    foreach (var nt in allTypes)
                    {
                        var row = new MapUserInNotifyTypeEntity
                        {
                            UserCode = targetUser,
                            NotifyType = nt.NotifyType,
                            FlagNotify = "0",
                            LogLUDTimeUTC = now,
                            LogLUBy = actor
                        };
                        db.MapUserInNotifyTypes.Add(row);
                        affected.Add(row);
                    }
                }
                else
                {
                    foreach (var row in userRows)
                    {
                        row.FlagNotify = "0";
                        row.LogLUDTimeUTC = now;
                        row.LogLUBy = actor;
                        affected.Add(row);
                    }
                }
            }
            await db.SaveChangesAsync();
            return Ok(new { Success = true, Action = isDelete ? "DELETE_USER" : "UNCHECK_ALL", TargetUserCode = targetUser, SavedCount = affected.Count, Lst_Map_UserInNotifyType = affected });
        }

        // Chỉ cập nhật/xóa đúng các cặp (UserCode, NotifyType) gửi lên — chống wipe user ẩn!
        foreach (var item in list!)
        {
            var uc = (item.UserCode ?? targetUser ?? "").Trim();
            var nt = (item.NotifyType ?? "").Trim();
            if (string.IsNullOrWhiteSpace(uc) || string.IsNullOrWhiteSpace(nt))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid, Message = "UserCode và NotifyType không được để trống." });

            var existing = await db.MapUserInNotifyTypes.FirstOrDefaultAsync(x => x.UserCode == uc && x.NotifyType == nt);
            if (isDelete)
            {
                if (existing != null) db.MapUserInNotifyTypes.Remove(existing);
                continue;
            }

            if (existing == null)
            {
                var entity = new MapUserInNotifyTypeEntity
                {
                    UserCode = uc,
                    NotifyType = nt,
                    FlagNotify = item.FlagNotify == "1" ? "1" : "0",
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.MapUserInNotifyTypes.Add(entity);
                affected.Add(entity);
            }
            else
            {
                if (item.FlagNotify != null)
                    existing.FlagNotify = item.FlagNotify == "1" ? "1" : "0";
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                affected.Add(existing);
            }
        }

        await db.SaveChangesAsync();
        return Ok(new { Success = true, Action = isDelete ? "DELETE" : "SAVE", SavedCount = affected.Count, Lst_Map_UserInNotifyType = affected });
    }

    // 3. WA_Mst_ManageNotify_Create (Master.cs:38046 & 38789-38942)
    [HttpPost("/api/mst-manage-notify/create"), HttpPost("/Mst_ManageNotify/Create"),
     HttpPost("/MapUserInNotifyType/WA_Mst_ManageNotify_Create")]
    public async Task<IActionResult> CreateManageNotify([FromBody] MstManageNotifyCreateReq? req)
    {
        var src = req?.Mst_ManageNotify ?? req;
        var userCode = (src?.UserCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(userCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ManageNotify_Create_InvalidUserCode, Message = "UserCode không hợp lệ." });

        if (await db.MstManageNotifies.AnyAsync(x => x.UserCode == userCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ManageNotify_CheckDB_UserCodeExist, Message = $"UserCode '{userCode}' đã tồn tại trong Mst_ManageNotify." });

        var now = NowUtc();
        var actor = Actor(req?.WAUserCode ?? src?.LogLUBy);
        var userName = string.IsNullOrWhiteSpace(src?.UserName) ? userCode : src!.UserName!.Trim();

        var manage = new MstManageNotifyEntity
        {
            UserCode = userCode,
            UserName = userName,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.MstManageNotifies.Add(manage);

        // Master.cs:38884 — tự động khởi tạo Map_UserInNotifyType theo Mst_NotifyType.DefaultActive khi AutoSeed bật
        var autoSeed = req?.AutoSeed ?? src?.AutoSeed ?? true;
        var createdMaps = new List<MapUserInNotifyTypeEntity>();
        if (autoSeed)
        {
            var notifyTypes = await db.MstNotifyTypes.AsNoTracking().ToListAsync();
            foreach (var nt in notifyTypes)
            {
                if (!await db.MapUserInNotifyTypes.AnyAsync(m => m.UserCode == userCode && m.NotifyType == nt.NotifyType))
                {
                    var map = new MapUserInNotifyTypeEntity
                    {
                        UserCode = userCode,
                        NotifyType = nt.NotifyType,
                        FlagNotify = nt.DefaultActive == "1" ? "1" : "0",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    db.MapUserInNotifyTypes.Add(map);
                    createdMaps.Add(map);
                }
            }
        }

        await db.SaveChangesAsync();
        return Ok(new { Success = true, Data = manage, CreatedNotifyMaps = createdMaps.Count });
    }

    // 4. Delete Mst_ManageNotify (cascade Map_UserInNotifyType của đúng UserCode đó)
    [HttpPost("/api/mst-manage-notify/delete"), HttpDelete("/api/mst-manage-notify/delete")]
    public async Task<IActionResult> DeleteManageNotify([FromBody] MstManageNotifyKeyReq? body = null, [FromQuery] string? UserCode = null)
    {
        var uc = (body?.UserCode ?? UserCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(uc))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ManageNotify_Create_InvalidUserCode, Message = "UserCode là bắt buộc." });

        var manage = await db.MstManageNotifies.FirstOrDefaultAsync(x => x.UserCode == uc);
        if (manage == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ManageNotify_CheckDB_UserCodeNotFound, Message = $"Không tìm thấy người quản lý thông báo '{uc}'." });

        var maps = await db.MapUserInNotifyTypes.Where(x => x.UserCode == uc).ToListAsync();
        db.MapUserInNotifyTypes.RemoveRange(maps);
        db.MstManageNotifies.Remove(manage);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, DeletedUserCode = uc, DeletedMaps = maps.Count });
    }
}

public class MapUserInNotifyTypeGetReq
{
    public string? UserCode { get; set; }
    public string? NotifyType { get; set; }
    public string? FlagNotify { get; set; }
    public string? KeyWord { get; set; }
}

public class MapUserInNotifyTypeItemReq
{
    public string? UserCode { get; set; }
    public string? NotifyType { get; set; }
    public string? FlagNotify { get; set; }
}

public class MapUserInNotifyTypeSaveReq
{
    public string? FlagIsDelete { get; set; }
    public string? FlagUncheckAll { get; set; }
    public bool AllowUncheckAll { get; set; }
    public bool Scoped { get; set; }
    public string? TargetUserCode { get; set; }
    public string? UserCode { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
    public List<MapUserInNotifyTypeItemReq>? Lst_Map_UserInNotifyType { get; set; }
}

public class MstManageNotifyCreateReq
{
    public string? UserCode { get; set; }
    public string? UserName { get; set; }
    public bool? AutoSeed { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
    public MstManageNotifyCreateReq? Mst_ManageNotify { get; set; }
}

public class MstManageNotifyKeyReq
{
    public string? UserCode { get; set; }
}
