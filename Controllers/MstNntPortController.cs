using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstNNTController.cs — Mst_NNT (đủ 18 Biz actions từ 11.BackEnd/MstNNTController.cs
/// → Master.cs &amp; Master.1.cs LIVE, kèm thuật toán phân cấp cây BU Mst_NNT_UpdBU).
/// </summary>
[Authorize]
public class MstNNTController(AppDbContext db) : ControllerBase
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
    private static string TodayStr() => DateTime.UtcNow.ToString("yyyy-MM-dd");
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }

    /// <summary>
    /// Port 1:1 Mst_NNT_UpdBU() (Master.cs:7896-7932):
    /// Cập nhật MSTBUCode, MSTBUPattern, MSTLevel tối đa 6 tầng từ gốc 'ALL'.
    /// </summary>
    private async Task RecomputeBuHierarchyAsync()
    {
        var all = await db.MstNnts.ToListAsync();
        var map = all.ToDictionary(x => x.MST, StringComparer.OrdinalIgnoreCase);

        foreach (var n in all)
        {
            if (string.Equals(n.MST, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                n.MSTBUCode = "ALL";
                n.MSTBUPattern = "ALL%";
                n.MSTLevel = 1;
            }
            else if (string.IsNullOrWhiteSpace(n.MSTParent))
            {
                n.MSTBUCode = n.MST;
                n.MSTBUPattern = $"{n.MST}%";
                n.MSTLevel = 1;
            }
        }

        for (int depth = 1; depth <= 6; depth++)
        {
            foreach (var n in all)
            {
                if (string.Equals(n.MST, "ALL", StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrWhiteSpace(n.MSTParent) && map.TryGetValue(n.MSTParent, out var parent))
                {
                    var pBu = string.IsNullOrWhiteSpace(parent.MSTBUCode) ? parent.MST : parent.MSTBUCode;
                    n.MSTBUCode = $"{pBu}.{n.MST}";
                    n.MSTBUPattern = $"{n.MSTBUCode}%";
                    n.MSTLevel = parent.MSTLevel + 1;
                }
            }
        }

        await db.SaveChangesAsync();
    }

    private static object ProjectNnt(MstNntEntity x) => new
    {
        // Đủ 100% 53 cột DB của Mst_NNT
        x.MST, x.OrgID, x.NNTFullName, x.NNTShortName, x.NetworkID,
        x.MSTParent, x.MSTBUCode, x.MSTBUPattern, x.MSTLevel,
        x.ProvinceCode, x.DistrictCode, x.DLCode,
        x.NNTAddress, x.NNTMobile, x.NNTPhone, x.NNTFax,
        x.PresentBy, x.BusinessRegNo, x.NNTPosition, x.PresentIDNo, x.PresentIDType,
        x.GovTaxID, x.ContactName, x.ContactPhone, x.ContactEmail, x.Website,
        x.CANumber, x.CAOrg, x.CAEffDTimeUTCStart, x.CAEffDTimeUTCEnd,
        x.PackageCode, x.CreatedDate, x.CreateDTimeUTC, x.CreateBy,
        x.AccNo, x.AccHolder, x.BankName,
        x.BizType, x.BizFieldCode, x.BizSizeCode, x.DealerType, x.AreaCode,
        x.RegisterStatus, x.TCTStatus, x.FlagActive, x.Remark,
        x.LogLUDTimeUTC, x.LogLUBy,
        x.DepartmentCode, x.DepartmentName, x.QtyLicense, x.CTSPath, x.OrgIDSln
    };

    // =========================================================================
    // 1. WA_Mst_NNT_Get & ClientGate Search / GetAllActive / GetByMST
    // =========================================================================
    private IQueryable<MstNntEntity> ApplyNntFilter(MstNntSearchReq req)
    {
        var q = db.MstNnts.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(req.MST))
        {
            var exactMst = req.MST.Trim().ToLowerInvariant();
            q = q.Where(x => x.MST.ToLower() == exactMst);
        }
        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var exactOrg = req.OrgID.Trim().ToLowerInvariant();
            q = q.Where(x => x.OrgID.ToLower() == exactOrg);
        }
        var kw = !string.IsNullOrWhiteSpace(req.KeyWord) ? req.KeyWord : req.NNTFullName;
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var p = LikePat(kw);
            q = q.Where(x => EF.Functions.Like(x.NNTFullName.ToLower(), p, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.MSTParent))
        {
            var p = req.MSTParent.Trim().ToLowerInvariant();
            q = q.Where(x => x.MSTParent != null && x.MSTParent.ToLower() == p);
        }
        if (!string.IsNullOrWhiteSpace(req.DLCode))
        {
            var p = LikePat(req.DLCode);
            q = q.Where(x => x.DLCode != null && EF.Functions.Like(x.DLCode.ToLower(), p, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.ProvinceCode))
        {
            var p = req.ProvinceCode.Trim().ToLowerInvariant();
            q = q.Where(x => x.ProvinceCode != null && x.ProvinceCode.ToLower() == p);
        }
        if (!string.IsNullOrWhiteSpace(req.DealerType))
        {
            var p = req.DealerType.Trim().ToUpperInvariant();
            q = q.Where(x => x.DealerType != null && x.DealerType.ToUpper() == p);
        }
        if (!string.IsNullOrWhiteSpace(req.AreaCode))
        {
            var p = req.AreaCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.AreaCode != null && x.AreaCode.ToUpper() == p);
        }
        if (!string.IsNullOrWhiteSpace(req.RegisterStatus))
        {
            var st = req.RegisterStatus.Trim().ToUpperInvariant();
            q = q.Where(x => x.RegisterStatus != null && x.RegisterStatus.ToUpper() == st);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flags = req.FlagActive.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (flags.Count > 0)
                q = q.Where(x => x.FlagActive != null && flags.Contains(x.FlagActive));
        }
        return q;
    }

    [HttpPost("/api/mst-nnt/get"), HttpGet("/api/mst-nnt/get"), HttpPost("/MstNNT/WA_Mst_NNT_Get")]
    public async Task<IActionResult> Get([FromBody] MstNntSearchReq? body = null, [FromQuery] MstNntSearchReq? query = null)
    {
        var req = body ?? query ?? new MstNntSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyNntFilter(req);
        var myCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.MST).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstNNTController.cs::WA_Mst_NNT_Get — Mst_NNT",
            MyCount = myCount,
            Lst_Mst_NNT = rows.Select(ProjectNnt).ToList()
        });
    }

    [HttpGet("/Mst_NNT/Search"), HttpPost("/Mst_NNT/Search"), HttpGet("/api/mst-nnt/search"), HttpPost("/api/mst-nnt/search")]
    public async Task<IActionResult> Search([FromQuery] MstNntSearchReq? query = null, [FromBody] MstNntSearchReq? body = null)
    {
        var req = body ?? query ?? new MstNntSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 10 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyNntFilter(req);
        var itemCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.MST).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = pageSize == 0 ? 0 : (itemCount + pageSize - 1) / pageSize;

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Mst_NNTController.cs::Search — Mst_NNT",
            Data = new { PageIndex = pageIndex, PageSize = pageSize, ItemCount = itemCount, PageCount = pageCount, DataList = rows.Select(ProjectNnt).ToList() }
        });
    }

    [HttpGet("/Mst_NNT/GetAllActive"), HttpPost("/Mst_NNT/GetAllActive"), HttpGet("/api/mst-nnt/get-all-active")]
    public async Task<IActionResult> GetAllActive()
    {
        var rows = await db.MstNnts.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.MST)
            .ToListAsync();
        return Ok(new { Success = true, Lst_Mst_NNT = rows.Select(ProjectNnt).ToList() });
    }

    [HttpGet("/Mst_NNT/GetByMST"), HttpPost("/Mst_NNT/GetByMST"), HttpGet("/api/mst-nnt/get-by-mst")]
    public async Task<IActionResult> GetByMstQuery([FromQuery] string? mst, [FromQuery] string? orgID)
    {
        if (string.IsNullOrWhiteSpace(mst))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_Create_InvalidMST, Message = "Thiếu MST." });
        var key = mst.Trim().ToLowerInvariant();
        var q = db.MstNnts.AsNoTracking().Where(x => x.MST.ToLower() == key);
        if (!string.IsNullOrWhiteSpace(orgID))
        {
            var oKey = orgID.Trim().ToLowerInvariant();
            q = q.Where(x => x.OrgID.ToLower() == oKey);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_CheckDB_NNTNotFound, Message = $"Không tìm thấy MST: {mst}" });
        return Ok(new { Success = true, Data = new { Mst_NNT = ProjectNnt(entity) } });
    }

    [HttpGet("/api/mst-nnt/{mst}")]
    public async Task<IActionResult> GetByMst(string mst)
    {
        if (string.IsNullOrWhiteSpace(mst))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_Create_InvalidMST, Message = "Thiếu MST." });
        var key = mst.Trim().ToLowerInvariant();
        var entity = await db.MstNnts.AsNoTracking().FirstOrDefaultAsync(x => EF.Functions.Like(x.MST.ToLower(), key, "\\"));
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_CheckDB_NNTNotFound, Message = $"Không tìm thấy MST: {mst}" });
        return Ok(new { Success = true, Data = ProjectNnt(entity) });
    }

    // =========================================================================
    // CORE CREATE HELPER (port 1:1 Mst_NNT_CreateX_New20200310 — Master.1.cs:2039)
    // =========================================================================
    private async Task<(bool Ok, int Status, string? ErrorCode, string? Message, MstNntEntity? Entity)>
        CreateInternalAsync(MstNntSaveReq? req, string mode, bool requireParent = false, bool requireContactName = false, bool requireChildRegistryFields = false, bool dryRun = false)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MST))
            return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidMST, "Mã số thuế (MST) không được rỗng.", null);
        if (string.IsNullOrWhiteSpace(req.NNTFullName))
            return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidNNTFullName, "Tên doanh nghiệp (NNTFullName) không được rỗng.", null);
        if (requireChildRegistryFields)
        {
            if (string.IsNullOrWhiteSpace(req.NNTAddress))
                return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidNNTAddress, "Địa chỉ (NNTAddress) không được rỗng.", null);
            if (string.IsNullOrWhiteSpace(req.PresentBy))
                return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidPresentBy, "Người đại diện (PresentBy) không được rỗng.", null);
            if (string.IsNullOrWhiteSpace(req.NNTPosition))
                return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidNNTPosition, "Chức vụ (NNTPosition) không được rỗng.", null);
            if (string.IsNullOrWhiteSpace(req.ContactName))
                return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidContactName, "Tên người liên hệ (ContactName) không được rỗng.", null);
            if (string.IsNullOrWhiteSpace(req.ContactPhone))
                return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidContactPhone, "Điện thoại người liên hệ (ContactPhone) không được rỗng.", null);
        }
        if (requireContactName && string.IsNullOrWhiteSpace(req.ContactName))
            return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidContactName, "Tên người liên hệ (ContactName) không được rỗng.", null);
        if (string.IsNullOrWhiteSpace(req.ContactEmail))
            return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidContactEmail, "Email liên hệ (ContactEmail) không được rỗng.", null);

        var mst = req.MST.Trim();
        var mstLower = mst.ToLowerInvariant();
        if (await db.MstNnts.AnyAsync(x => EF.Functions.Like(x.MST.ToLower(), mstLower, "\\")))
            return (false, 400, LoyaltyErrors.Mst_NNT_CheckDB_NNTExist, $"MST {mst} đã tồn tại.", null);

        string? parentMst = string.IsNullOrWhiteSpace(req.MSTParent) ? (requireParent ? null : "ALL") : req.MSTParent.Trim();
        MstNntEntity? parentEntity = null;
        if (requireParent && string.IsNullOrWhiteSpace(parentMst))
            return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidMST, "Cần MSTParent hợp lệ khi đăng ký đơn vị con.", null);

        if (!string.IsNullOrWhiteSpace(parentMst))
        {
            var pLower = parentMst.ToLowerInvariant();
            parentEntity = await db.MstNnts.FirstOrDefaultAsync(x => EF.Functions.Like(x.MST.ToLower(), pLower, "\\"));
            if (parentEntity == null)
                return (false, 404, LoyaltyErrors.Mst_NNT_CheckDB_NNTNotFound, $"MST cha {parentMst} không tồn tại.", null);
            if (!string.Equals(parentEntity.FlagActive, "1", StringComparison.OrdinalIgnoreCase))
                return (false, 400, LoyaltyErrors.Mst_NNT_CheckDB_FlagActiveNotMatched, $"MST cha {parentMst} không ở trạng thái hoạt động (FlagActive != 1).", null);
        }
        else
        {
            // Guard Master.1.cs:2439-2459: chỉ cho phép tối đa 1 root level 1 khác 'ALL'
            var existingNonAllRoots = await db.MstNnts.AsNoTracking().CountAsync(x => x.MSTLevel == 1 && x.MST != "ALL" && x.MSTParent == null);
            if (existingNonAllRoots >= 1)
                return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidTotalNetworkID, "Đã tồn tại đơn vị gốc cấp 1 khác ALL (TotalQtyNetWork > 1).", null);
        }

        var now = NowUtc();
        var actor = Actor(req.Actor);
        var networkId = !string.IsNullOrWhiteSpace(req.NetworkID)
            ? req.NetworkID.Trim()
            : (parentEntity?.NetworkID ?? "3253935000");
        var orgId = !string.IsNullOrWhiteSpace(req.OrgID)
            ? req.OrgID.Trim()
            : (parentEntity?.OrgID ?? networkId);

        var parentBu = parentEntity?.MSTBUCode ?? parentEntity?.MST;
        var calcBuCode = string.IsNullOrWhiteSpace(parentBu) ? mst : $"{parentBu}.{mst}";
        var calcLevel = parentEntity == null ? 1 : parentEntity.MSTLevel + 1;

        var entity = new MstNntEntity
        {
            MST = mst,
            OrgID = orgId,
            NetworkID = networkId,
            NNTFullName = req.NNTFullName.Trim(),
            NNTShortName = req.NNTShortName?.Trim(),
            MSTParent = parentEntity?.MST,
            MSTBUCode = calcBuCode,
            MSTBUPattern = $"{calcBuCode}%",
            MSTLevel = calcLevel,
            ProvinceCode = req.ProvinceCode?.Trim(),
            DistrictCode = req.DistrictCode?.Trim(),
            DLCode = req.DLCode?.Trim(),
            NNTAddress = req.NNTAddress?.Trim(),
            NNTMobile = req.NNTMobile?.Trim(),
            NNTPhone = req.NNTPhone?.Trim(),
            NNTFax = req.NNTFax?.Trim(),
            PresentBy = req.PresentBy?.Trim(),
            BusinessRegNo = req.BusinessRegNo?.Trim(),
            NNTPosition = req.NNTPosition?.Trim(),
            PresentIDNo = req.PresentIDNo?.Trim(),
            PresentIDType = req.PresentIDType?.Trim(),
            GovTaxID = req.GovTaxID?.Trim(),
            ContactName = req.ContactName?.Trim(),
            ContactPhone = req.ContactPhone?.Trim(),
            ContactEmail = req.ContactEmail.Trim(),
            Website = req.Website?.Trim(),
            CANumber = req.CANumber?.Trim(),
            CAOrg = req.CAOrg?.Trim(),
            CAEffDTimeUTCStart = req.CAEffDTimeUTCStart?.Trim(),
            CAEffDTimeUTCEnd = req.CAEffDTimeUTCEnd?.Trim(),
            PackageCode = req.PackageCode?.Trim(),
            CreatedDate = string.IsNullOrWhiteSpace(req.CreatedDate) ? TodayStr() : req.CreatedDate.Trim(),
            CreateDTimeUTC = now,
            CreateBy = actor,
            AccNo = req.AccNo?.Trim(),
            AccHolder = req.AccHolder?.Trim(),
            BankName = req.BankName?.Trim(),
            BizType = req.BizType?.Trim(),
            BizFieldCode = req.BizFieldCode?.Trim(),
            BizSizeCode = req.BizSizeCode?.Trim(),
            DealerType = req.DealerType?.Trim(),
            AreaCode = req.AreaCode?.Trim(),
            RegisterStatus = LoyaltyConst.RegisterStatus.Pending, // Master.1.cs:2411
            TCTStatus = "1",                                      // Master.1.cs:2413
            FlagActive = "1",                                     // Master.1.cs:2412
            Remark = req.Remark?.Trim() ?? $"Created via {mode}",
            LogLUDTimeUTC = now,
            LogLUBy = actor,
            DepartmentCode = req.DepartmentCode?.Trim(),
            DepartmentName = req.DepartmentName?.Trim(),
            QtyLicense = req.QtyLicense,
            CTSPath = req.CTSPath?.Trim(),
            OrgIDSln = req.OrgIDSln?.Trim()
        };

        if (dryRun) return (true, 200, null, null, entity);

        db.MstNnts.Add(entity);
        await db.SaveChangesAsync();
        await RecomputeBuHierarchyAsync();
        var reloaded = await db.MstNnts.AsNoTracking().FirstAsync(x => x.MST == entity.MST);
        return (true, 200, null, null, reloaded);
    }

    // =========================================================================
    // 2. WA_Mst_NNT_Create (MstNNTController.cs:92 → WAS_Mst_NNT_Create_New20200310)
    // =========================================================================
    [HttpPost("/api/mst-nnt/create"), HttpPost("/MstNNT/WA_Mst_NNT_Create")]
    public async Task<IActionResult> Create([FromBody] MstNntSaveReq? req)
    {
        var r = await CreateInternalAsync(req, "WA_Mst_NNT_Create");
        return r.Ok ? Ok(new { Success = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 3. WA_Mst_NNT_Registry (MstNNTController.cs:165 → WAS_RptSv_Mst_NNT_Register)
    // =========================================================================
    [HttpPost("/api/mst-nnt/registry"), HttpPost("/MstNNT/WA_Mst_NNT_Registry")]
    public async Task<IActionResult> Registry([FromBody] MstNntSaveReq? req)
    {
        var r = await CreateInternalAsync(req, "WA_Mst_NNT_Registry", requireContactName: true);
        return r.Ok ? Ok(new { Success = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 4. WA_RptSv_Mst_NNT_Add (MstNNTController.cs:238 → WAS_RptSv_Mst_NNT_Add_New20200208)
    // =========================================================================
    [HttpPost("/api/mst-nnt/rptsv-add"), HttpPost("/MstNNT/WA_RptSv_Mst_NNT_Add")]
    public async Task<IActionResult> RptSvAdd([FromBody] MstNntSaveReq? req)
    {
        var r = await CreateInternalAsync(req, "WA_RptSv_Mst_NNT_Add", requireContactName: true);
        return r.Ok ? Ok(new { Success = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 5. WA_RptSv_Mst_NNT_Calc (MstNNTController.cs:311 — tính thử / kiểm tra trước khi đăng ký, không ghi DB)
    // =========================================================================
    [HttpPost("/api/mst-nnt/rptsv-calc"), HttpPost("/MstNNT/WA_RptSv_Mst_NNT_Calc")]
    public async Task<IActionResult> RptSvCalc([FromBody] MstNntSaveReq? req)
    {
        var r = await CreateInternalAsync(req, "WA_RptSv_Mst_NNT_Calc", requireContactName: true, dryRun: true);
        return r.Ok ? Ok(new { Success = true, DryRun = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 6. WA_RptSv_Mst_NNT_CalcByUserExist (MstNNTController.cs:385)
    // =========================================================================
    [HttpPost("/api/mst-nnt/rptsv-calc-by-user"), HttpPost("/MstNNT/WA_RptSv_Mst_NNT_CalcByUserExist")]
    public async Task<IActionResult> RptSvCalcByUserExist([FromBody] MstNntSaveReq? req)
    {
        var r = await CreateInternalAsync(req, "WA_RptSv_Mst_NNT_CalcByUserExist", dryRun: true);
        return r.Ok ? Ok(new { Success = true, DryRun = true, UserExistFlow = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 7. WA_RptSv_Mst_NNT_AddByUserExist (MstNNTController.cs:458 → WAS_RptSv_Mst_NNT_AddByUserExist_New20200207)
    // =========================================================================
    [HttpPost("/api/mst-nnt/rptsv-add-by-user"), HttpPost("/MstNNT/WA_RptSv_Mst_NNT_AddByUserExist")]
    public async Task<IActionResult> RptSvAddByUserExist([FromBody] MstNntSaveReq? req)
    {
        var r = await CreateInternalAsync(req, "WA_RptSv_Mst_NNT_AddByUserExist");
        return r.Ok ? Ok(new { Success = true, UserExistFlow = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 8. WA_OS_MstSvCenter_RptSv_Mst_NNT_AddByUserExist (MstNNTController.cs:531)
    // =========================================================================
    [HttpPost("/api/mst-nnt/os-add-by-user"), HttpPost("/MstNNT/WA_OS_MstSvCenter_RptSv_Mst_NNT_AddByUserExist")]
    public async Task<IActionResult> OsMstSvCenterAddByUserExist([FromBody] MstNntSaveReq? req)
    {
        var r = await CreateInternalAsync(req, "WA_OS_MstSvCenter_RptSv_Mst_NNT_AddByUserExist");
        return r.Ok ? Ok(new { Success = true, OutsideCenter = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // CORE UPDATE HELPER (port 1:1 Mst_NNT_UpdateX_New20190822 — Master.cs:26888)
    // =========================================================================
    private async Task<(bool Ok, int Status, string? ErrorCode, string? Message, MstNntEntity? Entity)>
        UpdateInternalAsync(MstNntSaveReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MST))
            return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidMST, "Thiếu MST cần cập nhật.", null);

        var key = req.MST.Trim().ToLowerInvariant();
        var entity = await db.MstNnts.FirstOrDefaultAsync(x => EF.Functions.Like(x.MST.ToLower(), key, "\\"));
        if (entity == null)
            return (false, 404, LoyaltyErrors.Mst_NNT_CheckDB_NNTNotFound, $"Không tìm thấy MST: {req.MST}", null);

        // Guard Master.cs:27071-27188: nếu gửi giá trị rỗng cho trường bắt buộc khi có mặt → báo đúng mã lỗi nguồn
        if (req.NNTFullName != null && string.IsNullOrWhiteSpace(req.NNTFullName))
            return (false, 400, LoyaltyErrors.Mst_NNT_Update_InvalidNNTFullName, "NNTFullName không được để trống.", null);
        if (req.NNTAddress != null && string.IsNullOrWhiteSpace(req.NNTAddress))
            return (false, 400, LoyaltyErrors.Mst_NNT_Update_InvalidNNTAddress, "NNTAddress không được để trống.", null);
        if (req.PresentBy != null && string.IsNullOrWhiteSpace(req.PresentBy))
            return (false, 400, LoyaltyErrors.Mst_NNT_Update_InvalidPresentBy, "PresentBy không được để trống.", null);
        if (req.NNTPosition != null && string.IsNullOrWhiteSpace(req.NNTPosition))
            return (false, 400, LoyaltyErrors.Mst_NNT_Update_InvalidNNTPosition, "NNTPosition không được để trống.", null);
        if (req.ContactName != null && string.IsNullOrWhiteSpace(req.ContactName))
            return (false, 400, LoyaltyErrors.Mst_NNT_Update_InvalidContactName, "ContactName không được để trống.", null);
        if (req.ContactPhone != null && string.IsNullOrWhiteSpace(req.ContactPhone))
            return (false, 400, LoyaltyErrors.Mst_NNT_Update_InvalidContactPhone, "ContactPhone không được để trống.", null);
        if (req.ContactEmail != null && string.IsNullOrWhiteSpace(req.ContactEmail))
            return (false, 400, LoyaltyErrors.Mst_NNT_Update_InvalidContactEmail, "ContactEmail không được để trống.", null);

        bool parentChanged = false;
        if (req.MSTParent != null && !string.Equals(req.MSTParent.Trim(), entity.MSTParent ?? "", StringComparison.OrdinalIgnoreCase))
        {
            var newParent = req.MSTParent.Trim();
            if (!string.IsNullOrEmpty(newParent))
            {
                if (string.Equals(newParent, entity.MST, StringComparison.OrdinalIgnoreCase))
                    return (false, 400, LoyaltyErrors.Mst_NNT_Create_InvalidMST, "MSTParent không được trỏ vào chính nó.", null);
                var pLower = newParent.ToLowerInvariant();
                var p = await db.MstNnts.FirstOrDefaultAsync(x => EF.Functions.Like(x.MST.ToLower(), pLower, "\\"));
                if (p == null)
                    return (false, 404, LoyaltyErrors.Mst_NNT_CheckDB_NNTNotFound, $"MST cha {newParent} không tồn tại.", null);
                entity.MSTParent = p.MST;
            }
            else
            {
                entity.MSTParent = null;
            }
            parentChanged = true;
        }

        if (req.NNTFullName != null) entity.NNTFullName = req.NNTFullName.Trim();
        if (req.NNTShortName != null) entity.NNTShortName = req.NNTShortName.Trim();
        if (req.ProvinceCode != null) entity.ProvinceCode = req.ProvinceCode.Trim();
        if (req.DistrictCode != null) entity.DistrictCode = req.DistrictCode.Trim();
        if (req.DLCode != null) entity.DLCode = req.DLCode.Trim();
        if (req.NNTAddress != null) entity.NNTAddress = req.NNTAddress.Trim();
        if (req.NNTMobile != null) entity.NNTMobile = req.NNTMobile.Trim();
        if (req.NNTPhone != null) entity.NNTPhone = req.NNTPhone.Trim();
        if (req.NNTFax != null) entity.NNTFax = req.NNTFax.Trim();
        if (req.PresentBy != null) entity.PresentBy = req.PresentBy.Trim();
        if (req.BusinessRegNo != null) entity.BusinessRegNo = req.BusinessRegNo.Trim();
        if (req.NNTPosition != null) entity.NNTPosition = req.NNTPosition.Trim();
        if (req.PresentIDNo != null) entity.PresentIDNo = req.PresentIDNo.Trim();
        if (req.PresentIDType != null) entity.PresentIDType = req.PresentIDType.Trim();
        if (req.GovTaxID != null) entity.GovTaxID = req.GovTaxID.Trim();
        if (req.ContactName != null) entity.ContactName = req.ContactName.Trim();
        if (req.ContactPhone != null) entity.ContactPhone = req.ContactPhone.Trim();
        if (req.ContactEmail != null) entity.ContactEmail = req.ContactEmail.Trim();
        if (req.Website != null) entity.Website = req.Website.Trim();
        if (req.CANumber != null) entity.CANumber = req.CANumber.Trim();
        if (req.CAOrg != null) entity.CAOrg = req.CAOrg.Trim();
        if (req.CAEffDTimeUTCStart != null) entity.CAEffDTimeUTCStart = req.CAEffDTimeUTCStart.Trim();
        if (req.CAEffDTimeUTCEnd != null) entity.CAEffDTimeUTCEnd = req.CAEffDTimeUTCEnd.Trim();
        if (req.PackageCode != null) entity.PackageCode = req.PackageCode.Trim();
        if (req.AccNo != null) entity.AccNo = req.AccNo.Trim();
        if (req.AccHolder != null) entity.AccHolder = req.AccHolder.Trim();
        if (req.BankName != null) entity.BankName = req.BankName.Trim();
        if (req.BizType != null) entity.BizType = req.BizType.Trim();
        if (req.BizFieldCode != null) entity.BizFieldCode = req.BizFieldCode.Trim();
        if (req.BizSizeCode != null) entity.BizSizeCode = req.BizSizeCode.Trim();
        if (req.DealerType != null) entity.DealerType = req.DealerType.Trim();
        if (req.AreaCode != null) entity.AreaCode = req.AreaCode.Trim();
        if (req.FlagActive != null) entity.FlagActive = req.FlagActive.Trim();
        if (req.TCTStatus != null) entity.TCTStatus = req.TCTStatus.Trim();
        if (req.Remark != null) entity.Remark = req.Remark.Trim();
        if (req.DepartmentCode != null) entity.DepartmentCode = req.DepartmentCode.Trim();
        if (req.DepartmentName != null) entity.DepartmentName = req.DepartmentName.Trim();
        if (req.QtyLicense.HasValue) entity.QtyLicense = req.QtyLicense.Value;
        if (req.CTSPath != null) entity.CTSPath = req.CTSPath.Trim();
        if (req.OrgIDSln != null) entity.OrgIDSln = req.OrgIDSln.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req.Actor);
        await db.SaveChangesAsync();

        if (parentChanged) await RecomputeBuHierarchyAsync();
        var reloaded = await db.MstNnts.AsNoTracking().FirstAsync(x => x.MST == entity.MST);
        return (true, 200, null, null, reloaded);
    }

    // =========================================================================
    // 9. WA_Mst_NNT_Update (MstNNTController.cs:604 → WAS_Mst_NNT_Update_New20190822)
    // =========================================================================
    [HttpPost("/api/mst-nnt/update"), HttpPut("/api/mst-nnt/update"), HttpPost("/MstNNT/WA_Mst_NNT_Update")]
    public async Task<IActionResult> Update([FromBody] MstNntSaveReq? req)
    {
        var r = await UpdateInternalAsync(req);
        return r.Ok ? Ok(new { Success = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 10. WA_RptSv_Mst_NNT_Update (MstNNTController.cs:676 → WAS_RptSv_Mst_NNT_Update_New20200208)
    // =========================================================================
    [HttpPost("/api/mst-nnt/rptsv-update"), HttpPost("/MstNNT/WA_RptSv_Mst_NNT_Update")]
    public async Task<IActionResult> RptSvUpdate([FromBody] MstNntSaveReq? req)
    {
        var r = await UpdateInternalAsync(req);
        return r.Ok ? Ok(new { Success = true, RptSv = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 11 & 15. WA_Mst_NNT_UpdateRegisterStatus & WA_RptSv_Mst_NNT_UpdateRegisterStatus (Master.cs:23393)
    // =========================================================================
    private async Task<IActionResult> UpdateRegisterStatusCoreAsync(MstNntStatusReq? req, bool rptSv)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MST))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_Create_InvalidMST, Message = "Thiếu MST." });

        var status = (req.RegisterStatus ?? "").Trim().ToUpperInvariant();
        if (!LoyaltyConst.RegisterStatus.Valid.Contains(status))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_CheckDB_RegisterStatusNotMatched, Message = $"RegisterStatus không hợp lệ ({req.RegisterStatus}). Cho phép: {string.Join(", ", LoyaltyConst.RegisterStatus.Valid)}." });

        var key = req.MST.Trim().ToLowerInvariant();
        var entity = await db.MstNnts.FirstOrDefaultAsync(x => EF.Functions.Like(x.MST.ToLower(), key, "\\"));
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_CheckDB_NNTNotFound, Message = $"Không tìm thấy MST: {req.MST}" });

        entity.RegisterStatus = status;
        if (req.Remark != null) entity.Remark = req.Remark.Trim();
        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req.Actor);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, RptSv = rptSv, Data = ProjectNnt(entity) });
    }

    [HttpPost("/api/mst-nnt/update-register-status"), HttpPost("/MstNNT/WA_Mst_NNT_UpdateRegisterStatus")]
    public Task<IActionResult> UpdateRegisterStatus([FromBody] MstNntStatusReq? req) => UpdateRegisterStatusCoreAsync(req, false);

    [HttpPost("/api/mst-nnt/rptsv-update-register-status"), HttpPost("/MstNNT/WA_RptSv_Mst_NNT_UpdateRegisterStatus")]
    public Task<IActionResult> RptSvUpdateRegisterStatus([FromBody] MstNntStatusReq? req) => UpdateRegisterStatusCoreAsync(req, true);

    // =========================================================================
    // 12. WA_Mst_NNT_Delete (MstNNTController.cs:820 → Master.cs:23469)
    // =========================================================================
    [HttpPost("/api/mst-nnt/delete"), HttpDelete("/api/mst-nnt/{mst}"), HttpPost("/MstNNT/WA_Mst_NNT_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstNntDeleteReq? body = null, [FromRoute] string? mst = null)
    {
        var code = mst ?? body?.MST;
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_Create_InvalidMST, Message = "Thiếu MST." });
        if (string.Equals(code.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_Create_InvalidMST, Message = "Không được xóa đơn vị gốc ALL." });

        var key = code.Trim().ToLowerInvariant();
        var entity = await db.MstNnts.FirstOrDefaultAsync(x => EF.Functions.Like(x.MST.ToLower(), key, "\\"));
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_CheckDB_NNTNotFound, Message = $"Không tìm thấy MST: {code}" });

        if (await db.MstNnts.AnyAsync(x => x.MSTParent != null && EF.Functions.Like(x.MSTParent.ToLower(), key, "\\")))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_CheckDB_StatusNotMatched, Message = $"Không thể xóa MST {entity.MST} vì đang có đơn vị trực thuộc." });

        db.MstNnts.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, DeletedMST = entity.MST });
    }

    // =========================================================================
    // 13. WA_RptSv_Mst_NNT_Delete (MstNNTController.cs:892 → Master.cs:23527)
    //     GUARD nguồn: chỉ cho xóa khi RegisterStatus == 'PENDING', ngược lại ném Mst_NNT_CheckDB_RegisterStatusNotMatched!
    // =========================================================================
    [HttpPost("/api/mst-nnt/rptsv-delete"), HttpPost("/MstNNT/WA_RptSv_Mst_NNT_Delete")]
    public async Task<IActionResult> RptSvDelete([FromBody] MstNntDeleteReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MST))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_Create_InvalidMST, Message = "Thiếu MST." });

        var key = req.MST.Trim().ToLowerInvariant();
        var entity = await db.MstNnts.FirstOrDefaultAsync(x => EF.Functions.Like(x.MST.ToLower(), key, "\\"));
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_CheckDB_NNTNotFound, Message = $"Không tìm thấy MST: {req.MST}" });

        if (!string.Equals(entity.RegisterStatus, LoyaltyConst.RegisterStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_NNT_CheckDB_RegisterStatusNotMatched,
                Message = $"RptSv_Delete chỉ cho xóa khi RegisterStatus=PENDING (hiện tại: {entity.RegisterStatus})."
            });

        if (await db.MstNnts.AnyAsync(x => x.MSTParent != null && EF.Functions.Like(x.MSTParent.ToLower(), key, "\\")))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_CheckDB_StatusNotMatched, Message = $"MST {entity.MST} đang có đơn vị con." });

        db.MstNnts.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, RptSv = true, DeletedMST = entity.MST });
    }

    // =========================================================================
    // 14. WA_Mst_NNT_MSTChild_Registry (MstNNTController.cs:964 → Master.cs:24136)
    // =========================================================================
    [HttpPost("/api/mst-nnt/child-registry"), HttpPost("/MstNNT/WA_Mst_NNT_MSTChild_Registry")]
    public async Task<IActionResult> ChildRegistry([FromBody] MstNntSaveReq? req)
    {
        var r = await CreateInternalAsync(req, "WA_Mst_NNT_MSTChild_Registry", requireParent: true, requireContactName: true, requireChildRegistryFields: true);
        return r.Ok ? Ok(new { Success = true, ChildRegistry = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 16. WA_Mst_NNT_CreateForNetwork (MstNNTController.cs:1109 → WAS_Mst_NNT_CreateForNetwork_New20200417)
    // =========================================================================
    [HttpPost("/api/mst-nnt/create-for-network"), HttpPost("/MstNNT/WA_Mst_NNT_CreateForNetwork")]
    public async Task<IActionResult> CreateForNetwork([FromBody] MstNntSaveReq? req)
    {
        var r = await CreateInternalAsync(req, "WA_Mst_NNT_CreateForNetwork");
        return r.Ok ? Ok(new { Success = true, NetworkInit = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 17. WA_RptSv_Mst_NNT_CreateForNetwork (MstNNTController.cs:1182)
    // =========================================================================
    [HttpPost("/api/mst-nnt/rptsv-create-for-network"), HttpPost("/MstNNT/WA_RptSv_Mst_NNT_CreateForNetwork")]
    public async Task<IActionResult> RptSvCreateForNetwork([FromBody] MstNntSaveReq? req)
    {
        var r = await CreateInternalAsync(req, "WA_RptSv_Mst_NNT_CreateForNetwork");
        return r.Ok ? Ok(new { Success = true, RptSv = true, NetworkInit = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }

    // =========================================================================
    // 18. WA_Mst_NNT_CreateForNetworkCP (MstNNTController.cs:1254 → Master.1.cs:3699)
    // =========================================================================
    [HttpPost("/api/mst-nnt/create-for-network-cp"), HttpPost("/MstNNT/WA_Mst_NNT_CreateForNetworkCP")]
    public async Task<IActionResult> CreateForNetworkCP([FromBody] MstNntSaveReq? req)
    {
        if (req != null && string.IsNullOrWhiteSpace(req.DealerType)) req.DealerType = "DEALER";
        var r = await CreateInternalAsync(req, "WA_Mst_NNT_CreateForNetworkCP");
        return r.Ok ? Ok(new { Success = true, NetworkCP = true, Data = ProjectNnt(r.Entity!) }) : StatusCode(r.Status, new { Success = false, ErrorCode = r.ErrorCode, Message = r.Message });
    }
}

public class MstNntSearchReq
{
    public string? MST { get; set; }
    public string? OrgID { get; set; }
    public string? KeyWord { get; set; }
    public string? NNTFullName { get; set; }
    public string? MSTParent { get; set; }
    public string? DLCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DealerType { get; set; }
    public string? AreaCode { get; set; }
    public string? RegisterStatus { get; set; }
    public string? FlagActive { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstNntSaveReq
{
    public string? MST { get; set; }
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? NNTFullName { get; set; }
    public string? NNTShortName { get; set; }
    public string? MSTParent { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? DLCode { get; set; }
    public string? NNTAddress { get; set; }
    public string? NNTMobile { get; set; }
    public string? NNTPhone { get; set; }
    public string? NNTFax { get; set; }
    public string? PresentBy { get; set; }
    public string? BusinessRegNo { get; set; }
    public string? NNTPosition { get; set; }
    public string? PresentIDNo { get; set; }
    public string? PresentIDType { get; set; }
    public string? GovTaxID { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Website { get; set; }
    public string? CANumber { get; set; }
    public string? CAOrg { get; set; }
    public string? CAEffDTimeUTCStart { get; set; }
    public string? CAEffDTimeUTCEnd { get; set; }
    public string? PackageCode { get; set; }
    public string? CreatedDate { get; set; }
    public string? AccNo { get; set; }
    public string? AccHolder { get; set; }
    public string? BankName { get; set; }
    public string? BizType { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? DealerType { get; set; }
    public string? AreaCode { get; set; }
    public string? FlagActive { get; set; }
    public string? TCTStatus { get; set; }
    public string? Remark { get; set; }
    public string? DepartmentCode { get; set; }
    public string? DepartmentName { get; set; }
    public int? QtyLicense { get; set; }
    public string? CTSPath { get; set; }
    public string? OrgIDSln { get; set; }
    public string? Actor { get; set; }
}

public class MstNntStatusReq
{
    public string MST { get; set; } = "";
    public string RegisterStatus { get; set; } = "";
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class MstNntDeleteReq
{
    public string MST { get; set; } = "";
}
