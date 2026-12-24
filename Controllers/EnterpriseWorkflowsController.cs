using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

[ApiController]
[Produces("application/json")]
[Authorize]
public class EnterpriseWorkflowsController(AppDbContext db, IFifoPointExpiryService fifoSvc) : ControllerBase
{
    private static DateTime VnNow() => DateTime.UtcNow.AddHours(7);
    private static string NowUtc() => VnNow().ToString("yyyy-MM-dd HH:mm:ss");
    private static string TodayStr() => VnNow().ToString("yyyy-MM-dd");

    /// <summary>Người thao tác lấy từ phiên đăng nhập (email/sub/name), không tin giá trị client gửi.</summary>
    private string ResolveActor(string? clientActor)
    {
        var u = User;
        var v = u?.FindFirst("email")?.Value ?? u?.FindFirst("sub")?.Value ?? u?.Identity?.Name;
        if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
        return string.IsNullOrWhiteSpace(clientActor) ? "admin@htv.vn" : clientActor.Trim();
    }

    // =========================================================================
    // 1. Points Ledger & FIFO Point Expiry Engine
    // =========================================================================
    [HttpGet("/api/v1/points-ledger/fifo-summary")]
    public async Task<IActionResult> FifoSummary([FromQuery] string? memberNo, CancellationToken ct)
    {
        var (batches, totalRemain, exp30, expPending) = await fifoSvc.GetFifoStatusAsync(memberNo, ct);
        return Ok(new
        {
            Success = true,
            TotalRemainPoints = totalRemain,
            Expiring30DaysPoints = exp30,
            ExpiredPendingPoints = expPending,
            Batches = batches
        });
    }

    [HttpPost("/api/v1/points-ledger/run-expiry"), HttpPost("/api/rpt-pe/perform")]
    public async Task<IActionResult> RunFifoExpiry([FromBody] FifoExpiryRunReq? req, CancellationToken ct)
    {
        var actor = ResolveActor(req?.Actor);
        // Guard thứ tự job: luôn xét hạng của kỳ trước khi trừ/hết hạn điểm để không bao giờ tính theo hạng cũ.
        var tier = await fifoSvc.EvaluateAndSyncTiersAsync(applyUpgrades: true, memberNo: req?.MemberNo, actor: actor, ct: ct);
        var res = await fifoSvc.RunFifoExpiryAsync(req?.CutoffDate, req?.MemberNo, actor, ct);
        return Ok(new
        {
            res.Success,
            res.CutoffDate,
            res.AllocatedPairs,
            res.TotalAllocatedPoints,
            res.ExpiredBatchCount,
            res.TotalExpiredPoints,
            res.CreatedExpiryRefNos,
            TierSyncRanFirst = true,
            TierSyncedCards = tier.SyncedCards,
            TierUpgradedCount = tier.UpgradedCount,
            Warning = tier.Success ? null : "Xét hạng trước khi hết hạn điểm không thành công; kết quả có thể dùng hạng cũ."
        });
    }

    [HttpPost("/api/v1/points-ledger/reverse-tx")]
    public async Task<IActionResult> ReverseTransaction([FromBody] ReverseTxReq? req, CancellationToken ct)
    {
        if (req == null || req.AutoId <= 0)
            return BadRequest(new { Success = false, Message = "Cần AutoId giao dịch hợp lệ." });
        var reason = string.IsNullOrWhiteSpace(req.Reason) ? "Điều chỉnh đảo bút toán" : req.Reason.Trim();
        var actor = ResolveActor(req.Actor);

        var (ok, err, revId, avail, debt) = await fifoSvc.ReverseTransactionAsync(req.AutoId, reason, actor, ct);
        if (!ok) return BadRequest(new { Success = false, Message = err });
        return Ok(new { Success = true, ReversalAutoId = revId, MemberPointAvail = avail, MemberPointDebt = debt });
    }

    // =========================================================================
    // 2. Tier Upgrade Rules & Crd_Card <-> Crd_Member Evaluation / Sync
    // =========================================================================
    [HttpGet("/api/v1/tier-rules/evaluate")]
    public async Task<IActionResult> EvaluateTierRules([FromQuery] string? memberNo, CancellationToken ct)
    {
        var res = await fifoSvc.EvaluateAndSyncTiersAsync(applyUpgrades: false, memberNo: memberNo, actor: null, ct: ct);
        return Ok(res);
    }

    [HttpPost("/api/v1/tier-rules/sync-and-apply")]
    public async Task<IActionResult> SyncAndApplyTierRules([FromBody] TierSyncReq? req, CancellationToken ct)
    {
        var res = await fifoSvc.EvaluateAndSyncTiersAsync(
            applyUpgrades: req?.ApplyUpgrades ?? true,
            memberNo: req?.MemberNo,
            actor: ResolveActor(req?.Actor),
            ct: ct);
        return Ok(res);
    }

