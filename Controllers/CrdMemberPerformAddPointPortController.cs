using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 CrdMemberPerformAddPointController.cs &amp; Transaction.AddPoint.cs:28-647
/// — Tích điểm mua xe mới bù (SALES) cho hội viên theo PointBuyCar × UNITPOINTTOMONEY.
/// </summary>
public class CrdMemberPerformAddPointController(AppDbContext db) : Controller
{
    [HttpGet("/CrdMemberPerformAddPoint")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Thực hiện tích điểm mua xe (Crd_MemberPerformAddPoint)";
        return View();
    }

    [HttpGet("/api/crd-member-perform-addpoint/list")]
    public async Task<IActionResult> List([FromQuery] string? memberNo = null)
    {
        var mq = db.CrdMembers.AsNoTracking()
            .Where(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve && (m.PointBuyCar ?? 0) > 0);
        if (!string.IsNullOrWhiteSpace(memberNo))
            mq = mq.Where(m => m.MemberNo == memberNo.Trim());

        var candidates = await mq.OrderBy(m => m.MemberNo).ToListAsync();
        var txList = await db.CrdCardTransactions.AsNoTracking()
            .Where(t => t.DealPointType == LoyaltyConst.DealPointType.Sales)
            .OrderByDescending(t => t.AutoId)
            .Take(100)
            .ToListAsync();

        var param = await db.MstParamSyss.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ParamCode == "UNITPOINTTOMONEY" && p.FlagActive == "1");
        double unitMoney = 1000;
        if (param != null && double.TryParse(param.ParamValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) && parsed > 0)
            unitMoney = parsed;

