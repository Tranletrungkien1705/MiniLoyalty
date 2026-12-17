using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Services;

public sealed record BiTierLiabilityRow(
    string CardType,
    string CardTypeName,
    int MemberCount,
    double ActivePoints,
    double LiabilityVnd);

public sealed record BiDealerClearingRow(
    string DLCPCode,
    string DLCPName,
    int RoCount,
    double AColEarnedVnd,
    double BColRedeemedVnd,
    double CColExceptionPayableVnd,
    double DColExceptionReceivableVnd,
    double EColHtvSubsidyVnd,
    double NetClearingVnd,
    double FColPayableVnd,
    double GColReceivableVnd,
    double OutstandingPoints,
    double LiabilityVnd);

public sealed record BiMonthlyTrendRow(
    string Month,
    double EarnedPoints,
    double RedeemedPoints,
    double ExpiredPoints);

public sealed record BiLiabilityReportDto(
    bool Success,
    string PeriodMonth,
    double UnitPointValueVnd,
    int TotalMembers,
    double TotalActivePoints,
    double TotalPointDebt,
    double GrossPointLiabilityVnd,
    double TotalEarnedPoints,
    double TotalRedeemedPoints,
    double TotalExpiredOrCancelledPoints,
    double BreakageRatePct,
    double RedemptionRatePct,
    double NetAccountingReserveVnd,
    IReadOnlyList<BiTierLiabilityRow> ByTier,
    IReadOnlyList<BiDealerClearingRow> ByDealer,
    IReadOnlyList<BiMonthlyTrendRow> MonthlyTrend);

public interface ILoyaltyBiService
{
    Task<BiLiabilityReportDto> GetLiabilityAndRedemptionAsync(string? periodMonth = null, string? dlcpCode = null, CancellationToken ct = default);
}

public sealed class LoyaltyBiService(AppDbContext db) : ILoyaltyBiService
{
    public async Task<BiLiabilityReportDto> GetLiabilityAndRedemptionAsync(
        string? periodMonth = null,
        string? dlcpCode = null,
        CancellationToken ct = default)
    {
        var pm = string.IsNullOrWhiteSpace(periodMonth) ? DateTime.UtcNow.ToString("yyyy-MM") : periodMonth.Trim();
        const double unitValue = 1000.0; // 1 điểm = 1.000 VNĐ

        var membersQuery = db.CrdMembers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            membersQuery = membersQuery.Where(m => m.DLCodeRegis == dl);
        }
        var members = await membersQuery.AsNoTracking().ToListAsync(ct);

        var totalMembers = members.Count;
        var totalActivePoints = Math.Round(members.Sum(m => Math.Max(0, m.PointAvail ?? 0)), 2);
        var totalPointDebt = Math.Round(members.Sum(m => Math.Max(0, m.PointDebtBalance ?? 0)), 2);
        var grossLiability = Math.Round(totalActivePoints * unitValue, 0);

