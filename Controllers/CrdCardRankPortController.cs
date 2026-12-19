using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Crd_CardRankController.cs — Crd_CardRank (Search/CalcRank theo luật 20260810,
/// SearchForMember, ApproveRankKeep, ApproveRankDown, ApproveRankUp, Export + quản lý Mst_RankPolicy).
/// </summary>
[Authorize]
public class CrdCardRankController(AppDbContext db) : ControllerBase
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
    private static string TodayStr() => DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
    // Ưu tiên danh tính từ phiên đăng nhập (email/sub/name); chỉ dùng giá trị client gửi khi không có phiên.
    private string Actor(string? user)
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
        return string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }

    private async Task<string> GenCardNoAsync(string memberNo)
    {
        var count = await db.CrdCards.AsNoTracking().CountAsync(c => c.MemberNo == memberNo);
        var idx = count + 1;
        while (await db.CrdCards.AnyAsync(c => c.CardNo == $"{memberNo}-{idx:D2}"))
            idx++;
        return $"{memberNo}-{idx:D2}";
    }

    private async Task<string> GenCardRankNoAsync()
    {
        var existing = await db.CrdCardRanks.AsNoTracking()
            .Select(r => r.CardRankNo)
            .ToListAsync();
        long maxNum = 0;
        foreach (var no in existing)
        {
            if (no.StartsWith("CR", StringComparison.OrdinalIgnoreCase) && long.TryParse(no[2..], out var n) && n > maxNum)
                maxNum = n;
        }
        return $"CR{(maxNum + 1):D8}";
    }

    /// <summary>
    /// Thuật toán xét hạng 20260810 (Crd_Card_CalcRank_New20260810X trong CardRank.cs:7580-7930):
    /// 1) Hạng N không xét duy trì → hết kỳ nếu chưa lên S thì về I (DOWN).
    /// 2) Hạng S/G/P: nếu PointCardRank >= PointKeepBegin && QtyVisitAvail >= QtyVisitKeepBegin → KEEP;
    ///    ngược lại chọn hạng cao nhất phía dưới (bỏ qua N) mà vẫn đủ điều kiện KeepBegin → DOWN.
    /// 3) Nếu RankActionType == KEEP thì CardTypeInitExpect = CardTypeUseExpect (CardRank.cs:7865).
    /// </summary>
    public static (string CardTypeUseExpect, string CardTypeInitExpect, string RankActionType, MstRankPolicyEntity? Policy)
        EvaluateCardRank(CrdCardEntity cc, CrdMemberEntity cm, List<MstRankPolicyEntity> policies)
    {
        var activePolicies = policies.Where(p => p.FlagActive == "1").OrderBy(p => p.Value).ToList();
        var policyMap = activePolicies.ToDictionary(p => p.CardType, StringComparer.OrdinalIgnoreCase);

        string ResolveExpect(string currentType)
        {
            if (!policyMap.TryGetValue(currentType, out var cur))
                return currentType;

            if (string.Equals(cur.CardType, LoyaltyConst.CardType.N, StringComparison.OrdinalIgnoreCase))
            {
                var downN = activePolicies
                    .Where(p => p.Value < cur.Value && !string.Equals(p.CardType, LoyaltyConst.CardType.N, StringComparison.OrdinalIgnoreCase)
                        && (cm.PointCardRank ?? 0) >= p.PointKeepBegin && (cm.QtyVisitAvail ?? 0) >= p.QtyVisitKeepBegin)
                    .OrderByDescending(p => p.Value)
                    .FirstOrDefault();
                return downN?.CardType ?? LoyaltyConst.CardType.I;
            }

            if ((cm.PointCardRank ?? 0) >= cur.PointKeepBegin && (cm.QtyVisitAvail ?? 0) >= cur.QtyVisitKeepBegin)
                return cur.CardType;

            var downTarget = activePolicies
                .Where(p => p.Value < cur.Value && !string.Equals(p.CardType, LoyaltyConst.CardType.N, StringComparison.OrdinalIgnoreCase)
                    && (cm.PointCardRank ?? 0) >= p.PointKeepBegin && (cm.QtyVisitAvail ?? 0) >= p.QtyVisitKeepBegin)
                .OrderByDescending(p => p.Value)
                .FirstOrDefault();
            return downTarget?.CardType ?? LoyaltyConst.CardType.I;
        }

        if (policyMap.TryGetValue(cc.CardTypeUse, out var curUsePolicy))
        {
            var nextUp = activePolicies
                .Where(p => p.Value > curUsePolicy.Value && !string.Equals(p.CardType, LoyaltyConst.CardType.N, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.Value)
                .FirstOrDefault();
            if (nextUp != null && (cm.PointCardRank ?? 0) >= curUsePolicy.PointUpBegin && (cm.QtyVisitAvail ?? 0) >= curUsePolicy.QtyVisitUpBegin)
            {
                return (nextUp.CardType, nextUp.CardType, "UP", curUsePolicy);
            }
        }

        var useExpect = ResolveExpect(cc.CardTypeUse);
        var initExpectRaw = ResolveExpect(cc.CardTypeInit);
        var action = !string.Equals(cc.CardTypeUse, useExpect, StringComparison.OrdinalIgnoreCase) ? "DOWN" : "KEEP";
        var initExpect = action == "KEEP" ? useExpect : initExpectRaw;
        policyMap.TryGetValue(cc.CardTypeUse, out var curPolicy);

        return (useExpect, initExpect, action, curPolicy);
    }

    private async Task<List<CalcRankItemDto>> ComputeCalcRankListAsync(CrdCardRankSearchReq req)
    {
        var statusFilter = string.IsNullOrWhiteSpace(req.CardStatus) ? LoyaltyConst.CardStatus.Approve : req.CardStatus.Trim().ToUpperInvariant();
        var cards = await db.CrdCards.AsNoTracking()
            .Where(c => c.CardStatus != null && c.CardStatus.ToUpper() == statusFilter)
            .ToListAsync();
        var memberNos = cards.Select(c => c.MemberNo).Distinct().ToList();
        var members = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);
        var policies = await db.MstRankPolicies.AsNoTracking().Where(p => p.FlagActive == "1").ToListAsync();

        var results = new List<CalcRankItemDto>();
        foreach (var cc in cards)
        {
            if (!members.TryGetValue(cc.MemberNo, out var cm)) continue;

            if (!string.IsNullOrWhiteSpace(req.EffDateEnd))
            {
                var effEnd = req.EffDateEnd.Trim();
                if (effEnd.Length == 7)
                {
                    if (string.IsNullOrWhiteSpace(cc.EffDateEnd) || !cc.EffDateEnd.StartsWith(effEnd, StringComparison.Ordinal))
                        continue;
                }
                else if (!string.Equals(cc.EffDateEnd, effEnd, StringComparison.Ordinal))
                    continue;
            }
            else if (!string.IsNullOrWhiteSpace(req.EvalMonth))
            {
                var ym = req.EvalMonth.Trim();
                if (string.IsNullOrWhiteSpace(cc.EffDateEnd) || !cc.EffDateEnd.StartsWith(ym, StringComparison.Ordinal))
                    continue;
            }
            if (!string.IsNullOrWhiteSpace(req.MemberNo) && !string.Equals(cc.MemberNo, req.MemberNo.Trim(), StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrWhiteSpace(req.CardNo) && !string.Equals(cc.CardNo, req.CardNo.Trim(), StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrWhiteSpace(req.CardTypeUse) && !string.Equals(cc.CardTypeUse, req.CardTypeUse.Trim(), StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrWhiteSpace(req.CarNo) && !string.Equals(cm.CarNo, req.CarNo.Trim(), StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrWhiteSpace(req.VIN) && !string.Equals(cm.VIN, req.VIN.Trim(), StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrWhiteSpace(req.PhoneNo) && !string.Equals(cm.PhoneNo, req.PhoneNo.Trim(), StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrWhiteSpace(req.FlagExceptionally) && !string.Equals(cm.FlagExceptionally ?? "0", req.FlagExceptionally.Trim(), StringComparison.Ordinal))
                continue;

            var (useExpect, initExpect, actionType, policy) = EvaluateCardRank(cc, cm, policies);
            if (!string.IsNullOrWhiteSpace(req.RankActionType) && !string.Equals(actionType, req.RankActionType.Trim(), StringComparison.OrdinalIgnoreCase))
                continue;

            results.Add(new CalcRankItemDto
            {
                CardNo = cc.CardNo,
                MemberNo = cc.MemberNo,
                MemberName = cm.MemberName,
                PhoneNo = cm.PhoneNo,
                CarNo = cm.CarNo,
                VIN = cm.VIN,
                DLCodeRegis = cm.DLCodeRegis,
                DLCodeExceptionally = cc.DLCodeExceptionally,
                FlagExceptionally = cc.FlagExceptionally,
                CardStatus = cc.CardStatus,
                CardTypeUse = cc.CardTypeUse,
                CardTypeInit = cc.CardTypeInit,
                CardTypeUseExpect = useExpect,
                CardTypeInitExpect = initExpect,
                RankActionType = actionType,
                PointCardRank = cc.PointCardRank ?? 0,
                AmountAvail = cc.AmountAvail ?? 0,
                QtyVisitAvail = cc.QtyVisitAvail ?? 0,
                PointKeepBegin = policy?.PointKeepBegin ?? 0,
                QtyVisitKeepBegin = policy?.QtyVisitKeepBegin ?? 0,
                MRP_RankPolicyCode = policy?.RankPolicyCode ?? "RP2022",
                EffDateStart = cc.EffDateStart,
                EffDateEnd = cc.EffDateEnd,
                PointEnd = cm.PointEnd ?? 0,
                AmountEnd = cm.AmountEnd ?? 0,
                QtyVisitEnd = cm.QtyVisitEnd ?? 0
            });
        }

        return results.OrderBy(x => x.EffDateEnd).ThenBy(x => x.CardNo).ToList();
    }

    // =========================================================================
    // 1. Search (Crd_CardRankController.cs:30 → WA_Crd_Card_CalcRank)
    // =========================================================================
    [HttpPost("/api/crd-card-rank/search"), HttpGet("/api/crd-card-rank/search"), HttpPost("/Crd_CardRank/Search")]
    public async Task<IActionResult> Search([FromBody] CrdCardRankSearchReq? body = null, [FromQuery] CrdCardRankSearchReq? query = null)
    {
        var req = body ?? query ?? new CrdCardRankSearchReq();
        var list = await ComputeCalcRankListAsync(req);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_CardRankController.cs::Search -> WA_Crd_Card_CalcRank — Crd_CardRank",
            Data = new { DataList = list }
        });
    }

    // =========================================================================
    // 2. SearchForMember (Crd_CardRankController.cs:97 → WA_Crd_CardRank_Get)
    // =========================================================================
    [HttpPost("/api/crd-card-rank/search-for-member"), HttpGet("/api/crd-card-rank/search-for-member"), HttpPost("/Crd_CardRank/SearchForMember")]
    public async Task<IActionResult> SearchForMember([FromBody] CrdCardRankMemberSearchReq? body = null, [FromQuery] CrdCardRankMemberSearchReq? query = null)
    {
        var req = body ?? query ?? new CrdCardRankMemberSearchReq();

        var bq = db.CrdCardBefores.AsNoTracking();
        var aq = db.CrdCardAfters.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(req.CardNo))
        {
            var cardNo = req.CardNo.Trim().ToLowerInvariant();
            var matchedNos = await db.CrdCardBefores.AsNoTracking()
                .Where(b => b.CardNo.ToLower() == cardNo)
                .Select(b => b.CardRankNo)
                .Union(db.CrdCardAfters.AsNoTracking()
                    .Where(a => a.CardNo.ToLower() == cardNo)
                    .Select(a => a.CardRankNo))
                .ToListAsync();
            bq = bq.Where(b => matchedNos.Contains(b.CardRankNo));
            aq = aq.Where(a => matchedNos.Contains(a.CardRankNo));
        }

        if (!string.IsNullOrWhiteSpace(req.MemberNo))
        {
            var mNo = req.MemberNo.Trim().ToLowerInvariant();
            bq = bq.Where(b => b.MemberNo.ToLower() == mNo);
            aq = aq.Where(a => a.MemberNo.ToLower() == mNo);
        }

        if (!string.IsNullOrWhiteSpace(req.IDCardNo) || !string.IsNullOrWhiteSpace(req.DLCode))
        {
            var mq = db.CrdMembers.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(req.IDCardNo))
            {
                var idCard = req.IDCardNo.Trim().ToLowerInvariant();
                mq = mq.Where(m => m.IDCardNo.ToLower() == idCard);
            }
            if (!string.IsNullOrWhiteSpace(req.DLCode))
            {
                var dl = req.DLCode.Trim().ToUpperInvariant();
                mq = mq.Where(m => m.DLCodeRegis.ToUpper() == dl);
            }
            var mNos = mq.Select(m => m.MemberNo);
            bq = bq.Where(b => mNos.Contains(b.MemberNo));
            aq = aq.Where(a => mNos.Contains(a.MemberNo));
        }

        if (!string.IsNullOrWhiteSpace(req.EffDateStartFrom))
        {
            var d = req.EffDateStartFrom.Trim();
            aq = aq.Where(a => string.Compare(a.CreateDTimeUTC, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.EffDateStartTo))
        {
            var d = req.EffDateStartTo.Trim();
            if (d.Length == 10) d += " 23:59:59";
            aq = aq.Where(a => string.Compare(a.CreateDTimeUTC, d) <= 0);
        }

        var befores = await bq.AsNoTracking().ToListAsync();
        var afters = await aq.ToListAsync();

        IEnumerable<string> rankNos;
        if (!string.IsNullOrWhiteSpace(req.CardNo) || !string.IsNullOrWhiteSpace(req.MemberNo)
            || !string.IsNullOrWhiteSpace(req.IDCardNo) || !string.IsNullOrWhiteSpace(req.DLCode)
            || !string.IsNullOrWhiteSpace(req.EffDateStartFrom) || !string.IsNullOrWhiteSpace(req.EffDateStartTo))
        {
            rankNos = befores.Select(b => b.CardRankNo).Intersect(afters.Select(a => a.CardRankNo)).Distinct().ToList();
        }
        else
        {
            rankNos = await db.CrdCardRanks.AsNoTracking().Select(r => r.CardRankNo).ToListAsync();
        }

        var rankNoList = rankNos.ToList();
        var ranks = await db.CrdCardRanks.AsNoTracking()
            .Where(r => rankNoList.Contains(r.CardRankNo))
            .OrderByDescending(r => r.CreateDTimeUTC)
            .ToListAsync();

        befores = befores.Where(b => rankNoList.Contains(b.CardRankNo)).ToList();
        afters = afters.Where(a => rankNoList.Contains(a.CardRankNo)).ToList();

        var beforeMap = befores.GroupBy(b => b.CardRankNo).ToDictionary(g => g.Key, g => g.First());
        var afterMap = afters.GroupBy(a => a.CardRankNo).ToDictionary(g => g.Key, g => g.First());
        var projectedRanks = ranks.Select(r =>
        {
            beforeMap.TryGetValue(r.CardRankNo, out var prev);
            afterMap.TryGetValue(r.CardRankNo, out var next);
            return (object)new
            {
                r.CardRankNo, r.NetworkID, r.OrgID, r.RankPolicyCode, r.CardSourceCode,
                r.DealPointType, r.FunctionName, r.FunctionActionType, r.FunctionRemark,
                r.RefType, r.RefCode00, r.RefCode01, r.RefCode02, r.RefCode03, r.RefCode04, r.RefCode05,
                r.CreateDTimeUTC, r.CreateBy, r.LUDTimeUTC, r.LUBy, r.LogLUDTimeUTC, r.LogLUBy,
                CardNo = next?.CardNo ?? prev?.CardNo ?? r.RefCode01 ?? r.RefCode00,
                MemberNo = next?.MemberNo ?? prev?.MemberNo,
                RankActionType = string.IsNullOrWhiteSpace(r.FunctionActionType) ? r.CardSourceCode : r.FunctionActionType,
                CardTypeUseBefore = prev?.CardTypeUse,
                CardTypeUseAfter = next?.CardTypeUse,
                PointCardRank = prev?.PointCardRank ?? next?.PointCardRank ?? 0
            };
        }).ToList();
        var projectedAfters = afters.Select(a =>
        {
            beforeMap.TryGetValue(a.CardRankNo, out var prev);
            return (object)new
            {
                a.CardRankNo, a.CardNo, a.NetworkID, a.CardNoPrev, a.MemberNo, a.CardSourceCode,
                a.RankPolicyCode, a.DLCodeExceptionally, a.PointBonus, a.PointPurchaseAddCar,
                a.EffDateStart, a.EffDateEnd, a.PointTotal, a.PointBlock, a.PointAvail,
                a.AmountTotal, a.AmountBlock, a.AmountAvail, a.QtyVisitTotal, a.QtyVisitBlock,
                a.QtyVisitAvail, a.PointCardRank, a.TotalAmountPeriod, a.CardTypeUse, a.CardTypeInit,
                a.CardTypeUsePrev, a.CardTypeInitPrev, a.CardActiveDate, a.FlagExceptionally,
                a.CardTypeUseExpect, a.CardTypeInitExpect, a.CreateDTimeUTC, a.CreateBy,
                a.LUDTimeUTC, a.LUBy, a.ApproveDTimeUTC, a.ApproveBy, a.CancelDTimeUTC, a.CancelBy,
                a.CardStatus, a.Remark, a.LogLUDTimeUTC, a.LogLUBy,
                PointCardRankPrev = prev?.PointCardRank ?? 0,
                QtyVisitTotalPrev = prev?.QtyVisitTotal ?? 0
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_CardRankController.cs::SearchForMember -> WA_Crd_CardRank_Get — Crd_CardRank",
            Data = new
            {
                Lst_Crd_CardRank = projectedRanks,
                Lst_Crd_CardBefore = befores,
                Lst_Crd_CardAfter = projectedAfters
            }
        });
    }

    // =========================================================================
    // 3. ApproveRankKeep (Crd_CardRankController.cs:251 → CardRank.cs:8891)
    // =========================================================================
    [HttpPost("/api/crd-card-rank/approve-rank-keep"), HttpPost("/Crd_CardRank/ApproveRankKeep")]
    public Task<IActionResult> ApproveRankKeep([FromBody] CrdCardRankApproveReq? req)
        => ExecuteRankKeepOrDownAsync(req, isKeep: true);

    // =========================================================================
    // 4. ApproveRankDown (Crd_CardRankController.cs:187 → CardRank.cs:9876)
    // =========================================================================
    [HttpPost("/api/crd-card-rank/approve-rank-down"), HttpPost("/Crd_CardRank/ApproveRankDown")]
    public Task<IActionResult> ApproveRankDown([FromBody] CrdCardRankApproveReq? req)
        => ExecuteRankKeepOrDownAsync(req, isKeep: false);

    private async Task<IActionResult> ExecuteRankKeepOrDownAsync(CrdCardRankApproveReq? req, bool isKeep)
    {
        var items = req?.Lst_Crd_Card ?? [];
        if (items.Count == 0 && !string.IsNullOrWhiteSpace(req?.CardNo))
            items = [new CrdCardRankItemReq { CardNo = req.CardNo, CardTypeUseExpect = req.CardTypeUseExpect, CardTypeInitExpect = req.CardTypeInitExpect }];

        if (items.Count == 0)
            return BadRequest(new
            {
                Success = false,
                ErrorCode = isKeep ? LoyaltyErrors.Crd_Card_RankKeep_Input_Crd_CardTblNotFound : LoyaltyErrors.Crd_Card_RankDown_Input_Crd_CardTblNotFound,
                Message = "Danh sách Lst_Crd_Card không được rỗng."
            });

        var sw = Stopwatch.StartNew();
        var today = TodayStr();
        var now = NowUtc();
        var actor = Actor(req?.Actor);
        var policies = await db.MstRankPolicies.AsNoTracking().Where(p => p.FlagActive == "1").ToListAsync();
        var processed = new List<object>();

        await using var tx = await db.Database.BeginTransactionAsync();

        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.CardNo))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "Thiếu CardNo." });

            var card = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == item.CardNo.Trim());
            if (card == null)
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = $"Không tìm thấy thẻ {item.CardNo}." });
            if (!string.Equals(card.CardStatus, LoyaltyConst.CardStatus.Approve, StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, Message = $"Thẻ {card.CardNo} phải đang APPROVE." });

            var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == card.MemberNo);
            if (member == null)
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {card.MemberNo}." });
            if (!string.Equals(member.RegisStatus, LoyaltyConst.RegisStatus.Finish, StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"Hội viên {member.MemberNo} chưa FINISH đăng ký ({member.RegisStatus})." });
            if (!string.Equals(member.MemberStatus, LoyaltyConst.MemberStatus.Approve, StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"Hội viên {member.MemberNo} chưa APPROVE ({member.MemberStatus})." });

            // Guard CardRank.cs:9043 / 10027: chỉ xét giữ/xuống hạng khi đã tới/qua ngày hết hạn kỳ (SysDate >= EffDateEnd)
            if (!string.IsNullOrWhiteSpace(card.EffDateEnd) && string.Compare(today, card.EffDateEnd, StringComparison.Ordinal) < 0)
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = isKeep
                        ? LoyaltyErrors.Crd_Card_RankKeep_Input_InvalidIEffDateEndBeforeSysDate
                        : LoyaltyErrors.Crd_Card_RankDown_Input_InvalidIEffDateEndBeforeSysDate,
                    Message = $"Thẻ {card.CardNo} chưa hết kỳ (EffDateEnd={card.EffDateEnd} > {today})."
                });
            }

            var (calcUse, calcInit, calcAction, _) = EvaluateCardRank(card, member, policies);
            var useExpect = string.IsNullOrWhiteSpace(item.CardTypeUseExpect) ? calcUse : item.CardTypeUseExpect.Trim().ToUpperInvariant();
            var initExpect = string.IsNullOrWhiteSpace(item.CardTypeInitExpect) ? calcInit : item.CardTypeInitExpect.Trim().ToUpperInvariant();

            // Guard CardRank.cs:1346 (KEEP: Use == UseExpect) vs 1748 (DOWN: Use != UseExpect)
            if (isKeep && !string.Equals(card.CardTypeUse, useExpect, StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_CardRankPolicy_Perform_InvalidRankCardTypeUse, Message = $"Không thể KEEP khi CardTypeUse ({card.CardTypeUse}) != CardTypeUseExpect ({useExpect})." });
            if (!isKeep && (string.Equals(card.CardTypeUse, useExpect, StringComparison.OrdinalIgnoreCase)
                || (string.IsNullOrWhiteSpace(item.CardTypeUseExpect) && string.Equals(calcAction, "UP", StringComparison.OrdinalIgnoreCase))))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_CardRankPolicy_Perform_InvalidRankCardTypeUse, Message = $"Không thể DOWN khi CardTypeUse ({card.CardTypeUse}) == CardTypeUseExpect ({useExpect}) hoặc thẻ đủ điều kiện nâng hạng." });

            var newRankNo = await GenCardRankNoAsync();
            var newCardNo = await GenCardNoAsync(member.MemberNo);
            var cardSource = isKeep ? LoyaltyConst.CardSourceCode.Keep : LoyaltyConst.CardSourceCode.Down;
            var newEffEnd = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow);
            var isExcep = !string.Equals(useExpect, initExpect, StringComparison.OrdinalIgnoreCase);

            // Snapshot Crd_CardBefore
            db.CrdCardBefores.Add(CloneToBefore(newRankNo, card, useExpect, initExpect));

            // 1. Hủy thẻ kỳ cũ
            card.CardStatus = LoyaltyConst.CardStatus.Cancel;
            card.CancelDTimeUTC = now;
            card.CancelBy = actor;
            card.LUDTimeUTC = now;
            card.LUBy = actor;
            card.LogLUDTimeUTC = now;
            card.LogLUBy = actor;

            // 2. Tạo & duyệt thẻ kỳ mới
            var newCard = new CrdCardEntity
            {
                CardNo = newCardNo,
                CardNoPrev = card.CardNo,
                NetworkID = card.NetworkID,
                OrgID = card.OrgID ?? member.OrgID,
                MemberNo = member.MemberNo,
                CardSourceCode = cardSource,
                RankPolicyCode = "RP2022",
                DLCodeExceptionally = isExcep ? member.DLCodeExceptionally : null,
                EffDateStart = today,
                EffDateEnd = newEffEnd,
                PointTotal = 0, PointBlock = 0, PointAvail = 0,
                AmountTotal = 0, AmountBlock = 0, AmountAvail = 0,
                QtyVisitTotal = 0, QtyVisitBlock = 0, QtyVisitAvail = 0,
                PointCardRank = 0, TotalAmountPeriod = 0,
                CardTypeUse = useExpect,
                CardTypeInit = initExpect,
                CardTypeUsePrev = card.CardTypeUse,
                CardTypeInitPrev = card.CardTypeInit,
                CardActiveDate = today,
                FlagExceptionally = isExcep ? "1" : "0",
                CardStatus = LoyaltyConst.CardStatus.Approve,
                RankActionType = cardSource,
                CreateDTimeUTC = now, CreateBy = actor, LUDTimeUTC = now, LUBy = actor,
                ApproveDTimeUTC = now, ApproveBy = actor, LogLUDTimeUTC = now, LogLUBy = actor,
                Remark = $"{cardSource} từ {card.CardNo}"
            };
            db.CrdCards.Add(newCard);

            // 3. Chuyển kỳ số dư trên Crd_Member (CardRank.cs:1563-1575 / 1965-1977)
            var nextPointBegin = (member.PointBegin ?? 0) + (member.PointAvail ?? 0);
            var nextAmountBegin = (member.AmountBegin ?? 0) + (member.AmountAvail ?? 0);
            var nextVisitBegin = (member.QtyVisitBegin ?? 0) + (member.QtyVisitAvail ?? 0);

            member.EffDateStart = today;
            member.EffDateEnd = newEffEnd;
            member.PointBegin = nextPointBegin;
            member.PointEnd = nextPointBegin;
            member.PointTotal = 0; member.PointBlock = 0; member.PointAvail = 0;
            member.AmountBegin = nextAmountBegin;
            member.AmountEnd = nextAmountBegin;
            member.AmountTotal = 0; member.AmountBlock = 0; member.AmountAvail = 0;
            member.QtyVisitBegin = nextVisitBegin;
            member.QtyVisitEnd = nextVisitBegin;
            member.QtyVisitTotal = 0; member.QtyVisitBlock = 0; member.QtyVisitAvail = 0;
            member.PointCardRank = 0;
            member.AmountCardRank = 0;
            member.CardTypeUse = useExpect;
            member.CardTypeInit = initExpect;
            member.CardSourceCode = cardSource;
            member.CardStatus = LoyaltyConst.CardStatus.Approve;
            member.FlagExceptionally = isExcep ? "1" : "0";
            member.FlagExceptionCard = isExcep ? "1" : "0";
            if (!isExcep) member.DLCodeExceptionally = null;
            member.LUDTimeUTC = now; member.LUBy = actor;
            member.LogLUDTimeUTC = now; member.LogLUBy = actor;

            // 4. Lưu Crd_CardRank & Crd_CardAfter
            db.CrdCardRanks.Add(new CrdCardRankEntity
            {
                CardRankNo = newRankNo,
                NetworkID = card.NetworkID,
                OrgID = member.OrgID,
                RankPolicyCode = "RP2022",
                CardSourceCode = cardSource,
                DealPointType = LoyaltyConst.DealPointType.Loyalty,
                FunctionName = isKeep ? "Crd_Card_RankKeepX" : "Crd_Card_RankDownX",
                FunctionActionType = cardSource,
                FunctionRemark = $"{sw.ElapsedMilliseconds}ms",
                RefType = "ADD",
                RefCode00 = card.CardNo,
                RefCode01 = newCardNo,
                CreateDTimeUTC = now, CreateBy = actor, LUDTimeUTC = now, LUBy = actor, LogLUDTimeUTC = now, LogLUBy = actor
            });
            db.CrdCardAfters.Add(CloneToAfter(newRankNo, newCard, useExpect, initExpect));

            await db.SaveChangesAsync();
            processed.Add(new { CardRankNo = newRankNo, OldCardNo = card.CardNo, NewCardNo = newCardNo, CardTypeUse = useExpect, CardTypeInit = initExpect, Action = cardSource });
        }

        await tx.CommitAsync();
        return Ok(new { Success = true, ProcessedCount = processed.Count, Data = processed });
    }

    // =========================================================================
    // 5. ApproveRankUp (CrdCardRankController.cs:166 → CardRank.cs:8407 Crd_Card_RankUpX)
    //    Luật 20260810: I lên thẳng S (bỏ qua N); S -> G; G -> P
    // =========================================================================
    [HttpPost("/api/crd-card-rank/approve-rank-up"), HttpPost("/Crd_CardRank/ApproveRankUp")]
    public async Task<IActionResult> ApproveRankUp([FromBody] CrdCardRankApproveReq? req)
    {
        var cardNo = !string.IsNullOrWhiteSpace(req?.CardNo)
            ? req.CardNo.Trim()
            : req?.Lst_Crd_Card?.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.CardNo))?.CardNo?.Trim();
        if (string.IsNullOrWhiteSpace(cardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "Thiếu CardNo." });

        var card = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == cardNo);
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = $"Không tìm thấy thẻ {cardNo}." });
        if (!string.Equals(card.CardStatus, LoyaltyConst.CardStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, Message = $"Thẻ {card.CardNo} phải đang APPROVE." });

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == card.MemberNo);
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = "Không tìm thấy hội viên." });

        var policies = await db.MstRankPolicies.AsNoTracking().Where(p => p.FlagActive == "1").OrderBy(p => p.Value).ToListAsync();
        var cur = policies.FirstOrDefault(p => string.Equals(p.CardType, card.CardTypeUse, StringComparison.OrdinalIgnoreCase));
        var next = cur == null ? null : policies
            .Where(p => p.Value > cur.Value && !string.Equals(p.CardType, LoyaltyConst.CardType.N, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Value)
            .FirstOrDefault();

        if (cur == null || next == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_CardRankPolicy_Perform_InvalidRankCardTypeUse, Message = $"Hạng {card.CardTypeUse} không có bậc nâng hạng tiếp theo." });

        if ((member.PointCardRank ?? 0) < cur.PointUpBegin || (member.QtyVisitAvail ?? 0) < cur.QtyVisitUpBegin)
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Crd_CardRankPolicy_Perform_InvalidRankCardTypeUse,
                Message = $"Chưa đủ điều kiện nâng hạng lên {next.CardType} (cần {cur.PointUpBegin} điểm & {cur.QtyVisitUpBegin} lượt; hiện có {member.PointCardRank ?? 0} điểm & {member.QtyVisitAvail ?? 0} lượt)."
            });

        var now = NowUtc();
        var today = TodayStr();
        var actor = Actor(req?.Actor);
        var newRankNo = await GenCardRankNoAsync();
        var newCardNo = await GenCardNoAsync(member.MemberNo);
        var newEffEnd = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow);

        db.CrdCardBefores.Add(CloneToBefore(newRankNo, card, next.CardType, next.CardType));

        card.CardStatus = LoyaltyConst.CardStatus.Cancel;
        card.CancelDTimeUTC = now; card.CancelBy = actor;
        card.LUDTimeUTC = now; card.LUBy = actor; card.LogLUDTimeUTC = now; card.LogLUBy = actor;

        var newCard = new CrdCardEntity
        {
            CardNo = newCardNo,
            CardNoPrev = card.CardNo,
            NetworkID = card.NetworkID,
            OrgID = card.OrgID ?? member.OrgID,
            MemberNo = member.MemberNo,
            CardSourceCode = LoyaltyConst.CardSourceCode.Up,
            RankPolicyCode = next.RankPolicyCode,
            EffDateStart = today,
            EffDateEnd = newEffEnd,
            PointTotal = 0, PointBlock = 0, PointAvail = 0,
            AmountTotal = 0, AmountBlock = 0, AmountAvail = 0,
            QtyVisitTotal = 0, QtyVisitBlock = 0, QtyVisitAvail = 0,
            PointCardRank = 0, TotalAmountPeriod = 0,
            CardTypeUse = next.CardType,
            CardTypeInit = next.CardType,
            CardTypeUsePrev = card.CardTypeUse,
            CardTypeInitPrev = card.CardTypeInit,
            CardActiveDate = today,
            FlagExceptionally = "0",
            CardStatus = LoyaltyConst.CardStatus.Approve,
            RankActionType = "UP",
            CreateDTimeUTC = now, CreateBy = actor, LUDTimeUTC = now, LUBy = actor,
            ApproveDTimeUTC = now, ApproveBy = actor, LogLUDTimeUTC = now, LogLUBy = actor,
            Remark = req?.Remark ?? $"Nâng hạng {card.CardTypeUse} -> {next.CardType}"
        };
        db.CrdCards.Add(newCard);

        var nextPointBegin = (member.PointBegin ?? 0) + (member.PointAvail ?? 0);
        var nextAmountBegin = (member.AmountBegin ?? 0) + (member.AmountAvail ?? 0);
        var nextVisitBegin = (member.QtyVisitBegin ?? 0) + (member.QtyVisitAvail ?? 0);

        member.EffDateStart = today;
        member.EffDateEnd = newEffEnd;
        member.PointBegin = nextPointBegin; member.PointEnd = nextPointBegin;
        member.PointTotal = 0; member.PointBlock = 0; member.PointAvail = 0;
        member.AmountBegin = nextAmountBegin; member.AmountEnd = nextAmountBegin;
        member.AmountTotal = 0; member.AmountBlock = 0; member.AmountAvail = 0;
        member.QtyVisitBegin = nextVisitBegin; member.QtyVisitEnd = nextVisitBegin;
        member.QtyVisitTotal = 0; member.QtyVisitBlock = 0; member.QtyVisitAvail = 0;
        member.PointCardRank = 0; member.AmountCardRank = 0;
        member.CardTypeUse = next.CardType;
        member.CardTypeInit = next.CardType;
        member.CardSourceCode = LoyaltyConst.CardSourceCode.Up;
        member.CardStatus = LoyaltyConst.CardStatus.Approve;
        member.FlagExceptionally = "0";
        member.FlagExceptionCard = "0";
        member.DLCodeExceptionally = null;
        member.LUDTimeUTC = now; member.LUBy = actor; member.LogLUDTimeUTC = now; member.LogLUBy = actor;

        db.CrdCardRanks.Add(new CrdCardRankEntity
        {
            CardRankNo = newRankNo, NetworkID = card.NetworkID, OrgID = member.OrgID,
            RankPolicyCode = next.RankPolicyCode, CardSourceCode = LoyaltyConst.CardSourceCode.Up,
            DealPointType = LoyaltyConst.DealPointType.Loyalty, FunctionName = "Crd_Card_RankUpX",
            FunctionActionType = "UP", FunctionRemark = $"Nâng hạng {card.CardTypeUse} -> {next.CardType}",
            RefType = "ADD", RefCode00 = card.CardNo, RefCode01 = newCardNo,
            CreateDTimeUTC = now, CreateBy = actor, LUDTimeUTC = now, LUBy = actor, LogLUDTimeUTC = now, LogLUBy = actor
        });
        db.CrdCardAfters.Add(CloneToAfter(newRankNo, newCard, next.CardType, next.CardType));

        await db.SaveChangesAsync();
        return Ok(new { Success = true, CardRankNo = newRankNo, OldCardNo = card.CardNo, NewCardNo = newCardNo, NewCardType = next.CardType });
    }

    // =========================================================================
    // 6. Policies (Mst_RankPolicy — cấu hình ngưỡng lên/giữ hạng)
    // =========================================================================
    [HttpGet("/api/crd-card-rank/policies")]
    public async Task<IActionResult> GetPolicies()
    {
        var rows = await db.MstRankPolicies.AsNoTracking().OrderBy(p => p.Value).ToListAsync();
        return Ok(new { Success = true, Data = rows });
    }

    // =========================================================================
    // 7. Export (Crd_CardRankController.cs:318 — 16 cột GetImportDicColums)
    // =========================================================================
    [HttpGet("/api/crd-card-rank/export"), HttpPost("/api/crd-card-rank/export"), HttpGet("/Crd_CardRank/Export")]
    public async Task<IActionResult> Export([FromQuery] CrdCardRankSearchReq? query = null, [FromBody] CrdCardRankSearchReq? body = null)
    {
        var req = body ?? query ?? new CrdCardRankSearchReq();
        var list = await ComputeCalcRankListAsync(req);
        if (list.Count == 0)
            return BadRequest(new { Success = false, Message = "Không có dữ liệu" });

        static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder();
        sb.AppendLine("Mã thẻ hội viên,Mã kỳ xét hạng,Hạng sử dụng,Hạng thực,Hạng sử dụng đề xuất,Hạng thực đề xuất,Loại,Điểm xét hạng TK,Tổng doanh thu xét hạng,Lượt dịch vụ,Ngày hết kỳ xét hạng,Biển số xe,Số Khung,Tên hội viên,Số điện thoại,Đại lý YC đặc cách");
        foreach (var x in list)
        {
            sb.AppendLine(string.Join(",",
                Csv(x.MemberNo), Csv(x.CardNo), Csv(x.CardTypeUse), Csv(x.CardTypeInit),
                Csv(x.CardTypeUseExpect), Csv(x.CardTypeInitExpect), Csv(x.RankActionType),
                Csv(x.PointCardRank.ToString("0.##")), Csv(x.AmountAvail.ToString("0.##")),
                Csv(x.QtyVisitAvail.ToString("0.##")), Csv(x.EffDateEnd), Csv(x.CarNo), Csv(x.VIN),
                Csv(x.MemberName), Csv(x.PhoneNo), Csv(x.DLCodeExceptionally)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_CardRank_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");
    }

    private static CrdCardBeforeEntity CloneToBefore(string rankNo, CrdCardEntity c, string useExpect, string initExpect) => new()
    {
        CardRankNo = rankNo, CardNo = c.CardNo, NetworkID = c.NetworkID, CardNoPrev = c.CardNoPrev,
        MemberNo = c.MemberNo, CardSourceCode = c.CardSourceCode, RankPolicyCode = c.RankPolicyCode,
        DLCodeExceptionally = c.DLCodeExceptionally, PointBonus = c.PointBonus, PointPurchaseAddCar = c.PointPurchaseAddCar,
        EffDateStart = c.EffDateStart, EffDateEnd = c.EffDateEnd, PointTotal = c.PointTotal, PointBlock = c.PointBlock,
        PointAvail = c.PointAvail, AmountTotal = c.AmountTotal, AmountBlock = c.AmountBlock, AmountAvail = c.AmountAvail,
        QtyVisitTotal = c.QtyVisitTotal, QtyVisitBlock = c.QtyVisitBlock, QtyVisitAvail = c.QtyVisitAvail,
        PointCardRank = c.PointCardRank, TotalAmountPeriod = c.TotalAmountPeriod, CardTypeUse = c.CardTypeUse,
        CardTypeInit = c.CardTypeInit, CardTypeUsePrev = c.CardTypeUsePrev, CardTypeInitPrev = c.CardTypeInitPrev,
        CardActiveDate = c.CardActiveDate, FlagExceptionally = c.FlagExceptionally,
        CardTypeUseExpect = useExpect, CardTypeInitExpect = initExpect,
        CreateDTimeUTC = c.CreateDTimeUTC, CreateBy = c.CreateBy, LUDTimeUTC = c.LUDTimeUTC, LUBy = c.LUBy,
        ApproveDTimeUTC = c.ApproveDTimeUTC, ApproveBy = c.ApproveBy, CancelDTimeUTC = c.CancelDTimeUTC, CancelBy = c.CancelBy,
        CardStatus = c.CardStatus, Remark = c.Remark, LogLUDTimeUTC = c.LogLUDTimeUTC, LogLUBy = c.LogLUBy
    };

    private static CrdCardAfterEntity CloneToAfter(string rankNo, CrdCardEntity c, string useExpect, string initExpect) => new()
    {
        CardRankNo = rankNo, CardNo = c.CardNo, NetworkID = c.NetworkID, CardNoPrev = c.CardNoPrev,
        MemberNo = c.MemberNo, CardSourceCode = c.CardSourceCode, RankPolicyCode = c.RankPolicyCode,
        DLCodeExceptionally = c.DLCodeExceptionally, PointBonus = c.PointBonus, PointPurchaseAddCar = c.PointPurchaseAddCar,
        EffDateStart = c.EffDateStart, EffDateEnd = c.EffDateEnd, PointTotal = c.PointTotal, PointBlock = c.PointBlock,
        PointAvail = c.PointAvail, AmountTotal = c.AmountTotal, AmountBlock = c.AmountBlock, AmountAvail = c.AmountAvail,
        QtyVisitTotal = c.QtyVisitTotal, QtyVisitBlock = c.QtyVisitBlock, QtyVisitAvail = c.QtyVisitAvail,
        PointCardRank = c.PointCardRank, TotalAmountPeriod = c.TotalAmountPeriod, CardTypeUse = c.CardTypeUse,
        CardTypeInit = c.CardTypeInit, CardTypeUsePrev = c.CardTypeUsePrev, CardTypeInitPrev = c.CardTypeInitPrev,
        CardActiveDate = c.CardActiveDate, FlagExceptionally = c.FlagExceptionally,
        CardTypeUseExpect = useExpect, CardTypeInitExpect = initExpect,
        CreateDTimeUTC = c.CreateDTimeUTC, CreateBy = c.CreateBy, LUDTimeUTC = c.LUDTimeUTC, LUBy = c.LUBy,
        ApproveDTimeUTC = c.ApproveDTimeUTC, ApproveBy = c.ApproveBy, CancelDTimeUTC = c.CancelDTimeUTC, CancelBy = c.CancelBy,
        CardStatus = c.CardStatus, Remark = c.Remark, LogLUDTimeUTC = c.LogLUDTimeUTC, LogLUBy = c.LogLUBy
    };
}

public class CrdCardRankSearchReq
{
    public string? EvalMonth { get; set; }
    public string? EffDateEnd { get; set; }
    public string? MemberNo { get; set; }
    public string? CardTypeUse { get; set; }
    public string? CardNo { get; set; }
    public string? CarNo { get; set; }
    public string? PhoneNo { get; set; }
    public string? VIN { get; set; }
    public string? RankActionType { get; set; }
    public string? FlagExceptionally { get; set; }
    public string? CardStatus { get; set; }
}

public class CrdCardRankMemberSearchReq
{
    public string? IDCardNo { get; set; }
    public string? CardNo { get; set; }
    public string? EffDateStartTo { get; set; }
    public string? EffDateStartFrom { get; set; }
    public string? MemberNo { get; set; }
    public string? DLCode { get; set; }
}

public class CrdCardRankApproveReq
{
    public string? CardNo { get; set; }
    public string? CardTypeUseExpect { get; set; }
    public string? CardTypeInitExpect { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
    public List<CrdCardRankItemReq>? Lst_Crd_Card { get; set; }
}

public class CrdCardRankItemReq
{
    public string? CardNo { get; set; }
    public string? CardTypeUseExpect { get; set; }
    public string? CardTypeInitExpect { get; set; }
}

public class CalcRankItemDto
{
    public string CardNo { get; set; } = "";
    public string MemberNo { get; set; } = "";
    public string MemberName { get; set; } = "";
    public string PhoneNo { get; set; } = "";
    public string CarNo { get; set; } = "";
    public string VIN { get; set; } = "";
    public string DLCodeRegis { get; set; } = "";
    public string? DLCodeExceptionally { get; set; }
    public string? FlagExceptionally { get; set; }
    public string? CardStatus { get; set; }
    public string CardTypeUse { get; set; } = "";
    public string CardTypeInit { get; set; } = "";
    public string CardTypeUseExpect { get; set; } = "";
    public string CardTypeInitExpect { get; set; } = "";
    public string RankActionType { get; set; } = "";
    public double PointCardRank { get; set; }
    public double AmountAvail { get; set; }
    public double QtyVisitAvail { get; set; }
    public double PointKeepBegin { get; set; }
    public double QtyVisitKeepBegin { get; set; }
    public string MRP_RankPolicyCode { get; set; } = "";
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public double PointEnd { get; set; }
    public double AmountEnd { get; set; }
    public double QtyVisitEnd { get; set; }
}
