using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 RptMasterDataController.cs &amp; Report.cs:6279-9750, 10050-10870 — Rpt_MasterData &amp; Rpt_MasterDataSpec
/// (WA_Rpt_MasterData_Get / WA_Rpt_MasterData_Perform).
/// </summary>
[Authorize]
public class RptMasterDataController(AppDbContext db) : ControllerBase
{

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }

    private static object ProjectMaster(RptMasterDataEntity x) => new
    {
        x.PeriodMonth,
        x.NetworkID,
        x.OrgID,
        x.QtyRegistrationCardS,
        x.QtyRegistrationCardG,
        x.QtyRegistrationCardP,
        x.QtyCardUp,
        x.QtyCardDown,
        x.QtyCardKeep,
        x.QtyMemberCancel,
        x.QtyCardS,
        x.QtyCardG,
        x.QtyCardP,
        x.QtyCardExceptionG,
        x.QtyCardExceptionP,
        x.QtyServiceDMSPaymented,
        x.QtyServiceDMS,
        x.QtyCarUseServiceDMS,
        x.QtyConsumption,
        x.QtyInCrease,
        x.QtyServiceTurn,
        x.AmountPointInCrease,
        x.AmountPointUse,
        x.QtyPointUse,
        x.QtyMemberPointUse,
        x.QtyMemberUsePromotion,
        x.AmountConsumptionS,
        x.AmountConsumptionG,
        x.AmountConsumptionP,
        x.AmountPointInCreaseS,
        x.AmountPointInCreaseG,
        x.AmountPointInCreaseP,
        x.PointConsumption,
        x.PointSales,
        x.PointIntroduction,
        x.PointBirthday,
        x.PointUse,
        x.PointExpiry,
        x.PointExpiryAll,
        x.PointConsumptionAll,
        x.QtyMemberNotBack6M,
        x.QtyMemberNotBack12M,
        x.QtyMemberBack6M,
        x.QtyService,
        x.PointCancel,
        x.PointCancelAll,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectSpec(RptMasterDataSpecEntity x) => new
    {
        x.PeriodMonth,
        x.DLCPCode,
        x.NetworkID,
        x.OrgID,
        x.QtyRegistrationCardS,
        x.QtyRegistrationCardG,
        x.QtyRegistrationCardP,
        x.QtyServiceDMSPaymented,
        x.QtyServiceDMS,
        x.QtyCarUseServiceDMS,
        x.QtyConsumption,
        x.QtyInCrease,
        x.QtyServiceTurn,
        x.AmountPointInCrease,
        x.AmountPointUse,
        x.QtyPointUse,
        x.QtyMemberPointUse,
        x.QtyMemberUsePromotion,
        x.AmountConsumptionS,
        x.AmountConsumptionG,
        x.AmountConsumptionP,
        x.AmountPointInCreaseS,
        x.AmountPointInCreaseG,
        x.AmountPointInCreaseP,
        x.PointConsumption,
        x.PointSales,
        x.PointIntroduction,
        x.PointBirthday,
        x.PointUse,
        x.PointExpiry,
        x.PointExpiryAll,
        x.PointConsumptionAll,
        x.QtyService,
        x.PointCancel,
        x.PointCancelAll,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Rpt_MasterData_Get (Report.cs:10050)
    [HttpGet("/api/rpt-master-data/get"), HttpPost("/api/rpt-master-data/get"),
     HttpGet("/Rpt_MasterData/Search"), HttpPost("/Rpt_MasterData/Search"),
     HttpPost("/RptMasterData/WA_Rpt_MasterData_Get")]
    public async Task<IActionResult> Get([FromBody] RptMasterDataSearchReq? body = null, [FromQuery] RptMasterDataSearchReq? query = null)
    {
        var req = body ?? query ?? new RptMasterDataSearchReq();
        var rptType = (req.RptDateType ?? req.Rpt_MasterData?.RptDateType)?.Trim() ?? "";
        var rptYearRaw = (req.RptDateYear ?? req.Rpt_MasterData?.RptDateYear)?.Trim() ?? "";
        var rptMonthRaw = (req.RptDateMonth ?? req.Rpt_MasterData?.RptDateMonth)?.Trim() ?? "";
        var rptQuarterRaw = (req.RptDateQuarter ?? req.Rpt_MasterData?.RptDateQuarter)?.Trim() ?? "";
        var dlcp = (req.DLCPCode ?? req.DLCode ?? req.Rpt_MasterData?.DLCode)?.Trim() ?? "";

        if (rptType is not ("Month" or "Quarter" or "Year"))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_MasterData_Get_InvalidRptDateType, Message = "RptDateType phải là Month, Quarter hoặc Year." });

        if (!int.TryParse(rptYearRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year) || year < 2000 || year > 2100)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_MasterData_Get_InvalidRptDateYear, Message = "RptDateYear không hợp lệ." });

        var months = new List<string>();
        if (rptType == "Month")
        {
            if (!string.IsNullOrWhiteSpace(rptMonthRaw))
            {
                if (!int.TryParse(rptMonthRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var m) || m < 1 || m > 12)
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_MasterData_Get, Message = "RptDateMonth không hợp lệ (1..12)." });
                months.Add($"{year:D4}-{m:D2}-01");
            }
            else
            {
                for (int m = 1; m <= 12; m++) months.Add($"{year:D4}-{m:D2}-01");
            }
        }
        else if (rptType == "Quarter")
        {
            if (!int.TryParse(rptQuarterRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var qtr) || qtr < 1 || qtr > 4)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_MasterData_Get_InvalidRptDateQuarter, Message = "RptDateQuarter phải là 1, 2, 3 hoặc 4." });
            var startM = (qtr - 1) * 3 + 1;
            for (int i = 0; i < 3; i++) months.Add($"{year:D4}-{startM + i:D2}-01");
        }
        else // Year
        {
            for (int m = 1; m <= 12; m++) months.Add($"{year:D4}-{m:D2}-01");
        }

        var masterRows = await db.RptMasterDatas.AsNoTracking()
            .Where(x => months.Contains(x.PeriodMonth))
            .OrderByDescending(x => x.PeriodMonth)
            .ToListAsync();

        var specQ = db.RptMasterDataSpecs.AsNoTracking().Where(x => months.Contains(x.PeriodMonth));
        if (!string.IsNullOrWhiteSpace(dlcp) && !string.Equals(dlcp, "HTV", StringComparison.OrdinalIgnoreCase))
            specQ = specQ.Where(x => x.DLCPCode == dlcp);

        var specRows = await specQ.OrderByDescending(x => x.PeriodMonth).ThenBy(x => x.DLCPCode).ToListAsync();

        List<object> masterProjected;
        List<object> specProjected;

        if (rptType == "Month")
        {
            masterProjected = masterRows.Select(ProjectMaster).ToList();
            specProjected = specRows.Select(ProjectSpec).ToList();
        }
        else
        {
            // Report.cs:10669-10870 — Quarter/Year: cộng dồn chỉ số phát sinh, lấy snapshot lũy kế từ tháng cuối trong kỳ
            if (masterRows.Count == 0)
            {
                masterProjected = [];
            }
            else
            {
                var latest = masterRows.OrderByDescending(x => x.PeriodMonth).First();
                var agg = new RptMasterDataEntity
                {
                    PeriodMonth = latest.PeriodMonth,
                    NetworkID = latest.NetworkID,
                    OrgID = latest.OrgID,
                    QtyRegistrationCardS = masterRows.Sum(r => r.QtyRegistrationCardS),
                    QtyRegistrationCardG = masterRows.Sum(r => r.QtyRegistrationCardG),
                    QtyRegistrationCardP = masterRows.Sum(r => r.QtyRegistrationCardP),
                    QtyCardUp = masterRows.Sum(r => r.QtyCardUp),
                    QtyCardDown = masterRows.Sum(r => r.QtyCardDown),
                    QtyCardKeep = masterRows.Sum(r => r.QtyCardKeep),
                    QtyMemberCancel = masterRows.Sum(r => r.QtyMemberCancel),
                    QtyCardS = latest.QtyCardS,
                    QtyCardG = latest.QtyCardG,
                    QtyCardP = latest.QtyCardP,
                    QtyCardExceptionG = latest.QtyCardExceptionG,
                    QtyCardExceptionP = latest.QtyCardExceptionP,
                    QtyServiceDMSPaymented = latest.QtyServiceDMSPaymented,
                    QtyServiceDMS = latest.QtyServiceDMS,
                    QtyCarUseServiceDMS = latest.QtyCarUseServiceDMS,
                    QtyConsumption = masterRows.Sum(r => r.QtyConsumption),
                    QtyInCrease = masterRows.Sum(r => r.QtyInCrease),
                    QtyServiceTurn = masterRows.Sum(r => r.QtyServiceTurn),
                    AmountPointInCrease = masterRows.Sum(r => r.AmountPointInCrease),
                    AmountPointUse = masterRows.Sum(r => r.AmountPointUse),
                    QtyPointUse = masterRows.Sum(r => r.QtyPointUse),
                    QtyMemberPointUse = masterRows.Sum(r => r.QtyMemberPointUse),
                    QtyMemberUsePromotion = masterRows.Sum(r => r.QtyMemberUsePromotion),
                    AmountConsumptionS = masterRows.Sum(r => r.AmountConsumptionS),
                    AmountConsumptionG = masterRows.Sum(r => r.AmountConsumptionG),
                    AmountConsumptionP = masterRows.Sum(r => r.AmountConsumptionP),
                    AmountPointInCreaseS = masterRows.Sum(r => r.AmountPointInCreaseS),
                    AmountPointInCreaseG = masterRows.Sum(r => r.AmountPointInCreaseG),
                    AmountPointInCreaseP = masterRows.Sum(r => r.AmountPointInCreaseP),
                    PointConsumption = masterRows.Sum(r => r.PointConsumption),
                    PointSales = masterRows.Sum(r => r.PointSales),
                    PointIntroduction = masterRows.Sum(r => r.PointIntroduction),
                    PointBirthday = masterRows.Sum(r => r.PointBirthday),
                    PointUse = masterRows.Sum(r => r.PointUse),
                    PointExpiry = masterRows.Sum(r => r.PointExpiry),
                    PointExpiryAll = latest.PointExpiryAll,
                    PointConsumptionAll = latest.PointConsumptionAll,
                    QtyMemberNotBack6M = latest.QtyMemberNotBack6M,
                    QtyMemberNotBack12M = latest.QtyMemberNotBack12M,
                    QtyMemberBack6M = latest.QtyMemberBack6M,
                    QtyService = latest.QtyService,
                    PointCancel = masterRows.Sum(r => r.PointCancel),
                    PointCancelAll = latest.PointCancelAll,
                    LogLUDTimeUTC = latest.LogLUDTimeUTC,
                    LogLUBy = latest.LogLUBy
                };
                masterProjected = [ProjectMaster(agg)];
            }

            specProjected = specRows
                .GroupBy(s => s.DLCPCode)
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var latest = g.OrderByDescending(x => x.PeriodMonth).First();
                    return ProjectSpec(new RptMasterDataSpecEntity
                    {
                        PeriodMonth = latest.PeriodMonth,
                        DLCPCode = g.Key,
                        NetworkID = latest.NetworkID,
                        OrgID = latest.OrgID,
                        QtyRegistrationCardS = g.Sum(r => r.QtyRegistrationCardS),
                        QtyRegistrationCardG = g.Sum(r => r.QtyRegistrationCardG),
                        QtyRegistrationCardP = g.Sum(r => r.QtyRegistrationCardP),
                        QtyServiceDMSPaymented = latest.QtyServiceDMSPaymented,
                        QtyServiceDMS = latest.QtyServiceDMS,
                        QtyCarUseServiceDMS = latest.QtyCarUseServiceDMS,
                        QtyConsumption = g.Sum(r => r.QtyConsumption),
                        QtyInCrease = g.Sum(r => r.QtyInCrease),
                        QtyServiceTurn = g.Sum(r => r.QtyServiceTurn),
                        AmountPointInCrease = g.Sum(r => r.AmountPointInCrease),
                        AmountPointUse = g.Sum(r => r.AmountPointUse),
                        QtyPointUse = g.Sum(r => r.QtyPointUse),
                        QtyMemberPointUse = g.Sum(r => r.QtyMemberPointUse),
                        QtyMemberUsePromotion = g.Sum(r => r.QtyMemberUsePromotion),
                        AmountConsumptionS = g.Sum(r => r.AmountConsumptionS),
                        AmountConsumptionG = g.Sum(r => r.AmountConsumptionG),
                        AmountConsumptionP = g.Sum(r => r.AmountConsumptionP),
                        AmountPointInCreaseS = g.Sum(r => r.AmountPointInCreaseS),
                        AmountPointInCreaseG = g.Sum(r => r.AmountPointInCreaseG),
                        AmountPointInCreaseP = g.Sum(r => r.AmountPointInCreaseP),
                        PointConsumption = g.Sum(r => r.PointConsumption),
                        PointSales = g.Sum(r => r.PointSales),
                        PointIntroduction = g.Sum(r => r.PointIntroduction),
                        PointBirthday = g.Sum(r => r.PointBirthday),
                        PointUse = g.Sum(r => r.PointUse),
                        PointExpiry = g.Sum(r => r.PointExpiry),
                        PointExpiryAll = latest.PointExpiryAll,
                        PointConsumptionAll = latest.PointConsumptionAll,
                        QtyService = latest.QtyService,
                        PointCancel = g.Sum(r => r.PointCancel),
                        PointCancelAll = latest.PointCancelAll,
                        LogLUDTimeUTC = latest.LogLUDTimeUTC,
                        LogLUBy = latest.LogLUBy
                    });
                }).ToList();
        }

        // Report.cs: if DLCPCode != "HTV", spec is filtered for that dealer; HTV returns both Master + Spec
        var isSingleDealer = !string.IsNullOrWhiteSpace(dlcp) && !string.Equals(dlcp, "HTV", StringComparison.OrdinalIgnoreCase);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 RptMasterDataController.cs::WA_Rpt_MasterData_Get — Rpt_MasterData",
            MySummaryTable = new { MyCount = isSingleDealer ? specProjected.Count : masterProjected.Count },
            Lst_Rpt_MasterData = isSingleDealer ? new List<object>() : masterProjected,
            Lst_Rpt_MasterDataSpec = specProjected,
            Data = new
            {
                Lst_Rpt_MasterData = isSingleDealer ? new List<object>() : masterProjected,
                Lst_Rpt_MasterDataSpec = specProjected
            }
        });
    }

    // 2. WA_Rpt_MasterData_Perform (Report.cs:6279, 8065 — tổng hợp dữ liệu tháng vào Rpt_MasterData & Rpt_MasterDataSpec)
    [HttpPost("/api/rpt-master-data/perform"), HttpPost("/Rpt_MasterData/Perform"),
     HttpPost("/RptMasterData/WA_Rpt_MasterData_Perform")]
    public async Task<IActionResult> Perform([FromBody] RptMasterDataPerformReq? req)
    {
        DateTime refDate;
        if (string.IsNullOrWhiteSpace(req?.TDate))
        {
            refDate = DateTime.UtcNow;
        }
        else if (!DateTime.TryParseExact(req.TDate.Trim(), ["yyyy-MM-dd", "yyyy-MM"], CultureInfo.InvariantCulture, DateTimeStyles.None, out refDate))
        {
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_MasterData, Message = "TDate phải theo định dạng yyyy-MM-dd hoặc yyyy-MM." });
        }

        // Report.cs:8101 — dtimePeriodMonth = dtimeTDate.AddMonths(-1)
        var dtimePeriodMonth = refDate.AddMonths(-1);
        var periodStart = new DateTime(dtimePeriodMonth.Year, dtimePeriodMonth.Month, 1);
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);
        var periodMonth = periodStart.ToString("yyyy-MM-01");
        var periodMonthPrev = periodStart.AddMonths(-1).ToString("yyyy-MM-01");
        var firstDay = periodStart.ToString("yyyy-MM-dd");
        var lastDay = periodEnd.ToString("yyyy-MM-dd");
        var dFrom = $"{firstDay} 00:00:00";
        var dTo = $"{lastDay} 23:59:59";
        var sixMonthsAgo = periodStart.AddMonths(-5).ToString("yyyy-MM-01 00:00:00");
        var oneYearAgo = periodStart.AddMonths(-11).ToString("yyyy-MM-01 00:00:00");
        var nowUtc = NowUtc();
        var actor = Actor(req?.WAUserCode);
        var networkId = string.IsNullOrWhiteSpace(req?.NetworkID) ? "3253935000" : req!.NetworkID!.Trim();
        var orgId = string.IsNullOrWhiteSpace(req?.OrgID) ? "3253935000" : req!.OrgID!.Trim();

        var cards = await db.CrdCards.AsNoTracking().ToListAsync();
        var members = await db.CrdMembers.AsNoTracking().ToListAsync();
        var memberMap = members.ToDictionary(m => m.MemberNo);
        var allTxs = await db.CrdCardTransactions.AsNoTracking().ToListAsync();
        var dealers = await db.MstDealerCps.AsNoTracking()
            .Where(d => d.FlagActive == "1" && d.FlagRoot == "0")
            .ToListAsync();

        static bool InPeriod(string? dtime, string from, string to) =>
            !string.IsNullOrWhiteSpace(dtime) && string.CompareOrdinal(dtime, from) >= 0 && string.CompareOrdinal(dtime, to) <= 0;
        static bool InDateRange(string? dateStr, string fromDate, string toDate) =>
            !string.IsNullOrWhiteSpace(dateStr) && string.CompareOrdinal(dateStr, fromDate) >= 0 && string.CompareOrdinal(dateStr, toDate) <= 0;

        // Report.cs:8184-8195 — Lọc giao dịch phát sinh trong kỳ & hết hạn/hủy cuối kỳ
        var txs = allTxs.Where(t =>
            (InPeriod(t.CreateDTimeUTC, dFrom, dTo) &&
             t.DealPointType is "BIRTHDAY" or "INTRODUCTION" or "SALES" or "CONSUMPTION" or "POINTUSE" or "POINTINCREASE" or "PRPROGRAM" or "SERVICETURN")
            ||
            ((t.DealPointType is "POINTEXPIRY" or "POINTCANCEL") &&
             (t.PointExpiryDTime == lastDay || InPeriod(t.CreateDTimeUTC, dFrom, dTo)))
        ).ToList();

        // Report.cs:8204-8216 — Kỳ thẻ hiệu lực tại thời điểm chạy báo cáo
        var activePeriodCards = cards
            .Where(c => !string.IsNullOrWhiteSpace(c.EffDateEnd) && string.CompareOrdinal(c.EffDateEnd, lastDay) >= 0 &&
                        !string.IsNullOrWhiteSpace(c.ApproveDTimeUTC) && string.CompareOrdinal(c.ApproveDTimeUTC, dTo) <= 0)
            .GroupBy(c => c.MemberNo)
            .Select(g => g.OrderByDescending(c => c.EffDateStart).First())
            .ToList();
        if (activePeriodCards.Count == 0)
            activePeriodCards = cards.Where(c => c.CardStatus == "ACTIVE").ToList();

        var prevMaster = await db.RptMasterDatas.AsNoTracking().FirstOrDefaultAsync(x => x.PeriodMonth == periodMonthPrev);
        var prevSpecs = await db.RptMasterDataSpecs.AsNoTracking()
            .Where(x => x.PeriodMonth == periodMonthPrev)
            .ToDictionaryAsync(x => x.DLCPCode);

        // Report.cs:8228-8246 — Thẻ phát hành mới trong kỳ (join Crd_Member & Crd_Card)
        var newRegCards = (from c in cards
                           join m in members on c.MemberNo equals m.MemberNo
                           where c.CardSourceCode == "NEW" && InDateRange(m.MemberActiveDate, firstDay, lastDay)
                           select new { m.DLCodeRegis, c.CardTypeUse }).ToList();

        // Report.cs:9008-9175 — Lượt DV 6M / 12M
        var stBack6M = allTxs.Where(t => t.DealPointType == "SERVICETURN" && InPeriod(t.CreateDTimeUTC, sixMonthsAgo, dTo))
            .Select(t => t.MemberNo).ToHashSet();
        var st6To12M = allTxs.Where(t => t.DealPointType == "SERVICETURN" &&
                                         !string.IsNullOrWhiteSpace(t.CreateDTimeUTC) &&
                                         string.CompareOrdinal(t.CreateDTimeUTC, sixMonthsAgo) < 0 &&
                                         string.CompareOrdinal(t.CreateDTimeUTC, oneYearAgo) > 0)
            .Select(t => t.MemberNo).ToHashSet();
        var stBack12M = allTxs.Where(t => t.DealPointType == "SERVICETURN" && InPeriod(t.CreateDTimeUTC, oneYearAgo, dTo))
            .Select(t => t.MemberNo).ToHashSet();
        var stBefore12M = allTxs.Where(t => t.DealPointType == "SERVICETURN" &&
                                            !string.IsNullOrWhiteSpace(t.CreateDTimeUTC) &&
                                            string.CompareOrdinal(t.CreateDTimeUTC, oneYearAgo) < 0)
            .Select(t => t.MemberNo).ToHashSet();
        var st12MTxs = allTxs.Where(t => t.DealPointType == "SERVICETURN" && InPeriod(t.CreateDTimeUTC, oneYearAgo, dTo)).ToList();

        static double TxUseAmount(CrdCardTransactionEntity t) =>
            Math.Abs((t.AmountChTotal ?? 0) != 0 ? t.AmountChTotal!.Value : (t.AmountRef ?? 0));
        static double TxUsePoint(CrdCardTransactionEntity t) =>
            Math.Abs((t.PointChTotal ?? 0) != 0 ? t.PointChTotal!.Value : (t.AmountChTotal ?? 0));

        bool IsExpiryTx(CrdCardTransactionEntity t)
        {
            if (t.DealPointType != "POINTEXPIRY") return false;
            if (!memberMap.TryGetValue(t.MemberNo, out var m) || string.IsNullOrWhiteSpace(m.InactiveDTimeUTC)) return true;
            return string.CompareOrdinal(t.CreateDTimeUTC, m.InactiveDTimeUTC) < 0;
        }
        bool IsCancelTx(CrdCardTransactionEntity t)
        {
            if (t.DealPointType == "POINTCANCEL") return true;
            if (t.DealPointType != "POINTEXPIRY") return false;
            return memberMap.TryGetValue(t.MemberNo, out var m) && !string.IsNullOrWhiteSpace(m.InactiveDTimeUTC) &&
                   string.CompareOrdinal(m.InactiveDTimeUTC, t.CreateDTimeUTC) < 0;
        }

        var pointExpiryMaster = txs.Where(IsExpiryTx).Sum(TxUsePoint);
        var pointCancelMaster = txs.Where(IsCancelTx).Sum(TxUsePoint);
        var pointConsAllMaster = allTxs
            .Where(t => t.DealPointType == "CONSUMPTION" && !string.IsNullOrWhiteSpace(t.CreateDTimeUTC) && string.CompareOrdinal(t.CreateDTimeUTC, dTo) <= 0)
            .Sum(t => (t.AmountChTotal ?? 0) != 0 ? t.AmountChTotal!.Value : (t.PointChTotal ?? 0));

        var master = new RptMasterDataEntity
        {
            PeriodMonth = periodMonth,
            NetworkID = networkId,
            OrgID = orgId,
            QtyRegistrationCardS = newRegCards.Count(x => x.CardTypeUse == "S"),
            QtyRegistrationCardG = newRegCards.Count(x => x.CardTypeUse == "G"),
            QtyRegistrationCardP = newRegCards.Count(x => x.CardTypeUse == "P"),
            QtyCardUp = cards.Count(c => c.CardSourceCode == "UP" && InDateRange(c.EffDateStart, firstDay, lastDay)),
            QtyCardDown = cards.Count(c => c.CardSourceCode == "DOWN" && InDateRange(c.EffDateStart, firstDay, lastDay)),
            QtyCardKeep = cards.Count(c => c.CardSourceCode == "KEEP" && InDateRange(c.EffDateStart, firstDay, lastDay)),
            QtyMemberCancel = members.Count(m => m.CardStatus == "CANCEL" && InPeriod(m.InactiveDTimeUTC, dFrom, dTo)),
            QtyCardS = activePeriodCards.Count(c => c.CardTypeUse == "S"),
            QtyCardG = activePeriodCards.Count(c => c.CardTypeUse == "G"),
            QtyCardP = activePeriodCards.Count(c => c.CardTypeUse == "P"),
            QtyCardExceptionG = activePeriodCards.Count(c => c.CardTypeUse == "G" && c.FlagExceptionally == "1"),
            QtyCardExceptionP = activePeriodCards.Count(c => c.CardTypeUse == "P" && c.FlagExceptionally == "1"),
            QtyConsumption = txs.Count(t => t.DealPointType == "CONSUMPTION"),
            QtyInCrease = txs.Count(t => t.DealPointType == "POINTINCREASE"),
            QtyServiceTurn = txs.Count(t => t.DealPointType == "SERVICETURN" && (t.AmountAvailPrevious ?? 0) == 0),
            AmountPointInCrease = txs.Where(t => t.DealPointType == "POINTINCREASE").Sum(t => t.AmountRef ?? 0),
            AmountPointUse = txs.Where(t => t.DealPointType == "POINTUSE").Sum(TxUseAmount),
            QtyPointUse = txs.Count(t => t.DealPointType == "POINTUSE"),
            QtyMemberPointUse = txs.Where(t => t.DealPointType == "POINTUSE").Select(t => t.MemberNo).Distinct().Count(),
            QtyMemberUsePromotion = txs.Where(t => t.DealPointType == "PRPROGRAM").Select(t => t.MemberNo).Distinct().Count(),
            AmountConsumptionS = txs.Where(t => t.DealPointType == "CONSUMPTION" && t.CardTypeUse == "S").Sum(t => t.AmountRef ?? 0),
            AmountConsumptionG = txs.Where(t => t.DealPointType == "CONSUMPTION" && t.CardTypeUse == "G").Sum(t => t.AmountRef ?? 0),
            AmountConsumptionP = txs.Where(t => t.DealPointType == "CONSUMPTION" && t.CardTypeUse == "P").Sum(t => t.AmountRef ?? 0),
            AmountPointInCreaseS = txs.Where(t => t.DealPointType == "POINTINCREASE" && t.CardTypeUse == "S").Sum(t => t.AmountRef ?? 0),
            AmountPointInCreaseG = txs.Where(t => t.DealPointType == "POINTINCREASE" && t.CardTypeUse == "G").Sum(t => t.AmountRef ?? 0),
            AmountPointInCreaseP = txs.Where(t => t.DealPointType == "POINTINCREASE" && t.CardTypeUse == "P").Sum(t => t.AmountRef ?? 0),
            PointConsumption = txs.Where(t => t.DealPointType == "CONSUMPTION").Sum(t => t.PointChTotal ?? 0),
            PointSales = txs.Where(t => t.DealPointType == "SALES").Sum(t => t.PointChTotal ?? 0),
            PointIntroduction = txs.Where(t => t.DealPointType == "INTRODUCTION").Sum(t => t.PointChTotal ?? 0),
            PointBirthday = txs.Where(t => t.DealPointType == "BIRTHDAY").Sum(t => t.PointChTotal ?? 0),
            PointUse = txs.Where(t => t.DealPointType == "POINTUSE").Sum(TxUsePoint),
            PointExpiry = pointExpiryMaster,
            PointExpiryAll = pointExpiryMaster + (prevMaster?.PointExpiryAll ?? 0),
            PointConsumptionAll = pointConsAllMaster,
            QtyMemberNotBack6M = st6To12M.Count(m => !stBack6M.Contains(m)),
            QtyMemberNotBack12M = stBefore12M.Count(m => !stBack12M.Contains(m)),
            QtyMemberBack6M = stBack6M.Count,
            QtyService = st12MTxs.Count,
            PointCancel = pointCancelMaster,
            PointCancelAll = pointCancelMaster + (prevMaster?.PointCancelAll ?? 0),
            LogLUDTimeUTC = nowUtc,
            LogLUBy = actor
        };

        var specs = dealers.Select(dl =>
        {
            var dTxs = txs.Where(t => t.DLCode == dl.DLCPCode).ToList();
            var dExp = dTxs.Where(IsExpiryTx).Sum(TxUsePoint);
            var dCan = dTxs.Where(IsCancelTx).Sum(TxUsePoint);
            var dConsAll = allTxs
                .Where(t => t.DLCode == dl.DLCPCode && t.DealPointType == "CONSUMPTION" && !string.IsNullOrWhiteSpace(t.CreateDTimeUTC) && string.CompareOrdinal(t.CreateDTimeUTC, dTo) <= 0)
                .Sum(t => (t.AmountChTotal ?? 0) != 0 ? t.AmountChTotal!.Value : (t.PointChTotal ?? 0));
            prevSpecs.TryGetValue(dl.DLCPCode, out var prevS);

            return new RptMasterDataSpecEntity
            {
                PeriodMonth = periodMonth,
                DLCPCode = dl.DLCPCode,
                NetworkID = networkId,
                OrgID = orgId,
                QtyRegistrationCardS = newRegCards.Count(x => x.DLCodeRegis == dl.DLCPCode && x.CardTypeUse == "S"),
                QtyRegistrationCardG = newRegCards.Count(x => x.DLCodeRegis == dl.DLCPCode && x.CardTypeUse == "G"),
                QtyRegistrationCardP = newRegCards.Count(x => x.DLCodeRegis == dl.DLCPCode && x.CardTypeUse == "P"),
                QtyConsumption = dTxs.Count(t => t.DealPointType == "CONSUMPTION"),
                QtyInCrease = dTxs.Count(t => t.DealPointType == "POINTINCREASE"),
                QtyServiceTurn = dTxs.Count(t => t.DealPointType == "SERVICETURN" && (t.AmountAvailPrevious ?? 0) == 0),
                AmountPointInCrease = dTxs.Where(t => t.DealPointType == "POINTINCREASE").Sum(t => t.AmountRef ?? 0),
                AmountPointUse = dTxs.Where(t => t.DealPointType == "POINTUSE").Sum(TxUseAmount),
                QtyPointUse = dTxs.Count(t => t.DealPointType == "POINTUSE"),
                QtyMemberPointUse = dTxs.Where(t => t.DealPointType == "POINTUSE").Select(t => t.MemberNo).Distinct().Count(),
                QtyMemberUsePromotion = dTxs.Where(t => t.DealPointType == "PRPROGRAM").Select(t => t.MemberNo).Distinct().Count(),
                AmountConsumptionS = dTxs.Where(t => t.DealPointType == "CONSUMPTION" && t.CardTypeUse == "S").Sum(t => t.AmountRef ?? 0),
                AmountConsumptionG = dTxs.Where(t => t.DealPointType == "CONSUMPTION" && t.CardTypeUse == "G").Sum(t => t.AmountRef ?? 0),
                AmountConsumptionP = dTxs.Where(t => t.DealPointType == "CONSUMPTION" && t.CardTypeUse == "P").Sum(t => t.AmountRef ?? 0),
                AmountPointInCreaseS = dTxs.Where(t => t.DealPointType == "POINTINCREASE" && t.CardTypeUse == "S").Sum(t => t.AmountRef ?? 0),
                AmountPointInCreaseG = dTxs.Where(t => t.DealPointType == "POINTINCREASE" && t.CardTypeUse == "G").Sum(t => t.AmountRef ?? 0),
                AmountPointInCreaseP = dTxs.Where(t => t.DealPointType == "POINTINCREASE" && t.CardTypeUse == "P").Sum(t => t.AmountRef ?? 0),
                PointConsumption = dTxs.Where(t => t.DealPointType == "CONSUMPTION").Sum(t => t.PointChTotal ?? 0),
                PointSales = dTxs.Where(t => t.DealPointType == "SALES").Sum(t => t.PointChTotal ?? 0),
                PointIntroduction = dTxs.Where(t => t.DealPointType == "INTRODUCTION").Sum(t => t.PointChTotal ?? 0),
                PointBirthday = dTxs.Where(t => t.DealPointType == "BIRTHDAY").Sum(t => t.PointChTotal ?? 0),
                PointUse = dTxs.Where(t => t.DealPointType == "POINTUSE").Sum(TxUsePoint),
                PointExpiry = dExp,
                PointExpiryAll = dExp + (prevS?.PointExpiryAll ?? 0),
                PointConsumptionAll = dConsAll,
                QtyService = st12MTxs.Count(t => t.DLCode == dl.DLCPCode),
                PointCancel = dCan,
                PointCancelAll = dCan + (prevS?.PointCancelAll ?? 0),
                LogLUDTimeUTC = nowUtc,
                LogLUBy = actor
            };
        }).ToList();

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var oldMaster = await db.RptMasterDatas.FirstOrDefaultAsync(x => x.PeriodMonth == periodMonth);
            if (oldMaster != null) db.RptMasterDatas.Remove(oldMaster);
            var oldSpecs = await db.RptMasterDataSpecs.Where(x => x.PeriodMonth == periodMonth).ToListAsync();
            if (oldSpecs.Count > 0) db.RptMasterDataSpecs.RemoveRange(oldSpecs);
            await db.SaveChangesAsync();

            db.RptMasterDatas.Add(master);
            if (specs.Count > 0) db.RptMasterDataSpecs.AddRange(specs);
            await db.SaveChangesAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 RptMasterDataController.cs::WA_Rpt_MasterData_Perform — Rpt_MasterData",
            PeriodMonth = periodMonth,
            Rpt_MasterData = ProjectMaster(master),
            Lst_Rpt_MasterDataSpec = specs.Select(ProjectSpec).ToList()
        });
    }
}

public class RptMasterDataSearchReq
{
    public string? DLCode { get; set; }
    public string? DLCPCode { get; set; }
    public string? RptDateType { get; set; }
    public string? RptDateMonth { get; set; }
    public string? RptDateQuarter { get; set; }
    public string? RptDateYear { get; set; }
    public RptMasterDataFilterReq? Rpt_MasterData { get; set; }
}

public class RptMasterDataFilterReq
{
    public string? DLCode { get; set; }
    public string? RptDateType { get; set; }
    public string? RptDateMonth { get; set; }
    public string? RptDateQuarter { get; set; }
    public string? RptDateYear { get; set; }
}

public class RptMasterDataPerformReq
{
    public string? TDate { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? WAUserCode { get; set; }
}
