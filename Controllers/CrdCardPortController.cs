using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Crd_CardController.cs — Crd_Card (6 WebAPI actions từ 13.ClientGate/Crd_CardController.cs
/// + Create/Update/Approve/Cancel/Delete từ 11.BackEnd/CrdCardController.cs → Card.cs LIVE).
/// </summary>
[Authorize]
public class CrdCardController(AppDbContext db) : ControllerBase
{
    public const double UnitPointToMoney = 0.001; // 1 điểm / 1.000 VNĐ (Mst_ParamSys: UNITPOINTTOMONEY)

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

    private async Task<string> GenCardNoAsync(string memberNo)
    {
        var count = await db.CrdCards.AsNoTracking().CountAsync(c => c.MemberNo == memberNo);
        var idx = count + 1;
        while (await db.CrdCards.AnyAsync(c => c.CardNo == $"{memberNo}-{idx:D2}"))
            idx++;
        return $"{memberNo}-{idx:D2}";
    }

    private async Task<List<object>> ProjectCardsAsync(List<CrdCardEntity> cards)
    {
        if (cards.Count == 0) return [];

        var memberNos = cards.Select(c => c.MemberNo).Distinct().ToList();
        var cardNos = cards.Select(c => c.CardNo).Distinct().ToList();

        var members = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);

        var dealers = await db.MstNnts.AsNoTracking()
            .Where(n => n.DLCode != null)
            .GroupBy(n => n.DLCode!)
            .ToDictionaryAsync(g => g.Key, g => g.First().NNTFullName, StringComparer.OrdinalIgnoreCase);

        var dlcpMap = await db.MapQueryDealerMembers.AsNoTracking()
            .Where(mp => memberNos.Contains(mp.MemberNo) && mp.FlagActive == "1")
            .GroupBy(mp => mp.MemberNo)
            .ToDictionaryAsync(g => g.Key, g => g.First().DLCPCode, StringComparer.OrdinalIgnoreCase);

        var exceptions = await db.CrdCardDealerUseExceptions.AsNoTracking()
            .Where(e => cardNos.Contains(e.CardNo))
            .ToListAsync();
        var excepMap = exceptions.GroupBy(e => e.CardNo)
            .ToDictionary(g => g.Key, g => g.Select(x => x.DealerCode).ToList(), StringComparer.OrdinalIgnoreCase);

        var policies = await db.MstRankPolicies.AsNoTracking()
            .Where(p => p.FlagActive == "1")
            .OrderBy(p => p.Value)
            .ToListAsync();

        var txRows = await db.CrdCardTransactions.AsNoTracking()
            .Where(t => cardNos.Contains(t.CardNo))
            .ToListAsync();
        var txByCard = txRows.GroupBy(t => t.CardNo).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        return cards.Select(cc =>
        {
            members.TryGetValue(cc.MemberNo, out var cm);
            var dlRegis = cm?.DLCodeRegis ?? "";
            dealers.TryGetValue(dlRegis, out var dlName);
            dlcpMap.TryGetValue(cc.MemberNo, out var dlcpCode);
            excepMap.TryGetValue(cc.CardNo, out var dealerExceptions);
            txByCard.TryGetValue(cc.CardNo, out var cardTxs);

            var pointAcc = cardTxs?.Where(t => t.DealPointType is "INTRODUCTION" or "POINTINCREASE" or "CONSUMPTION" or "BIRTHDAY" or "SALES" or "KMBH")
                .Sum(t => t.PointChTotal ?? 0) ?? 0;
            var pointUse = cardTxs?.Where(t => t.DealPointType == LoyaltyConst.DealPointType.PointUse)
                .Sum(t => Math.Abs(t.PointChTotal ?? 0)) ?? 0;
            var amountRef = cardTxs?.Where(t => t.DealPointType == LoyaltyConst.DealPointType.PointIncrease)
                .Sum(t => t.AmountRef ?? 0) ?? 0;

            var (revenueMiss, qtyVisitMiss) = ComputeRankUpGap(cc, policies);

            return (object)new
            {
                // Đủ 45 cột DB Crd_Card
                cc.CardNo, cc.CardNoPrev, cc.NetworkID, cc.MemberNo,
                cc.CardSourceCode, cc.RankPolicyCode, cc.DLCodeExceptionally,
                cc.PointBonus, cc.PointPurchaseAddCar, cc.EffDateStart, cc.EffDateEnd,
                cc.PointTotal, cc.PointBlock, cc.PointAvail,
                cc.AmountTotal, cc.AmountBlock, cc.AmountAvail,
                cc.QtyVisitTotal, cc.QtyVisitBlock, cc.QtyVisitAvail,
                cc.PointCardRank, cc.TotalAmountPeriod,
                cc.CardTypeUse, cc.CardTypeInit, cc.CardTypeUsePrev, cc.CardTypeInitPrev,
                cc.CardActiveDate, cc.FlagExceptionally, cc.CardTypeUseExpect, cc.CardTypeInitExpect,
                cc.CreateDTimeUTC, cc.CreateBy, CreateUserCode = cc.CreateBy,
                cc.LUDTimeUTC, cc.LUBy, cc.ApproveDTimeUTC, cc.ApproveBy,
                cc.CancelDTimeUTC, cc.CancelBy, cc.CardStatus, cc.Remark,
                cc.LogLUDTimeUTC, cc.LogLUBy, cc.RankActionType,
                OrgID = cc.OrgID ?? cm?.OrgID,
                cc.ObjectCode,
                // Enrich từ Crd_Member & Master theo Card.cs / Master.Loyalty.cs:19279-19372
                cm?.MemberName, cm?.MemberStatus, cm?.IDCardNo, cm?.MemberGender,
                cm?.MemAddress, cm?.DateOfBirth, cm?.PhoneNo, cm?.CarNo, cm?.VIN,
                cm?.ModelCode, cm?.ModelName, cm?.TradeMarkCode,
                cm?.ProvinceCode, cm?.DistrictCode, cm?.WarrantyExpiryDate, cm?.InvoiceDate,
                cm?.MemberActiveDate, cm?.InactiveDTimeUTC,
                cm?.PointBegin, cm?.PointEnd, cm?.AmountEnd, cm?.PointVoucher, cm?.PurchaseType,
                DLCodeRegis = cm?.DLCodeRegis,
                DLCPCode = dlcpCode ?? cm?.DLCodeRegis,
                mdcp_DLCPCode = dlcpCode ?? cm?.DLCodeRegis,
                mdcp_DLCPName = dlName,
                cm_FlagShow = LoyaltyConst.FlagShow(cm?.MemberStatus),
                cc_FlagShow = LoyaltyConst.FlagShow(cc.CardStatus),
                RevenueMiss = revenueMiss,
                QtyVisitMiss = qtyVisitMiss,
                PointAccumulated = pointAcc,
                PointUse = pointUse,
                AmountRef = amountRef,
                PolicyCode = "UNITPOINTTOMONEY",
                ParamCode = "UNITPOINTTOMONEY",
                ParamPointUnit = 1,
                ParamAmountUnit = 1000,
                DealerUseExceptions = dealerExceptions ?? []
            };
        }).ToList();
    }

    /// <summary>
    /// Công thức tính doanh thu/lượt dịch vụ còn thiếu để lên hạng tiếp theo (Card.cs:25382-25455 + 19346-19360).
    /// Bỏ qua hạng N khi xét mục tiêu tăng hạng (I -> S -> G -> P theo MBS_CardRank_KeepDown_New20260810.txt).
    /// </summary>
    public static (double RevenueMiss, double QtyVisitMiss) ComputeRankUpGap(CrdCardEntity cc, List<MstRankPolicyEntity> policies)
    {
        if (policies.Count == 0) return (0, 0);
        var cur = policies.FirstOrDefault(p => string.Equals(p.CardType, cc.CardTypeUse, StringComparison.OrdinalIgnoreCase));
        if (cur == null) return (0, 0);

        var next = policies
            .Where(p => p.Value > cur.Value && !string.Equals(p.CardType, LoyaltyConst.CardType.N, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Value)
            .FirstOrDefault();
        if (next == null) return (0, 0); // Đã đạt hạng cao nhất (P)

        var pointNeed = Math.Max(0, cur.PointUpBegin - (cc.PointCardRank ?? 0));
        var visitNeed = Math.Max(0, cur.QtyVisitUpBegin - (cc.QtyVisitAvail ?? 0));
        var revMiss = Math.Round(pointNeed / UnitPointToMoney, 2);
        return (revMiss, visitNeed);
    }

    private IQueryable<CrdCardEntity> ApplyCardSearchFilter(CrdCardSearchReq req)
    {
        var q = db.CrdCards.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(req.CardNo))
        {
            var p = LikePat(req.CardNo);
            q = q.Where(c => EF.Functions.Like(c.CardNo.ToLower(), p, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.MemberNo))
        {
            var mNo = req.MemberNo.Trim().ToLowerInvariant();
            q = q.Where(c => c.MemberNo.ToLower() == mNo);
        }
        if (!string.IsNullOrWhiteSpace(req.CardSourceCode))
        {
            var cs = req.CardSourceCode.Trim().ToUpperInvariant();
            q = q.Where(c => c.CardSourceCode.ToUpper() == cs);
        }
        if (!string.IsNullOrWhiteSpace(req.CardTypeUse))
        {
            var ct = req.CardTypeUse.Trim().ToUpperInvariant();
            q = q.Where(c => c.CardTypeUse.ToUpper() == ct);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagExceptionally))
        {
            var fl = req.FlagExceptionally.Trim();
            q = q.Where(c => c.FlagExceptionally == fl);
        }
        if (!string.IsNullOrWhiteSpace(req.CardStatus))
        {
            var statuses = req.CardStatus.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => s.ToUpperInvariant()).ToList();
            if (statuses.Count > 0)
                q = q.Where(c => c.CardStatus != null && statuses.Contains(c.CardStatus.ToUpper()));
        }
        if (!string.IsNullOrWhiteSpace(req.cc_FlagShow))
        {
            var fs = req.cc_FlagShow.Trim();
            if (fs == "1") q = q.Where(c => c.CardStatus == LoyaltyConst.CardStatus.Approve);
            else if (fs == "0") q = q.Where(c => c.CardStatus == LoyaltyConst.CardStatus.Cancel);
            else if (fs == "-1") q = q.Where(c => c.CardStatus == LoyaltyConst.CardStatus.Pending);
        }
        if (!string.IsNullOrWhiteSpace(req.EffDateStartFrom))
        {
            var d = req.EffDateStartFrom.Trim();
            q = q.Where(c => c.ApproveDTimeUTC != null && string.Compare(c.ApproveDTimeUTC, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.EffDateStartTo))
        {
            var d = req.EffDateStartTo.Trim();
            if (d.Length == 10) d += " 23:59:59";
            q = q.Where(c => c.ApproveDTimeUTC != null && string.Compare(c.ApproveDTimeUTC, d) <= 0);
        }

        // Các filter nằm trên bảng Crd_Member / Map_QueryDealer_Member (join qua MemberNo)
        bool hasMemberFilter = !string.IsNullOrWhiteSpace(req.VIN)
            || !string.IsNullOrWhiteSpace(req.CarNo)
            || !string.IsNullOrWhiteSpace(req.PhoneNo)
            || !string.IsNullOrWhiteSpace(req.DLCodeRegis)
            || !string.IsNullOrWhiteSpace(req.MemberStatus)
            || !string.IsNullOrWhiteSpace(req.cm_FlagShow)
            || !string.IsNullOrWhiteSpace(req.MemberActiveDateFrom)
            || !string.IsNullOrWhiteSpace(req.MemberActiveDateTo)
            || !string.IsNullOrWhiteSpace(req.InactiveDTimeFrom)
            || !string.IsNullOrWhiteSpace(req.InactiveDTimeTo);

        if (hasMemberFilter)
        {
            var mq = db.CrdMembers.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(req.VIN))
            {
                var vin = req.VIN.Trim().ToLowerInvariant();
                mq = mq.Where(m => m.VIN.ToLower() == vin);
            }
            if (!string.IsNullOrWhiteSpace(req.CarNo))
            {
                var carNo = req.CarNo.Trim().ToLowerInvariant();
                mq = mq.Where(m => m.CarNo.ToLower() == carNo);
            }
            if (!string.IsNullOrWhiteSpace(req.PhoneNo))
            {
                var phone = req.PhoneNo.Trim().ToLowerInvariant();
                mq = mq.Where(m => m.PhoneNo.ToLower() == phone);
            }
            if (!string.IsNullOrWhiteSpace(req.DLCodeRegis))
            {
                var dls = req.DLCodeRegis.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => s.ToUpperInvariant()).ToList();
                if (dls.Count > 0)
                    mq = mq.Where(m => dls.Contains(m.DLCodeRegis.ToUpper()));
            }
            if (!string.IsNullOrWhiteSpace(req.MemberStatus))
            {
                var ms = req.MemberStatus.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => s.ToUpperInvariant()).ToList();
                if (ms.Count > 0)
                    mq = mq.Where(m => m.MemberStatus != null && ms.Contains(m.MemberStatus.ToUpper()));
            }
            if (!string.IsNullOrWhiteSpace(req.cm_FlagShow))
            {
                var fs = req.cm_FlagShow.Trim();
                if (fs == "1") mq = mq.Where(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve);
                else if (fs == "0") mq = mq.Where(m => m.MemberStatus == LoyaltyConst.MemberStatus.Cancel);
                else if (fs == "-1") mq = mq.Where(m => m.MemberStatus == LoyaltyConst.MemberStatus.Pending);
            }
            if (!string.IsNullOrWhiteSpace(req.MemberActiveDateFrom))
            {
                var d = req.MemberActiveDateFrom.Trim();
                mq = mq.Where(m => m.MemberActiveDate != null && string.Compare(m.MemberActiveDate, d) >= 0);
            }
            if (!string.IsNullOrWhiteSpace(req.MemberActiveDateTo))
            {
                var d = req.MemberActiveDateTo.Trim();
                mq = mq.Where(m => m.MemberActiveDate != null && string.Compare(m.MemberActiveDate, d) <= 0);
            }
            if (!string.IsNullOrWhiteSpace(req.InactiveDTimeFrom))
            {
                var d = req.InactiveDTimeFrom.Trim();
                mq = mq.Where(m => m.InactiveDTimeUTC != null && string.Compare(m.InactiveDTimeUTC, d) >= 0);
            }
            if (!string.IsNullOrWhiteSpace(req.InactiveDTimeTo))
            {
                var d = req.InactiveDTimeTo.Trim();
                mq = mq.Where(m => m.InactiveDTimeUTC != null && string.Compare(m.InactiveDTimeUTC, d) <= 0);
            }
            var mNos = mq.Select(m => m.MemberNo);
            q = q.Where(c => mNos.Contains(c.MemberNo));
        }

        if (!string.IsNullOrWhiteSpace(req.DLCPCode))
        {
            var dlcp = req.DLCPCode.Trim().ToLowerInvariant();
            var allowed = db.MapQueryDealerMembers.AsNoTracking()
                .Where(mp => mp.DLCPCode.ToLower() == dlcp)
                .Select(mp => mp.MemberNo);
            q = q.Where(c => allowed.Contains(c.MemberNo));
        }

        return q;
    }

    // =========================================================================
    // 1. Search (Crd_CardController.cs:29)
    // =========================================================================
    [HttpPost("/api/crd-card/search"), HttpGet("/api/crd-card/search"), HttpPost("/Crd_Card/Search")]
    public async Task<IActionResult> Search([FromBody] CrdCardSearchReq? body = null, [FromQuery] CrdCardSearchReq? query = null)
    {
        var req = body ?? query ?? new CrdCardSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyCardSearchFilter(req);
        var itemCount = await q.CountAsync();
        var rows = await q.OrderByDescending(c => c.CreateDTimeUTC).ThenBy(c => c.CardNo)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .AsNoTracking().ToListAsync();

        var projected = await ProjectCardsAsync(rows);
        var pageCount = pageSize == 0 ? 0 : (itemCount + pageSize - 1) / pageSize;

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_CardController.cs::Search — Crd_Card",
            Data = new { PageIndex = pageIndex, PageSize = pageSize, ItemCount = itemCount, PageCount = pageCount, DataList = projected }
        });
    }

    // =========================================================================
    // 2. GetDetailMember (Crd_CardController.cs:133)
    // =========================================================================
    [HttpGet("/api/crd-card/detail-member"), HttpPost("/api/crd-card/detail-member"), HttpGet("/Crd_Card/GetDetailMember")]
    public async Task<IActionResult> GetDetailMember([FromQuery] string? memberNo, [FromQuery] string? cardNo)
    {
        if (string.IsNullOrWhiteSpace(cardNo) || string.IsNullOrWhiteSpace(memberNo))
            return Ok(new { Success = true, Data = new { Crd_Card = (object?)null } });

        var card = await db.CrdCards.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CardNo == cardNo.Trim() && c.MemberNo == memberNo.Trim());
        if (card == null)
            return Ok(new { Success = true, Data = new { Crd_Card = (object?)null } });

        var proj = await ProjectCardsAsync([card]);
        return Ok(new { Success = true, Data = new { Crd_Card = proj[0] } });
    }

    // =========================================================================
    // 3. GetDetailMember_New (Crd_CardController.cs:205 → Card.cs:25203 Crd_Card_CalcX)
    // =========================================================================
    [HttpGet("/api/crd-card/detail-member-new"), HttpPost("/api/crd-card/detail-member-new"), HttpGet("/Crd_Card/GetDetailMember_New")]
    public async Task<IActionResult> GetDetailMemberNew([FromQuery] string? memberNo, [FromQuery] string? cardNo)
    {
        if (string.IsNullOrWhiteSpace(cardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "CardNo không được để trống." });
        if (string.IsNullOrWhiteSpace(memberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidMemberNo, Message = "MemberNo không được để trống." });

        var cKey = cardNo.Trim();
        var mKey = memberNo.Trim();

        var card = await db.CrdCards.AsNoTracking().FirstOrDefaultAsync(c => c.CardNo == cKey);
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = $"Không tìm thấy thẻ {cKey}." });

        if (!string.Equals(card.CardStatus, LoyaltyConst.CardStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, Message = $"Thẻ {cKey} chưa ở trạng thái APPROVE ({card.CardStatus})." });

        var today = TodayStr();
        if (!string.IsNullOrWhiteSpace(card.EffDateStart) && string.Compare(card.EffDateStart, today, StringComparison.Ordinal) > 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_InvalidEffDateStartAfterSysDate, Message = $"Thẻ {cKey} chưa đến ngày hiệu lực ({card.EffDateStart})." });
        if (!string.IsNullOrWhiteSpace(card.EffDateEnd) && string.Compare(card.EffDateEnd, today, StringComparison.Ordinal) < 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_InvalidEffDateEndBeforeSysDate, Message = $"Thẻ {cKey} đã hết hạn hiệu lực ({card.EffDateEnd})." });

        var member = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo == mKey);
        if (member == null || !string.Equals(card.MemberNo, mKey, StringComparison.OrdinalIgnoreCase))
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {mKey} khớp thẻ {cKey}." });

        var proj = await ProjectCardsAsync([card]);
        return Ok(new { Success = true, Provenance = "port 1:1 Crd_CardController.cs::GetDetailMember_New -> WA_Crd_Card_Calc — Crd_Card", Data = new { Crd_Card = proj[0] } });
    }

    // =========================================================================
    // 4. Create (Thêm mới thẻ — SPEC Wave 2: CardNo không trống, MemberNo phải tồn tại)
    // =========================================================================
    [HttpPost("/api/crd-card/create"), HttpPost("/Crd_Card/Create")]
    public async Task<IActionResult> Create([FromBody] CrdCardSaveReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.CardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_AddX_InvalidCardNo, Message = "CardNo không được để trống." });
        if (string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNo, Message = "MemberNo không được để trống." });

        var cardNo = req.CardNo.Trim();
        var memberNo = req.MemberNo.Trim();

        if (await db.CrdCards.AnyAsync(c => c.CardNo == cardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardExist, Message = $"Mã thẻ {cardNo} đã tồn tại." });

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == memberNo);
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Hội viên {memberNo} không tồn tại trong Crd_Member." });

        var cardTypeUse = string.IsNullOrWhiteSpace(req.CardTypeUse) ? member.CardTypeUse : req.CardTypeUse.Trim().ToUpperInvariant();
        if (!LoyaltyConst.CardType.Valid.Contains(cardTypeUse))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidCardType, Message = $"Hạng thẻ {cardTypeUse} không hợp lệ." });

        var now = NowUtc();
        var actor = Actor(req.Actor);
        var cardStatus = string.IsNullOrWhiteSpace(req.CardStatus) ? LoyaltyConst.CardStatus.Pending : req.CardStatus.Trim().ToUpperInvariant();

        var entity = new CrdCardEntity
        {
            CardNo = cardNo,
            CardNoPrev = req.CardNoPrev?.Trim(),
            NetworkID = string.IsNullOrWhiteSpace(req.NetworkID) ? member.NetworkID : req.NetworkID.Trim(),
            OrgID = string.IsNullOrWhiteSpace(req.OrgID) ? member.OrgID : req.OrgID.Trim(),
            ObjectCode = req.ObjectCode?.Trim(),
            MemberNo = memberNo,
            CardSourceCode = string.IsNullOrWhiteSpace(req.CardSourceCode) ? LoyaltyConst.CardSourceCode.New : req.CardSourceCode.Trim().ToUpperInvariant(),
            RankPolicyCode = req.RankPolicyCode ?? "RP2022",
            DLCodeExceptionally = req.DLCodeExceptionally ?? member.DLCodeExceptionally,
            PointBonus = req.PointBonus ?? 0,
            PointPurchaseAddCar = req.PointPurchaseAddCar ?? 0,
            EffDateStart = req.EffDateStart ?? (cardStatus == LoyaltyConst.CardStatus.Approve ? TodayStr() : null),
            EffDateEnd = req.EffDateEnd ?? (cardStatus == LoyaltyConst.CardStatus.Approve ? LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow) : null),
            PointTotal = req.PointTotal ?? 0,
            PointBlock = req.PointBlock ?? 0,
            PointAvail = req.PointAvail ?? 0,
            AmountTotal = req.AmountTotal ?? 0,
            AmountBlock = req.AmountBlock ?? 0,
            AmountAvail = req.AmountAvail ?? 0,
            QtyVisitTotal = req.QtyVisitTotal ?? 0,
            QtyVisitBlock = req.QtyVisitBlock ?? 0,
            QtyVisitAvail = req.QtyVisitAvail ?? 0,
            PointCardRank = req.PointCardRank ?? 0,
            TotalAmountPeriod = req.TotalAmountPeriod ?? 0,
            CardTypeUse = cardTypeUse,
            CardTypeInit = string.IsNullOrWhiteSpace(req.CardTypeInit) ? member.CardTypeInit : req.CardTypeInit.Trim().ToUpperInvariant(),
            CardActiveDate = cardStatus == LoyaltyConst.CardStatus.Approve ? (req.EffDateStart ?? TodayStr()) : null,
            FlagExceptionally = req.FlagExceptionally ?? (cardTypeUse != member.CardTypeInit ? "1" : "0"),
            CardStatus = cardStatus,
            RankActionType = req.RankActionType ?? "NEW",
            CreateDTimeUTC = now, CreateBy = actor, LUDTimeUTC = now, LUBy = actor,
            ApproveDTimeUTC = cardStatus == LoyaltyConst.CardStatus.Approve ? now : null,
            ApproveBy = cardStatus == LoyaltyConst.CardStatus.Approve ? actor : null,
            LogLUDTimeUTC = now, LogLUBy = actor,
            Remark = req.Remark
        };

        db.CrdCards.Add(entity);
        await db.SaveChangesAsync();

        var proj = await ProjectCardsAsync([entity]);
        return Ok(new { Success = true, Data = new { Crd_Card = proj[0] } });
    }

    // =========================================================================
    // 5. Update (Partial Update nullable-safe — TUYỆT ĐỐI không wipe cột cũ)
    // =========================================================================
    [HttpPost("/api/crd-card/update"), HttpPut("/api/crd-card/update"), HttpPost("/Crd_Card/Update")]
    public async Task<IActionResult> Update([FromBody] CrdCardSaveReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.CardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "CardNo không được để trống." });

        var card = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == req.CardNo.Trim());
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = $"Không tìm thấy thẻ {req.CardNo}." });

        if (!string.IsNullOrWhiteSpace(req.MemberNo) && !string.Equals(req.MemberNo.Trim(), card.MemberNo, StringComparison.OrdinalIgnoreCase))
        {
            if (!await db.CrdMembers.AnyAsync(m => m.MemberNo == req.MemberNo.Trim()))
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Hội viên {req.MemberNo} không tồn tại." });
            card.MemberNo = req.MemberNo.Trim();
        }
        if (req.CardSourceCode != null) card.CardSourceCode = req.CardSourceCode.Trim().ToUpperInvariant();
        if (req.RankPolicyCode != null) card.RankPolicyCode = req.RankPolicyCode;
        if (req.DLCodeExceptionally != null) card.DLCodeExceptionally = req.DLCodeExceptionally;
        if (req.CardTypeUse != null) card.CardTypeUse = req.CardTypeUse.Trim().ToUpperInvariant();
        if (req.CardTypeInit != null) card.CardTypeInit = req.CardTypeInit.Trim().ToUpperInvariant();
        if (req.EffDateStart != null) card.EffDateStart = req.EffDateStart;
        if (req.EffDateEnd != null) card.EffDateEnd = req.EffDateEnd;
        if (req.FlagExceptionally != null) card.FlagExceptionally = req.FlagExceptionally;
        if (req.OrgID != null) card.OrgID = req.OrgID;
        if (req.ObjectCode != null) card.ObjectCode = req.ObjectCode;
        if (req.PointBonus.HasValue) card.PointBonus = req.PointBonus;
        if (req.PointPurchaseAddCar.HasValue) card.PointPurchaseAddCar = req.PointPurchaseAddCar;
        if (req.Remark != null) card.Remark = req.Remark;

        var now = NowUtc();
        var actor = Actor(req.Actor);
        card.LUDTimeUTC = now;
        card.LUBy = actor;
        card.LogLUDTimeUTC = now;
        card.LogLUBy = actor;

        await db.SaveChangesAsync();
        var proj = await ProjectCardsAsync([card]);
        return Ok(new { Success = true, Data = new { Crd_Card = proj[0] } });
    }

    // =========================================================================
    // 6. Approve (Card.cs:23718 WA_Crd_Card_Approve)
    // =========================================================================
    [HttpPost("/api/crd-card/approve"), HttpPost("/Crd_Card/Approve")]
    public async Task<IActionResult> Approve([FromBody] CrdCardActionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.CardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "Thiếu CardNo." });

        var card = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == req.CardNo.Trim());
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = "Không tìm thấy thẻ." });
        if (!string.Equals(card.CardStatus, LoyaltyConst.CardStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, Message = $"Thẻ phải ở trạng thái PENDING (hiện tại: {card.CardStatus})." });

        var now = NowUtc();
        var today = TodayStr();
        var actor = Actor(req.Actor);
        card.CardStatus = LoyaltyConst.CardStatus.Approve;
        card.EffDateStart = today;
        card.EffDateEnd = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow);
        card.CardActiveDate = today;
        card.ApproveDTimeUTC = now;
        card.ApproveBy = actor;
        card.LUDTimeUTC = now;
        card.LUBy = actor;
        card.LogLUDTimeUTC = now;
        card.LogLUBy = actor;
        if (!string.IsNullOrWhiteSpace(req.Remark)) card.Remark = req.Remark;

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == card.MemberNo);
        if (member != null)
        {
            member.EffDateStart = card.EffDateStart;
            member.EffDateEnd = card.EffDateEnd;
            member.CardStatus = LoyaltyConst.CardStatus.Approve;
            member.CardSourceCode = card.CardSourceCode;
            member.CardTypeUse = card.CardTypeUse;
            member.CardTypeInit = card.CardTypeInit;
            member.FlagExceptionCard = card.FlagExceptionally;
            member.LogLUDTimeUTC = now;
            member.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        var proj = await ProjectCardsAsync([card]);
        return Ok(new { Success = true, Data = new { Crd_Card = proj[0] } });
    }

    // =========================================================================
    // 7. Cancel (Card.cs:22928 WA_Crd_Card_Cancel)
    // =========================================================================
    [HttpPost("/api/crd-card/cancel"), HttpPost("/Crd_Card/Cancel")]
    public async Task<IActionResult> Cancel([FromBody] CrdCardActionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.CardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "Thiếu CardNo." });

        var card = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == req.CardNo.Trim());
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = "Không tìm thấy thẻ." });
        if (!string.Equals(card.CardStatus, LoyaltyConst.CardStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, Message = $"Chỉ hủy được thẻ đang APPROVE (hiện tại: {card.CardStatus})." });

        var now = NowUtc();
        var actor = Actor(req.Actor);
        card.CardStatus = LoyaltyConst.CardStatus.Cancel;
        card.CancelDTimeUTC = now;
        card.CancelBy = actor;
        card.LUDTimeUTC = now;
        card.LUBy = actor;
        card.LogLUDTimeUTC = now;
        card.LogLUBy = actor;
        if (!string.IsNullOrWhiteSpace(req.Remark)) card.Remark = req.Remark;

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == card.MemberNo);
        if (member != null)
        {
            member.CardStatus = LoyaltyConst.CardStatus.Cancel;
            member.InactiveDTimeUTC = now;
            member.InactiveBy = actor;
            member.LogLUDTimeUTC = now;
            member.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        var proj = await ProjectCardsAsync([card]);
        return Ok(new { Success = true, Data = new { Crd_Card = proj[0] } });
    }

    // =========================================================================
    // 8. Delete (xóa thẻ chưa kích hoạt / đã hủy)
    // =========================================================================
    [HttpPost("/api/crd-card/delete"), HttpDelete("/api/crd-card/{cardNo}"), HttpPost("/Crd_Card/Delete")]
    public async Task<IActionResult> Delete([FromBody] CrdCardActionReq? req = null, string? cardNo = null)
    {
        var key = (cardNo ?? req?.CardNo)?.Trim();
        if (string.IsNullOrWhiteSpace(key))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "Thiếu CardNo." });

        var card = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == key);
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = "Không tìm thấy thẻ." });
        if (string.Equals(card.CardStatus, LoyaltyConst.CardStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, Message = "Không thể xóa thẻ đang APPROVE — hãy hủy thẻ trước." });

        var exRows = await db.CrdCardDealerUseExceptions.Where(e => e.CardNo == key).ToListAsync();
        if (exRows.Count > 0) db.CrdCardDealerUseExceptions.RemoveRange(exRows);
        db.CrdCards.Remove(card);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, DeletedCardNo = key });
    }

    // =========================================================================
    // 9. RequestException (Crd_CardController.cs:289 → Card.cs:27346)
    // =========================================================================
    [HttpPost("/api/crd-card/request-exception"), HttpPost("/Crd_Card/RequestException")]
    public async Task<IActionResult> RequestException([FromBody] CrdCardRequestExceptionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.CardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "Thiếu CardNo." });

        var cardNo = req.CardNo.Trim();
        var card = await db.CrdCards.AsNoTracking().FirstOrDefaultAsync(c => c.CardNo == cardNo);
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = $"Không tìm thấy thẻ {cardNo}." });
        if (!string.Equals(card.CardStatus, LoyaltyConst.CardStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, Message = "Thẻ gốc phải đang APPROVE." });

        var today = TodayStr();
        if (!string.IsNullOrWhiteSpace(card.EffDateEnd) && string.Compare(card.EffDateEnd, today, StringComparison.Ordinal) < 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_InvalidEffDateEndBeforeSysDate, Message = $"Thẻ {cardNo} đã hết hạn ({card.EffDateEnd})." });

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == card.MemberNo);
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = "Không tìm thấy hội viên." });
        if (!string.Equals(member.RegisStatus, LoyaltyConst.RegisStatus.Finish, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = "Hội viên chưa hoàn tất đăng ký (FINISH)." });
        if (!string.Equals(member.MemberStatus, LoyaltyConst.MemberStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = "Hội viên chưa APPROVE." });

        // Guard Card.cs:27437 — không cho tạo trùng phiếu yêu cầu đặc cách đang PENDING
        var existedPending = await db.CrdCards.AnyAsync(c =>
            c.CardNoPrev == cardNo && c.CardStatus == LoyaltyConst.CardStatus.Pending && c.FlagExceptionally == "1");
        if (existedPending)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_RequestException_ExistedCardNoException, Message = $"Đã tồn tại yêu cầu đặc cách chờ duyệt cho thẻ {cardNo}." });

        if (req.DealerUseExceptions == null || req.DealerUseExceptions.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_RequestException_CardDealerUseExceptionTblInvalid, Message = "Phải chọn ít nhất 1 đại lý sử dụng đặc cách (Crd_CardDealerUseException)." });

        var targetRank = (req.CardTypeUse ?? "").Trim().ToUpperInvariant();
        if (!LoyaltyConst.CardType.Valid.Contains(targetRank))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidCardType, Message = $"Hạng đặc cách '{targetRank}' không hợp lệ." });

        var now = NowUtc();
        var actor = Actor(req.Actor);
        var newCardNo = await GenCardNoAsync(member.MemberNo);

        var newCard = new CrdCardEntity
        {
            CardNo = newCardNo,
            CardNoPrev = cardNo,
            NetworkID = card.NetworkID,
            OrgID = card.OrgID ?? member.OrgID,
            MemberNo = member.MemberNo,
            CardSourceCode = LoyaltyConst.CardSourceCode.Up,
            DLCodeExceptionally = (req.DLCodeExceptionally ?? member.DLCodeRegis).Trim(),
            CardTypeUse = targetRank,
            CardTypeInit = card.CardTypeInit,
            CardTypeUsePrev = card.CardTypeUse,
            CardTypeInitPrev = card.CardTypeInit,
            FlagExceptionally = "1",
            CardStatus = LoyaltyConst.CardStatus.Pending,
            RankActionType = "UP",
            CreateDTimeUTC = now, CreateBy = actor,
            LUDTimeUTC = now, LUBy = actor,
            LogLUDTimeUTC = now, LogLUBy = actor,
            Remark = req.Remark
        };
        db.CrdCards.Add(newCard);

        foreach (var dl in req.DealerUseExceptions.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim().ToUpperInvariant()).Distinct())
        {
            db.CrdCardDealerUseExceptions.Add(new CrdCardDealerUseExceptionEntity
            {
                CardNo = newCardNo,
                DealerCode = dl,
                NetworkID = card.NetworkID,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }

        member.CardStatus = LoyaltyConst.CardStatus.Pending;
        member.CardSourceCode = LoyaltyConst.CardSourceCode.Up;
        member.LogLUDTimeUTC = now;
        member.LogLUBy = actor;

        await db.SaveChangesAsync();
        var proj = await ProjectCardsAsync([newCard]);
        return Ok(new { Success = true, NewCardNo = newCardNo, Data = new { Crd_Card = proj[0] } });
    }

    // =========================================================================
    // 10. ApprException (Crd_CardController.cs:354 → Card.cs:27847)
    // =========================================================================
    [HttpPost("/api/crd-card/appr-exception"), HttpPost("/Crd_Card/ApprException")]
    public async Task<IActionResult> ApprException([FromBody] CrdCardActionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.CardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "Thiếu CardNo phiếu đặc cách." });

        var newCardNo = req.CardNo.Trim();
        var newCard = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == newCardNo);
        if (newCard == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = $"Không tìm thấy thẻ {newCardNo}." });
        if (!string.Equals(newCard.CardStatus, LoyaltyConst.CardStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, Message = $"Thẻ {newCardNo} phải đang PENDING." });
        if (!string.Equals(newCard.FlagExceptionally, "1", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_ApprException_CardNoExceptionInvalid, Message = $"Thẻ {newCardNo} không phải thẻ yêu cầu đặc cách (FlagExceptionally != 1)." });

        var activeCard = await db.CrdCards.FirstOrDefaultAsync(c =>
            c.MemberNo == newCard.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve && c.CardNo != newCardNo);
        if (activeCard == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_ApprException_CardNoActiveInvalid, Message = $"Hội viên {newCard.MemberNo} không có thẻ APPROVE hiện hành để chuyển tiếp." });

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == newCard.MemberNo);
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = "Không tìm thấy hội viên." });
        if (!string.Equals(member.RegisStatus, LoyaltyConst.RegisStatus.Finish, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"Hội viên {member.MemberNo} chưa FINISH đăng ký ({member.RegisStatus})." });
        if (!string.Equals(member.MemberStatus, LoyaltyConst.MemberStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"Hội viên {member.MemberNo} chưa APPROVE ({member.MemberStatus})." });

        var now = NowUtc();
        var today = TodayStr();
        var actor = Actor(req.Actor);

        // 1. Hủy thẻ active cũ (Crd_Card_CancelX)
        activeCard.CardStatus = LoyaltyConst.CardStatus.Cancel;
        activeCard.CancelDTimeUTC = now;
        activeCard.CancelBy = actor;
        activeCard.LUDTimeUTC = now;
        activeCard.LUBy = actor;
        activeCard.LogLUDTimeUTC = now;
        activeCard.LogLUBy = actor;

        // 2. Duyệt thẻ đặc cách mới + kế thừa số dư đang có
        newCard.CardStatus = LoyaltyConst.CardStatus.Approve;
        newCard.EffDateStart = today;
        newCard.EffDateEnd = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow);
        newCard.CardActiveDate = today;
        newCard.PointTotal = activeCard.PointTotal;
        newCard.PointAvail = activeCard.PointAvail;
        newCard.AmountTotal = activeCard.AmountTotal;
        newCard.AmountAvail = activeCard.AmountAvail;
        newCard.QtyVisitTotal = activeCard.QtyVisitTotal;
        newCard.QtyVisitAvail = activeCard.QtyVisitAvail;
        newCard.PointCardRank = activeCard.PointCardRank;
        newCard.ApproveDTimeUTC = now;
        newCard.ApproveBy = actor;
        newCard.LUDTimeUTC = now;
        newCard.LUBy = actor;
        newCard.LogLUDTimeUTC = now;
        newCard.LogLUBy = actor;
        if (!string.IsNullOrWhiteSpace(req.Remark)) newCard.Remark = req.Remark;

        // 3. Đồng bộ Crd_Member
        member.CardTypeUse = newCard.CardTypeUse;
        member.CardTypeInit = newCard.CardTypeInit;
        member.EffDateStart = newCard.EffDateStart;
        member.EffDateEnd = newCard.EffDateEnd;
        member.CardStatus = LoyaltyConst.CardStatus.Approve;
        member.CardSourceCode = newCard.CardSourceCode;
        member.FlagExceptionally = "1";
        member.FlagExceptionCard = "1";
        member.DLCodeExceptionally = newCard.DLCodeExceptionally;
        member.LogLUDTimeUTC = now;
        member.LogLUBy = actor;

        await db.SaveChangesAsync();
        var proj = await ProjectCardsAsync([newCard]);
        return Ok(new { Success = true, CanceledCardNo = activeCard.CardNo, ApprovedCardNo = newCard.CardNo, Data = new { Crd_Card = proj[0] } });
    }

    // =========================================================================
    // 11. Export (Crd_CardController.cs:421 — GetImportDicColums 31 cột)
    // =========================================================================
    [HttpGet("/api/crd-card/export"), HttpPost("/api/crd-card/export"), HttpGet("/Crd_Card/Export")]
    public async Task<IActionResult> Export([FromQuery] CrdCardSearchReq? query = null, [FromBody] CrdCardSearchReq? body = null)
    {
        var req = body ?? query ?? new CrdCardSearchReq();
        var rows = await ApplyCardSearchFilter(req).OrderByDescending(c => c.CreateDTimeUTC).AsNoTracking().ToListAsync();
        if (rows.Count == 0)
            return BadRequest(new { Success = false, Message = "Không có dữ liệu" });

        var memberNos = rows.Select(r => r.MemberNo).Distinct().ToList();
        var cardNos = rows.Select(r => r.CardNo).Distinct().ToList();
        var members = await db.CrdMembers.AsNoTracking().Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);
        var dlcpMap = await db.MapQueryDealerMembers.AsNoTracking()
            .Where(mp => memberNos.Contains(mp.MemberNo) && mp.FlagActive == "1")
            .GroupBy(mp => mp.MemberNo)
            .ToDictionaryAsync(g => g.Key, g => g.First().DLCPCode, StringComparer.OrdinalIgnoreCase);
        var txRows = await db.CrdCardTransactions.AsNoTracking()
            .Where(t => cardNos.Contains(t.CardNo))
            .ToListAsync();
        var txByCard = txRows.GroupBy(t => t.CardNo)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder();
        sb.AppendLine("Mã hội viên,Hạng sử dụng,Hạng thực,Loại kỳ thẻ,Điểm tiêu dùng tích lũy (lũy kế),Điểm tiêu dùng còn lại(lũy kế),Điểm xét hạng T.kỳ hiện tại,Điểm tích tiêu dùng T.kỳ hiện tại,Điểm tiêu T.kỳ hiện tại,Lượt DV trong kỳ hiện tại,Tên khách hàng,Giới tính,Ngày sinh nhật,Số điện thoại,Tỉnh/TP,Biển số xe,Số khung,Hiệu xe,Model,Mã kỳ xét hạng,Ngày bắt đầu kỳ xét hạng,Ngày hết hạn xét hạng,Ngày kích hoạt HV,Ngày hủy hội viên,TT kỳ xét hạng,Đại lý phát hành,Đại lý YC đặc cách,TT hội viên,Mã đại lý hủy hội viên,Ngày hết hạn bảo hành,Ngày hóa đơn");
        foreach (var c in rows)
        {
            members.TryGetValue(c.MemberNo, out var m);
            dlcpMap.TryGetValue(c.MemberNo, out var dlcp);
            txByCard.TryGetValue(c.CardNo, out var cardTxs);
            var pointAcc = cardTxs?.Where(t => t.DealPointType is "INTRODUCTION" or "POINTINCREASE" or "CONSUMPTION" or "BIRTHDAY" or "SALES" or "KMBH")
                .Sum(t => t.PointChTotal ?? 0) ?? 0;
            var pointUse = cardTxs?.Where(t => t.DealPointType == LoyaltyConst.DealPointType.PointUse)
                .Sum(t => Math.Abs(t.PointChTotal ?? 0)) ?? 0;
            var genderText = (m?.MemberGender is "1" or "M" or "m") ? "Nam" : "Nữ";
            var flagShowText = LoyaltyConst.FlagShow(m?.MemberStatus) switch { 1 => "Active", 0 => "Inactive", _ => "None" };

            sb.AppendLine(string.Join(",",
                Csv(c.MemberNo), Csv(c.CardTypeUse), Csv(c.CardTypeInit), Csv(c.CardSourceCode),
                Csv((m?.PointEnd ?? 0).ToString("0.##")), Csv((m?.AmountEnd ?? 0).ToString("0.##")),
                Csv((c.PointCardRank ?? 0).ToString("0.##")), Csv(pointAcc.ToString("0.##")), Csv(pointUse.ToString("0.##")),
                Csv((c.QtyVisitAvail ?? 0).ToString("0.##")),
                Csv(m?.MemberName), Csv(genderText), Csv(m?.DateOfBirth), Csv(m?.PhoneNo), Csv(m?.ProvinceCode),
                Csv(m?.CarNo), Csv(m?.VIN), Csv(m?.TradeMarkCode), Csv(m?.ModelName), Csv(c.CardNo),
                Csv(c.EffDateStart), Csv(c.EffDateEnd), Csv(m?.MemberActiveDate), Csv(m?.InactiveDTimeUTC),
                Csv(c.CardStatus), Csv(dlcp ?? m?.DLCodeRegis), Csv(c.DLCodeExceptionally), Csv(flagShowText),
                Csv(m?.DLCodeRequest), Csv(m?.WarrantyExpiryDate), Csv(m?.InvoiceDate)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_Card_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");
    }
}

public class CrdCardSearchReq
{
    public string? MemberNo { get; set; }
    public string? DLCodeRegis { get; set; }
    public string? DLCPCode { get; set; }
    public string? CardSourceCode { get; set; }
    public string? VIN { get; set; }
    public string? CardStatus { get; set; }
    public string? MemberActiveDateFrom { get; set; }
    public string? MemberActiveDateTo { get; set; }
    public string? CardNo { get; set; }
    public string? FlagExceptionally { get; set; }
    public string? EffDateStartFrom { get; set; }
    public string? EffDateStartTo { get; set; }
    public string? InactiveDTimeFrom { get; set; }
    public string? InactiveDTimeTo { get; set; }
    public string? CardTypeUse { get; set; }
    public string? CarNo { get; set; }
    public string? MemberStatus { get; set; }
    public string? PhoneNo { get; set; }
    public string? cm_FlagShow { get; set; }
    public string? cc_FlagShow { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 20;
}

public class CrdCardSaveReq
{
    public string? CardNo { get; set; }
    public string? CardNoPrev { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? ObjectCode { get; set; }
    public string? MemberNo { get; set; }
    public string? CardSourceCode { get; set; }
    public string? RankPolicyCode { get; set; }
    public string? DLCodeExceptionally { get; set; }
    public double? PointBonus { get; set; }
    public double? PointPurchaseAddCar { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public double? PointTotal { get; set; }
    public double? PointBlock { get; set; }
    public double? PointAvail { get; set; }
    public double? AmountTotal { get; set; }
    public double? AmountBlock { get; set; }
    public double? AmountAvail { get; set; }
    public double? QtyVisitTotal { get; set; }
    public double? QtyVisitBlock { get; set; }
    public double? QtyVisitAvail { get; set; }
    public double? PointCardRank { get; set; }
    public double? TotalAmountPeriod { get; set; }
    public string? CardTypeUse { get; set; }
    public string? CardTypeInit { get; set; }
    public string? FlagExceptionally { get; set; }
    public string? CardStatus { get; set; }
    public string? RankActionType { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class CrdCardActionReq
{
    public string? CardNo { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class CrdCardRequestExceptionReq
{
    public string? CardNo { get; set; }
    public string? CardTypeUse { get; set; }
    public string? DLCodeExceptionally { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
    public List<string>? DealerUseExceptions { get; set; }
}
