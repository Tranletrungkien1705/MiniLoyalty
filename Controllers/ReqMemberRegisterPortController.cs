using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 ReqMemberRegisterController.cs &amp; Member.cs — Req_MemberRegister
/// (Search, Get, GetByReqMemberRegisterCodeSys, GetByReqMemberRegisterCode, Save, Approve, ApproveOld, Cancel, Reject, Finish, SyncCarSV, Export).
/// </summary>
[Authorize]
public class ReqMemberRegisterController(AppDbContext db) : ControllerBase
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

    private async Task<List<object>> EnrichRequestsAsync(List<ReqMemberRegisterEntity> rows)
    {
        var sysCodes = rows.Select(r => r.ReqMemberRegisterCodeSys).ToList();
        var dlCodes = rows.Select(r => r.DLCodeRegis).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();

        var members = await db.CrdMembers.AsNoTracking()
            .Where(m => m.ReqMemberRegisterCodeSys != null && sysCodes.Contains(m.ReqMemberRegisterCodeSys))
            .GroupBy(m => m.ReqMemberRegisterCodeSys!)
            .ToDictionaryAsync(g => g.Key, g => g.First());

        var dealers = await db.MstDealerCps.AsNoTracking()
            .Where(d => dlCodes.Contains(d.DLCPCode))
            .ToDictionaryAsync(d => d.DLCPCode, d => d.DLCPName);

        return rows.Select(x =>
        {
            members.TryGetValue(x.ReqMemberRegisterCodeSys, out var cm);
            dealers.TryGetValue(x.DLCodeRegis, out var dlName);
            return (object)new
            {
                x.ReqMemberRegisterCodeSys,
                x.NetworkID,
                x.OrgID,
                x.ReqMemberRegisterCode,
                x.ReqMemberRegisterCodeOS,
                x.DLCodeRegis,
                x.RegisterDate,
                x.VIN,
                x.CarNo,
                x.TradeMarkName,
                x.ModelName,
                x.CustomerName,
                x.CustomerPhoneNo,
                x.CustomerDateOfBirth,
                x.CustomerIDNo,
                x.CustomerEmail,
                x.CustomerAddress,
                x.GenderCode,
                x.GenderName,
                x.ProvinceCode,
                x.ProvinceName,
                x.DistrictCode,
                x.DistrictName,
                x.MemberNoIntro,
                x.FlagIsSyncDMS,
                x.SyncDMSDTime,
                x.SyncDMSBy,
                x.SyncDMSError,
                x.CreateDTimeUTC,
                x.CreateBy,
                x.LUDTimeUTC,
                x.LUBy,
                x.ApproveDTimeUTC,
                x.ApproveBy,
                x.CancelDTimeUTC,
                x.CancelBy,
                x.RejectDTimeUTC,
                x.RejectBy,
                x.FinishDTimeUTC,
                x.FinishBy,
                x.ReqMemberRegisterStatus,
                x.Remark,
                x.LogLUDTimeUTC,
                x.LogLUBy,
                cm_RegisFinishDTimeUTC = cm?.RegisFinishDTimeUTC,
                mdcp_DLCPCode = string.IsNullOrWhiteSpace(x.DLCodeRegis) ? null : x.DLCodeRegis,
                mdcp_DLCPName = dlName,
                mpv_ProvinceName = x.ProvinceName,
                mdt_DistrictName = x.DistrictName
            };
        }).ToList();
    }

    private IQueryable<ReqMemberRegisterEntity> ApplyFilter(ReqMemberRegisterSearchReq req)
    {
        var q = db.ReqMemberRegisters.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.ReqMemberRegisterCodeSys))
        {
            var v = req.ReqMemberRegisterCodeSys.Trim();
            q = q.Where(x => x.ReqMemberRegisterCodeSys == v);
        }
        if (!string.IsNullOrWhiteSpace(req.ReqMemberRegisterCode))
        {
            var v = req.ReqMemberRegisterCode.Trim();
            q = q.Where(x => x.ReqMemberRegisterCode == v);
        }
        if (!string.IsNullOrWhiteSpace(req.RegisterDateFrom))
        {
            var v = req.RegisterDateFrom.Trim();
            q = q.Where(x => string.Compare(x.RegisterDate, v) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.RegisterDateTo))
        {
            var v = req.RegisterDateTo.Trim();
            q = q.Where(x => string.Compare(x.RegisterDate, v) <= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.DLCodeRegis))
        {
            var v = req.DLCodeRegis.Trim();
            q = q.Where(x => x.DLCodeRegis == v);
        }
        if (!string.IsNullOrWhiteSpace(req.CarNo))
        {
            var v = req.CarNo.Trim();
            q = q.Where(x => x.CarNo == v);
        }
        if (!string.IsNullOrWhiteSpace(req.VIN))
        {
            var v = req.VIN.Trim();
            q = q.Where(x => x.VIN == v);
        }
        if (!string.IsNullOrWhiteSpace(req.ReqMemberRegisterStatus))
        {
            var v = req.ReqMemberRegisterStatus.Trim();
            q = q.Where(x => x.ReqMemberRegisterStatus == v);
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerPhoneNo))
        {
            var pat = LikePat(req.CustomerPhoneNo);
            q = q.Where(x => x.CustomerPhoneNo != null && EF.Functions.Like(x.CustomerPhoneNo.ToLower(), pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerName))
        {
            var pat = LikePat(req.CustomerName);
            var patRaw = $"%{req.CustomerName.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x => x.CustomerName != null && (
                EF.Functions.Like(x.CustomerName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CustomerName, patRaw, "\\")));
        }

        return q;
    }

    // =========================================================================
    // 1. Search / Get / GetByReqMemberRegisterCodeSys / GetByReqMemberRegisterCode
    // =========================================================================
    [HttpPost("/api/req-member-register/get"), HttpGet("/api/req-member-register/get"),
     HttpPost("/ReqMemberRegister/WA_Req_MemberRegister_Get")]
    public async Task<IActionResult> Get([FromBody] ReqMemberRegisterSearchReq? body = null, [FromQuery] ReqMemberRegisterSearchReq? query = null)
    {
        var req = body ?? query ?? new ReqMemberRegisterSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyFilter(req);
        var myCount = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreateDTimeUTC)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var enriched = await EnrichRequestsAsync(rows);

        var sysCodes = rows.Select(r => r.ReqMemberRegisterCodeSys).ToList();
        var idFiles = await db.ReqMemberRegisterIdAttachFiles.AsNoTracking().Where(f => sysCodes.Contains(f.ReqMemberRegisterCodeSys)).ToListAsync();
        var vehFiles = await db.ReqMemberRegisterVehicleAttachFiles.AsNoTracking().Where(f => sysCodes.Contains(f.ReqMemberRegisterCodeSys)).ToListAsync();
        var attFiles = await db.ReqMemberRegisterAttachFiles.AsNoTracking().Where(f => sysCodes.Contains(f.ReqMemberRegisterCodeSys)).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 ReqMemberRegisterController.cs::WA_Req_MemberRegister_Get — Req_MemberRegister",
            MySummaryTable = new { MyCount = myCount },
            Lst_Req_MemberRegister = enriched,
            Lst_Req_MemberRegisterIDAttachFile = idFiles,
            Lst_Req_MemberRegisterVehicleAttachFile = vehFiles,
            Lst_Req_MemberRegisterAttachFile = attFiles
        });
    }

    [HttpGet("/api/req-member-register/search"), HttpPost("/api/req-member-register/search"),
     HttpGet("/ReqMemberRegister/Search"), HttpPost("/ReqMemberRegister/Search")]
    public async Task<IActionResult> Search([FromQuery] ReqMemberRegisterSearchReq? query = null, [FromBody] ReqMemberRegisterSearchReq? body = null)
    {
        var req = body ?? query ?? new ReqMemberRegisterSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 10 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyFilter(req);
        var itemCount = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.CreateDTimeUTC)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = itemCount == 0 ? 0 : (int)Math.Ceiling((double)itemCount / pageSize);
        var enriched = await EnrichRequestsAsync(rows);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 ReqMemberRegisterController.cs::Search — Req_MemberRegister",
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

    [HttpGet("/api/req-member-register/by-code-sys"),
     HttpGet("/ReqMemberRegister/GetByReqMemberRegisterCodeSys"), HttpPost("/ReqMemberRegister/GetByReqMemberRegisterCodeSys")]
    public async Task<IActionResult> GetByReqMemberRegisterCodeSys([FromQuery] string? ReqMemberRegisterCodeSys = null)
    {
        var code = (ReqMemberRegisterCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_ReqMemberRegisterCodeSys", Message = "Thiếu ReqMemberRegisterCodeSys." });

        var entity = await db.ReqMemberRegisters.AsNoTracking().FirstOrDefaultAsync(x => x.ReqMemberRegisterCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_MemberRegisterNotFound, Message = $"Không tìm thấy yêu cầu: {code}" });

        var enriched = await EnrichRequestsAsync([entity]);
        var idFiles = await db.ReqMemberRegisterIdAttachFiles.AsNoTracking().Where(f => f.ReqMemberRegisterCodeSys == code).OrderBy(f => f.Idx).ToListAsync();
        var vehFiles = await db.ReqMemberRegisterVehicleAttachFiles.AsNoTracking().Where(f => f.ReqMemberRegisterCodeSys == code).OrderBy(f => f.Idx).ToListAsync();
        var attFiles = await db.ReqMemberRegisterAttachFiles.AsNoTracking().Where(f => f.ReqMemberRegisterCodeSys == code).OrderBy(f => f.Idx).ToListAsync();

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Req_MemberRegister = enriched[0],
                Lst_Req_MemberRegisterIDAttachFile = idFiles,
                Lst_Req_MemberRegisterVehicleAttachFile = vehFiles,
                Lst_Req_MemberRegisterAttachFile = attFiles
            }
        });
    }

    [HttpGet("/api/req-member-register/by-code"),
     HttpGet("/ReqMemberRegister/GetByReqMemberRegisterCode"), HttpPost("/ReqMemberRegister/GetByReqMemberRegisterCode")]
    public async Task<IActionResult> GetByReqMemberRegisterCode([FromQuery] string? ReqMemberRegisterCode = null)
    {
        var code = (ReqMemberRegisterCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return Ok(new
            {
                Success = true,
                Data = new
                {
                    Req_MemberRegister = (object?)null,
                    Lst_Req_MemberRegisterIDAttachFile = Array.Empty<object>(),
                    Lst_Req_MemberRegisterVehicleAttachFile = Array.Empty<object>(),
                    Lst_Req_MemberRegisterAttachFile = Array.Empty<object>()
                }
            });

        var entity = await db.ReqMemberRegisters.AsNoTracking().FirstOrDefaultAsync(x => x.ReqMemberRegisterCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_MemberRegisterNotFound, Message = $"Không tìm thấy yêu cầu: {code}" });

        var enriched = await EnrichRequestsAsync([entity]);
        var sys = entity.ReqMemberRegisterCodeSys;
        var idFiles = await db.ReqMemberRegisterIdAttachFiles.AsNoTracking().Where(f => f.ReqMemberRegisterCodeSys == sys).OrderBy(f => f.Idx).ToListAsync();
        var vehFiles = await db.ReqMemberRegisterVehicleAttachFiles.AsNoTracking().Where(f => f.ReqMemberRegisterCodeSys == sys).OrderBy(f => f.Idx).ToListAsync();
        var attFiles = await db.ReqMemberRegisterAttachFiles.AsNoTracking().Where(f => f.ReqMemberRegisterCodeSys == sys).OrderBy(f => f.Idx).ToListAsync();

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Req_MemberRegister = enriched[0],
                Lst_Req_MemberRegisterIDAttachFile = idFiles,
                Lst_Req_MemberRegisterVehicleAttachFile = vehFiles,
                Lst_Req_MemberRegisterAttachFile = attFiles
            }
        });
    }

    // =========================================================================
    // 2. Save (Upsert PENDING hoặc xóa khi FlagIsDelete == "1" — Member.cs:1179)
    // =========================================================================
    [HttpPost("/api/req-member-register/save"), HttpPost("/ReqMemberRegister/WA_Req_MemberRegister_Save"), HttpPost("/ReqMemberRegister/Save")]
    public async Task<IActionResult> Save([FromBody] ReqMemberRegisterSaveReq? req)
    {
        var hdr = req?.Req_MemberRegister;
        if (hdr == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_Save_InvalidReqMemberRegisterCodeSys, Message = "Thiếu dữ liệu Req_MemberRegister." });

        var now = NowUtc();
        var actor = Actor(req?.WAUserCode);
        var sysCode = string.IsNullOrWhiteSpace(hdr.ReqMemberRegisterCodeSys)
            ? $"RQMEM.{DateTime.UtcNow:yyyyMMddHHmmss}.{Random.Shared.Next(100, 999)}"
            : hdr.ReqMemberRegisterCodeSys.Trim();

        var existing = await db.ReqMemberRegisters.FirstOrDefaultAsync(x => x.ReqMemberRegisterCodeSys == sysCode);
        if (req?.FlagIsDelete == "1")
        {
            if (existing == null) return Ok(new { Success = true, DeletedCodeSys = sysCode });
            if (!string.Equals(existing.ReqMemberRegisterStatus, LoyaltyConst.ReqMemberRegisterStatus.Pending, StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_Save_InvalidReqMemberRegisterStatus, Message = "Chỉ được xóa yêu cầu ở trạng thái PENDING." });

            db.ReqMemberRegisterIdAttachFiles.RemoveRange(await db.ReqMemberRegisterIdAttachFiles.Where(f => f.ReqMemberRegisterCodeSys == sysCode).ToListAsync());
            db.ReqMemberRegisterVehicleAttachFiles.RemoveRange(await db.ReqMemberRegisterVehicleAttachFiles.Where(f => f.ReqMemberRegisterCodeSys == sysCode).ToListAsync());
            db.ReqMemberRegisterAttachFiles.RemoveRange(await db.ReqMemberRegisterAttachFiles.Where(f => f.ReqMemberRegisterCodeSys == sysCode).ToListAsync());
            db.ReqMemberRegisters.Remove(existing);
            await db.SaveChangesAsync();
            return Ok(new { Success = true, DeletedCodeSys = sysCode });
        }

        if (existing != null && !string.Equals(existing.ReqMemberRegisterStatus, LoyaltyConst.ReqMemberRegisterStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_Save_InvalidReqMemberRegisterStatus, Message = $"Trạng thái hiện tại {existing.ReqMemberRegisterStatus} không cho phép sửa (yêu cầu PENDING)." });

        var codeOS = (hdr.ReqMemberRegisterCodeOS ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(codeOS))
        {
            var dupOs = await db.ReqMemberRegisters.AnyAsync(x => x.ReqMemberRegisterCodeSys != sysCode && x.ReqMemberRegisterCodeOS == codeOS);
            if (dupOs)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_MemberRegisterExist, Message = $"ReqMemberRegisterCodeOS {codeOS} đã tồn tại." });
        }

        var netId = string.IsNullOrWhiteSpace(hdr.NetworkID) ? "3253935000" : hdr.NetworkID.Trim();
        var orgId = string.IsNullOrWhiteSpace(hdr.OrgID) ? "3253935001" : hdr.OrgID.Trim();

        if (existing == null)
        {
            existing = new ReqMemberRegisterEntity
            {
                ReqMemberRegisterCodeSys = sysCode,
                NetworkID = netId,
                OrgID = orgId,
                ReqMemberRegisterCode = string.IsNullOrWhiteSpace(hdr.ReqMemberRegisterCode) ? sysCode : hdr.ReqMemberRegisterCode.Trim(),
                ReqMemberRegisterCodeOS = codeOS,
                DLCodeRegis = (hdr.DLCodeRegis ?? "").Trim(),
                RegisterDate = string.IsNullOrWhiteSpace(hdr.RegisterDate) ? DateTime.UtcNow.ToString("yyyy-MM-dd") : hdr.RegisterDate.Trim(),
                VIN = (hdr.VIN ?? "").Trim(),
                CarNo = (hdr.CarNo ?? "").Trim(),
                TradeMarkName = hdr.TradeMarkName?.Trim(),
                ModelName = hdr.ModelName?.Trim(),
                CustomerName = hdr.CustomerName?.Trim(),
                CustomerPhoneNo = hdr.CustomerPhoneNo?.Trim(),
                CustomerDateOfBirth = hdr.CustomerDateOfBirth?.Trim(),
                CustomerIDNo = hdr.CustomerIDNo?.Trim(),
                CustomerEmail = hdr.CustomerEmail?.Trim(),
                CustomerAddress = hdr.CustomerAddress?.Trim(),
                GenderCode = hdr.GenderCode?.Trim(),
                GenderName = hdr.GenderName?.Trim(),
                ProvinceCode = hdr.ProvinceCode?.Trim(),
                ProvinceName = hdr.ProvinceName?.Trim(),
                DistrictCode = hdr.DistrictCode?.Trim(),
                DistrictName = hdr.DistrictName?.Trim(),
                MemberNoIntro = hdr.MemberNoIntro?.Trim(),
                FlagIsSyncDMS = "0",
                CreateDTimeUTC = now,
                CreateBy = actor,
                LUDTimeUTC = now,
                LUBy = actor,
                ReqMemberRegisterStatus = LoyaltyConst.ReqMemberRegisterStatus.Pending,
                Remark = hdr.Remark?.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.ReqMemberRegisters.Add(existing);
        }
        else
        {
            if (hdr.DLCodeRegis != null) existing.DLCodeRegis = hdr.DLCodeRegis.Trim();
            if (hdr.VIN != null) existing.VIN = hdr.VIN.Trim();
            if (hdr.CarNo != null) existing.CarNo = hdr.CarNo.Trim();
            if (hdr.TradeMarkName != null) existing.TradeMarkName = hdr.TradeMarkName.Trim();
            if (hdr.ModelName != null) existing.ModelName = hdr.ModelName.Trim();
            if (hdr.CustomerName != null) existing.CustomerName = hdr.CustomerName.Trim();
            if (hdr.CustomerPhoneNo != null) existing.CustomerPhoneNo = hdr.CustomerPhoneNo.Trim();
            if (hdr.CustomerDateOfBirth != null) existing.CustomerDateOfBirth = hdr.CustomerDateOfBirth.Trim();
            if (hdr.CustomerIDNo != null) existing.CustomerIDNo = hdr.CustomerIDNo.Trim();
            if (hdr.CustomerEmail != null) existing.CustomerEmail = hdr.CustomerEmail.Trim();
            if (hdr.CustomerAddress != null) existing.CustomerAddress = hdr.CustomerAddress.Trim();
            if (hdr.GenderCode != null) existing.GenderCode = hdr.GenderCode.Trim();
            if (hdr.GenderName != null) existing.GenderName = hdr.GenderName.Trim();
            if (hdr.ProvinceCode != null) existing.ProvinceCode = hdr.ProvinceCode.Trim();
            if (hdr.ProvinceName != null) existing.ProvinceName = hdr.ProvinceName.Trim();
            if (hdr.DistrictCode != null) existing.DistrictCode = hdr.DistrictCode.Trim();
            if (hdr.DistrictName != null) existing.DistrictName = hdr.DistrictName.Trim();
            if (hdr.MemberNoIntro != null) existing.MemberNoIntro = hdr.MemberNoIntro.Trim();
            if (hdr.Remark != null) existing.Remark = hdr.Remark.Trim();
            existing.LUDTimeUTC = now;
            existing.LUBy = actor;
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;
        }

        if (req?.Lst_Req_MemberRegisterIDAttachFile != null)
        {
            db.ReqMemberRegisterIdAttachFiles.RemoveRange(await db.ReqMemberRegisterIdAttachFiles.Where(f => f.ReqMemberRegisterCodeSys == sysCode).ToListAsync());
            int idx = 0;
            foreach (var f in req.Lst_Req_MemberRegisterIDAttachFile)
            {
                idx++;
                var path = f.FilePath?.Trim() ?? "";
                db.ReqMemberRegisterIdAttachFiles.Add(new ReqMemberRegisterIdAttachFileEntity
                {
                    ReqMemberRegisterCodeSys = sysCode, Idx = idx, NetworkID = netId, OrgID = orgId,
                    FileType = string.IsNullOrWhiteSpace(f.FileType) ? Path.GetExtension(path).TrimStart('.').ToLowerInvariant() : f.FileType.Trim(),
                    FileName = string.IsNullOrWhiteSpace(f.FileName) ? Path.GetFileName(path) : f.FileName.Trim(),
                    FilePath = path, LogLUDTimeUTC = now, LogLUBy = actor
                });
            }
        }
        if (req?.Lst_Req_MemberRegisterVehicleAttachFile != null)
        {
            db.ReqMemberRegisterVehicleAttachFiles.RemoveRange(await db.ReqMemberRegisterVehicleAttachFiles.Where(f => f.ReqMemberRegisterCodeSys == sysCode).ToListAsync());
            int idx = 0;
            foreach (var f in req.Lst_Req_MemberRegisterVehicleAttachFile)
            {
                idx++;
                var path = f.FilePath?.Trim() ?? "";
                db.ReqMemberRegisterVehicleAttachFiles.Add(new ReqMemberRegisterVehicleAttachFileEntity
                {
                    ReqMemberRegisterCodeSys = sysCode, Idx = idx, NetworkID = netId, OrgID = orgId,
                    FileType = string.IsNullOrWhiteSpace(f.FileType) ? Path.GetExtension(path).TrimStart('.').ToLowerInvariant() : f.FileType.Trim(),
                    FileName = string.IsNullOrWhiteSpace(f.FileName) ? Path.GetFileName(path) : f.FileName.Trim(),
                    FilePath = path, LogLUDTimeUTC = now, LogLUBy = actor
                });
            }
        }
        if (req?.Lst_Req_MemberRegisterAttachFile != null)
        {
            db.ReqMemberRegisterAttachFiles.RemoveRange(await db.ReqMemberRegisterAttachFiles.Where(f => f.ReqMemberRegisterCodeSys == sysCode).ToListAsync());
            int idx = 0;
            foreach (var f in req.Lst_Req_MemberRegisterAttachFile)
            {
                idx++;
                var path = f.FilePath?.Trim() ?? "";
                db.ReqMemberRegisterAttachFiles.Add(new ReqMemberRegisterAttachFileEntity
                {
                    ReqMemberRegisterCodeSys = sysCode, Idx = idx, NetworkID = netId, OrgID = orgId,
                    FileType = string.IsNullOrWhiteSpace(f.FileType) ? Path.GetExtension(path).TrimStart('.').ToLowerInvariant() : f.FileType.Trim(),
                    FileName = string.IsNullOrWhiteSpace(f.FileName) ? Path.GetFileName(path) : f.FileName.Trim(),
                    FilePath = path, LogLUDTimeUTC = now, LogLUBy = actor
                });
            }
        }

        await db.SaveChangesAsync();
        var enriched = await EnrichRequestsAsync([existing]);
        return Ok(new { Success = true, Data = enriched[0] });
    }

    // =========================================================================
    // 3. Approve / ApproveOld (PENDING -> APPROVE, guard Crd_Member trùng xe active)
    // =========================================================================
    [HttpPost("/api/req-member-register/approve"), HttpPost("/ReqMemberRegister/WA_Req_MemberRegister_Appr"),
     HttpPost("/ReqMemberRegister/Approve"), HttpPost("/ReqMemberRegister/ApproveOld")]
    public async Task<IActionResult> Approve([FromBody] ReqMemberRegisterActionReq? body = null, [FromQuery] string? ReqMemberRegisterCodeSys = null, [FromQuery] string? Remark = null)
    {
        var code = (body?.Req_MemberRegister?.ReqMemberRegisterCodeSys ?? body?.ReqMemberRegisterCodeSys ?? ReqMemberRegisterCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_ReqMemberRegisterCodeSys", Message = "Thiếu ReqMemberRegisterCodeSys." });

        var entity = await db.ReqMemberRegisters.FirstOrDefaultAsync(x => x.ReqMemberRegisterCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_MemberRegisterNotFound, Message = $"Không tìm thấy yêu cầu: {code}" });
        if (!string.Equals(entity.ReqMemberRegisterStatus, LoyaltyConst.ReqMemberRegisterStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_ReqMemberRegisterStatusNotMatched, Message = $"Trạng thái {entity.ReqMemberRegisterStatus} không thể duyệt (yêu cầu PENDING)." });

        // Guard Member.cs:2270-2299 — kiểm tra Crd_Member active trùng CarNo hoặc VIN
        var activeConflict = await db.CrdMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve &&
                ((!string.IsNullOrEmpty(entity.CarNo) && m.CarNo == entity.CarNo) ||
                 (!string.IsNullOrEmpty(entity.VIN) && m.VIN == entity.VIN)));
        if (activeConflict != null)
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Req_MemberRegister_Appr_InvalidMemberExist,
                Message = $"Xe ({entity.CarNo} / {entity.VIN}) đã thuộc hội viên active {activeConflict.MemberNo}."
            });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.ReqMemberRegisterStatus = LoyaltyConst.ReqMemberRegisterStatus.Approve;
        entity.ApproveDTimeUTC = now;
        entity.ApproveBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;
        var remark = body?.Req_MemberRegister?.Remark ?? body?.Remark ?? Remark;
        if (remark != null) entity.Remark = remark.Trim();

        await SaveAttachFilesAsync(code, entity, body?.Lst_Req_MemberRegisterAttachFile, now, actor);

        await db.SaveChangesAsync();
        var enriched = await EnrichRequestsAsync([entity]);
        return Ok(new { Success = true, Data = enriched[0] });
    }

    private async Task SaveAttachFilesAsync(string code, ReqMemberRegisterEntity entity, List<ReqAttachFileInput>? files, string now, string actor)
    {
        if (files == null) return;
        db.ReqMemberRegisterAttachFiles.RemoveRange(await db.ReqMemberRegisterAttachFiles.Where(f => f.ReqMemberRegisterCodeSys == code).ToListAsync());
        int idx = 0;
        foreach (var f in files)
        {
            idx++;
            var path = f.FilePath?.Trim() ?? "";
            db.ReqMemberRegisterAttachFiles.Add(new ReqMemberRegisterAttachFileEntity
            {
                ReqMemberRegisterCodeSys = code,
                Idx = f.Idx > 0 ? f.Idx : idx,
                NetworkID = entity.NetworkID,
                OrgID = entity.OrgID,
                FileType = string.IsNullOrWhiteSpace(f.FileType) ? Path.GetExtension(path).TrimStart('.').ToLowerInvariant() : f.FileType.Trim(),
                FileName = string.IsNullOrWhiteSpace(f.FileName) ? Path.GetFileName(path) : f.FileName.Trim(),
                FilePath = path,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }
    }

    // =========================================================================
    // 4. Cancel (PENDING -> CANCEL, bắt buộc Remark — Member.cs:3151)
    // =========================================================================
    [HttpPost("/api/req-member-register/cancel"), HttpPost("/ReqMemberRegister/WA_Req_MemberRegister_Cancel"), HttpPost("/ReqMemberRegister/Cancel")]
    public async Task<IActionResult> Cancel([FromBody] ReqMemberRegisterActionReq? body = null)
    {
        var code = (body?.Req_MemberRegister?.ReqMemberRegisterCodeSys ?? body?.ReqMemberRegisterCodeSys ?? "").Trim();
        var remark = (body?.Req_MemberRegister?.Remark ?? body?.Remark ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_ReqMemberRegisterCodeSys", Message = "Thiếu ReqMemberRegisterCodeSys." });

        var entity = await db.ReqMemberRegisters.FirstOrDefaultAsync(x => x.ReqMemberRegisterCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_MemberRegisterNotFound, Message = $"Không tìm thấy yêu cầu: {code}" });
        if (!string.Equals(entity.ReqMemberRegisterStatus, LoyaltyConst.ReqMemberRegisterStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_ReqMemberRegisterStatusNotMatched, Message = $"Trạng thái {entity.ReqMemberRegisterStatus} không thể hủy (yêu cầu PENDING)." });
        if (string.IsNullOrWhiteSpace(remark))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_Cancel_InvalidRemark, Message = "Lý do hủy (Remark) không được trống." });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.ReqMemberRegisterStatus = LoyaltyConst.ReqMemberRegisterStatus.Cancel;
        entity.CancelDTimeUTC = now;
        entity.CancelBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        entity.Remark = remark;
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;
        await SaveAttachFilesAsync(code, entity, body?.Lst_Req_MemberRegisterAttachFile, now, actor);
        await db.SaveChangesAsync();

        var enriched = await EnrichRequestsAsync([entity]);
        return Ok(new { Success = true, Data = enriched[0] });
    }

    // =========================================================================
    // 5. Reject (APPROVE -> REJECT, bắt buộc Remark — Member.cs:5600)
    // =========================================================================
    [HttpPost("/api/req-member-register/reject"), HttpPost("/ReqMemberRegister/WA_Req_MemberRegister_Reject"), HttpPost("/ReqMemberRegister/Reject")]
    public async Task<IActionResult> Reject([FromBody] ReqMemberRegisterActionReq? body = null)
    {
        var code = (body?.Req_MemberRegister?.ReqMemberRegisterCodeSys ?? body?.ReqMemberRegisterCodeSys ?? "").Trim();
        var remark = (body?.Req_MemberRegister?.Remark ?? body?.Remark ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_ReqMemberRegisterCodeSys", Message = "Thiếu ReqMemberRegisterCodeSys." });

        var entity = await db.ReqMemberRegisters.FirstOrDefaultAsync(x => x.ReqMemberRegisterCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_MemberRegisterNotFound, Message = $"Không tìm thấy yêu cầu: {code}" });
        if (!string.Equals(entity.ReqMemberRegisterStatus, LoyaltyConst.ReqMemberRegisterStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_ReqMemberRegisterStatusNotMatched, Message = $"Trạng thái {entity.ReqMemberRegisterStatus} không thể từ chối (yêu cầu APPROVE)." });
        if (string.IsNullOrWhiteSpace(remark))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_Reject_InvalidRemark, Message = "Lý do từ chối (Remark) không được trống." });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.ReqMemberRegisterStatus = LoyaltyConst.ReqMemberRegisterStatus.Reject;
        entity.RejectDTimeUTC = now;
        entity.RejectBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        entity.Remark = remark;
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;
        await SaveAttachFilesAsync(code, entity, body?.Lst_Req_MemberRegisterAttachFile, now, actor);
        await db.SaveChangesAsync();

        var enriched = await EnrichRequestsAsync([entity]);
        return Ok(new { Success = true, Data = enriched[0] });
    }

    // =========================================================================
    // 6. Finish (APPROVE -> FINISH — Member.cs:3947)
    // =========================================================================
    [HttpPost("/api/req-member-register/finish"), HttpPost("/ReqMemberRegister/WA_Req_MemberRegister_Finish"), HttpPost("/ReqMemberRegister/Finish")]
    public async Task<IActionResult> Finish([FromBody] ReqMemberRegisterActionReq? body = null, [FromQuery] string? ReqMemberRegisterCodeSys = null)
    {
        var code = (body?.Req_MemberRegister?.ReqMemberRegisterCodeSys ?? body?.ReqMemberRegisterCodeSys ?? ReqMemberRegisterCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_ReqMemberRegisterCodeSys", Message = "Thiếu ReqMemberRegisterCodeSys." });

        var entity = await db.ReqMemberRegisters.FirstOrDefaultAsync(x => x.ReqMemberRegisterCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_MemberRegisterNotFound, Message = $"Không tìm thấy yêu cầu: {code}" });
        if (!string.Equals(entity.ReqMemberRegisterStatus, LoyaltyConst.ReqMemberRegisterStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_ReqMemberRegisterStatusNotMatched, Message = $"Trạng thái {entity.ReqMemberRegisterStatus} không thể hoàn tất (yêu cầu APPROVE)." });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.ReqMemberRegisterStatus = LoyaltyConst.ReqMemberRegisterStatus.Finish;
        entity.FinishDTimeUTC = now;
        entity.FinishBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        var remark = body?.Req_MemberRegister?.Remark ?? body?.Remark;
        if (remark != null) entity.Remark = remark.Trim();
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();

        var enriched = await EnrichRequestsAsync([entity]);
        return Ok(new { Success = true, Data = enriched[0] });
    }

    // =========================================================================
    // 7. SyncCarSV (APPROVE | FINISH -> FlagIsSyncDMS = "1" — Member.cs:4369)
    // =========================================================================
    [HttpPost("/api/req-member-register/sync-carsv"), HttpPost("/ReqMemberRegister/WA_Req_MemberRegister_SyncCarSV"), HttpPost("/ReqMemberRegister/SyncCarSV")]
    public async Task<IActionResult> SyncCarSV([FromBody] ReqMemberRegisterActionReq? body = null, [FromQuery] string? ReqMemberRegisterCodeSys = null)
    {
        var code = (body?.Req_MemberRegister?.ReqMemberRegisterCodeSys ?? body?.ReqMemberRegisterCodeSys ?? ReqMemberRegisterCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = "invalid_ReqMemberRegisterCodeSys", Message = "Thiếu ReqMemberRegisterCodeSys." });

        var entity = await db.ReqMemberRegisters.FirstOrDefaultAsync(x => x.ReqMemberRegisterCodeSys == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_MemberRegisterNotFound, Message = $"Không tìm thấy yêu cầu: {code}" });
        if (!string.Equals(entity.ReqMemberRegisterStatus, LoyaltyConst.ReqMemberRegisterStatus.Approve, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(entity.ReqMemberRegisterStatus, LoyaltyConst.ReqMemberRegisterStatus.Finish, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Req_MemberRegister_CheckDB_ReqMemberRegisterStatusNotMatched, Message = $"Chỉ đồng bộ CarSV khi APPROVE hoặc FINISH (hiện tại: {entity.ReqMemberRegisterStatus})." });

        var now = NowUtc();
        var actor = Actor(body?.WAUserCode);
        entity.FlagIsSyncDMS = "1";
        entity.SyncDMSDTime = now;
        entity.SyncDMSBy = actor;
        entity.SyncDMSError = null;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();

        var enriched = await EnrichRequestsAsync([entity]);
        return Ok(new { Success = true, Data = enriched[0] });
    }

    // =========================================================================
    // 8. Export CSV (15 cột chuẩn ReqMemberRegisterController.cs:613-641)
    // =========================================================================
    [HttpGet("/api/req-member-register/export"), HttpPost("/api/req-member-register/export"),
     HttpGet("/ReqMemberRegister/Export"), HttpPost("/ReqMemberRegister/Export")]
    public async Task<IActionResult> Export([FromQuery] ReqMemberRegisterSearchReq req)
    {
        var rows = await ApplyFilter(req).OrderByDescending(x => x.CreateDTimeUTC).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Mã lượt đăng ký,Đại lý đăng ký,Ngày HV đăng ký,Trạng thái yêu cầu,Trạng thái đồng bộ DMS,Biển số,Số khung,Tên Model,Tên khách hàng,MST/CCCD,Số điện thoại,Ngày sinh,Mã Giới tính,Tên Giới tính,Mã Tỉnh/TP,Tên Tỉnh/TP,Ghi chú");
        foreach (var x in rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(x.ReqMemberRegisterCodeSys), Csv(x.DLCodeRegis), Csv(x.RegisterDate),
                Csv(x.ReqMemberRegisterStatus), Csv(x.FlagIsSyncDMS), Csv(x.CarNo), Csv(x.VIN),
                Csv(x.ModelName), Csv(x.CustomerName), Csv(x.CustomerIDNo), Csv(x.CustomerPhoneNo),
                Csv(x.CustomerDateOfBirth), Csv(x.GenderCode), Csv(x.GenderName),
                Csv(x.ProvinceCode), Csv(x.ProvinceName), Csv(x.Remark)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Req_MemberRegister_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }
}

