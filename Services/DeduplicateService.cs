using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Services;

public interface IDeduplicateService
{
    Task<DuplicateScanResponse> FindDuplicatesAsync(string? q, CancellationToken ct = default);
    Task<MergeDuplicateResult> MergeDuplicateAsync(MergeDuplicateRequest req, string actor, CancellationToken ct = default);
    Task<MergeDuplicateResult> MergeContactAsync(MergeDuplicateRequest req, string actor, CancellationToken ct = default);
    Task<EnrichCustomerResult> EnrichCustomerAsync(string id, EnrichCustomerRequest? req, string actor, CancellationToken ct = default);
}

public sealed record DuplicateCandidateDto(
    string Id,
    string EntityType,
    string Code,
    string Name,
    string Phone,
    string IdCardNo,
    string Email,
    string TaxCode,
    string CarNo,
    string Vin,
    string ModelName,
    string Address,
    string DealerCode,
    string CardTypeUse,
    string Status,
    double PointTotal,
    double PointAvail,
    double PointVoucher,
    int CardsCount,
    int TransactionsCount,
    int VouchersCount,
    int OrdersCount,
    string CreatedAt);

public sealed record DuplicatePairDto(
    string PairKey,
    string EntityType,
    int ConfidenceScore,
    List<string> MatchReasons,
    DuplicateCandidateDto Winner,
    DuplicateCandidateDto Loser);

public sealed record DuplicateScanResponse(
    int TotalScanned,
    int DuplicatePairsCount,
    List<DuplicatePairDto> Pairs,
    List<MergeAuditRecord> RecentMerges);

public sealed class MergeDuplicateRequest
{
    public string WinnerId { get; set; } = "";
    public string LoserId { get; set; } = "";
    public string EntityType { get; set; } = "Member";
    public Dictionary<string, string?>? FieldSelections { get; set; }
    public string? MatchReasons { get; set; }
}

public sealed record MergeDuplicateResult(
    bool Success,
    string Message,
    string WinnerId,
    string LoserId,
    double WinnerPointsBefore,
    double LoserPointsBefore,
    double MergedPointsAfter,
    int RelinkedCardsCount,
    int RelinkedTransactionsCount,
    int RelinkedVouchersCount,
    int RelinkedOrdersCount,
    MergeAuditRecord? AuditRecord);

public sealed class EnrichCustomerRequest
{
    public string? TaxCode { get; set; }
    public string? PhoneNo { get; set; }
    public string? Email { get; set; }
    public string? Domain { get; set; }
    public bool ApplyChanges { get; set; } = true;
}

public sealed record EnrichCustomerResult(
    bool Success,
    string Message,
    string CustomerId,
    string EntityType,
    bool Applied,
    Dictionary<string, string?> EnrichedFields,
    object TaxProfile,
    object PhoneProfile,
    object DomainProfile,
    object VehicleProfile);

public class DeduplicateService(AppDbContext db) : IDeduplicateService
{
    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

