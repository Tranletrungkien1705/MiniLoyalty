using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstCertificateGroupController.cs &amp; MasterData.cs:44420-44856 — Mst_CertificateGroup
/// (WA_Mst_CertificateGroup_Get + hỗ trợ lưu/cập nhật partial PUT anti-wipe cho danh mục nhóm chứng chỉ).
/// </summary>
[Authorize]
public class MstCertificateGroupController(AppDbContext db) : ControllerBase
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

    private static object Project(MstCertificateGroupEntity x) => new
    {
        x.CertificateGroupCode,
        x.NetworkID,
        x.CertificateGroupName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_CertificateGroup_Get (MasterData.cs:44765)
    [HttpGet("/api/mst-certificate-group/get"), HttpPost("/api/mst-certificate-group/get"),
     HttpGet("/Mst_CertificateGroup/Get"), HttpPost("/Mst_CertificateGroup/Get"),
     HttpGet("/Mst_CertificateGroup/GetAllActive"), HttpPost("/Mst_CertificateGroup/GetAllActive"),
     HttpPost("/MstCertificateGroup/WA_Mst_CertificateGroup_Get")]
    public async Task<IActionResult> Get([FromBody] MstCertificateGroupSearchReq? body = null, [FromQuery] MstCertificateGroupSearchReq? query = null)
    {
        var req = body ?? query ?? new MstCertificateGroupSearchReq();
        var q = db.MstCertificateGroups.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.CertificateGroupCode))
        {
            var cc = req.CertificateGroupCode.Trim();
            q = q.Where(x => x.CertificateGroupCode == cc);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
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
                EF.Functions.Like(x.CertificateGroupCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CertificateGroupName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CertificateGroupName, patRaw, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.CertificateGroupCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCertificateGroupController.cs::WA_Mst_CertificateGroup_Get — Mst_CertificateGroup",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_CertificateGroup = projected,
            Data = new { Lst_Mst_CertificateGroup = projected, Total = myCount }
        });
    }

    // Hỗ trợ UI/E2E Upsert partial anti-wipe cho Mst_CertificateGroup
    [HttpPost("/api/mst-certificate-group/save"), HttpPut("/api/mst-certificate-group/save")]
    public async Task<IActionResult> Save([FromBody] MstCertificateGroupSaveReq? req)
    {
        var code = (req?.Mst_CertificateGroup?.CertificateGroupCode ?? req?.CertificateGroupCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CertificateGroup_CheckDB_CertificateGroupCodeNotFound, Message = "Thiếu CertificateGroupCode." });

        var src = req?.Mst_CertificateGroup;
        var name = src?.CertificateGroupName ?? req?.CertificateGroupName;
        var netId = src?.NetworkID ?? req?.NetworkID;
        var flag = src?.FlagActive ?? req?.FlagActive;
        var actor = Actor(req?.WAUserCode ?? src?.LogLUBy ?? req?.LogLUBy);
        var now = NowUtc();

        var existing = await db.MstCertificateGroups.FirstOrDefaultAsync(x => x.CertificateGroupCode == code);
        if (existing == null)
        {
            existing = new MstCertificateGroupEntity
            {
                CertificateGroupCode = code,
                NetworkID = string.IsNullOrWhiteSpace(netId) ? "3253935000" : netId.Trim(),
                CertificateGroupName = name?.Trim() ?? code,
                FlagActive = string.IsNullOrWhiteSpace(flag) ? "1" : flag.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.MstCertificateGroups.Add(existing);
        }
        else
        {
            // Partial PUT anti-wipe
            if (name != null) existing.CertificateGroupName = name.Trim();
            if (!string.IsNullOrWhiteSpace(netId)) existing.NetworkID = netId.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) existing.FlagActive = flag.Trim();
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCertificateGroupController.cs::Save — Mst_CertificateGroup",
            Mst_CertificateGroup = Project(existing)
        });
    }
}

public class MstCertificateGroupSearchReq
{
    public string? CertificateGroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstCertificateGroupSaveReq
{
    public string? CertificateGroupCode { get; set; }
    public string? NetworkID { get; set; }
    public string? CertificateGroupName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public MstCertificateGroupSaveReq? Mst_CertificateGroup { get; set; }
}