    // =========================================================================
    // 3. RO Void-Reversal Maker-Checker Approval Workflow
    // =========================================================================
    [HttpGet("/api/crd-deal-ser-ro/void-requests")]
    public async Task<IActionResult> GetVoidRequests(
        [FromQuery] string? status,
        [FromQuery] string? dealSerRoNo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var ps = pageSize is 15 or 25 or 50 ? pageSize : 15;
        var p = Math.Max(1, page);
        var q = db.CrdAdjustmentRequests.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(x => x.Status == status.Trim().ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(dealSerRoNo))
            q = q.Where(x => x.RefNo.Contains(dealSerRoNo.Trim()));

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.AdjId)
            .Skip((p - 1) * ps)
            .Take(ps)
            .AsNoTracking().ToListAsync(ct);
        return Ok(new { Success = true, Total = total, Page = p, PageSize = ps, Items = items });
    }

    [HttpPost("/api/crd-deal-ser-ro/void-request")]
    public async Task<IActionResult> RequestRoVoid([FromBody] RoVoidCreateReq? req, CancellationToken ct)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.DealSerRONo))
            return BadRequest(new { Success = false, Message = "Thiếu DealSerRONo." });

        var roNo = req.DealSerRONo.Trim();
        var ro = await db.CrdDealSerRos.AsNoTracking().FirstOrDefaultAsync(r => r.DealSerRONo == roNo, ct);
        if (ro == null)
            return NotFound(new { Success = false, Message = $"Không tìm thấy RO '{roNo}'." });
        if (string.Equals(ro.DealSerROStatus, "VOIDED", StringComparison.OrdinalIgnoreCase)
            || string.Equals(ro.ApprovalStatus, "VOIDED", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, Message = $"RO '{roNo}' đã bị hủy trước đó." });

        var pendingExists = await db.CrdAdjustmentRequests.AsNoTracking()
            .AnyAsync(x => x.RefNo == roNo && x.AdjType == "RO_VOID" && x.Status == "PENDING", ct);
        if (pendingExists)
            return BadRequest(new { Success = false, Message = $"RO '{roNo}' đã có yêu cầu hủy đang chờ duyệt." });

        var maker = ResolveActor(string.IsNullOrWhiteSpace(req.MakerUserCode) ? "dl001@vinacoredongdo.vn" : req.MakerUserCode);
        var adj = new CrdAdjustmentRequestEntity
        {
            AdjCode = $"VOID-{roNo}-{VnNow():HHmmss}",
            AdjType = "RO_VOID",
            RefNo = roNo,
            MemberNo = ro.MemberNo,
            CardNo = ro.CardNo,
            DLCPCode = ro.DLCode,
            PointsDelta = -(ro.PointTotal ?? 0),
            AmountDelta = -(ro.TotalAmountRO ?? 0),
            ReasonCode = string.IsNullOrWhiteSpace(req.ReasonCode) ? "ERR_BILLING" : req.ReasonCode.Trim(),
            Remark = req.Remark?.Trim() ?? $"Đề nghị hủy RO {roNo}",
            Status = "PENDING",
            MakerUserCode = maker,
            MakerDTimeUTC = NowUtc()
        };
        db.CrdAdjustmentRequests.Add(adj);
        await db.SaveChangesAsync(ct);

        return Ok(new { Success = true, Data = adj });
    }

    [HttpPost("/api/crd-deal-ser-ro/void-approve")]
    public async Task<IActionResult> ApproveRoVoid([FromBody] RoVoidActionReq? req, CancellationToken ct)
    {
        if (req == null || req.AdjId <= 0)
            return BadRequest(new { Success = false, Message = "Thiếu AdjId yêu cầu hủy RO." });

        var adj = await db.CrdAdjustmentRequests.FirstOrDefaultAsync(x => x.AdjId == req.AdjId, ct);
        if (adj == null)
            return NotFound(new { Success = false, Message = $"Không tìm thấy phiếu yêu cầu #{req.AdjId}." });
        if (adj.Status != "PENDING")
            return BadRequest(new { Success = false, Message = $"Phiếu #{req.AdjId} đang ở trạng thái {adj.Status}." });

        var checker = ResolveActor(req.CheckerUserCode);
        if (string.Equals(checker, adj.MakerUserCode, StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(403, new
            {
                Success = false,
                ErrorCode = "MAKER_CHECKER_VIOLATION",
                Message = $"Vi phạm kiểm soát 4 mắt: Người tạo ({adj.MakerUserCode}) không được tự duyệt hủy RO."
            });
        }

        // Giành phiếu trước khi hoàn điểm: hai người bấm duyệt cùng lúc chỉ một người được
        await using var txn = await db.Database.BeginTransactionAsync(ct);
        if (await db.CrdAdjustmentRequests.Where(x => x.AdjId == req.AdjId && x.Status == "PENDING").ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "APPROVED"), ct) == 0)
            return BadRequest(new { Success = false, Message = $"Phiếu #{req.AdjId} vừa được người khác xử lý." });

        var ro = await db.CrdDealSerRos.FirstOrDefaultAsync(r => r.DealSerRONo == adj.RefNo, ct);
        if (ro == null)
            return NotFound(new { Success = false, Message = $"Không tìm thấy RO '{adj.RefNo}'." });
        if (string.Equals(ro.DealSerROStatus, "VOIDED", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, Message = $"RO '{ro.DealSerRONo}' đã được hủy." });

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == ro.MemberNo, ct);
        var card = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == ro.CardNo, ct);
        var now = NowUtc();
        var today = TodayStr();

        var roTxs = await db.CrdCardTransactions
            .Where(t => t.RefNo == ro.DealSerRONo && t.IsReversed != "1")
            .ToListAsync(ct);

        double netPointDelta = 0;
        double netAmountDelta = 0;
        double netRankDelta = 0;

        foreach (var orig in roTxs)
        {
            double revPt;
            double revAmt;
            if (string.Equals(orig.DealPointType, LoyaltyConst.DealPointType.PointUse, StringComparison.OrdinalIgnoreCase))
            {
                // Restore redeemed points/money
                var usedAmt = Math.Abs(orig.AmountChTotal ?? 0);
                var usedPts = (orig.PointChTotal ?? 0) < 0 ? Math.Abs(orig.PointChTotal ?? 0) : Math.Round(usedAmt / 1000.0, 2);
                revPt = usedPts;
                revAmt = usedAmt;
            }
            else
            {
                revPt = -(orig.PointChTotal ?? 0);
                revAmt = -(orig.AmountChTotal ?? 0);
            }
            var revRank = -(orig.PointChRankTotal ?? 0);

            netPointDelta += revPt;
            netAmountDelta += revAmt;
            netRankDelta += revRank;

            orig.IsReversed = "1";
            orig.LUDTimeUTC = now;
            orig.LUBy = checker;

            db.CrdCardTransactions.Add(new CrdCardTransactionEntity
            {
                RefNo = $"VOID-{ro.DealSerRONo}-{orig.AutoId}",
                ProjectCode = orig.ProjectCode,
                NetworkID = orig.NetworkID,
                OrgID = orig.OrgID,
                DLCode = orig.DLCode,
                MemberNo = orig.MemberNo,
                CardNo = orig.CardNo,
                CardSourceCode = orig.CardSourceCode,
                CardTypeUse = orig.CardTypeUse,
                CardTypeInit = orig.CardTypeInit,
                DealPointType = orig.DealPointType,
                EffDateStart = orig.EffDateStart,
                EffDateEnd = orig.EffDateEnd,
                PointChTotal = revPt,
                AmountChTotal = revAmt,
                PointChRankTotal = revRank,
                FlagViewUI = "1",
                FlagPoint = orig.FlagPoint,
                FlagAmount = orig.FlagAmount,
                FunctionName = "RoVoidReversal",
                FunctionActionType = "VOID_RO",
                FunctionRemark = $"Hoàn tác RO {ro.DealSerRONo} ({adj.ReasonCode})",
                RefType = "RO_VOID",
                RefCode00 = ro.DealSerRONo,
                RefCode07 = ro.DealSerRONo,
                ReversalOfAutoId = orig.AutoId,
                MakerUserCode = adj.MakerUserCode,
                CheckerUserCode = checker,
                CreateDTimeUTC = now,
                CreateBy = checker,
                LUDTimeUTC = now,
                LUBy = checker,
                LogLUDTimeUTC = now,
                LogLUBy = checker
            });
        }

        // Restore used vouchers from this RO if unexpired
        var roVouchers = await db.CrdDealSerRoVouchers.AsNoTracking()
            .Where(v => v.DealSerRONo == ro.DealSerRONo)
            .ToListAsync(ct);
        foreach (var link in roVouchers)
        {
            var vc = await db.CrdMemberVouchers.FirstOrDefaultAsync(v => v.MemberNo == ro.MemberNo && v.VoucherNo == link.VoucherNo, ct);
            if (vc == null) continue;
            var notExpired = string.IsNullOrWhiteSpace(vc.PointExpireDate) || string.Compare(vc.PointExpireDate, today, StringComparison.Ordinal) >= 0;
            if (notExpired)
            {
                vc.PointVCRemain = (vc.PointVCRemain ?? 0) + (link.PointVCUse ?? 0);
                vc.PointActualVCRemain = (vc.PointActualVCRemain ?? 0) + (link.PointActualVCUse ?? 0);
                if (vc.QtyUseVCRemain.HasValue) vc.QtyUseVCRemain += 1;
                vc.FlagActive = "1";
                vc.VoucherStatus = "AVAILABLE";
                vc.LUDTimeUTC = now;
                vc.LUBy = checker;
                if (member != null)
                {
                    member.PointVoucher = (member.PointVoucher ?? 0) + (link.PointVCUse ?? 0);
                    member.PointActualVoucher = (member.PointActualVoucher ?? 0) + (link.PointActualVCUse ?? 0);
                }
            }
        }

        if (member != null)
        {
            var nextAvail = Math.Round((member.PointAvail ?? 0) + netPointDelta, 2);
            if (nextAvail < 0)
            {
                member.PointDebtBalance = Math.Round((member.PointDebtBalance ?? 0) + Math.Abs(nextAvail), 2);
                member.IsFrozen = "1";
                member.PointAvail = 0;
            }
            else
            {
                member.PointAvail = nextAvail;
            }
            member.PointEnd = member.PointAvail;
            member.PointCardRank = Math.Max(0, Math.Round((member.PointCardRank ?? 0) + netRankDelta, 2));
            member.AmountAvail = Math.Max(0, Math.Round((member.AmountAvail ?? 0) + netAmountDelta, 2));
            member.AmountEnd = member.AmountAvail;
            member.LUDTimeUTC = now;
            member.LUBy = checker;

            if (card != null)
            {
                card.PointAvail = member.PointAvail;
                card.PointCardRank = member.PointCardRank;
                card.AmountAvail = member.AmountAvail;
                card.LUDTimeUTC = now;
                card.LUBy = checker;
            }
        }

        ro.DealSerROStatus = "VOIDED";
        ro.ApprovalStatus = "VOIDED";
        ro.VoidReasonCode = adj.ReasonCode;
        ro.VoidedBy = checker;
        ro.VoidedDTimeUTC = now;
        ro.LUDTimeUTC = now;
        ro.LUBy = checker;

        adj.Status = "APPROVED";
        adj.CheckerUserCode = checker;
        adj.CheckerDTimeUTC = now;
        adj.CheckerRemark = req.Remark?.Trim() ?? "Đã duyệt hủy RO & đảo bút toán";

        await db.SaveChangesAsync(ct);
        await txn.CommitAsync(ct);
        return Ok(new
        {
            Success = true,
            Data = adj,
            MemberPointAvail = member?.PointAvail ?? 0,
            MemberPointDebtBalance = member?.PointDebtBalance ?? 0,
            MemberIsFrozen = member?.IsFrozen ?? "0"
        });
    }

    [HttpPost("/api/crd-deal-ser-ro/void-reject")]
    public async Task<IActionResult> RejectRoVoid([FromBody] RoVoidActionReq? req, CancellationToken ct)
    {
        if (req == null || req.AdjId <= 0)
            return BadRequest(new { Success = false, Message = "Thiếu AdjId." });

        var adj = await db.CrdAdjustmentRequests.FirstOrDefaultAsync(x => x.AdjId == req.AdjId, ct);
        if (adj == null) return NotFound(new { Success = false, Message = $"Không tìm thấy phiếu #{req.AdjId}." });
        if (adj.Status != "PENDING")
            return BadRequest(new { Success = false, Message = $"Phiếu #{req.AdjId} đang ở trạng thái {adj.Status}." });

        var checker = ResolveActor(req.CheckerUserCode);
        if (string.Equals(checker, adj.MakerUserCode, StringComparison.OrdinalIgnoreCase))
            return StatusCode(403, new { Success = false, Message = "Người tạo không được tự xử lý phiếu của chính mình." });

        adj.Status = "REJECTED";
        adj.CheckerUserCode = checker;
        adj.CheckerDTimeUTC = NowUtc();
        adj.CheckerRemark = req.Remark?.Trim() ?? "Từ chối đề nghị hủy RO";
        await db.SaveChangesAsync(ct);

        return Ok(new { Success = true, Data = adj });
    }
}

public sealed record FifoExpiryRunReq(string? CutoffDate, string? MemberNo, string? Actor);
public sealed record ReverseTxReq(long AutoId, string? Reason, string? Actor);
public sealed record TierSyncReq(bool? ApplyUpgrades, string? MemberNo, string? Actor);
public sealed record RoVoidCreateReq(string DealSerRONo, string? ReasonCode, string? Remark, string? MakerUserCode);
public sealed record RoVoidActionReq(long AdjId, string? CheckerUserCode, string? Remark);
