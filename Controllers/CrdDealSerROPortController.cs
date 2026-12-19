using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 CrdDealSerROController.cs, Crd_DealSerROController.cs &amp; Card.Deal.cs:468-15266
/// — Tra cứu báo giá RO, tính toán thử Calc (điểm tích, xét hạng, chiết khấu, lượt DV, voucher)
///   và quyết toán Add (lưu RO/Dtl/Voucher, sinh Crd_CardTransaction, Crd_MemberVoucherTransaction, Crd_MemberDiscountTransaction, nâng hạng thẻ).
/// </summary>
[Authorize]
public class CrdDealSerROController(AppDbContext db) : ControllerBase
{

    [HttpGet("/api/crd-deal-ser-ro/search"), HttpPost("/api/crd-deal-ser-ro/search"),
     HttpGet("/Crd_DealSerRO/Search"), HttpPost("/Crd_DealSerRO/Search"),
     HttpPost("/CrdDealSerRO/WA_Crd_DealSerRO_Get")]
    public async Task<IActionResult> Search([FromBody] DealSerRoSearchReq? body = null, [FromQuery] DealSerRoSearchReq? query = null)
    {
        var req = body ?? query ?? new DealSerRoSearchReq();
        var q = db.CrdDealSerRos.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.DealSerRONo))
            q = q.Where(x => x.DealSerRONo == req.DealSerRONo.Trim());
        if (!string.IsNullOrWhiteSpace(req.MemberNo))
            q = q.Where(x => x.MemberNo == req.MemberNo.Trim());
        if (!string.IsNullOrWhiteSpace(req.CardNo))
            q = q.Where(x => x.CardNo == req.CardNo.Trim());
        if (!string.IsNullOrWhiteSpace(req.DLCode))
            q = q.Where(x => x.DLCode == req.DLCode.Trim());
        if (!string.IsNullOrWhiteSpace(req.DealSerROStatus))
            q = q.Where(x => x.DealSerROStatus == req.DealSerROStatus.Trim());
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeUTCFrom))
        {
            var from = req.CreateDTimeUTCFrom.Trim().Length == 10 ? req.CreateDTimeUTCFrom.Trim() + " 00:00:00" : req.CreateDTimeUTCFrom.Trim();
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, from) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.CreateDTimeUTCTo))
        {
            var to = req.CreateDTimeUTCTo.Trim().Length == 10 ? req.CreateDTimeUTCTo.Trim() + " 23:59:59" : req.CreateDTimeUTCTo.Trim();
            q = q.Where(x => string.Compare(x.CreateDTimeUTC, to) <= 0);
        }

        var list = await q.OrderByDescending(x => x.CreateDTimeUTC).ThenBy(x => x.DealSerRONo).AsNoTracking().ToListAsync();
        var roNos = list.Select(x => x.DealSerRONo).ToList();
        var dtls = await db.CrdDealSerRoDtls.AsNoTracking()
            .Where(d => roNos.Contains(d.DealSerRONo))
            .OrderBy(d => d.DealSerRONo).ThenBy(d => d.ExpenseType)
            .ToListAsync();
        var vcs = await db.CrdDealSerRoVouchers.AsNoTracking()
            .Where(v => roNos.Contains(v.DealSerRONo))
            .OrderBy(v => v.DealSerRONo).ThenBy(v => v.VoucherNo)
            .ToListAsync();

        var summary = new
        {
            TotalROCount = list.Count,
            SumTotalAmountRO = Math.Round(list.Sum(x => x.TotalAmountRO ?? 0), 2),
            SumAmountUse = Math.Round(list.Sum(x => x.AmountUse ?? 0), 2),
            SumPointTotal = Math.Round(list.Sum(x => x.PointTotal ?? 0), 2),
            SumPointRankTotal = Math.Round(list.Sum(x => x.PointRankTotal ?? 0), 2),
            SumPointVoucher = Math.Round(list.Sum(x => x.PointVoucher ?? 0), 2),
            SumTotalDiscount = Math.Round(list.Sum(x => x.TotalDiscount ?? 0), 2)
        };

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Lst_Crd_DealSerRO = list,
                Lst_Crd_DealSerRODtl = dtls,
                Lst_Crd_DealSerROVoucher = vcs,
                MySummaryTable = summary
            }
        });
    }

    [HttpGet("/api/crd-deal-ser-ro/detail/{dealSerRoNo}"), HttpGet("/CrdDealSerRO/GetDetail/{dealSerRoNo}")]
    public async Task<IActionResult> GetDetail(string dealSerRoNo)
    {
        var no = (dealSerRoNo ?? "").Trim();
        var ro = await db.CrdDealSerRos.AsNoTracking().FirstOrDefaultAsync(x => x.DealSerRONo == no);
        if (ro == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealSerRO_CheckDB_Crd_DealSerRONotFound, ErrorMessage = $"Không tìm thấy RO '{no}'." });

        var dtls = await db.CrdDealSerRoDtls.AsNoTracking().Where(d => d.DealSerRONo == no).ToListAsync();
        var vcs = await db.CrdDealSerRoVouchers.AsNoTracking().Where(v => v.DealSerRONo == no).ToListAsync();

        var convVal = (ro.PolicyAmountUnit ?? 0) > 0 ? ro.PolicyAmountUnit!.Value : 100000.0;
        var convPt = (ro.PolicyPointUnit ?? 0) > 0 ? ro.PolicyPointUnit!.Value : 1.0;
        double policyDiscountRate = 0;
        if (!string.IsNullOrWhiteSpace(ro.PolicyCode) && !string.IsNullOrWhiteSpace(ro.CardType))
        {
            var discDtl = await db.MstPolicyMoneyToPointServiceDtls.AsNoTracking()
                .FirstOrDefaultAsync(x => x.PolicyCode == ro.PolicyCode && x.CardType == ro.CardType);
            policyDiscountRate = discDtl?.DiscountRate ?? 0;
        }

        var projectedDtls = dtls.Select(d =>
        {
            var amt = d.Amount ?? 0;
            var amtRate = d.AmountRate ?? 1.0;
            var linePoint = d.FlagPoint == "1"
                ? Math.Round((amt / convVal) * convPt * amtRate, 2)
                : 0.0;

            var amtForDc = d.AmountForDC ?? amt;
            var expDiscRate = d.DiscountRate ?? 0.0;
            double lineDiscount = 0.0;
            if (d.FlagDiscount == "1" && amtForDc > 0)
            {
                if (policyDiscountRate > 0)
                    lineDiscount = Math.Round(amtForDc * (expDiscRate / 100.0) * (policyDiscountRate / 100.0), 2);
                else if ((ro.TotalAmountForDC ?? 0) > 0 && (ro.TotalDiscount ?? 0) > 0)
                    lineDiscount = Math.Round((amtForDc / ro.TotalAmountForDC!.Value) * ro.TotalDiscount!.Value, 2);
                else
                    lineDiscount = Math.Round(amtForDc * (expDiscRate / 100.0), 2);
            }

            return new
            {
                d.DealSerRONo,
                d.ExpenseType,
                d.NetworkID,
                d.OrgID,
                d.PolicyExpenseTypeNo,
                d.Amount,
                d.FlagPoint,
                d.AmountRate,
                d.FlagDiscount,
                d.DiscountRate,
                d.AmountForDC,
                PointTotal = linePoint,
                DiscountAmount = lineDiscount,
                d.FunctionName,
                d.FunctionActionType,
                d.FunctionRemark,
                d.RefType,
                d.RefCode00,
                d.RefCode01,
                d.RefCode02,
                d.RefCode03,
                d.RefCode04,
                d.RefCode05,
                d.DealSerROStatusDtl,
                d.CreateDTimeUTC,
                d.CreateBy,
                d.LogLUDTimeUTC,
                d.LogLUBy
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Crd_DealSerRO = ro,
                Lst_Crd_DealSerRODtl = projectedDtls,
                Lst_Crd_DealSerROVoucher = vcs
            }
        });
    }

    private sealed class CalcContext
    {
        public string DealSerRONo { get; init; } = "";
        public string Today { get; init; } = "";
        public string NowUtc { get; init; } = "";
        public string Actor { get; init; } = "admin@htv.vn";
        public MstDealerCpEntity Dealer { get; init; } = null!;
        public CrdMemberEntity Member { get; init; } = null!;
        public CrdCardEntity Card { get; init; } = null!;
        public string CardTypeApply { get; init; } = "I";
        public MstPolicyMoneyToPointServiceEntity Policy { get; init; } = null!;
        public MstPolicyMoneyToPointServiceDtlEntity PolicyDtl { get; init; } = null!;
        public MstPolicyMoneyToPointServiceDtlEntity DiscountPolicyDtl { get; init; } = null!;
        public MstParamSysEntity Param { get; init; } = null!;
        public double UnitMoney { get; init; }
        public double TotalAmountRO { get; init; }
        public double AmountRO { get; init; }
        public double AmountUse { get; init; }
        public double AmountEndBefore { get; init; }
        public double PointTotal { get; init; }
        public double PointRankTotal { get; init; }
        public double QtyVisitChTotal { get; init; }
        public double TotalAmountForDC { get; init; }
        public double TotalDiscount { get; init; }
        public double PointVoucher { get; init; }
        public double PointActualVoucher { get; init; }
        public string CardTypeExpect { get; init; } = "I";
        public string FlagOnlyPoint { get; init; } = "0";
        public string FlagNoServiceTurn { get; init; } = "0";
        public string? FlagExceptionallyApplied { get; init; }
        public List<CrdDealSerRoDtlEntity> BuiltDtls { get; init; } = [];
        public List<(CrdDealSerRoVoucherEntity Link, CrdMemberVoucherEntity Voucher)> BuiltVouchers { get; init; } = [];
    }

    private async Task<(bool Ok, int StatusCode, string? ErrorCode, string? ErrorMessage, CalcContext? Ctx)> ValidateAndComputeAsync(DealSerRoActionReq req, bool isAdd)
    {
        var roNo = (req.DealSerRONo ?? "").Trim();
        if (string.IsNullOrEmpty(roNo))
            return (false, 400, isAdd ? LoyaltyErrors.WAS_Crd_DealSerRO_Add : LoyaltyErrors.WAS_Crd_DealSerRO_Calc, "DealSerRONo là bắt buộc.", null);

        if (isAdd)
        {
            var exists = await db.CrdDealSerRos.AsNoTracking().AnyAsync(x => x.DealSerRONo == roNo);
            if (exists)
                return (false, 400, LoyaltyErrors.Crd_DealSerRO_CheckDB_Crd_DealSerROExist, $"RO '{roNo}' đã tồn tại.", null);
        }

        var dlCode = (req.DLCode ?? "").Trim();
        var dealer = await db.MstDealerCps.AsNoTracking().FirstOrDefaultAsync(d => d.DLCPCode == dlCode);
        if (dealer == null)
            return (false, 400, LoyaltyErrors.Mst_DealerCP_CheckDB_DLNotFound, $"Không tìm thấy đại lý '{dlCode}'.", null);
        if (dealer.FlagActive != "1")
            return (false, 400, LoyaltyErrors.Mst_DealerCP_CheckDB_FlagActiveNotMatched, $"Đại lý '{dlCode}' đang ngưng hoạt động.", null);

        var memberNo = (req.MemberNo ?? "").Trim();
        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == memberNo);
        if (member == null)
            return (false, 404, LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, $"Không tìm thấy hội viên '{memberNo}'.", null);
        if (member.MemberStatus != LoyaltyConst.MemberStatus.Approve)
            return (false, 400, LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, $"Hội viên '{memberNo}' chưa ở trạng thái APPROVE.", null);

        if (!string.IsNullOrWhiteSpace(req.CarNo) && !string.Equals(req.CarNo.Trim(), member.CarNo, StringComparison.OrdinalIgnoreCase))
            return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_PlateNoOrVINNotMatchMember, $"Biển số xe '{req.CarNo.Trim()}' không khớp hội viên '{memberNo}'.", null);
        if (!string.IsNullOrWhiteSpace(req.VIN) && !string.Equals(req.VIN.Trim(), member.VIN, StringComparison.OrdinalIgnoreCase))
            return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_PlateNoOrVINNotMatchMember, $"Số khung VIN '{req.VIN.Trim()}' không khớp hội viên '{memberNo}'.", null);

        var cardNo = (req.CardNo ?? "").Trim();
        var card = string.IsNullOrEmpty(cardNo)
            ? await db.CrdCards.OrderByDescending(c => c.ApproveDTimeUTC).FirstOrDefaultAsync(c => c.MemberNo == memberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve)
            : await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == cardNo && c.MemberNo == memberNo);
        if (card == null)
            return (false, 404, LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, $"Không tìm thấy thẻ hội viên '{cardNo}'.", null);
        if (card.CardStatus != LoyaltyConst.CardStatus.Approve)
            return (false, 400, LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, $"Thẻ '{card.CardNo}' chưa ở trạng thái APPROVE.", null);

        var amountUse = req.AmountUse ?? 0;
        var amountEndBefore = card.AmountAvail ?? 0;
        if (amountUse < 0 || amountUse > amountEndBefore)
            return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_Input_InvalidAmountUse, $"AmountUse ({amountUse}) không hợp lệ hoặc vượt quá AmountAvail ({amountEndBefore}).", null);

        if (req.Lst_Crd_DealSerRODtl == null || req.Lst_Crd_DealSerRODtl.Count == 0)
            return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_Input_Crd_DealSerRODtlTblNotFound, "Danh sách chi tiết đối tượng thanh toán RO không được rỗng.", null);

        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var actor = string.IsNullOrWhiteSpace(req.UserCode) ? "admin@htv.vn" : req.UserCode.Trim();

        var isSpecialDealer = card.FlagExceptionally == "1"
            && await db.CrdCardDealerUseExceptions.AsNoTracking().AnyAsync(e => e.CardNo == card.CardNo && e.DealerCode == dlCode);
        var cardTypeApply = isSpecialDealer ? card.CardTypeUse : card.CardTypeInit;

        var policy = await db.MstPolicyMoneyToPointServices.AsNoTracking()
            .Where(p => p.FlagActive == "1" && string.Compare(p.EffDateStart, today) <= 0 && string.Compare(today, p.EffDateEnd) <= 0)
            .OrderByDescending(p => p.EffDateStart)
            .FirstOrDefaultAsync()
            ?? await db.MstPolicyMoneyToPointServices.AsNoTracking().FirstAsync();

        // CardTypeUse dùng cho tích điểm & lượt dịch vụ; CardTypeApply chỉ dùng cho chiết khấu & voucher (Card.Deal.cs:12994)
        var policyDtl = await db.MstPolicyMoneyToPointServiceDtls.AsNoTracking()
            .FirstOrDefaultAsync(d => d.PolicyCode == policy.PolicyCode && d.CardType == card.CardTypeUse && d.FlagActive == "1")
            ?? await db.MstPolicyMoneyToPointServiceDtls.AsNoTracking().FirstAsync(d => d.PolicyCode == policy.PolicyCode);
        var discountPolicyDtl = string.Equals(cardTypeApply, card.CardTypeUse, StringComparison.OrdinalIgnoreCase)
            ? policyDtl
            : (await db.MstPolicyMoneyToPointServiceDtls.AsNoTracking()
                .FirstOrDefaultAsync(d => d.PolicyCode == policy.PolicyCode && d.CardType == cardTypeApply && d.FlagActive == "1")
                ?? policyDtl);

        var param = await db.MstParamSyss.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ParamCode == "UNITPOINTTOMONEY" && p.FlagActive == "1")
            ?? new MstParamSysEntity { ParamCode = "UNITPOINTTOMONEY", NetworkID = "HTV", ParamValue = "1000", FlagActive = "1" };
        double unitMoney = 1000;
        if (double.TryParse(param.ParamValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedUnit) && parsedUnit > 0)
            unitMoney = parsedUnit;

        var expenseTypes = await db.MstExpenseTypes.AsNoTracking()
            .ToDictionaryAsync(e => e.ExpenseType);
        var policyExpenses = (await db.MstPolicyExpenseTypes.AsNoTracking()
            .Where(pe => pe.FlagActive == "1")
            .ToListAsync())
            .GroupBy(pe => pe.ExpenseType)
            .ToDictionary(g => g.Key, g => g.First());

        double totalAmountRo = 0;
        double amountRo = 0;
        double sumPointRank = 0;
        double sumPointTotal = 0;
        double sumAmountForDc = 0;
        double calcTotalDiscount = 0;
        bool eligibleServiceTurn = false;
        var builtDtls = new List<CrdDealSerRoDtlEntity>();

        foreach (var d in req.Lst_Crd_DealSerRODtl)
        {
            var expCode = (d.ExpenseType ?? "").Trim();
            if (!expenseTypes.TryGetValue(expCode, out var expMaster))
                return (false, 400, LoyaltyErrors.Mst_ExpenseType_CheckDB_ExpenseTypeNotFound, $"Không tìm thấy loại đối tượng '{expCode}'.", null);
            if (expMaster.FlagActive != "1")
                return (false, 400, LoyaltyErrors.Mst_ExpenseType_CheckDB_FlagActiveNotMatched, $"Đối tượng '{expCode}' đang ngưng hoạt động.", null);

            policyExpenses.TryGetValue(expCode, out var pe);
            var amt = Math.Max(0, d.Amount ?? 0);
            var flagPoint = d.FlagPoint ?? pe?.FlagPoint ?? "1";
            var flagPointRank = pe?.FlagPointRank ?? "1";
            var flagCountSvc = pe?.FlagCountService ?? "1";
            var flagDiscount = d.FlagDiscount ?? pe?.FlagDiscount ?? "0";
            var amtRate = d.AmountRate ?? pe?.AmountRate ?? 1.0;
            var expDiscRate = d.DiscountRate ?? pe?.DiscountRate ?? 0.0;
            var amtForDc = d.AmountForDC ?? amt;

            totalAmountRo += amt;

            var convVal = policyDtl.ConvertValue > 0 ? policyDtl.ConvertValue : 100000;
            var convPt = policyDtl.ConvertPoint > 0 ? policyDtl.ConvertPoint : 1;

            if (flagPoint == "1")
            {
                amountRo += amt;
                var rawPt = Math.Round((amt / convVal) * convPt * amtRate, 2);
                var maxAcc = pe?.MaxAccumulationPoint ?? 999999999;
                sumPointTotal += Math.Min(rawPt, maxAcc);
            }
            if (flagPointRank == "1")
            {
                var rawRankPt = Math.Round((amt / convVal) * convPt * amtRate, 2);
                var maxRank = pe?.MaxRankReviewPoint ?? 999999999;
                sumPointRank += Math.Min(rawRankPt, maxRank);
            }
            if (flagCountSvc == "1" && req.FlagNoServiceTurn != "1" && amt >= policyDtl.ValueRankCardType)
                eligibleServiceTurn = true;

            if (flagDiscount == "1" && amtForDc > 0)
            {
                sumAmountForDc += amtForDc;
                calcTotalDiscount += Math.Round(amtForDc * (expDiscRate / 100.0) * (discountPolicyDtl.DiscountRate / 100.0), 2);
            }

            builtDtls.Add(new CrdDealSerRoDtlEntity
            {
                DealSerRONo = roNo,
                ExpenseType = expCode,
                NetworkID = member.NetworkID,
                OrgID = member.OrgID,
                PolicyExpenseTypeNo = pe?.PolicyExpenseTypeNo ?? "PET2022",
                Amount = amt,
                FlagPoint = flagPoint,
                AmountRate = amtRate,
                FlagDiscount = flagDiscount,
                DiscountRate = expDiscRate,
                AmountForDC = amtForDc,
                FunctionName = isAdd ? "Crd_DealSerRO_Add" : "Crd_DealSerRO_Calc",
                FunctionActionType = "RO",
                FunctionRemark = $"Thanh toán {expCode}",
                RefType = "Crd_DealSerRO",
                RefCode00 = roNo,
                DealSerROStatusDtl = "FINISH",
                CreateDTimeUTC = nowUtc,
                CreateBy = actor,
                LogLUDTimeUTC = nowUtc,
                LogLUBy = actor
            });
        }

        var flagOnlyPoint = req.FlagOnlyPoint == "1" ? "1" : "0";
        var finalPointTotal = Math.Round(sumPointTotal, 2);
        var finalPointRankTotal = Math.Round(sumPointRank, 2);
        var finalQtyVisit = flagOnlyPoint == "1" || req.FlagNoServiceTurn == "1" || !eligibleServiceTurn ? 0 : 1;

        var finalDiscount = calcTotalDiscount;
        if (req.TotalDiscount.HasValue)
        {
            if (Math.Abs(req.TotalDiscount.Value - calcTotalDiscount) > 10)
                return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_InvalidTotalDiscount, $"TotalDiscount ({req.TotalDiscount.Value}) sai lệch quá 10đ so với hệ thống tính ({calcTotalDiscount}).", null);
            finalDiscount = req.TotalDiscount.Value;
        }

        if (isAdd && req.PointTotal.HasValue && Math.Abs(req.PointTotal.Value - finalPointTotal) > 0.5)
            return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_InvalidPointTotal, $"PointTotal ({req.PointTotal.Value}) không khớp hệ thống tính ({finalPointTotal}).", null);
        if (isAdd && req.PointRankTotal.HasValue && Math.Abs(req.PointRankTotal.Value - finalPointRankTotal) > 0.5)
            return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_InvalidPointTotalRank, $"PointRankTotal ({req.PointRankTotal.Value}) không khớp hệ thống tính ({finalPointRankTotal}).", null);

        // Kiểm tra voucher sử dụng
        double sumVcUse = 0;
        double sumVcActualUse = 0;
        var builtVouchers = new List<(CrdDealSerRoVoucherEntity Link, CrdMemberVoucherEntity Voucher)>();
        if (req.Lst_Crd_DealSerROVoucher != null && req.Lst_Crd_DealSerROVoucher.Count > 0)
        {
            var vcNos = req.Lst_Crd_DealSerROVoucher.Select(v => v.VoucherNo.Trim()).Distinct().ToList();
            var vcMap = await db.CrdMemberVouchers
                .Where(v => v.MemberNo == memberNo && vcNos.Contains(v.VoucherNo))
                .ToDictionaryAsync(v => $"{v.MemberNo}|{v.VoucherNo}");

            foreach (var vReq in req.Lst_Crd_DealSerROVoucher)
            {
                var vNo = (vReq.VoucherNo ?? "").Trim();
                if (!vcMap.TryGetValue($"{memberNo}|{vNo}", out var vc) || vc.FlagActive != "1")
                    return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_InvalidPointVoucher, $"Voucher '{vNo}' không tồn tại hoặc không còn hiệu lực.", null);

                var ptUse = vReq.PointVCUse ?? 0;
                var ptActual = vReq.PointActualVCUse ?? ptUse;
                if (ptUse <= 0 || ptUse > (vc.PointVCRemain ?? 0) || (vc.PointVCLimit.HasValue && vc.PointVCLimit.Value > 0 && ptUse > vc.PointVCLimit.Value))
                    return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_InvalidPointVoucher, $"Số điểm sử dụng voucher '{vNo}' không hợp lệ.", null);
                if (ptActual < 0 || ptActual > (vc.PointActualVCRemain ?? 0))
                    return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_InvalidPointVoucher, $"Điểm thực sử dụng voucher '{vNo}' vượt số dư.", null);

                sumVcUse += ptUse;
                sumVcActualUse += ptActual;
                builtVouchers.Add((new CrdDealSerRoVoucherEntity
                {
                    DealSerRONo = roNo,
                    VoucherNo = vNo,
                    NetworkID = member.NetworkID,
                    PointVCUse = ptUse,
                    PointActualVCUse = ptActual,
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = actor
                }, vc));
            }
        }

        if (req.PointVoucher.HasValue && Math.Abs(req.PointVoucher.Value - sumVcUse) > 0.01)
            return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_InvalidPointVoucher, $"Tổng PointVCUse ({sumVcUse}) không khớp PointVoucher ({req.PointVoucher.Value}).", null);
        if (req.PointActualVoucher.HasValue && Math.Abs(req.PointActualVoucher.Value - sumVcActualUse) > 0.01)
            return (false, 400, LoyaltyErrors.Crd_DealSerRO_Add_InvalidPointVoucher, $"Tổng PointActualVCUse ({sumVcActualUse}) không khớp PointActualVoucher ({req.PointActualVoucher.Value}).", null);

        // Dự kiến hạng sau giao dịch (quy tắc skip-N: I lên thẳng S nếu đủ điều kiện S trở lên)
        var newCardRankPt = (card.PointCardRank ?? 0) + finalPointRankTotal;
        var newCardVisits = (card.QtyVisitTotal ?? 0) + finalQtyVisit;
        var rankPolicies = await db.MstRankPolicies.AsNoTracking()
            .Where(r => r.FlagActive == "1")
            .OrderByDescending(r => r.Value)
            .ToListAsync();
        var currentRankObj = rankPolicies.FirstOrDefault(r => r.CardType == card.CardTypeInit);
        var currentOrder = currentRankObj?.Value ?? 1;
        var expectRank = card.CardTypeInit;

        foreach (var rp in rankPolicies)
        {
            if (rp.CardType == LoyaltyConst.CardType.N && card.CardTypeInit == LoyaltyConst.CardType.I)
                continue; // skip-N: từ I không lên N, lên thẳng S/G/P
            if (rp.Value > currentOrder && newCardRankPt >= rp.PointUpBegin && newCardVisits >= rp.QtyVisitUpBegin)
            {
                expectRank = rp.CardType;
                break;
            }
        }

        return (true, 200, null, null, new CalcContext
        {
            DealSerRONo = roNo,
            Today = today,
            NowUtc = nowUtc,
            Actor = actor,
            Dealer = dealer,
            Member = member,
            Card = card,
            CardTypeApply = cardTypeApply,
            Policy = policy,
            PolicyDtl = policyDtl,
            DiscountPolicyDtl = discountPolicyDtl,
            Param = param,
            UnitMoney = unitMoney,
            TotalAmountRO = Math.Round(totalAmountRo, 2),
            AmountRO = Math.Round(amountRo, 2),
            AmountUse = Math.Round(amountUse, 2),
            AmountEndBefore = Math.Round(amountEndBefore, 2),
            PointTotal = finalPointTotal,
            PointRankTotal = finalPointRankTotal,
            QtyVisitChTotal = finalQtyVisit,
            TotalAmountForDC = Math.Round(sumAmountForDc, 2),
            TotalDiscount = Math.Round(finalDiscount, 2),
            PointVoucher = Math.Round(sumVcUse, 2),
            PointActualVoucher = Math.Round(sumVcActualUse, 2),
            CardTypeExpect = expectRank,
            FlagOnlyPoint = flagOnlyPoint,
            FlagNoServiceTurn = req.FlagNoServiceTurn == "1" ? "1" : "0",
            FlagExceptionallyApplied = isSpecialDealer ? "1" : "0",
            BuiltDtls = builtDtls,
            BuiltVouchers = builtVouchers
        });
    }

    [HttpPost("/api/crd-deal-ser-ro/calc"), HttpPost("/Crd_DealSerRO/Calc"), HttpPost("/CrdDealSerRO/WA_Crd_DealSerRO_Calc")]
    public async Task<IActionResult> Calc([FromBody] DealSerRoActionReq req)
    {
        var check = await ValidateAndComputeAsync(req, isAdd: false);
        if (!check.Ok || check.Ctx == null)
            return StatusCode(check.StatusCode, new { Success = false, ErrorCode = check.ErrorCode, ErrorMessage = check.ErrorMessage });

        var c = check.Ctx;
        var amountGifted = Math.Round(c.PointTotal * c.UnitMoney, 2);
        var pointsUsed = c.UnitMoney > 0 ? Math.Round(c.AmountUse / c.UnitMoney, 2) : 0;
        var pointAfter = Math.Max(0, Math.Round((c.Card.PointAvail ?? 0) - pointsUsed + c.PointTotal, 2));
        var amountAfter = Math.Round(c.AmountEndBefore - c.AmountUse + amountGifted, 2);

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Crd_DealSerRO = new
                {
                    c.DealSerRONo,
                    c.Dealer.NetworkID,
                    c.Member.OrgID,
                    DLCode = c.Dealer.DLCPCode,
                    c.Member.MemberNo,
                    c.Card.CardNo,
                    DealPointType = LoyaltyConst.DealPointType.Consumption,
                    CardType = c.CardTypeApply,
                    c.CardTypeExpect,
                    c.Policy.PolicyCode,
                    c.Param.ParamCode,
                    c.TotalAmountRO,
                    c.AmountRO,
                    c.AmountUse,
                    AmountEnd = amountAfter,
                    AmountTotal = amountGifted,
                    c.PointTotal,
                    PointAvail = pointAfter,
                    PointEnd = pointAfter,
                    c.PointRankTotal,
                    PolicyPointUnit = c.PolicyDtl.ConvertPoint,
                    PolicyAmountUnit = c.PolicyDtl.ConvertValue,
                    ParamPointUnit = 1.0,
                    ParamAmountUnit = c.UnitMoney,
                    c.PointVoucher,
                    c.PointActualVoucher,
                    c.TotalDiscount,
                    c.TotalAmountForDC,
                    c.QtyVisitChTotal,
                    c.FlagOnlyPoint,
                    c.FlagNoServiceTurn
                },
                Lst_Crd_DealSerRODtl = c.BuiltDtls
            }
        });
    }

    [HttpPost("/api/crd-deal-ser-ro/add"), HttpPost("/Crd_DealSerRO/Add"), HttpPost("/CrdDealSerRO/WA_Crd_DealSerRO_Add")]
    public async Task<IActionResult> Add([FromBody] DealSerRoActionReq req)
    {
        var headerKey = Request?.Headers["Idempotency-Key"].FirstOrDefault();
        var idemKey = !string.IsNullOrWhiteSpace(req.IdempotencyKey)
            ? req.IdempotencyKey.Trim()
            : (!string.IsNullOrWhiteSpace(headerKey) ? headerKey.Trim() : null);

        if (!string.IsNullOrWhiteSpace(idemKey))
        {
            var dupRo = await db.CrdDealSerRos.AsNoTracking().FirstOrDefaultAsync(x => x.IdempotencyKey == idemKey);
            if (dupRo != null)
            {
                var dupDtls = await db.CrdDealSerRoDtls.AsNoTracking().Where(d => d.DealSerRONo == dupRo.DealSerRONo).ToListAsync();
                var dupVcs = await db.CrdDealSerRoVouchers.AsNoTracking().Where(v => v.DealSerRONo == dupRo.DealSerRONo).ToListAsync();
                return Ok(new
                {
                    Success = true,
                    IsDuplicateReplay = true,
                    Data = new
                    {
                        Crd_DealSerRO = dupRo,
                        Lst_Crd_DealSerRODtl = dupDtls,
                        Lst_Crd_DealSerROVoucher = dupVcs
                    }
                });
            }
        }

        var check = await ValidateAndComputeAsync(req, isAdd: true);
        if (!check.Ok || check.Ctx == null)
            return StatusCode(check.StatusCode, new { Success = false, ErrorCode = check.ErrorCode, ErrorMessage = check.ErrorMessage });

        var c = check.Ctx;
        var amountGifted = Math.Round(c.PointTotal * c.UnitMoney, 2);
        var pointsUsed = c.UnitMoney > 0 ? Math.Round(c.AmountUse / c.UnitMoney, 2) : 0;
        var pointAfter = Math.Max(0, Math.Round((c.Card.PointAvail ?? 0) - pointsUsed + c.PointTotal, 2));
        var amountAfter = Math.Round(c.AmountEndBefore - c.AmountUse + amountGifted, 2);

        var ro = new CrdDealSerRoEntity
        {
            DealSerRONo = c.DealSerRONo,
            NetworkID = c.Member.NetworkID,
            OrgID = c.Member.OrgID,
            DLCode = c.Dealer.DLCPCode,
            MemberNo = c.Member.MemberNo,
            CardNo = c.Card.CardNo,
            DealPointType = LoyaltyConst.DealPointType.Consumption,
            CardType = c.CardTypeApply,
            CardTypeExpect = c.CardTypeExpect,
            PolicyCode = c.Policy.PolicyCode,
            ParamCode = c.Param.ParamCode,
            TotalAmountRO = c.TotalAmountRO,
            AmountRO = c.AmountRO,
            AmountUse = c.AmountUse,
            AmountEnd = amountAfter,
            AmountTotal = amountGifted,
            PointTotal = c.PointTotal,
            PointAvail = pointAfter,
            PointEnd = pointAfter,
            PointRankTotal = c.PointRankTotal,
            PolicyPointUnit = c.PolicyDtl.ConvertPoint,
            PolicyAmountUnit = c.PolicyDtl.ConvertValue,
            ParamPointUnit = 1,
            ParamAmountUnit = c.UnitMoney,
            PointConsumptionPrm = 0,
            PointVoucher = c.PointVoucher,
            PointActualVoucher = c.PointActualVoucher,
            TotalDiscount = c.TotalDiscount,
            TotalAmountForDC = c.TotalAmountForDC,
            EffDateEnd = c.Card.EffDateEnd,
            DealSerROStatus = "FINISH",
            ApprovalStatus = "SETTLED",
            IdempotencyKey = idemKey,
            FlagOnlyPoint = c.FlagOnlyPoint,
            Remark = req.Remark?.Trim(),
            CreateDTimeUTC = c.NowUtc,
            CreateBy = c.Actor,
            LUDTimeUTC = c.NowUtc,
            LUBy = c.Actor,
            ApprDTimeUTC = c.NowUtc,
            ApprBy = c.Actor,
            LogLUDTimeUTC = c.NowUtc,
            LogLUBy = c.Actor,
            FlagNoServiceTurn = c.FlagNoServiceTurn
        };

        db.CrdDealSerRos.Add(ro);
        db.CrdDealSerRoDtls.AddRange(c.BuiltDtls);
        foreach (var (link, _) in c.BuiltVouchers)
            db.CrdDealSerRoVouchers.Add(link);

        // 1. Giao dịch POINTUSE (nếu AmountUse > 0) — PointChTotal = 0.0, AmountChTotal = -AmountUse (Card.Deal.cs:13254-13256)
        if (c.AmountUse > 0)
        {
            db.CrdCardTransactions.Add(new CrdCardTransactionEntity
            {
                RefNo = c.DealSerRONo,
                ProjectCode = "LOYALTY",
                NetworkID = c.Member.NetworkID,
                OrgID = c.Member.OrgID,
                DLCode = c.Dealer.DLCPCode,
                MemberNo = c.Member.MemberNo,
                CardNo = c.Card.CardNo,
                CardSourceCode = c.Card.CardSourceCode,
                CardTypeUse = c.Card.CardTypeUse,
                CardTypeInit = c.Card.CardTypeInit,
                DealPointType = LoyaltyConst.DealPointType.PointUse,
                EffDateStart = c.Card.EffDateStart ?? c.Today,
                EffDateEnd = c.Card.EffDateEnd ?? c.Today,
                PointChTotal = 0.0,
                AmountChTotal = -c.AmountUse,
                AmountAvailPrevious = c.AmountEndBefore,
                FlagViewUI = "1",
                FlagPoint = "0",
                FlagAmount = "1",
                FunctionName = "Crd_DealSerRO_Add",
                FunctionActionType = "ADD",
                FunctionRemark = $"Tiêu điểm trên RO {c.DealSerRONo}",
                RefType = "CRD_DEALSERRO",
                RefCode07 = c.DealSerRONo,
                CreateDTimeUTC = c.NowUtc,
                CreateBy = c.Actor,
                LUDTimeUTC = c.NowUtc,
                LUBy = c.Actor,
                LogLUDTimeUTC = c.NowUtc,
                LogLUBy = c.Actor
            });
        }

        // 2. Giao dịch CONSUMPTION (nếu PointTotal > 0) — PointExpiryDTime dùng StdDateEndMonthOfNextYear
        if (c.PointTotal > 0)
        {
            db.CrdCardTransactions.Add(new CrdCardTransactionEntity
            {
                RefNo = c.DealSerRONo,
                ProjectCode = "LOYALTY",
                NetworkID = c.Member.NetworkID,
                OrgID = c.Member.OrgID,
                DLCode = c.Dealer.DLCPCode,
                MemberNo = c.Member.MemberNo,
                CardNo = c.Card.CardNo,
                CardSourceCode = c.Card.CardSourceCode,
                CardTypeUse = c.Card.CardTypeUse,
                CardTypeInit = c.Card.CardTypeInit,
                DealPointType = LoyaltyConst.DealPointType.Consumption,
                EffDateStart = c.Card.EffDateStart ?? c.Today,
                EffDateEnd = c.Card.EffDateEnd ?? c.Today,
                PointChTotal = c.PointTotal,
                AmountChTotal = amountGifted,
                PointChRankTotal = 0,
                AmountRef = c.AmountRO,
                PolicyCode = c.Policy.PolicyCode,
                PolicyPointUnit = c.PolicyDtl.ConvertPoint,
                PolicyAmountUnit = c.PolicyDtl.ConvertValue,
                ParamCode = c.Param.ParamCode,
                ParamPointUnit = 1,
                ParamAmountUnit = c.UnitMoney,
                FlagViewUI = "1",
                FlagPoint = "1",
                FlagAmount = "1",
                FunctionName = "Crd_DealSerRO_Add",
                FunctionActionType = "ADD",
                FunctionRemark = $"Tích điểm dịch vụ RO {c.DealSerRONo}",
                RefType = "CRD_DEALSERRO",
                RefCode07 = c.DealSerRONo,
                CreateDTimeUTC = c.NowUtc,
                CreateBy = c.Actor,
                LUDTimeUTC = c.NowUtc,
                LUBy = c.Actor,
                LogLUDTimeUTC = c.NowUtc,
                LogLUBy = c.Actor,
                PointExpiryDTime = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow)
            });
        }

        // 2b. Giao dịch POINTINCREASE xét hạng riêng khi PointRankTotal > 0 (giữ dòng xét hạng khi FlagPoint="0" & FlagPointRank="1", không có ngày hết hạn)
        if (c.PointRankTotal > 0)
        {
            db.CrdCardTransactions.Add(new CrdCardTransactionEntity
            {
                RefNo = c.DealSerRONo,
                ProjectCode = "LOYALTY",
                NetworkID = c.Member.NetworkID,
                OrgID = c.Member.OrgID,
                DLCode = c.Dealer.DLCPCode,
                MemberNo = c.Member.MemberNo,
                CardNo = c.Card.CardNo,
                CardSourceCode = c.Card.CardSourceCode,
                CardTypeUse = c.Card.CardTypeUse,
                CardTypeInit = c.Card.CardTypeInit,
                DealPointType = LoyaltyConst.DealPointType.PointIncrease,
                EffDateStart = c.Card.EffDateStart ?? c.Today,
                EffDateEnd = c.Card.EffDateEnd ?? c.Today,
                PointChTotal = 0.0,
                AmountChTotal = 0.0,
                PointChRankTotal = c.PointRankTotal,
                AmountRef = c.AmountRO,
                PolicyCode = c.Policy.PolicyCode,
                PolicyPointUnit = c.PolicyDtl.ConvertPoint,
                PolicyAmountUnit = c.PolicyDtl.ConvertValue,
                ParamCode = c.Param.ParamCode,
                ParamPointUnit = 1,
                ParamAmountUnit = c.UnitMoney,
                FlagViewUI = "1",
                FlagPoint = "1",
                FlagAmount = "1",
                FunctionName = "Crd_DealSerRO_Add",
                FunctionActionType = "ADD",
                FunctionRemark = $"Tích điểm xét hạng RO {c.DealSerRONo}",
                RefType = "CRD_DEALSERRO",
                RefCode07 = c.DealSerRONo,
                CreateDTimeUTC = c.NowUtc,
                CreateBy = c.Actor,
                LUDTimeUTC = c.NowUtc,
                LUBy = c.Actor,
                LogLUDTimeUTC = c.NowUtc,
                LogLUBy = c.Actor,
                PointExpiryDTime = null
            });
        }

        // 3. Giao dịch SERVICETURN (nếu QtyVisitChTotal > 0) + auto-insert Map_QueryDealer_Member (Card.Deal.cs:14386)
        if (c.QtyVisitChTotal > 0)
        {
            db.CrdCardTransactions.Add(new CrdCardTransactionEntity
            {
                RefNo = c.DealSerRONo,
                ProjectCode = "LOYALTY",
                NetworkID = c.Member.NetworkID,
                OrgID = c.Member.OrgID,
                DLCode = c.Dealer.DLCPCode,
                MemberNo = c.Member.MemberNo,
                CardNo = c.Card.CardNo,
                CardSourceCode = c.Card.CardSourceCode,
                CardTypeUse = c.Card.CardTypeUse,
                CardTypeInit = c.Card.CardTypeInit,
                DealPointType = LoyaltyConst.DealPointType.Serviceturn,
                EffDateStart = c.Card.EffDateStart ?? c.Today,
                EffDateEnd = c.Card.EffDateEnd ?? c.Today,
                QtyVisitChTotal = c.QtyVisitChTotal,
                AmountRef = c.AmountRO,
                AmountAvailPrevious = c.AmountEndBefore,
                FlagViewUI = "1",
                FlagPoint = "0",
                FlagAmount = "0",
                FunctionName = "Crd_DealSerRO_Add",
                FunctionActionType = "SERVICETURN",
                FunctionRemark = $"Ghi nhận lượt dịch vụ RO {c.DealSerRONo}",
                RefType = "CRD_DEALSERRO",
                RefCode07 = c.DealSerRONo,
                CreateDTimeUTC = c.NowUtc,
                CreateBy = c.Actor,
                LUDTimeUTC = c.NowUtc,
                LUBy = c.Actor,
                LogLUDTimeUTC = c.NowUtc,
                LogLUBy = c.Actor
            });

            if (!await db.MapQueryDealerMembers.AnyAsync(mq => mq.MemberNo == c.Member.MemberNo && mq.DLCPCode == c.Dealer.DLCPCode))
            {
                db.MapQueryDealerMembers.Add(new MapQueryDealerMemberEntity
                {
                    DLCPCode = c.Dealer.DLCPCode,
                    MemberNo = c.Member.MemberNo,
                    NetworkID = c.Member.NetworkID,
                    QueryDate = c.Today,
                    Remark = null,
                    FlagActive = "1",
                    LogLUDTimeUTC = c.NowUtc,
                    LogLUBy = c.Actor
                });
            }
        }

        // 4. Sổ cái Voucher VOUCHERSD
        if (c.BuiltVouchers.Count > 0)
        {
            var memVcRemain = Math.Max(0, (c.Member.PointVoucher ?? 0) - c.PointVoucher);
            var memVcActualRemain = Math.Max(0, (c.Member.PointActualVoucher ?? 0) - c.PointActualVoucher);

            foreach (var (link, vc) in c.BuiltVouchers)
            {
                var ptUse = link.PointVCUse ?? 0;
                var ptActual = link.PointActualVCUse ?? 0;
                vc.PointVCRemain = Math.Max(0, (vc.PointVCRemain ?? 0) - ptUse);
                vc.PointActualVCRemain = Math.Max(0, (vc.PointActualVCRemain ?? 0) - ptActual);
                if (vc.QtyUseVCRemain.HasValue)
                    vc.QtyUseVCRemain = Math.Max(0, vc.QtyUseVCRemain.Value - 1);
                vc.LUDTimeUTC = c.NowUtc;
                vc.LUBy = c.Actor;

                db.CrdMemberVoucherTransactions.Add(new CrdMemberVoucherTransactionEntity
                {
                    RefNo = c.DealSerRONo,
                    NetworkID = c.Member.NetworkID,
                    OrgID = c.Member.OrgID,
                    DLCode = c.Dealer.DLCPCode,
                    MemberNo = c.Member.MemberNo,
                    CardNo = c.Card.CardNo,
                    CardTypeUse = c.Card.CardTypeUse,
                    CardTypeInit = c.Card.CardTypeInit,
                    DealPointType = LoyaltyConst.DealPointType.VoucherSD,
                    PrmVoucherCode = c.DealSerRONo,
                    EffDateStart = c.Card.EffDateStart ?? c.Today,
                    EffDateEnd = vc.PointExpireDate ?? c.Today,
                    PointChTotal = -ptUse,
                    PointActualChTotal = -ptActual,
                    PointVCRemain = vc.PointVCRemain,
                    PointActualVCRemain = vc.PointActualVCRemain,
                    PointVCLimit = vc.PointVCLimit,
                    PointExpiryDate = vc.PointExpireDate,
                    PointVCMemberRemain = memVcRemain,
                    PointActualVCMemberRM = memVcActualRemain,
                    PointVCRO = c.PointVoucher,
                    PointActualVCRO = c.PointActualVoucher,
                    QtyUseVCLimit = vc.QtyUseVCLimit,
                    QtyUseVCRemain = vc.QtyUseVCRemain,
                    RefCode00 = c.DealSerRONo,
                    RefCode01 = link.VoucherNo,
                    CreateDate = c.Today,
                    CreateDTimeUTC = c.NowUtc,
                    CreateBy = c.Actor,
                    LUDTimeUTC = c.NowUtc,
                    LUBy = c.Actor,
                    LogLUDTimeUTC = c.NowUtc,
                    LogLUBy = c.Actor
                });
            }
            c.Member.PointVoucher = memVcRemain;
            c.Member.PointActualVoucher = memVcActualRemain;
        }

        // 5. Giao dịch Chiết khấu DISCOUNTRO
        if (c.TotalDiscount > 0)
        {
            db.CrdMemberDiscountTransactions.Add(new CrdMemberDiscountTransactionEntity
            {
                RefNo = c.DealSerRONo,
                NetworkID = c.Member.NetworkID,
                OrgID = c.Member.OrgID,
                DLCode = c.Dealer.DLCPCode,
                MemberNo = c.Member.MemberNo,
                CardNo = c.Card.CardNo,
                CardTypeUse = c.Card.CardTypeUse,
                CardTypeInit = c.Card.CardTypeInit,
                CardTypeApply = c.CardTypeApply,
                DealPointType = LoyaltyConst.DealPointType.DiscountRO,
                PolicyCode = c.Policy.PolicyCode,
                PolicyDiscountRate = c.DiscountPolicyDtl.DiscountRate,
                DLCodeExceptionally = c.Member.DLCodeExceptionally,
                FlagExceptionally = c.FlagExceptionallyApplied,
                EffDateStart = c.Card.EffDateStart ?? c.Today,
                EffDateEnd = c.Card.EffDateEnd ?? c.Today,
                PointChTotal = c.TotalDiscount,
                AmountForDC = c.TotalAmountForDC,
                CreateDate = c.Today,
                RefCode00 = c.DealSerRONo,
                CreateDTimeUTC = c.NowUtc,
                CreateBy = c.Actor,
                LUDTimeUTC = c.NowUtc,
                LUBy = c.Actor,
                LogLUDTimeUTC = c.NowUtc,
                LogLUBy = c.Actor
            });
        }

        // 6. Cập nhật số dư thẻ & hội viên + xét nâng hạng nếu có (cộng dồn AmountChTotal gồm cả -AmountUse)
        var netAmountDelta = amountGifted - c.AmountUse;
        c.Card.PointTotal = (c.Card.PointTotal ?? 0) + c.PointTotal;
        c.Card.PointAvail = pointAfter;
        c.Card.AmountTotal = (c.Card.AmountTotal ?? 0) + netAmountDelta;
        c.Card.AmountAvail = amountAfter;
        c.Card.PointCardRank = (c.Card.PointCardRank ?? 0) + c.PointRankTotal;
        c.Card.QtyVisitTotal = (c.Card.QtyVisitTotal ?? 0) + c.QtyVisitChTotal;
        c.Card.QtyVisitAvail = (c.Card.QtyVisitAvail ?? 0) + c.QtyVisitChTotal;
        c.Card.TotalAmountPeriod = (c.Card.TotalAmountPeriod ?? 0) + c.AmountRO;
        c.Card.CardTypeInitExpect = c.CardTypeExpect;
        if (!string.Equals(c.CardTypeExpect, c.Card.CardTypeInit, StringComparison.OrdinalIgnoreCase))
        {
            var prevInit = c.Card.CardTypeInit;
            var prevUse = c.Card.CardTypeUse;
            var rankNo = $"CR-{c.DealSerRONo}";
            if (!await db.CrdCardRanks.AsNoTracking().AnyAsync(r => r.CardRankNo == rankNo))
            {
                db.CrdCardBefores.Add(new CrdCardBeforeEntity
                {
                    CardRankNo = rankNo, CardNo = c.Card.CardNo, NetworkID = c.Card.NetworkID, CardNoPrev = c.Card.CardNoPrev,
                    MemberNo = c.Member.MemberNo, CardSourceCode = c.Card.CardSourceCode, RankPolicyCode = c.Card.RankPolicyCode,
                    EffDateStart = c.Card.EffDateStart, EffDateEnd = c.Card.EffDateEnd,
                    PointAvail = c.Card.PointAvail, QtyVisitAvail = c.Card.QtyVisitAvail, PointCardRank = c.Card.PointCardRank,
                    CardTypeUse = prevUse, CardTypeInit = prevInit,
                    CardTypeUseExpect = c.CardTypeExpect, CardTypeInitExpect = c.CardTypeExpect,
                    CardStatus = c.Card.CardStatus,
                    CreateDTimeUTC = c.NowUtc, CreateBy = c.Actor, LUDTimeUTC = c.NowUtc, LUBy = c.Actor, LogLUDTimeUTC = c.NowUtc, LogLUBy = c.Actor
                });
            }

            c.Card.CardTypeInitPrev = prevInit;
            c.Card.CardTypeInit = c.CardTypeExpect;
            c.Card.RankActionType = LoyaltyConst.CardSourceCode.Up;
            c.Member.CardTypeInit = c.CardTypeExpect;
            if (LoyaltyConst.CardType.RankOrder.GetValueOrDefault(c.CardTypeExpect, 1) > LoyaltyConst.CardType.RankOrder.GetValueOrDefault(c.Card.CardTypeUse, 1))
            {
                c.Card.CardTypeUsePrev = prevUse;
                c.Card.CardTypeUse = c.CardTypeExpect;
                c.Member.CardTypeUse = c.CardTypeExpect;
            }
            var newEnd = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow);
            c.Card.EffDateStart = c.Today;
            c.Card.EffDateEnd = newEnd;
            c.Member.EffDateStart = c.Today;
            c.Member.EffDateEnd = newEnd;

            if (!await db.CrdCardRanks.AsNoTracking().AnyAsync(r => r.CardRankNo == rankNo))
            {
                db.CrdCardRanks.Add(new CrdCardRankEntity
                {
                    CardRankNo = rankNo, NetworkID = c.Card.NetworkID, OrgID = c.Member.OrgID,
                    RankPolicyCode = c.Card.RankPolicyCode ?? "RP2022", CardSourceCode = LoyaltyConst.CardSourceCode.Up,
                    DealPointType = LoyaltyConst.DealPointType.Loyalty, FunctionName = "Crd_DealSerRO_Add",
                    FunctionActionType = "UP", FunctionRemark = $"Nâng hạng inline RO {c.DealSerRONo}: {prevUse} -> {c.Card.CardTypeUse}",
                    RefType = "RO", RefCode00 = c.Card.CardNo, RefCode01 = c.DealSerRONo,
                    CreateDTimeUTC = c.NowUtc, CreateBy = c.Actor, LUDTimeUTC = c.NowUtc, LUBy = c.Actor, LogLUDTimeUTC = c.NowUtc, LogLUBy = c.Actor
                });
                db.CrdCardAfters.Add(new CrdCardAfterEntity
                {
                    CardRankNo = rankNo, CardNo = c.Card.CardNo, NetworkID = c.Card.NetworkID, CardNoPrev = c.Card.CardNoPrev,
                    MemberNo = c.Member.MemberNo, CardSourceCode = LoyaltyConst.CardSourceCode.Up, RankPolicyCode = c.Card.RankPolicyCode,
                    EffDateStart = c.Card.EffDateStart, EffDateEnd = c.Card.EffDateEnd,
                    PointAvail = c.Card.PointAvail, QtyVisitAvail = c.Card.QtyVisitAvail, PointCardRank = c.Card.PointCardRank,
                    CardTypeUse = c.Card.CardTypeUse, CardTypeInit = c.Card.CardTypeInit,
                    CardTypeUseExpect = c.CardTypeExpect, CardTypeInitExpect = c.CardTypeExpect,
                    CardStatus = c.Card.CardStatus,
                    CreateDTimeUTC = c.NowUtc, CreateBy = c.Actor, LUDTimeUTC = c.NowUtc, LUBy = c.Actor, LogLUDTimeUTC = c.NowUtc, LogLUBy = c.Actor
                });
            }
        }
        c.Card.LUDTimeUTC = c.NowUtc;
        c.Card.LUBy = c.Actor;

        c.Member.PointTotal = (c.Member.PointTotal ?? 0) + c.PointTotal;
        c.Member.PointAvail = pointAfter;
        c.Member.PointEnd = pointAfter;
        c.Member.AmountTotal = (c.Member.AmountTotal ?? 0) + netAmountDelta;
        c.Member.AmountAvail = amountAfter;
        c.Member.AmountEnd = amountAfter;
        c.Member.PointCardRank = (c.Member.PointCardRank ?? 0) + c.PointRankTotal;
        c.Member.QtyVisitTotal = (c.Member.QtyVisitTotal ?? 0) + c.QtyVisitChTotal;
        c.Member.QtyVisitAvail = (c.Member.QtyVisitAvail ?? 0) + c.QtyVisitChTotal;
        c.Member.LUDTimeUTC = c.NowUtc;
        c.Member.LUBy = c.Actor;

        await db.SaveChangesAsync();
        return Ok(new
        {
            Success = true,
            Data = new
            {
                Crd_DealSerRO = ro,
                Lst_Crd_DealSerRODtl = c.BuiltDtls,
                Lst_Crd_DealSerROVoucher = c.BuiltVouchers.Select(x => x.Link).ToList()
            }
        });
    }
}

