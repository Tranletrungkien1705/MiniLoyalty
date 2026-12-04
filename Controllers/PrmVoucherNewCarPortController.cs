using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Prm_VoucherNewCarController.cs, Promotion.cs &amp; Promotion.Calc.cs — Prm_VoucherNewCar
/// (Search, Get, GetByPrmVoucherCode, Save, Approve, Finish, Delete, Cancel, CalcPrm, Export).
/// </summary>
public class PrmVoucherNewCarController(AppDbContext db) : Controller
{
    [HttpGet("/PrmVoucherNewCar")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Chương trình Voucher Xe Mới (Prm_VoucherNewCar)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private static string Today() => DateTime.UtcNow.ToString("yyyy-MM-dd");
    private static string Actor(string? user) => string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    private static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";

    private static string ComputeFlagShow(PrmVoucherNewCarEntity x, string today) =>
        x.PrmVoucherStatus == LoyaltyConst.PrmStatus.Finish &&
        string.Compare(x.EffDateStart, today, StringComparison.Ordinal) <= 0 &&
        string.Compare(today, x.EffDateEnd, StringComparison.Ordinal) <= 0
            ? "1" : "0";

    private static object ProjectMaster(PrmVoucherNewCarEntity x, string today) => new
    {
        x.PrmVoucherCode,
        x.NetworkID,
        x.OrgID,
        x.PrmVoucherName,
        x.QtyDayLimitFDlvDate,
        x.EffDateStart,
        EffDateEnd = x.EffDateEnd == LoyaltyConst.DateTimeSpecial.DateMax ? "" : x.EffDateEnd,
        EffDateEndRaw = x.EffDateEnd,
        x.ValidityPeriod,
        x.FlagAllModel,
        x.PointVoucherAllModel,
        x.PointUseLimitAllModel,
        x.PointActualVCAllModel,
        x.QtyUseLimitAllModel,
        FlagShow = ComputeFlagShow(x, today),
        x.PrmVoucherStatus,
        x.Remark,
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
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private IQueryable<PrmVoucherNewCarEntity> ApplyFilter(PrmVoucherNewCarSearchReq req, string today)
    {
        var q = db.PrmVoucherNewCars.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.PrmVoucherCode))
        {
            var code = req.PrmVoucherCode.Trim();
            q = q.Where(x => x.PrmVoucherCode == code);
        }
        if (!string.IsNullOrWhiteSpace(req.PrmVoucherName))
        {
            var pat = LikePat(req.PrmVoucherName);
            var patRaw = $"%{req.PrmVoucherName.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x => EF.Functions.Like(x.PrmVoucherName.ToLower(), pat, "\\") || EF.Functions.Like(x.PrmVoucherName, patRaw, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            var patRaw = $"%{req.KeyWord.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.PrmVoucherName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.PrmVoucherName, patRaw, "\\") ||
                EF.Functions.Like(x.PrmVoucherCode.ToLower(), pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.PrmVoucherStatus))
        {
            var st = req.PrmVoucherStatus.Trim();
            q = q.Where(x => x.PrmVoucherStatus == st);
        }
        if (!string.IsNullOrWhiteSpace(req.EffDateStart))
        {
            var d = req.EffDateStart.Trim();
            q = q.Where(x => x.EffDateStart == d);
        }
        if (!string.IsNullOrWhiteSpace(req.EffDateEnd))
        {
            var d = req.EffDateEnd.Trim();
            q = q.Where(x => x.EffDateEnd == d);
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
                q = q.Where(x => x.PrmVoucherStatus == LoyaltyConst.PrmStatus.Finish && string.Compare(x.EffDateStart, today) <= 0 && string.Compare(today, x.EffDateEnd) <= 0);
            else if (fs == "0")
                q = q.Where(x => x.PrmVoucherStatus != LoyaltyConst.PrmStatus.Finish || string.Compare(x.EffDateStart, today) > 0 || string.Compare(today, x.EffDateEnd) > 0);
        }

        return q;
    }

