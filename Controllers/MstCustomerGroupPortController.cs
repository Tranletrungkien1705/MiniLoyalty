using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstCustomerGroupController.cs — Mst_CustomerGroup (WA_Mst_CustomerGroup_Get,
/// WA_Mst_CustomerGroup_Save gồm Upsert partial-update + phân cấp BU + Delete cascade sang Mst_CustomerGroupImages).
/// </summary>
[Authorize]
public class MstCustomerGroupController(AppDbContext db) : ControllerBase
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

    private static object ProjectGroup(MstCustomerGroupEntity x) => new
    {
        x.OrgID, x.CustomerGrpCode, x.NetworkID,
        x.CustomerGrpCodeParent, x.CustomerGrpBUCode, x.CustomerGrpBUPattern, x.CustomerGrpLevel,
        x.CustomerGrpName, x.CustomerGrpDesc, x.FlagActive,
        x.LogLUDTimeUTC, x.LogLUBy
    };

    private async Task RecomputeGroupHierarchyAsync()
    {
        var all = await db.MstCustomerGroups.ToListAsync();
        var map = all.ToDictionary(x => $"{x.OrgID}|{x.CustomerGrpCode}", StringComparer.OrdinalIgnoreCase);

        foreach (var g in all)
        {
            if (string.Equals(g.CustomerGrpCode, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                g.CustomerGrpBUCode = "ALL";
                g.CustomerGrpBUPattern = "ALL%";
                g.CustomerGrpLevel = 1;
            }
            else if (string.IsNullOrWhiteSpace(g.CustomerGrpCodeParent))
            {
                g.CustomerGrpBUCode = g.CustomerGrpCode;
                g.CustomerGrpBUPattern = $"{g.CustomerGrpCode}%";
                g.CustomerGrpLevel = 1;
            }
        }

        for (int depth = 1; depth <= 6; depth++)
        {
            foreach (var g in all)
            {
                if (string.Equals(g.CustomerGrpCode, "ALL", StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrWhiteSpace(g.CustomerGrpCodeParent) &&
                    map.TryGetValue($"{g.OrgID}|{g.CustomerGrpCodeParent}", out var parent))
                {
                    var pBu = string.IsNullOrWhiteSpace(parent.CustomerGrpBUCode) ? parent.CustomerGrpCode : parent.CustomerGrpBUCode;
                    g.CustomerGrpBUCode = $"{pBu}.{g.CustomerGrpCode}";
                    g.CustomerGrpBUPattern = $"{g.CustomerGrpBUCode}%";
                    g.CustomerGrpLevel = parent.CustomerGrpLevel + 1;
                }
            }
        }

        await db.SaveChangesAsync();
    }

    private IQueryable<MstCustomerGroupEntity> ApplyGroupFilter(MstCustomerGroupSearchReq req)
    {
        var q = db.MstCustomerGroups.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerGrpCode))
        {
            var gc = req.CustomerGrpCode.Trim();
            q = q.Where(x => x.CustomerGrpCode == gc);
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerGrpCodeParent))
        {
            var gp = req.CustomerGrpCodeParent.Trim();
            q = q.Where(x => x.CustomerGrpCodeParent == gp);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flags = req.FlagActive.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (flags.Count > 0) q = q.Where(x => flags.Contains(x.FlagActive));
        }
        var kw = !string.IsNullOrWhiteSpace(req.KeyWord) ? req.KeyWord : req.CustomerGrpName;
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var pat = LikePat(kw);
            var patRaw = $"%{kw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.CustomerGrpName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CustomerGrpName, patRaw, "\\") ||
                EF.Functions.Like(x.CustomerGrpCode.ToLower(), pat, "\\") ||
                (x.CustomerGrpDesc != null && EF.Functions.Like(x.CustomerGrpDesc.ToLower(), pat, "\\")));
        }
        return q;
    }

    // =========================================================================
    // 1. WA_Mst_CustomerGroup_Get (MstCustomerGroupController.cs:92 → Master.1.cs:11487)
    // =========================================================================
    [HttpPost("/api/mst-customer-group/get"), HttpGet("/api/mst-customer-group/get"),
     HttpPost("/MstCustomerGroup/WA_Mst_CustomerGroup_Get"),
     HttpGet("/Mst_CustomerGroup/Search"), HttpPost("/Mst_CustomerGroup/Search")]
    public async Task<IActionResult> Get([FromBody] MstCustomerGroupSearchReq? body = null, [FromQuery] MstCustomerGroupSearchReq? query = null)
    {
        var req = body ?? query ?? new MstCustomerGroupSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyGroupFilter(req);
        var myCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.CustomerGrpLevel).ThenBy(x => x.CustomerGrpCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = myCount == 0 ? 0 : (int)Math.Ceiling((double)myCount / pageSize);

        var codes = rows.Select(r => r.CustomerGrpCode).ToList();
        var images = await db.MstCustomerGroupImages.AsNoTracking()
            .Where(i => codes.Contains(i.CustomerGrpCode))
            .OrderBy(i => i.Idx).ToListAsync();

        var links = await db.MstCustomerInCustomerGroups.AsNoTracking()
            .Where(l => codes.Contains(l.CustomerGrpCode))
            .ToListAsync();
        var custMap = await db.MstCustomers.AsNoTracking()
            .ToDictionaryAsync(c => $"{c.OrgID}|{c.CustomerCodeSys}", c => c);
        var grpMap = rows.ToDictionary(g => $"{g.OrgID}|{g.CustomerGrpCode}", g => g);

        var projectedLinks = links.Select(l =>
        {
            custMap.TryGetValue($"{l.OrgID}|{l.CustomerCodeSys}", out var mc);
            if (!grpMap.TryGetValue($"{l.OrgID}|{l.CustomerGrpCode}", out var mcg))
                mcg = rows.FirstOrDefault(g => g.CustomerGrpCode == l.CustomerGrpCode);
            return new
            {
                l.CustomerGrpCode,
                l.CustomerCodeSys,
                l.OrgID,
                l.NetworkID,
                l.LogLUDTimeUTC,
                l.LogLUBy,
                mc_CustomerCodeSys = mc?.CustomerCodeSys,
                mc_CustomerCode = mc?.CustomerCode,
                mc_CustomerName = mc?.CustomerName,
                mcg_CustomerGrpCode = mcg?.CustomerGrpCode ?? l.CustomerGrpCode,
                mcg_CustomerGrpName = mcg?.CustomerGrpName,
                mcg_FlagActive = mcg?.FlagActive
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCustomerGroupController.cs::WA_Mst_CustomerGroup_Get — Mst_CustomerGroup",
            MySummaryTable = new { MyCount = myCount },
            PageIndex = pageIndex,
            PageSize = pageSize,
            ItemCount = myCount,
            PageCount = pageCount,
            Lst_Mst_CustomerGroup = rows.Select(ProjectGroup).ToList(),
            Lst_Mst_CustomerGroupImages = images,
            Lst_Mst_CustomerInCustomerGroup = projectedLinks
        });
    }

    [HttpGet("/api/mst-customer-group/get-all-active"), HttpGet("/Mst_CustomerGroup/GetAllActive")]
    public async Task<IActionResult> GetAllActive()
    {
        var rows = await db.MstCustomerGroups.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.CustomerGrpLevel).ThenBy(x => x.CustomerGrpCode)
            .ToListAsync();
        return Ok(new { Success = true, Lst_Mst_CustomerGroup = rows.Select(ProjectGroup).ToList() });
    }

    [HttpGet("/api/mst-customer-group/by-code"), HttpGet("/api/mst-customer-group/{customerGrpCode}")]
    public async Task<IActionResult> GetByCode([FromQuery] string? customerGrpCode = null, [FromRoute(Name = "customerGrpCode")] string? routeCode = null, [FromQuery] string? orgID = null)
    {
        var code = (routeCode ?? customerGrpCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_Create_InvalidOrgID, Message = "Thiếu CustomerGrpCode." });

        var q = db.MstCustomerGroups.AsNoTracking().Where(x => x.CustomerGrpCode == code);
        if (!string.IsNullOrWhiteSpace(orgID))
        {
            var oid = orgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_CheckDB_OrganNotFound, Message = $"Không tìm thấy nhóm khách hàng: {code}" });

        var images = await db.MstCustomerGroupImages.AsNoTracking()
            .Where(x => x.OrgID == entity.OrgID && x.CustomerGrpCode == entity.CustomerGrpCode)
            .OrderBy(x => x.Idx).ToListAsync();

        return Ok(new { Success = true, Data = ProjectGroup(entity), Lst_Mst_CustomerGroupImages = images });
    }

    // =========================================================================
    // 2. WA_Mst_CustomerGroup_Save (MstCustomerGroupController.cs:19 → Master.1.cs:12481)
    // =========================================================================
    [HttpPost("/api/mst-customer-group/save"), HttpPost("/MstCustomerGroup/WA_Mst_CustomerGroup_Save")]
    public async Task<IActionResult> Save([FromBody] MstCustomerGroupSaveReq? req)
    {
        if (req == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_Save_Input_Mst_CustomerGroupTblNotFound, Message = "Thiếu payload Mst_CustomerGroup." });

        var items = req.Lst_Mst_CustomerGroup != null && req.Lst_Mst_CustomerGroup.Count > 0
            ? req.Lst_Mst_CustomerGroup
            : (req.Mst_CustomerGroup != null ? [req.Mst_CustomerGroup] : [req.ToItem()]);

        var isDelete = string.Equals(req.FlagIsDelete?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "Y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

        var actor = Actor(req.WAUserCode ?? req.Actor);
        var now = NowUtc();
        var saved = new List<MstCustomerGroupEntity>();
        var deleted = new List<string>();

        foreach (var item in items)
        {
            var orgId = string.IsNullOrWhiteSpace(item.OrgID) ? "3253935000" : item.OrgID.Trim();
            var grpCode = (item.CustomerGrpCode ?? "").Trim();
            if (string.IsNullOrWhiteSpace(grpCode))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_Create_InvalidOrgID, Message = "Mã nhóm khách hàng (CustomerGrpCode) không được trống." });

            var existing = await db.MstCustomerGroups.FirstOrDefaultAsync(x => x.OrgID == orgId && x.CustomerGrpCode == grpCode);

            if (isDelete)
            {
                if (existing == null)
                    return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_CheckDB_OrganNotFound, Message = $"Không tìm thấy nhóm khách hàng: {grpCode}" });

                if (string.Equals(grpCode, "ALL", StringComparison.OrdinalIgnoreCase))
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_CheckDB_FlagActiveNotMatched, Message = "Không được xóa nhóm gốc ALL." });

                if (await db.MstCustomerGroups.AnyAsync(x => x.OrgID == orgId && x.CustomerGrpCodeParent == grpCode))
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_CheckDB_FlagActiveNotMatched, Message = $"Nhóm {grpCode} đang có nhóm con trực thuộc." });

                db.MstCustomerGroupImages.RemoveRange(await db.MstCustomerGroupImages.Where(x => x.OrgID == orgId && x.CustomerGrpCode == grpCode).ToListAsync());
                db.MstCustomerInCustomerGroups.RemoveRange(await db.MstCustomerInCustomerGroups.Where(x => x.OrgID == orgId && x.CustomerGrpCode == grpCode).ToListAsync());
                db.MstCustomerGroups.Remove(existing);
                deleted.Add(grpCode);
                continue;
            }

            if (existing == null)
            {
                if (string.IsNullOrWhiteSpace(item.CustomerGrpName))
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_Create_InvalidOrganName, Message = "Tên nhóm khách hàng (CustomerGrpName) không được trống." });

                existing = new MstCustomerGroupEntity
                {
                    OrgID = orgId,
                    CustomerGrpCode = grpCode,
                    NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? "3253935000" : item.NetworkID.Trim(),
                    CustomerGrpCodeParent = string.IsNullOrWhiteSpace(item.CustomerGrpCodeParent) ? "ALL" : item.CustomerGrpCodeParent.Trim(),
                    CustomerGrpName = item.CustomerGrpName.Trim(),
                    CustomerGrpDesc = item.CustomerGrpDesc?.Trim(),
                    FlagActive = NormFlag(item.FlagActive, "1"),
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.MstCustomerGroups.Add(existing);
            }
            else
            {
                // Partial Update chống wipe cột
                if (item.NetworkID != null) existing.NetworkID = item.NetworkID.Trim();
                if (item.CustomerGrpCodeParent != null) existing.CustomerGrpCodeParent = string.IsNullOrWhiteSpace(item.CustomerGrpCodeParent) ? null : item.CustomerGrpCodeParent.Trim();
                if (item.CustomerGrpName != null)
                {
                    if (string.IsNullOrWhiteSpace(item.CustomerGrpName))
                        return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_Create_InvalidOrganName, Message = "Tên nhóm khách hàng (CustomerGrpName) không được trống." });
                    existing.CustomerGrpName = item.CustomerGrpName.Trim();
                }
                if (item.CustomerGrpDesc != null) existing.CustomerGrpDesc = item.CustomerGrpDesc.Trim();
                if (item.FlagActive != null) existing.FlagActive = NormFlag(item.FlagActive, existing.FlagActive);
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
            }

            if (req.Lst_Mst_CustomerGroupImages != null)
            {
                var oldImgs = await db.MstCustomerGroupImages.Where(x => x.OrgID == orgId && x.CustomerGrpCode == grpCode).ToListAsync();
                db.MstCustomerGroupImages.RemoveRange(oldImgs);
                int idx = 1;
                foreach (var img in req.Lst_Mst_CustomerGroupImages)
                {
                    db.MstCustomerGroupImages.Add(new MstCustomerGroupImagesEntity
                    {
                        Idx = img.Idx ?? idx++,
                        OrgID = orgId,
                        CustomerGrpCode = grpCode,
                        NetworkID = existing.NetworkID,
                        ImagePath = img.ImagePath?.Trim(),
                        ImageName = img.ImageName?.Trim(),
                        ImageDesc = img.ImageDesc?.Trim(),
                        FlagPrimaryImage = NormFlag(img.FlagPrimaryImage, "0"),
                        ImageSpec = img.ImageSpec?.Trim(),
                        FlagActive = NormFlag(img.FlagActive, "1"),
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }
            }

            saved.Add(existing);
        }

        await db.SaveChangesAsync();
        if (!isDelete) await RecomputeGroupHierarchyAsync();

        if (isDelete)
            return Ok(new { Success = true, Deleted = deleted });

        var reloaded = await db.MstCustomerGroups.AsNoTracking()
            .Where(x => saved.Select(s => s.CustomerGrpCode).Contains(x.CustomerGrpCode))
            .OrderBy(x => x.CustomerGrpLevel).ThenBy(x => x.CustomerGrpCode)
            .ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCustomerGroupController.cs::WA_Mst_CustomerGroup_Save — Mst_CustomerGroup",
            Data = reloaded.Count == 1 ? ProjectGroup(reloaded[0]) : null,
            Lst_Mst_CustomerGroup = reloaded.Select(ProjectGroup).ToList()
        });
    }

    [HttpPost("/api/mst-customer-group/delete"), HttpDelete("/api/mst-customer-group/delete"), HttpDelete("/api/mst-customer-group/{customerGrpCode}")]
    public async Task<IActionResult> Delete([FromBody] MstCustomerGroupDeleteReq? body = null, [FromRoute(Name = "customerGrpCode")] string? routeCode = null, [FromQuery] string? customerGrpCode = null, [FromQuery] string? orgID = null)
    {
        var code = (routeCode ?? customerGrpCode ?? body?.CustomerGrpCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_Create_InvalidOrgID, Message = "Thiếu CustomerGrpCode." });

        if (string.Equals(code, "ALL", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_CheckDB_FlagActiveNotMatched, Message = "Không được xóa nhóm gốc ALL." });

        var oid = (body?.OrgID ?? orgID ?? "").Trim();
        var q = db.MstCustomerGroups.Where(x => x.CustomerGrpCode == code);
        if (!string.IsNullOrWhiteSpace(oid)) q = q.Where(x => x.OrgID == oid);
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_CheckDB_OrganNotFound, Message = $"Không tìm thấy nhóm khách hàng: {code}" });

        if (await db.MstCustomerGroups.AnyAsync(x => x.OrgID == entity.OrgID && x.CustomerGrpCodeParent == entity.CustomerGrpCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CustomerGroup_CheckDB_FlagActiveNotMatched, Message = $"Nhóm {entity.CustomerGrpCode} đang có nhóm con trực thuộc." });

        db.MstCustomerGroupImages.RemoveRange(await db.MstCustomerGroupImages.Where(x => x.OrgID == entity.OrgID && x.CustomerGrpCode == entity.CustomerGrpCode).ToListAsync());
        db.MstCustomerInCustomerGroups.RemoveRange(await db.MstCustomerInCustomerGroups.Where(x => x.OrgID == entity.OrgID && x.CustomerGrpCode == entity.CustomerGrpCode).ToListAsync());
        db.MstCustomerGroups.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, DeletedCustomerGrpCode = entity.CustomerGrpCode });
    }

    [HttpGet("/api/mst-customer-group/export")]
    public async Task<IActionResult> Export([FromQuery] MstCustomerGroupSearchReq query)
    {
        var rows = await ApplyGroupFilter(query).OrderBy(x => x.CustomerGrpLevel).ThenBy(x => x.CustomerGrpCode).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("OrgID,CustomerGrpCode,CustomerGrpCodeParent,CustomerGrpLevel,CustomerGrpBUCode,CustomerGrpName,CustomerGrpDesc,FlagActive,LogLUDTimeUTC");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(r.OrgID), Csv(r.CustomerGrpCode), Csv(r.CustomerGrpCodeParent), r.CustomerGrpLevel,
                Csv(r.CustomerGrpBUCode), Csv(r.CustomerGrpName), Csv(r.CustomerGrpDesc), Csv(r.FlagActive), Csv(r.LogLUDTimeUTC)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "Mst_CustomerGroup.csv");
    }

    private static string NormFlag(string? v, string fallback)
    {
        if (string.IsNullOrWhiteSpace(v)) return fallback;
        var s = v.Trim().ToLowerInvariant();
        return (s == "1" || s == "true" || s == "y" || s == "yes") ? "1" : "0";
    }
}