    private static string NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var digits = Regex.Replace(raw, @"\D", "");
        if (digits.StartsWith("84") && digits.Length >= 10) digits = "0" + digits[2..];
        return digits;
    }

    private static string NormalizeText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        return Regex.Replace(raw.Trim().ToLowerInvariant(), @"\s+", " ");
    }

    private static string NormalizeCode(string? raw)
        => string.IsNullOrWhiteSpace(raw) ? "" : Regex.Replace(raw.Trim().ToUpperInvariant(), @"[^A-Z0-9]", "");

    private static double NameSimilarity(string a, string b)
    {
        var na = NormalizeText(a);
        var nb = NormalizeText(b);
        if (string.IsNullOrEmpty(na) || string.IsNullOrEmpty(nb)) return 0;
        if (na == nb) return 1.0;
        if (na.Contains(nb) || nb.Contains(na)) return 0.85;
        var ta = na.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var tb = nb.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        if (ta.Count == 0 || tb.Count == 0) return 0;
        var inter = ta.Intersect(tb).Count();
        var union = ta.Union(tb).Count();
        return union == 0 ? 0 : (double)inter / union;
    }

    public async Task<DuplicateScanResponse> FindDuplicatesAsync(string? q, CancellationToken ct = default)
    {
        var members = await db.CrdMembers.AsNoTracking()
            .Where(m => m.MemberStatus != LoyaltyConst.MemberStatus.Cancel)
            .OrderBy(m => m.MemberNo)
            .ToListAsync(ct);

        var cardCounts = await db.CrdCards.AsNoTracking()
            .GroupBy(c => c.MemberNo)
            .Select(g => new { Key = g.Key, Cnt = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Cnt, ct);

        var txCounts = await db.CrdCardTransactions.AsNoTracking()
            .GroupBy(t => t.MemberNo)
            .Select(g => new { Key = g.Key, Cnt = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Cnt, ct);

        var vcCounts = await db.CrdMemberVouchers.AsNoTracking()
            .GroupBy(v => v.MemberNo)
            .Select(g => new { Key = g.Key, Cnt = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Cnt, ct);

        var roCounts = await db.CrdDealSerRos.AsNoTracking()
            .GroupBy(r => r.MemberNo)
            .Select(g => new { Key = g.Key, Cnt = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Cnt, ct);

        var customerByCode = (await db.MstCustomers.AsNoTracking()
                .Where(c => c.FlagActive == "1")
                .ToListAsync(ct))
            .GroupBy(c => c.CustomerCode)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        DuplicateCandidateDto ToDto(CrdMemberEntity m)
        {
            customerByCode.TryGetValue(m.CustomerCode ?? "", out var cust);
            return new DuplicateCandidateDto(
                Id: m.MemberNo,
                EntityType: "Member",
                Code: m.MemberNo,
                Name: m.MemberName,
                Phone: m.PhoneNo,
                IdCardNo: m.IDCardNo,
                Email: cust?.CustomerEmail ?? "",
                TaxCode: cust?.TaxCode ?? cust?.MST ?? "",
                CarNo: m.CarNo,
                Vin: m.VIN,
                ModelName: m.ModelName ?? m.ModelCode,
                Address: m.MemAddress,
                DealerCode: m.DLCodeRegis,
                CardTypeUse: m.CardTypeUse,
                Status: m.MemberStatus ?? m.RegisStatus ?? "PENDING",
                PointTotal: m.PointTotal ?? 0,
                PointAvail: m.PointAvail ?? 0,
                PointVoucher: m.PointVoucher ?? 0,
                CardsCount: cardCounts.GetValueOrDefault(m.MemberNo),
                TransactionsCount: txCounts.GetValueOrDefault(m.MemberNo),
                VouchersCount: vcCounts.GetValueOrDefault(m.MemberNo),
                OrdersCount: roCounts.GetValueOrDefault(m.MemberNo),
                CreatedAt: m.CreateDTimeUTC);
        }

        var pairs = new List<DuplicatePairDto>();
        for (int i = 0; i < members.Count; i++)
        {
            for (int j = i + 1; j < members.Count; j++)
            {
                var a = members[i];
                var b = members[j];
                var reasons = new List<string>();
                int score = 0;

                var phoneA = NormalizePhone(a.PhoneNo);
                var phoneB = NormalizePhone(b.PhoneNo);
                if (phoneA.Length >= 8 && phoneA == phoneB)
                {
                    reasons.Add($"Trùng SĐT ({phoneA})");
                    score += 55;
                }

                var idA = NormalizeCode(a.IDCardNo);
                var idB = NormalizeCode(b.IDCardNo);
                if (idA.Length >= 8 && idA == idB)
                {
                    reasons.Add($"Trùng CCCD/CMND ({idA})");
                    score += 60;
                }

                var vinA = NormalizeCode(a.VIN);
                var vinB = NormalizeCode(b.VIN);
                if (vinA.Length >= 10 && vinA == vinB)
                {
                    reasons.Add($"Trùng số khung VIN ({vinA})");
                    score += 50;
                }

                var carA = NormalizeCode(a.CarNo);
                var carB = NormalizeCode(b.CarNo);
                if (carA.Length >= 6 && carA == carB)
                {
                    reasons.Add($"Trùng biển số ({a.CarNo})");
                    score += 40;
                }

                var sim = NameSimilarity(a.MemberName, b.MemberName);
                if (sim >= 0.72 && (reasons.Count > 0 || sim >= 0.95))
                {
                    reasons.Add(sim >= 0.95 ? "Trùng họ tên" : $"Tên tương đồng ({Math.Round(sim * 100)}%)");
                    score += sim >= 0.95 ? 30 : 20;
                }

                if (reasons.Count == 0 || score < 45) continue;
                score = Math.Min(100, score);

                // Pick winner by higher available/total points, then APPROVED status, then earlier MemberNo
                var aScore = (a.MemberStatus == LoyaltyConst.MemberStatus.Approve ? 1_000_000d : 0d)
                             + (a.PointTotal ?? 0) + (a.PointAvail ?? 0);
                var bScore = (b.MemberStatus == LoyaltyConst.MemberStatus.Approve ? 1_000_000d : 0d)
                             + (b.PointTotal ?? 0) + (b.PointAvail ?? 0);
                var (win, lose) = aScore >= bScore ? (a, b) : (b, a);

                var dtoW = ToDto(win);
                var dtoL = ToDto(lose);

                if (!string.IsNullOrWhiteSpace(q))
                {
                    var needle = q.Trim().ToLowerInvariant();
                    var hit = dtoW.Code.ToLowerInvariant().Contains(needle)
                              || dtoW.Name.ToLowerInvariant().Contains(needle)
                              || dtoW.Phone.ToLowerInvariant().Contains(needle)
                              || dtoL.Code.ToLowerInvariant().Contains(needle)
                              || dtoL.Name.ToLowerInvariant().Contains(needle)
                              || dtoL.Phone.ToLowerInvariant().Contains(needle);
                    if (!hit) continue;
                }

                pairs.Add(new DuplicatePairDto(
                    PairKey: $"{dtoW.Code}__{dtoL.Code}",
                    EntityType: "Member",
                    ConfidenceScore: score,
                    MatchReasons: reasons,
                    Winner: dtoW,
                    Loser: dtoL));
            }
        }

        // Also scan Mst_Customer duplicates (same Phone/Email/TaxCode)
        var customers = await db.MstCustomers.AsNoTracking()
            .Where(c => c.FlagActive == "1")
            .OrderBy(c => c.CustomerCodeSys)
            .ToListAsync(ct);

        for (int i = 0; i < customers.Count; i++)
        {
            for (int j = i + 1; j < customers.Count; j++)
            {
                var a = customers[i];
                var b = customers[j];
                var reasons = new List<string>();
                int score = 0;

                var taxA = NormalizeCode(a.TaxCode ?? a.MST);
                var taxB = NormalizeCode(b.TaxCode ?? b.MST);
                if (taxA.Length >= 9 && taxA == taxB)
                {
                    reasons.Add($"Trùng MST ({taxA})");
                    score += 65;
                }
                var phA = NormalizePhone(a.CustomerMobilePhone ?? a.CustomerPhoneNo);
                var phB = NormalizePhone(b.CustomerMobilePhone ?? b.CustomerPhoneNo);
                if (phA.Length >= 8 && phA == phB)
                {
                    reasons.Add($"Trùng SĐT ({phA})");
                    score += 55;
                }
                var emA = NormalizeText(a.CustomerEmail);
                var emB = NormalizeText(b.CustomerEmail);
                if (!string.IsNullOrEmpty(emA) && emA == emB)
                {
                    reasons.Add($"Trùng Email ({emA})");
                    score += 50;
                }

                if (reasons.Count == 0 || score < 50) continue;
                score = Math.Min(100, score);

                var dtoA = new DuplicateCandidateDto(
                    a.CustomerCodeSys, "Customer", a.CustomerCode, a.CustomerName,
                    a.CustomerMobilePhone ?? a.CustomerPhoneNo ?? "", a.GovIDCardNo ?? "",
                    a.CustomerEmail ?? "", a.TaxCode ?? a.MST ?? "", "", "", "",
                    a.CustomerAddress ?? "", a.OrgID, a.CustomerType ?? "CANHAN", "ACTIVE",
                    0, 0, 0, 0, 0, 0, 0, a.CreateDTimeUTC);
                var dtoB = new DuplicateCandidateDto(
                    b.CustomerCodeSys, "Customer", b.CustomerCode, b.CustomerName,
                    b.CustomerMobilePhone ?? b.CustomerPhoneNo ?? "", b.GovIDCardNo ?? "",
                    b.CustomerEmail ?? "", b.TaxCode ?? b.MST ?? "", "", "", "",
                    b.CustomerAddress ?? "", b.OrgID, b.CustomerType ?? "CANHAN", "ACTIVE",
                    0, 0, 0, 0, 0, 0, 0, b.CreateDTimeUTC);

                pairs.Add(new DuplicatePairDto(
                    PairKey: $"CUST_{dtoA.Id}__{dtoB.Id}",
                    EntityType: "Customer",
                    ConfidenceScore: score,
                    MatchReasons: reasons,
                    Winner: dtoA,
                    Loser: dtoB));
            }
        }

        var recent = await db.MergeAuditRecords.AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Take(20)
            .ToListAsync(ct);

        return new DuplicateScanResponse(
            TotalScanned: members.Count + customers.Count,
            DuplicatePairsCount: pairs.Count,
            Pairs: pairs.OrderByDescending(p => p.ConfidenceScore).ToList(),
            RecentMerges: recent);
    }

    public Task<MergeDuplicateResult> MergeContactAsync(MergeDuplicateRequest req, string actor, CancellationToken ct = default)
        => MergeDuplicateAsync(req, actor, ct);

    public async Task<MergeDuplicateResult> MergeDuplicateAsync(MergeDuplicateRequest req, string actor, CancellationToken ct = default)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.WinnerId) || string.IsNullOrWhiteSpace(req.LoserId))
            throw new ArgumentException("Cần chọn đủ hồ sơ giữ lại (WinnerId) và hồ sơ gộp (LoserId).");

        var winId = req.WinnerId.Trim();
        var loseId = req.LoserId.Trim();
        if (string.Equals(winId, loseId, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Không thể gộp cùng một hồ sơ với chính nó.");

        var nowUtc = NowUtc();
        var isCustomer = string.Equals(req.EntityType, "Customer", StringComparison.OrdinalIgnoreCase);

        await using var tx = db.Database.IsRelational() && db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        try
        {
            if (isCustomer)
            {
                return await MergeMstCustomersInternalAsync(winId, loseId, req, actor, nowUtc, tx, ct);
            }

            var winner = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == winId, ct)
                ?? throw new KeyNotFoundException($"Không tìm thấy hội viên giữ lại '{winId}'.");
            var loser = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == loseId, ct)
                ?? throw new KeyNotFoundException($"Không tìm thấy hội viên bị gộp '{loseId}'.");

            if (loser.MemberStatus == LoyaltyConst.MemberStatus.Cancel)
                throw new InvalidOperationException($"Hội viên '{loseId}' đã ở trạng thái hủy/đã gộp trước đó.");

            var winnerPointsBefore = winner.PointAvail ?? 0;
            var loserPointsBefore = loser.PointAvail ?? 0;

            // 1. Apply side-by-side field selections if provided
            var sel = req.FieldSelections ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            string Pick(string key, string? current, string? fallback)
            {
                if (sel.TryGetValue(key, out var chosen) && !string.IsNullOrWhiteSpace(chosen))
                    return chosen.Trim();
                return !string.IsNullOrWhiteSpace(current) ? current : (fallback ?? "");
            }

            winner.MemberName = Pick("memberName", winner.MemberName, loser.MemberName);
            winner.PhoneNo = Pick("phoneNo", winner.PhoneNo, loser.PhoneNo);
            winner.IDCardNo = Pick("idCardNo", winner.IDCardNo, loser.IDCardNo);
            winner.MemAddress = Pick("memAddress", winner.MemAddress, loser.MemAddress);
            winner.CarNo = Pick("carNo", winner.CarNo, loser.CarNo);
            winner.VIN = Pick("vin", winner.VIN, loser.VIN);
            winner.ModelCode = Pick("modelCode", winner.ModelCode, loser.ModelCode);
            winner.ModelName = Pick("modelName", winner.ModelName, loser.ModelName);
            winner.DLCodeRegis = Pick("dlCodeRegis", winner.DLCodeRegis, loser.DLCodeRegis);
            winner.DateOfBirth = Pick("dateOfBirth", winner.DateOfBirth, loser.DateOfBirth);
            winner.CustomerCode = Pick("customerCode", winner.CustomerCode, loser.CustomerCode);

            // Rank upgrade if loser had a higher card rank
            var rankOrder = LoyaltyConst.CardType.RankOrder;
            var wRank = rankOrder.GetValueOrDefault(winner.CardTypeUse ?? "I", 1);
            var lRank = rankOrder.GetValueOrDefault(loser.CardTypeUse ?? "I", 1);
            if (sel.TryGetValue("cardTypeUse", out var chosenRank) && !string.IsNullOrWhiteSpace(chosenRank))
            {
                winner.CardTypeUse = chosenRank.Trim().ToUpperInvariant();
            }
            else if (lRank > wRank)
            {
                winner.CardTypeUse = loser.CardTypeUse ?? "I";
            }
            if (rankOrder.GetValueOrDefault(loser.CardTypeInit ?? "I", 1) > rankOrder.GetValueOrDefault(winner.CardTypeInit ?? "I", 1))
            {
                winner.CardTypeInit = loser.CardTypeInit ?? "I";
            }

            // 2. Transactional loyalty point & revenue sum reconciliation (strictly conserved)
            winner.PointTotal = (winner.PointTotal ?? 0) + (loser.PointTotal ?? 0);
            winner.PointAvail = (winner.PointAvail ?? 0) + (loser.PointAvail ?? 0);
            winner.PointBlock = (winner.PointBlock ?? 0) + (loser.PointBlock ?? 0);
            winner.AmountTotal = (winner.AmountTotal ?? 0) + (loser.AmountTotal ?? 0);
            winner.AmountAvail = (winner.AmountAvail ?? 0) + (loser.AmountAvail ?? 0);
            winner.AmountBlock = (winner.AmountBlock ?? 0) + (loser.AmountBlock ?? 0);
            winner.QtyVisitTotal = (winner.QtyVisitTotal ?? 0) + (loser.QtyVisitTotal ?? 0);
            winner.QtyVisitAvail = (winner.QtyVisitAvail ?? 0) + (loser.QtyVisitAvail ?? 0);
            winner.PointCardRank = (winner.PointCardRank ?? 0) + (loser.PointCardRank ?? 0);
            winner.AmountCardRank = (winner.AmountCardRank ?? 0) + (loser.AmountCardRank ?? 0);
            winner.PointEnd = (winner.PointEnd ?? 0) + (loser.PointEnd ?? 0);
            winner.AmountEnd = (winner.AmountEnd ?? 0) + (loser.AmountEnd ?? 0);
            winner.PointVoucher = (winner.PointVoucher ?? 0) + (loser.PointVoucher ?? 0);
            winner.PointActualVoucher = (winner.PointActualVoucher ?? 0) + (loser.PointActualVoucher ?? 0);
            winner.PointBuyCar = (winner.PointBuyCar ?? 0) + (loser.PointBuyCar ?? 0);
            winner.PointIntro = (winner.PointIntro ?? 0) + (loser.PointIntro ?? 0);
            winner.LUDTimeUTC = nowUtc;
            winner.LUBy = actor;
            winner.LogLUDTimeUTC = nowUtc;
            winner.LogLUBy = actor;
            winner.Remark = $"Đã gộp hồ sơ {loser.MemberNo} (+{loserPointsBefore:N0} điểm khả dụng)";

            // 3. Relink cards & consolidate card balances
            var winnerCards = await db.CrdCards
                .Where(c => c.MemberNo == winner.MemberNo)
                .OrderByDescending(c => c.CardStatus == LoyaltyConst.CardStatus.Approve)
                .ThenByDescending(c => c.CreateDTimeUTC)
                .ToListAsync(ct);
            var primaryWinnerCard = winnerCards.FirstOrDefault();

            var loserCards = await db.CrdCards.Where(c => c.MemberNo == loser.MemberNo).ToListAsync(ct);
            foreach (var lc in loserCards)
            {
                if (primaryWinnerCard != null)
                {
                    primaryWinnerCard.PointTotal = (primaryWinnerCard.PointTotal ?? 0) + (lc.PointTotal ?? 0);
                    primaryWinnerCard.PointAvail = (primaryWinnerCard.PointAvail ?? 0) + (lc.PointAvail ?? 0);
                    primaryWinnerCard.PointBlock = (primaryWinnerCard.PointBlock ?? 0) + (lc.PointBlock ?? 0);
                    primaryWinnerCard.AmountTotal = (primaryWinnerCard.AmountTotal ?? 0) + (lc.AmountTotal ?? 0);
                    primaryWinnerCard.AmountAvail = (primaryWinnerCard.AmountAvail ?? 0) + (lc.AmountAvail ?? 0);
                    primaryWinnerCard.QtyVisitTotal = (primaryWinnerCard.QtyVisitTotal ?? 0) + (lc.QtyVisitTotal ?? 0);
                    primaryWinnerCard.QtyVisitAvail = (primaryWinnerCard.QtyVisitAvail ?? 0) + (lc.QtyVisitAvail ?? 0);
                    primaryWinnerCard.PointCardRank = (primaryWinnerCard.PointCardRank ?? 0) + (lc.PointCardRank ?? 0);
                    primaryWinnerCard.CardTypeUse = winner.CardTypeUse ?? "I";
                    primaryWinnerCard.LUDTimeUTC = nowUtc;
                    primaryWinnerCard.LUBy = actor;
                }
                lc.MemberNo = winner.MemberNo;
                lc.PointTotal = 0;
                lc.PointAvail = 0;
                lc.PointBlock = 0;
                lc.CardStatus = LoyaltyConst.CardStatus.Cancel;
                lc.CancelDTimeUTC = nowUtc;
                lc.CancelBy = actor;
                lc.Remark = $"Thẻ đã gộp từ {loser.MemberNo} sang {winner.MemberNo}";
                lc.LUDTimeUTC = nowUtc;
                lc.LUBy = actor;
            }

            // 4. Relink child transactions
            var loserTxs = await db.CrdCardTransactions.Where(t => t.MemberNo == loser.MemberNo).ToListAsync(ct);
            foreach (var t in loserTxs)
            {
                t.MemberNo = winner.MemberNo;
                t.LUDTimeUTC = nowUtc;
                t.LUBy = actor;
            }

            // 5. Relink vouchers (composite PK MemberNo + VoucherNo)
            var winnerVouchers = (await db.CrdMemberVouchers
                .Where(v => v.MemberNo == winner.MemberNo)
                .ToListAsync(ct))
                .ToDictionary(v => v.VoucherNo, StringComparer.OrdinalIgnoreCase);

            var loserVouchers = await db.CrdMemberVouchers
                .Where(v => v.MemberNo == loser.MemberNo)
                .ToListAsync(ct);

            foreach (var lv in loserVouchers)
            {
                if (winnerVouchers.TryGetValue(lv.VoucherNo, out var wv))
                {
                    wv.PointVCTotal = (wv.PointVCTotal ?? 0) + (lv.PointVCTotal ?? 0);
                    wv.PointActualVCTotal = (wv.PointActualVCTotal ?? 0) + (lv.PointActualVCTotal ?? 0);
                    wv.PointVCRemain = (wv.PointVCRemain ?? 0) + (lv.PointVCRemain ?? 0);
                    wv.PointActualVCRemain = (wv.PointActualVCRemain ?? 0) + (lv.PointActualVCRemain ?? 0);
                    wv.QtyUseVCLimit = (wv.QtyUseVCLimit ?? 0) + (lv.QtyUseVCLimit ?? 0);
                    wv.QtyUseVCRemain = (wv.QtyUseVCRemain ?? 0) + (lv.QtyUseVCRemain ?? 0);
                    wv.LUDTimeUTC = nowUtc;
                    wv.LUBy = actor;
                }
                else
                {
                    db.CrdMemberVouchers.Add(new CrdMemberVoucherEntity
                    {
                        MemberNo = winner.MemberNo,
                        VoucherNo = lv.VoucherNo,
                        NetworkID = lv.NetworkID,
                        PointVCTotal = lv.PointVCTotal,
                        PointActualVCTotal = lv.PointActualVCTotal,
                        PointVCRemain = lv.PointVCRemain,
                        PointActualVCRemain = lv.PointActualVCRemain,
                        PointVCLimit = lv.PointVCLimit,
                        PointExpireDate = lv.PointExpireDate,
                        QtyUseVCLimit = lv.QtyUseVCLimit,
                        QtyUseVCRemain = lv.QtyUseVCRemain,
                        FlagActive = lv.FlagActive,
                        VoucherStatus = lv.VoucherStatus,
                        CreateDTimeUTC = lv.CreateDTimeUTC,
                        CreateBy = lv.CreateBy,
                        LUDTimeUTC = nowUtc,
                        LUBy = actor,
                        LogLUDTimeUTC = nowUtc,
                        LogLUBy = actor
                    });
                }
                db.CrdMemberVouchers.Remove(lv);
            }

            var loserVcTxs = await db.CrdMemberVoucherTransactions.Where(t => t.MemberNo == loser.MemberNo).ToListAsync(ct);
            foreach (var vt in loserVcTxs)
            {
                vt.MemberNo = winner.MemberNo;
                vt.LUDTimeUTC = nowUtc;
                vt.LUBy = actor;
            }

            // 6. Relink RO orders & discount/change-info/routing/recovery records
            var loserOrders = await db.CrdDealSerRos.Where(r => r.MemberNo == loser.MemberNo).ToListAsync(ct);
            foreach (var ro in loserOrders)
            {
                ro.MemberNo = winner.MemberNo;
                ro.LUDTimeUTC = nowUtc;
                ro.LUBy = actor;
            }

            var loserDiscounts = await db.CrdMemberDiscountTransactions.Where(d => d.MemberNo == loser.MemberNo).ToListAsync(ct);
            foreach (var dt in loserDiscounts) dt.MemberNo = winner.MemberNo;

            var loserChangeReqs = await db.CrdMemberChangeInfos.Where(c => c.MemberNo == loser.MemberNo).ToListAsync(ct);
            foreach (var ci in loserChangeReqs) ci.MemberNo = winner.MemberNo;

            var loserQueues = await db.AssignmentQueueItems.Where(q => q.MemberNo == loser.MemberNo).ToListAsync(ct);
            foreach (var q in loserQueues) { q.MemberNo = winner.MemberNo; q.MemberName = winner.MemberName; q.UpdatedAtUtc = nowUtc; }

            var loserReeng = await db.ReengagementSequences.Where(r => r.MemberNo == loser.MemberNo).ToListAsync(ct);
            foreach (var r in loserReeng) { r.MemberNo = winner.MemberNo; r.MemberName = winner.MemberName; r.UpdatedAtUtc = nowUtc; }

            // Relink Map_QueryDealer_Member
            var winnerDealers = (await db.MapQueryDealerMembers
                .Where(m => m.MemberNo == winner.MemberNo)
                .Select(m => m.DLCPCode)
                .ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var loserDealers = await db.MapQueryDealerMembers.Where(m => m.MemberNo == loser.MemberNo).ToListAsync(ct);
            foreach (var ld in loserDealers)
            {
                if (!winnerDealers.Contains(ld.DLCPCode))
                {
                    db.MapQueryDealerMembers.Add(new MapQueryDealerMemberEntity
                    {
                        DLCPCode = ld.DLCPCode,
                        MemberNo = winner.MemberNo,
                        NetworkID = ld.NetworkID,
                        QueryDate = ld.QueryDate,
                        FlagActive = ld.FlagActive,
                        Remark = $"Relinked from {loser.MemberNo}",
                        LogLUDTimeUTC = nowUtc,
                        LogLUBy = actor
                    });
                }
                db.MapQueryDealerMembers.Remove(ld);
            }

            // Reconcile simple Member table if any match by code or phone
            var simpleWin = await db.Members.FirstOrDefaultAsync(m => m.Code == winner.MemberNo || (!string.IsNullOrEmpty(winner.PhoneNo) && m.Phone == winner.PhoneNo), ct);
            var simpleLose = await db.Members.FirstOrDefaultAsync(m => m.Code == loser.MemberNo, ct);
            if (simpleWin != null && simpleLose != null && simpleWin.Id != simpleLose.Id)
            {
                simpleWin.Points += simpleLose.Points;
                simpleWin.LifetimePoints += simpleLose.LifetimePoints;
                simpleLose.Points = 0;
                var simpleTxs = await db.PointTransactions.Where(t => t.MemberId == simpleLose.Id).ToListAsync(ct);
                foreach (var st in simpleTxs) st.MemberId = simpleWin.Id;
            }

            // 7. Zero & deactivate loser Crd_Member
            loser.PointTotal = 0;
            loser.PointAvail = 0;
            loser.PointBlock = 0;
            loser.PointEnd = 0;
            loser.PointCardRank = 0;
            loser.PointVoucher = 0;
            loser.PointActualVoucher = 0;
            loser.MemberStatus = LoyaltyConst.MemberStatus.Cancel;
            loser.RegisStatus = LoyaltyConst.RegisStatus.Cancel;
            loser.CardStatus = LoyaltyConst.CardStatus.Cancel;
            loser.InactiveDTimeUTC = nowUtc;
            loser.InactiveBy = actor;
            loser.CancelDTimeUTC = nowUtc;
            loser.CancelBy = actor;
            loser.LUDTimeUTC = nowUtc;
            loser.LUBy = actor;
            loser.Remark = $"Merged into {winner.MemberNo} at {nowUtc}";

            // 8. Record MergeAuditRecord
            var audit = new MergeAuditRecord
            {
                OrgID = winner.OrgID,
                EntityType = "Member",
                WinnerId = winner.MemberNo,
                LoserId = loser.MemberNo,
                WinnerName = winner.MemberName,
                LoserName = loser.MemberName,
                MatchReasons = string.IsNullOrWhiteSpace(req.MatchReasons) ? "Gộp thủ công / trùng thông tin" : req.MatchReasons.Trim(),
                FieldSelectionsJson = JsonSerializer.Serialize(sel),
                WinnerPointsBefore = winnerPointsBefore,
                LoserPointsBefore = loserPointsBefore,
                MergedPointsAfter = winner.PointAvail ?? 0,
                RelinkedCardsCount = loserCards.Count,
                RelinkedTransactionsCount = loserTxs.Count + loserVcTxs.Count,
                RelinkedVouchersCount = loserVouchers.Count,
                RelinkedOrdersCount = loserOrders.Count,
                MergedBy = actor,
                MergedAtUtc = nowUtc
            };
            db.MergeAuditRecords.Add(audit);

            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            return new MergeDuplicateResult(
                Success: true,
                Message: $"Đã gộp hội viên {loser.MemberNo} vào {winner.MemberNo}. Tổng điểm khả dụng sau gộp: {winner.PointAvail:N0} điểm.",
                WinnerId: winner.MemberNo,
                LoserId: loser.MemberNo,
                WinnerPointsBefore: winnerPointsBefore,
                LoserPointsBefore: loserPointsBefore,
                MergedPointsAfter: winner.PointAvail ?? 0,
                RelinkedCardsCount: loserCards.Count,
                RelinkedTransactionsCount: loserTxs.Count + loserVcTxs.Count,
                RelinkedVouchersCount: loserVouchers.Count,
                RelinkedOrdersCount: loserOrders.Count,
                AuditRecord: audit);
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync(ct);
            throw;
        }
    }

    private async Task<MergeDuplicateResult> MergeMstCustomersInternalAsync(
        string winId,
        string loseId,
        MergeDuplicateRequest req,
        string actor,
        string nowUtc,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx,
        CancellationToken ct)
    {
        var winner = await db.MstCustomers.FirstOrDefaultAsync(c => c.CustomerCodeSys == winId || c.CustomerCode == winId, ct)
            ?? throw new KeyNotFoundException($"Không tìm thấy khách hàng '{winId}'.");
        var loser = await db.MstCustomers.FirstOrDefaultAsync(c => c.CustomerCodeSys == loseId || c.CustomerCode == loseId, ct)
            ?? throw new KeyNotFoundException($"Không tìm thấy khách hàng '{loseId}'.");

        var sel = req.FieldSelections ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (sel.TryGetValue("customerName", out var cn) && !string.IsNullOrWhiteSpace(cn)) winner.CustomerName = cn.Trim();
        if (string.IsNullOrWhiteSpace(winner.TaxCode)) winner.TaxCode = loser.TaxCode;
        if (string.IsNullOrWhiteSpace(winner.MST)) winner.MST = loser.MST;
        if (string.IsNullOrWhiteSpace(winner.CustomerEmail)) winner.CustomerEmail = loser.CustomerEmail;
        if (string.IsNullOrWhiteSpace(winner.CustomerMobilePhone)) winner.CustomerMobilePhone = loser.CustomerMobilePhone;
        if (string.IsNullOrWhiteSpace(winner.CustomerAddress)) winner.CustomerAddress = loser.CustomerAddress;
        winner.LUDTimeUTC = nowUtc;
        winner.LUBy = actor;

        var linkedMembers = await db.CrdMembers.Where(m => m.CustomerCode == loser.CustomerCode || m.CustomerCode == loser.CustomerCodeSys).ToListAsync(ct);
        foreach (var m in linkedMembers) m.CustomerCode = winner.CustomerCode;

        loser.FlagActive = "0";
        loser.LUDTimeUTC = nowUtc;
        loser.LUBy = actor;
        loser.Remark = $"Merged into {winner.CustomerCodeSys} at {nowUtc}";

        var audit = new MergeAuditRecord
        {
            OrgID = winner.OrgID,
            EntityType = "Customer",
            WinnerId = winner.CustomerCodeSys,
            LoserId = loser.CustomerCodeSys,
            WinnerName = winner.CustomerName,
            LoserName = loser.CustomerName,
            MatchReasons = req.MatchReasons ?? "Trùng khách hàng Mst_Customer",
            FieldSelectionsJson = JsonSerializer.Serialize(sel),
            RelinkedOrdersCount = linkedMembers.Count,
            MergedBy = actor,
            MergedAtUtc = nowUtc
        };
        db.MergeAuditRecords.Add(audit);

        await db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new MergeDuplicateResult(
            true,
            $"Đã gộp khách hàng {loser.CustomerCodeSys} vào {winner.CustomerCodeSys}.",
            winner.CustomerCodeSys, loser.CustomerCodeSys,
            0, 0, 0, 0, 0, 0, linkedMembers.Count, audit);
    }

    public async Task<EnrichCustomerResult> EnrichCustomerAsync(string id, EnrichCustomerRequest? req, string actor, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Cần mã hội viên hoặc mã khách hàng.");

        var key = id.Trim();
        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == key, ct);
        MstCustomerEntity? customer = null;
        if (member != null && !string.IsNullOrWhiteSpace(member.CustomerCode))
        {
            customer = await db.MstCustomers.FirstOrDefaultAsync(c => c.CustomerCode == member.CustomerCode || c.CustomerCodeSys == member.CustomerCode, ct);
        }
        if (member == null)
        {
            customer = await db.MstCustomers.FirstOrDefaultAsync(c => c.CustomerCodeSys == key || c.CustomerCode == key, ct);
        }
        if (member == null && customer == null)
            throw new KeyNotFoundException($"Không tìm thấy hội viên/khách hàng '{key}'.");

        var nowUtc = NowUtc();
        var rawPhone = !string.IsNullOrWhiteSpace(req?.PhoneNo)
            ? req!.PhoneNo!
            : (member?.PhoneNo ?? customer?.CustomerMobilePhone ?? customer?.CustomerPhoneNo ?? "");
        var normPhone = NormalizePhone(rawPhone);

        var rawTax = !string.IsNullOrWhiteSpace(req?.TaxCode)
            ? req!.TaxCode!.Trim()
            : (customer?.TaxCode ?? customer?.MST ?? "");
        if (string.IsNullOrWhiteSpace(rawTax) && member != null)
        {
            var nntByDealer = await db.MstNnts.AsNoTracking()
                .FirstOrDefaultAsync(n => n.DLCode == member.DLCodeRegis || n.OrgID == member.OrgID, ct);
            if (nntByDealer != null) rawTax = nntByDealer.MST;
        }

        var rawEmail = !string.IsNullOrWhiteSpace(req?.Email)
            ? req!.Email!.Trim()
            : (customer?.CustomerEmail ?? "");
        if (string.IsNullOrWhiteSpace(rawEmail) && member != null)
        {
            var sysUser = await db.SysUsers.AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserCode == member.UserCode_Member || u.PhoneNo == member.PhoneNo, ct);
            if (sysUser != null && !string.IsNullOrWhiteSpace(sysUser.EMail)) rawEmail = sysUser.EMail;
        }

        var domain = !string.IsNullOrWhiteSpace(req?.Domain)
            ? req!.Domain!.Trim().ToLowerInvariant()
            : (rawEmail.Contains('@') ? rawEmail.Split('@').Last().Trim().ToLowerInvariant() : "");

        // 1. MST / Tax Enrichment from Mst_NNT & Mst_GovTaxID
        var nntMatch = !string.IsNullOrWhiteSpace(rawTax)
            ? await db.MstNnts.AsNoTracking().FirstOrDefaultAsync(n => n.MST == rawTax, ct)
            : null;
        var provCode = member?.ProvinceCode ?? customer?.ProvinceCode ?? nntMatch?.ProvinceCode ?? "01";
        var govTax = await db.MstGovTaxIDs.AsNoTracking()
            .FirstOrDefaultAsync(g => g.ProvinceCode == provCode, ct);

        var taxProfile = new
        {
            taxCode = rawTax,
            validFormat = Regex.IsMatch(rawTax, @"^\d{10}(-\d{3})?$"),
            organizationName = nntMatch?.NNTFullName ?? customer?.InvoiceOrgName ?? (string.IsNullOrWhiteSpace(rawTax) ? null : $"Doanh nghiệp MST {rawTax}"),
            legalRepresentative = nntMatch?.PresentBy ?? customer?.RepresentName ?? member?.MemberName,
            taxAuthority = govTax?.GovTaxName ?? "Cục Thuế địa phương",
            address = nntMatch?.NNTAddress ?? customer?.InvoiceCustomerAddress ?? member?.MemAddress
        };

        // 2. Phone Carrier & Region Enrichment
        var carrier = DetectCarrier(normPhone);
        var e164Phone = normPhone.StartsWith("0") && normPhone.Length >= 9 ? "+84" + normPhone[1..] : normPhone;
        var phoneProfile = new
        {
            raw = rawPhone,
            normalized = normPhone,
            e164 = e164Phone,
            carrier,
            validVnMobile = Regex.IsMatch(normPhone, @"^0(3|5|7|8|9)\d{8}$")
        };

        // 3. Domain / Email Enrichment
        var freeDomains = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "gmail.com", "yahoo.com", "outlook.com", "hotmail.com", "icloud.com" };
        var isCorporateDomain = !string.IsNullOrWhiteSpace(domain) && !freeDomains.Contains(domain);
        var domainProfile = new
        {
            email = rawEmail,
            domain,
            segment = isCorporateDomain ? "B2B_CORPORATE" : (string.IsNullOrWhiteSpace(domain) ? "UNKNOWN" : "B2C_PERSONAL"),
            website = !string.IsNullOrWhiteSpace(domain) ? $"https://{domain}" : null
        };

        // 4. Vehicle Plate & VIN Enrichment
        var plateCity = DetectPlateProvince(member?.CarNo ?? "");
        var vinWmi = (member?.VIN ?? "").Length >= 3 ? member!.VIN[..3].ToUpperInvariant() : "";
        var vinBrand = vinWmi switch
        {
            "RLH" or "KMH" or "KMF" => "VinaCore / Hyundai Motor",
            "RLV" => "VinaCore EV Assembly",
            _ => string.IsNullOrWhiteSpace(vinWmi) ? null : $"WMI-{vinWmi}"
        };
        var vehicleProfile = new
        {
            carNo = member?.CarNo,
            plateProvince = plateCity,
            vin = member?.VIN,
            wmiBrand = vinBrand,
            modelName = member?.ModelName ?? member?.ModelCode
        };

        var enrichedFields = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(normPhone)) enrichedFields["normalizedPhone"] = normPhone;
        if (!string.IsNullOrWhiteSpace(carrier)) enrichedFields["phoneCarrier"] = carrier;
        if (!string.IsNullOrWhiteSpace(rawTax)) enrichedFields["taxCode"] = rawTax;
        if (!string.IsNullOrWhiteSpace(taxProfile.organizationName)) enrichedFields["organizationName"] = taxProfile.organizationName;
        if (!string.IsNullOrWhiteSpace(govTax?.GovTaxName)) enrichedFields["taxAuthority"] = govTax.GovTaxName;
        if (!string.IsNullOrWhiteSpace(domain)) enrichedFields["domain"] = domain;
        if (!string.IsNullOrWhiteSpace(plateCity)) enrichedFields["plateProvince"] = plateCity;
        if (!string.IsNullOrWhiteSpace(vinBrand)) enrichedFields["wmiBrand"] = vinBrand;

        var apply = req?.ApplyChanges ?? true;
        if (apply)
        {
            if (member != null)
            {
                if (!string.IsNullOrWhiteSpace(normPhone) && string.IsNullOrWhiteSpace(member.PhoneNo))
                    member.PhoneNo = normPhone;
                if (string.IsNullOrWhiteSpace(member.MemAddress) && !string.IsNullOrWhiteSpace(plateCity))
                    member.MemAddress = plateCity;
                var enrichTag = $"[Enriched: {carrier}" + (string.IsNullOrWhiteSpace(rawTax) ? "" : $" · MST {rawTax}") + (string.IsNullOrWhiteSpace(domain) ? "" : $" · {domain}") + "]";
                if (string.IsNullOrWhiteSpace(member.Remark) || !member.Remark.Contains("[Enriched:"))
                    member.Remark = string.IsNullOrWhiteSpace(member.Remark) ? enrichTag : $"{member.Remark} {enrichTag}";
                member.LUDTimeUTC = nowUtc;
                member.LUBy = actor;
            }
            if (customer != null)
            {
                if (string.IsNullOrWhiteSpace(customer.TaxCode) && !string.IsNullOrWhiteSpace(rawTax))
                    customer.TaxCode = rawTax;
                if (string.IsNullOrWhiteSpace(customer.MST) && !string.IsNullOrWhiteSpace(rawTax))
                    customer.MST = rawTax;
                if (string.IsNullOrWhiteSpace(customer.CustomerEmail) && !string.IsNullOrWhiteSpace(rawEmail))
                    customer.CustomerEmail = rawEmail;
                if (string.IsNullOrWhiteSpace(customer.InvoiceOrgName) && !string.IsNullOrWhiteSpace(taxProfile.organizationName))
                    customer.InvoiceOrgName = taxProfile.organizationName;
                customer.LUDTimeUTC = nowUtc;
                customer.LUBy = actor;
            }

            db.CustomerEnrichmentLogs.Add(new CustomerEnrichmentLog
            {
                OrgID = member?.OrgID ?? customer?.OrgID ?? "3253935000",
                CustomerId = key,
                EntityType = member != null ? "Member" : "Customer",
                TaxCode = rawTax,
                PhoneNo = normPhone,
                EmailDomain = domain,
                EnrichedFieldsJson = JsonSerializer.Serialize(enrichedFields),
                SourceSummary = $"MST/GovTaxID + Nhà mạng ({carrier}) + Domain ({(string.IsNullOrEmpty(domain) ? "—" : domain)})",
                EnrichedBy = actor,
                EnrichedAtUtc = nowUtc
            });

            await db.SaveChangesAsync(ct);
        }

        return new EnrichCustomerResult(
            Success: true,
            Message: apply ? $"Đã làm giàu hồ sơ {key} ({enrichedFields.Count} trường thông tin)." : "Đã xem trước dữ liệu làm giàu.",
            CustomerId: key,
            EntityType: member != null ? "Member" : "Customer",
            Applied: apply,
            EnrichedFields: enrichedFields,
            TaxProfile: taxProfile,
            PhoneProfile: phoneProfile,
            DomainProfile: domainProfile,
            VehicleProfile: vehicleProfile);
    }

    private static string DetectCarrier(string phone)
    {
        if (phone.Length < 3) return "Chưa xác định";
        var p3 = phone[..3];
        if (p3 is "086" or "096" or "097" or "098" or "032" or "033" or "034" or "035" or "036" or "037" or "038" or "039") return "Viettel";
        if (p3 is "089" or "090" or "093" or "070" or "079" or "077" or "076" or "078") return "MobiFone";
        if (p3 is "088" or "091" or "094" or "083" or "084" or "085" or "081" or "082") return "VinaPhone";
        if (p3 is "092" or "056" or "058") return "Vietnamobile";
        if (p3 is "099" or "059") return "Gmobile";
        return "Mạng cố định / Khác";
    }

    private static string DetectPlateProvince(string carNo)
    {
        var m = Regex.Match(carNo.Trim(), @"^(\d{2})");
        if (!m.Success) return "";
        return m.Groups[1].Value switch
        {
            "29" or "30" or "31" or "32" or "33" or "40" => "TP. Hà Nội",
            "41" or "50" or "51" or "52" or "53" or "54" or "55" or "56" or "57" or "58" or "59" => "TP. Hồ Chí Minh",
            "43" => "TP. Đà Nẵng",
            "15" or "16" => "TP. Hải Phòng",
            "65" => "TP. Cần Thơ",
            "14" => "Quảng Ninh",
            "61" => "Bình Dương",
            "60" => "Đồng Nai",
            _ => $"Mã tỉnh {m.Groups[1].Value}"
        };
    }
}
