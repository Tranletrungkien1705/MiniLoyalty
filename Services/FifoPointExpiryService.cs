using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Services;

public sealed record FifoBatchDto(
    long AutoId,
    string RefNo,
    string MemberNo,
    string MemberName,
    string CardNo,
    string DealPointType,
    string DLCode,
    double PointInit,
    double PointAllocated,
    double PointExpired,
    double PointRemain,
    string? PointExpiryDTime,
    int? DaysToExpiry,
    string AgingBucket,
    string CreateDTimeUTC);

public sealed record FifoRunResultDto(
    bool Success,
    string CutoffDate,
    int AllocatedPairs,
    double TotalAllocatedPoints,
    int ExpiredBatchCount,
    double TotalExpiredPoints,
    IReadOnlyList<string> CreatedExpiryRefNos);

public sealed record TierEvalItemDto(
    string CardNo,
    string MemberNo,
    string MemberName,
    string CurrentUseTier,
    string CurrentInitTier,
    string EligibleTier,
    string ActionType,
    double CardPointRank,
    double MemberPointRank,
    double CardVisits,
    double MemberVisits,
    bool IsOutOfSync,
    string? EffDateEnd);

public sealed record TierSyncResultDto(
    bool Success,
    int SyncedCards,
    int UpgradedCount,
    IReadOnlyList<TierEvalItemDto> Items);

public interface IFifoPointExpiryService
{
    Task<(List<FifoBatchDto> Batches, double TotalRemain, double Expiring30d, double ExpiredPending)> GetFifoStatusAsync(string? memberNo = null, CancellationToken ct = default);
    Task<FifoRunResultDto> RunFifoExpiryAsync(string? cutoffDate = null, string? memberNo = null, string? actor = null, CancellationToken ct = default);
    Task<(bool Ok, string? Error, long? ReversalAutoId, double MemberPointAvail, double MemberDebt)> ReverseTransactionAsync(long autoId, string reason, string actor, CancellationToken ct = default);
    Task<TierSyncResultDto> EvaluateAndSyncTiersAsync(bool applyUpgrades, string? memberNo = null, string? actor = null, CancellationToken ct = default);
}

