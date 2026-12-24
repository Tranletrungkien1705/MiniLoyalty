using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MapDealerCPOrgController.cs &amp; Master.Loyalty.cs:4502-5250 — Map_DealerCP_Org
/// (WA_Map_DealerCP_Org_Get / WA_Map_DealerCP_Org_Save + partial PUT anti-wipe + Delete).
/// </summary>
[Authorize]
public class MapDealerCPOrgController(AppDbContext db) : ControllerBase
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

    // 1. WA_Map_DealerCP_Org_Get (Master.Loyalty.cs:4832)
    [HttpGet("/api/map-dealer-cp-org/get"), HttpPost("/api/map-dealer-cp-org/get"),
     HttpGet("/Map_DealerCP_Org/Get"), HttpPost("/Map_DealerCP_Org/Get"),
     HttpPost("/MapDealerCPOrg/WA_Map_DealerCP_Org_Get")]
    public async Task<IActionResult> Get([FromBody] MapDealerCpOrgGetReq? body = null, [FromQuery] MapDealerCpOrgGetReq? query = null)
    {
        var req = body ?? query ?? new MapDealerCpOrgGetReq();
        var q = db.MapDealerCpOrgs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.DLCPCode))
        {
            var dl = req.DLCPCode.Trim();
            q = q.Where(x => x.DLCPCode == dl);
        }
        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flg = req.FlagActive.Trim();
            q = q.Where(x => x.FlagActive == flg);
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            q = q.Where(x =>
                EF.Functions.Like(x.DLCPCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.OrgID.ToLower(), pat, "\\"));
        }

        var rows = await q.OrderByDescending(x => x.LogLUDTimeUTC).ThenBy(x => x.DLCPCode).AsNoTracking().ToListAsync();

        // Multi-org safe lookup (chống trùng key khi nhiều bản ghi)
        var nntMap = (await db.MstNnts.AsNoTracking().ToListAsync())
            .GroupBy(n => $"{n.OrgID}|{n.MST}", StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var nntByOrg = nntMap.Values
            .GroupBy(n => n.OrgID, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var dealerMap = (await db.MstDealerCps.AsNoTracking().ToListAsync())
            .ToDictionary(d => d.DLCPCode, d => d, StringComparer.OrdinalIgnoreCase);

        var projected = rows.Select(m =>
        {
            nntByOrg.TryGetValue(m.OrgID, out var nnt);
            dealerMap.TryGetValue(m.DLCPCode, out var dl);
            return new
            {
                m.DLCPCode,
                m.OrgID,
                m.NetworkID,
                m.FlagActive,
                m.LogLUDTimeUTC,
                m.LogLUBy,
                mnnt_MST = nnt?.MST,
                mnnt_NNTFullName = nnt?.NNTFullName,
                DLCPName = dl?.DLCPName
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MapDealerCPOrgController.cs::WA_Map_DealerCP_Org_Get — Map_DealerCP_Org",
            MySummaryTable = new { MyCount = projected.Count },
            Lst_Map_DealerCP_Org = projected,
            Data = new { Lst_Map_DealerCP_Org = projected, Total = projected.Count }
        });
    }

    // 2. WA_Map_DealerCP_Org_Save (Master.Loyalty.cs:4502-4795) + Partial PUT Anti-Wipe
    [HttpPost("/api/map-dealer-cp-org/save"), HttpPut("/api/map-dealer-cp-org/save"),
     HttpPost("/Map_DealerCP_Org/Save"), HttpPut("/Map_DealerCP_Org/Save"),
     HttpPost("/MapDealerCPOrg/WA_Map_DealerCP_Org_Save")]
    public async Task<IActionResult> Save([FromBody] MapDealerCpOrgBatchSaveReq? req)
    {
        if (req == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerCP_Org_Save_InputTblDtlNotFound, Message = "Thiếu payload Map_DealerCP_Org." });

        var isPut = string.Equals(HttpContext?.Request?.Method, "PUT", StringComparison.OrdinalIgnoreCase) || req.IsPartialUpdate;
        var list = req.Lst_Map_DealerCP_Org;
        if (list == null)
        {
            if (!string.IsNullOrWhiteSpace(req.DLCPCode) && !string.IsNullOrWhiteSpace(req.OrgID))
                list = [new MapDealerCpOrgEntryReq { DLCPCode = req.DLCPCode, OrgID = req.OrgID, NetworkID = req.NetworkID, FlagActive = req.FlagActive }];
            else
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerCP_Org_Save_InputTblDtlNotFound, Message = "Thiếu bảng Lst_Map_DealerCP_Org." });
        }

        if (list.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerCP_Org_Save_InvalidValue, Message = "Danh sách Map_DealerCP_Org rỗng." });

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? req.LogLUBy);
        var defaultNet = string.IsNullOrWhiteSpace(req.NetworkID) ? "3253935000" : req.NetworkID.Trim();

        foreach (var m in list)
        {
            var dl = (m.DLCPCode ?? "").Trim();
            var org = (m.OrgID ?? "").Trim();
            if (string.IsNullOrWhiteSpace(dl) || string.IsNullOrWhiteSpace(org))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerCP_Org_Save_InvalidValue, Message = "DLCPCode và OrgID không được để trống." });

            if (!isPut && await db.MapDealerCpOrgs.AnyAsync(x => x.DLCPCode == dl && x.OrgID == org))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerCP_Org_Save_InvalidValue, Message = $"Ánh xạ ({dl}, {org}) đã tồn tại." });
        }

        if (isPut)
        {
            var updated = new List<MapDealerCpOrgEntity>();
            foreach (var m in list)
            {
                var dl = m.DLCPCode!.Trim();
                var org = m.OrgID!.Trim();
                var existing = await db.MapDealerCpOrgs.FirstOrDefaultAsync(x => x.DLCPCode == dl && x.OrgID == org);
                if (existing == null)
                {
                    existing = new MapDealerCpOrgEntity
                    {
                        DLCPCode = dl,
                        OrgID = org,
                        NetworkID = string.IsNullOrWhiteSpace(m.NetworkID) ? defaultNet : m.NetworkID.Trim(),
                        FlagActive = m.FlagActive == "0" ? "0" : "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    db.MapDealerCpOrgs.Add(existing);
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(m.NetworkID)) existing.NetworkID = m.NetworkID.Trim();
                    if (m.FlagActive != null) existing.FlagActive = m.FlagActive == "0" ? "0" : "1";
                    existing.LogLUDTimeUTC = now;
                    existing.LogLUBy = actor;
                }
                updated.Add(existing);
            }
            await db.SaveChangesAsync();
            return Ok(new { Success = true, Action = "PUT", SavedCount = updated.Count, Lst_Map_DealerCP_Org = updated });
        }

        // Master.Loyalty.cs:4744 — xóa theo DLCPCode trong payload và chèn mới (không wipe các DLCPCode khác)
        var dlCodes = list.Select(x => x.DLCPCode!.Trim()).Distinct().ToList();
        var toRemove = await db.MapDealerCpOrgs.Where(x => dlCodes.Contains(x.DLCPCode)).ToListAsync();
        db.MapDealerCpOrgs.RemoveRange(toRemove);

        var created = new List<MapDealerCpOrgEntity>();
        foreach (var m in list)
        {
            var entity = new MapDealerCpOrgEntity
            {
                DLCPCode = m.DLCPCode!.Trim(),
                OrgID = m.OrgID!.Trim(),
                NetworkID = string.IsNullOrWhiteSpace(m.NetworkID) ? defaultNet : m.NetworkID.Trim(),
                FlagActive = "1",
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.MapDealerCpOrgs.Add(entity);
            created.Add(entity);
        }

        await db.SaveChangesAsync();
        return Ok(new { Success = true, Action = "SAVE", SavedCount = created.Count, Lst_Map_DealerCP_Org = created });
    }

    // 3. Delete single mapping
    [HttpPost("/api/map-dealer-cp-org/delete"), HttpDelete("/api/map-dealer-cp-org/delete"),
     HttpPost("/Map_DealerCP_Org/Delete")]
    public async Task<IActionResult> Delete([FromBody] MapDealerCpOrgEntryReq? body = null, [FromQuery] string? DLCPCode = null, [FromQuery] string? OrgID = null)
    {
        var dl = (body?.DLCPCode ?? DLCPCode ?? "").Trim();
        var org = (body?.OrgID ?? OrgID ?? "").Trim();
        if (string.IsNullOrWhiteSpace(dl) || string.IsNullOrWhiteSpace(org))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerCP_Org_Save_InvalidValue, Message = "DLCPCode và OrgID là bắt buộc." });

        var existing = await db.MapDealerCpOrgs.FirstOrDefaultAsync(x => x.DLCPCode == dl && x.OrgID == org);
        if (existing == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerCP_Org_Get, Message = $"Không tìm thấy ánh xạ ({dl}, {org})." });

        db.MapDealerCpOrgs.Remove(existing);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Deleted = new { DLCPCode = dl, OrgID = org } });
    }
}

public class MapDealerCpOrgGetReq
{
    public string? DLCPCode { get; set; }
    public string? OrgID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
}

public class MapDealerCpOrgEntryReq
{
    public string? DLCPCode { get; set; }
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
}

public class MapDealerCpOrgBatchSaveReq
{
    public string? NetworkID { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
    public bool IsPartialUpdate { get; set; }
    public string? DLCPCode { get; set; }
    public string? OrgID { get; set; }
    public string? FlagActive { get; set; }
    public List<MapDealerCpOrgEntryReq>? Lst_Map_DealerCP_Org { get; set; }
}
