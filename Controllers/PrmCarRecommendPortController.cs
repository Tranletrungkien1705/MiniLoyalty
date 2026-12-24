using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Prm_CarRecommendController.cs, Promotion.cs &amp; Promotion.Calc.cs — Prm_CarRecommend
/// (Search, Get, GetByPRMCRCodeSys, Save, Approve, Finish, Delete, Cancel, CalcPrm).
/// </summary>
[Authorize]
public class PrmCarRecommendController(AppDbContext db) : ControllerBase
{

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private static string Today() => DateTime.UtcNow.ToString("yyyy-MM-dd");
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }

    private static string ComputeFlagShow(PrmCarRecommendEntity x, string today) =>
        x.PRMCRStatus == LoyaltyConst.PrmStatus.Finish &&
        string.Compare(x.EffDateStart, today, StringComparison.Ordinal) <= 0 &&
        string.Compare(today, x.EffDateEnd, StringComparison.Ordinal) <= 0
            ? "1" : "0";

    private static object ProjectMaster(PrmCarRecommendEntity x, string today) => new
    {
        x.PRMCRCodeSys,
        x.NetworkID,
        x.OrgID,
        x.DLCPCode,
        x.PRMCRCode,
        x.PRMCRName,
        x.EffDateStart,
        EffDateEnd = x.EffDateEnd == LoyaltyConst.DateTimeSpecial.DateMax ? "" : x.EffDateEnd,
        EffDateEndRaw = x.EffDateEnd,
        x.FlagAllModel,
        x.PointValAllModel,
        FlagShow = ComputeFlagShow(x, today),
        x.CreateDTimeUTC,
        x.CreateBy,
        x.LUDTimeUTC,
        x.LUBy,
        x.ApprDTimeUTC,
        x.ApprBy,
        x.FinishDTimeUTC,
        x.FinishBy,
        x.CancelDTimeUTC,
        x.CancelBy,
        x.PRMCRStatus,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private IQueryable<PrmCarRecommendEntity> ApplyFilter(PrmCarRecommendSearchReq req, string today)
    {
        var q = db.PrmCarRecommends.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(req.PRMCRCodeSys))
            q = q.Where(x => x.PRMCRCodeSys == req.PRMCRCodeSys.Trim());
        if (!string.IsNullOrWhiteSpace(req.PRMCRCode))
            q = q.Where(x => x.PRMCRCode == req.PRMCRCode.Trim());
        if (!string.IsNullOrWhiteSpace(req.DLCPCode))
            q = q.Where(x => x.DLCPCode == req.DLCPCode.Trim());
        if (!string.IsNullOrWhiteSpace(req.PRMCRStatus))
            q = q.Where(x => x.PRMCRStatus == req.PRMCRStatus.Trim());
        if (!string.IsNullOrWhiteSpace(req.EffDateStart))
            q = q.Where(x => x.EffDateStart == req.EffDateStart.Trim());

        var kw = string.IsNullOrWhiteSpace(req.PRMCRName) ? req.KeyWord : req.PRMCRName;
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var pat = LikePat(kw);
            var patRaw = $"%{kw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                (x.PRMCRName != null && (EF.Functions.Like(x.PRMCRName.ToLower(), pat, "\\") || EF.Functions.Like(x.PRMCRName, patRaw, "\\"))) ||
                EF.Functions.Like(x.PRMCRCode.ToLower(), pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeUTCFrom))
        {
            var from = req.CreateDTimeUTCFrom.Trim().Length == 10 ? req.CreateDTimeUTCFrom.Trim() + " 00:00:00" : req.CreateDTimeUTCFrom.Trim();
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, from) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeUTCTo))
        {
            var to = req.CreateDTimeUTCTo.Trim().Length == 10 ? req.CreateDTimeUTCTo.Trim() + " 23:59:59" : req.CreateDTimeUTCTo.Trim();
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, to) <= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagShow))
        {
            var fs = req.FlagShow.Trim();
            if (fs == "1")
                q = q.Where(x => x.PRMCRStatus == LoyaltyConst.PrmStatus.Finish && string.Compare(x.EffDateStart, today) <= 0 && string.Compare(today, x.EffDateEnd) <= 0);
            else if (fs == "0")
                q = q.Where(x => x.PRMCRStatus != LoyaltyConst.PrmStatus.Finish || string.Compare(x.EffDateStart, today) > 0 || string.Compare(today, x.EffDateEnd) > 0);
        }
        return q;
    }

    // =========================================================================
    // 1. Search / Get / GetByPRMCRCodeSys
    // =========================================================================
    [HttpPost("/api/prm-car-recommend/get"), HttpGet("/api/prm-car-recommend/get"),
     HttpPost("/PrmCarRecommend/WA_Prm_CarRecommend_Get")]
    public async Task<IActionResult> Get([FromBody] PrmCarRecommendSearchReq? body = null, [FromQuery] PrmCarRecommendSearchReq? query = null)
    {
        var req = body ?? query ?? new PrmCarRecommendSearchReq();
        var today = Today();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyFilter(req, today);
        var myCount = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreateDTimeUTC).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var codes = rows.Select(r => r.PRMCRCodeSys).ToList();
        var dtls = await db.PrmCarRecommendDtls.AsNoTracking().Where(d => codes.Contains(d.PRMCRCodeSys)).OrderBy(d => d.Idx).ToListAsync();
        var specs = await db.PrmCarRecommendSpecs.AsNoTracking().Where(s => codes.Contains(s.PRMCRCodeSys)).OrderBy(s => s.Idx).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Prm_CarRecommendController.cs::WA_Prm_CarRecommend_Get — Prm_CarRecommend",
            MySummaryTable = new { MyCount = myCount },
            Lst_Prm_CarRecommend = rows.Select(x => ProjectMaster(x, today)).ToList(),
            Lst_Prm_CarRecommendDtl = dtls,
            Lst_Prm_CarRecommendSpec = specs
        });
    }

    [HttpGet("/api/prm-car-recommend/search"), HttpPost("/api/prm-car-recommend/search"),
     HttpGet("/Prm_CarRecommend/Search"), HttpPost("/Prm_CarRecommend/Search")]
    public async Task<IActionResult> Search([FromQuery] PrmCarRecommendSearchReq? query = null, [FromBody] PrmCarRecommendSearchReq? body = null)
    {
        var req = body ?? query ?? new PrmCarRecommendSearchReq();
        var today = Today();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 10 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyFilter(req, today);
        var itemCount = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreateDTimeUTC).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = itemCount == 0 ? 0 : (int)Math.Ceiling((double)itemCount / pageSize);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Prm_CarRecommendController.cs::Search — Prm_CarRecommend",
            Data = new
            {
                PageIndex = pageIndex,
                PageSize = pageSize,
                ItemCount = itemCount,
                PageCount = pageCount,
                DataList = rows.Select(x => ProjectMaster(x, today)).ToList()
            }
        });
    }

    [HttpGet("/api/prm-car-recommend/by-code"),
     HttpGet("/Prm_CarRecommend/GetByPRMCRCodeSys"), HttpPost("/Prm_CarRecommend/GetByPRMCRCodeSys")]
    public async Task<IActionResult> GetByPRMCRCodeSys([FromQuery] string? PRMCRCodeSys = null)
    {
        var code = (PRMCRCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PRMCRCodeSys", Message = "Thiếu PRMCRCodeSys." });

        var entity = await db.PrmCarRecommends.AsNoTracking().FirstOrDefaultAsync(x => x.PRMCRCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_CheckDB_CarNewNotFound, Message = $"Không tìm thấy chương trình: {code}" });

        var dtls = await db.PrmCarRecommendDtls.AsNoTracking().Where(d => d.PRMCRCodeSys == code).OrderBy(d => d.Idx).ToListAsync();
        var specs = await db.PrmCarRecommendSpecs.AsNoTracking().Where(s => s.PRMCRCodeSys == code).OrderBy(s => s.Idx).ToListAsync();

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Prm_CarRecommend = ProjectMaster(entity, Today()),
                Lst_Prm_CarRecommendDtl = dtls,
                Lst_Prm_CarRecommendSpec = specs
            }
        });
    }

    // =========================================================================
    // 2. Save / Delete (Promotion.cs:3553)
    // =========================================================================
    [HttpPost("/api/prm-car-recommend/save"), HttpPost("/PrmCarRecommend/WA_Prm_CarRecommend_Save"),
     HttpPost("/Prm_CarRecommend/Save"), HttpPost("/api/prm-car-recommend/delete"), HttpPost("/Prm_CarRecommend/Delete")]
    public async Task<IActionResult> Save([FromBody] PrmCarRecommendSaveReq? req)
    {
        var hdr = req?.Prm_CarRecommend;
        if (hdr == null)
            return BadRequest(new { Success = false, ErrorCode = "invalid_PRMCRCodeSys", Message = "Thiếu dữ liệu Prm_CarRecommend." });

        var now = NowUtc();
        var today = Today();
        var actor = Actor(req?.WAUserCode);
        var codeSys = string.IsNullOrWhiteSpace(hdr.PRMCRCodeSys)
            ? $"PRMCR.{DateTime.UtcNow:yyyyMMdd}.{Random.Shared.Next(1000, 9999)}"
            : hdr.PRMCRCodeSys.Trim();

        var existing = await db.PrmCarRecommends.FirstOrDefaultAsync(x => x.PRMCRCodeSys == codeSys);

        if (req?.FlagIsDelete == "1" || Request?.Path.Value?.EndsWith("/delete", StringComparison.OrdinalIgnoreCase) == true)
        {
            if (existing == null) return Ok(new { Success = true, DeletedPRMCRCodeSys = codeSys });
            if (!string.Equals(existing.PRMCRStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_Save_InvalidPRMCNStatus, Message = "Chỉ được xóa chương trình ở trạng thái PENDING." });

            db.PrmCarRecommendSpecs.RemoveRange(await db.PrmCarRecommendSpecs.Where(s => s.PRMCRCodeSys == codeSys).ToListAsync());
            db.PrmCarRecommendDtls.RemoveRange(await db.PrmCarRecommendDtls.Where(d => d.PRMCRCodeSys == codeSys).ToListAsync());
            db.PrmCarRecommends.Remove(existing);
            await db.SaveChangesAsync();
            return Ok(new { Success = true, DeletedPRMCRCodeSys = codeSys });
        }

        if (existing != null && !string.Equals(existing.PRMCRStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_Save_InvalidPRMCNStatus, Message = $"Trạng thái {existing.PRMCRStatus} không cho phép sửa (yêu cầu PENDING)." });

        var dlcp = (hdr.DLCPCode ?? "").Trim();
        var effStart = string.IsNullOrWhiteSpace(hdr.EffDateStart) ? today : hdr.EffDateStart.Trim();
        var effEnd = string.IsNullOrWhiteSpace(hdr.EffDateEnd) ? LoyaltyConst.DateTimeSpecial.DateMax : hdr.EffDateEnd.Trim();

        var prevActive = await db.PrmCarRecommends.AsNoTracking()
            .Where(t => t.PRMCRCodeSys != codeSys && t.DLCPCode == dlcp && t.PRMCRStatus == LoyaltyConst.PrmStatus.Finish &&
                        string.Compare(t.EffDateStart, today) <= 0 && string.Compare(today, t.EffDateEnd) <= 0)
            .OrderBy(t => t.EffDateStart)
            .FirstOrDefaultAsync();
        if (prevActive != null)
        {
            if (string.Compare(effStart, today, StringComparison.Ordinal) < 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_Save_InvalidEffDateStartBeforeEffSysDate, Message = $"EffDateStart ({effStart}) không được nhỏ hơn ngày hệ thống ({today})." });
            if (string.Compare(effStart, prevActive.EffDateStart, StringComparison.Ordinal) <= 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_Save_InvalidEffDateStartBeforeEffDateStartPrevious, Message = $"EffDateStart phải lớn hơn ngày hiệu lực của CT đang chạy ({prevActive.EffDateStart})." });
        }

        if (hdr.FlagAllModel == "1" && (hdr.PointValAllModel ?? 0) <= 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_Save_Input_InvalidValue, Message = "PointValAllModel phải > 0 khi áp dụng toàn bộ Model." });

        var dtlList = req?.Lst_Prm_CarRecommendDtl ?? [];
        foreach (var d in dtlList)
        {
            if (d.PointVal <= 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_Save_Input_InvalidValue, Message = "PointVal phải > 0." });
        }

        var netId = string.IsNullOrWhiteSpace(hdr.NetworkID) ? "3253935000" : hdr.NetworkID.Trim();
        var orgId = string.IsNullOrWhiteSpace(hdr.OrgID) ? "3253935001" : hdr.OrgID.Trim();

        db.PrmCarRecommendSpecs.RemoveRange(await db.PrmCarRecommendSpecs.Where(s => s.PRMCRCodeSys == codeSys).ToListAsync());
        db.PrmCarRecommendDtls.RemoveRange(await db.PrmCarRecommendDtls.Where(d => d.PRMCRCodeSys == codeSys).ToListAsync());
        if (existing != null) db.PrmCarRecommends.Remove(existing);

        var master = new PrmCarRecommendEntity
        {
            PRMCRCodeSys = codeSys,
            NetworkID = netId,
            OrgID = orgId,
            DLCPCode = dlcp,
            PRMCRCode = string.IsNullOrWhiteSpace(hdr.PRMCRCode) ? codeSys : hdr.PRMCRCode.Trim(),
            PRMCRName = hdr.PRMCRName?.Trim(),
            EffDateStart = effStart,
            EffDateEnd = effEnd,
            FlagAllModel = hdr.FlagAllModel == "1" ? "1" : "0",
            PointValAllModel = hdr.PointValAllModel ?? 0,
            CreateDTimeUTC = existing?.CreateDTimeUTC ?? now,
            CreateBy = existing?.CreateBy ?? actor,
            LUDTimeUTC = now,
            LUBy = actor,
            PRMCRStatus = LoyaltyConst.PrmStatus.Pending,
            Remark = hdr.Remark?.Trim(),
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.PrmCarRecommends.Add(master);

        for (int i = 0; i < dtlList.Count; i++)
        {
            var d = dtlList[i];
            var idx = d.Idx > 0 ? d.Idx : i + 1;
            db.PrmCarRecommendDtls.Add(new PrmCarRecommendDtlEntity
            {
                PRMCRCodeSys = codeSys,
                Idx = idx,
                NetworkID = netId,
                OrgID = orgId,
                PointVal = d.PointVal,
                PRMCRStatusDtl = LoyaltyConst.PrmStatus.Pending,
                Remark = d.Remark?.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }

        foreach (var s in req?.Lst_Prm_CarRecommendSpec ?? [])
        {
            if (string.IsNullOrWhiteSpace(s.ModelCode)) continue;
            db.PrmCarRecommendSpecs.Add(new PrmCarRecommendSpecEntity
            {
                PRMCRCodeSys = codeSys,
                Idx = s.Idx > 0 ? s.Idx : 1,
                ModelCode = s.ModelCode.Trim(),
                NetworkID = netId,
                OrgID = orgId,
                PRMCRStatusSpec = LoyaltyConst.PrmStatus.Pending,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }

        await db.SaveChangesAsync();
        return Ok(new { Success = true, Data = ProjectMaster(master, today) });
    }

    // =========================================================================
    // 3. Approve / Finish / Cancel
    // =========================================================================
    [HttpPost("/api/prm-car-recommend/approve"), HttpPost("/PrmCarRecommend/WA_Prm_CarRecommend_Appr"), HttpPost("/Prm_CarRecommend/Approve")]
    public async Task<IActionResult> Approve([FromBody] PrmCarRecommendActionReq? body = null, [FromQuery] string? PRMCRCodeSys = null, [FromQuery] string? Remark = null)
    {
        var code = (body?.PRMCRCodeSys ?? PRMCRCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PRMCRCodeSys", Message = "Thiếu PRMCRCodeSys." });

        var entity = await db.PrmCarRecommends.FirstOrDefaultAsync(x => x.PRMCRCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_CheckDB_CarNewNotFound, Message = $"Không tìm thấy chương trình: {code}" });
        if (!string.Equals(entity.PRMCRStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_CheckDB_StatusNotMatched, Message = $"Trạng thái {entity.PRMCRStatus} không thể duyệt A (yêu cầu PENDING)." });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.PRMCRStatus = LoyaltyConst.PrmStatus.Approve;
        entity.ApprDTimeUTC = now;
        entity.ApprBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        if ((body?.Remark ?? Remark) != null) entity.Remark = (body?.Remark ?? Remark)!.Trim();
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Data = ProjectMaster(entity, Today()) });
    }

    [HttpPost("/api/prm-car-recommend/finish"), HttpPost("/PrmCarRecommend/WA_Prm_CarRecommend_Finish"), HttpPost("/Prm_CarRecommend/Finish")]
    public async Task<IActionResult> Finish([FromBody] PrmCarRecommendActionReq? body = null, [FromQuery] string? PRMCRCodeSys = null, [FromQuery] string? Remark = null)
    {
        var code = (body?.PRMCRCodeSys ?? PRMCRCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PRMCRCodeSys", Message = "Thiếu PRMCRCodeSys." });

        var entity = await db.PrmCarRecommends.FirstOrDefaultAsync(x => x.PRMCRCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_CheckDB_CarNewNotFound, Message = $"Không tìm thấy chương trình: {code}" });
        if (!string.Equals(entity.PRMCRStatus, LoyaltyConst.PrmStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_CheckDB_StatusNotMatched, Message = $"Trạng thái {entity.PRMCRStatus} không thể hoàn tất (yêu cầu APPROVE)." });

        var now = NowUtc();
        var today = Today();
        var actor = Actor(body?.WAUserCode);
        entity.PRMCRStatus = LoyaltyConst.PrmStatus.Finish;
        entity.FinishDTimeUTC = now;
        entity.FinishBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        if ((body?.Remark ?? Remark) != null) entity.Remark = (body?.Remark ?? Remark)!.Trim();
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;

        // Đóng chương trình FINISH trước đó của cùng đại lý (Promotion.cs:4960-5028)
        var prevs = await db.PrmCarRecommends
            .Where(t => t.PRMCRCodeSys != code && t.DLCPCode == entity.DLCPCode && t.PRMCRStatus == LoyaltyConst.PrmStatus.Finish &&
                        string.Compare(t.EffDateStart, today) <= 0 && string.Compare(today, t.EffDateEnd) <= 0)
            .ToListAsync();
        if (prevs.Count > 0 && DateTime.TryParse(entity.EffDateStart, out var dtStart))
        {
            var closeDate = string.Compare(entity.EffDateStart, today, StringComparison.Ordinal) <= 0
                ? DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd")
                : dtStart.AddDays(-1).ToString("yyyy-MM-dd");
            foreach (var p in prevs) p.EffDateEnd = closeDate;
        }

        await db.SaveChangesAsync();
        return Ok(new { Success = true, Data = ProjectMaster(entity, today) });
    }

    [HttpPost("/api/prm-car-recommend/cancel"), HttpPost("/PrmCarRecommend/WA_Prm_CarRecommend_Cancel"), HttpPost("/Prm_CarRecommend/Cancel")]
    public async Task<IActionResult> Cancel([FromBody] PrmCarRecommendActionReq? body = null, [FromQuery] string? PRMCRCodeSys = null, [FromQuery] string? Remark = null)
    {
        var code = (body?.PRMCRCodeSys ?? PRMCRCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PRMCRCodeSys", Message = "Thiếu PRMCRCodeSys." });

        var entity = await db.PrmCarRecommends.FirstOrDefaultAsync(x => x.PRMCRCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_CheckDB_CarNewNotFound, Message = $"Không tìm thấy chương trình: {code}" });
        if (!string.Equals(entity.PRMCRStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(entity.PRMCRStatus, LoyaltyConst.PrmStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarRecommend_CheckDB_StatusNotMatched, Message = "Chỉ được hủy chương trình ở trạng thái PENDING hoặc APPROVE." });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.PRMCRStatus = LoyaltyConst.PrmStatus.Cancel;
        entity.CancelDTimeUTC = now;
        entity.CancelBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        if ((body?.Remark ?? Remark) != null) entity.Remark = (body?.Remark ?? Remark)!.Trim();
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Data = ProjectMaster(entity, Today()) });
    }

    // =========================================================================
    // 4. CalcPrm (Promotion.Calc.cs:630)
    // =========================================================================
    [HttpGet("/api/prm-car-recommend/calc-prm"), HttpPost("/api/prm-car-recommend/calc-prm"),
     HttpGet("/Prm_CarRecommend/CalcPrm"), HttpPost("/Prm_CarRecommend/CalcPrm")]
    public async Task<IActionResult> CalcPrm([FromQuery] string? DLCPCode = null, [FromQuery] string? ModelCode = null)
    {
        if (string.IsNullOrWhiteSpace(DLCPCode))
            return BadRequest(new { Success = false, ErrorCode = "invalid_DLCPCode", Message = "Thiếu DLCPCode." });
        if (string.IsNullOrWhiteSpace(ModelCode))
            return BadRequest(new { Success = false, ErrorCode = "invalid_ModelCode", Message = "Thiếu ModelCode." });

        var today = Today();
        var dl = DLCPCode.Trim();
        var model = ModelCode.Trim();

        var active = await db.PrmCarRecommends.AsNoTracking()
            .Where(t => t.PRMCRStatus == LoyaltyConst.PrmStatus.Finish &&
                        (t.DLCPCode == dl || string.IsNullOrEmpty(t.DLCPCode)) &&
                        string.Compare(t.EffDateStart, today) <= 0 &&
                        string.Compare(today, t.EffDateEnd) <= 0)
            .OrderByDescending(t => t.DLCPCode == dl)
            .ThenByDescending(t => t.CreateDTimeUTC)
            .FirstOrDefaultAsync();

        if (active == null)
            return Ok(new { Success = true, Data = new { Prm_CarRecommend = (object?)null, PointVal = 0d } });

        double pointVal = 0d;
        if (active.FlagAllModel == "1")
        {
            pointVal = active.PointValAllModel ?? 0d;
        }
        else
        {
            var spec = await db.PrmCarRecommendSpecs.AsNoTracking()
                .FirstOrDefaultAsync(s => s.PRMCRCodeSys == active.PRMCRCodeSys && s.ModelCode == model);
            if (spec != null)
            {
                var dtl = await db.PrmCarRecommendDtls.AsNoTracking()
                    .FirstOrDefaultAsync(d => d.PRMCRCodeSys == active.PRMCRCodeSys && d.Idx == spec.Idx);
                pointVal = dtl?.PointVal ?? 0d;
            }
        }

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Prm_CarRecommend = ProjectMaster(active, today),
                PointVal = pointVal
            }
        });
    }
}