public class DealSerRoSearchReq
{
    public string? DealSerRONo { get; set; }
    public string? MemberNo { get; set; }
    public string? CardNo { get; set; }
    public string? DLCode { get; set; }
    public string? DealSerROStatus { get; set; }
    public string? CreateDTimeUTCFrom { get; set; }
    public string? CreateDTimeUTCTo { get; set; }
}

public class DealSerRoActionReq
{
    public string DealSerRONo { get; set; } = "";
    public string DLCode { get; set; } = "";
    public string MemberNo { get; set; } = "";
    public string? CardNo { get; set; }
    public string? CarNo { get; set; }
    public string? VIN { get; set; }
    public double? AmountUse { get; set; }
    public double? PointTotal { get; set; }
    public double? PointRankTotal { get; set; }
    public double? PointVoucher { get; set; }
    public double? PointActualVoucher { get; set; }
    public double? TotalDiscount { get; set; }
    public string? FlagOnlyPoint { get; set; }
    public string? FlagNoServiceTurn { get; set; }
    public string? Remark { get; set; }
    public string? UserCode { get; set; }
    public string? IdempotencyKey { get; set; }
    public List<DealSerRoDtlItemReq>? Lst_Crd_DealSerRODtl { get; set; }
    public List<DealSerRoVoucherItemReq>? Lst_Crd_DealSerROVoucher { get; set; }
}

public class DealSerRoDtlItemReq
{
    public string ExpenseType { get; set; } = "ROREPAIR";
    public double? Amount { get; set; }
    public string? FlagPoint { get; set; }
    public double? AmountRate { get; set; }
    public string? FlagDiscount { get; set; }
    public double? DiscountRate { get; set; }
    public double? AmountForDC { get; set; }
}

public class DealSerRoVoucherItemReq
{
    public string VoucherNo { get; set; } = "";
    public double? PointVCUse { get; set; }
    public double? PointActualVCUse { get; set; }
}