        return Ok(new
        {
            Success = true,
            Data = new
            {
                UnitPointToMoney = unitMoney,
                Lst_Crd_Member_Candidates = candidates.Select(m => new
                {
                    m.MemberNo,
                    m.MemberName,
                    m.OrgID,
                    m.DLCodeRegis,
                    m.CarNo,
                    m.VIN,
                    m.CardTypeUse,
                    m.CardTypeInit,
                    m.PointBuyCar,
                    m.PointAvail,
                    m.AmountAvail,
                    m.MemberStatus
                }),
                Lst_Crd_CardTransaction_Sales = txList.Select(t => new
                {
                    t.AutoId,
                    t.RefNo,
                    t.MemberNo,
                    t.CardNo,
                    t.DLCode,
                    t.DealPointType,
                    t.PointChTotal,
                    t.AmountChTotal,
                    t.CreateDTimeUTC,
                    t.CreateBy,
                    t.FunctionRemark
                })
            }
        });
    }

    [HttpPost("/api/crd-member-perform-addpoint/run"), HttpPost("/CrdMemberPerformAddPoint/Perform"),
     HttpPost("/CrdMemberPerformAddPoint/WA_Crd_Member_PerformBuyNewCar")]
    public async Task<IActionResult> PerformBuyNewCar([FromBody] PerformAddPointReq? req = null)
    {
        var r = req ?? new PerformAddPointReq();
        var now = DateTime.UtcNow;
        var nowUtc = now.ToString("yyyy-MM-dd HH:mm:ss");
        var actor = string.IsNullOrWhiteSpace(r.UserCode) ? "admin@htv.vn" : r.UserCode.Trim();

        var param = await db.MstParamSyss.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ParamCode == "UNITPOINTTOMONEY" && p.FlagActive == "1");
        if (param == null || !double.TryParse(param.ParamValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var unitMoney) || unitMoney <= 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Crd_Member_PerformBuyNewCar, ErrorMessage = "Thiếu tham số UNITPOINTTOMONEY hoạt động." });

        var mq = db.CrdMembers.Where(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve && (m.PointBuyCar ?? 0) > 0);
        if (!string.IsNullOrWhiteSpace(r.MemberNo))
            mq = mq.Where(m => m.MemberNo == r.MemberNo.Trim());

        var members = await mq.OrderBy(m => m.MemberNo).ToListAsync();
        if (!string.IsNullOrWhiteSpace(r.MemberNo) && members.Count == 0)
        {
            var anyMem = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo == r.MemberNo.Trim());
            if (anyMem == null)
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, ErrorMessage = $"Không tìm thấy hội viên '{r.MemberNo.Trim()}'." });
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_PerformBuyNewCar, ErrorMessage = $"Hội viên '{r.MemberNo.Trim()}' không đủ điều kiện PointBuyCar > 0 hoặc chưa APPROVE." });
        }

        var memberNos = members.Select(m => m.MemberNo).ToList();
        var cards = await db.CrdCards
            .Where(c => memberNos.Contains(c.MemberNo) && c.CardStatus == LoyaltyConst.CardStatus.Approve)
            .OrderByDescending(c => c.ApproveDTimeUTC)
            .ToListAsync();
        var cardByMember = cards
            .GroupBy(c => $"{c.OrgID}|{c.MemberNo}")
            .ToDictionary(g => g.Key, g => g.First());
        var cardByMemberNo = cards
            .GroupBy(c => c.MemberNo)
            .ToDictionary(g => g.Key, g => g.First());

        var existingSalesMembers = (await db.CrdCardTransactions.AsNoTracking()
            .Where(t => memberNos.Contains(t.MemberNo) && t.DealPointType == LoyaltyConst.DealPointType.Sales)
            .Select(t => t.MemberNo)
            .ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var created = new List<object>();
        var skipped = new List<object>();

        foreach (var m in members)
        {
            if (existingSalesMembers.Contains(m.MemberNo))
            {
                skipped.Add(new { m.MemberNo, Reason = "ALREADY_ADDED_SALES" });
                continue;
            }

            if (!cardByMember.TryGetValue($"{m.OrgID}|{m.MemberNo}", out var card))
                cardByMemberNo.TryGetValue(m.MemberNo, out card);
            if (card == null)
            {
                skipped.Add(new { m.MemberNo, Reason = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound });
                continue;
            }

            var pt = m.PointBuyCar ?? 0;
            if (pt <= 0)
            {
                skipped.Add(new { m.MemberNo, Reason = "POINT_BUY_CAR_ZERO" });
                continue;
            }
            var amt = Math.Round(pt * unitMoney, 2);
            var refNo = $"NEW.{now:yyyyMMdd.HHmmss}.{m.MemberNo}";

            var tx = new CrdCardTransactionEntity
            {
                RefNo = refNo,
                ProjectCode = "LOYALTY",
                NetworkID = m.NetworkID,
                OrgID = m.OrgID,
                DLCode = m.DLCodeRegis,
                MemberNo = m.MemberNo,
                CardNo = card.CardNo,
                CardSourceCode = card.CardSourceCode,
                CardTypeUse = card.CardTypeUse,
                CardTypeInit = card.CardTypeInit,
                DealPointType = LoyaltyConst.DealPointType.Sales,
                EffDateStart = card.EffDateStart ?? now.ToString("yyyy-MM-dd"),
                EffDateEnd = card.EffDateEnd ?? now.AddYears(1).ToString("yyyy-MM-dd"),
                PointChTotal = pt,
                AmountChTotal = amt,
                PointChTotalInit = pt,
                AmountChTotalInit = amt,
                ParamPointUnit = 1,
                ParamAmountUnit = unitMoney,
                ParamCode = param.ParamCode,
                FlagViewUI = "1",
                FlagPoint = "1",
                FlagAmount = "1",
                FlagPr = "0",
                FunctionName = "Crd_Member_PerformBuyNewCar",
                FunctionActionType = "ADD",
                FunctionRemark = $"Tích điểm mua xe mới bù cho hội viên {m.MemberNo} (PointBuyCar={pt} x {unitMoney})",
                RefType = "Crd_Member",
                RefCode00 = m.CarNo,
                RefCode01 = m.VIN,
                CreateDTimeUTC = nowUtc,
                CreateBy = actor,
                LUDTimeUTC = nowUtc,
                LUBy = actor,
                LogLUDTimeUTC = nowUtc,
                LogLUBy = actor,
                PointExpiryDTime = LoyaltyConst.StdDateEndMonthOfNextYear(now)
            };
            db.CrdCardTransactions.Add(tx);

            card.PointTotal = (card.PointTotal ?? 0) + pt;
            card.PointAvail = (card.PointAvail ?? 0) + pt;
            card.AmountTotal = (card.AmountTotal ?? 0) + amt;
            card.AmountAvail = (card.AmountAvail ?? 0) + amt;
            card.LUDTimeUTC = nowUtc;
            card.LUBy = actor;
            card.LogLUDTimeUTC = nowUtc;
            card.LogLUBy = actor;

            m.PointTotal = (m.PointTotal ?? 0) + pt;
            m.PointAvail = (m.PointAvail ?? 0) + pt;
            m.PointEnd = (m.PointEnd ?? 0) + pt;
            m.AmountTotal = (m.AmountTotal ?? 0) + amt;
            m.AmountAvail = (m.AmountAvail ?? 0) + amt;
            m.AmountEnd = (m.AmountEnd ?? 0) + amt;
            m.LUDTimeUTC = nowUtc;
            m.LUBy = actor;
            m.LogLUDTimeUTC = nowUtc;
            m.LogLUBy = actor;

            created.Add(new
            {
                tx.RefNo,
                tx.MemberNo,
                tx.CardNo,
                tx.DLCode,
                tx.PointChTotal,
                tx.AmountChTotal,
                CardPointAvailAfter = card.PointAvail,
                MemberPointAvailAfter = m.PointAvail
            });
        }

        await db.SaveChangesAsync();
        return Ok(new
        {
            Success = true,
            Data = new
            {
                UnitPointToMoney = unitMoney,
                ProcessedCount = created.Count,
                SkippedCount = skipped.Count,
                Lst_Created = created,
                Lst_Skipped = skipped
            }
        });
    }
}

public class PerformAddPointReq
{
    public string? MemberNo { get; set; }
    public string? UserCode { get; set; }
}
