using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

[ApiController]
[Route("api/bi")]
[Produces("application/json")]
[Authorize]
public class BiAnalyticsController(AppDbContext db, ILoyaltyBiService biSvc) : ControllerBase
{
    [HttpGet("liability-redemption")]
    public async Task<IActionResult> LiabilityRedemption(
        [FromQuery] string? periodMonth,
        [FromQuery] string? dlcpCode,
        CancellationToken ct)
    {
        var report = await biSvc.GetLiabilityAndRedemptionAsync(periodMonth, dlcpCode, ct);
        return Ok(report);
    }

    [HttpPost("period-clearing/run")]
    public async Task<IActionResult> RunPeriodClearing([FromBody] RunPeriodClearingReq? req, CancellationToken ct)
    {
        var pm = string.IsNullOrWhiteSpace(req?.PeriodMonth) ? DateTime.UtcNow.ToString("yyyy-MM") : req.PeriodMonth.Trim();
        var pmKey = pm.Length == 7 ? pm + "-01" : pm;
        var report = await biSvc.GetLiabilityAndRedemptionAsync(pm, null, ct);
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        var upserted = 0;
        foreach (var dl in report.ByDealer)
        {
            var existing = await db.RptPeriodSummaries.FirstOrDefaultAsync(
                x => x.DLCPCode == dl.DLCPCode && x.PeriodMonth == pmKey, ct);
            if (existing == null)
            {
                existing = new RptPeriodSummaryEntity
                {
                    DLCPCode = dl.DLCPCode,
                    PeriodMonth = pmKey,
                    NetworkID = "3253935000",
                    OrgID = "3253935000",
                    ACol = dl.AColEarnedVnd,
                    BCol = dl.BColRedeemedVnd,
                    CCol = dl.CColExceptionPayableVnd,
                    DCol = dl.DColExceptionReceivableVnd,
                    ECol = dl.EColHtvSubsidyVnd,
                    FCol = dl.FColPayableVnd,
                    GCol = dl.GColReceivableVnd,
                    PCol = dl.AColEarnedVnd,
                    QCol = dl.BColRedeemedVnd,
                    LogLUDTimeUTC = now,
                    LogLUBy = "BI_CLEARING_ENGINE"
                };
                db.RptPeriodSummaries.Add(existing);
            }
            else
            {
                existing.ACol = dl.AColEarnedVnd;
                existing.BCol = dl.BColRedeemedVnd;
                existing.CCol = dl.CColExceptionPayableVnd;
                existing.DCol = dl.DColExceptionReceivableVnd;
                existing.ECol = dl.EColHtvSubsidyVnd;
                existing.FCol = dl.FColPayableVnd;
                existing.GCol = dl.GColReceivableVnd;
                existing.PCol = dl.AColEarnedVnd;
                existing.QCol = dl.BColRedeemedVnd;
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = "BI_CLEARING_ENGINE";
            }
            upserted++;
        }

        await db.SaveChangesAsync(ct);
        return Ok(new { Success = true, PeriodMonth = pmKey, DealersProcessed = upserted, Report = report });
    }
}

public sealed record RunPeriodClearingReq(string? PeriodMonth);