public class ReqMemberRegisterSearchReq
{
    public string? OrgID { get; set; }
    public string? ReqMemberRegisterCode { get; set; }
    public string? ReqMemberRegisterCodeSys { get; set; }
    public string? RegisterDateFrom { get; set; }
    public string? RegisterDateTo { get; set; }
    public string? DLCodeRegis { get; set; }
    public string? CustomerPhoneNo { get; set; }
    public string? CarNo { get; set; }
    public string? VIN { get; set; }
    public string? CustomerName { get; set; }
    public string? ReqMemberRegisterStatus { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 10;
}

public class ReqMemberRegisterInput
{
    public string? ReqMemberRegisterCodeSys { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? ReqMemberRegisterCode { get; set; }
    public string? ReqMemberRegisterCodeOS { get; set; }
    public string? DLCodeRegis { get; set; }
    public string? RegisterDate { get; set; }
    public string? VIN { get; set; }
    public string? CarNo { get; set; }
    public string? TradeMarkName { get; set; }
    public string? ModelName { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhoneNo { get; set; }
    public string? CustomerDateOfBirth { get; set; }
    public string? CustomerIDNo { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerAddress { get; set; }
    public string? GenderCode { get; set; }
    public string? GenderName { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? DistrictCode { get; set; }
    public string? DistrictName { get; set; }
    public string? MemberNoIntro { get; set; }
    public string? Remark { get; set; }
}

public class ReqAttachFileInput
{
    public int Idx { get; set; }
    public string? FileType { get; set; }
    public string? FileName { get; set; }
    public string? FilePath { get; set; }
}

public class ReqMemberRegisterSaveReq
{
    public string? FlagIsDelete { get; set; }
    public string? WAUserCode { get; set; }
    public ReqMemberRegisterInput? Req_MemberRegister { get; set; }
    public List<ReqAttachFileInput>? Lst_Req_MemberRegisterIDAttachFile { get; set; }
    public List<ReqAttachFileInput>? Lst_Req_MemberRegisterVehicleAttachFile { get; set; }
    public List<ReqAttachFileInput>? Lst_Req_MemberRegisterAttachFile { get; set; }
}

public class ReqMemberRegisterActionReq
{
    public string? ReqMemberRegisterCodeSys { get; set; }
    public string? Remark { get; set; }
    public string? WAUserCode { get; set; }
    public ReqMemberRegisterInput? Req_MemberRegister { get; set; }
    public List<ReqAttachFileInput>? Lst_Req_MemberRegisterAttachFile { get; set; }
}
