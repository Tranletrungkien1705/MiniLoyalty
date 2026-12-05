using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 CrdMemberPerformBirhdayController.cs &amp; Transaction.Birthday.cs:29-1384
/// — Quét tặng điểm sinh nhật (BIRTHDAY, phân bổ theo tỷ lệ đại lý phát sinh SERVICETURN trong 1 năm trước)
///   và tặng voucher sinh nhật (VOUCHERTSN, nguồn SUPPORT). Giữ nguyên chính tả Birhday của nguồn.
/// </summary>
public class CrdMemberPerformBirhdayController(AppDbContext db) : Controller
{
    [HttpGet("/CrdMemberPerformBirhday")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Tặng điểm & Voucher sinh nhật (Crd_MemberPerformBirhday)";
        return View();
    }

    [HttpGet("/api/crd-member-perform-birthday/list")]
    public async Task<IActionResult> List()
    {
        var policies = await db.MstBirthPolicies.AsNoTracking().OrderBy(p => p.BirthPolicyNo).ToListAsync();
        var details = await db.MstBirthPolicyDtls.AsNoTracking().OrderBy(d => d.BirthPolicyNo).ThenBy(d => d.CardType).ToListAsync();
        var recentTx = await db.CrdCardTransactions.AsNoTracking()
            .Where(t => t.DealPointType == LoyaltyConst.DealPointType.BirthDay)
            .OrderByDescending(t => t.AutoId)
            .Take(50)
            .ToListAsync();
        var recentVcTx = await db.CrdMemberVoucherTransactions.AsNoTracking()
            .Where(t => t.DealPointType == LoyaltyConst.DealPointType.VoucherTSN)
            .OrderByDescending(t => t.AutoId)
            .Take(50)
            .ToListAsync();

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Lst_Mst_BirthPolicy = policies,
                Lst_Mst_BirthPolicyDtl = details,
                Lst_BirthdayPointTx = recentTx,
                Lst_BirthdayVoucherTx = recentVcTx
            }
        });
    }

    private static bool TryParseTDate(string? raw, out DateTime tDate)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            tDate = DateTime.UtcNow.Date;
            return true;
        }
        return DateTime.TryParseExact(raw.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out tDate);
    }

    [HttpPost("/api/crd-member-perform-birthday/run-point"), HttpPost("/CrdMemberPerformBirhday/PerformBirhday"),
     HttpPost("/CrdMemberPerformBirhday/WA_Crd_Member_PerformBirhday")]
    public async Task<IActionResult> PerformBirhday([FromBody] PerformBirthdayReq? req = null)
    {
        var r = req ?? new PerformBirthdayReq();
        if (!TryParseTDate(r.TDate, out var tDate))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Crd_Member_PerformBirhday, ErrorMessage = "TDate phải đúng định dạng yyyy-MM-dd." });

        var tDateStr = tDate.ToString("yyyy-MM-dd");
        var mmdd = tDate.ToString("MM-dd");
        var yearStr = tDate.Year.ToString(CultureInfo.InvariantCulture);
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var actor = string.IsNullOrWhiteSpace(r.UserCode) ? "admin@htv.vn" : r.UserCode.Trim();

        var policy = await db.MstBirthPolicies.AsNoTracking()
            .Where(p => p.FlagActive == "1" && p.FlagPoint == "1"
                && string.Compare(p.EffDateStart, tDateStr) <= 0
                && string.Compare(tDateStr, p.EffDateEnd) <= 0)
            .OrderByDescending(p => p.EffDateStart)
            .FirstOrDefaultAsync();
        if (policy == null)
            return Ok(new { Success = true, Data = new { TDate = tDateStr, ProcessedCount = 0, Lst_Created = Array.Empty<object>(), Note = "Không có chính sách tặng điểm sinh nhật đang hiệu lực." } });

        var policyDtls = await db.MstBirthPolicyDtls.AsNoTracking()
            .Where(d => d.BirthPolicyNo == policy.BirthPolicyNo)
            .ToDictionaryAsync(d => $"{d.NetworkID}|{d.CardType}");

        var param = await db.MstParamSyss.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ParamCode == "UNITPOINTTOMONEY" && p.FlagActive == "1");
        double unitMoney = 1000;
        if (param != null && double.TryParse(param.ParamValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedUnit) && parsedUnit > 0)
            unitMoney = parsedUnit;

        var mq = db.CrdMembers.Where(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve);
        if (!string.IsNullOrWhiteSpace(r.MemberNo))
            mq = mq.Where(m => m.MemberNo == r.MemberNo.Trim());

        var allApproveMembers = await mq.OrderBy(m => m.MemberNo).ToListAsync();
        var birthdayMembers = allApproveMembers
            .Where(m => !string.IsNullOrWhiteSpace(m.DateOfBirth) && m.DateOfBirth.Trim().Length >= 10 && m.DateOfBirth.Trim().Substring(5, 5) == mmdd)
            .ToList();

        var memberNos = birthdayMembers.Select(m => m.MemberNo).ToList();
        var activeCards = await db.CrdCards
            .Where(c => memberNos.Contains(c.MemberNo)
                && c.CardStatus == LoyaltyConst.CardStatus.Approve
                && (c.CardActiveDate == null || c.CardActiveDate != tDateStr)
                && (c.EffDateEnd == null || string.Compare(c.EffDateEnd, tDateStr) >= 0))
            .OrderByDescending(c => c.ApproveDTimeUTC)
            .ToListAsync();
        var cardMap = activeCards.GroupBy(c => c.MemberNo).ToDictionary(g => g.Key, g => g.First());

        var giftedThisYear = (await db.CrdCardTransactions.AsNoTracking()
            .Where(t => memberNos.Contains(t.MemberNo)
                && t.DealPointType == LoyaltyConst.DealPointType.BirthDay
                && t.CreateDTimeUTC.StartsWith(yearStr))
            .Select(t => t.MemberNo)
            .ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var dealers = (await db.MstDealerCps.AsNoTracking().ToListAsync())
            .GroupBy(d => d.DLCPCode)
            .ToDictionary(g => g.Key, g => g.First());

        var windowFrom = tDate.AddYears(-1).ToString("yyyy-MM-dd") + " 00:00:00";
        var windowTo = tDate.AddDays(-1).ToString("yyyy-MM-dd") + " 23:59:59";
        var svcTurns = await db.CrdCardTransactions.AsNoTracking()
            .Where(t => memberNos.Contains(t.MemberNo)
                && t.DealPointType == LoyaltyConst.DealPointType.Serviceturn
                && string.Compare(t.CreateDTimeUTC, windowFrom) >= 0
                && string.Compare(t.CreateDTimeUTC, windowTo) <= 0)
            .ToListAsync();

        var created = new List<object>();
        var skipped = new List<object>();

        foreach (var m in birthdayMembers)
        {
            if (giftedThisYear.Contains(m.MemberNo))
            {
                skipped.Add(new { m.MemberNo, Reason = "ALREADY_GIFTED_IN_YEAR" });
                continue;
            }
            if (!cardMap.TryGetValue(m.MemberNo, out var card))
            {
                skipped.Add(new { m.MemberNo, Reason = "NO_ELIGIBLE_ACTIVE_CARD" });
                continue;
            }
            if (!policyDtls.TryGetValue($"{policy.NetworkID}|{card.CardTypeUse}", out var dtl))
            {
                dtl = policyDtls.Values.FirstOrDefault(x => x.CardType == card.CardTypeUse);
            }
            if (dtl == null || dtl.Point <= 0)
            {
                skipped.Add(new { m.MemberNo, Reason = "NO_BIRTH_POLICY_POINT" });
                continue;
            }

            // Transaction.Birthday.cs:409-469 — chia đều theo TotalDealer (DISTINCT DLCode có SERVICETURN với FlagBirthPoints='1' ngoài HTV/SUPPORT),
            // làm tròn -3 (bội số 1000), phần dư gán cho DLCode lớn nhất (ORDER BY DLCode DESC)
            var eligibleDealers = svcTurns
                .Where(t => t.MemberNo == m.MemberNo
                    && !string.Equals(t.DLCode, "HTV", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(t.DLCode, "SUPPORT", StringComparison.OrdinalIgnoreCase)
                    && dealers.TryGetValue(t.DLCode, out var dlInfo) && dlInfo.FlagBirthPoints == "1")
                .Select(t => t.DLCode)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(code => code, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var allocations = new List<(string DLCode, double Point)>();
            if (eligibleDealers.Count > 0)
            {
                var totalDealer = eligibleDealers.Count;
                var eachPt = Math.Round(Math.Truncate(dtl.Point / totalDealer) / 1000.0, MidpointRounding.AwayFromZero) * 1000.0;
                var latestPt = totalDealer > 1 ? Math.Max(0, dtl.Point - eachPt * (totalDealer - 1)) : dtl.Point;
                for (int i = 0; i < totalDealer; i++)
                {
                    var pt = i == 0 ? latestPt : eachPt;
                    if (pt > 0)
                        allocations.Add((eligibleDealers[i], pt));
                }
            }
            else if (dealers.TryGetValue(m.DLCodeRegis, out var regDl) && regDl.FlagBirthPoints == "1")
            {
                allocations.Add((m.DLCodeRegis, dtl.Point));
            }
            else
            {
                skipped.Add(new { m.MemberNo, Reason = "NO_ELIGIBLE_BIRTH_DEALER" });
                continue;
            }

            double totalMemberPts = 0;
            double totalMemberAmt = 0;
            foreach (var (dlCode, pt) in allocations)
            {
                var amt = Math.Round(pt * unitMoney, 2);
                var refNo = $"BIRTH.{tDate:yyyyMMdd}.{m.MemberNo}.{dlCode}";
                var tx = new CrdCardTransactionEntity
                {
                    RefNo = refNo,
                    ProjectCode = "LOYALTY",
                    NetworkID = m.NetworkID,
                    OrgID = m.OrgID,
                    DLCode = dlCode,
                    MemberNo = m.MemberNo,
                    CardNo = card.CardNo,
                    CardSourceCode = card.CardSourceCode,
                    CardTypeUse = card.CardTypeUse,
                    CardTypeInit = card.CardTypeInit,
                    DealPointType = LoyaltyConst.DealPointType.BirthDay,
                    EffDateStart = card.EffDateStart ?? tDateStr,
                    EffDateEnd = card.EffDateEnd ?? tDate.AddYears(1).ToString("yyyy-MM-dd"),
                    PointChTotal = pt,
                    AmountChTotal = amt,
                    PointChTotalInit = pt,
                    AmountChTotalInit = amt,
                    PolicyCode = policy.BirthPolicyNo,
                    ParamCode = param?.ParamCode ?? "UNITPOINTTOMONEY",
                    ParamPointUnit = 1,
                    ParamAmountUnit = unitMoney,
                    FlagViewUI = "1",
                    FlagPoint = "1",
                    FlagAmount = "1",
                    FlagPr = "0",
                    FunctionName = "Crd_Member_PerformBirhday",
                    FunctionActionType = "ADD",
                    FunctionRemark = $"Tặng điểm sinh nhật ngày {tDateStr} (CS {policy.BirthPolicyNo})",
                    RefType = "Mst_BirthPolicy",
                    RefCode00 = policy.BirthPolicyNo,
                    CreateDTimeUTC = nowUtc,
                    CreateBy = actor,
                    LUDTimeUTC = nowUtc,
                    LUBy = actor,
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = actor,
                    PointExpiryDTime = LoyaltyConst.StdDateEndMonthOfNextYear(tDate)
                };
                db.CrdCardTransactions.Add(tx);
                totalMemberPts += pt;
                totalMemberAmt += amt;

                created.Add(new { tx.RefNo, tx.MemberNo, tx.DLCode, tx.CardNo, tx.PointChTotal, tx.AmountChTotal });
            }

            card.PointTotal = (card.PointTotal ?? 0) + totalMemberPts;
            card.PointAvail = (card.PointAvail ?? 0) + totalMemberPts;
            card.AmountTotal = (card.AmountTotal ?? 0) + totalMemberAmt;
            card.AmountAvail = (card.AmountAvail ?? 0) + totalMemberAmt;
            card.LUDTimeUTC = nowUtc;
            card.LUBy = actor;

            m.PointTotal = (m.PointTotal ?? 0) + totalMemberPts;
            m.PointAvail = (m.PointAvail ?? 0) + totalMemberPts;
            m.PointEnd = (m.PointEnd ?? 0) + totalMemberPts;
            m.AmountTotal = (m.AmountTotal ?? 0) + totalMemberAmt;
            m.AmountAvail = (m.AmountAvail ?? 0) + totalMemberAmt;
            m.AmountEnd = (m.AmountEnd ?? 0) + totalMemberAmt;
            m.LUDTimeUTC = nowUtc;
            m.LUBy = actor;
        }

        await db.SaveChangesAsync();
        return Ok(new
        {
            Success = true,
            Data = new
            {
                TDate = tDateStr,
                BirthPolicyNo = policy.BirthPolicyNo,
                ProcessedCount = created.Count,
                SkippedCount = skipped.Count,
                Lst_Created = created,
                Lst_Skipped = skipped
            }
        });
    }

    [HttpPost("/api/crd-member-perform-birthday/run-vc"), HttpPost("/CrdMemberPerformBirhday/PerformVCBirhday"),
     HttpPost("/CrdMemberPerformBirhday/WA_Crd_Member_PerformVCBirhday")]
    public async Task<IActionResult> PerformVCBirhday([FromBody] PerformBirthdayReq? req = null)
    {
        var r = req ?? new PerformBirthdayReq();
        if (!TryParseTDate(r.TDate, out var tDate))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Crd_Member_PerformVCBirhday, ErrorMessage = "TDate phải đúng định dạng yyyy-MM-dd." });

        var tDateStr = tDate.ToString("yyyy-MM-dd");
        var mmdd = tDate.ToString("MM-dd");
        var yearStr = tDate.Year.ToString(CultureInfo.InvariantCulture);
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var actor = string.IsNullOrWhiteSpace(r.UserCode) ? "admin@htv.vn" : r.UserCode.Trim();

        var policy = await db.MstBirthPolicies.AsNoTracking()
            .Where(p => p.FlagActive == "1" && p.FlagVoucher == "1"
                && string.Compare(p.EffDateStart, tDateStr) <= 0
                && string.Compare(tDateStr, p.EffDateEnd) <= 0)
            .OrderByDescending(p => p.EffDateStart)
            .FirstOrDefaultAsync();
        if (policy == null)
            return Ok(new { Success = true, Data = new { TDate = tDateStr, ProcessedCount = 0, Lst_Created = Array.Empty<object>(), Note = "Không có chính sách tặng voucher sinh nhật đang hiệu lực." } });

        var policyDtls = await db.MstBirthPolicyDtls.AsNoTracking()
            .Where(d => d.BirthPolicyNo == policy.BirthPolicyNo)
            .ToDictionaryAsync(d => $"{d.NetworkID}|{d.CardType}");

        var mq = db.CrdMembers.Where(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve);
        if (!string.IsNullOrWhiteSpace(r.MemberNo))
            mq = mq.Where(m => m.MemberNo == r.MemberNo.Trim());

        var birthdayMembers = (await mq.OrderBy(m => m.MemberNo).ToListAsync())
            .Where(m => !string.IsNullOrWhiteSpace(m.DateOfBirth) && m.DateOfBirth.Trim().Length >= 10 && m.DateOfBirth.Trim().Substring(5, 5) == mmdd)
            .ToList();

        var memberNos = birthdayMembers.Select(m => m.MemberNo).ToList();
        var activeCards = await db.CrdCards.AsNoTracking()
            .Where(c => memberNos.Contains(c.MemberNo)
                && c.CardStatus == LoyaltyConst.CardStatus.Approve
                && (c.EffDateEnd == null || string.Compare(c.EffDateEnd, tDateStr) >= 0)
                && (c.CardActiveDate == null || c.CardActiveDate != tDateStr))
            .OrderByDescending(c => c.ApproveDTimeUTC)
            .ToListAsync();
        var cardMap = activeCards.GroupBy(c => c.MemberNo).ToDictionary(g => g.Key, g => g.First());

        var giftedVcThisYear = (await db.CrdMemberVoucherTransactions.AsNoTracking()
            .Where(t => memberNos.Contains(t.MemberNo)
                && t.DealPointType == LoyaltyConst.DealPointType.VoucherTSN
                && t.CreateDate.StartsWith(yearStr))
            .Select(t => t.MemberNo)
            .ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var created = new List<object>();
        var skipped = new List<object>();

        foreach (var m in birthdayMembers)
        {
            if (giftedVcThisYear.Contains(m.MemberNo))
            {
                skipped.Add(new { m.MemberNo, Reason = "ALREADY_GIFTED_VC_IN_YEAR" });
                continue;
            }
            if (!cardMap.TryGetValue(m.MemberNo, out var card))
            {
                skipped.Add(new { m.MemberNo, Reason = "NO_ELIGIBLE_ACTIVE_CARD" });
                continue;
            }

            var rankKey = string.IsNullOrWhiteSpace(m.CardTypeInit) ? card.CardTypeInit : m.CardTypeInit;
            if (!policyDtls.TryGetValue($"{policy.NetworkID}|{rankKey}", out var dtl))
                dtl = policyDtls.Values.FirstOrDefault(x => x.CardType == rankKey);

            if (dtl == null || dtl.VoucherValue <= 0)
            {
                skipped.Add(new { m.MemberNo, Reason = "NO_BIRTH_POLICY_VOUCHER" });
                continue;
            }

            var vcNo = $"VCSN.{tDate:yyyyMMdd}.{m.MemberNo}";
            var expireDays = dtl.VoucherExpireDays > 0 ? (int)Math.Round(dtl.VoucherExpireDays) : 30;
            var expireDate = tDate.AddDays(expireDays).ToString("yyyy-MM-dd");

            var vcExist = await db.CrdMemberVouchers.FirstOrDefaultAsync(v => v.MemberNo == m.MemberNo && v.VoucherNo == vcNo);
            if (vcExist != null)
            {
                skipped.Add(new { m.MemberNo, Reason = "VOUCHER_NO_EXISTS" });
                continue;
            }

            var vc = new CrdMemberVoucherEntity
            {
                MemberNo = m.MemberNo,
                VoucherNo = vcNo,
                NetworkID = m.NetworkID,
                PointVCTotal = dtl.VoucherValue,
                PointActualVCTotal = dtl.VoucherValue,
                PointVCRemain = dtl.VoucherValue,
                PointActualVCRemain = dtl.VoucherValue,
                PointVCLimit = dtl.VoucherValue,
                PointExpireDate = expireDate,
                QtyUseVCLimit = 1,
                QtyUseVCRemain = 1,
                FlagActive = "1",
                CreateDTimeUTC = nowUtc,
                CreateBy = actor,
                LUDTimeUTC = nowUtc,
                LUBy = actor,
                LogLUDTimeUTC = nowUtc,
                LogLUBy = actor
            };
            db.CrdMemberVouchers.Add(vc);

            var newTotalVc = (m.PointVoucher ?? 0) + dtl.VoucherValue;
            var newActualVc = (m.PointActualVoucher ?? 0) + dtl.VoucherValue;
            m.PointVoucher = newTotalVc;
            m.PointActualVoucher = newActualVc;
            m.LUDTimeUTC = nowUtc;
            m.LUBy = actor;

            var vtx = new CrdMemberVoucherTransactionEntity
            {
                RefNo = vcNo,
                NetworkID = m.NetworkID,
                OrgID = m.OrgID,
                DLCode = "SUPPORT",
                MemberNo = m.MemberNo,
                CardNo = card.CardNo,
                CardTypeUse = card.CardTypeUse,
                CardTypeInit = rankKey,
                DealPointType = LoyaltyConst.DealPointType.VoucherTSN,
                PrmVoucherCode = policy.BirthPolicyNo,
                EffDateStart = tDateStr,
                EffDateEnd = expireDate,
                PointChTotal = dtl.VoucherValue,
                PointActualChTotal = dtl.VoucherValue,
                PointVCRemain = dtl.VoucherValue,
                PointActualVCRemain = dtl.VoucherValue,
                PointVCLimit = dtl.VoucherValue,
                PointExpiryDate = expireDate,
                PointVCMemberRemain = newTotalVc,
                PointActualVCMemberRM = newActualVc,
                QtyUseVCLimit = 1,
                QtyUseVCRemain = 1,
                RefCode00 = policy.BirthPolicyNo,
                CreateDate = tDateStr,
                CreateDTimeUTC = nowUtc,
                CreateBy = actor,
                LUDTimeUTC = nowUtc,
                LUBy = actor,
                LogLUDTimeUTC = nowUtc,
                LogLUBy = actor
            };
            db.CrdMemberVoucherTransactions.Add(vtx);

            created.Add(new
            {
                VoucherNo = vcNo,
                m.MemberNo,
                card.CardNo,
                CardTypeInit = rankKey,
                VoucherValue = dtl.VoucherValue,
                PointExpireDate = expireDate
            });
        }

        await db.SaveChangesAsync();
        return Ok(new
        {
            Success = true,
            Data = new
            {
                TDate = tDateStr,
                BirthPolicyNo = policy.BirthPolicyNo,
                ProcessedCount = created.Count,
                SkippedCount = skipped.Count,
                Lst_Created = created,
                Lst_Skipped = skipped
            }
        });
    }
}

public class PerformBirthdayReq
{
    public string? TDate { get; set; }
    public string? MemberNo { get; set; }
    public string? UserCode { get; set; }
}