    // =========================================================================
    // 1. Search / Get / GetByPrmVoucherCode
    // =========================================================================
    [HttpPost("/api/prm-voucher-new-car/get"), HttpGet("/api/prm-voucher-new-car/get"),
     HttpPost("/PrmVoucherNewCar/WA_Prm_VoucherNewCar_Get")]
    public async Task<IActionResult> Get([FromBody] PrmVoucherNewCarSearchReq? body = null, [FromQuery] PrmVoucherNewCarSearchReq? query = null)
    {
        var req = body ?? query ?? new PrmVoucherNewCarSearchReq();
        var today = Today();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyFilter(req, today);
        var myCount = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreateDTimeUTC).Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var codes = rows.Select(r => r.PrmVoucherCode).ToList();
        var dtls = await db.PrmVoucherNewCarDtls.AsNoTracking().Where(d => codes.Contains(d.PrmVoucherCode)).OrderBy(d => d.Idx).ToListAsync();
        var specs = await db.PrmVoucherNewCarSpecs.AsNoTracking().Where(s => codes.Contains(s.PrmVoucherCode)).OrderBy(s => s.Idx).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Prm_VoucherNewCarController.cs::WA_Prm_VoucherNewCar_Get — Prm_VoucherNewCar",
            MySummaryTable = new { MyCount = myCount },
            Lst_Prm_VoucherNewCar = rows.Select(x => ProjectMaster(x, today)).ToList(),
            Lst_Prm_VoucherNewCarDtl = dtls,
            Lst_Prm_VoucherNewCarSpec = specs
        });
    }

    [HttpGet("/api/prm-voucher-new-car/search"), HttpPost("/api/prm-voucher-new-car/search"),
     HttpGet("/Prm_VoucherNewCar/Search"), HttpPost("/Prm_VoucherNewCar/Search")]
    public async Task<IActionResult> Search([FromQuery] PrmVoucherNewCarSearchReq? query = null, [FromBody] PrmVoucherNewCarSearchReq? body = null)
    {
        var req = body ?? query ?? new PrmVoucherNewCarSearchReq();
        var today = Today();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 10 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyFilter(req, today);
        var itemCount = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreateDTimeUTC).Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var pageCount = itemCount == 0 ? 0 : (int)Math.Ceiling((double)itemCount / pageSize);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Prm_VoucherNewCarController.cs::Search — Prm_VoucherNewCar",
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

    [HttpGet("/api/prm-voucher-new-car/by-code"),
     HttpGet("/Prm_VoucherNewCar/GetByPrmVoucherCode"), HttpPost("/Prm_VoucherNewCar/GetByPrmVoucherCode")]
    public async Task<IActionResult> GetByPrmVoucherCode([FromQuery] string? PrmVoucherCode = null)
    {
        var code = (PrmVoucherCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PrmVoucherCode", Message = "Thiếu PrmVoucherCode." });

        var entity = await db.PrmVoucherNewCars.AsNoTracking().FirstOrDefaultAsync(x => x.PrmVoucherCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_CheckDB_VoucherNewCarNotFound, Message = $"Không tìm thấy chương trình: {code}" });

        var dtls = await db.PrmVoucherNewCarDtls.AsNoTracking().Where(d => d.PrmVoucherCode == code).OrderBy(d => d.Idx).ToListAsync();
        var specs = await db.PrmVoucherNewCarSpecs.AsNoTracking().Where(s => s.PrmVoucherCode == code).OrderBy(s => s.Idx).ToListAsync();

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Prm_VoucherNewCar = ProjectMaster(entity, Today()),
                Lst_Prm_VoucherNewCarDtl = dtls,
                Lst_Prm_VoucherNewCarSpec = specs
            }
        });
    }

    // =========================================================================
    // 2. Save / Delete (Promotion.cs:6356)
    // =========================================================================
    [HttpPost("/api/prm-voucher-new-car/save"), HttpPost("/PrmVoucherNewCar/WA_Prm_VoucherNewCar_Save"),
     HttpPost("/Prm_VoucherNewCar/Save"), HttpPost("/api/prm-voucher-new-car/delete"), HttpPost("/Prm_VoucherNewCar/Delete")]
    public async Task<IActionResult> Save([FromBody] PrmVoucherNewCarSaveReq? req)
    {
        var hdr = req?.Prm_VoucherNewCar;
        if (hdr == null)
            return BadRequest(new { Success = false, ErrorCode = "invalid_PrmVoucherCode", Message = "Thiếu dữ liệu Prm_VoucherNewCar." });

        var now = NowUtc();
        var today = Today();
        var actor = Actor(req?.WAUserCode);
        var code = string.IsNullOrWhiteSpace(hdr.PrmVoucherCode)
            ? $"PRM-VNC-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100, 999)}"
            : hdr.PrmVoucherCode.Trim();

        var existing = await db.PrmVoucherNewCars.FirstOrDefaultAsync(x => x.PrmVoucherCode == code);

        if (req?.FlagIsDelete == "1" || Request?.Path.Value?.EndsWith("/delete", StringComparison.OrdinalIgnoreCase) == true)
        {
            if (existing == null) return Ok(new { Success = true, DeletedPrmVoucherCode = code });
            if (!string.Equals(existing.PrmVoucherStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidPrmVoucherStatus, Message = "Chỉ được xóa chương trình ở trạng thái PENDING." });

            db.PrmVoucherNewCarSpecs.RemoveRange(await db.PrmVoucherNewCarSpecs.Where(s => s.PrmVoucherCode == code).ToListAsync());
            db.PrmVoucherNewCarDtls.RemoveRange(await db.PrmVoucherNewCarDtls.Where(d => d.PrmVoucherCode == code).ToListAsync());
            db.PrmVoucherNewCars.Remove(existing);
            await db.SaveChangesAsync();
            return Ok(new { Success = true, DeletedPrmVoucherCode = code });
        }

        if (existing != null && !string.Equals(existing.PrmVoucherStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidPrmVoucherStatus, Message = $"Trạng thái {existing.PrmVoucherStatus} không cho phép sửa (yêu cầu PENDING)." });

        var name = (hdr.PrmVoucherName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidPrmVoucherName, Message = "Tên chương trình (PrmVoucherName) không được trống." });

        var effStart = (hdr.EffDateStart ?? "").Trim();
        var effEnd = string.IsNullOrWhiteSpace(hdr.EffDateEnd) ? LoyaltyConst.DateTimeSpecial.DateMax : hdr.EffDateEnd.Trim();
        if (string.IsNullOrWhiteSpace(effStart))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidEffDateStart, Message = "EffDateStart không được trống." });
        if (string.IsNullOrWhiteSpace(effEnd))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidEffDateEnd, Message = "EffDateEnd không được trống." });
        if (string.Compare(effStart, today, StringComparison.Ordinal) < 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidEffDateStartBeforeEffSysDate, Message = $"EffDateStart ({effStart}) không được nhỏ hơn ngày hệ thống ({today})." });
        if (string.Compare(effStart, effEnd, StringComparison.Ordinal) > 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidEffDateStartBeforeEffDateEnd, Message = "EffDateStart phải <= EffDateEnd." });

        var flagAll = hdr.FlagAllModel == "1" ? "1" : "0";
        var ptAll = hdr.PointVoucherAllModel ?? 0;
        var ptLimitAll = hdr.PointUseLimitAllModel ?? 0;
        if (ptLimitAll > ptAll)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.PointUseLimitAllModelLimitMustLessThanPointVoucherAllModel, Message = "PointUseLimitAllModel phải <= PointVoucherAllModel." });

        // Check EffDateStart > previous active EffDateStart
        var prevActive = await db.PrmVoucherNewCars.AsNoTracking()
            .Where(t => t.PrmVoucherCode != code && t.PrmVoucherStatus == LoyaltyConst.PrmStatus.Finish &&
                        string.Compare(t.EffDateStart, today) <= 0 && string.Compare(today, t.EffDateEnd) <= 0)
            .OrderBy(t => t.EffDateStart)
            .FirstOrDefaultAsync();
        if (prevActive != null && string.Compare(effStart, prevActive.EffDateStart, StringComparison.Ordinal) <= 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidEffDateStartBeforeEffDateStartPrevious, Message = $"EffDateStart phải lớn hơn ngày hiệu lực của CT đang chạy ({prevActive.EffDateStart})." });

        // Check duplicate EffDateStart among FINISH programs
        var dupEffStart = await db.PrmVoucherNewCars.AsNoTracking()
            .AnyAsync(t => t.PrmVoucherCode != code && t.PrmVoucherStatus == LoyaltyConst.PrmStatus.Finish && t.EffDateStart == effStart);
        if (dupEffStart)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_InvalidDuplicateEffDateStart, Message = $"Đã tồn tại chương trình FINISH có EffDateStart = {effStart}." });

        var dtlList = req?.Lst_Prm_VoucherNewCarDtl ?? [];
        foreach (var d in dtlList)
        {
            if (d.PointVoucher <= 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_Input_InvalidPointVoucher, Message = "PointVoucher phải > 0." });
            if (d.PointUseLimit <= 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_Input_InvalidPointUseLimit, Message = "PointUseLimit phải > 0." });
            if (d.PointUseLimit > d.PointVoucher)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Save_PointUseLimitMustLessThanPointVoucher, Message = "PointUseLimit phải <= PointVoucher." });
        }

        var netId = string.IsNullOrWhiteSpace(hdr.NetworkID) ? "3253935000" : hdr.NetworkID.Trim();
        var orgId = string.IsNullOrWhiteSpace(hdr.OrgID) ? "3253935000" : hdr.OrgID.Trim();

        db.PrmVoucherNewCarSpecs.RemoveRange(await db.PrmVoucherNewCarSpecs.Where(s => s.PrmVoucherCode == code).ToListAsync());
        db.PrmVoucherNewCarDtls.RemoveRange(await db.PrmVoucherNewCarDtls.Where(d => d.PrmVoucherCode == code).ToListAsync());
        if (existing != null) db.PrmVoucherNewCars.Remove(existing);

        var master = new PrmVoucherNewCarEntity
        {
            PrmVoucherCode = code,
            NetworkID = netId,
            OrgID = orgId,
            PrmVoucherName = name,
            EffDateStart = effStart,
            EffDateEnd = effEnd,
            QtyDayLimitFDlvDate = hdr.QtyDayLimitFDlvDate ?? 30,
            ValidityPeriod = hdr.ValidityPeriod ?? 12,
            FlagAllModel = flagAll,
            PointVoucherAllModel = ptAll,
            PointUseLimitAllModel = ptLimitAll,
            PointActualVCAllModel = ptAll,
            QtyUseLimitAllModel = 1,
            CreateDTimeUTC = existing?.CreateDTimeUTC ?? now,
            CreateBy = existing?.CreateBy ?? actor,
            LUDTimeUTC = now,
            LUBy = actor,
            PrmVoucherStatus = LoyaltyConst.PrmStatus.Pending,
            Remark = hdr.Remark?.Trim(),
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.PrmVoucherNewCars.Add(master);

        for (int i = 0; i < dtlList.Count; i++)
        {
            var d = dtlList[i];
            var idx = d.Idx > 0 ? d.Idx : i + 1;
            db.PrmVoucherNewCarDtls.Add(new PrmVoucherNewCarDtlEntity
            {
                PrmVoucherCode = code,
                Idx = idx,
                NetworkID = netId,
                PointVoucher = d.PointVoucher,
                PointUseLimit = d.PointUseLimit,
                PointActualVoucher = d.PointVoucher,
                QtyUseLimit = 1,
                Remark = d.Remark?.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }

        foreach (var s in req?.Lst_Prm_VoucherNewCarSpec ?? [])
        {
            if (string.IsNullOrWhiteSpace(s.ModelCode)) continue;
            db.PrmVoucherNewCarSpecs.Add(new PrmVoucherNewCarSpecEntity
            {
                PrmVoucherCode = code,
                Idx = s.Idx > 0 ? s.Idx : 1,
                ModelCode = s.ModelCode.Trim(),
                NetworkID = netId,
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
    [HttpPost("/api/prm-voucher-new-car/approve"), HttpPost("/PrmVoucherNewCar/WA_Prm_VoucherNewCar_Appr"), HttpPost("/Prm_VoucherNewCar/Approve")]
    public async Task<IActionResult> Approve([FromBody] PrmVoucherActionReq? body = null, [FromQuery] string? PrmVoucherCode = null, [FromQuery] string? Remark = null)
    {
        var code = (body?.PrmVoucherCode ?? PrmVoucherCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PrmVoucherCode", Message = "Thiếu PrmVoucherCode." });

        var entity = await db.PrmVoucherNewCars.FirstOrDefaultAsync(x => x.PrmVoucherCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_CheckDB_VoucherNewCarNotFound, Message = $"Không tìm thấy chương trình: {code}" });
        if (!string.Equals(entity.PrmVoucherStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_CheckDB_StatusNotMatched, Message = $"Trạng thái {entity.PrmVoucherStatus} không thể duyệt A (yêu cầu PENDING)." });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.PrmVoucherStatus = LoyaltyConst.PrmStatus.Approve;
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

    [HttpPost("/api/prm-voucher-new-car/finish"), HttpPost("/PrmVoucherNewCar/WA_Prm_VoucherNewCar_Finish"), HttpPost("/Prm_VoucherNewCar/Finish")]
    public async Task<IActionResult> Finish([FromBody] PrmVoucherActionReq? body = null, [FromQuery] string? PrmVoucherCode = null, [FromQuery] string? Remark = null)
    {
        var code = (body?.PrmVoucherCode ?? PrmVoucherCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PrmVoucherCode", Message = "Thiếu PrmVoucherCode." });

        var entity = await db.PrmVoucherNewCars.FirstOrDefaultAsync(x => x.PrmVoucherCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_CheckDB_VoucherNewCarNotFound, Message = $"Không tìm thấy chương trình: {code}" });
        if (!string.Equals(entity.PrmVoucherStatus, LoyaltyConst.PrmStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_CheckDB_StatusNotMatched, Message = $"Trạng thái {entity.PrmVoucherStatus} không thể hoàn tất (yêu cầu APPROVE)." });

        var dupEffStart = await db.PrmVoucherNewCars.AsNoTracking()
            .AnyAsync(t => t.PrmVoucherCode != code && t.PrmVoucherStatus == LoyaltyConst.PrmStatus.Finish && t.EffDateStart == entity.EffDateStart);
        if (dupEffStart)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_Finish_InvalidDuplicateEffDateStart, Message = $"Đã tồn tại chương trình FINISH có EffDateStart = {entity.EffDateStart}." });

        var now = NowUtc();
        var today = Today();
        var actor = Actor(body?.WAUserCode);
        entity.PrmVoucherStatus = LoyaltyConst.PrmStatus.Finish;
        entity.FinishDTimeUTC = now;
        entity.FinishBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        if ((body?.Remark ?? Remark) != null) entity.Remark = (body?.Remark ?? Remark)!.Trim();
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;

        // Đóng EffDateEnd của chương trình trước đó đang chạy về ngày liền trước EffDateStart mới (Promotion.cs:7811)
        var prevs = await db.PrmVoucherNewCars
            .Where(t => t.PrmVoucherCode != code && t.PrmVoucherStatus == LoyaltyConst.PrmStatus.Finish &&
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

    [HttpPost("/api/prm-voucher-new-car/cancel"), HttpPost("/PrmVoucherNewCar/WA_Prm_VoucherNewCar_Cancel"), HttpPost("/Prm_VoucherNewCar/Cancel")]
    public async Task<IActionResult> Cancel([FromBody] PrmVoucherActionReq? body = null, [FromQuery] string? PrmVoucherCode = null, [FromQuery] string? Remark = null)
    {
        var code = (body?.PrmVoucherCode ?? PrmVoucherCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_PrmVoucherCode", Message = "Thiếu PrmVoucherCode." });

        var entity = await db.PrmVoucherNewCars.FirstOrDefaultAsync(x => x.PrmVoucherCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_CheckDB_VoucherNewCarNotFound, Message = $"Không tìm thấy chương trình: {code}" });
        if (!string.Equals(entity.PrmVoucherStatus, LoyaltyConst.PrmStatus.Pending, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(entity.PrmVoucherStatus, LoyaltyConst.PrmStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Prm_VoucherNewCar_CheckDB_StatusNotMatched, Message = $"Chỉ được hủy chương trình ở trạng thái PENDING hoặc APPROVE." });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.PrmVoucherStatus = LoyaltyConst.PrmStatus.Cancel;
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
    // 4. CalcPrm (Promotion.Calc.cs:1103)
    // =========================================================================
    [HttpGet("/api/prm-voucher-new-car/calc-prm"), HttpPost("/api/prm-voucher-new-car/calc-prm"),
     HttpGet("/Prm_VoucherNewCar/CalcPrm"), HttpPost("/Prm_VoucherNewCar/CalcPrm")]
    public async Task<IActionResult> CalcPrm(
        [FromQuery] string? MemberNo = null,
        [FromQuery] string? DealNo = null,
        [FromQuery] string? VIN = null,
        [FromQuery] string? ModelCode = null)
    {
        if (string.IsNullOrWhiteSpace(VIN))
            return BadRequest(new { Success = false, ErrorCode = "invalid_VIN", Message = "Thiếu số khung VIN." });
        if (string.IsNullOrWhiteSpace(ModelCode))
            return BadRequest(new { Success = false, ErrorCode = "invalid_ModelCode", Message = "Thiếu mã dòng xe ModelCode." });

        var today = Today();
        var model = ModelCode.Trim();
        var vin = VIN.Trim();
        var dealNo = (DealNo ?? "").Trim();
        var memNo = (MemberNo ?? "").Trim();

        var activeAll = await db.PrmVoucherNewCars.AsNoTracking()
            .Where(t => t.PrmVoucherStatus == LoyaltyConst.PrmStatus.Finish &&
                        string.Compare(t.EffDateStart, today) <= 0 &&
                        string.Compare(today, t.EffDateEnd) <= 0)
            .OrderByDescending(t => t.CreateDTimeUTC)
            .ToListAsync();

        PrmVoucherNewCarEntity? matched = null;
        PrmVoucherNewCarDtlEntity? matchedDtl = null;
        foreach (var p in activeAll)
        {
            if (p.FlagAllModel == "1") { matched = p; break; }
            var spec = await db.PrmVoucherNewCarSpecs.AsNoTracking()
                .FirstOrDefaultAsync(s => s.PrmVoucherCode == p.PrmVoucherCode && s.ModelCode == model);
            if (spec != null)
            {
                matched = p;
                matchedDtl = await db.PrmVoucherNewCarDtls.AsNoTracking()
                    .FirstOrDefaultAsync(d => d.PrmVoucherCode == p.PrmVoucherCode && d.Idx == spec.Idx);
                break;
            }
        }

        if (matched == null)
            return Ok(new { Success = true, Data = new { Prm_VoucherNewCar = (object?)null, PointVoucherCalc = 0d } });

        double pointCalc = matched.FlagAllModel == "1" ? matched.PointVoucherAllModel : (matchedDtl?.PointVoucher ?? 0d);

        // Guard Promotion.Calc.cs:1343 — VIN + DealNo đã nhận voucher xe mới thì trả 0
        if (!string.IsNullOrWhiteSpace(dealNo))
        {
            var alreadyClaimed = await db.CrdMembers.AsNoTracking()
                .AnyAsync(m => (string.IsNullOrEmpty(memNo) || m.MemberNo != memNo) &&
                               m.DealNo == dealNo && m.VIN == vin &&
                               m.RegisStatus == LoyaltyConst.RegisStatus.Finish &&
                               (m.PointVoucherNewCar ?? 0) > 0);
            if (alreadyClaimed) pointCalc = 0d;
        }

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Prm_VoucherNewCar = ProjectMaster(matched, today),
                Prm_VoucherNewCarDtl = matchedDtl,
                PointVoucherCalc = pointCalc
            }
        });
    }

    // =========================================================================
    // 5. Export CSV (10 cột chuẩn Prm_VoucherNewCarController.cs:938)
    // =========================================================================
    [HttpGet("/api/prm-voucher-new-car/export"), HttpPost("/api/prm-voucher-new-car/export"),
     HttpGet("/Prm_VoucherNewCar/Export"), HttpPost("/Prm_VoucherNewCar/Export")]
    public async Task<IActionResult> Export([FromQuery] PrmVoucherNewCarSearchReq req)
    {
        var today = Today();
        var rows = await ApplyFilter(req, today).OrderByDescending(x => x.CreateDTimeUTC).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Mã chương trình,Tên chương trình,Ngày tạo,Ngày hiệu lực từ,Ngày hiệu lực đến,Trạng thái chương trình,Trạng thái phê duyệt,Ngày duyệt,Người duyệt,Ngày giới hạn từ ngày giao xe");
        foreach (var x in rows)
        {
            var fs = ComputeFlagShow(x, today) == "1" ? "Active" : "InActive";
            var effEnd = x.EffDateEnd == LoyaltyConst.DateTimeSpecial.DateMax ? "" : x.EffDateEnd;
            sb.AppendLine(string.Join(",",
                Csv(x.PrmVoucherCode), Csv(x.PrmVoucherName), Csv(x.CreateDTimeUTC),
                Csv(x.EffDateStart), Csv(effEnd), Csv(fs), Csv(x.PrmVoucherStatus),
                Csv(x.FinishDTimeUTC), Csv(x.FinishBy), Csv(x.QtyDayLimitFDlvDate.ToString())));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Prm_VoucherNewCar_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }
}

public class PrmVoucherNewCarSearchReq
{
    public string? KeyWord { get; set; }
    public string? PrmVoucherCode { get; set; }
    public string? PrmVoucherName { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public string? PrmVoucherStatus { get; set; }
    public string? CreateDTimeUTCFrom { get; set; }
    public string? CreateDTimeUTCTo { get; set; }
    public string? FlagShow { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 10;
}

public class PrmVoucherNewCarMasterInput
{
    public string? PrmVoucherCode { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? PrmVoucherName { get; set; }
    public double? QtyDayLimitFDlvDate { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public double? ValidityPeriod { get; set; }
    public string? FlagAllModel { get; set; }
    public double? PointVoucherAllModel { get; set; }
    public double? PointUseLimitAllModel { get; set; }
    public string? Remark { get; set; }
}

public class PrmVoucherNewCarDtlInput
{
    public int Idx { get; set; }
    public double PointVoucher { get; set; }
    public double PointUseLimit { get; set; }
    public string? Remark { get; set; }
}

public class PrmVoucherNewCarSpecInput
{
    public int Idx { get; set; }
    public string? ModelCode { get; set; }
}

public class PrmVoucherNewCarSaveReq
{
    public string? FlagIsDelete { get; set; }
    public string? WAUserCode { get; set; }
    public PrmVoucherNewCarMasterInput? Prm_VoucherNewCar { get; set; }
    public List<PrmVoucherNewCarDtlInput>? Lst_Prm_VoucherNewCarDtl { get; set; }
    public List<PrmVoucherNewCarSpecInput>? Lst_Prm_VoucherNewCarSpec { get; set; }
}

public class PrmVoucherActionReq
{
    public string? PrmVoucherCode { get; set; }
    public string? Remark { get; set; }
    public string? WAUserCode { get; set; }
}