public class PrmCarRecommendSearchReq
{
    public string? KeyWord { get; set; }
    public string? PRMCRCodeSys { get; set; }
    public string? PRMCRCode { get; set; }
    public string? PRMCRName { get; set; }
    public string? DLCPCode { get; set; }
    public string? EffDateStart { get; set; }
    public string? PRMCRStatus { get; set; }
    public string? CreateDTimeUTCFrom { get; set; }
    public string? CreateDTimeUTCTo { get; set; }
    public string? FlagShow { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 10;
}

public class PrmCarRecommendMasterInput
{
    public string? PRMCRCodeSys { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? DLCPCode { get; set; }
    public string? PRMCRCode { get; set; }
    public string? PRMCRName { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public string? FlagAllModel { get; set; }
    public double? PointValAllModel { get; set; }
    public string? Remark { get; set; }
}

public class PrmCarModelDtlInput
{
    public int Idx { get; set; }
    public double PointVal { get; set; }
    public string? Remark { get; set; }
}

public class PrmCarModelSpecInput
{
    public int Idx { get; set; }
    public string? ModelCode { get; set; }
}

public class PrmCarRecommendSaveReq
{
    public string? FlagIsDelete { get; set; }
    public string? WAUserCode { get; set; }
    public PrmCarRecommendMasterInput? Prm_CarRecommend { get; set; }
    public List<PrmCarModelDtlInput>? Lst_Prm_CarRecommendDtl { get; set; }
    public List<PrmCarModelSpecInput>? Lst_Prm_CarRecommendSpec { get; set; }
}

public class PrmCarRecommendActionReq
{
    public string? PRMCRCodeSys { get; set; }
    public string? Remark { get; set; }
    public string? WAUserCode { get; set; }
}