public sealed class FifoPointExpiryService(AppDbContext db) : IFifoPointExpiryService
{
    private static readonly HashSet<string> IncreaseTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        LoyaltyConst.DealPointType.Consumption,
        LoyaltyConst.DealPointType.Sales,
        LoyaltyConst.DealPointType.PointIncrease,
        LoyaltyConst.DealPointType.BirthDay,
        LoyaltyConst.DealPointType.Introduction,
        LoyaltyConst.DealPointType.Loyalty,
        LoyaltyConst.DealPointType.KMBH,
        LoyaltyConst.DealPointType.PrProgram
    };

    // Mốc thời gian nghiệp vụ theo giờ Việt Nam (UTC+7)
    private static DateTime VnNow() => DateTime.UtcNow.AddHours(7);
    private static string NowUtc() => VnNow().ToString("yyyy-MM-dd HH:mm:ss");
    private static string TodayStr() => VnNow().ToString("yyyy-MM-dd");

    public async Task<(List<FifoBatchDto> Batches, double TotalRemain, double Expiring30d, double ExpiredPending)> GetFifoStatusAsync(
        string? memberNo = null,
        CancellationToken ct = default)
    {
        var txQuery = db.CrdCardTransactions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(memberNo))
        {
            var mn = memberNo.Trim();
            txQuery = txQuery.Where(t => t.MemberNo == mn);
        }

        var txs = await txQuery
            .Where(t => (t.PointChTotal ?? 0) > 0 && IncreaseTypes.Contains(t.DealPointType) && t.IsReversed != "1")
            .OrderBy(t => t.PointExpiryDTime ?? "9999-12-31")
            .ThenBy(t => t.CreateDTimeUTC)
            .ThenBy(t => t.AutoId)
            .Take(500)
            .AsNoTracking().ToListAsync(ct);

        var icKeys = txs.Select(t => t.AutoId.ToString(CultureInfo.InvariantCulture)).ToList();
        var allocs = await db.RptPeCrdTransationDeCreaseInsts.AsNoTracking()
            .Where(a => icKeys.Contains(a.RefNoIC))
            .ToListAsync(ct);
        var hists = await db.RptPeCrdTransationInCreaseHists.AsNoTracking()
            .Where(h => icKeys.Contains(h.RefNo))
            .ToListAsync(ct);

        var memberNos = txs.Select(t => t.MemberNo).Distinct().ToList();
        var memberNames = await db.CrdMembers.AsNoTracking()
            .Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, m => m.MemberName, ct);

        var allocMap = allocs.GroupBy(a => a.RefNoIC).ToDictionary(g => g.Key, g => g.Sum(x => x.PointDeCrease ?? 0));
        var histMap = hists.GroupBy(h => h.RefNo).ToDictionary(g => g.Key, g => g.Sum(x => x.PointExpiry ?? 0));

        var today = VnNow().Date;
        var batches = new List<FifoBatchDto>();
        double totalRemain = 0, expiring30d = 0, expiredPending = 0;

        foreach (var t in txs)
        {
            var key = t.AutoId.ToString(CultureInfo.InvariantCulture);
            var init = t.PointChTotal ?? 0;
            var used = allocMap.GetValueOrDefault(key, 0);
            var exp = histMap.GetValueOrDefault(key, 0);
            var remain = Math.Max(0, Math.Round(init - used - exp, 2));

            int? days = null;
            var bucket = "NO_EXPIRY";
            if (!string.IsNullOrWhiteSpace(t.PointExpiryDTime) && DateTime.TryParse(t.PointExpiryDTime[..Math.Min(10, t.PointExpiryDTime.Length)], out var expDt))
            {
                days = (int)(expDt.Date - today).TotalDays;
                bucket = days <= 0 ? "EXPIRED" : days <= 30 ? "0-30d" : days <= 90 ? "31-90d" : days <= 180 ? "91-180d" : ">180d";
            }

            if (remain > 0)
            {
                totalRemain += remain;
                if (days is <= 0) expiredPending += remain;
                else if (days is <= 30) expiring30d += remain;
            }

            batches.Add(new FifoBatchDto(
                t.AutoId,
                t.RefNo,
                t.MemberNo,
                memberNames.GetValueOrDefault(t.MemberNo, t.MemberNo),
                t.CardNo,
                t.DealPointType,
                t.DLCode,
                init,
                used,
                exp,
                remain,
                t.PointExpiryDTime,
                days,
                bucket,
                t.CreateDTimeUTC));
        }

        return (batches, Math.Round(totalRemain, 2), Math.Round(expiring30d, 2), Math.Round(expiredPending, 2));
    }

    public async Task<FifoRunResultDto> RunFifoExpiryAsync(
        string? cutoffDate = null,
        string? memberNo = null,
        string? actor = null,
        CancellationToken ct = default)
    {
        var cutoff = string.IsNullOrWhiteSpace(cutoffDate) ? TodayStr() : cutoffDate.Trim();
        var user = string.IsNullOrWhiteSpace(actor) ? "SYSTEM_FIFO" : actor.Trim();
        var now = NowUtc();
        var periodMonth = new DateTime(VnNow().Year, VnNow().Month, 1).ToString("yyyy-MM-dd");
        var batchRunNo = $"FIFO.{VnNow():yyyyMMdd.HHmmss}";

        var allTxQuery = db.CrdCardTransactions.AsQueryable();
        if (!string.IsNullOrWhiteSpace(memberNo))
        {
            var mn = memberNo.Trim();
            allTxQuery = allTxQuery.Where(t => t.MemberNo == mn);
        }
        var allTx = await allTxQuery.AsNoTracking().ToListAsync(ct);

        var existingAllocs = await db.RptPeCrdTransationDeCreaseInsts.AsNoTracking().ToListAsync(ct);
        var existingHists = await db.RptPeCrdTransationInCreaseHists.AsNoTracking().ToListAsync(ct);

        var usedByIc = existingAllocs.GroupBy(a => a.RefNoIC).ToDictionary(g => g.Key, g => g.Sum(x => x.PointDeCrease ?? 0));
        var allocByDc = existingAllocs.GroupBy(a => a.RefNoDC).ToDictionary(g => g.Key, g => g.Sum(x => x.PointDeCrease ?? 0));
        var histByIc = existingHists.GroupBy(h => h.RefNo).ToDictionary(g => g.Key, g => g.Sum(x => x.PointExpiry ?? 0));

        var incByMember = allTx
            .Where(t => (t.PointChTotal ?? 0) > 0 && IncreaseTypes.Contains(t.DealPointType) && t.IsReversed != "1")
            .OrderBy(t => string.IsNullOrWhiteSpace(t.PointExpiryDTime) ? "9999-12-31" : t.PointExpiryDTime)
            .ThenBy(t => t.CreateDTimeUTC)
            .ThenBy(t => t.AutoId)
            .GroupBy(t => t.MemberNo)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var decList = allTx
            .Where(t => t.DealPointType != LoyaltyConst.DealPointType.PointExpiry
                        && t.DealPointType != "POINTCANCEL"
                        && t.IsReversed != "1"
                        && ((t.PointChTotal ?? 0) < 0 || (t.DealPointType == LoyaltyConst.DealPointType.PointUse && (t.AmountChTotal ?? 0) < 0)))
            .OrderBy(t => t.CreateDTimeUTC)
            .ThenBy(t => t.AutoId)
            .ToList();

        var allocatedPairs = 0;
        double totalAllocated = 0;

        // 1. FIFO allocation for unallocated decrease transactions
        foreach (var dc in decList)
        {
            var dcKey = dc.AutoId.ToString(CultureInfo.InvariantCulture);
            var decTotal = (dc.PointChTotal ?? 0) < 0
                ? Math.Abs(dc.PointChTotal ?? 0)
                : Math.Round(Math.Abs(dc.AmountChTotal ?? 0) / 1000.0, 2);
            var alreadyDc = allocByDc.GetValueOrDefault(dcKey, 0);
            var need = Math.Round(decTotal - alreadyDc, 2);
            if (need <= 0) continue;

            if (!incByMember.TryGetValue(dc.MemberNo, out var incBatches)) continue;
            foreach (var ic in incBatches)
            {
                if (need <= 0) break;
                var icKey = ic.AutoId.ToString(CultureInfo.InvariantCulture);
                var icRemain = Math.Round((ic.PointChTotal ?? 0) - usedByIc.GetValueOrDefault(icKey, 0) - histByIc.GetValueOrDefault(icKey, 0), 2);
                if (icRemain <= 0) continue;

                var take = Math.Min(need, icRemain);
                db.RptPeCrdTransationDeCreaseInsts.Add(new RptPeCrdTransationDeCreaseInstEntity
                {
                    RptPEPDCInstNo = batchRunNo,
                    MemberNo = dc.MemberNo,
                    CardNo = dc.CardNo,
                    RefNoIC = icKey,
                    RefNoDC = dcKey,
                    NetworkID = dc.NetworkID,
                    PointDeCrease = take,
                    PeriodMonth = periodMonth,
                    CreateDTimeUTC = now,
                    LogLUDTimeUTC = now,
                    LogLUBy = user
                });

                usedByIc[icKey] = usedByIc.GetValueOrDefault(icKey, 0) + take;
                allocByDc[dcKey] = allocByDc.GetValueOrDefault(dcKey, 0) + take;
                need = Math.Round(need - take, 2);
                allocatedPairs++;
                totalAllocated += take;
            }
        }

        // 2. Expire batches with PointExpiryDTime <= cutoff
        var expiredCount = 0;
        double totalExpired = 0;
        var createdRefs = new List<string>();
        var memberDeductions = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        foreach (var (mNo, batches) in incByMember)
        {
            foreach (var ic in batches)
            {
                if (string.IsNullOrWhiteSpace(ic.PointExpiryDTime)) continue;
                var expDate = ic.PointExpiryDTime.Length >= 10 ? ic.PointExpiryDTime[..10] : ic.PointExpiryDTime;
                if (string.Compare(expDate, cutoff, StringComparison.Ordinal) > 0) continue;

                var icKey = ic.AutoId.ToString(CultureInfo.InvariantCulture);
                var used = usedByIc.GetValueOrDefault(icKey, 0);
                var alreadyExp = histByIc.GetValueOrDefault(icKey, 0);
                var remain = Math.Round((ic.PointChTotal ?? 0) - used - alreadyExp, 2);
                if (remain <= 0) continue;

                db.RptPeCrdTransationInCreaseHists.Add(new RptPeCrdTransationInCreaseHistEntity
                {
                    RptPEPDCInstNo = batchRunNo,
                    MemberNo = ic.MemberNo,
                    CardNo = ic.CardNo,
                    RefNo = icKey,
                    NetworkID = ic.NetworkID,
                    RefType = ic.RefType ?? "CRD_CARDTRANSACTION",
                    DealPointType = ic.DealPointType,
                    DLCode = ic.DLCode,
                    PointInit = ic.PointChTotal,
                    PointUsed = used,
                    PointExpiry = remain,
                    PointExpiryDTime = ic.PointExpiryDTime,
                    CreateDTimeUTC = now,
                    LogLUDTimeUTC = now,
                    LogLUBy = user
                });

                var expRef = $"EXP-{ic.AutoId}-{VnNow():yyyyMMddHHmmss}";
                createdRefs.Add(expRef);
                db.CrdCardTransactions.Add(new CrdCardTransactionEntity
                {
                    RefNo = expRef,
                    ProjectCode = "LOYALTY",
                    NetworkID = ic.NetworkID,
                    OrgID = ic.OrgID,
                    DLCode = ic.DLCode,
                    MemberNo = ic.MemberNo,
                    CardNo = ic.CardNo,
                    CardSourceCode = ic.CardSourceCode,
                    CardTypeUse = ic.CardTypeUse,
                    CardTypeInit = ic.CardTypeInit,
                    DealPointType = LoyaltyConst.DealPointType.PointExpiry,
                    EffDateStart = ic.EffDateStart,
                    EffDateEnd = ic.EffDateEnd,
                    PointChTotal = -remain,
                    AmountChTotal = -Math.Round(remain * 1000.0, 2),
                    FlagViewUI = "1",
                    FlagPoint = "1",
                    FlagAmount = "1",
                    FunctionName = "FifoPointExpiryService",
                    FunctionActionType = "POINTEXPIRY",
                    FunctionRemark = $"Hết hạn FIFO lô #{ic.AutoId} ({ic.RefNo}, hạn {expDate})",
                    RefType = "FIFO_EXPIRY",
                    RefCode00 = icKey,
                    MakerUserCode = user,
                    CheckerUserCode = user,
                    CreateDTimeUTC = now,
                    CreateBy = user,
                    LUDTimeUTC = now,
                    LUBy = user,
                    LogLUDTimeUTC = now,
                    LogLUBy = user
                });

                histByIc[icKey] = alreadyExp + remain;
                memberDeductions[mNo] = memberDeductions.GetValueOrDefault(mNo, 0) + remain;
                expiredCount++;
                totalExpired += remain;
            }
        }

        if (memberDeductions.Count > 0)
        {
            var mNos = memberDeductions.Keys.ToList();
            var members = await db.CrdMembers.Where(m => mNos.Contains(m.MemberNo)).ToListAsync(ct);
            var cards = await db.CrdCards.Where(c => mNos.Contains(c.MemberNo) && c.CardStatus == LoyaltyConst.CardStatus.Approve).ToListAsync(ct);

            foreach (var (mNo, ded) in memberDeductions)
            {
                var mem = members.FirstOrDefault(m => m.MemberNo == mNo);
                if (mem != null)
                {
                    mem.PointAvail = Math.Max(0, Math.Round((mem.PointAvail ?? 0) - ded, 2));
                    mem.PointEnd = mem.PointAvail;
                    mem.AmountAvail = Math.Max(0, Math.Round((mem.AmountAvail ?? 0) - ded * 1000.0, 2));
                    mem.AmountEnd = mem.AmountAvail;
                    mem.LUDTimeUTC = now;
                    mem.LUBy = user;
                }
                foreach (var card in cards.Where(c => c.MemberNo == mNo))
                {
                    card.PointAvail = Math.Max(0, Math.Round((card.PointAvail ?? 0) - ded, 2));
                    card.AmountAvail = Math.Max(0, Math.Round((card.AmountAvail ?? 0) - ded * 1000.0, 2));
                    card.LUDTimeUTC = now;
                    card.LUBy = user;
                }
            }
        }

        await db.SaveChangesAsync(ct);
        return new FifoRunResultDto(true, cutoff, allocatedPairs, Math.Round(totalAllocated, 2), expiredCount, Math.Round(totalExpired, 2), createdRefs);
    }

    public async Task<(bool Ok, string? Error, long? ReversalAutoId, double MemberPointAvail, double MemberDebt)> ReverseTransactionAsync(
        long autoId,
        string reason,
        string actor,
        CancellationToken ct = default)
    {
        var orig = await db.CrdCardTransactions.FirstOrDefaultAsync(t => t.AutoId == autoId, ct);
        if (orig == null) return (false, $"Không tìm thấy giao dịch #{autoId}.", null, 0, 0);
        if (orig.IsReversed == "1") return (false, $"Giao dịch #{autoId} đã được đảo trước đó.", null, 0, 0);
        if (orig.ReversalOfAutoId.HasValue) return (false, "Không thể đảo một bút toán đảo.", null, 0, 0);

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == orig.MemberNo, ct);
        if (member == null) return (false, $"Không tìm thấy hội viên {orig.MemberNo}.", null, 0, 0);
        await using var txn = await db.Database.BeginTransactionAsync(ct);
        if (await db.CrdCardTransactions.Where(t => t.AutoId == autoId && t.IsReversed != "1").ExecuteUpdateAsync(s => s.SetProperty(t => t.IsReversed, "1"), ct) == 0)
            return (false, $"Giao dịch #{autoId} đã được đảo trước đó.", null, 0, 0);

        var card = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == orig.CardNo, ct);

        var now = NowUtc();
        var user = string.IsNullOrWhiteSpace(actor) ? "admin@htv.vn" : actor.Trim();
        var ptDelta = -(orig.PointChTotal ?? 0);
        var amtDelta = -(orig.AmountChTotal ?? 0);
        var rankDelta = -(orig.PointChRankTotal ?? 0);

        var rev = new CrdCardTransactionEntity
        {
            RefNo = $"REV-{orig.RefNo}-{orig.AutoId}",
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
            PointChTotal = ptDelta,
            AmountChTotal = amtDelta,
            PointChRankTotal = rankDelta,
            FlagViewUI = "1",
            FlagPoint = orig.FlagPoint,
            FlagAmount = orig.FlagAmount,
            FunctionName = "LedgerReversal",
            FunctionActionType = "REVERSAL",
            FunctionRemark = $"Đảo bút toán #{orig.AutoId} ({orig.RefNo}): {reason}",
            RefType = "REVERSAL",
            RefCode00 = orig.AutoId.ToString(CultureInfo.InvariantCulture),
            ReversalOfAutoId = orig.AutoId,
            IsReversed = "0",
            MakerUserCode = user,
            CheckerUserCode = user,
            CreateDTimeUTC = now,
            CreateBy = user,
            LUDTimeUTC = now,
            LUBy = user,
            LogLUDTimeUTC = now,
            LogLUBy = user
        };

        orig.IsReversed = "1";
        orig.LUDTimeUTC = now;
        orig.LUBy = user;

        var rawAvail = (member.PointAvail ?? 0) + ptDelta;
        if (rawAvail < 0)
        {
            member.PointDebtBalance = Math.Round((member.PointDebtBalance ?? 0) + Math.Abs(rawAvail), 2);
            member.IsFrozen = "1";
            member.PointAvail = 0;
        }
        else
        {
            member.PointAvail = Math.Round(rawAvail, 2);
        }
        member.PointEnd = member.PointAvail;
        member.PointCardRank = Math.Max(0, Math.Round((member.PointCardRank ?? 0) + rankDelta, 2));
        member.AmountAvail = Math.Max(0, Math.Round((member.AmountAvail ?? 0) + amtDelta, 2));
        member.AmountEnd = member.AmountAvail;
        member.LUDTimeUTC = now;
        member.LUBy = user;

        if (card != null)
        {
            card.PointAvail = member.PointAvail;
            card.PointCardRank = member.PointCardRank;
            card.AmountAvail = member.AmountAvail;
            card.LUDTimeUTC = now;
            card.LUBy = user;
        }

        db.CrdCardTransactions.Add(rev);
        await db.SaveChangesAsync(ct);
        await txn.CommitAsync(ct);
        return (true, null, rev.AutoId, member.PointAvail ?? 0, member.PointDebtBalance ?? 0);
    }

    public async Task<TierSyncResultDto> EvaluateAndSyncTiersAsync(
        bool applyUpgrades,
        string? memberNo = null,
        string? actor = null,
        CancellationToken ct = default)
    {
        var user = string.IsNullOrWhiteSpace(actor) ? "admin@htv.vn" : actor.Trim();
        var now = NowUtc();
        var today = TodayStr();

        var policies = await db.MstRankPolicies.AsNoTracking()
            .Where(p => p.FlagActive == "1")
            .OrderBy(p => p.Value)
            .ToListAsync(ct);

        var cardQuery = db.CrdCards.Where(c => c.CardStatus == LoyaltyConst.CardStatus.Approve);
        if (!string.IsNullOrWhiteSpace(memberNo))
        {
            var mn = memberNo.Trim();
            cardQuery = cardQuery.Where(c => c.MemberNo == mn);
        }
        var cards = await cardQuery.OrderBy(c => c.CardNo).ToListAsync(ct);
        var mNos = cards.Select(c => c.MemberNo).Distinct().ToList();
        var members = await db.CrdMembers.Where(m => mNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase, ct);

        var existingRanks = await db.CrdCardRanks.AsNoTracking().Select(r => r.CardRankNo).ToListAsync(ct);
        long maxRankSeq = 0;
        foreach (var rno in existingRanks)
        {
            if (rno.StartsWith("CR", StringComparison.OrdinalIgnoreCase) && long.TryParse(rno[2..], out var n) && n > maxRankSeq)
                maxRankSeq = n;
        }

        var items = new List<TierEvalItemDto>();
        var syncedCards = 0;
        var upgradedCount = 0;

        foreach (var card in cards)
        {
            if (!members.TryGetValue(card.MemberNo, out var member)) continue;

            var cardRankPts = card.PointCardRank ?? 0;
            var memRankPts = member.PointCardRank ?? 0;
            var cardVisits = card.QtyVisitAvail ?? 0;
            var memVisits = member.QtyVisitAvail ?? 0;

            var unifiedRankPts = Math.Max(cardRankPts, memRankPts);
            var unifiedVisits = Math.Max(cardVisits, memVisits);
            var outOfSync = Math.Abs(cardRankPts - memRankPts) > 0.01
                            || Math.Abs(cardVisits - memVisits) > 0.01
                            || !string.Equals(card.CardTypeUse, member.CardTypeUse, StringComparison.OrdinalIgnoreCase)
                            || !string.Equals(card.CardTypeInit, member.CardTypeInit, StringComparison.OrdinalIgnoreCase);

            // Sync Crd_Card <-> Crd_Member consistently
            if (outOfSync)
            {
                card.PointCardRank = unifiedRankPts;
                card.QtyVisitAvail = unifiedVisits;
                card.PointAvail = Math.Max(card.PointAvail ?? 0, member.PointAvail ?? 0);
                member.PointCardRank = unifiedRankPts;
                member.QtyVisitAvail = unifiedVisits;
                member.PointAvail = card.PointAvail;
                member.PointEnd = card.PointAvail;
                member.CardTypeUse = card.CardTypeUse;
                member.CardTypeInit = card.CardTypeInit;
                syncedCards++;
            }

            // Evaluate tier upgrade eligibility from Mst_RankPolicy
            var curOrder = LoyaltyConst.CardType.RankOrder.GetValueOrDefault(card.CardTypeUse, 1);
            var eligibleTier = card.CardTypeUse;
            foreach (var p in policies.Where(p => !string.Equals(p.CardType, LoyaltyConst.CardType.N, StringComparison.OrdinalIgnoreCase)))
            {
                var pOrder = LoyaltyConst.CardType.RankOrder.GetValueOrDefault(p.CardType, 1);
                if (pOrder <= curOrder) continue;
                // Check if member meets current tier's PointUpBegin threshold to advance to next tier
                var prevPolicy = policies.FirstOrDefault(x => string.Equals(x.CardType, eligibleTier, StringComparison.OrdinalIgnoreCase));
                if (prevPolicy != null && unifiedRankPts >= prevPolicy.PointUpBegin && unifiedVisits >= prevPolicy.QtyVisitUpBegin)
                {
                    eligibleTier = p.CardType;
                    curOrder = pOrder;
                }
            }

            var canUpgrade = !string.Equals(eligibleTier, card.CardTypeUse, StringComparison.OrdinalIgnoreCase);
            var actionType = canUpgrade ? "UP" : "KEEP";

            if (applyUpgrades && canUpgrade)
            {
                maxRankSeq++;
                var newRankNo = $"CR{maxRankSeq:D8}";
                var cardCount = await db.CrdCards.AsNoTracking().CountAsync(c => c.MemberNo == member.MemberNo, ct) + 1;
                var newCardNo = $"{member.MemberNo}-{cardCount:D2}";
                while (await db.CrdCards.AnyAsync(c => c.CardNo == newCardNo, ct))
                {
                    cardCount++;
                    newCardNo = $"{member.MemberNo}-{cardCount:D2}";
                }
                var newEffEnd = LoyaltyConst.StdDateEndMonthOfNextYear(VnNow());

                db.CrdCardBefores.Add(new CrdCardBeforeEntity
                {
                    CardRankNo = newRankNo, CardNo = card.CardNo, NetworkID = card.NetworkID, CardNoPrev = card.CardNoPrev,
                    MemberNo = card.MemberNo, CardSourceCode = card.CardSourceCode, RankPolicyCode = card.RankPolicyCode,
                    DLCodeExceptionally = card.DLCodeExceptionally, EffDateStart = card.EffDateStart, EffDateEnd = card.EffDateEnd,
                    PointAvail = card.PointAvail, QtyVisitAvail = card.QtyVisitAvail, PointCardRank = card.PointCardRank,
                    CardTypeUse = card.CardTypeUse, CardTypeInit = card.CardTypeInit,
                    CardTypeUseExpect = eligibleTier, CardTypeInitExpect = eligibleTier,
                    CardStatus = card.CardStatus,
                    CreateDTimeUTC = now, CreateBy = user, LUDTimeUTC = now, LUBy = user, LogLUDTimeUTC = now, LogLUBy = user
                });

                card.CardStatus = LoyaltyConst.CardStatus.Cancel;
                card.CancelDTimeUTC = now;
                card.CancelBy = user;
                card.LUDTimeUTC = now;
                card.LUBy = user;

                var newCard = new CrdCardEntity
                {
                    CardNo = newCardNo,
                    CardNoPrev = card.CardNo,
                    NetworkID = card.NetworkID,
                    OrgID = card.OrgID ?? member.OrgID,
                    MemberNo = member.MemberNo,
                    CardSourceCode = LoyaltyConst.CardSourceCode.Up,
                    RankPolicyCode = policies.FirstOrDefault(p => p.CardType == eligibleTier)?.RankPolicyCode ?? card.RankPolicyCode,
                    EffDateStart = today,
                    EffDateEnd = newEffEnd,
                    PointTotal = card.PointTotal,
                    PointAvail = card.PointAvail,
                    AmountTotal = card.AmountTotal,
                    AmountAvail = card.AmountAvail,
                    QtyVisitTotal = 0,
                    QtyVisitAvail = 0,
                    PointCardRank = 0,
                    TotalAmountPeriod = 0,
                    CardTypeUse = eligibleTier,
                    CardTypeInit = eligibleTier,
                    CardTypeUsePrev = card.CardTypeUse,
                    CardTypeInitPrev = card.CardTypeInit,
                    CardActiveDate = today,
                    FlagExceptionally = "0",
                    CardStatus = LoyaltyConst.CardStatus.Approve,
                    RankActionType = "UP",
                    CreateDTimeUTC = now, CreateBy = user,
                    LUDTimeUTC = now, LUBy = user,
                    ApproveDTimeUTC = now, ApproveBy = user,
                    LogLUDTimeUTC = now, LogLUBy = user,
                    Remark = $"Auto-Eval nâng hạng {card.CardTypeUse} → {eligibleTier}"
                };
                db.CrdCards.Add(newCard);

                member.EffDateStart = today;
                member.EffDateEnd = newEffEnd;
                member.CardTypeUse = eligibleTier;
                member.CardTypeInit = eligibleTier;
                member.CardSourceCode = LoyaltyConst.CardSourceCode.Up;
                member.PointCardRank = 0;
                member.QtyVisitAvail = 0;
                member.LUDTimeUTC = now;
                member.LUBy = user;

                db.CrdCardRanks.Add(new CrdCardRankEntity
                {
                    CardRankNo = newRankNo, NetworkID = card.NetworkID, OrgID = member.OrgID,
                    RankPolicyCode = newCard.RankPolicyCode ?? "RP2022", CardSourceCode = LoyaltyConst.CardSourceCode.Up,
                    DealPointType = LoyaltyConst.DealPointType.Loyalty, FunctionName = "TierRuleEvalSync",
                    FunctionActionType = "UP", FunctionRemark = $"Nâng hạng {card.CardTypeUse} -> {eligibleTier}",
                    RefType = "ADD", RefCode00 = card.CardNo, RefCode01 = newCardNo,
                    CreateDTimeUTC = now, CreateBy = user, LUDTimeUTC = now, LUBy = user, LogLUDTimeUTC = now, LogLUBy = user
                });

                db.CrdCardAfters.Add(new CrdCardAfterEntity
                {
                    CardRankNo = newRankNo, CardNo = newCard.CardNo, NetworkID = newCard.NetworkID, CardNoPrev = newCard.CardNoPrev,
                    MemberNo = newCard.MemberNo, CardSourceCode = newCard.CardSourceCode, RankPolicyCode = newCard.RankPolicyCode,
                    EffDateStart = newCard.EffDateStart, EffDateEnd = newCard.EffDateEnd,
                    PointAvail = newCard.PointAvail, QtyVisitAvail = newCard.QtyVisitAvail, PointCardRank = newCard.PointCardRank,
                    CardTypeUse = eligibleTier, CardTypeInit = eligibleTier,
                    CardTypeUseExpect = eligibleTier, CardTypeInitExpect = eligibleTier,
                    CardStatus = newCard.CardStatus,
                    CreateDTimeUTC = now, CreateBy = user, LUDTimeUTC = now, LUBy = user, LogLUDTimeUTC = now, LogLUBy = user
                });

                upgradedCount++;
            }

            items.Add(new TierEvalItemDto(
                card.CardNo,
                member.MemberNo,
                member.MemberName,
                card.CardTypeUse,
                card.CardTypeInit,
                eligibleTier,
                actionType,
                unifiedRankPts,
                unifiedRankPts,
                unifiedVisits,
                unifiedVisits,
                outOfSync,
                card.EffDateEnd));
        }

        if (syncedCards > 0 || upgradedCount > 0)
            await db.SaveChangesAsync(ct);

        return new TierSyncResultDto(true, syncedCards, upgradedCount, items);
    }
}
