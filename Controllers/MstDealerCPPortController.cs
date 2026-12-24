using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Mst_DealerCPController.cs &amp; Master.Loyalty.cs — Mst_DealerCP &amp; Map_DealerCP_Org
/// (Search, GetAllActive, GetByDLCPCode, GetByOrgID, CreateOld, Create, Update, Delete,
/// DeleteMultiple, Import, Export, ExportTemplate, MapOrgSave, MapOrgGet).
/// </summary>
[Authorize]
public class MstDealerCPController(AppDbContext db) : ControllerBase
{

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }
    private static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";

    private async Task RebuildDealerBuHierarchyAsync()
    {
        var all = await db.MstDealerCps.ToListAsync();
        var map = all.ToDictionary(x => x.DLCPCode, StringComparer.OrdinalIgnoreCase);

        if (map.TryGetValue("HO", out var root))
        {
            root.DLCPBUCode = "HO";
            root.DLCPBUPattern = "HO%";
            root.DLCPLevel = 1;
        }

        // Cập nhật cây phân cấp tối đa 6 tầng theo Mst_DealerCP_UpdBU (Master.Loyalty.cs:2952-2968)
        for (int depth = 0; depth <= 6; depth++)
        {
            foreach (var item in all)
            {
                if (string.Equals(item.DLCPCode, "HO", StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrWhiteSpace(item.DLCPCodeParent) && map.TryGetValue(item.DLCPCodeParent, out var parent))
                {
                    var pBu = string.IsNullOrWhiteSpace(parent.DLCPBUCode) ? parent.DLCPCode : parent.DLCPBUCode;
                    item.DLCPBUCode = $"{pBu}.{item.DLCPCode}";
                    item.DLCPBUPattern = $"{item.DLCPBUCode}%";
                    item.DLCPLevel = parent.DLCPLevel + 1;
                }
                else
                {
                    item.DLCPBUCode = item.DLCPCode;
                    item.DLCPBUPattern = $"{item.DLCPCode}%";
                    item.DLCPLevel = 1;
                }
            }
        }
        await db.SaveChangesAsync();
    }

    private async Task<List<object>> EnrichDealersAsync(List<MstDealerCpEntity> rows)
    {
        var allDealers = await db.MstDealerCps.AsNoTracking()
            .ToDictionaryAsync(x => x.DLCPCode, x => x.DLCPName);
        var dlCodes = rows.Select(r => r.DLCPCode).ToList();
        var maps = await db.MapDealerCpOrgs.AsNoTracking()
            .Where(m => dlCodes.Contains(m.DLCPCode))
            .ToListAsync();
        var mapByDl = maps.GroupBy(m => m.DLCPCode).ToDictionary(g => g.Key, g => g.First());
        var orgIds = maps.Select(m => m.OrgID).Distinct().ToList();
        var nntByOrg = await db.MstNnts.AsNoTracking()
            .Where(n => orgIds.Contains(n.OrgID))
            .GroupBy(n => n.OrgID)
            .ToDictionaryAsync(g => g.Key, g => g.First());

        return rows.Select(x =>
        {
            string? parentName = null;
            if (!string.IsNullOrWhiteSpace(x.DLCPCodeParent))
                allDealers.TryGetValue(x.DLCPCodeParent, out parentName);
            mapByDl.TryGetValue(x.DLCPCode, out var m);
            MstNntEntity? nnt = null;
            if (m != null) nntByOrg.TryGetValue(m.OrgID, out nnt);

            return (object)new
            {
                x.DLCPCode,
                x.NetworkID,
                x.DLCPCodeParent,
                x.DLCPBUCode,
                x.DLCPBUPattern,
                x.DLCPLevel,
                x.DLCPName,
                x.DLCPPhoneNo,
                x.FlagRoot,
                x.FlagActive,
                x.FlagBirthPoints,
                x.Remark,
                x.LogLUDTimeUTC,
                x.LogLUBy,
                mdcp_DLCPNameParent = parentName,
                mo_OrgID = m?.OrgID,
                mnnt_MST = nnt?.MST,
                mnnt_NNTFullName = nnt?.NNTFullName,
                mnnt_ContactEmail = nnt?.ContactEmail
            };
        }).ToList();
    }

    private IQueryable<MstDealerCpEntity> ApplyFilter(MstDealerCpSearchReq req)
    {
        var q = db.MstDealerCps.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(req.DLCPCode))
        {
            var code = req.DLCPCode.Trim();
            q = q.Where(x => x.DLCPCode == code);
        }
        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var orgId = req.OrgID.Trim();
            var mappedCodes = db.MapDealerCpOrgs.AsNoTracking()
                .Where(m => m.OrgID == orgId)
                .Select(m => m.DLCPCode);
            q = q.Where(x => mappedCodes.Contains(x.DLCPCode));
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
                EF.Functions.Like(x.DLCPName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.DLCPName, patRaw, "\\") ||
                EF.Functions.Like(x.DLCPCode.ToLower(), pat, "\\"));
        }
        return q;
    }

    // =========================================================================
    // 1. Search / WA_Mst_DealerCP_Get / GetAllActive / GetByDLCPCode / GetByOrgID
    // =========================================================================
    [HttpPost("/api/mst-dealercp/get"), HttpGet("/api/mst-dealercp/get"),
     HttpPost("/MstDealerCP/WA_Mst_DealerCP_Get")]
    public async Task<IActionResult> Get([FromBody] MstDealerCpSearchReq? body = null, [FromQuery] MstDealerCpSearchReq? query = null)
    {
        var req = body ?? query ?? new MstDealerCpSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyFilter(req);
        var myCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.DLCPLevel).ThenBy(x => x.DLCPCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var enriched = await EnrichDealersAsync(rows);

        var dlCodes = rows.Select(r => r.DLCPCode).ToList();
        var maps = await db.MapDealerCpOrgs.AsNoTracking().Where(m => dlCodes.Contains(m.DLCPCode)).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Mst_DealerCPController.cs::WA_Mst_DealerCP_Get — Mst_DealerCP",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_DealerCP = enriched,
            Lst_Map_DealerCP_Org = maps
        });
    }

    [HttpGet("/api/mst-dealercp/search"), HttpPost("/api/mst-dealercp/search"),
     HttpGet("/Mst_DealerCP/Search"), HttpPost("/Mst_DealerCP/Search")]
    public async Task<IActionResult> Search([FromQuery] MstDealerCpSearchReq? query = null, [FromBody] MstDealerCpSearchReq? body = null)
    {
        var req = body ?? query ?? new MstDealerCpSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 10 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyFilter(req);
        var itemCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.DLCPLevel).ThenBy(x => x.DLCPCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = itemCount == 0 ? 0 : (int)Math.Ceiling((double)itemCount / pageSize);
        var enriched = await EnrichDealersAsync(rows);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Mst_DealerCPController.cs::Search — Mst_DealerCP",
            Data = new
            {
                PageIndex = pageIndex,
                PageSize = pageSize,
                ItemCount = itemCount,
                PageCount = pageCount,
                DataList = enriched
            }
        });
    }

    [HttpGet("/api/mst-dealercp/get-all-active"), HttpPost("/api/mst-dealercp/get-all-active"),
     HttpGet("/Mst_DealerCP/GetAllActive"), HttpPost("/Mst_DealerCP/GetAllActive")]
    public async Task<IActionResult> GetAllActive([FromQuery] string? OrgID = null)
    {
        var q = db.MstDealerCps.AsNoTracking().Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(OrgID))
        {
            var org = OrgID.Trim();
            var mapped = db.MapDealerCpOrgs.AsNoTracking().Where(m => m.OrgID == org).Select(m => m.DLCPCode);
            q = q.Where(x => mapped.Contains(x.DLCPCode));
        }
        var rows = await q.OrderBy(x => x.DLCPLevel).ThenBy(x => x.DLCPCode).ToListAsync();
        var enriched = await EnrichDealersAsync(rows);
        var maps = await db.MapDealerCpOrgs.AsNoTracking().Where(m => m.FlagActive == "1").ToListAsync();
        return Ok(new
        {
            Success = true,
            Data = new { Lst_Mst_DealerCP = enriched, Lst_Map_DealerCP_Org = maps }
        });
    }

    [HttpGet("/api/mst-dealercp/by-code"), HttpGet("/api/mst-dealercp/{dlcpCode}"),
     HttpGet("/Mst_DealerCP/GetByDLCPCode"), HttpPost("/Mst_DealerCP/GetByDLCPCode")]
    public async Task<IActionResult> GetByDLCPCode([FromQuery] string? DLCPCode = null, [FromRoute(Name = "dlcpCode")] string? routeCode = null)
    {
        var code = (routeCode ?? DLCPCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_Create_InvalidDLCPCode, Message = "Thiếu DLCPCode." });

        var row = await db.MstDealerCps.AsNoTracking().FirstOrDefaultAsync(x => x.DLCPCode == code);
        if (row == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_CheckDB_DLNotFound, Message = $"Không tìm thấy đại lý: {code}" });

        var enriched = await EnrichDealersAsync([row]);
        return Ok(new { Success = true, Data = enriched[0] });
    }

    [HttpGet("/api/mst-dealercp/by-org"), HttpGet("/Mst_DealerCP/GetByOrgID"), HttpPost("/Mst_DealerCP/GetByOrgID")]
    public async Task<IActionResult> GetByOrgID([FromQuery] string? OrgID = null)
    {
        if (string.IsNullOrWhiteSpace(OrgID))
            return Ok(new { Success = true, Data = (object?)null });

        var org = OrgID.Trim();
        var map = await db.MapDealerCpOrgs.AsNoTracking().FirstOrDefaultAsync(m => m.OrgID == org);
        if (map == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_CheckDB_DLNotFound, Message = $"Không tìm thấy đại lý cho OrgID: {org}" });

        var row = await db.MstDealerCps.AsNoTracking().FirstOrDefaultAsync(x => x.DLCPCode == map.DLCPCode);
        if (row == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_CheckDB_DLNotFound, Message = $"Không tìm thấy đại lý: {map.DLCPCode}" });

        var enriched = await EnrichDealersAsync([row]);
        return Ok(new { Success = true, Data = enriched[0] });
    }

    // =========================================================================
    // 2. CreateOld & Create (Mst_DealerCPController.cs:436, 523 → Master.Loyalty.cs:3205)
    // =========================================================================
    [HttpPost("/api/mst-dealercp/create-old"), HttpPost("/Mst_DealerCP/CreateOld")]
    public async Task<IActionResult> CreateOld([FromBody] MstDealerCpCreateReq? req)
    {
        return await CreateInternalAsync(req, withNntAndMap: false);
    }

    [HttpPost("/api/mst-dealercp/create"), HttpPost("/MstDealerCP/WA_Mst_DealerCP_Create"), HttpPost("/Mst_DealerCP/Create")]
    public async Task<IActionResult> Create([FromBody] MstDealerCpCreateReq? req)
    {
        return await CreateInternalAsync(req, withNntAndMap: true);
    }

    private async Task<IActionResult> CreateInternalAsync(MstDealerCpCreateReq? req, bool withNntAndMap)
    {
        var code = (req?.DLCPCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_Create_InvalidDLCPCode, Message = "Mã đại lý (DLCPCode) không được trống." });

        if (await db.MstDealerCps.AnyAsync(x => x.DLCPCode == code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_CheckDB_DLExist, Message = $"Mã đại lý {code} đã tồn tại." });

        var parentCode = string.IsNullOrWhiteSpace(req?.DLCPCodeParent) ? null : req.DLCPCodeParent.Trim();
        if (!string.IsNullOrWhiteSpace(parentCode))
        {
            var parent = await db.MstDealerCps.AsNoTracking().FirstOrDefaultAsync(x => x.DLCPCode == parentCode);
            if (parent == null)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_CheckDB_DLNotFound, Message = $"Không tìm thấy đại lý cha: {parentCode}" });
            if (parent.FlagActive != "1")
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_CheckDB_FlagActiveNotMatched, Message = $"Đại lý cha {parentCode} đang ngừng hoạt động." });
        }

        var now = NowUtc();
        var actor = Actor(req?.WAUserCode);
        var netId = string.IsNullOrWhiteSpace(req?.NetworkID) ? "3253935000" : req.NetworkID.Trim();
        var mst = (req?.MST ?? req?.mnnt_MST ?? "").Trim();

        string? resolvedOrgId = string.IsNullOrWhiteSpace(req?.OrgID) ? null : req.OrgID.Trim();
        if (withNntAndMap && !string.IsNullOrWhiteSpace(mst))
        {
            var existingNnt = await db.MstNnts.FirstOrDefaultAsync(n => n.MST == mst);
            if (existingNnt == null)
            {
                resolvedOrgId ??= mst;
                db.MstNnts.Add(new MstNntEntity
                {
                    MST = mst,
                    OrgID = resolvedOrgId,
                    NetworkID = netId,
                    NNTFullName = (req?.NNTFullName ?? req?.mnnt_NNTFullName ?? req?.DLCPName ?? code).Trim(),
                    ContactEmail = (req?.ContactEmail ?? req?.mnnt_ContactEmail ?? "").Trim(),
                    DLCode = code,
                    MSTParent = "0100100001",
                    RegisterStatus = LoyaltyConst.RegisterStatus.Finish,
                    FlagActive = "1",
                    CreateDTimeUTC = now,
                    CreateBy = actor,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                });
                await db.SaveChangesAsync();
            }
            else
            {
                resolvedOrgId = existingNnt.OrgID;
            }
        }

        var entity = new MstDealerCpEntity
        {
            DLCPCode = code,
            NetworkID = netId,
            DLCPCodeParent = parentCode,
            DLCPBUCode = "X",
            DLCPBUPattern = "X",
            DLCPLevel = 1,
            DLCPName = (req?.DLCPName ?? code).Trim(),
            DLCPPhoneNo = req?.DLCPPhoneNo?.Trim(),
            FlagActive = "1",
            FlagRoot = "0",
            FlagBirthPoints = string.IsNullOrWhiteSpace(req?.FlagBirthPoints) ? "0" : req.FlagBirthPoints.Trim(),
            Remark = req?.Remark?.Trim(),
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.MstDealerCps.Add(entity);
        await db.SaveChangesAsync();

        await RebuildDealerBuHierarchyAsync();

        if (withNntAndMap && !string.IsNullOrWhiteSpace(resolvedOrgId))
        {
            var dupMap = await db.MapDealerCpOrgs.AnyAsync(m => m.DLCPCode == code && m.OrgID == resolvedOrgId);
            if (!dupMap)
            {
                db.MapDealerCpOrgs.Add(new MapDealerCpOrgEntity
                {
                    DLCPCode = code,
                    OrgID = resolvedOrgId,
                    NetworkID = netId,
                    FlagActive = "1",
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                });
                await db.SaveChangesAsync();
            }
        }

        var enriched = await EnrichDealersAsync([entity]);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Mst_DealerCPController.cs::Create — Mst_DealerCP",
            Data = enriched[0]
        });
    }

    // =========================================================================
    // 3. Update (partial theo Ft_Cols_Upd — Master.Loyalty.cs:3565)
    // =========================================================================
    [HttpPut("/api/mst-dealercp/update"), HttpPost("/api/mst-dealercp/update"),
     HttpPost("/MstDealerCP/WA_Mst_DealerCP_Update"), HttpPost("/Mst_DealerCP/Update")]
    public async Task<IActionResult> Update([FromBody] MstDealerCpUpdateReq? req)
    {
        var code = (req?.DLCPCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_Create_InvalidDLCPCode, Message = "Thiếu DLCPCode." });

        var entity = await db.MstDealerCps.FirstOrDefaultAsync(x => x.DLCPCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_CheckDB_DLNotFound, Message = $"Không tìm thấy đại lý: {code}" });

        var cols = (req?.Ft_Cols_Upd ?? "").ToUpperInvariant();
        var useCols = !string.IsNullOrWhiteSpace(cols);

        if (useCols ? cols.Contains("DLCPNAME") : req?.DLCPName != null)
            entity.DLCPName = (req?.DLCPName ?? entity.DLCPName).Trim();
        if (useCols ? cols.Contains("DLCPPHONENO") : req?.DLCPPhoneNo != null)
            entity.DLCPPhoneNo = req?.DLCPPhoneNo?.Trim();
        if (useCols ? cols.Contains("DLCPCODEPARENT") : req?.DLCPCodeParent != null)
            entity.DLCPCodeParent = string.IsNullOrWhiteSpace(req?.DLCPCodeParent) ? null : req.DLCPCodeParent.Trim();
        if (useCols ? cols.Contains("FLAGACTIVE") : req?.FlagActive != null)
            entity.FlagActive = req?.FlagActive == "0" ? "0" : "1";
        if (useCols ? cols.Contains("FLAGBIRTHPOINTS") : req?.FlagBirthPoints != null)
            entity.FlagBirthPoints = req?.FlagBirthPoints == "1" ? "1" : "0";
        if (useCols ? cols.Contains("REMARK") : req?.Remark != null)
            entity.Remark = req?.Remark?.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode);
        await db.SaveChangesAsync();
        await RebuildDealerBuHierarchyAsync();

        var enriched = await EnrichDealersAsync([entity]);
        return Ok(new { Success = true, Data = enriched[0] });
    }

    // =========================================================================
    // 4. Delete & DeleteMultiple
    // =========================================================================
    [HttpDelete("/api/mst-dealercp/delete"), HttpPost("/api/mst-dealercp/delete"),
     HttpPost("/MstDealerCP/WA_Mst_DealerCP_Delete"), HttpPost("/Mst_DealerCP/Delete")]
    public async Task<IActionResult> Delete([FromQuery] string? DLCPCode = null, [FromBody] MstDealerCpKeyReq? body = null)
    {
        var code = (DLCPCode ?? body?.DLCPCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_DLCPCode", Message = "Thiếu DLCPCode." });

        var entity = await db.MstDealerCps.FirstOrDefaultAsync(x => x.DLCPCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_CheckDB_DLNotFound, Message = $"Không tìm thấy đại lý: {code}" });

        var maps = await db.MapDealerCpOrgs.Where(m => m.DLCPCode == code).ToListAsync();
        db.MapDealerCpOrgs.RemoveRange(maps);
        db.MstDealerCps.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, DeletedDLCPCode = code });
    }

    [HttpPost("/api/mst-dealercp/delete-multiple"), HttpPost("/Mst_DealerCP/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] List<MstDealerCpKeyReq>? items)
    {
        if (items == null || items.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = "invalid_DLCPCode", Message = "Danh sách xóa rỗng." });

        var codes = items.Select(i => (i.DLCPCode ?? "").Trim()).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();
        var entities = await db.MstDealerCps.Where(x => codes.Contains(x.DLCPCode)).ToListAsync();
        if (entities.Count != codes.Count)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_CheckDB_DLNotFound, Message = "Một hoặc nhiều mã đại lý không tồn tại." });

        var maps = await db.MapDealerCpOrgs.Where(m => codes.Contains(m.DLCPCode)).ToListAsync();
        db.MapDealerCpOrgs.RemoveRange(maps);
        db.MstDealerCps.RemoveRange(entities);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, DeletedCount = entities.Count });
    }

    // =========================================================================
    // 5. Map_DealerCP_Org (WA_Map_DealerCP_Org_Save / Get)
    // =========================================================================
    [HttpPost("/api/mst-dealercp/map-org/save"), HttpPost("/MstDealerCP/WA_Map_DealerCP_Org_Save")]
    public async Task<IActionResult> MapOrgSave([FromBody] MapDealerCpOrgSaveReq? req)
    {
        var list = req?.Lst_Map_DealerCP_Org;
        if (list == null || list.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerCP_Org_Save_InputTblDtlNotFound, Message = "Danh sách Map_DealerCP_Org rỗng." });

        var now = NowUtc();
        var actor = Actor(req?.WAUserCode);
        var netId = string.IsNullOrWhiteSpace(req?.NetworkID) ? "3253935000" : req.NetworkID.Trim();

        foreach (var m in list)
        {
            var dl = (m.DLCPCode ?? "").Trim();
            var org = (m.OrgID ?? "").Trim();
            if (string.IsNullOrWhiteSpace(dl) || string.IsNullOrWhiteSpace(org))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerCP_Org_Save_InvalidValue, Message = "DLCPCode và OrgID không được trống." });
            if (await db.MapDealerCpOrgs.AnyAsync(x => x.DLCPCode == dl && x.OrgID == org))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerCP_Org_Save_InvalidValue, Message = $"Ánh xạ ({dl}, {org}) đã tồn tại." });
        }

        var dlCodes = list.Select(x => x.DLCPCode!.Trim()).Distinct().ToList();
        var existing = await db.MapDealerCpOrgs.Where(x => dlCodes.Contains(x.DLCPCode)).ToListAsync();
        db.MapDealerCpOrgs.RemoveRange(existing);

        foreach (var m in list)
        {
            db.MapDealerCpOrgs.Add(new MapDealerCpOrgEntity
            {
                DLCPCode = m.DLCPCode!.Trim(),
                OrgID = m.OrgID!.Trim(),
                NetworkID = netId,
                FlagActive = "1",
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }
        await db.SaveChangesAsync();
        return Ok(new { Success = true, SavedCount = list.Count });
    }

    [HttpGet("/api/mst-dealercp/map-org/get"), HttpPost("/api/mst-dealercp/map-org/get"),
     HttpPost("/MstDealerCP/WA_Map_DealerCP_Org_Get")]
    public async Task<IActionResult> MapOrgGet([FromQuery] string? DLCPCode = null, [FromQuery] string? OrgID = null)
    {
        var q = db.MapDealerCpOrgs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(DLCPCode)) q = q.Where(x => x.DLCPCode == DLCPCode.Trim());
        if (!string.IsNullOrWhiteSpace(OrgID)) q = q.Where(x => x.OrgID == OrgID.Trim());
        var list = await q.OrderBy(x => x.DLCPCode).ThenBy(x => x.OrgID).ToListAsync();
        return Ok(new { Success = true, Lst_Map_DealerCP_Org = list });
    }

    // =========================================================================
    // 6. Import / Export / ExportTemplate
    // =========================================================================
    [HttpPost("/api/mst-dealercp/import"), HttpPost("/Mst_DealerCP/Import")]
    public async Task<IActionResult> Import([FromBody] List<MstDealerCpCreateReq>? rows)
    {
        if (rows == null || rows.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_DealerCP_Create_InvalidDLCPCode, Message = "Danh sách import trống." });

        int imported = 0;
        foreach (var r in rows)
        {
            var res = await CreateInternalAsync(r, withNntAndMap: true);
            if (res is ObjectResult obj && (obj.StatusCode ?? 200) >= 400) return res;
            imported++;
        }
        return Ok(new { Success = true, ImportedCount = imported });
    }

    [HttpGet("/api/mst-dealercp/export"), HttpPost("/api/mst-dealercp/export"),
     HttpGet("/Mst_DealerCP/Export"), HttpPost("/Mst_DealerCP/Export")]
    public async Task<IActionResult> Export([FromQuery] MstDealerCpSearchReq req)
    {
        var rows = await ApplyFilter(req).OrderBy(x => x.DLCPLevel).ThenBy(x => x.DLCPCode).AsNoTracking().ToListAsync();
        var enriched = await EnrichDealersAsync(rows);

        var sb = new StringBuilder();
        sb.AppendLine("Mã đại lý,Tên đại lý,Mã đại lý cha,Số điện thoại,MST,Tên công ty,Email,Trạng thái");
        foreach (dynamic item in enriched)
        {
            sb.AppendLine(string.Join(",",
                Csv((string?)item.DLCPCode),
                Csv((string?)item.DLCPName),
                Csv((string?)item.DLCPCodeParent),
                Csv((string?)item.DLCPPhoneNo),
                Csv((string?)item.mnnt_MST),
                Csv((string?)item.mnnt_NNTFullName),
                Csv((string?)item.mnnt_ContactEmail),
                Csv((string?)item.FlagActive)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Mst_DealerCP_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("/api/mst-dealercp/export-template"), HttpGet("/Mst_DealerCP/ExportTemplate")]
    public IActionResult ExportTemplate()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Mã đại lý (*),Mã đại lý cha (*),Tên đại lý (*),Số điện thoại,MST (*),Tên công ty (*),Email (*)");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "Mst_DealerCP_Template.csv");
    }
}

public class MstDealerCpSearchReq
{
    public string? OrgID { get; set; }
    public string? DLCPCode { get; set; }
    public string? KeyWord { get; set; }
    public string? FlagActive { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 10;
}

public class MstDealerCpCreateReq
{
    public string? DLCPCode { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? DLCPCodeParent { get; set; }
    public string? DLCPName { get; set; }
    public string? DLCPPhoneNo { get; set; }
    public string? FlagBirthPoints { get; set; }
    public string? Remark { get; set; }
    public string? MST { get; set; }
    public string? NNTFullName { get; set; }
    public string? ContactEmail { get; set; }
    public string? mnnt_MST { get; set; }
    public string? mnnt_NNTFullName { get; set; }
    public string? mnnt_ContactEmail { get; set; }
    public string? WAUserCode { get; set; }
}

public class MstDealerCpUpdateReq
{
    public string? DLCPCode { get; set; }
    public string? DLCPCodeParent { get; set; }
    public string? DLCPName { get; set; }
    public string? DLCPPhoneNo { get; set; }
    public string? FlagActive { get; set; }
    public string? FlagBirthPoints { get; set; }
    public string? Remark { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public string? WAUserCode { get; set; }
}

public class MstDealerCpKeyReq
{
    public string? DLCPCode { get; set; }
}

public class MapDealerCpOrgSaveReq
{
    public string? NetworkID { get; set; }
    public string? WAUserCode { get; set; }
    public List<MapDealerCpOrgItemReq>? Lst_Map_DealerCP_Org { get; set; }
}

public class MapDealerCpOrgItemReq
{
    public string? DLCPCode { get; set; }
    public string? OrgID { get; set; }
}
