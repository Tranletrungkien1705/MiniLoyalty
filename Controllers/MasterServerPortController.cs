using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

/// <summary>
/// Port 1:1 MasterServerController.cs — 8 actions hệ thống MasterServer:
/// Login, GetAccessToken, Seq_Common_Get, Inos_User_Activate, Inos_Org_BuildAndCreate,
/// OrgInNetwork_GetOrgIDSln, OrgInNetwork_GetByOrgIDSln, Map_Network_SysOutSide_GetBySysOS.
/// </summary>
[Authorize]
public class MasterServerController(AppDbContext db) : ControllerBase
{
    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }

    private static string IssueToken(string userCode, string networkId, string orgId)
    {
        var raw = $"{userCode}|{networkId}|{orgId}|{DateTime.UtcNow:yyyyMMddHHmmss}|{Guid.NewGuid():N}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
        return $"MSTS.{Convert.ToBase64String(Encoding.UTF8.GetBytes($"{userCode}:{orgId}:{hash[..16]}"))}";
    }

    // Sai tài khoản, tài khoản khóa và sai mật khẩu trả lời giống hệt nhau để không dò được tài khoản nào có thật.
    private async Task<(SysUserEntity? User, IActionResult? Error)> CheckPasswordAsync(MasterServerUserReq? req)
    {
        var code = req?.UserCode?.Trim() ?? "";
        var pwd = req?.UserPassword ?? "";
        if (code.Length == 0 || string.IsNullOrWhiteSpace(pwd))
            return (null, BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.MasterServer_AuthFailed, Message = "Thiếu UserCode hoặc UserPassword." }));

        var user = await db.SysUsers.FirstOrDefaultAsync(u => u.UserCode.ToLower() == code.ToLower() || (u.EMail != null && u.EMail.ToLower() == code.ToLower()));
        if (user == null || user.FlagActive != "1" || !PasswordSecurity.Verify(user, pwd, out var needsRehash))
            return (null, Unauthorized(new { Success = false, ErrorCode = LoyaltyErrors.MasterServer_AuthFailed, Message = "Sai tài khoản hoặc mật khẩu MasterServer." }));

        if (needsRehash)
        {
            user.UserPassword = PasswordSecurity.Hash(user, pwd);
            await db.SaveChangesAsync();
        }
        return (user, null);
    }

    // 1. WA_MstSv_Sys_User_Login
    [HttpPost("/api/master-server/login"), HttpPost("/MasterServer/WA_MstSv_Sys_User_Login")]
    public async Task<IActionResult> WA_MstSv_Sys_User_Login([FromBody] MasterServerUserReq? req)
    {
        var (user, error) = await CheckPasswordAsync(req);
        if (user == null) return error!;

        var token = IssueToken(user.UserCode, user.NetworkID, user.OrgID);
        var projected = new
        {
            user.UserCode,
            user.UserName,
            user.NetworkID,
            user.OrgID,
            user.MST,
            user.EMail,
            user.PhoneNo,
            user.DepartmentCode,
            user.Position,
            user.FlagSysAdmin,
            user.FlagDLAdmin,
            user.FlagNNTAdmin,
            user.FlagActive,
            AccessToken = token
        };
        return Ok(new
        {
            Success = true,
            AccessToken = token,
            Sys_User = projected,
            Lst_MstSv_Sys_User = new[] { projected },
            Data = new { Sys_User = projected, Lst_MstSv_Sys_User = new[] { projected }, AccessToken = token }
        });
    }

    // 2. WA_MstSv_Sys_User_GetAccessToken
    [HttpPost("/api/master-server/access-token"), HttpPost("/MasterServer/WA_MstSv_Sys_User_GetAccessToken")]
    public async Task<IActionResult> WA_MstSv_Sys_User_GetAccessToken([FromBody] MasterServerUserReq? req)
    {
        var (user, error) = await CheckPasswordAsync(req);
        if (user == null) return error!;

        var token = IssueToken(user.UserCode, user.NetworkID, user.OrgID);
        return Ok(new
        {
            Success = true,
            AccessToken = token,
            ExpiresAtUTC = DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd HH:mm:ss"),
            Data = new { user.UserCode, user.NetworkID, user.OrgID, AccessToken = token }
        });
    }

    // 3. WA_MstSv_Seq_Common_Get
    [HttpPost("/api/master-server/seq-common"), HttpGet("/api/master-server/seq-common"),
     HttpPost("/MasterServer/WA_MstSv_Seq_Common_Get")]
    public async Task<IActionResult> WA_MstSv_Seq_Common_Get([FromBody] MasterServerSeqReq? body = null, [FromQuery] string? seqType = null)
    {
        var kind = (body?.SeqType ?? seqType ?? "COMMON").Trim().ToUpperInvariant();
        var count = kind switch
        {
            "MEMBER" => await db.CrdMembers.AsNoTracking().CountAsync() + 1,
            "CARD" => await db.CrdCards.AsNoTracking().CountAsync() + 1,
            "RO" => await db.CrdDealSerRos.AsNoTracking().CountAsync() + 1,
            "VOUCHER" => await db.CrdMemberVouchers.AsNoTracking().CountAsync() + 1,
            "MST" => await db.MstNnts.AsNoTracking().CountAsync() + 1,
            _ => await db.CrdCardTransactions.AsNoTracking().CountAsync() + 1
        };
        var prefix = string.IsNullOrWhiteSpace(body?.Prefix) ? kind[..Math.Min(3, kind.Length)] : body!.Prefix!.Trim().ToUpperInvariant();
        var seqCode = $"{prefix}{DateTime.UtcNow:yyyyMMdd}{count:D5}";

        return Ok(new
        {
            Success = true,
            SeqType = kind,
            NextNumber = count,
            SeqCommon = seqCode,
            Data = new { SeqType = kind, SeqCommon = seqCode, NextNumber = count }
        });
    }

    // 4. WA_MstSv_Inos_User_Activate
    [HttpPost("/api/master-server/inos-user-activate"), HttpPost("/MasterServer/WA_MstSv_Inos_User_Activate")]
    public async Task<IActionResult> WA_MstSv_Inos_User_Activate([FromBody] MasterServerInosUserReq? req)
    {
        var email = (req?.Email ?? req?.UserCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(email))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.MasterServer_AuthFailed, Message = "Thiếu Email / UserCode để kích hoạt." });

        var existing = await db.OsInosUsers.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        var now = NowUtc();
        var actor = Actor(req?.WAUserCode);
        if (existing == null)
        {
            existing = new OsInosUserEntity
            {
                Email = email,
                Name = string.IsNullOrWhiteSpace(req?.Name) ? email.Split('@')[0] : req!.Name!.Trim(),
                Language = "vi",
                TimeZone = "7",
                EmailVerified = true,
                VerificationCode = req?.VerificationCode?.Trim() ?? "VERIFIED",
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.OsInosUsers.Add(existing);
        }
        else
        {
            existing.EmailVerified = true;
            if (!string.IsNullOrWhiteSpace(req?.Name)) existing.Name = req!.Name!.Trim();
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;
        }
        await db.SaveChangesAsync();

        return Ok(new { Success = true, OS_Inos_User = existing, Data = new { Lst_MstSv_Inos_User = new[] { existing } } });
    }

    // 5. WA_MstSv_Inos_Org_BuildAndCreate
    [HttpPost("/api/master-server/inos-org-create"), HttpPost("/MasterServer/WA_MstSv_Inos_Org_BuildAndCreate")]
    public async Task<IActionResult> WA_MstSv_Inos_Org_BuildAndCreate([FromBody] MasterServerInosOrgReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.OS_Inos_Org_Create, Message = "Thiếu Name tổ chức." });

        var now = NowUtc();
        var actor = Actor(req.WAUserCode);
        var org = new OsInosOrgEntity
        {
            ParentId = req.ParentId ?? 0,
            Name = req.Name.Trim(),
            BizType = string.IsNullOrWhiteSpace(req.BizType) ? "1" : req.BizType.Trim(),
            BizField = string.IsNullOrWhiteSpace(req.BizField) ? "10" : req.BizField.Trim(),
            OrgSize = string.IsNullOrWhiteSpace(req.OrgSize) ? "Enterprise" : req.OrgSize.Trim(),
            ContactName = req.ContactName?.Trim(),
            Email = req.Email?.Trim(),
            PhoneNo = req.PhoneNo?.Trim(),
            Description = req.Description?.Trim(),
            Enable = true,
            CurrentUserRole = "Admin",
            FlagActive = "1",
            FlagNetworkExist = "1",
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.OsInosOrgs.Add(org);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            OS_Inos_Org = org,
            Data = new { Lst_MstSv_Inos_Org = new[] { org } }
        });
    }

    // 6. WA_MstSv_OrgInNetwork_GetOrgIDSln
    [HttpGet("/api/master-server/org-in-network/by-sln"), HttpPost("/api/master-server/org-in-network/by-sln"),
     HttpPost("/MasterServer/WA_MstSv_OrgInNetwork_GetOrgIDSln")]
    public async Task<IActionResult> WA_MstSv_OrgInNetwork_GetOrgIDSln([FromBody] MasterServerOrgNetReq? body = null, [FromQuery] string? networkId = null)
    {
        var nid = (body?.NetworkID ?? networkId)?.Trim();
        var q = db.MstNnts.AsNoTracking().Where(n => n.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(nid)) q = q.Where(n => n.NetworkID == nid);
        var rows = await q.OrderBy(n => n.MSTLevel).ThenBy(n => n.OrgID)
            .Select(n => new { n.OrgID, n.NetworkID, n.MST, n.NNTFullName, n.OrgIDSln, n.PackageCode, n.DLCode, n.FlagActive })
            .ToListAsync();
        return Ok(new { Success = true, Lst_MstSv_OrgInNetwork = rows, Data = new { Lst_MstSv_OrgInNetwork = rows, Total = rows.Count } });
    }

    // 7. WA_MstSv_OrgInNetwork_GetByOrgIDSln
    [HttpGet("/api/master-server/org-in-network/get"), HttpPost("/api/master-server/org-in-network/get"),
     HttpPost("/MasterServer/WA_MstSv_OrgInNetwork_GetByOrgIDSln")]
    public async Task<IActionResult> WA_MstSv_OrgInNetwork_GetByOrgIDSln([FromBody] MasterServerOrgNetReq? body = null, [FromQuery] string? orgIdSln = null, [FromQuery] string? orgId = null)
    {
        var sln = (body?.OrgIDSln ?? orgIdSln)?.Trim();
        var oid = (body?.OrgID ?? orgId)?.Trim();
        var q = db.MstOrgs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(oid)) q = q.Where(o => o.OrgID == oid);
        var orgs = await q.OrderBy(o => o.OrgLevel).ThenBy(o => o.OrgID).ToListAsync();
        var nnts = await db.MstNnts.AsNoTracking().ToListAsync();
        if (!string.IsNullOrWhiteSpace(sln))
            nnts = nnts.Where(n => string.Equals(n.OrgIDSln, sln, StringComparison.OrdinalIgnoreCase)).ToList();

        return Ok(new
        {
            Success = true,
            Lst_Mst_Org = orgs,
            Lst_MstSv_OrgInNetwork = nnts.Select(n => new { n.OrgID, n.NetworkID, n.MST, n.NNTFullName, n.OrgIDSln, n.FlagActive }),
            Data = new { Lst_Mst_Org = orgs, Total = orgs.Count }
        });
    }

    // 8. WA_Map_Network_SysOutSide_GetBySysOS
    [HttpGet("/api/master-server/network-outside"), HttpPost("/api/master-server/network-outside"),
     HttpPost("/MasterServer/WA_Map_Network_SysOutSide_GetBySysOS")]
    public async Task<IActionResult> WA_Map_Network_SysOutSide_GetBySysOS([FromBody] MasterServerOrgNetReq? body = null, [FromQuery] string? networkId = null)
    {
        var nid = string.IsNullOrWhiteSpace(body?.NetworkID ?? networkId) ? "3253935000" : (body?.NetworkID ?? networkId)!.Trim();
        var modules = await db.SysModules.AsNoTracking().Where(m => m.NetworkID == nid && m.FlagActive == "1").ToListAsync();
        var list = modules.Select(m => new
        {
            NetworkID = nid,
            SysOSCode = m.SolutionCode,
            ModuleCode = m.ModuleCode,
            ModuleName = m.ModuleName,
            m.QtyInvoice,
            m.ValCapacity,
            FlagActive = m.FlagActive
        }).ToList();

        return Ok(new { Success = true, Lst_Map_Network_SysOutSide = list, Data = new { Lst_Map_Network_SysOutSide = list, Total = list.Count } });
    }
}

public class MasterServerUserReq
{
    public string? UserCode { get; set; }
    public string? UserPassword { get; set; }
}

public class MasterServerSeqReq
{
    public string? SeqType { get; set; }
    public string? Prefix { get; set; }
}

public class MasterServerInosUserReq
{
    public string? UserCode { get; set; }
    public string? Email { get; set; }
    public string? Name { get; set; }
    public string? VerificationCode { get; set; }
    public string? WAUserCode { get; set; }
}

public class MasterServerInosOrgReq
{
    public long? ParentId { get; set; }
    public string? Name { get; set; }
    public string? BizType { get; set; }
    public string? BizField { get; set; }
    public string? OrgSize { get; set; }
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNo { get; set; }
    public string? Description { get; set; }
    public string? WAUserCode { get; set; }
}

public class MasterServerOrgNetReq
{
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? OrgIDSln { get; set; }
}
