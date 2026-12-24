using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;
using VinaCore.Core.Security;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Sys_UserController.cs — Sys_User &amp; Sys_UserInGroup (đủ 14 actions: Search,
/// GetByUserCode, GetByMST, CheckUserExistAccCenter, GetForCurrentUser, GetAllActive,
/// Create, CreateCP, Update, Delete, DeleteMultiple, Import, Export, ExportTemplate).
/// </summary>
[Authorize]
public class SysUserController(AppDbContext db) : ControllerBase
{

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
        return $"%{s}%";
    }

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }
    private static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";

    private IQueryable<SysUserEntity> ApplySearchFilter(string? orgId, string? keyWord, string? flagActive)
    {
        var q = db.SysUsers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(orgId))
        {
            var oid = orgId.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            q = q.Where(x => x.FlagActive == fa);
        }
        if (!string.IsNullOrWhiteSpace(keyWord))
        {
            var raw = keyWord.Trim();
            var patRaw = $"%{raw.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            var patLower = LikePat(raw);
            var all = SeesAll; // không cho dò email, số điện thoại qua từ khóa
            q = q.Where(x =>
                EF.Functions.Like(x.UserCode, patRaw, "\\") ||
                EF.Functions.Like(x.UserCode.ToLower(), patLower, "\\") ||
                EF.Functions.Like(x.UserName, patRaw, "\\") ||
                EF.Functions.Like(x.UserName.ToLower(), patLower, "\\") ||
                (all && x.EMail != null && (EF.Functions.Like(x.EMail, patRaw, "\\") || EF.Functions.Like(x.EMail.ToLower(), patLower, "\\"))) ||
                (all && x.PhoneNo != null && EF.Functions.Like(x.PhoneNo, patRaw, "\\")));
        }
        return q;
    }

    private bool SeesAll => VinaScreenRbacEndpoints.IsAdminPrincipal(User);

    // Người không phải quản trị chỉ cần mã và tên cho ô chọn người dùng.
    private object ProjectUser(SysUserEntity u) => !SeesAll ? new { u.UserCode, u.UserName } : (object)new
    {
        u.UserCode,
        u.NetworkID,
        u.UserName,
        // Không lộ password thật qua danh sách/chi tiết nhưng giữ field tương thích
        UserPassword = string.IsNullOrEmpty(u.UserPassword) ? "" : "******",
        u.PhoneNo,
        u.EMail,
        u.MST,
        u.OrganCode,
        u.DepartmentCode,
        u.Position,
        u.Avatar,
        u.UUID,
        u.FlagDLAdmin,
        u.FlagSysAdmin,
        u.FlagNNTAdmin,
        u.OrgID,
        u.CustomerCodeSys,
        u.CustomerCode,
        u.CustomerName,
        u.FlagActive,
        u.ACId,
        u.ACAvatar,
        ACAvatarUrl = u.ACAvatar,
        u.ACEmail,
        u.ACLanguage,
        u.ACName,
        u.ACPhone,
        u.ACTimeZone,
        u.mdcpo_DLCPCode,
        u.mdcp_DLCPName,
        u.mnnt_DealerType,
        u.CreateDTimeUTC,
        u.UpdateDTimeUTC,
        u.LogLUDTimeUTC,
        u.LogLUBy
    };

    // =========================================================================
    // 1. Search (Sys_UserController.cs:33)
    // =========================================================================
    [HttpGet("/api/sys-user/search"), HttpPost("/api/sys-user/search"),
     HttpGet("/Sys_User/Search"), HttpPost("/Sys_User/Search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? OrgID = null,
        [FromQuery] string? KeyWord = null,
        [FromQuery] string? FlagActive = null,
        [FromQuery] int Ft_PageIndex = 0,
        [FromQuery] int Ft_PageSize = 20)
    {
        var pageIndex = Math.Max(0, Ft_PageIndex);
        var pageSize = Ft_PageSize <= 0 ? 20 : Math.Min(Ft_PageSize, 200);

        var q = ApplySearchFilter(OrgID, KeyWord, FlagActive);
        var itemCount = await q.CountAsync();
        var items = await q.OrderBy(x => x.UserCode)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .AsNoTracking().ToListAsync();
        var pageCount = itemCount == 0 ? 0 : (int)Math.Ceiling((double)itemCount / pageSize);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Sys_UserController.cs::Search — Sys_User",
            Data = new
            {
                PageIndex = pageIndex,
                PageSize = pageSize,
                ItemCount = itemCount,
                PageCount = pageCount,
                DataList = items.Select(ProjectUser).ToList()
            }
        });
    }

    // =========================================================================
    // 2. GetByUserCode (Sys_UserController.cs:116)
    // =========================================================================
    [HttpGet("/api/sys-user/by-code"), HttpPost("/api/sys-user/by-code"),
     HttpGet("/Sys_User/GetByUserCode"), HttpPost("/Sys_User/GetByUserCode")]
    public async Task<IActionResult> GetByUserCode([FromQuery] string? UserCode = null)
    {
        if (string.IsNullOrWhiteSpace(UserCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_InvalidUserCode, Message = "invalid_usercode" });

        var code = UserCode.Trim();
        var u = await db.SysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == code);
        if (u == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_NotFound, Message = "Không tìm thấy người dùng." });

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Sys_UserController.cs::GetByUserCode — Sys_User",
            Data = ProjectUser(u)
        });
    }

    // =========================================================================
    // 3. GetByMST (Sys_UserController.cs:220)
    // =========================================================================
    [HttpGet("/api/sys-user/by-mst"), HttpPost("/api/sys-user/by-mst"),
     HttpGet("/Sys_User/GetByMST"), HttpPost("/Sys_User/GetByMST")]
    public async Task<IActionResult> GetByMST([FromQuery] string? MST = null)
    {
        List<SysUserEntity> list = [];
        if (!string.IsNullOrWhiteSpace(MST))
        {
            var mst = MST.Trim();
            list = await db.SysUsers.AsNoTracking().Where(x => x.MST == mst).OrderBy(x => x.UserCode).ToListAsync();
        }
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Sys_UserController.cs::GetByMST — Sys_User",
            Data = list.Select(ProjectUser).ToList()
        });
    }

    // =========================================================================
    // 4. CheckUserExistAccCenter (Sys_UserController.cs:322)
    // =========================================================================
    [HttpGet("/api/sys-user/check-acc-center"), HttpPost("/api/sys-user/check-acc-center"),
     HttpGet("/Sys_User/CheckUserExistAccCenter"), HttpPost("/Sys_User/CheckUserExistAccCenter")]
    public async Task<IActionResult> CheckUserExistAccCenter([FromQuery] string? Email = null)
    {
        if (string.IsNullOrWhiteSpace(Email))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_InvalidEmail, Message = "invalid_email" });

        var email = Email.Trim();
        var inos = await db.OsInosUsers.AsNoTracking().FirstOrDefaultAsync(x => x.Email == email);
        var sysUser = await db.SysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.EMail == email || x.UserCode == email);
        var flagExist = inos != null || sysUser != null;

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Sys_UserController.cs::CheckUserExistAccCenter — OS_Inos_User",
            Data = new
            {
                FlagExist = flagExist,
                User = inos != null
                    ? (object)new { inos.Id, inos.Name, inos.Email, inos.Language, inos.TimeZone, inos.Avatar, inos.EmailVerified }
                    : (sysUser != null ? new { Id = 0L, Name = sysUser.UserName, Email = sysUser.EMail ?? sysUser.UserCode, Language = sysUser.ACLanguage ?? "vi", TimeZone = sysUser.ACTimeZone ?? "7", Avatar = sysUser.ACAvatar, EmailVerified = true } : null)
            }
        });
    }

    // =========================================================================
    // 5. GetForCurrentUser (Sys_UserController.cs:390)
    // =========================================================================
    [HttpGet("/api/sys-user/current"), HttpPost("/api/sys-user/current"),
     HttpGet("/Sys_User/GetForCurrentUser"), HttpPost("/Sys_User/GetForCurrentUser")]
    public async Task<IActionResult> GetForCurrentUser([FromQuery] string? UserCode = null)
    {
        SysUserEntity? u = null;
        if (!string.IsNullOrWhiteSpace(UserCode))
        {
            var code = UserCode.Trim();
            u = await db.SysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == code);
        }
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Sys_UserController.cs::GetForCurrentUser — Sys_User",
            Data = u == null ? null : ProjectUser(u)
        });
    }

    // =========================================================================
    // 6. GetAllActive (Sys_UserController.cs:498)
    // =========================================================================
    [HttpGet("/api/sys-user/active"), HttpPost("/api/sys-user/active"),
     HttpGet("/Sys_User/GetAllActive"), HttpPost("/Sys_User/GetAllActive")]
    public async Task<IActionResult> GetAllActive()
    {
        var list = await db.SysUsers.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.UserCode).ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Sys_UserController.cs::GetAllActive — Sys_User",
            Data = new { Lst_Sys_User = list.Select(ProjectUser).ToList() }
        });
    }

    // =========================================================================
    // 7 & 8. Create & CreateCP (Sys_UserController.cs:565, 685)
    // =========================================================================
    private async Task<IActionResult> CreateInternalAsync(SysUserSaveReq? req, bool isCreateCp)
    {
        if (req == null)
            return BadRequest(new { Success = false, Message = "Payload rỗng." });

        var email = string.IsNullOrWhiteSpace(req.EMail) ? req.UserCode?.Trim() : req.EMail.Trim();
        var userCode = isCreateCp
            ? (string.IsNullOrWhiteSpace(req.UserCode) ? email : req.UserCode.Trim())
            : (string.IsNullOrWhiteSpace(email) ? req.UserCode?.Trim() : email);

        if (string.IsNullOrWhiteSpace(userCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_InvalidUserCode, Message = "invalid_usercode" });
        if (string.IsNullOrWhiteSpace(req.UserName))
            return BadRequest(new { Success = false, Message = "Tên người dùng (UserName) không được trống." });

        var orgId = string.IsNullOrWhiteSpace(req.OrgID) ? "3253935000" : req.OrgID.Trim();
        var mst = req.MST?.Trim();
        string? dlcpName = req.mdcp_DLCPName?.Trim();
        string? dealerType = req.mnnt_DealerType?.Trim();

        if (isCreateCp && !string.IsNullOrWhiteSpace(req.mdcpo_DLCPCode))
        {
            var dl = req.mdcpo_DLCPCode.Trim();
            var nnt = await db.MstNnts.AsNoTracking().FirstOrDefaultAsync(x => x.DLCode == dl && x.FlagActive == "1");
            if (nnt != null)
            {
                mst = nnt.MST;
                orgId = nnt.OrgID;
                dlcpName ??= nnt.NNTFullName;
                dealerType ??= nnt.DealerType;
            }
        }

        // Guard trùng UserCode trong hệ thống / Org
        var exists = await db.SysUsers.AsNoTracking()
            .AnyAsync(x => x.UserCode == userCode || (x.OrgID == orgId && x.EMail == email && !string.IsNullOrEmpty(email)));
        if (exists)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_DuplicateUserCode, Message = $"Trùng mã tài khoản ({userCode}) trong đơn vị {orgId}." });

        var now = NowUtc();
        var actor = Actor(req.Actor);
        var password = string.IsNullOrWhiteSpace(req.UserPassword)
            ? Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12))
            : req.UserPassword.Trim();

        var entity = new SysUserEntity
        {
            UserCode = userCode,
            NetworkID = string.IsNullOrWhiteSpace(req.NetworkID) ? "3253935000" : req.NetworkID.Trim(),
            OrgID = orgId,
            UserName = req.UserName.Trim(),
            PhoneNo = req.PhoneNo?.Trim(),
            EMail = email ?? userCode,
            MST = mst,
            OrganCode = req.OrganCode?.Trim(),
            DepartmentCode = req.DepartmentCode?.Trim(),
            Position = req.Position?.Trim(),
            FlagDLAdmin = string.IsNullOrWhiteSpace(req.FlagDLAdmin) ? "0" : req.FlagDLAdmin.Trim(),
            FlagSysAdmin = string.IsNullOrWhiteSpace(req.FlagSysAdmin) ? "0" : req.FlagSysAdmin.Trim(),
            FlagNNTAdmin = string.IsNullOrWhiteSpace(req.FlagNNTAdmin) ? "0" : req.FlagNNTAdmin.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(req.FlagActive) ? "1" : req.FlagActive.Trim(),
            ACAvatar = req.ACAvatar?.Trim(),
            ACEmail = email ?? userCode,
            ACLanguage = string.IsNullOrWhiteSpace(req.ACLanguage) ? "vi" : req.ACLanguage.Trim(),
            ACName = req.UserName.Trim(),
            ACPhone = req.PhoneNo?.Trim(),
            ACTimeZone = string.IsNullOrWhiteSpace(req.ACTimeZone) ? "7" : req.ACTimeZone.Trim(),
            mdcpo_DLCPCode = req.mdcpo_DLCPCode?.Trim(),
            mdcp_DLCPName = dlcpName,
            mnnt_DealerType = dealerType,
            CreateDTimeUTC = now,
            UpdateDTimeUTC = now,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        entity.UserPassword = PasswordSecurity.Hash(entity, password);
        db.SysUsers.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = $"port 1:1 Sys_UserController.cs::{(isCreateCp ? "CreateCP" : "Create")} — Sys_User",
            Data = ProjectUser(entity)
        });
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [HttpPost("/api/sys-user/create"), HttpPost("/Sys_User/Create")]
    public Task<IActionResult> Create([FromBody] SysUserSaveReq? req) => CreateInternalAsync(req, isCreateCp: false);

    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [HttpPost("/api/sys-user/create-cp"), HttpPost("/Sys_User/CreateCP")]
    public Task<IActionResult> CreateCP([FromBody] SysUserSaveReq? req) => CreateInternalAsync(req, isCreateCp: true);

    // =========================================================================
    // 9. Update (Sys_UserController.cs:841) — Partial Update an toàn, KHÔNG wipe cột
    // =========================================================================
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [HttpPut("/api/sys-user/update"), HttpPost("/api/sys-user/update"),
     HttpPost("/Sys_User/Update"), HttpPut("/Sys_User/Update")]
    public async Task<IActionResult> Update([FromBody] SysUserUpdateReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.UserCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_InvalidUserCode, Message = "invalid_usercode" });

        var code = req.UserCode.Trim();
        var entity = await db.SysUsers.FirstOrDefaultAsync(x => x.UserCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_NotFound, Message = "Không tìm thấy người dùng." });

        // Chỉ cập nhật các trường được truyền vào (bẫy partial PUT / MVC)
        if (req.UserName != null) { entity.UserName = req.UserName.Trim(); entity.ACName = entity.UserName; }
        if (req.PhoneNo != null) { entity.PhoneNo = req.PhoneNo.Trim(); entity.ACPhone = entity.PhoneNo; }
        if (req.EMail != null) { entity.EMail = req.EMail.Trim(); entity.ACEmail = entity.EMail; }
        if (req.DepartmentCode != null) entity.DepartmentCode = req.DepartmentCode.Trim();
        if (req.Position != null) entity.Position = req.Position.Trim();
        if (req.FlagDLAdmin != null) entity.FlagDLAdmin = req.FlagDLAdmin.Trim();
        if (req.FlagSysAdmin != null) entity.FlagSysAdmin = req.FlagSysAdmin.Trim();
        if (req.FlagNNTAdmin != null) entity.FlagNNTAdmin = req.FlagNNTAdmin.Trim();
        if (req.FlagActive != null) entity.FlagActive = req.FlagActive.Trim();
        if (req.MST != null) entity.MST = req.MST.Trim();
        if (req.OrgID != null) entity.OrgID = req.OrgID.Trim();
        if (req.mdcpo_DLCPCode != null) entity.mdcpo_DLCPCode = req.mdcpo_DLCPCode.Trim();
        if (req.ACAvatar != null) entity.ACAvatar = req.ACAvatar.Trim();
        if (!string.IsNullOrWhiteSpace(req.UserPasswordNew)) entity.UserPassword = PasswordSecurity.Hash(entity, req.UserPasswordNew.Trim());

        var now = NowUtc();
        entity.UpdateDTimeUTC = now;
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = Actor(req.Actor);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Sys_UserController.cs::Update — Sys_User",
            Data = ProjectUser(entity)
        });
    }

    // =========================================================================
    // 10 & 11. Delete & DeleteMultiple (Sys_UserController.cs:916, 978)
    // =========================================================================
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [HttpDelete("/api/sys-user/delete"), HttpPost("/api/sys-user/delete"),
     HttpPost("/Sys_User/Delete"), HttpDelete("/Sys_User/Delete")]
    public async Task<IActionResult> Delete([FromQuery] string? UserCode = null, [FromBody] SysUserKeyReq? body = null)
    {
        var code = string.IsNullOrWhiteSpace(UserCode) ? body?.UserCode?.Trim() : UserCode.Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_InvalidUserCode, Message = "invalid_usercode" });

        var entity = await db.SysUsers.FirstOrDefaultAsync(x => x.UserCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_NotFound, Message = "Không tìm thấy người dùng." });

        var groups = await db.SysUserInGroups.Where(g => g.UserCode == code).ToListAsync();
        if (groups.Count > 0) db.SysUserInGroups.RemoveRange(groups);
        db.SysUsers.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Sys_UserController.cs::Delete — Sys_User",
            DeletedUserCode = code
        });
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [HttpPost("/api/sys-user/delete-multiple"), HttpPost("/Sys_User/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] List<SysUserKeyReq>? items)
    {
        if (items == null || items.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_InvalidUserCode, Message = "Danh sách UserCode rỗng." });

        var codes = items.Select(i => i.UserCode?.Trim()).Where(c => !string.IsNullOrWhiteSpace(c)).Cast<string>().Distinct().ToList();
        var users = await db.SysUsers.Where(u => codes.Contains(u.UserCode)).ToListAsync();
        var groups = await db.SysUserInGroups.Where(g => codes.Contains(g.UserCode)).ToListAsync();
        if (groups.Count > 0) db.SysUserInGroups.RemoveRange(groups);
        if (users.Count > 0) db.SysUsers.RemoveRange(users);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Sys_UserController.cs::DeleteMultiple — Sys_User",
            DeletedCount = users.Count
        });
    }

    // =========================================================================
    // 12. Import (Sys_UserController.cs:1046)
    // =========================================================================
    [HttpPost("/api/sys-user/import"), HttpPost("/Sys_User/Import")]
    public async Task<IActionResult> Import([FromBody] List<SysUserImportRow>? rows)
    {
        if (rows == null || rows.Count == 0)
            return BadRequest(new { Success = false, Message = "File excel import không có dữ liệu" });

        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.UserCode))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_InvalidUserCode, Message = "Mã người dùng không được trống" });
            if (string.IsNullOrWhiteSpace(r.UserName))
                return BadRequest(new { Success = false, Message = "Tên người dùng không được trống" });
            if (string.IsNullOrWhiteSpace(r.UserPassword))
                return BadRequest(new { Success = false, Message = "Mật khẩu không được trống" });
            if (string.IsNullOrWhiteSpace(r.mdcpo_DLCPCode))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_InvalidDLCPCode, Message = "Mã đại lý không được trống" });
        }

        var now = NowUtc();
        int imported = 0;
        foreach (var r in rows)
        {
            var dl = r.mdcpo_DLCPCode!.Trim();
            var nnt = await db.MstNnts.AsNoTracking().FirstOrDefaultAsync(x => x.DLCode == dl && x.FlagActive == "1");
            if (nnt == null)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_InvalidDLCPCode, Message = $"invalid_DLCPCode: {dl}" });

            var uc = r.UserCode!.Trim();
            if (await db.SysUsers.AnyAsync(u => u.UserCode == uc))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_User_DuplicateUserCode, Message = $"Trùng mã tài khoản: {uc}" });

            var importedUser = new SysUserEntity
            {
                UserCode = uc,
                NetworkID = nnt.NetworkID,
                OrgID = nnt.OrgID,
                UserName = r.UserName!.Trim(),
                EMail = uc,
                MST = nnt.MST,
                mdcpo_DLCPCode = dl,
                mdcp_DLCPName = nnt.NNTFullName,
                mnnt_DealerType = nnt.DealerType,
                FlagActive = "1",
                FlagDLAdmin = "0",
                FlagSysAdmin = "0",
                FlagNNTAdmin = "0",
                ACLanguage = "vi",
                ACTimeZone = "7",
                CreateDTimeUTC = now,
                UpdateDTimeUTC = now,
                LogLUDTimeUTC = now,
                LogLUBy = "IMPORT"
            };
            importedUser.UserPassword = PasswordSecurity.Hash(importedUser, r.UserPassword!.Trim());
            db.SysUsers.Add(importedUser);
            imported++;
        }
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Sys_UserController.cs::Import — Sys_User",
            Imported = imported
        });
    }

    // =========================================================================
    // 13 & 14. Export & ExportTemplate (Sys_UserController.cs:1240, 1321)
    // =========================================================================
    [HttpGet("/api/sys-user/export"), HttpPost("/api/sys-user/export"),
     HttpGet("/Sys_User/Export"), HttpPost("/Sys_User/Export")]
    public async Task<IActionResult> Export([FromQuery] string? OrgID = null, [FromQuery] string? KeyWord = null, [FromQuery] string? FlagActive = null)
    {
        var list = await ApplySearchFilter(OrgID, KeyWord, FlagActive).OrderBy(x => x.UserCode).AsNoTracking().ToListAsync();
        if (list.Count == 0)
            return BadRequest(new { Success = false, Message = "Không có dữ liệu" });

        var sb = new StringBuilder();
        sb.AppendLine("Mã người dùng (*),Tên người dùng (*),Số điện thoại,Địa chỉ mail,Mã số thuế,Mã đại lý,Trạng thái");
        foreach (var u in list)
        {
            sb.AppendLine(string.Join(",",
                Csv(u.UserCode), Csv(u.UserName), Csv(u.PhoneNo), Csv(u.EMail),
                Csv(u.MST), Csv(u.mdcpo_DLCPCode), Csv(u.FlagActive)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Sys_User_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("/api/sys-user/export-template"), HttpPost("/api/sys-user/export-template"),
     HttpGet("/Sys_User/ExportTemplate"), HttpPost("/Sys_User/ExportTemplate")]
    public IActionResult ExportTemplate()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Tài khoản (*),Tên người dùng (*),Mật khẩu (*),Mã đại lý (*)");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "Sys_User_Template.csv");
    }
}

public class SysUserSaveReq
{
    public string? UserCode { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? UserName { get; set; }
    public string? UserPassword { get; set; }
    public string? PhoneNo { get; set; }
    public string? EMail { get; set; }
    public string? MST { get; set; }
    public string? OrganCode { get; set; }
    public string? DepartmentCode { get; set; }
    public string? Position { get; set; }
    public string? FlagDLAdmin { get; set; }
    public string? FlagSysAdmin { get; set; }
    public string? FlagNNTAdmin { get; set; }
    public string? FlagActive { get; set; }
    public string? ACAvatar { get; set; }
    public string? ACLanguage { get; set; }
    public string? ACTimeZone { get; set; }
    public string? mdcpo_DLCPCode { get; set; }
    public string? mdcp_DLCPName { get; set; }
    public string? mnnt_DealerType { get; set; }
    public string? FlagExist { get; set; }
    public string? Actor { get; set; }
}

public class SysUserUpdateReq
{
    public string? UserCode { get; set; }
    public string? UserName { get; set; }
    public string? PhoneNo { get; set; }
    public string? EMail { get; set; }
    public string? DepartmentCode { get; set; }
    public string? Position { get; set; }
    public string? FlagDLAdmin { get; set; }
    public string? FlagSysAdmin { get; set; }
    public string? FlagNNTAdmin { get; set; }
    public string? FlagActive { get; set; }
    public string? MST { get; set; }
    public string? OrgID { get; set; }
    public string? mdcpo_DLCPCode { get; set; }
    public string? ACAvatar { get; set; }
    public string? UserPasswordNew { get; set; }
    public string? Actor { get; set; }
}

public class SysUserKeyReq
{
    public string? UserCode { get; set; }
}

public class SysUserImportRow
{
    public string? UserCode { get; set; }
    public string? UserName { get; set; }
    public string? UserPassword { get; set; }
    public string? mdcpo_DLCPCode { get; set; }
}
