using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstAreaController.cs &amp; Master.1.cs:172-1032 — Mst_Area
/// (WA_Mst_Area_Get / WA_Mst_Area_Save chống self-cycle &amp; ancestor-cycle parent + partial PUT anti-wipe).
/// </summary>
[Authorize]
public class MstAreaController(AppDbContext db) : ControllerBase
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

    private static object Project(MstAreaEntity x) => new
    {
        x.OrgID,
        x.AreaCode,
        x.NetworkID,
        x.AreaCodeParent,
        x.AreaBUCode,
        x.AreaBUPattern,
        x.AreaLevel,
        x.AreaName,
        x.AreaDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private async Task RecomputeAreaHierarchyAsync()
    {
        var all = await db.MstAreas.ToListAsync();
        // Multi-org composite key $"{OrgID}|{AreaCode}" chống va chạm giữa các Org
        var map = all.ToDictionary(x => $"{x.OrgID}|{x.AreaCode}", StringComparer.OrdinalIgnoreCase);

        foreach (var a in all)
        {
            if (string.IsNullOrWhiteSpace(a.AreaCodeParent))
            {
                a.AreaBUCode = a.AreaCode;
                a.AreaBUPattern = $"{a.AreaCode}%";
                a.AreaLevel = 1;
            }
        }

        for (int depth = 1; depth <= 8; depth++)
        {
            foreach (var a in all)
            {
                if (!string.IsNullOrWhiteSpace(a.AreaCodeParent) &&
                    map.TryGetValue($"{a.OrgID}|{a.AreaCodeParent}", out var parent))
                {
                    var pBu = string.IsNullOrWhiteSpace(parent.AreaBUCode) ? parent.AreaCode : parent.AreaBUCode;
                    a.AreaBUCode = $"{pBu}.{a.AreaCode}";
                    a.AreaBUPattern = $"{a.AreaBUCode}%";
                    a.AreaLevel = parent.AreaLevel + 1;
                }
            }
        }

        await db.SaveChangesAsync();
    }

    private static string? ValidateParentCycle(
        string orgId,
        string areaCode,
        string? parentCode,
        Dictionary<string, MstAreaEntity> existingByOrgKey)
    {
        if (string.IsNullOrWhiteSpace(parentCode)) return null;
        var p = parentCode.Trim();
        if (string.Equals(p, areaCode, StringComparison.OrdinalIgnoreCase))
            return $"Không thể chọn chính '{areaCode}' làm khu vực cha (self-cycle).";

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { areaCode };
        var curr = p;
        for (int hop = 0; hop < 20 && !string.IsNullOrWhiteSpace(curr); hop++)
        {
            if (!visited.Add(curr))
                return $"Phát hiện vòng lặp phân cấp cha-con tại '{areaCode}' -> '{curr}'.";
            if (!existingByOrgKey.TryGetValue($"{orgId}|{curr}", out var node))
                break;
            curr = node.AreaCodeParent?.Trim() ?? "";
        }
        return null;
    }

    // 1. WA_Mst_Area_Get (Master.1.cs:172)
    [HttpGet("/api/mst-area/get"), HttpPost("/api/mst-area/get"),
     HttpGet("/Mst_Area/Get"), HttpPost("/Mst_Area/Get"),
     HttpPost("/MstArea/WA_Mst_Area_Get")]
    public async Task<IActionResult> Get([FromBody] MstAreaSearchReq? body = null, [FromQuery] MstAreaSearchReq? query = null)
    {
        var req = body ?? query ?? new MstAreaSearchReq();
        var q = db.MstAreas.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.AreaCode))
        {
            var ac = req.AreaCode.Trim();
            q = q.Where(x => x.AreaCode == ac);
        }
        if (!string.IsNullOrWhiteSpace(req.AreaCodeParent))
        {
            var ap = req.AreaCodeParent.Trim();
            q = q.Where(x => x.AreaCodeParent == ap);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flg = req.FlagActive.Trim();
            q = q.Where(x => x.FlagActive == flg);
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            var patRaw = $"%{req.KeyWord.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.AreaCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.AreaName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.AreaName, patRaw, "\\") ||
                (x.AreaDesc != null && EF.Functions.Like(x.AreaDesc.ToLower(), pat, "\\")));
        }

        var rows = await q.OrderBy(x => x.OrgID).ThenBy(x => x.AreaLevel).ThenBy(x => x.AreaCode).AsNoTracking().ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstAreaController.cs::WA_Mst_Area_Get — Mst_Area",
            MySummaryTable = new { MyCount = rows.Count },
            Lst_Mst_Area = rows.Select(Project).ToList(),
            Data = new { Lst_Mst_Area = rows.Select(Project).ToList(), Total = rows.Count }
        });
    }

    // 2. WA_Mst_Area_Save (Master.1.cs:588 & 943) + Cycle Guard + Partial PUT Anti-Wipe
    [HttpPost("/api/mst-area/save"), HttpPut("/api/mst-area/save"),
     HttpPost("/Mst_Area/Save"), HttpPut("/Mst_Area/Save"),
     HttpPost("/MstArea/WA_Mst_Area_Save")]
    public async Task<IActionResult> Save([FromBody] MstAreaSaveReq? req)
    {
        if (req == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Area_SaveX_Input_BrandTblNotFound, Message = "Thiếu payload Mst_Area." });

        List<MstAreaItemReq> items;
        if (req.Lst_Mst_Area != null)
            items = req.Lst_Mst_Area;
        else if (req.Mst_Area != null)
            items = [req.Mst_Area];
        else if (!string.IsNullOrWhiteSpace(req.AreaCode))
            items = [new MstAreaItemReq
            {
                OrgID = req.OrgID, AreaCode = req.AreaCode, NetworkID = req.NetworkID,
                AreaCodeParent = req.AreaCodeParent, AreaName = req.AreaName, AreaDesc = req.AreaDesc, FlagActive = req.FlagActive
            }];
        else
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Area_SaveX_Input_BrandTblNotFound, Message = "Thiếu bảng Lst_Mst_Area." });

        if (items.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Area_SaveX_Input_BrandTblInvalid, Message = "Danh sách Mst_Area rỗng." });

        var isDelete = string.Equals(req.FlagIsDelete?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "Y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? req.LogLUBy);

        var allAreas = await db.MstAreas.ToListAsync();
        var orgKeyMap = allAreas.ToDictionary(x => $"{x.OrgID}|{x.AreaCode}", StringComparer.OrdinalIgnoreCase);
        var saved = new List<MstAreaEntity>();
        var deleted = new List<string>();

        foreach (var item in items)
        {
            var oid = string.IsNullOrWhiteSpace(item.OrgID) ? "3253935000" : item.OrgID.Trim();
            var ac = (item.AreaCode ?? "").Trim();
            if (string.IsNullOrWhiteSpace(ac))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Area_Create_InvalidOrgID, Message = "AreaCode là bắt buộc." });

            orgKeyMap.TryGetValue($"{oid}|{ac}", out var existing);

            if (isDelete)
            {
                if (existing != null)
                {
                    db.MstAreas.Remove(existing);
                    orgKeyMap.Remove($"{oid}|{ac}");
                    deleted.Add($"{oid}|{ac}");
                }
                continue;
            }

            if (item.AreaCodeParent != null)
            {
                var cycleErr = ValidateParentCycle(oid, ac, item.AreaCodeParent, orgKeyMap);
                if (cycleErr != null)
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Area_Save, Message = cycleErr });
            }

            if (existing == null)
            {
                var areaName = (item.AreaName ?? "").Trim();
                if (string.IsNullOrWhiteSpace(areaName))
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Area_Create_InvalidAreaName, Message = "AreaName không được để trống." });

                var entity = new MstAreaEntity
                {
                    OrgID = oid,
                    AreaCode = ac,
                    NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? "3253935000" : item.NetworkID.Trim(),
                    AreaCodeParent = string.IsNullOrWhiteSpace(item.AreaCodeParent) ? null : item.AreaCodeParent.Trim(),
                    AreaName = areaName,
                    AreaDesc = item.AreaDesc?.Trim(),
                    FlagActive = item.FlagActive == "0" ? "0" : "1",
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.MstAreas.Add(entity);
                orgKeyMap[$"{oid}|{ac}"] = entity;
                saved.Add(entity);
            }
            else
            {
                // Partial PUT anti-wipe
                if (!string.IsNullOrWhiteSpace(item.NetworkID)) existing.NetworkID = item.NetworkID.Trim();
                if (item.AreaCodeParent != null)
                    existing.AreaCodeParent = string.IsNullOrWhiteSpace(item.AreaCodeParent) ? null : item.AreaCodeParent.Trim();
                if (item.AreaName != null)
                {
                    var nm = item.AreaName.Trim();
                    if (string.IsNullOrWhiteSpace(nm))
                        return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Area_UpdateX_InvalidAreaName, Message = "AreaName không hợp lệ." });
                    existing.AreaName = nm;
                }
                if (item.AreaDesc != null) existing.AreaDesc = item.AreaDesc.Trim();
                if (item.FlagActive != null) existing.FlagActive = item.FlagActive == "0" ? "0" : "1";
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                saved.Add(existing);
            }
        }

        await db.SaveChangesAsync();
        await RecomputeAreaHierarchyAsync();

        return Ok(new
        {
            Success = true,
            Action = isDelete ? "DELETE" : "SAVE",
            SavedCount = saved.Count,
            Deleted = deleted,
            Lst_Mst_Area = saved.Select(Project).ToList()
        });
    }
}

public class MstAreaSearchReq
{
    public string? OrgID { get; set; }
    public string? AreaCode { get; set; }
    public string? AreaCodeParent { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
}

public class MstAreaItemReq
{
    public string? OrgID { get; set; }
    public string? AreaCode { get; set; }
    public string? NetworkID { get; set; }
    public string? AreaCodeParent { get; set; }
    public string? AreaName { get; set; }
    public string? AreaDesc { get; set; }
    public string? FlagActive { get; set; }
}

public class MstAreaSaveReq
{
    public string? FlagIsDelete { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
    public string? OrgID { get; set; }
    public string? AreaCode { get; set; }
    public string? NetworkID { get; set; }
    public string? AreaCodeParent { get; set; }
    public string? AreaName { get; set; }
    public string? AreaDesc { get; set; }
    public string? FlagActive { get; set; }
    public MstAreaItemReq? Mst_Area { get; set; }
    public List<MstAreaItemReq>? Lst_Mst_Area { get; set; }
}
