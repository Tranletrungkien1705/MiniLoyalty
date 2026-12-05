using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 RptMasterDataController.cs &amp; Report.cs:6279-9750, 10050-10870 — Rpt_MasterData &amp; Rpt_MasterDataSpec
/// (WA_Rpt_MasterData_Get / WA_Rpt_MasterData_Perform).
/// </summary>
public class RptMasterDataController(AppDbContext db) : Controller
{
    [HttpGet("/RptMasterData")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Báo cáo tổng hợp MasterData (Rpt_MasterData)";
        return View();
    }

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private static string Actor(string? user) => string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();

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
        DateTime targetDate;
        if (string.IsNullOrWhiteSpace(req?.TDate))
        {
            var now = DateTime.UtcNow;
            targetDate = new DateTime(now.Year, now.Month, 1).AddMonths(-1);
        }
        else if (!DateTime.TryParseExact(req.TDate.Trim(), ["yyyy-MM-dd", "yyyy-MM"], CultureInfo.InvariantCulture, DateTimeStyles.None, out targetDate))
        {
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Rpt_MasterData, Message = "TDate phải theo định dạng yyyy-MM-dd hoặc yyyy-MM." });
        }

        var periodStart = new DateTime(targetDate.Year, targetDate.Month, 1);
        var periodEnd = periodStart.AddMonths(1);
        var periodMonth = periodStart.ToString("yyyy-MM-01");
        var dFrom = periodStart.ToString("yyyy-MM-dd 00:00:00");
        var dTo = periodEnd.AddSeconds(-1).ToString("yyyy-MM-dd 23:59:59");
        var nowUtc = NowUtc();
        var actor = Actor(req?.WAUserCode);
        var networkId = string.IsNullOrWhiteSpace(req?.NetworkID) ? "3253935000" : req!.NetworkID!.Trim();
        var orgId = string.IsNullOrWhiteSpace(req?.OrgID) ? "3253935000" : req!.OrgID!.Trim();

        var cards = await db.CrdCards.AsNoTracking().ToListAsync();
        var members = await db.CrdMembers.AsNoTracking().ToListAsync();
        var txs = await db.CrdCardTransactions.AsNoTracking()
            .Where(t => string.Compare(t.CreateDTimeUTC, dFrom) >= 0 && string.Compare(t.CreateDTimeUTC, dTo) <= 0)
            .ToListAsync();
        var dealers = await db.MstDealerCps.AsNoTracking().Where(d => d.FlagActive == "1").ToListAsync();

        var master = new RptMasterDataEntity
        {
            PeriodMonth = periodMonth,
            NetworkID = networkId,
            OrgID = orgId,
            QtyRegistrationCardS = cards.Count(c => c.CardTypeUse == "S" && string.Compare(c.CreateDTimeUTC, dFrom) >= 0 && string.Compare(c.CreateDTimeUTC, dTo) <= 0),
            QtyRegistrationCardG = cards.Count(c => c.CardTypeUse == "G" && c.FlagExceptionally == "1" && string.Compare(c.CreateDTimeUTC, dFrom) >= 0 && string.Compare(c.CreateDTimeUTC, dTo) <= 0),
            QtyRegistrationCardP = cards.Count(c => c.CardTypeUse == "P" && c.FlagExceptionally == "1" && string.Compare(c.CreateDTimeUTC, dFrom) >= 0 && string.Compare(c.CreateDTimeUTC, dTo) <= 0),
            QtyCardS = cards.Count(c => c.CardStatus == "ACTIVE" && c.CardTypeUse == "S"),
            QtyCardG = cards.Count(c => c.CardStatus == "ACTIVE" && c.CardTypeUse == "G"),
            QtyCardP = cards.Count(c => c.CardStatus == "ACTIVE" && c.CardTypeUse == "P"),
            QtyCardExceptionG = cards.Count(c => c.CardStatus == "ACTIVE" && c.CardTypeUse == "G" && c.FlagExceptionally == "1"),
            QtyCardExceptionP = cards.Count(c => c.CardStatus == "ACTIVE" && c.CardTypeUse == "P" && c.FlagExceptionally == "1"),
            QtyMemberCancel = members.Count(m => m.MemberStatus == "CANCEL"),
            QtyConsumption = txs.Count(t => t.DealPointType == "CONSUMPTION"),
            QtyInCrease = txs.Count(t => t.DealPointType == "POINTINCREASE"),
            QtyServiceTurn = txs.Count(t => t.DealPointType == "SERVICETURN"),
            AmountPointInCrease = txs.Where(t => t.DealPointType == "POINTINCREASE").Sum(t => t.AmountRef ?? 0),
            AmountPointUse = txs.Where(t => t.DealPointType == "POINTUSE").Sum(t => t.AmountRef ?? 0),
            QtyPointUse = txs.Count(t => t.DealPointType == "POINTUSE"),
            QtyMemberPointUse = txs.Where(t => t.DealPointType == "POINTUSE").Select(t => t.MemberNo).Distinct().Count(),
            QtyMemberUsePromotion = txs.Where(t => t.DealPointType == "PRPROGRAM").Select(t => t.MemberNo).Distinct().Count(),
            PointConsumption = txs.Where(t => t.DealPointType == "CONSUMPTION").Sum(t => t.PointChTotal ?? 0),
            PointSales = txs.Where(t => t.DealPointType == "BUYCAR" || t.DealPointType == "POINTBUYCAR").Sum(t => t.PointChTotal ?? 0),
            PointIntroduction = txs.Where(t => t.DealPointType == "INTRO" || t.DealPointType == "POINTINTRO").Sum(t => t.PointChTotal ?? 0),
            PointBirthday = txs.Where(t => t.DealPointType == "BIRTHDAY").Sum(t => t.PointChTotal ?? 0),
            PointUse = txs.Where(t => t.DealPointType == "POINTUSE").Sum(t => Math.Abs(t.PointChTotal ?? 0)),
            PointExpiry = txs.Where(t => t.DealPointType == "POINTEXPIRY").Sum(t => Math.Abs(t.PointChTotal ?? 0)),
            PointCancel = txs.Where(t => t.DealPointType == "CANCEL").Sum(t => Math.Abs(t.PointChTotal ?? 0)),
            QtyService = txs.Count,
            LogLUDTimeUTC = nowUtc,
            LogLUBy = actor
        };

        var specs = dealers.Select(dl =>
        {
            var dTxs = txs.Where(t => t.DLCode == dl.DLCPCode).ToList();
            return new RptMasterDataSpecEntity
            {
                PeriodMonth = periodMonth,
                DLCPCode = dl.DLCPCode,
                NetworkID = networkId,
                OrgID = orgId,
                QtyConsumption = dTxs.Count(t => t.DealPointType == "CONSUMPTION"),
                QtyInCrease = dTxs.Count(t => t.DealPointType == "POINTINCREASE"),
                QtyServiceTurn = dTxs.Count(t => t.DealPointType == "SERVICETURN"),
                AmountPointInCrease = dTxs.Where(t => t.DealPointType == "POINTINCREASE").Sum(t => t.AmountRef ?? 0),
                AmountPointUse = dTxs.Where(t => t.DealPointType == "POINTUSE").Sum(t => t.AmountRef ?? 0),
                QtyPointUse = dTxs.Count(t => t.DealPointType == "POINTUSE"),
                QtyMemberPointUse = dTxs.Where(t => t.DealPointType == "POINTUSE").Select(t => t.MemberNo).Distinct().Count(),
                QtyMemberUsePromotion = dTxs.Where(t => t.DealPointType == "PRPROGRAM").Select(t => t.MemberNo).Distinct().Count(),
                PointConsumption = dTxs.Where(t => t.DealPointType == "CONSUMPTION").Sum(t => t.PointChTotal ?? 0),
                PointUse = dTxs.Where(t => t.DealPointType == "POINTUSE").Sum(t => Math.Abs(t.PointChTotal ?? 0)),
                QtyService = dTxs.Count,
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
