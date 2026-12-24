using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Prm_CarNewController.cs, Promotion.cs &amp; Promotion.Calc.cs — Prm_CarNew
/// (Search, Get, GetByPRMCNCodeSys, Save, Approve, Finish, Delete, Cancel, CalcPrm).
/// </summary>
[Authorize]
public class PrmCarNewController(AppDbContext db) : ControllerBase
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

    private static string ComputeFlagShow(PrmCarNewEntity x, string today) =>
        x.PRMCNStatus == LoyaltyConst.PrmStatus.Finish &&
        string.Compare(x.EffDateStart, today, StringComparison.Ordinal) <= 0 &&
        string.Compare(today, x.EffDateEnd, StringComparison.Ordinal) <= 0
            ? "1" : "0";

    private static object ProjectMaster(PrmCarNewEntity x, string today) => new
    {
        x.PRMCNCodeSys,
        x.NetworkID,
        x.OrgID,
        x.DLCPCode,
        x.PRMCNCode,
        x.PRMCNName,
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
        x.PRMCNStatus,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private IQueryable<PrmCarNewEntity> ApplyFilter(PrmCarNewSearchReq req, string today)
    {
        var q = db.PrmCarNews.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(req.PRMCNCodeSys))
            q = q.Where(x => x.PRMCNCodeSys == req.PRMCNCodeSys.Trim());
        if (!string.IsNullOrWhiteSpace(req.PRMCNCode))
            q = q.Where(x => x.PRMCNCode == req.PRMCNCode.Trim());
        if (!string.IsNullOrWhiteSpace(req.DLCPCode))
            q = q.Where(x => x.DLCPCode == req.DLCPCode.Trim());
        if (!string.IsNullOrWhiteSpace(req.PRMCNStatus))
            q = q.Where(x => x.PRMCNStatus == req.PRMCNStatus.Trim());
        if (!string.IsNullOrWhiteSpace(req.EffDateStart))
            q = q.Where(x => string.Compare(x.EffDateStart, req.EffDateStart.Trim()) >= 0);
        if (!string.IsNullOrWhiteSpace(req.EffDateEnd))
            q = q.Where(x => string.Compare(x.EffDateEnd, req.EffDateEnd.Trim()) <= 0);

        var kw = string.IsNullOrWhiteSpace(req.PRMCNName) ? req.KeyWord : req.PRMCNName;
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var pat = LikePat(kw);
            var patRaw = $"%{kw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                (x.PRMCNName != null && (EF.Functions.Like(x.PRMCNName.ToLower(), pat, "\\") || EF.Functions.Like(x.PRMCNName, patRaw, "\\"))) ||
                EF.Functions.Like(x.PRMCNCode.ToLower(), pat, "\\"));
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
                q = q.Where(x => x.PRMCNStatus == LoyaltyConst.PrmStatus.Finish && string.Compare(x.EffDateStart, today) <= 0 && string.Compare(today, x.EffDateEnd) <= 0);
            else if (fs == "0")
                q = q.Where(x => x.PRMCNStatus != LoyaltyConst.PrmStatus.Finish || string.Compare(x.EffDateStart, today) > 0 || string.Compare(today, x.EffDateEnd) > 0);
        }
        return q;
    }

    // =========================================================================
    // 1. Search / Get / GetByPRMCNCodeSys
    // =========================================================================
    [HttpPost("/api/prm-car-new/get"), HttpGet("/api/prm-car-new/get"),
     HttpPost("/PrmCarNew/WA_Prm_CarNew_Get")]
    public async Task<IActionResult> Get([FromBody] PrmCarNewSearchReq? body = null, [FromQuery] PrmCarNewSearchReq? query = null)
    {
        var req = body ?? query ?? new PrmCarNewSearchReq();
        var today = Today();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyFilter(req, today);
        var myCount = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreateDTimeUTC).Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var codes = rows.Select(r => r.PRMCNCodeSys).ToList();
        var dtls = await db.PrmCarNewDtls.AsNoTracking().Where(d => codes.Contains(d.PRMCNCodeSys)).OrderBy(d => d.Idx).ToListAsync();
        var specs = await db.PrmCarNewSpecs.AsNoTracking().Where(s => codes.Contains(s.PRMCNCodeSys)).OrderBy(s => s.Idx).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Prm_CarNewController.cs::WA_Prm_CarNew_Get — Prm_CarNew",
            MySummaryTable = new { MyCount = myCount },
            Lst_Prm_CarNew = rows.Select(x => ProjectMaster(x, today)).ToList(),
            Lst_Prm_CarNewDtl = dtls,
            Lst_Prm_CarNewSpec = specs
        });
    }

    [HttpGet("/api/prm-car-new/search"), HttpPost("/api/prm-car-new/search"),
     HttpGet("/Prm_CarNew/Search"), HttpPost("/Prm_CarNew/Search")]
    public async Task<IActionResult> Search([FromQuery] PrmCarNewSearchReq? query = null, [FromBody] PrmCarNewSearchReq? body = null)
    {
        var req = body ?? query ?? new PrmCarNewSearchReq();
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
            Provenance = "port 1:1 Prm_CarNewController.cs::Search — Prm_CarNew",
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

    [HttpGet("/api/prm-car-new/by-code"),
     HttpGet("/Prm_CarNew/GetByPRMCNCodeSys"), HttpPost("/Prm_CarNew/GetByPRMCNCodeSys")]
    public async Task<IActionResult> GetByPRMCNCodeSys([FromQuery] string? PRMCNCodeSys = null)
    {
        var code = (PRMCNCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PRMCNCodeSys", Message = "Thiếu PRMCNCodeSys." });

        var entity = await db.PrmCarNews.AsNoTracking().FirstOrDefaultAsync(x => x.PRMCNCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_CheckDB_CarNewNotFound, Message = $"Không tìm thấy chương trình: {code}" });

        var dtls = await db.PrmCarNewDtls.AsNoTracking().Where(d => d.PRMCNCodeSys == code).OrderBy(d => d.Idx).ToListAsync();
        var specs = await db.PrmCarNewSpecs.AsNoTracking().Where(s => s.PRMCNCodeSys == code).OrderBy(s => s.Idx).ToListAsync();

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Prm_CarNew = ProjectMaster(entity, Today()),
                Lst_Prm_CarNewDtl = dtls,
                Lst_Prm_CarNewSpec = specs
            }
        });
    }

    // =========================================================================
    // 2. Save / Delete (Promotion.cs:570)
    // =========================================================================
    [HttpPost("/api/prm-car-new/save"), HttpPost("/PrmCarNew/WA_Prm_CarNew_Save"),
     HttpPost("/Prm_CarNew/Save"), HttpPost("/api/prm-car-new/delete"), HttpPost("/Prm_CarNew/Delete")]
    public async Task<IActionResult> Save([FromBody] PrmCarNewSaveReq? req)
    {
        var hdr = req?.Prm_CarNew;
        if (hdr == null)
            return BadRequest(new { Success = false, ErrorCode = "invalid_PRMCNCodeSys", Message = "Thiếu dữ liệu Prm_CarNew." });

        var now = NowUtc();
        var today = Today();
        var actor = Actor(req?.WAUserCode);
        var codeSys = string.IsNullOrWhiteSpace(hdr.PRMCNCodeSys)
            ? $"PRMCN.{DateTime.UtcNow:yyyyMMdd}.{Random.Shared.Next(1000, 9999)}"
            : hdr.PRMCNCodeSys.Trim();

        var existing = await db.PrmCarNews.FirstOrDefaultAsync(x => x.PRMCNCodeSys == codeSys);

        if (req?.FlagIsDelete == "1" || Request?.Path.Value?.EndsWith("/delete", StringComparison.OrdinalIgnoreCase) == true)
        {
            if (existing == null) return Ok(new { Success = true, DeletedPRMCNCodeSys = codeSys });
            if (!string.Equals(existing.PRMCNStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_Save_InvalidPRMCNStatus, Message = "Chỉ được xóa chương trình ở trạng thái PENDING." });

            db.PrmCarNewSpecs.RemoveRange(await db.PrmCarNewSpecs.Where(s => s.PRMCNCodeSys == codeSys).ToListAsync());
            db.PrmCarNewDtls.RemoveRange(await db.PrmCarNewDtls.Where(d => d.PRMCNCodeSys == codeSys).ToListAsync());
            db.PrmCarNews.Remove(existing);
            await db.SaveChangesAsync();
            return Ok(new { Success = true, DeletedPRMCNCodeSys = codeSys });
        }

        if (existing != null && !string.Equals(existing.PRMCNStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_Save_InvalidPRMCNStatus, Message = $"Trạng thái {existing.PRMCNStatus} không cho phép sửa (yêu cầu PENDING)." });

        var dlcp = (hdr.DLCPCode ?? "").Trim();
        var effStart = string.IsNullOrWhiteSpace(hdr.EffDateStart) ? today : hdr.EffDateStart.Trim();
        var effEnd = string.IsNullOrWhiteSpace(hdr.EffDateEnd) ? LoyaltyConst.DateTimeSpecial.DateMax : hdr.EffDateEnd.Trim();

        var prevActive = await db.PrmCarNews.AsNoTracking()
            .Where(t => t.PRMCNCodeSys != codeSys && t.DLCPCode == dlcp && t.PRMCNStatus == LoyaltyConst.PrmStatus.Finish &&
                        string.Compare(t.EffDateStart, today) <= 0 && string.Compare(today, t.EffDateEnd) <= 0)
            .OrderBy(t => t.EffDateStart)
            .FirstOrDefaultAsync();
        if (prevActive != null)
        {
            if (string.Compare(effStart, today, StringComparison.Ordinal) < 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_Save_InvalidEffDateStartBeforeEffSysDate, Message = $"EffDateStart ({effStart}) không được nhỏ hơn ngày hệ thống ({today})." });
            if (string.Compare(effStart, prevActive.EffDateStart, StringComparison.Ordinal) <= 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_Save_InvalidEffDateStartBeforeEffDateStartPrevious, Message = $"EffDateStart phải lớn hơn ngày hiệu lực của CT đang chạy ({prevActive.EffDateStart})." });
        }

        if (hdr.FlagAllModel == "1" && (hdr.PointValAllModel ?? 0) <= 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_Save_Input_InvalidValue, Message = "PointValAllModel phải > 0 khi áp dụng toàn bộ Model." });

        var dtlList = req?.Lst_Prm_CarNewDtl ?? [];
        foreach (var d in dtlList)
        {
            if (d.PointVal <= 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_Save_Input_InvalidValue, Message = "PointVal phải > 0." });
        }

        var netId = string.IsNullOrWhiteSpace(hdr.NetworkID) ? "3253935000" : hdr.NetworkID.Trim();
        var orgId = string.IsNullOrWhiteSpace(hdr.OrgID) ? "3253935001" : hdr.OrgID.Trim();

        db.PrmCarNewSpecs.RemoveRange(await db.PrmCarNewSpecs.Where(s => s.PRMCNCodeSys == codeSys).ToListAsync());
        db.PrmCarNewDtls.RemoveRange(await db.PrmCarNewDtls.Where(d => d.PRMCNCodeSys == codeSys).ToListAsync());
        if (existing != null) db.PrmCarNews.Remove(existing);

        var master = new PrmCarNewEntity
        {
            PRMCNCodeSys = codeSys,
            NetworkID = netId,
            OrgID = orgId,
            DLCPCode = dlcp,
            PRMCNCode = string.IsNullOrWhiteSpace(hdr.PRMCNCode) ? codeSys : hdr.PRMCNCode.Trim(),
            PRMCNName = hdr.PRMCNName?.Trim(),
            EffDateStart = effStart,
            EffDateEnd = effEnd,
            FlagAllModel = hdr.FlagAllModel == "1" ? "1" : "0",
            PointValAllModel = hdr.PointValAllModel ?? 0,
            CreateDTimeUTC = existing?.CreateDTimeUTC ?? now,
            CreateBy = existing?.CreateBy ?? actor,
            LUDTimeUTC = now,
            LUBy = actor,
            PRMCNStatus = LoyaltyConst.PrmStatus.Pending,
            Remark = hdr.Remark?.Trim(),
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.PrmCarNews.Add(master);

        for (int i = 0; i < dtlList.Count; i++)
        {
            var d = dtlList[i];
            var idx = d.Idx > 0 ? d.Idx : i + 1;
            db.PrmCarNewDtls.Add(new PrmCarNewDtlEntity
            {
                PRMCNCodeSys = codeSys,
                Idx = idx,
                NetworkID = netId,
                OrgID = orgId,
                PointVal = d.PointVal,
                PRMCNStatusDtl = LoyaltyConst.PrmStatus.Pending,
                Remark = d.Remark?.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }

        foreach (var s in req?.Lst_Prm_CarNewSpec ?? [])
        {
            if (string.IsNullOrWhiteSpace(s.ModelCode)) continue;
            db.PrmCarNewSpecs.Add(new PrmCarNewSpecEntity
            {
                PRMCNCodeSys = codeSys,
                Idx = s.Idx > 0 ? s.Idx : 1,
                ModelCode = s.ModelCode.Trim(),
                NetworkID = netId,
                OrgID = orgId,
                PRMCNStatusSpec = LoyaltyConst.PrmStatus.Pending,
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
    [HttpPost("/api/prm-car-new/approve"), HttpPost("/PrmCarNew/WA_Prm_CarNew_Appr"), HttpPost("/Prm_CarNew/Approve")]
    public async Task<IActionResult> Approve([FromBody] PrmCarNewActionReq? body = null, [FromQuery] string? PRMCNCodeSys = null, [FromQuery] string? Remark = null)
    {
        var code = (body?.PRMCNCodeSys ?? PRMCNCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PRMCNCodeSys", Message = "Thiếu PRMCNCodeSys." });

        var entity = await db.PrmCarNews.FirstOrDefaultAsync(x => x.PRMCNCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_CheckDB_CarNewNotFound, Message = $"Không tìm thấy chương trình: {code}" });
        if (!string.Equals(entity.PRMCNStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_CheckDB_StatusNotMatched, Message = $"Trạng thái {entity.PRMCNStatus} không thể duyệt A (yêu cầu PENDING)." });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.PRMCNStatus = LoyaltyConst.PrmStatus.Approve;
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

    [HttpPost("/api/prm-car-new/finish"), HttpPost("/PrmCarNew/WA_Prm_CarNew_Finish"), HttpPost("/Prm_CarNew/Finish")]
    public async Task<IActionResult> Finish([FromBody] PrmCarNewActionReq? body = null, [FromQuery] string? PRMCNCodeSys = null, [FromQuery] string? Remark = null)
    {
        var code = (body?.PRMCNCodeSys ?? PRMCNCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PRMCNCodeSys", Message = "Thiếu PRMCNCodeSys." });

        var entity = await db.PrmCarNews.FirstOrDefaultAsync(x => x.PRMCNCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_CheckDB_CarNewNotFound, Message = $"Không tìm thấy chương trình: {code}" });
        if (!string.Equals(entity.PRMCNStatus, LoyaltyConst.PrmStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_CheckDB_StatusNotMatched, Message = $"Trạng thái {entity.PRMCNStatus} không thể hoàn tất (yêu cầu APPROVE)." });

        var now = NowUtc();
        var today = Today();
        var actor = Actor(body?.WAUserCode);
        entity.PRMCNStatus = LoyaltyConst.PrmStatus.Finish;
        entity.FinishDTimeUTC = now;
        entity.FinishBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        if ((body?.Remark ?? Remark) != null) entity.Remark = (body?.Remark ?? Remark)!.Trim();
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;

        var prevs = await db.PrmCarNews
            .Where(t => t.PRMCNCodeSys != code && t.DLCPCode == entity.DLCPCode && t.PRMCNStatus == LoyaltyConst.PrmStatus.Finish &&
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

    [HttpPost("/api/prm-car-new/cancel"), HttpPost("/PrmCarNew/WA_Prm_CarNew_Cancel"), HttpPost("/Prm_CarNew/Cancel")]
    public async Task<IActionResult> Cancel([FromBody] PrmCarNewActionReq? body = null, [FromQuery] string? PRMCNCodeSys = null, [FromQuery] string? Remark = null)
    {
        var code = (body?.PRMCNCodeSys ?? PRMCNCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PRMCNCodeSys", Message = "Thiếu PRMCNCodeSys." });

        var entity = await db.PrmCarNews.FirstOrDefaultAsync(x => x.PRMCNCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_CheckDB_CarNewNotFound, Message = $"Không tìm thấy chương trình: {code}" });
        if (!string.Equals(entity.PRMCNStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(entity.PRMCNStatus, LoyaltyConst.PrmStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_CarNew_CheckDB_StatusNotMatched, Message = "Chỉ được hủy chương trình ở trạng thái PENDING hoặc APPROVE." });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.PRMCNStatus = LoyaltyConst.PrmStatus.Cancel;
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
    // 4. CalcPrm (Promotion.Calc.cs:150)
    // =========================================================================
    [HttpGet("/api/prm-car-new/calc-prm"), HttpPost("/api/prm-car-new/calc-prm"),
     HttpGet("/Prm_CarNew/CalcPrm"), HttpPost("/Prm_CarNew/CalcPrm")]
    public async Task<IActionResult> CalcPrm([FromQuery] string? DLCPCode = null, [FromQuery] string? ModelCode = null)
    {
        if (string.IsNullOrWhiteSpace(DLCPCode))
            return BadRequest(new { Success = false, ErrorCode = "invalid_DLCPCode", Message = "Thiếu DLCPCode." });
        if (string.IsNullOrWhiteSpace(ModelCode))
            return BadRequest(new { Success = false, ErrorCode = "invalid_ModelCode", Message = "Thiếu ModelCode." });

        var today = Today();
        var dl = DLCPCode.Trim();
        var model = ModelCode.Trim();

        var active = await db.PrmCarNews.AsNoTracking()
            .Where(t => t.PRMCNStatus == LoyaltyConst.PrmStatus.Finish &&
                        t.DLCPCode == dl &&
                        string.Compare(t.EffDateStart, today) <= 0 &&
                        string.Compare(today, t.EffDateEnd) <= 0)
            .OrderByDescending(t => t.CreateDTimeUTC)
            .FirstOrDefaultAsync();

        if (active == null)
            return Ok(new { Success = true, Data = new { Prm_CarNew = (object?)null, PointVal = 0d } });

        double pointVal = 0d;
        if (active.FlagAllModel == "1")
        {
            pointVal = active.PointValAllModel ?? 0d;
        }
        else
        {
            var spec = await db.PrmCarNewSpecs.AsNoTracking()
                .FirstOrDefaultAsync(s => s.PRMCNCodeSys == active.PRMCNCodeSys && s.ModelCode == model);
            if (spec != null)
            {
                var dtl = await db.PrmCarNewDtls.AsNoTracking()
                    .FirstOrDefaultAsync(d => d.PRMCNCodeSys == active.PRMCNCodeSys && d.Idx == spec.Idx);
                pointVal = dtl?.PointVal ?? 0d;
            }
        }

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Prm_CarNew = ProjectMaster(active, today),
                PointVal = pointVal
            }
        });
    }
}

public class PrmCarNewSearchReq
{
    public string? KeyWord { get; set; }
    public string? PRMCNCodeSys { get; set; }
    public string? PRMCNCode { get; set; }
    public string? PRMCNName { get; set; }
    public string? DLCPCode { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public string? PRMCNStatus { get; set; }
    public string? CreateDTimeUTCFrom { get; set; }
    public string? CreateDTimeUTCTo { get; set; }
    public string? FlagShow { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 10;
}

public class PrmCarNewMasterInput
{
    public string? PRMCNCodeSys { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? DLCPCode { get; set; }
    public string? PRMCNCode { get; set; }
    public string? PRMCNName { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public string? FlagAllModel { get; set; }
    public double? PointValAllModel { get; set; }
    public string? Remark { get; set; }
}

public class PrmCarNewSaveReq
{
    public string? FlagIsDelete { get; set; }
    public string? WAUserCode { get; set; }
    public PrmCarNewMasterInput? Prm_CarNew { get; set; }
    public List<PrmCarModelDtlInput>? Lst_Prm_CarNewDtl { get; set; }
    public List<PrmCarModelSpecInput>? Lst_Prm_CarNewSpec { get; set; }
}

public class PrmCarNewActionReq
{
    public string? PRMCNCodeSys { get; set; }
    public string? Remark { get; set; }
    public string? WAUserCode { get; set; }
}