public class MstCustomerGroupSearchReq
{
    public string? OrgID { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? CustomerGrpCodeParent { get; set; }
    public string? CustomerGrpName { get; set; }
    public string? KeyWord { get; set; }
    public string? FlagActive { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 20;
}

public class MstCustomerGroupItemReq
{
    public string? OrgID { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? NetworkID { get; set; }
    public string? CustomerGrpCodeParent { get; set; }
    public string? CustomerGrpName { get; set; }
    public string? CustomerGrpDesc { get; set; }
    public string? FlagActive { get; set; }
}

public class MstCustomerGroupImageItemReq
{
    public int? Idx { get; set; }
    public string? ImagePath { get; set; }
    public string? ImageName { get; set; }
    public string? ImageDesc { get; set; }
    public string? FlagPrimaryImage { get; set; }
    public string? ImageSpec { get; set; }
    public string? FlagActive { get; set; }
}

public class MstCustomerGroupSaveReq : MstCustomerGroupItemReq
{
    public string? WAUserCode { get; set; }
    public string? Actor { get; set; }
    public string? FlagIsDelete { get; set; }
    public MstCustomerGroupItemReq? Mst_CustomerGroup { get; set; }
    public List<MstCustomerGroupItemReq>? Lst_Mst_CustomerGroup { get; set; }
    public List<MstCustomerGroupImageItemReq>? Lst_Mst_CustomerGroupImages { get; set; }

    public MstCustomerGroupItemReq ToItem() => this;
}

public class MstCustomerGroupDeleteReq { public string? OrgID { get; set; } public string? CustomerGrpCode { get; set; } }
