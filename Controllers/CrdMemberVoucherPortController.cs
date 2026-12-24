using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 CrdMemberVoucherController.cs + Crd_MemberVoucherTransactionController.cs — Crd_MemberVoucher
/// (WA_OSCarSv_Crd_MemberVoucher_Get, Issue/VOUCHERXM, Use/VOUCHERSD + RptPE_MemberVoucherDeCreaseInst,
/// Search, Report, ExportRpt 15 cột chuẩn nguồn).
/// </summary>
[Authorize]
public class CrdMemberVoucherController(AppDbContext db) : ControllerBase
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

    private async Task<List<object>> ProjectVouchersAsync(List<CrdMemberVoucherEntity> list)
    {
        if (list.Count == 0) return [];
        var memberNos = list.Select(x => x.MemberNo).Distinct().ToList();
        var members = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);

        return list.Select(v =>
        {
            members.TryGetValue(v.MemberNo, out var cm);
            return (object)new
            {
                v.MemberNo, v.VoucherNo, v.NetworkID,
                v.PointVCTotal, v.PointActualVCTotal,
                v.PointVCRemain, v.PointActualVCRemain,
                v.PointVCLimit, v.PointExpireDate,
                v.QtyUseVCLimit, v.QtyUseVCRemain,
                v.FlagActive, v.CreateDTimeUTC, v.CreateBy,
                v.LUDTimeUTC, v.LUBy, v.LogLUDTimeUTC, v.LogLUBy,
                cm?.MemberName, cm?.PhoneNo, cm?.CarNo, cm?.CardTypeUse, cm?.DLCodeRegis
            };
        }).ToList();
    }

    private async Task<List<object>> ProjectVoucherTxAsync(List<CrdMemberVoucherTransactionEntity> list)
    {
        if (list.Count == 0) return [];
        var memberNos = list.Select(x => x.MemberNo).Distinct().ToList();
        var autoIds = list.Select(x => x.AutoId).Distinct().ToList();

        var members = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);

        var vouchers = await db.CrdMemberVouchers.AsNoTracking()
            .Where(v => memberNos.Contains(v.MemberNo))
            .ToListAsync();
        var voucherMap = vouchers.ToDictionary(v => $"{v.MemberNo}::{v.VoucherNo}", StringComparer.OrdinalIgnoreCase);

        var distRows = await db.RptPeMemberVoucherDeCreaseInsts.AsNoTracking()
            .Where(d => autoIds.Contains(d.RefNoDC))
            .ToListAsync();
        var distMap = distRows.GroupBy(d => d.RefNoDC)
            .ToDictionary(g => g.Key, g => g.First().VoucherNo);

        return list.Select(t =>
        {
            members.TryGetValue(t.MemberNo, out var cm);
            var key = $"{t.MemberNo}::{t.RefNo}";
            voucherMap.TryGetValue(key, out var vc);
            distMap.TryGetValue(t.AutoId, out var icVoucherNo);
            icVoucherNo ??= t.DealPointType == LoyaltyConst.DealPointType.VoucherSD ? t.RefCode01 : t.RefNo;

            return (object)new
            {
                t.AutoId,
                TransactionNo = t.RefNo,
                t.RefNo, t.NetworkID, t.OrgID, t.DLCode,
                t.MemberNo, t.CardNo, t.CardTypeUse, t.CardTypeInit,
                t.DealPointType, t.PrmVoucherCode, t.EffDateStart, t.EffDateEnd,
                t.PointChTotal, t.PointActualChTotal,
                PointVCRemain = vc?.PointVCRemain ?? t.PointVCRemain,
                PointActualVCRemain = vc?.PointActualVCRemain ?? t.PointActualVCRemain,
                t.PointVCLimit, t.PointExpiryDate,
                t.PointVCMemberRemain, t.PointActualVCMemberRM,
                t.PointVCRO, t.PointActualVCRO,
                t.QtyUseVCLimit, t.QtyUseVCRemain,
                t.RefCode00, t.RefCode01, t.RefCode02, t.RefCode03, t.RefCode04, t.RefCode05,
                t.CreateDate, t.CreateDTimeUTC, t.CreateBy,
                t.LUDTimeUTC, t.LUBy, t.LogLUDTimeUTC, t.LogLUBy,
                cm_MemberName = cm?.MemberName,
                cm_CarNo = cm?.CarNo,
                ic_VoucherNo = icVoucherNo
            };
        }).ToList();
    }

    // =========================================================================
    // 1. WA_OSCarSv_Crd_MemberVoucher_Get (CrdMemberVoucherController.cs:24 → Promotion.Calc.cs:1920)
    // =========================================================================
    [HttpPost("/api/crd-member-voucher/wa-get"), HttpGet("/api/crd-member-voucher/wa-get"), HttpPost("/CrdMemberVoucher/WA_OSCarSv_Crd_MemberVoucher_Get")]
    public async Task<IActionResult> WA_OSCarSv_Crd_MemberVoucher_Get([FromBody] MemberVoucherGetReq? body = null, [FromQuery] MemberVoucherGetReq? query = null)
    {
        var req = body ?? query ?? new MemberVoucherGetReq();
        var memberNo = (req.MemberNo ?? "").Trim();
        if (string.IsNullOrWhiteSpace(memberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = "Thiếu MemberNo." });

        var member = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo.ToLower() == memberNo.ToLower());
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {memberNo}." });
        if (!string.Equals(member.RegisStatus, LoyaltyConst.RegisStatus.Finish, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"Hội viên {memberNo} chưa FINISH đăng ký." });
        if (!string.Equals(member.MemberStatus, LoyaltyConst.MemberStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"Hội viên {memberNo} chưa APPROVE." });

        var today = TodayStr();
        var list = await db.CrdMemberVouchers.AsNoTracking()
            .Where(v => v.MemberNo.ToLower() == memberNo.ToLower()
                && v.FlagActive == "1"
                && (v.PointVCRemain ?? 0) > 0
                && v.PointExpireDate != null
                && string.Compare(v.PointExpireDate, today) > 0)
            .OrderBy(v => v.PointExpireDate)
            .ThenBy(v => v.VoucherNo)
            .AsNoTracking().ToListAsync();

        var projected = await ProjectVouchersAsync(list);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 CrdMemberVoucherController.cs::WA_OSCarSv_Crd_MemberVoucher_Get — Crd_MemberVoucher",
            Data = new { Lst_Crd_MemberVoucher = projected }
        });
    }

    // =========================================================================
    // 2. SearchVouchers (Grid danh sách Crd_MemberVoucher cho UI + API)
    // =========================================================================
    [HttpGet("/api/crd-member-voucher/list"), HttpPost("/api/crd-member-voucher/list"), HttpPost("/CrdMemberVoucher/SearchVouchers")]
    public async Task<IActionResult> SearchVouchers([FromBody] MemberVoucherSearchReq? body = null, [FromQuery] MemberVoucherSearchReq? query = null)
    {
        var req = body ?? query ?? new MemberVoucherSearchReq();
        var q = db.CrdMemberVouchers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(req.MemberNo))
        {
            var mNo = req.MemberNo.Trim().ToLowerInvariant();
            q = q.Where(v => v.MemberNo.ToLower() == mNo);
        }
        if (!string.IsNullOrWhiteSpace(req.VoucherNo))
        {
            var vNo = req.VoucherNo.Trim().ToLowerInvariant();
            q = q.Where(v => v.VoucherNo.ToLower() == vNo);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var fa = req.FlagActive.Trim();
            q = q.Where(v => v.FlagActive == fa);
        }
        if (!string.IsNullOrWhiteSpace(req.Q))
        {
            var pat = LikePat(req.Q);
            q = q.Where(v => EF.Functions.Like(v.VoucherNo.ToLower(), pat, "\\")
                || EF.Functions.Like(v.MemberNo.ToLower(), pat, "\\"));
        }

        var rows = await q.OrderByDescending(v => v.CreateDTimeUTC).ThenBy(v => v.VoucherNo).Take(200).AsNoTracking().ToListAsync();
        var projected = await ProjectVouchersAsync(rows);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 CrdMemberVoucherController.cs — Crd_MemberVoucher",
            Data = new { DataList = projected }
        });
    }

    // =========================================================================
    // 3. Issue (Tặng/phát hành voucher VOUCHERXM — Transaction.cs:2990-3202)
    // =========================================================================
    [HttpPost("/api/crd-member-voucher/issue"), HttpPost("/CrdMemberVoucher/Issue")]
    public async Task<IActionResult> Issue([FromBody] MemberVoucherIssueReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = "Thiếu MemberNo." });
        if ((req.PointVCTotal ?? 0) <= 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberVoucherTransaction_Perform_QtyChangeOverThreshold, Message = "PointVCTotal phải > 0." });

        var memberNo = req.MemberNo.Trim();
        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo.ToLower() == memberNo.ToLower());
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {memberNo}." });
        if (!string.Equals(member.RegisStatus, LoyaltyConst.RegisStatus.Finish, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"Hội viên {memberNo} chưa FINISH đăng ký." });
        if (!string.Equals(member.MemberStatus, LoyaltyConst.MemberStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"Hội viên {memberNo} chưa APPROVE." });

        var voucherNo = string.IsNullOrWhiteSpace(req.VoucherNo)
            ? $"VC-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : req.VoucherNo.Trim();

        if (await db.CrdMemberVouchers.AnyAsync(v => v.MemberNo == member.MemberNo && v.VoucherNo == voucherNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberVoucher_CheckDB_MemberVoucherExist, Message = $"Voucher {voucherNo} đã tồn tại cho hội viên {member.MemberNo}." });

        var card = await db.CrdCards.AsNoTracking()
            .Where(c => c.MemberNo == member.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve)
            .OrderByDescending(c => c.CreateDTimeUTC)
            .FirstOrDefaultAsync();

        var now = NowUtc();
        var today = TodayStr();
        var actor = Actor(req.Actor);
        var ptTotal = req.PointVCTotal!.Value;
        var ptActual = req.PointActualVCTotal ?? ptTotal;
        var ptLimit = req.PointVCLimit ?? ptTotal;
        var qtyLimit = req.QtyUseVCLimit ?? 1;
        var expire = string.IsNullOrWhiteSpace(req.PointExpireDate)
            ? DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd")
            : req.PointExpireDate.Trim();

        await using var tx = await db.Database.BeginTransactionAsync();

        var voucher = new CrdMemberVoucherEntity
        {
            MemberNo = member.MemberNo,
            VoucherNo = voucherNo,
            NetworkID = member.NetworkID,
            PointVCTotal = ptTotal,
            PointActualVCTotal = ptActual,
            PointVCRemain = ptTotal,
            PointActualVCRemain = ptActual,
            PointVCLimit = ptLimit,
            PointExpireDate = expire,
            QtyUseVCLimit = qtyLimit,
            QtyUseVCRemain = qtyLimit,
            FlagActive = "1",
            CreateDTimeUTC = now,
            CreateBy = actor,
            LUDTimeUTC = now,
            LUBy = actor,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.CrdMemberVouchers.Add(voucher);

        member.PointVoucher = (member.PointVoucher ?? 0) + ptTotal;
        member.PointActualVoucher = (member.PointActualVoucher ?? 0) + ptActual;
        member.LUDTimeUTC = now;
        member.LUBy = actor;
        member.LogLUDTimeUTC = now;
        member.LogLUBy = actor;

        var vtx = new CrdMemberVoucherTransactionEntity
        {
            RefNo = voucherNo,
            NetworkID = member.NetworkID,
            OrgID = member.OrgID,
            DLCode = string.IsNullOrWhiteSpace(req.DLCode) ? member.DLCodeRegis : req.DLCode.Trim(),
            MemberNo = member.MemberNo,
            CardNo = card?.CardNo ?? $"{member.MemberNo}-01",
            CardTypeUse = card?.CardTypeUse ?? member.CardTypeUse,
            CardTypeInit = card?.CardTypeInit ?? member.CardTypeInit,
            DealPointType = LoyaltyConst.DealPointType.VoucherXM,
            PrmVoucherCode = string.IsNullOrWhiteSpace(req.PrmVoucherCode) ? "PRM-VC-MANUAL" : req.PrmVoucherCode.Trim(),
            EffDateStart = today,
            EffDateEnd = expire,
            PointChTotal = ptTotal,
            PointActualChTotal = ptActual,
            PointVCRemain = ptTotal,
            PointActualVCRemain = ptActual,
            PointVCLimit = ptLimit,
            PointExpiryDate = expire,
            PointVCMemberRemain = member.PointVoucher,
            PointActualVCMemberRM = member.PointActualVoucher,
            QtyUseVCLimit = qtyLimit,
            QtyUseVCRemain = qtyLimit,
            RefCode00 = req.RefCode00,
            CreateDate = today,
            CreateDTimeUTC = now,
            CreateBy = actor,
            LUDTimeUTC = now,
            LUBy = actor,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.CrdMemberVoucherTransactions.Add(vtx);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        var proj = await ProjectVouchersAsync([voucher]);
        return Ok(new
        {
            Success = true,
            VoucherNo = voucherNo,
            MemberPointVoucher = member.PointVoucher,
            Data = new { Crd_MemberVoucher = proj[0], AutoId = vtx.AutoId }
        });
    }

    // =========================================================================
    // 3b. BatchIssue (Phát hành lô Voucher theo danh sách hội viên / hạng / đại lý)
    // =========================================================================
    [HttpPost("/api/crd-member-voucher/batch-issue")]
    public async Task<IActionResult> BatchIssue([FromBody] BatchVoucherIssueReq? req)
    {
        if (req == null || req.PointVCTotal <= 0)
            return BadRequest(new { Success = false, Message = "PointVCTotal phải > 0." });

        var q = db.CrdMembers.Where(m => m.RegisStatus == LoyaltyConst.RegisStatus.Finish && m.MemberStatus == LoyaltyConst.MemberStatus.Approve);
        if (req.MemberNos is { Count: > 0 })
        {
            var targets = req.MemberNos.Select(x => x.Trim()).Where(x => x != "").ToList();
            q = q.Where(m => targets.Contains(m.MemberNo));
        }
        if (!string.IsNullOrWhiteSpace(req.CardTypeUse))
        {
            var ct = req.CardTypeUse.Trim();
            q = q.Where(m => m.CardTypeUse == ct);
        }
        if (!string.IsNullOrWhiteSpace(req.DLCodeRegis))
        {
            var dl = req.DLCodeRegis.Trim();
            q = q.Where(m => m.DLCodeRegis == dl);
        }

        var members = await q.Take(200).ToListAsync();
        if (members.Count == 0)
            return BadRequest(new { Success = false, Message = "Không có hội viên hợp lệ khớp điều kiện phát hành." });

        var now = NowUtc();
        var today = TodayStr();
        var actor = Actor(req.Actor);
        var expire = string.IsNullOrWhiteSpace(req.PointExpireDate) ? DateTime.UtcNow.AddMonths(6).ToString("yyyy-MM-dd") : req.PointExpireDate.Trim();
        var ptLimit = req.PointVCLimit ?? req.PointVCTotal;
        var qtyLimit = req.QtyUseVCLimit ?? 1;
        var prmCode = string.IsNullOrWhiteSpace(req.PrmVoucherCode) ? "PRM-VC-BATCH" : req.PrmVoucherCode.Trim();

        var issuedNos = new List<string>();
        foreach (var member in members)
        {
            var vcNo = $"VCB-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            issuedNos.Add(vcNo);
            db.CrdMemberVouchers.Add(new CrdMemberVoucherEntity
            {
                MemberNo = member.MemberNo,
                VoucherNo = vcNo,
                NetworkID = member.NetworkID,
                PointVCTotal = req.PointVCTotal,
                PointActualVCTotal = req.PointVCTotal,
                PointVCRemain = req.PointVCTotal,
                PointActualVCRemain = req.PointVCTotal,
                PointVCLimit = ptLimit,
                PointExpireDate = expire,
                QtyUseVCLimit = qtyLimit,
                QtyUseVCRemain = qtyLimit,
                FlagActive = "1",
                VoucherStatus = "AVAILABLE",
                CreateDTimeUTC = now,
                CreateBy = actor,
                LUDTimeUTC = now,
                LUBy = actor,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });

            member.PointVoucher = (member.PointVoucher ?? 0) + req.PointVCTotal;
            member.PointActualVoucher = (member.PointActualVoucher ?? 0) + req.PointVCTotal;
            member.LUDTimeUTC = now;
            member.LUBy = actor;

            db.CrdMemberVoucherTransactions.Add(new CrdMemberVoucherTransactionEntity
            {
                RefNo = vcNo,
                NetworkID = member.NetworkID,
                OrgID = member.OrgID,
                DLCode = member.DLCodeRegis,
                MemberNo = member.MemberNo,
                CardNo = $"{member.MemberNo}-01",
                CardTypeUse = member.CardTypeUse,
                CardTypeInit = member.CardTypeInit,
                DealPointType = LoyaltyConst.DealPointType.VoucherXM,
                PrmVoucherCode = prmCode,
                EffDateStart = today,
                EffDateEnd = expire,
                PointChTotal = req.PointVCTotal,
                PointActualChTotal = req.PointVCTotal,
                PointVCRemain = req.PointVCTotal,
                PointActualVCRemain = req.PointVCTotal,
                PointVCLimit = ptLimit,
                PointExpiryDate = expire,
                PointVCMemberRemain = member.PointVoucher,
                PointActualVCMemberRM = member.PointActualVoucher,
                QtyUseVCLimit = qtyLimit,
                QtyUseVCRemain = qtyLimit,
                CreateDate = today,
                CreateDTimeUTC = now,
                CreateBy = actor,
                LUDTimeUTC = now,
                LUBy = actor,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }

        await db.SaveChangesAsync();
        return Ok(new { Success = true, IssuedCount = issuedNos.Count, VoucherNos = issuedNos });
    }

    // =========================================================================
    // 4. Use (Sử dụng voucher VOUCHERSD — Transaction.cs:3204-3400)
    // =========================================================================
    [HttpPost("/api/crd-member-voucher/use"), HttpPost("/CrdMemberVoucher/Use")]
    public async Task<IActionResult> Use([FromBody] MemberVoucherUseReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo) || string.IsNullOrWhiteSpace(req.VoucherNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberVoucher_CheckDB_MemberVoucherNotFound, Message = "Thiếu MemberNo hoặc VoucherNo." });

        var pointUse = req.PointUse ?? 0;
        if (pointUse <= 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberVoucherTransaction_Perform_InvalidPointUseOrVoucherExpire, Message = "PointUse phải > 0." });

        var memberNo = req.MemberNo.Trim();
        var voucherNo = req.VoucherNo.Trim();

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo.ToLower() == memberNo.ToLower());
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {memberNo}." });
        if (!string.Equals(member.RegisStatus, LoyaltyConst.RegisStatus.Finish, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"Hội viên {memberNo} chưa FINISH." });
        if (!string.Equals(member.MemberStatus, LoyaltyConst.MemberStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"Hội viên {memberNo} chưa APPROVE." });

        var voucher = await db.CrdMemberVouchers.FirstOrDefaultAsync(v => v.MemberNo.ToLower() == memberNo.ToLower() && v.VoucherNo.ToLower() == voucherNo.ToLower());
        if (voucher == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberVoucher_CheckDB_MemberVoucherNotFound, Message = $"Không tìm thấy voucher {voucherNo}." });
        if (!string.Equals(voucher.FlagActive, "1", StringComparison.Ordinal))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberVoucher_CheckDB_FlagActiveNotMatched, Message = $"Voucher {voucherNo} không còn hiệu lực (FlagActive={voucher.FlagActive})." });

        var today = TodayStr();
        if (!string.IsNullOrWhiteSpace(voucher.PointExpireDate) && string.Compare(voucher.PointExpireDate, today, StringComparison.Ordinal) < 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberVoucherTransaction_Perform_InvalidPointUseOrVoucherExpire, Message = $"Voucher {voucherNo} đã hết hạn ({voucher.PointExpireDate})." });

        var remainBefore = voucher.PointVCRemain ?? 0;
        var limit = voucher.PointVCLimit ?? remainBefore;
        var qtyRemain = voucher.QtyUseVCRemain;
        if (pointUse > remainBefore || (limit > 0 && pointUse > limit) || (qtyRemain.HasValue && qtyRemain.Value <= 0))
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Crd_MemberVoucherTransaction_Perform_InvalidPointUseOrInvalidQtyUseOrVoucherExpire,
                Message = $"Không thể dùng {pointUse} điểm (Remain={remainBefore}, Limit={limit}, QtyRemain={qtyRemain})."
            });
        }

        var card = await db.CrdCards.AsNoTracking()
            .Where(c => c.MemberNo == member.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve)
            .OrderByDescending(c => c.CreateDTimeUTC)
            .FirstOrDefaultAsync();

        var now = NowUtc();
        var actor = Actor(req.Actor);
        var roRefNo = string.IsNullOrWhiteSpace(req.RefNo)
            ? $"RO-VC-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : req.RefNo.Trim();

        await using var tx = await db.Database.BeginTransactionAsync();

        voucher.PointVCRemain = remainBefore - pointUse;
        voucher.PointActualVCRemain = Math.Max(0, (voucher.PointActualVCRemain ?? remainBefore) - pointUse);
        if (voucher.QtyUseVCRemain.HasValue)
            voucher.QtyUseVCRemain = Math.Max(0, voucher.QtyUseVCRemain.Value - 1);
        if ((voucher.PointVCRemain ?? 0) <= 0 || (voucher.QtyUseVCRemain.HasValue && voucher.QtyUseVCRemain.Value <= 0))
            voucher.FlagActive = "0";
        voucher.LUDTimeUTC = now;
        voucher.LUBy = actor;
        voucher.LogLUDTimeUTC = now;
        voucher.LogLUBy = actor;

        member.PointVoucher = Math.Max(0, (member.PointVoucher ?? remainBefore) - pointUse);
        member.PointActualVoucher = Math.Max(0, (member.PointActualVoucher ?? remainBefore) - pointUse);
        member.LUDTimeUTC = now;
        member.LUBy = actor;
        member.LogLUDTimeUTC = now;
        member.LogLUBy = actor;

        var vtx = new CrdMemberVoucherTransactionEntity
        {
            RefNo = roRefNo,
            NetworkID = member.NetworkID,
            OrgID = member.OrgID,
            DLCode = string.IsNullOrWhiteSpace(req.DLCode) ? member.DLCodeRegis : req.DLCode.Trim(),
            MemberNo = member.MemberNo,
            CardNo = card?.CardNo ?? $"{member.MemberNo}-01",
            CardTypeUse = card?.CardTypeUse ?? member.CardTypeUse,
            CardTypeInit = card?.CardTypeInit ?? member.CardTypeInit,
            DealPointType = LoyaltyConst.DealPointType.VoucherSD,
            PrmVoucherCode = "PRM-VC-USE",
            EffDateStart = today,
            EffDateEnd = voucher.PointExpireDate ?? today,
            PointChTotal = -pointUse,
            PointActualChTotal = -pointUse,
            PointVCRemain = voucher.PointVCRemain,
            PointActualVCRemain = voucher.PointActualVCRemain,
            PointVCLimit = voucher.PointVCLimit,
            PointExpiryDate = voucher.PointExpireDate,
            PointVCMemberRemain = member.PointVoucher,
            PointActualVCMemberRM = member.PointActualVoucher,
            PointVCRO = pointUse,
            PointActualVCRO = pointUse,
            QtyUseVCLimit = voucher.QtyUseVCLimit,
            QtyUseVCRemain = voucher.QtyUseVCRemain,
            RefCode00 = req.RefCode00 ?? roRefNo,
            RefCode01 = voucher.VoucherNo,
            CreateDate = today,
            CreateDTimeUTC = now,
            CreateBy = actor,
            LUDTimeUTC = now,
            LUBy = actor,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.CrdMemberVoucherTransactions.Add(vtx);
        await db.SaveChangesAsync();

        // Tìm giao dịch tích VOUCHERXM gốc để ghi RptPE_MemberVoucherDeCreaseInst
        var refIc = await db.CrdMemberVoucherTransactions.AsNoTracking()
            .Where(x => x.MemberNo == member.MemberNo && x.RefNo == voucher.VoucherNo && x.DealPointType == LoyaltyConst.DealPointType.VoucherXM)
            .OrderByDescending(x => x.AutoId)
            .Select(x => x.AutoId)
            .FirstOrDefaultAsync();

        db.RptPeMemberVoucherDeCreaseInsts.Add(new RptPeMemberVoucherDeCreaseInstEntity
        {
            RptPEPDCInstNo = $"DTBVC.{DateTime.UtcNow:yyyyMMdd.HHmmssfff}",
            MemberNo = member.MemberNo,
            CardNo = vtx.CardNo,
            RefNoIC = refIc,
            RefNoDC = vtx.AutoId,
            NetworkID = member.NetworkID,
            VoucherNo = voucher.VoucherNo,
            PointDeCrease = -pointUse,
            PointActualDeCrease = -pointUse,
            CreateDTimeUTC = now,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        var proj = await ProjectVouchersAsync([voucher]);
        return Ok(new
        {
            Success = true,
            AutoId = vtx.AutoId,
            RefNo = roRefNo,
            PointVCRemain = voucher.PointVCRemain,
            MemberPointVoucher = member.PointVoucher,
            Data = new { Crd_MemberVoucher = proj[0] }
        });
    }

    // =========================================================================
    // 5. Update partial (KHÔNG wipe các cột không truyền)
    // =========================================================================
    [HttpPut("/api/crd-member-voucher/update"), HttpPost("/api/crd-member-voucher/update"), HttpPut("/CrdMemberVoucher/Update")]
    public async Task<IActionResult> Update([FromBody] MemberVoucherUpdateReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo) || string.IsNullOrWhiteSpace(req.VoucherNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberVoucher_CheckDB_MemberVoucherNotFound, Message = "Thiếu MemberNo hoặc VoucherNo." });

        var voucher = await db.CrdMemberVouchers.FirstOrDefaultAsync(v =>
            v.MemberNo.ToLower() == req.MemberNo.Trim().ToLower()
            && v.VoucherNo.ToLower() == req.VoucherNo.Trim().ToLower());
        if (voucher == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberVoucher_CheckDB_MemberVoucherNotFound, Message = "Không tìm thấy voucher." });

        if (req.PointVCLimit.HasValue) voucher.PointVCLimit = req.PointVCLimit.Value;
        if (req.QtyUseVCLimit.HasValue) voucher.QtyUseVCLimit = req.QtyUseVCLimit.Value;
        if (!string.IsNullOrWhiteSpace(req.PointExpireDate)) voucher.PointExpireDate = req.PointExpireDate.Trim();
        if (!string.IsNullOrWhiteSpace(req.FlagActive)) voucher.FlagActive = req.FlagActive.Trim();

        var now = NowUtc();
        var actor = Actor(req.Actor);
        voucher.LUDTimeUTC = now; voucher.LUBy = actor;
        voucher.LogLUDTimeUTC = now; voucher.LogLUBy = actor;

        await db.SaveChangesAsync();
        var proj = await ProjectVouchersAsync([voucher]);
        return Ok(new { Success = true, Data = new { Crd_MemberVoucher = proj[0] } });
    }

    // =========================================================================
    // 6. Crd_MemberVoucherTransaction/Search (Crd_MemberVoucherTransactionController.cs:31)
    // =========================================================================
    [HttpGet("/api/crd-member-voucher-tx/search"), HttpPost("/api/crd-member-voucher-tx/search")]
    public async Task<IActionResult> Search([FromBody] MemberVoucherTxSearchReq? body = null, [FromQuery] MemberVoucherTxSearchReq? query = null)
    {
        var req = body ?? query ?? new MemberVoucherTxSearchReq();
        var q = db.CrdMemberVoucherTransactions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(req.MemberNo))
        {
            var mNo = req.MemberNo.Trim().ToLowerInvariant();
            q = q.Where(x => x.MemberNo.ToLower() == mNo);
        }
        if (!string.IsNullOrWhiteSpace(req.CardNo))
        {
            var cNo = req.CardNo.Trim().ToLowerInvariant();
            q = q.Where(x => x.CardNo.ToLower() == cNo);
        }
        if (!string.IsNullOrWhiteSpace(req.VoucherNo))
        {
            var vNo = req.VoucherNo.Trim().ToLowerInvariant();
            q = q.Where(x => x.RefNo.ToLower() == vNo || (x.RefCode01 != null && x.RefCode01.ToLower() == vNo));
        }
        if (!string.IsNullOrWhiteSpace(req.TransactionNo ?? req.RefNo))
        {
            var tNo = (req.TransactionNo ?? req.RefNo)!.Trim().ToLowerInvariant();
            q = q.Where(x => x.RefNo.ToLower() == tNo);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDateFrom))
        {
            var d = req.CreateDateFrom.Trim();
            q = q.Where(x => string.Compare(x.CreateDate, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDateTo))
        {
            var d = req.CreateDateTo.Trim();
            q = q.Where(x => string.Compare(x.CreateDate, d) <= 0);
        }
        if (req.PointChTotalFrom.HasValue)
            q = q.Where(x => (x.PointChTotal ?? 0) >= req.PointChTotalFrom.Value);
        if (req.PointChTotalTo.HasValue)
            q = q.Where(x => (x.PointChTotal ?? 0) <= req.PointChTotalTo.Value);
        if (!string.IsNullOrWhiteSpace(req.DealPointType))
        {
            var types = req.DealPointType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => s.ToUpperInvariant()).ToList();
            if (types.Count > 0)
                q = q.Where(x => types.Contains(x.DealPointType.ToUpper()));
        }

        var rows = await q.OrderByDescending(x => x.AutoId).Take(200).ToListAsync();
        var projected = await ProjectVoucherTxAsync(rows);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberVoucherTransactionController.cs::Search — Crd_MemberVoucherTransaction",
            Data = new { DataList = projected }
        });
    }

    // =========================================================================
    // 7. Crd_MemberVoucherTransaction/Report (Crd_MemberVoucherTransactionController.cs:135)
    // =========================================================================
    [HttpGet("/api/crd-member-voucher-tx/report"), HttpPost("/api/crd-member-voucher-tx/report")]
    public async Task<IActionResult> Report([FromBody] MemberVoucherTxReportReq? body = null, [FromQuery] MemberVoucherTxReportReq? query = null)
    {
        var req = body ?? query ?? new MemberVoucherTxReportReq();
        if (string.IsNullOrWhiteSpace(req.CreateDTimeUTCFrom))
            return BadRequest(new { Success = false, ErrorCode = "invalid_CreateDTimeUTCFrom", Message = "invalid_CreateDTimeUTCFrom" });
        if (string.IsNullOrWhiteSpace(req.CreateDTimeUTCTo))
            return BadRequest(new { Success = false, ErrorCode = "invalid_CreateDTimeUTCTo", Message = "invalid_CreateDTimeUTCTo" });

        var rows = await ApplyReportFilter(req).OrderBy(x => x.AutoId).Take(500).AsNoTracking().ToListAsync();
        var projected = await ProjectVoucherTxAsync(rows);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberVoucherTransactionController.cs::Report — Crd_MemberVoucherTransaction",
            Data = new { DataList = projected }
        });
    }

    // =========================================================================
    // 8. Crd_MemberVoucherTransaction/ExportRpt (15 cột chuẩn GetImportDicColums)
    // =========================================================================
    [HttpGet("/api/crd-member-voucher-tx/export-rpt")]
    public async Task<IActionResult> ExportRpt([FromQuery] MemberVoucherTxReportReq? query = null)
    {
        var req = query ?? new MemberVoucherTxReportReq();
        if (string.IsNullOrWhiteSpace(req.CreateDTimeUTCFrom))
            return BadRequest(new { Success = false, ErrorCode = "invalid_CreateDTimeUTCFrom", Message = "invalid_CreateDTimeUTCFrom" });
        if (string.IsNullOrWhiteSpace(req.CreateDTimeUTCTo))
            return BadRequest(new { Success = false, ErrorCode = "invalid_CreateDTimeUTCTo", Message = "invalid_CreateDTimeUTCTo" });

        var rows = await ApplyReportFilter(req).OrderBy(x => x.AutoId).AsNoTracking().ToListAsync();
        if (rows.Count == 0)
            return BadRequest(new { Success = false, Message = "Không có dữ liệu" });

        var memberNos = rows.Select(r => r.MemberNo).Distinct().ToList();
        var members = await db.CrdMembers.AsNoTracking().Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);

        var autoIds = rows.Select(r => r.AutoId).Distinct().ToList();
        var distMap = await db.RptPeMemberVoucherDeCreaseInsts.AsNoTracking()
            .Where(d => autoIds.Contains(d.RefNoDC))
            .GroupBy(d => d.RefNoDC)
            .ToDictionaryAsync(g => g.Key, g => g.First().VoucherNo);

        static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder();
        sb.AppendLine("Số giao dịch,Số báo giá/Voucher,Đại lý giao dịch,Số tham chiếu,Mã hội viên,Tên hội viên,Hạng sử dụng,Hạng thực,Ngày giao dịch,Loại điểm,Tổng giá trị,Mã Voucher sử dụng,Mã kỳ xét hạng,Biển số xe,Ngày hết hạn sử dụng");
        foreach (var t in rows)
        {
            members.TryGetValue(t.MemberNo, out var m);
            // LEFT JOIN RptPE_MemberVoucherDeCreaseInst theo AutoId = RefNoDC (Transaction.cs:4971, 4980-4981)
            distMap.TryGetValue(t.AutoId, out var icVoucherNo);
            var vcUsed = t.DealPointType == LoyaltyConst.DealPointType.VoucherSD ? (icVoucherNo ?? t.RefCode01 ?? "") : "";
            sb.AppendLine(string.Join(",",
                Csv(t.AutoId.ToString()), Csv(t.RefNo), Csv(t.DLCode), Csv(t.RefCode00),
                Csv(t.MemberNo), Csv(m?.MemberName), Csv(t.CardTypeUse), Csv(t.CardTypeInit),
                Csv(t.CreateDate), Csv(t.DealPointType), Csv((t.PointChTotal ?? 0).ToString("0.##")),
                Csv(vcUsed), Csv(t.CardNo), Csv(m?.CarNo), Csv(t.PointExpiryDate)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_MemberVoucherTransaction_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");
    }

    private IQueryable<CrdMemberVoucherTransactionEntity> ApplyReportFilter(MemberVoucherTxReportReq req)
    {
        var q = db.CrdMemberVoucherTransactions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(req.DLCode))
        {
            var dl = req.DLCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DLCode.ToUpper() == dl);
        }
        if (!string.IsNullOrWhiteSpace(req.DealPointType))
        {
            var types = req.DealPointType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => s.ToUpperInvariant()).ToList();
            if (types.Count > 0)
                q = q.Where(x => types.Contains(x.DealPointType.ToUpper()));
        }
        if (!string.IsNullOrWhiteSpace(req.RefNo))
        {
            var r = req.RefNo.Trim().ToLowerInvariant();
            q = q.Where(x => x.RefNo.ToLower() == r);
        }
        if (req.AutoId.HasValue && req.AutoId.Value > 0)
            q = q.Where(x => x.AutoId == req.AutoId.Value);
        if (!string.IsNullOrWhiteSpace(req.VoucherNo))
        {
            var v = req.VoucherNo.Trim().ToLowerInvariant();
            q = q.Where(x => db.RptPeMemberVoucherDeCreaseInsts
                .Any(d => d.RefNoDC == x.AutoId && d.VoucherNo != null && d.VoucherNo.ToLower() == v));
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeUTCFrom))
        {
            var d = req.CreateDTimeUTCFrom.Trim();
            q = q.Where(x => string.Compare(x.CreateDate, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeUTCTo))
        {
            var d = req.CreateDTimeUTCTo.Trim();
            q = q.Where(x => string.Compare(x.CreateDate, d) <= 0);
        }
        return q;
    }
}

