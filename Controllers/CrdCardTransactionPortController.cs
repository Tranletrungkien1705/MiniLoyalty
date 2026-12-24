using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Crd_CardTransactionController.cs — Crd_CardTransaction (Search, SearchDetailCrdDealUsePromotion, Export
/// + Create giao dịch tích/tiêu điểm với công thức quy đổi & cập nhật số dư thẻ/hội viên).
/// </summary>
[Authorize]
public class CrdCardTransactionController(AppDbContext db) : ControllerBase
{
    public const double UnitPointToMoney = 0.001; // 1 điểm / 1.000 VNĐ

    private static readonly HashSet<string> EarnPointTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        LoyaltyConst.DealPointType.Sales,
        LoyaltyConst.DealPointType.PointIncrease,
        LoyaltyConst.DealPointType.Consumption,
        LoyaltyConst.DealPointType.BirthDay,
        LoyaltyConst.DealPointType.Introduction,
        LoyaltyConst.DealPointType.Loyalty,
        LoyaltyConst.DealPointType.KMBH
    };

    private static readonly HashSet<string> ValidDealPointTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        LoyaltyConst.DealPointType.Sales,
        LoyaltyConst.DealPointType.Loyalty,
        LoyaltyConst.DealPointType.Introduction,
        LoyaltyConst.DealPointType.TransferBenefits,
        LoyaltyConst.DealPointType.BirthDay,
        LoyaltyConst.DealPointType.PrProgram,
        LoyaltyConst.DealPointType.PointIncrease,
        LoyaltyConst.DealPointType.PointUse,
        LoyaltyConst.DealPointType.Consumption,
        LoyaltyConst.DealPointType.Serviceturn,
        LoyaltyConst.DealPointType.PointExpiry,
        LoyaltyConst.DealPointType.Support,
        LoyaltyConst.DealPointType.KMBH,
        LoyaltyConst.DealPointType.VoucherXM,
        LoyaltyConst.DealPointType.VoucherSD,
        LoyaltyConst.DealPointType.DiscountRO,
        LoyaltyConst.DealPointType.VoucherTSN
    };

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

    private async Task<List<object>> ProjectTransactionsAsync(List<CrdCardTransactionEntity> txs)
    {
        if (txs.Count == 0) return [];
        var memberNos = txs.Select(x => x.MemberNo).Distinct().ToList();
        var cardNos = txs.Select(x => x.CardNo).Distinct().ToList();

        var members = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);

        var cards = await db.CrdCards.AsNoTracking()
            .Where(c => cardNos.Contains(c.CardNo))
            .ToDictionaryAsync(c => c.CardNo, StringComparer.OrdinalIgnoreCase);

        return txs.Select(t =>
        {
            members.TryGetValue(t.MemberNo, out var cm);
            cards.TryGetValue(t.CardNo, out var cc);

            return (object)new
            {
                // Đủ 66 cột DB Crd_CardTransaction + TransactionNo
                t.AutoId,
                TransactionNo = string.IsNullOrWhiteSpace(t.RefNo) ? $"TX-{t.AutoId}" : t.RefNo,
                t.RefNo, t.ProjectCode, t.NetworkID, t.OrgID, t.DLCode,
                t.MemberNo, t.CardNo, t.CardSourceCode, t.CardTypeUse, t.CardTypeInit,
                t.DealPointType, t.PrProgramCode, t.EffDateStart, t.EffDateEnd, t.UsePrmDTime,
                t.PointChTotal, t.PointChBlock, t.AmountChTotal, t.AmountChBlock,
                t.QtyVisitChTotal, t.QtyVisitChBlock, t.QtyPrChTotal, t.QtyPrChBlock, t.QtyPrUsed,
                t.PointRef, t.AmountRef, t.PolicyPointUnit, t.PolicyAmountUnit, t.PolicyCode,
                t.ParamPointUnit, t.ParamAmountUnit, t.ParamCode,
                t.FlagViewUI, t.FlagPoint, t.FlagAmount, t.FlagPr,
                t.FunctionName, t.FunctionActionType, t.FunctionRemark, t.RefType,
                t.RefCode00, t.RefCode01, t.RefCode02, t.RefCode03, t.RefCode04,
                t.RefCode05, t.RefCode06, t.RefCode07, t.RefCode08, t.RefCode09,
                t.CreateDTimeUTC, t.CreateBy, CreateUserCode = t.CreateBy,
                t.LUDTimeUTC, t.LUBy, t.LogLUDTimeUTC, t.LogLUBy,
                t.PointChRankTotal, t.PointExpiryDTime, t.PointExpiryDTimeSync,
                t.PointChTotalInit, t.AmountChTotalInit, t.PointChTotalDiffer, t.AmountChTotalDiffer,
                t.AmountAvailPrevious,
                t.IsReversed, t.ReversalOfAutoId,
                // Enrich từ Crd_Member & Crd_Card theo Master.Loyalty.cs:21625-21634
                cm?.IDCardNo, cm?.CarNo, cm?.PhoneNo, cm?.MemberName,
                cc?.DLCodeExceptionally,
                PrProgramName = string.IsNullOrWhiteSpace(t.PrProgramCode) ? null : $"Ưu đãi {t.PrProgramCode}",
                Unit = t.QtyPrChTotal.HasValue ? "Lần" : "Điểm",
                Remark = t.FunctionRemark,
                DiscountRate = 0.0,
                DiscountAmount = 0.0,
                DiscountRevenue = 0.0
            };
        }).ToList();
    }

    private IQueryable<CrdCardTransactionEntity> ApplyTxFilter(CrdCardTxSearchReq req)
    {
        var q = db.CrdCardTransactions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(req.CardNo))
        {
            var cardNo = req.CardNo.Trim().ToLowerInvariant();
            q = q.Where(x => x.CardNo.ToLower() == cardNo);
        }
        if (!string.IsNullOrWhiteSpace(req.MemberNo))
        {
            var mNo = req.MemberNo.Trim().ToLowerInvariant();
            q = q.Where(x => x.MemberNo.ToLower() == mNo);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagPoint))
        {
            var fp = req.FlagPoint.Trim();
            q = q.Where(x => x.FlagPoint == fp);
        }
        if (!string.IsNullOrWhiteSpace(req.DLCode))
        {
            var dl = req.DLCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DLCode.ToUpper() == dl);
        }
        if (!string.IsNullOrWhiteSpace(req.PrProgramCode))
        {
            var pr = req.PrProgramCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.PrProgramCode != null && x.PrProgramCode.ToUpper() == pr);
        }
        if (!string.IsNullOrWhiteSpace(req.CardTypeUse ?? req.CardType))
        {
            var ct = (req.CardTypeUse ?? req.CardType)!.Trim().ToUpperInvariant();
            q = q.Where(x => x.CardTypeUse.ToUpper() == ct);
        }
        if (!string.IsNullOrWhiteSpace(req.DealPointType))
        {
            var types = req.DealPointType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => s.ToUpperInvariant()).ToList();
            if (types.Count > 0)
                q = q.Where(x => types.Contains(x.DealPointType.ToUpper()));
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeUTCFrom))
        {
            var d = req.CreateDTimeUTCFrom.Trim();
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeUTCTo))
        {
            var d = req.CreateDTimeUTCTo.Trim();
            if (d.Length == 10) d += " 23:59:59";
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, d) <= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.EffDateStartFrom))
        {
            var d = req.EffDateStartFrom.Trim();
            q = q.Where(x => string.Compare(x.EffDateStart, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.EffDateStartTo))
        {
            var d = req.EffDateStartTo.Trim();
            q = q.Where(x => string.Compare(x.EffDateStart, d) <= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.UsePrmDTimeFrom))
        {
            var d = req.UsePrmDTimeFrom.Trim();
            q = q.Where(x => x.UsePrmDTime != null && string.Compare(x.UsePrmDTime, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.UsePrmDTimeTo))
        {
            var d = req.UsePrmDTimeTo.Trim();
            if (d.Length == 10) d += " 23:59:59";
            q = q.Where(x => x.UsePrmDTime != null && string.Compare(x.UsePrmDTime, d) <= 0);
        }
        if (req.PointRefFrom.HasValue)
            q = q.Where(x => (x.PointRef ?? 0) >= req.PointRefFrom.Value);
        if (req.PointRefTo.HasValue)
            q = q.Where(x => (x.PointRef ?? 0) <= req.PointRefTo.Value);
        if (req.PointChRankTotalFrom.HasValue)
            q = q.Where(x => (x.PointChRankTotal ?? 0) >= req.PointChRankTotalFrom.Value);
        if (req.PointChRankTotalTo.HasValue)
            q = q.Where(x => (x.PointChRankTotal ?? 0) <= req.PointChRankTotalTo.Value);
        if (req.AmountChTotalFrom.HasValue)
            q = q.Where(x => (x.AmountChTotal ?? 0) >= req.AmountChTotalFrom.Value);
        if (req.AmountChTotalTo.HasValue)
            q = q.Where(x => (x.AmountChTotal ?? 0) <= req.AmountChTotalTo.Value);

        if (!string.IsNullOrWhiteSpace(req.IDCardNo) || !string.IsNullOrWhiteSpace(req.PhoneNo))
        {
            var mq = db.CrdMembers.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(req.IDCardNo))
            {
                var idCard = req.IDCardNo.Trim().ToLowerInvariant();
                mq = mq.Where(m => m.IDCardNo.ToLower() == idCard);
            }
            if (!string.IsNullOrWhiteSpace(req.PhoneNo))
            {
                var phone = req.PhoneNo.Trim().ToLowerInvariant();
                mq = mq.Where(m => m.PhoneNo.ToLower() == phone);
            }
            var mNos = mq.Select(m => m.MemberNo);
            q = q.Where(t => mNos.Contains(t.MemberNo));
        }

        return q;
    }

    // =========================================================================
    // 1. Search (Crd_CardTransactionController.cs:32)
    // =========================================================================
    [HttpPost("/api/crd-card-transaction/search"), HttpGet("/api/crd-card-transaction/search"), HttpPost("/Crd_CardTransaction/Search")]
    public async Task<IActionResult> Search([FromBody] CrdCardTxSearchReq? body = null, [FromQuery] CrdCardTxSearchReq? query = null)
    {
        var req = body ?? query ?? new CrdCardTxSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyTxFilter(req);
        var itemCount = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.AutoId)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .AsNoTracking().ToListAsync();

        var projected = await ProjectTransactionsAsync(rows);
        var pageCount = pageSize == 0 ? 0 : (itemCount + pageSize - 1) / pageSize;

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_CardTransactionController.cs::Search — Crd_CardTransaction",
            Data = new { PageIndex = pageIndex, PageSize = pageSize, ItemCount = itemCount, PageCount = pageCount, DataList = projected }
        });
    }

    // =========================================================================
    // 2. SearchDetailCrdDealUsePromotion (Crd_CardTransactionController.cs:114)
    // =========================================================================
    [HttpPost("/api/crd-card-transaction/search-promotion"), HttpGet("/api/crd-card-transaction/search-promotion"), HttpPost("/Crd_CardTransaction/SearchDetailCrdDealUsePromotion")]
    public async Task<IActionResult> SearchDetailCrdDealUsePromotion([FromBody] CrdCardTxSearchReq? body = null, [FromQuery] CrdCardTxSearchReq? query = null)
    {
        var req = body ?? query ?? new CrdCardTxSearchReq();
        req.DealPointType = LoyaltyConst.DealPointType.PrProgram; // Ép cứng PRPROGRAM theo Crd_CardTransactionController.cs:141
        var rows = await ApplyTxFilter(req).OrderByDescending(x => x.AutoId).Take(200).AsNoTracking().ToListAsync();
        var projected = await ProjectTransactionsAsync(rows);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_CardTransactionController.cs::SearchDetailCrdDealUsePromotion — Crd_CardTransaction",
            Data = new { DataList = projected }
        });
    }

    // =========================================================================
    // 3. Create (Tích điểm / Tiêu điểm / Khuyến mại — SPEC Wave 2 Tầng 1 & Tầng 2)
    // =========================================================================
    [HttpPost("/api/crd-card-transaction/create"), HttpPost("/Crd_CardTransaction/Create")]
    public async Task<IActionResult> Create([FromBody] CrdCardTxCreateReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.CardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "CardNo không được để trống." });

        var dealType = (req.DealPointType ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(dealType) || !ValidDealPointTypes.Contains(dealType))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_CardTransaction_InvalidDealPointType, Message = $"DealPointType '{req.DealPointType}' không hợp lệ." });

        // Công thức quy đổi điểm từ AmountChTotal theo UNITPOINTTOMONEY (1 điểm / 1.000 VNĐ)
        double amount = Math.Abs(req.AmountChTotal ?? 0);
        double points = Math.Abs(req.PointRef ?? 0);
        if (amount > 0 && points == 0)
            points = Math.Round(amount * UnitPointToMoney, 2);
        else if (points > 0 && amount == 0)
            amount = Math.Round(points / UnitPointToMoney, 2);

        if (dealType != LoyaltyConst.DealPointType.PrProgram && points <= 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_CardTransaction_InvalidAmountOrPoint, Message = "Số tiền hoặc số điểm giao dịch phải > 0." });

        bool isUse = string.Equals(dealType, LoyaltyConst.DealPointType.PointUse, StringComparison.OrdinalIgnoreCase)
            || string.Equals(dealType, LoyaltyConst.DealPointType.PointExpiry, StringComparison.OrdinalIgnoreCase);
        bool isEarn = EarnPointTypes.Contains(dealType)
            || (string.Equals(dealType, LoyaltyConst.DealPointType.PrProgram, StringComparison.OrdinalIgnoreCase) && points > 0);

        var useTx = db.Database.IsRelational() && db.Database.CurrentTransaction == null;
        await using var txScope = useTx ? await db.Database.BeginTransactionAsync() : null;

        var cardNo = req.CardNo.Trim();
        var card = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == cardNo);
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = $"Không tìm thấy thẻ {req.CardNo}." });
        if (!string.Equals(card.CardStatus, LoyaltyConst.CardStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, Message = $"Thẻ {card.CardNo} chưa APPROVE ({card.CardStatus})." });

        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (!string.IsNullOrWhiteSpace(card.EffDateStart) && string.Compare(today, card.EffDateStart, StringComparison.Ordinal) < 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_InvalidEffDateStartAfterSysDate, Message = $"Thẻ {card.CardNo} chưa tới ngày hiệu lực ({card.EffDateStart})." });
        if (!string.IsNullOrWhiteSpace(card.EffDateEnd) && string.Compare(today, card.EffDateEnd, StringComparison.Ordinal) > 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_InvalidEffDateEndBeforeSysDate, Message = $"Thẻ {card.CardNo} đã hết hạn ({card.EffDateEnd})." });

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == card.MemberNo);
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {card.MemberNo}." });

        var curAvail = card.PointAvail ?? 0;
        var curAmountAvail = card.AmountAvail ?? 0;
        if (isUse && (points > curAvail || amount > curAmountAvail))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_CardTransaction_InsufficientPoint, Message = $"Số dư khả dụng ({curAvail} điểm / {curAmountAvail:N0} VNĐ) không đủ để trừ {points} điểm ({amount:N0} VNĐ)." });

        var now = NowUtc();
        var actor = Actor(req.Actor);
        var refNo = string.IsNullOrWhiteSpace(req.TransactionNo)
            ? $"TX-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : req.TransactionNo.Trim();

        double pointDelta = isUse ? -points : (isEarn ? points : 0);
        double amountDelta = isUse ? -amount : (isEarn ? amount : 0);
        double rankPointDelta = dealType is "SALES" or "POINTINCREASE" or "CONSUMPTION" ? points : 0;
        double visitDelta = dealType is "POINTINCREASE" or "SERVICETURN" ? (req.QtyVisitChTotal ?? 1) : 0;

        var tx = new CrdCardTransactionEntity
        {
            RefNo = refNo,
            ProjectCode = "LOYALTY",
            NetworkID = card.NetworkID,
            OrgID = card.OrgID ?? member.OrgID,
            DLCode = string.IsNullOrWhiteSpace(req.DLCode) ? member.DLCodeRegis : req.DLCode.Trim(),
            MemberNo = member.MemberNo,
            CardNo = card.CardNo,
            CardSourceCode = card.CardSourceCode,
            CardTypeUse = card.CardTypeUse,
            CardTypeInit = card.CardTypeInit,
            DealPointType = dealType,
            PrProgramCode = req.PrProgramCode?.Trim(),
            UsePrmDTime = dealType == LoyaltyConst.DealPointType.PrProgram ? now : null,
            EffDateStart = card.EffDateStart ?? "",
            EffDateEnd = card.EffDateEnd ?? "",
            PointChTotal = pointDelta,
            AmountChTotal = amountDelta,
            QtyVisitChTotal = visitDelta,
            QtyPrChTotal = dealType == LoyaltyConst.DealPointType.PrProgram ? (req.QtyPrChTotal ?? 1) : null,
            QtyPrUsed = dealType == LoyaltyConst.DealPointType.PrProgram ? (req.QtyPrChTotal ?? 1) : null,
            PointRef = points,
            AmountRef = amount,
            PointChRankTotal = rankPointDelta,
            AmountAvailPrevious = curAvail,
            PolicyPointUnit = 1,
            PolicyAmountUnit = 1000,
            PolicyCode = "UNITPOINTTOMONEY",
            ParamPointUnit = 1,
            ParamAmountUnit = 1000,
            ParamCode = "UNITPOINTTOMONEY",
            FlagViewUI = "1",
            FlagPoint = (isEarn || isUse) ? "1" : "0",
            FlagAmount = amount > 0 ? "1" : "0",
            FlagPr = dealType == LoyaltyConst.DealPointType.PrProgram ? "1" : "0",
            FunctionName = "Crd_CardTransaction_Create",
            FunctionActionType = isUse ? "USE" : "ADD",
            FunctionRemark = string.IsNullOrWhiteSpace(req.Remark) ? $"Giao dịch {dealType}" : req.Remark.Trim(),
            CreateDTimeUTC = now, CreateBy = actor, LUDTimeUTC = now, LUBy = actor, LogLUDTimeUTC = now, LogLUBy = actor
        };

        // Cập nhật số dư trên Crd_Card & Crd_Member (atomic guard PointAvail >= points khi tiêu điểm trong transaction)
        if (isEarn)
        {
            card.PointTotal = (card.PointTotal ?? 0) + points;
            card.PointAvail = (card.PointAvail ?? 0) + points;
            card.AmountTotal = (card.AmountTotal ?? 0) + amount;
            card.AmountAvail = (card.AmountAvail ?? 0) + amount;
            card.TotalAmountPeriod = (card.TotalAmountPeriod ?? 0) + amount;
            card.PointCardRank = (card.PointCardRank ?? 0) + rankPointDelta;
            card.QtyVisitTotal = (card.QtyVisitTotal ?? 0) + visitDelta;
            card.QtyVisitAvail = (card.QtyVisitAvail ?? 0) + visitDelta;
            card.LUDTimeUTC = now; card.LUBy = actor; card.LogLUDTimeUTC = now; card.LogLUBy = actor;

            member.PointTotal = (member.PointTotal ?? 0) + points;
            member.PointAvail = (member.PointAvail ?? 0) + points;
            member.PointEnd = (member.PointBegin ?? 0) + (member.PointAvail ?? 0);
            member.AmountTotal = (member.AmountTotal ?? 0) + amount;
            member.AmountAvail = (member.AmountAvail ?? 0) + amount;
            member.AmountEnd = (member.AmountBegin ?? 0) + (member.AmountAvail ?? 0);
            member.PointCardRank = (member.PointCardRank ?? 0) + rankPointDelta;
            member.AmountCardRank = (member.AmountCardRank ?? 0) + amount;
            member.QtyVisitTotal = (member.QtyVisitTotal ?? 0) + visitDelta;
            member.QtyVisitAvail = (member.QtyVisitAvail ?? 0) + visitDelta;
            member.QtyVisitEnd = (member.QtyVisitBegin ?? 0) + (member.QtyVisitAvail ?? 0);
        }
        else if (isUse)
        {
            if (db.Database.IsRelational())
            {
                var cardUpdated = await db.CrdCards
                    .Where(c => c.CardNo == card.CardNo && (c.PointAvail ?? 0) >= points && (c.AmountAvail ?? 0) >= amount)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(c => c.PointAvail, c => (c.PointAvail ?? 0) - points)
                        .SetProperty(c => c.AmountAvail, c => (c.AmountAvail ?? 0) >= amount ? (c.AmountAvail ?? 0) - amount : 0)
                        .SetProperty(c => c.LUDTimeUTC, now)
                        .SetProperty(c => c.LUBy, actor)
                        .SetProperty(c => c.LogLUDTimeUTC, now)
                        .SetProperty(c => c.LogLUBy, actor));
                if (cardUpdated == 0)
                {
                    var latest = await db.CrdCards.AsNoTracking()
                        .Where(c => c.CardNo == card.CardNo)
                        .Select(c => new { PointAvail = c.PointAvail ?? 0, AmountAvail = c.AmountAvail ?? 0 })
                        .FirstOrDefaultAsync();
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_CardTransaction_InsufficientPoint, Message = $"Số dư khả dụng ({latest?.PointAvail ?? 0} điểm / {latest?.AmountAvail ?? 0:N0} VNĐ) không đủ để trừ {points} điểm." });
                }
                await db.Entry(card).ReloadAsync();
            }
            else
            {
                card.PointAvail = Math.Max(0, (card.PointAvail ?? 0) - points);
                card.AmountAvail = Math.Max(0, (card.AmountAvail ?? 0) - amount);
                card.LUDTimeUTC = now; card.LUBy = actor; card.LogLUDTimeUTC = now; card.LogLUBy = actor;
            }

            member.PointAvail = Math.Max(0, (member.PointAvail ?? 0) - points);
            member.PointEnd = Math.Max(0, (member.PointEnd ?? 0) - points);
            member.AmountAvail = Math.Max(0, (member.AmountAvail ?? 0) - amount);
            member.AmountEnd = Math.Max(0, (member.AmountEnd ?? 0) - amount);
        }
        else
        {
            card.LUDTimeUTC = now; card.LUBy = actor; card.LogLUDTimeUTC = now; card.LogLUBy = actor;
        }

        member.LUDTimeUTC = now; member.LUBy = actor; member.LogLUDTimeUTC = now; member.LogLUBy = actor;

        db.CrdCardTransactions.Add(tx);
        await db.SaveChangesAsync();
        if (txScope != null) await txScope.CommitAsync();

        var proj = await ProjectTransactionsAsync([tx]);
        return Ok(new
        {
            Success = true,
            Data = new
            {
                Crd_CardTransaction = proj[0],
                CardPointAvail = card.PointAvail,
                CardPointCardRank = card.PointCardRank,
                MemberPointEnd = member.PointEnd
            }
        });
    }

    // =========================================================================
    // 4. Export (Crd_CardTransactionController.cs:312 — 14 cột GetImportDicColums)
    // =========================================================================
    [HttpGet("/api/crd-card-transaction/export"), HttpPost("/api/crd-card-transaction/export"), HttpGet("/Crd_CardTransaction/Export")]
    public async Task<IActionResult> Export([FromQuery] CrdCardTxSearchReq? query = null, [FromBody] CrdCardTxSearchReq? body = null)
    {
        var req = body ?? query ?? new CrdCardTxSearchReq();
        var rows = await ApplyTxFilter(req).OrderByDescending(x => x.AutoId).AsNoTracking().ToListAsync();
        if (rows.Count == 0)
            return BadRequest(new { Success = false, Message = "Không có dữ liệu" });

        var memberNos = rows.Select(r => r.MemberNo).Distinct().ToList();
        var members = await db.CrdMembers.AsNoTracking().Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);

        static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder();
        sb.AppendLine("Số giao dịch,Đại lý thực hiện,Ngày thực hiện,Mã thẻ hội viên,Tên hội viên,Hạng sử dụng,Số điện thoại,Biển số xe,Mã kỳ xét hạng,Loại giao dịch,Điểm tham chiếu,Điểm biến động,Điểm xét hạng,Diễn giải");
        foreach (var t in rows)
        {
            members.TryGetValue(t.MemberNo, out var m);
            sb.AppendLine(string.Join(",",
                Csv(t.RefNo), Csv(t.DLCode), Csv(t.CreateDTimeUTC), Csv(t.MemberNo), Csv(m?.MemberName),
                Csv(t.CardTypeUse), Csv(m?.PhoneNo), Csv(m?.CarNo), Csv(t.CardNo), Csv(t.DealPointType),
                Csv((t.PointRef ?? 0).ToString("0.##")), Csv((t.PointChTotal ?? 0).ToString("0.##")),
                Csv((t.PointChRankTotal ?? 0).ToString("0.##")), Csv(t.FunctionRemark)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_CardTransaction_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");
    }
}

public class CrdCardTxSearchReq
{
    public string? CreateDTimeUTCFrom { get; set; }
    public string? CreateDTimeUTCTo { get; set; }
    public string? EffDateStartFrom { get; set; }
    public string? EffDateStartTo { get; set; }
    public string? UsePrmDTimeFrom { get; set; }
    public string? UsePrmDTimeTo { get; set; }
    public string? CardNo { get; set; }
    public string? IDCardNo { get; set; }
    public string? MemberNo { get; set; }
    public string? PhoneNo { get; set; }
    public string? CardType { get; set; }
    public string? CardTypeUse { get; set; }
    public string? PrProgramCode { get; set; }
    public double? PointRefFrom { get; set; }
    public double? PointRefTo { get; set; }
    public double? PointChRankTotalFrom { get; set; }
    public double? PointChRankTotalTo { get; set; }
    public double? AmountChTotalFrom { get; set; }
    public double? AmountChTotalTo { get; set; }
    public string? DealPointType { get; set; }
    public string? FlagPoint { get; set; }
    public string? DLCode { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class CrdCardTxCreateReq
{
    public string? TransactionNo { get; set; }
    public string? CardNo { get; set; }
    public string? DealPointType { get; set; }
    public double? AmountChTotal { get; set; }
    public double? PointRef { get; set; }
    public double? QtyVisitChTotal { get; set; }
    public double? QtyPrChTotal { get; set; }
    public string? PrProgramCode { get; set; }
    public string? DLCode { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}
