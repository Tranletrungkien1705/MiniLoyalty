using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Crd_MemberChangeInfoController.cs — Crd_MemberChangeInfo, Crd_MemberChangeInfoDtl, Crd_MemberColumnChange
/// (đủ 12 actions: Search, GetCountNewRequest, GetByRequestNo, GetHistoryByMember, GetMemberColumnChange,
/// Save, Add, Delete, Reject, Approve, Finish + side-effect cập nhật Crd_Member, Export).
/// </summary>
[Authorize]
public class CrdMemberChangeInfoController(AppDbContext db) : ControllerBase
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

    private static string? NormFrom(string? d)
    {
        if (string.IsNullOrWhiteSpace(d)) return null;
        var s = d.Trim();
        return s.Length == 10 ? s + " 00:00:00" : s;
    }

    private static string? NormTo(string? d)
    {
        if (string.IsNullOrWhiteSpace(d)) return null;
        var s = d.Trim();
        return s.Length == 10 ? s + " 23:59:59" : s;
    }

    private static string? UtcToLocalStr(string? utcStr, double offsetHours = 7)
    {
        if (string.IsNullOrWhiteSpace(utcStr)) return utcStr;
        if (DateTime.TryParseExact(utcStr.Trim(), ["yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt.AddHours(offsetHours).ToString("yyyy-MM-dd HH:mm:ss");
        return utcStr;
    }

    private async Task<IQueryable<CrdMemberChangeInfoEntity>> BuildSearchQueryAsync(
        string? dlcpCode, string? memberNo, string? createFrom, string? createTo,
        string? requestNo, string? requestStatus, string? carNo, string? finishFrom, string? finishTo)
    {
        var q = db.CrdMemberChangeInfos.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            q = q.Where(x => x.DLCodeRequest == dl);
        }
        if (!string.IsNullOrWhiteSpace(memberNo))
        {
            var mn = memberNo.Trim();
            q = q.Where(x => x.MemberNo == mn);
        }
        if (!string.IsNullOrWhiteSpace(requestNo))
        {
            var rn = requestNo.Trim();
            q = q.Where(x => x.RequestNo == rn);
        }
        if (!string.IsNullOrWhiteSpace(requestStatus))
        {
            var statuses = requestStatus.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (statuses.Length > 0)
                q = q.Where(x => statuses.Contains(x.RequestStatus));
        }
        var cFrom = NormFrom(createFrom);
        if (!string.IsNullOrWhiteSpace(cFrom))
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, cFrom) >= 0);
        var cTo = NormTo(createTo);
        if (!string.IsNullOrWhiteSpace(cTo))
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, cTo) <= 0);

        var fFrom = NormFrom(finishFrom);
        if (!string.IsNullOrWhiteSpace(fFrom))
            q = q.Where(x => x.FinishDTimeUTC != null && string.Compare(x.FinishDTimeUTC, fFrom) >= 0);
        var fTo = NormTo(finishTo);
        if (!string.IsNullOrWhiteSpace(fTo))
            q = q.Where(x => x.FinishDTimeUTC != null && string.Compare(x.FinishDTimeUTC, fTo) <= 0);

        if (!string.IsNullOrWhiteSpace(carNo))
        {
            var cn = carNo.Trim();
            var matchedMembers = await db.CrdMembers.AsNoTracking()
                .Where(m => m.CarNo == cn)
                .Select(m => m.MemberNo)
                .ToListAsync();
            q = q.Where(x => matchedMembers.Contains(x.MemberNo));
        }

        return q;
    }

    private async Task<List<MemberChangeInfoViewDto>> ProjectRequestsAsync(List<CrdMemberChangeInfoEntity> list)
    {
        if (list.Count == 0) return [];
        var memberNos = list.Select(x => x.MemberNo).Distinct().ToList();
        var members = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);

        return list.Select(x =>
        {
            members.TryGetValue(x.MemberNo, out var cm);
            var approveDlDisplay = string.IsNullOrWhiteSpace(x.ApproveDLCode) ? "HTV" : $"HTV,{x.ApproveDLCode}";
            return new MemberChangeInfoViewDto
            {
                RequestNo = x.RequestNo,
                NetworkID = x.NetworkID,
                OrgID = x.OrgID,
                MemberNo = x.MemberNo,
                DLCodeRequest = x.DLCodeRequest,
                RequestType = x.RequestType,
                RequestStatus = x.RequestStatus,
                Remark = x.Remark,
                RemarkHTV = x.RemarkHTV,
                AttachFilePath = x.AttachFilePath,
                AttachFileName = x.AttachFileName,
                AttachFileSize = x.AttachFileSize,
                CreateDTimeUTC = UtcToLocalStr(x.CreateDTimeUTC) ?? "",
                CreateBy = x.CreateBy,
                LUDTimeUTC = UtcToLocalStr(x.LUDTimeUTC),
                LUBy = x.LUBy,
                ApproveDTimeUTC = UtcToLocalStr(x.ApproveDTimeUTC),
                ApproveBy = x.ApproveBy,
                FinishDTimeUTC = UtcToLocalStr(x.FinishDTimeUTC),
                FinishBy = x.FinishBy,
                RejectDTimeUTC = UtcToLocalStr(x.RejectDTimeUTC),
                RejectBy = x.RejectBy,
                ApproveDLCode = approveDlDisplay,
                FlagApproveAF = "1",
                cm_MemberName = cm?.MemberName,
                cm_CarNo = cm?.CarNo,
                cm_PhoneNo = cm?.PhoneNo,
                cm_VIN = cm?.VIN,
                cm_AmountEnd = cm?.AmountEnd,
                cm_CardTypeUse = cm?.CardTypeUse
            };
        }).ToList();
    }

    // =========================================================================
    // 1. Search (Crd_MemberChangeInfoController.cs:33)
    // =========================================================================
    [HttpGet("/api/crd-member-change-info/search"), HttpPost("/api/crd-member-change-info/search"),
     HttpGet("/Crd_MemberChangeInfo/Search"), HttpPost("/Crd_MemberChangeInfo/Search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? DLCPCode = null,
        [FromQuery] string? MemberNo = null,
        [FromQuery] string? CreateDTimeUTCFrom = null,
        [FromQuery] string? CreateDTimeUTCTo = null,
        [FromQuery] string? RequestNo = null,
        [FromQuery] string? RequestStatus = null,
        [FromQuery] string? CarNo = null,
        [FromQuery] string? FinishDTimeUTCFrom = null,
        [FromQuery] string? FinishDTimeUTCTo = null,
        [FromQuery] int Ft_PageIndex = 0,
        [FromQuery] int Ft_PageSize = 200)
    {
        var pageIndex = Math.Max(0, Ft_PageIndex);
        var pageSize = Ft_PageSize <= 0 ? 200 : Math.Min(Ft_PageSize, 500);
        var q = await BuildSearchQueryAsync(DLCPCode, MemberNo, CreateDTimeUTCFrom, CreateDTimeUTCTo, RequestNo, RequestStatus, CarNo, FinishDTimeUTCFrom, FinishDTimeUTCTo);
        var itemCount = await q.CountAsync();
        var raw = await q.OrderByDescending(x => x.CreateDTimeUTC).ThenByDescending(x => x.RequestNo)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var list = await ProjectRequestsAsync(raw);
        var pageCount = itemCount == 0 ? 0 : (int)Math.Ceiling((double)itemCount / pageSize);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberChangeInfoController.cs::Search — Crd_MemberChangeInfo",
            Data = new { PageIndex = pageIndex, PageSize = pageSize, ItemCount = itemCount, PageCount = pageCount, Lst_Crd_MemberChangeInfo = list }
        });
    }

    // =========================================================================
    // 2. GetCountNewRequest (Crd_MemberChangeInfoController.cs:147)
    // =========================================================================
    [HttpGet("/api/crd-member-change-info/count-new"), HttpPost("/api/crd-member-change-info/count-new"),
     HttpGet("/Crd_MemberChangeInfo/GetCountNewRequest"), HttpPost("/Crd_MemberChangeInfo/GetCountNewRequest")]
    public async Task<IActionResult> GetCountNewRequest()
    {
        var fromUtc = DateTime.UtcNow.AddMonths(-1).ToString("yyyy-MM-dd HH:mm:ss");
        var count = await db.CrdMemberChangeInfos.AsNoTracking()
            .CountAsync(x => x.RequestStatus == LoyaltyConst.RequestStatus.Pending
                && string.Compare(x.CreateDTimeUTC, fromUtc) >= 0);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberChangeInfoController.cs::GetCountNewRequest — Crd_MemberChangeInfo",
            Data = new { Count = count }
        });
    }

    // =========================================================================
    // 3. GetByRequestNo (Crd_MemberChangeInfoController.cs:213)
    // =========================================================================
    [HttpGet("/api/crd-member-change-info/by-request"), HttpPost("/api/crd-member-change-info/by-request"),
     HttpGet("/Crd_MemberChangeInfo/GetByRequestNo"), HttpPost("/Crd_MemberChangeInfo/GetByRequestNo")]
    public async Task<IActionResult> GetByRequestNo([FromQuery] string? RequestNo = null)
    {
        if (string.IsNullOrWhiteSpace(RequestNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_NotFound, Message = "RequestNo không được trống." });

        var reqNo = RequestNo.Trim();
        var item = await db.CrdMemberChangeInfos.AsNoTracking().FirstOrDefaultAsync(x => x.RequestNo == reqNo);
        if (item == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_NotFound, Message = "Không tìm thấy đề nghị." });

        var projected = (await ProjectRequestsAsync([item])).First();
        var dtls = await db.CrdMemberChangeInfoDtls.AsNoTracking()
            .Where(d => d.RequestNo == reqNo)
            .OrderBy(d => d.ColumnCode)
            .ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberChangeInfoController.cs::GetByRequestNo — Crd_MemberChangeInfo",
            Data = new
            {
                Crd_MemberChangeInfo = projected,
                Lst_Crd_MemberChangeInfoDtl = dtls
            }
        });
    }

    // =========================================================================
    // 4. GetHistoryByMember (Crd_MemberChangeInfoController.cs:306)
    // =========================================================================
    [HttpGet("/api/crd-member-change-info/history"), HttpPost("/api/crd-member-change-info/history"),
     HttpGet("/Crd_MemberChangeInfo/GetHistoryByMember"), HttpPost("/Crd_MemberChangeInfo/GetHistoryByMember")]
    public async Task<IActionResult> GetHistoryByMember(
        [FromQuery] string? MemberNo = null,
        [FromQuery] string? FinishDTimeFrom = null,
        [FromQuery] string? FinishDTimeTo = null)
    {
        var q = db.CrdMemberChangeInfos.AsNoTracking()
            .Where(x => x.RequestStatus == LoyaltyConst.RequestStatus.Finish
                && x.RequestType == LoyaltyConst.RequestType.ChangeInfo);

        if (!string.IsNullOrWhiteSpace(MemberNo))
        {
            var mno = MemberNo.Trim();
            q = q.Where(x => x.MemberNo == mno);
        }
        var fFrom = NormFrom(FinishDTimeFrom);
        if (!string.IsNullOrWhiteSpace(fFrom))
            q = q.Where(x => x.FinishDTimeUTC != null && string.Compare(x.FinishDTimeUTC, fFrom) >= 0);
        var fTo = NormTo(FinishDTimeTo);
        if (!string.IsNullOrWhiteSpace(fTo))
            q = q.Where(x => x.FinishDTimeUTC != null && string.Compare(x.FinishDTimeUTC, fTo) <= 0);

        var raw = await q.OrderByDescending(x => x.FinishDTimeUTC).AsNoTracking().ToListAsync();
        var heads = await ProjectRequestsAsync(raw);
        var reqNos = raw.Select(r => r.RequestNo).ToList();
        var dtls = reqNos.Count == 0
            ? []
            : await db.CrdMemberChangeInfoDtls.AsNoTracking()
                .Where(d => reqNos.Contains(d.RequestNo))
                .ToListAsync();

        var headMap = heads.ToDictionary(h => h.RequestNo, StringComparer.OrdinalIgnoreCase);
        var enrichedDtls = dtls.Select(d =>
        {
            headMap.TryGetValue(d.RequestNo, out var h);
            return new
            {
                d.RequestNo,
                d.NetworkID,
                d.OrgID,
                d.ColumnCode,
                d.ColumnValueOld,
                d.ColumnValueNew,
                d.Remark,
                d.RequestDtlStatus,
                d.LogLUDTimeUTC,
                d.LogLUBy,
                h?.MemberNo,
                h?.DLCodeRequest,
                h?.RequestType,
                h?.RequestStatus,
                h?.CreateDTimeUTC,
                h?.CreateBy,
                h?.ApproveDTimeUTC,
                h?.ApproveBy,
                h?.FinishDTimeUTC,
                h?.FinishBy,
                h?.ApproveDLCode,
                h?.FlagApproveAF,
                h?.cm_MemberName,
                h?.cm_CarNo,
                h?.cm_PhoneNo,
                h?.cm_VIN,
                h?.cm_AmountEnd,
                h?.cm_CardTypeUse
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberChangeInfoController.cs::GetHistoryByMember — Crd_MemberChangeInfoDtl",
            Data = new
            {
                Lst_Crd_MemberChangeInfo = heads,
                Lst_Crd_MemberChangeInfoDtl = enrichedDtls
            }
        });
    }

    // =========================================================================
    // 5. GetMemberColumnChange (Crd_MemberChangeInfoController.cs:447)
    // =========================================================================
    [HttpGet("/api/crd-member-change-info/columns"), HttpPost("/api/crd-member-change-info/columns"),
     HttpGet("/Crd_MemberChangeInfo/GetMemberColumnChange"), HttpPost("/Crd_MemberChangeInfo/GetMemberColumnChange")]
    public async Task<IActionResult> GetMemberColumnChange()
    {
        var list = await db.CrdMemberColumnChanges.AsNoTracking().OrderBy(x => x.ColumnCode).ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberChangeInfoController.cs::GetMemberColumnChange — Crd_MemberColumnChange",
            Data = new { Lst_Crd_MemberColumnChange = list }
        });
    }

    // =========================================================================
    // 6 & 7. Save & Add (Crd_MemberChangeInfoController.cs:516, 606; Card.cs:29115)
    // =========================================================================
    private async Task<IActionResult> SaveInternalAsync(MemberChangeInfoSaveReq? req, bool autoGenerateRequestNo)
    {
        if (req == null)
            return BadRequest(new { Success = false, Message = "Payload rỗng." });

        var reqType = string.IsNullOrWhiteSpace(req.RequestType)
            ? LoyaltyConst.RequestType.ChangeInfo
            : req.RequestType.Trim().ToUpperInvariant();
        if (!LoyaltyConst.RequestType.Valid.Contains(reqType, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_SaveX_InvalidRequestType, Message = "Loại đề nghị (RequestType) không hợp lệ." });

        if (string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_SaveX_InvalidMemberNo, Message = "Mã hội viên không được trống." });
        var memberNo = req.MemberNo.Trim();
        var member = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo == memberNo);
        if (member == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {memberNo}." });
        if (!string.Equals(member.MemberStatus, LoyaltyConst.MemberStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = "Hội viên chưa ở trạng thái APPROVE." });

        if (string.IsNullOrWhiteSpace(req.DLCodeRequest))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_SaveX_InvalidDLCodeRequest, Message = "Đại lý đề nghị không được trống." });
        var dlReq = req.DLCodeRequest.Trim();
        var dealerOk = await db.MstNnts.AsNoTracking().AnyAsync(n => n.DLCode == dlReq && n.FlagActive == "1");
        if (!dealerOk)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_SaveX_InvalidDLCodeRequest, Message = $"Đại lý {dlReq} không tồn tại hoặc ngừng hoạt động." });

        if (reqType == LoyaltyConst.RequestType.ChangeInfo)
        {
            var canQuery = await db.MapQueryDealerMembers.AsNoTracking()
                .AnyAsync(m => m.DLCPCode == dlReq && m.MemberNo == memberNo && m.FlagActive == "1");
            if (!canQuery)
            {
                // Cho phép đại lý đăng ký của hội viên mặc định
                if (!string.Equals(member.DLCodeRegis, dlReq, StringComparison.OrdinalIgnoreCase))
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_SaveX_InvalidDLCodeRequest, Message = $"Đại lý {dlReq} chưa có quyền truy vấn hội viên {memberNo}." });
            }
        }

        var requestNo = req.RequestNo?.Trim();
        if (string.IsNullOrWhiteSpace(requestNo))
        {
            if (!autoGenerateRequestNo)
                return BadRequest(new { Success = false, Message = "RequestNo không được trống." });
            var seq = (await db.CrdMemberChangeInfos.AsNoTracking().CountAsync()) + 1;
            requestNo = $"YCDT-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
            while (await db.CrdMemberChangeInfos.AnyAsync(x => x.RequestNo == requestNo))
            {
                seq++;
                requestNo = $"YCDT-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
            }
        }

        var now = NowUtc();
        var actor = Actor(req.Actor);
        var validDtlInputs = (req.Lst_Crd_MemberChangeInfoDtl ?? [])
            .Where(d => !string.IsNullOrWhiteSpace(d.ColumnCode))
            .ToList();

        if (reqType == LoyaltyConst.RequestType.ChangeInfo && validDtlInputs.Count == 0)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_Save_Input_DtlInvalid,
                Message = "Đề nghị CHANGEINFO phải có ít nhất 1 chi tiết trường thay đổi (Crd_MemberChangeInfoDtl)."
            });
        }

        if (validDtlInputs.Count > 0)
        {
            var allowedCols = await db.CrdMemberColumnChanges.AsNoTracking()
                .Select(c => c.ColumnCode)
                .ToListAsync();
            var allowedSet = new HashSet<string>(allowedCols, StringComparer.OrdinalIgnoreCase);
            foreach (var d in validDtlInputs)
            {
                var colCode = d.ColumnCode!.Trim();
                if (!allowedSet.Contains(colCode))
                {
                    return BadRequest(new
                    {
                        Success = false,
                        ErrorCode = LoyaltyErrors.Crd_MemberColumnChange_CheckDB_NotFound,
                        Message = $"ColumnCode không tồn tại trong danh mục Crd_MemberColumnChange: {colCode}"
                    });
                }
            }
        }

        var existing = await db.CrdMemberChangeInfos.FirstOrDefaultAsync(x => x.RequestNo == requestNo);

        if (existing != null)
        {
            if (!string.Equals(existing.RequestStatus, LoyaltyConst.RequestStatus.Pending, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(existing.RequestStatus, LoyaltyConst.RequestStatus.Cancel, StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_SaveX_InvalidRequestStatus,
                    Message = $"Chỉ sửa được đề nghị ở trạng thái PENDING hoặc CANCEL (hiện tại: {existing.RequestStatus})."
                });
            }

            existing.MemberNo = memberNo;
            existing.DLCodeRequest = dlReq;
            existing.RequestType = reqType;
            existing.RequestStatus = LoyaltyConst.RequestStatus.Pending;
            if (req.Remark != null) existing.Remark = req.Remark.Trim();
            if (req.RemarkHTV != null) existing.RemarkHTV = req.RemarkHTV.Trim();
            if (req.AttachFileName != null) existing.AttachFileName = req.AttachFileName.Trim();
            if (req.AttachFilePath != null) existing.AttachFilePath = req.AttachFilePath.Trim();
            if (req.AttachFileSize.HasValue) existing.AttachFileSize = req.AttachFileSize.Value;
            existing.LUDTimeUTC = now;
            existing.LUBy = actor;
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;
        }
        else
        {
            // Khóa ApproveDLCode tại thời điểm tạo đề nghị (Card.cs:29345-29378)
            string approveDl = "";
            if (reqType == LoyaltyConst.RequestType.ChangeInfo)
            {
                var activeDealers = await db.MstNnts.AsNoTracking()
                    .Where(n => n.DLCode != null && n.FlagActive == "1")
                    .Select(n => n.DLCode!)
                    .ToListAsync();
                var activeSet = new HashSet<string>(activeDealers, StringComparer.OrdinalIgnoreCase);

                var candidates = await db.MapQueryDealerMembers.AsNoTracking()
                    .Where(m => m.MemberNo == memberNo && m.FlagActive == "1"
                        && m.DLCPCode != "HTV" && m.DLCPCode != "SUPPORT")
                    .OrderByDescending(m => m.QueryDate)
                    .Select(m => m.DLCPCode)
                    .ToListAsync();
                approveDl = candidates.FirstOrDefault(c => activeSet.Count == 0 || activeSet.Contains(c)) ?? "";
            }

            existing = new CrdMemberChangeInfoEntity
            {
                RequestNo = requestNo,
                NetworkID = member.NetworkID,
                OrgID = member.OrgID,
                MemberNo = memberNo,
                DLCodeRequest = dlReq,
                RequestType = reqType,
                RequestStatus = LoyaltyConst.RequestStatus.Pending,
                Remark = req.Remark?.Trim(),
                RemarkHTV = req.RemarkHTV?.Trim(),
                AttachFileName = req.AttachFileName?.Trim(),
                AttachFilePath = req.AttachFilePath?.Trim(),
                AttachFileSize = req.AttachFileSize,
                ApproveDLCode = approveDl,
                CreateDTimeUTC = now,
                CreateBy = actor,
                LUDTimeUTC = now,
                LUBy = actor,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.CrdMemberChangeInfos.Add(existing);
        }

        if (validDtlInputs.Count > 0)
        {
            var oldDtls = await db.CrdMemberChangeInfoDtls.Where(d => d.RequestNo == requestNo).ToListAsync();
            if (oldDtls.Count > 0) db.CrdMemberChangeInfoDtls.RemoveRange(oldDtls);

            foreach (var d in validDtlInputs)
            {
                var colCode = d.ColumnCode!.Trim();
                var oldVal = d.ColumnValueOld ?? GetMemberColumnValue(member, colCode);
                db.CrdMemberChangeInfoDtls.Add(new CrdMemberChangeInfoDtlEntity
                {
                    RequestNo = requestNo,
                    ColumnCode = colCode,
                    NetworkID = member.NetworkID,
                    OrgID = member.OrgID,
                    ColumnValueOld = oldVal,
                    ColumnValueNew = d.ColumnValueNew?.Trim(),
                    Remark = d.Remark?.Trim(),
                    RequestDtlStatus = LoyaltyConst.RequestStatus.Pending,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                });
            }
        }

        await db.SaveChangesAsync();
        var projected = (await ProjectRequestsAsync([existing])).First();
        var savedDtls = await db.CrdMemberChangeInfoDtls.AsNoTracking().Where(d => d.RequestNo == requestNo).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = $"port 1:1 Crd_MemberChangeInfoController.cs::{(autoGenerateRequestNo ? "Add" : "Save")} — Crd_MemberChangeInfo",
            Data = new { Crd_MemberChangeInfo = projected, Lst_Crd_MemberChangeInfoDtl = savedDtls }
        });
    }

    [HttpPost("/api/crd-member-change-info/save"), HttpPost("/Crd_MemberChangeInfo/Save")]
    public Task<IActionResult> Save([FromBody] MemberChangeInfoSaveReq? req) => SaveInternalAsync(req, autoGenerateRequestNo: false);

    [HttpPost("/api/crd-member-change-info/add"), HttpPost("/Crd_MemberChangeInfo/Add")]
    public Task<IActionResult> Add([FromBody] MemberChangeInfoSaveReq? req) => SaveInternalAsync(req, autoGenerateRequestNo: true);

    // =========================================================================
    // 8. Delete (Crd_MemberChangeInfoController.cs:707)
    // =========================================================================
    [HttpDelete("/api/crd-member-change-info/delete"), HttpPost("/api/crd-member-change-info/delete"),
     HttpPost("/Crd_MemberChangeInfo/Delete"), HttpDelete("/Crd_MemberChangeInfo/Delete")]
    public async Task<IActionResult> Delete([FromQuery] string? RequestNo = null, [FromBody] MemberChangeInfoActionReq? body = null)
    {
        var reqNo = string.IsNullOrWhiteSpace(RequestNo) ? body?.RequestNo?.Trim() : RequestNo.Trim();
        if (string.IsNullOrWhiteSpace(reqNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_NotFound, Message = "RequestNo không được trống." });

        var existing = await db.CrdMemberChangeInfos.FirstOrDefaultAsync(x => x.RequestNo == reqNo);
        if (existing == null)
            return Ok(new { Success = true, Provenance = "port 1:1 Crd_MemberChangeInfoController.cs::Delete — Crd_MemberChangeInfo", Deleted = false });

        if (!string.Equals(existing.RequestStatus, LoyaltyConst.RequestStatus.Pending, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(existing.RequestStatus, LoyaltyConst.RequestStatus.Cancel, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_SaveX_InvalidRequestStatus, Message = "Chỉ xóa được đề nghị ở trạng thái PENDING hoặc CANCEL." });
        }

        var dtls = await db.CrdMemberChangeInfoDtls.Where(d => d.RequestNo == reqNo).ToListAsync();
        if (dtls.Count > 0) db.CrdMemberChangeInfoDtls.RemoveRange(dtls);
        db.CrdMemberChangeInfos.Remove(existing);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberChangeInfoController.cs::Delete — Crd_MemberChangeInfo",
            Deleted = true,
            RequestNo = reqNo
        });
    }

    // =========================================================================
    // 9. Reject (Crd_MemberChangeInfoController.cs:774; Card.cs:31646)
    // =========================================================================
    [HttpPost("/api/crd-member-change-info/reject"), HttpPost("/Crd_MemberChangeInfo/Reject")]
    public async Task<IActionResult> Reject([FromBody] MemberChangeInfoActionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.RequestNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_NotFound, Message = "RequestNo không được trống." });

        var reqNo = req.RequestNo.Trim();
        var item = await db.CrdMemberChangeInfos.FirstOrDefaultAsync(x => x.RequestNo == reqNo);
        if (item == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_NotFound, Message = "Không tìm thấy đề nghị." });

        if (!string.Equals(item.RequestStatus, LoyaltyConst.RequestStatus.Pending, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(item.RequestStatus, LoyaltyConst.RequestStatus.Approve, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_RequestStatusNotMatched, Message = $"Chỉ từ chối đề nghị ở trạng thái PENDING hoặc APPROVE (hiện tại: {item.RequestStatus})." });
        }

        var now = NowUtc();
        var actor = Actor(req.Actor);
        item.RequestStatus = LoyaltyConst.RequestStatus.Cancel;
        item.RejectDTimeUTC = now;
        item.RejectBy = actor;
        if (req.RemarkHTV != null) item.RemarkHTV = req.RemarkHTV.Trim();
        else if (req.Remark != null) item.RemarkHTV = req.Remark.Trim();
        item.LUDTimeUTC = now;
        item.LUBy = actor;
        item.LogLUDTimeUTC = now;
        item.LogLUBy = actor;
        await db.SaveChangesAsync();

        var projected = (await ProjectRequestsAsync([item])).First();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberChangeInfoController.cs::Reject — Crd_MemberChangeInfo",
            Data = new { Crd_MemberChangeInfo = projected }
        });
    }

    // =========================================================================
    // 10. Approve (Crd_MemberChangeInfoController.cs:840; Card.cs:30120)
    // =========================================================================
    [HttpPost("/api/crd-member-change-info/approve"), HttpPost("/Crd_MemberChangeInfo/Approve")]
    public async Task<IActionResult> Approve([FromBody] MemberChangeInfoApproveReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.RequestNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_NotFound, Message = "RequestNo không được trống." });

        var reqNo = req.RequestNo.Trim();
        var item = await db.CrdMemberChangeInfos.FirstOrDefaultAsync(x => x.RequestNo == reqNo);
        if (item == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_NotFound, Message = "Không tìm thấy đề nghị." });

        if (!string.Equals(item.RequestStatus, LoyaltyConst.RequestStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_RequestStatusNotMatched, Message = $"Chỉ duyệt A đề nghị ở trạng thái PENDING (hiện tại: {item.RequestStatus})." });

        var dtls = await db.CrdMemberChangeInfoDtls.Where(d => d.RequestNo == reqNo).ToListAsync();
        if (req.Lst_Crd_MemberChangeInfoDtl != null && req.Lst_Crd_MemberChangeInfoDtl.Count > 0)
        {
            var map = dtls.ToDictionary(d => d.ColumnCode, StringComparer.OrdinalIgnoreCase);
            foreach (var dIn in req.Lst_Crd_MemberChangeInfoDtl)
            {
                if (string.IsNullOrWhiteSpace(dIn.ColumnCode)) continue;
                if (map.TryGetValue(dIn.ColumnCode.Trim(), out var existingDtl))
                {
                    if (dIn.ColumnValueNew != null) existingDtl.ColumnValueNew = dIn.ColumnValueNew.Trim();
                    if (dIn.Remark != null) existingDtl.Remark = dIn.Remark.Trim();
                    existingDtl.RequestDtlStatus = LoyaltyConst.RequestStatus.Approve;
                    existingDtl.LogLUDTimeUTC = NowUtc();
                    existingDtl.LogLUBy = Actor(req.Actor);
                }
            }
        }
        else if (dtls.Count > 0)
        {
            foreach (var d in dtls)
            {
                d.RequestDtlStatus = LoyaltyConst.RequestStatus.Approve;
                d.LogLUDTimeUTC = NowUtc();
                d.LogLUBy = Actor(req.Actor);
            }
        }
        else if (string.Equals(item.RequestType, LoyaltyConst.RequestType.ChangeInfo, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_FinishX_Input_DtlNotFound, Message = "Đề nghị đổi thông tin phải có chi tiết Crd_MemberChangeInfoDtl." });
        }

        var now = NowUtc();
        var actor = Actor(req.Actor);
        item.RequestStatus = LoyaltyConst.RequestStatus.Approve;
        item.ApproveDTimeUTC = now;
        item.ApproveBy = actor;
        if (req.Remark != null) item.Remark = req.Remark.Trim();
        if (req.RemarkHTV != null) item.RemarkHTV = req.RemarkHTV.Trim();
        item.LUDTimeUTC = now;
        item.LUBy = actor;
        item.LogLUDTimeUTC = now;
        item.LogLUBy = actor;
        await db.SaveChangesAsync();

        var projected = (await ProjectRequestsAsync([item])).First();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberChangeInfoController.cs::Approve — Crd_MemberChangeInfo",
            Data = new { Crd_MemberChangeInfo = projected, Lst_Crd_MemberChangeInfoDtl = dtls }
        });
    }

    // =========================================================================
    // 11. Finish (Crd_MemberChangeInfoController.cs:908; Card.cs:30767)
    //     Side-effect: cập nhật trực tiếp Crd_Member khi RequestType = CHANGEINFO
    //     hoặc hủy hội viên khi RequestType = CANCELMEMBER/CANCELMEMBERNOTQUERY
    // =========================================================================
    [HttpPost("/api/crd-member-change-info/finish"), HttpPost("/Crd_MemberChangeInfo/Finish")]
    public async Task<IActionResult> Finish([FromBody] MemberChangeInfoActionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.RequestNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_NotFound, Message = "RequestNo không được trống." });

        var reqNo = req.RequestNo.Trim();
        var item = await db.CrdMemberChangeInfos.FirstOrDefaultAsync(x => x.RequestNo == reqNo);
        if (item == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_NotFound, Message = "Không tìm thấy đề nghị." });

        if (!string.Equals(item.RequestStatus, LoyaltyConst.RequestStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberChangeInfo_CheckDB_RequestStatusNotMatched, Message = $"Chỉ hoàn tất (Finish) đề nghị ở trạng thái APPROVE (hiện tại: {item.RequestStatus})." });

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == item.MemberNo);
        if (member == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {item.MemberNo}." });
        if (!string.Equals(member.MemberStatus, LoyaltyConst.MemberStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = "Hội viên không ở trạng thái APPROVE." });

        var now = NowUtc();
        var actor = Actor(req.Actor);

        item.RequestStatus = LoyaltyConst.RequestStatus.Finish;
        item.FinishDTimeUTC = now;
        item.FinishBy = actor;
        if (req.RemarkHTV != null) item.RemarkHTV = req.RemarkHTV.Trim();
        item.LUDTimeUTC = now;
        item.LUBy = actor;
        item.LogLUDTimeUTC = now;
        item.LogLUBy = actor;

        var dtls = await db.CrdMemberChangeInfoDtls
            .Where(d => d.RequestNo == reqNo && d.RequestDtlStatus == LoyaltyConst.RequestStatus.Approve)
            .ToListAsync();

        var updatedColumns = new List<string>();
        if (string.Equals(item.RequestType, LoyaltyConst.RequestType.ChangeInfo, StringComparison.OrdinalIgnoreCase))
        {
            foreach (var d in dtls)
            {
                if (req.Remark != null) d.Remark = req.Remark.Trim();
                d.LogLUDTimeUTC = now;
                d.LogLUBy = actor;
                if (ApplyMemberColumnChange(member, d.ColumnCode, d.ColumnValueNew))
                    updatedColumns.Add(d.ColumnCode);
            }
            member.LUDTimeUTC = now;
            member.LUBy = actor;
            member.LogLUDTimeUTC = now;
            member.LogLUBy = actor;
        }
        else if (string.Equals(item.RequestType, LoyaltyConst.RequestType.CancelMember, StringComparison.OrdinalIgnoreCase)
            || string.Equals(item.RequestType, LoyaltyConst.RequestType.CancelMemberNotQuery, StringComparison.OrdinalIgnoreCase))
        {
            member.MemberStatus = LoyaltyConst.MemberStatus.Cancel;
            member.CancelDTimeUTC = now;
            member.CancelBy = actor;
            member.InactiveDTimeUTC = now;
            member.InactiveBy = actor;
            member.DLCodeRequest = item.DLCodeRequest;
            if (!string.IsNullOrWhiteSpace(req.Remark ?? item.Remark))
                member.Remark = (req.Remark ?? item.Remark)!.Trim();
            member.LUDTimeUTC = now;
            member.LUBy = actor;
            member.LogLUDTimeUTC = now;
            member.LogLUBy = actor;
            updatedColumns.Add("MemberStatus");
        }

        await db.SaveChangesAsync();
        var projected = (await ProjectRequestsAsync([item])).First();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberChangeInfoController.cs::Finish — Crd_MemberChangeInfo",
            UpdatedMemberColumns = updatedColumns,
            Data = new { Crd_MemberChangeInfo = projected }
        });
    }

    // =========================================================================
    // 12. Export (Crd_MemberChangeInfoController.cs:1030)
    // =========================================================================
    [HttpGet("/api/crd-member-change-info/export"), HttpPost("/api/crd-member-change-info/export"),
     HttpGet("/Crd_MemberChangeInfo/Export"), HttpPost("/Crd_MemberChangeInfo/Export")]
    public async Task<IActionResult> Export(
        [FromQuery] string? DLCPCode = null,
        [FromQuery] string? MemberNo = null,
        [FromQuery] string? CreateDTimeUTCFrom = null,
        [FromQuery] string? CreateDTimeUTCTo = null,
        [FromQuery] string? RequestNo = null,
        [FromQuery] string? RequestStatus = null,
        [FromQuery] string? CarNo = null,
        [FromQuery] string? FinishDTimeUTCFrom = null,
        [FromQuery] string? FinishDTimeUTCTo = null)
    {
        var q = await BuildSearchQueryAsync(DLCPCode, MemberNo, CreateDTimeUTCFrom, CreateDTimeUTCTo, RequestNo, RequestStatus, CarNo, FinishDTimeUTCFrom, FinishDTimeUTCTo);
        var raw = await q.OrderByDescending(x => x.CreateDTimeUTC).AsNoTracking().ToListAsync();
        if (raw.Count == 0)
            return BadRequest(new { Success = false, Message = "Không có dữ liệu" });

        var list = await ProjectRequestsAsync(raw);
        var sb = new StringBuilder();
        sb.AppendLine("Mã Đề nghị (*),Mã thẻ hội viên,Tên hội viên,Đại lý đề nghị,Loại đề nghị,Trạng thái,Ghi chú,Ngày tạo,Biển số xe,Số điện thoại,Ngày duyệt,Người duyệt,Ngày hoàn thành,Người hoàn thành");
        foreach (var r in list)
        {
            sb.AppendLine(string.Join(",",
                Csv(r.RequestNo), Csv(r.MemberNo), Csv(r.cm_MemberName), Csv(r.DLCodeRequest),
                Csv(r.RequestType), Csv(r.RequestStatus), Csv(r.Remark), Csv(r.CreateDTimeUTC),
                Csv(r.cm_CarNo), Csv(r.cm_PhoneNo), Csv(r.ApproveDTimeUTC), Csv(r.ApproveBy),
                Csv(r.FinishDTimeUTC), Csv(r.FinishBy)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_MemberChangeInfo_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private static string? GetMemberColumnValue(CrdMemberEntity m, string columnCode) => columnCode.ToUpperInvariant() switch
    {
        "MEMBERNAME" => m.MemberName,
        "MEMBERGENDER" => m.MemberGender,
        "IDCARDNO" => m.IDCardNo,
        "PHONENO" => m.PhoneNo,
        "DATEOFBIRTH" => m.DateOfBirth,
        "MEMADDRESS" => m.MemAddress,
        "PROVINCECODE" => m.ProvinceCode,
        "DISTRICTCODE" => m.DistrictCode,
        "CARNO" => m.CarNo,
        "VIN" => m.VIN,
        "MODELCODE" => m.ModelCode,
        "MODELNAME" => m.ModelName,
        "TRADEMARKCODE" => m.TradeMarkCode,
        _ => null
    };

    private static bool ApplyMemberColumnChange(CrdMemberEntity m, string columnCode, string? newValue)
    {
        var val = newValue?.Trim() ?? "";
        switch (columnCode.ToUpperInvariant())
        {
            case "MEMBERNAME": m.MemberName = val; return true;
            case "MEMBERGENDER": m.MemberGender = val; return true;
            case "IDCARDNO": m.IDCardNo = val; return true;
            case "PHONENO": m.PhoneNo = val; return true;
            case "DATEOFBIRTH": m.DateOfBirth = val; return true;
            case "MEMADDRESS": m.MemAddress = val; return true;
            case "PROVINCECODE": m.ProvinceCode = val; return true;
            case "DISTRICTCODE": m.DistrictCode = val; return true;
            case "CARNO": m.CarNo = val; return true;
            case "VIN": m.VIN = val; return true;
            case "MODELCODE": m.ModelCode = val; return true;
            case "MODELNAME": m.ModelName = val; return true;
            case "TRADEMARKCODE": m.TradeMarkCode = val; return true;
            default: return false;
        }
    }
}

public class MemberChangeInfoViewDto
{
    public string RequestNo { get; set; } = "";
    public string NetworkID { get; set; } = "";
    public string OrgID { get; set; } = "";
    public string MemberNo { get; set; } = "";
    public string DLCodeRequest { get; set; } = "";
    public string RequestType { get; set; } = "";
    public string RequestStatus { get; set; } = "";
    public string? Remark { get; set; }
    public string? RemarkHTV { get; set; }
    public string? AttachFilePath { get; set; }
    public string? AttachFileName { get; set; }
    public double? AttachFileSize { get; set; }
    public string CreateDTimeUTC { get; set; } = "";
    public string CreateBy { get; set; } = "";
    public string? LUDTimeUTC { get; set; }
    public string? LUBy { get; set; }
    public string? ApproveDTimeUTC { get; set; }
    public string? ApproveBy { get; set; }
    public string? FinishDTimeUTC { get; set; }
    public string? FinishBy { get; set; }
    public string? RejectDTimeUTC { get; set; }
    public string? RejectBy { get; set; }
    public string ApproveDLCode { get; set; } = "HTV";
    public string FlagApproveAF { get; set; } = "1";
    public string? cm_MemberName { get; set; }
    public string? cm_CarNo { get; set; }
    public string? cm_PhoneNo { get; set; }
    public string? cm_VIN { get; set; }
    public double? cm_AmountEnd { get; set; }
    public string? cm_CardTypeUse { get; set; }
}

public class MemberChangeInfoDtlInput
{
    public string? ColumnCode { get; set; }
    public string? ColumnValueOld { get; set; }
    public string? ColumnValueNew { get; set; }
    public string? Remark { get; set; }
}

public class MemberChangeInfoSaveReq
{
    public string? RequestNo { get; set; }
    public string? MemberNo { get; set; }
    public string? DLCodeRequest { get; set; }
    public string? RequestType { get; set; }
    public string? Remark { get; set; }
    public string? RemarkHTV { get; set; }
    public string? AttachFilePath { get; set; }
    public string? AttachFileName { get; set; }
    public double? AttachFileSize { get; set; }
    public string? Actor { get; set; }
    public List<MemberChangeInfoDtlInput>? Lst_Crd_MemberChangeInfoDtl { get; set; }
}

public class MemberChangeInfoApproveReq
{
    public string? RequestNo { get; set; }
    public string? Remark { get; set; }
    public string? RemarkHTV { get; set; }
    public string? Actor { get; set; }
    public List<MemberChangeInfoDtlInput>? Lst_Crd_MemberChangeInfoDtl { get; set; }
}

public class MemberChangeInfoActionReq
{
    public string? RequestNo { get; set; }
    public string? Remark { get; set; }
    public string? RemarkHTV { get; set; }
    public string? Actor { get; set; }
}