public class MemberVoucherGetReq { public string? MemberNo { get; set; } }
public class MemberVoucherSearchReq
{
    public string? MemberNo { get; set; }
    public string? VoucherNo { get; set; }
    public string? FlagActive { get; set; }
    public string? Q { get; set; }
}
public class MemberVoucherIssueReq
{
    public string? MemberNo { get; set; }
    public string? VoucherNo { get; set; }
    public double? PointVCTotal { get; set; }
    public double? PointActualVCTotal { get; set; }
    public double? PointVCLimit { get; set; }
    public string? PointExpireDate { get; set; }
    public double? QtyUseVCLimit { get; set; }
    public string? PrmVoucherCode { get; set; }
    public string? DLCode { get; set; }
    public string? RefCode00 { get; set; }
    public string? Actor { get; set; }
}

public class BatchVoucherIssueReq
{
    public List<string>? MemberNos { get; set; }
    public string? CardTypeUse { get; set; }
    public string? DLCodeRegis { get; set; }
    public string? PrmVoucherCode { get; set; }
    public double PointVCTotal { get; set; } = 500;
    public double? PointVCLimit { get; set; }
    public double? QtyUseVCLimit { get; set; } = 1;
    public string? PointExpireDate { get; set; }
    public string? Actor { get; set; }
}
public class MemberVoucherUseReq
{
    public string? MemberNo { get; set; }
    public string? VoucherNo { get; set; }
    public double? PointUse { get; set; }
    public string? RefNo { get; set; }
    public string? RefCode00 { get; set; }
    public string? DLCode { get; set; }
    public string? Actor { get; set; }
}
public class MemberVoucherUpdateReq
{
    public string? MemberNo { get; set; }
    public string? VoucherNo { get; set; }
    public double? PointVCLimit { get; set; }
    public double? QtyUseVCLimit { get; set; }
    public string? PointExpireDate { get; set; }
    public string? FlagActive { get; set; }
    public string? Actor { get; set; }
}
public class MemberVoucherTxSearchReq
{
    public string? TransactionNo { get; set; }
    public string? RefNo { get; set; }
    public string? MemberNo { get; set; }
    public string? VoucherNo { get; set; }
    public string? CardNo { get; set; }
    public string? CreateDateFrom { get; set; }
    public string? CreateDateTo { get; set; }
    public double? PointChTotalFrom { get; set; }
    public double? PointChTotalTo { get; set; }
    public string? DealPointType { get; set; }
}
public class MemberVoucherTxReportReq
{
    public string? DLCode { get; set; }
    public string? DealPointType { get; set; }
    public string? RefNo { get; set; }
    public string? VoucherNo { get; set; }
    public string? CreateDTimeUTCFrom { get; set; }
    public string? CreateDTimeUTCTo { get; set; }
    public long? AutoId { get; set; }
}