        var txsQuery = db.CrdCardTransactions.AsNoTracking().Where(t => t.IsReversed != "1");
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim();
            txsQuery = txsQuery.Where(t => t.DLCode == dl);
        }
        var txs = await txsQuery
            .Select(t => new { t.DLCode, t.DealPointType, t.PointChTotal, t.AmountChTotal, t.AmountChTotalDiffer, t.CreateDTimeUTC })
            .ToListAsync(ct);

        var earnedPts = txs.Where(t => (t.PointChTotal ?? 0) > 0).Sum(t => t.PointChTotal ?? 0);
        var redeemedPts = txs.Where(t => string.Equals(t.DealPointType, LoyaltyConst.DealPointType.PointUse, StringComparison.OrdinalIgnoreCase))
            .Sum(t => (t.PointChTotal ?? 0) < 0 ? Math.Abs(t.PointChTotal ?? 0) : Math.Abs(t.AmountChTotal ?? 0) / unitValue);
        var expiredPts = txs.Where(t => string.Equals(t.DealPointType, LoyaltyConst.DealPointType.PointExpiry, StringComparison.OrdinalIgnoreCase)
                                     || string.Equals(t.DealPointType, "POINTCANCEL", StringComparison.OrdinalIgnoreCase))
            .Sum(t => Math.Abs(t.PointChTotal ?? 0));

        var breakagePct = earnedPts > 0 ? Math.Round(Math.Min(100, expiredPts / earnedPts * 100.0), 2) : 0.0;
        var redemptionPct = earnedPts > 0 ? Math.Round(Math.Min(100, redeemedPts / earnedPts * 100.0), 2) : 0.0;
        var netReserve = Math.Round(grossLiability * (1.0 - breakagePct / 100.0), 0);

        var cardTypes = await db.MstCardTypes.AsNoTracking().OrderBy(c => c.Value).ToListAsync(ct);
        var byTier = cardTypes.Select(ctItem =>
        {
            var grp = members.Where(m => string.Equals(m.CardTypeUse, ctItem.CardType, StringComparison.OrdinalIgnoreCase)).ToList();
            var pts = Math.Round(grp.Sum(x => Math.Max(0, x.PointAvail ?? 0)), 2);
            return new BiTierLiabilityRow(ctItem.CardType, ctItem.CardTypeName, grp.Count, pts, Math.Round(pts * unitValue, 0));
        }).ToList();

        var dealers = await db.MstDealerCps.AsNoTracking().OrderBy(d => d.DLCPCode).ToListAsync(ct);
        var ros = await db.CrdDealSerRos.AsNoTracking()
            .Where(r => r.ApprovalStatus != "VOIDED" && r.DealSerROStatus != "VOIDED")
            .Select(r => new { r.DLCode, r.MemberNo })
            .ToListAsync(ct);

        var excRows = await db.RptPeriodSummaryTransactionExceptionallys.AsNoTracking().ToListAsync(ct);

        var byDealer = new List<BiDealerClearingRow>();
        foreach (var dl in dealers)
        {
            if (!string.IsNullOrWhiteSpace(dlcpCode) && !string.Equals(dl.DLCPCode, dlcpCode.Trim(), StringComparison.OrdinalIgnoreCase))
                continue;

            var dTxs = txs.Where(t => string.Equals(t.DLCode, dl.DLCPCode, StringComparison.OrdinalIgnoreCase)).ToList();
            var aCol = Math.Round(dTxs.Where(t => (t.PointChTotal ?? 0) > 0).Sum(t => (t.PointChTotal ?? 0) * unitValue), 0);
            var bCol = Math.Round(dTxs.Where(t => string.Equals(t.DealPointType, LoyaltyConst.DealPointType.PointUse, StringComparison.OrdinalIgnoreCase))
                .Sum(t => (t.AmountChTotal ?? 0) < 0 ? Math.Abs(t.AmountChTotal ?? 0) : Math.Abs(t.PointChTotal ?? 0) * unitValue), 0);

            var cCol = Math.Round(excRows.Where(e => e.DLCodeExceptionally == dl.DLCPCode && e.DLCode != dl.DLCPCode)
                .Sum(e => Math.Abs(e.AmountChTotalDiffer ?? 0)), 0);
            var dCol = Math.Round(excRows.Where(e => e.DLCode == dl.DLCPCode && e.DLCodeExceptionally != dl.DLCPCode)
                .Sum(e => Math.Abs(e.AmountChTotalDiffer ?? 0)), 0);
            var eCol = Math.Round(dTxs.Sum(t => Math.Max(0, t.AmountChTotalDiffer ?? 0)), 0);

            var net = aCol - bCol + cCol - dCol + eCol;
            var fCol = Math.Max(0, net);
            var gCol = Math.Min(0, net);

            var dlMembers = members.Where(m => string.Equals(m.DLCodeRegis, dl.DLCPCode, StringComparison.OrdinalIgnoreCase)).ToList();
            var dlPts = Math.Round(dlMembers.Sum(m => Math.Max(0, m.PointAvail ?? 0)), 2);
            var roCount = ros.Count(r => string.Equals(r.DLCode, dl.DLCPCode, StringComparison.OrdinalIgnoreCase));

            byDealer.Add(new BiDealerClearingRow(
                dl.DLCPCode,
                dl.DLCPName,
                roCount,
                aCol, bCol, cCol, dCol, eCol,
                net, fCol, gCol,
                dlPts,
                Math.Round(dlPts * unitValue, 0)));
        }

        var monthlyTrend = txs
            .Where(t => !string.IsNullOrWhiteSpace(t.CreateDTimeUTC) && t.CreateDTimeUTC.Length >= 7)
            .GroupBy(t => t.CreateDTimeUTC[..7])
            .OrderBy(g => g.Key)
            .TakeLast(12)
            .Select(g => new BiMonthlyTrendRow(
                g.Key,
                Math.Round(g.Where(t => (t.PointChTotal ?? 0) > 0).Sum(t => t.PointChTotal ?? 0), 0),
                Math.Round(g.Where(t => string.Equals(t.DealPointType, LoyaltyConst.DealPointType.PointUse, StringComparison.OrdinalIgnoreCase))
                    .Sum(t => (t.PointChTotal ?? 0) < 0 ? Math.Abs(t.PointChTotal ?? 0) : Math.Abs(t.AmountChTotal ?? 0) / unitValue), 0),
                Math.Round(g.Where(t => string.Equals(t.DealPointType, LoyaltyConst.DealPointType.PointExpiry, StringComparison.OrdinalIgnoreCase))
                    .Sum(t => Math.Abs(t.PointChTotal ?? 0)), 0)))
            .ToList();

        return new BiLiabilityReportDto(
            true,
            pm,
            unitValue,
            totalMembers,
            totalActivePoints,
            totalPointDebt,
            grossLiability,
            Math.Round(earnedPts, 2),
            Math.Round(redeemedPts, 2),
            Math.Round(expiredPts, 2),
            breakagePct,
            redemptionPct,
            netReserve,
            byTier,
            byDealer,
            monthlyTrend);
    }
}
