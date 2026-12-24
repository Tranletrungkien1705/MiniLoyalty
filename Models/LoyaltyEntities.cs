using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniLoyalty.Models;

/// <summary>
/// Hằng số nghiệp vụ Loyalty port 1:1 từ 12.Dev.Common/idn.Loyalty.Constants/Const.Main.BE.cs
/// </summary>
public static class LoyaltyConst
{
    public static class CardType
    {
        public const string I = "I"; // Thành viên (khởi tạo)
        public const string N = "N"; // Thường / New
        public const string S = "S"; // Bạc (Silver)
        public const string G = "G"; // Vàng (Gold)
        public const string P = "P"; // Bạch kim (Platinum)

        public static readonly string[] Valid = [I, N, S, G, P];
        public static readonly Dictionary<string, int> RankOrder = new(StringComparer.OrdinalIgnoreCase)
        {
            [I] = 1, [N] = 2, [S] = 3, [G] = 4, [P] = 5
        };
    }

    public static class CardSourceCode
    {
        public const string Down = "DOWN";
        public const string Keep = "KEEP";
        public const string New = "NEW";
        public const string ReNew = "RENEW";
        public const string Up = "UP";
    }

    public static class DealPointType
    {
        public const string Sales = "SALES";
        public const string Loyalty = "LOYALTY";
        public const string Introduction = "INTRODUCTION";
        public const string TransferBenefits = "TRANSFERBENIFITS"; // Giữ nguyên chính tả nguồn Const.Main.BE.cs:1534
        public const string BirthDay = "BIRTHDAY";
        public const string PrProgram = "PRPROGRAM";
        public const string PointIncrease = "POINTINCREASE";
        public const string PointUse = "POINTUSE";
        public const string Consumption = "CONSUMPTION";
        public const string Serviceturn = "SERVICETURN";
        public const string PointExpiry = "POINTEXPIRY";
        public const string Support = "SUPPORT";
        public const string KMBH = "KMBH";
        public const string VoucherXM = "VOUCHERXM";
        public const string VoucherSD = "VOUCHERSD";
        public const string DiscountRO = "DISCOUNTRO";
        public const string VoucherTSN = "VOUCHERTSN";
    }

    public static class RegisStatus
    {
        public const string Pending = "PENDING";
        public const string Approve1 = "APPROVE1";
        public const string Approve2 = "APPROVE2";
        public const string Finish = "FINISH";
        public const string Cancel = "CANCEL";
    }

    public static class MemberStatus
    {
        public const string Pending = "PENDING";
        public const string Approve = "APPROVE";
        public const string Cancel = "CANCEL";
    }

    public static class CardStatus
    {
        public const string Pending = "PENDING";
        public const string Approve = "APPROVE";
        public const string Cancel = "CANCEL";
    }

    public static class SourceRegisType
    {
        public const string Offline = "OFF";
        public const string Online = "ON";
        public static readonly string[] Valid = [Offline, Online];
    }

    public static class PurchaseType
    {
        public const string BuyAdd = "BUYADD";
        public const string BuyNew = "BUYNEW";
        public const string BuyUsed = "BUYUSED";
        public const string Exchange = "EXCHANGE";
        public static readonly string[] Valid = [BuyAdd, BuyNew, BuyUsed, Exchange];
    }

    public static class RegisterStatus
    {
        public const string Pending = "PENDING";
        public const string Approve = "APPROVE";
        public const string InsertMQ = "INSERTMQ";
        public const string Cancel = "CANCEL";
        public const string Finish = "FINISH";
        public const string Error = "ERROR";
        public static readonly string[] Valid = [Pending, Approve, InsertMQ, Cancel, Finish, Error];
    }

    public static class RequestStatus
    {
        public const string Pending = "PENDING";
        public const string Approve = "APPROVE";
        public const string Finish = "FINISH";
        public const string Cancel = "CANCEL";
        public static readonly string[] Valid = [Pending, Approve, Finish, Cancel];
    }

    public static class RequestType
    {
        public const string ChangeInfo = "CHANGEINFO";
        public const string CancelMember = "CANCELMEMBER";
        public const string CancelMemberNotQuery = "CANCELMEMBERNOTQUERY";
        public static readonly string[] Valid = [ChangeInfo, CancelMember, CancelMemberNotQuery];
    }

    public static class ReqMemberRegisterStatus
    {
        public const string Pending = "PENDING";
        public const string Approve = "APPROVE";
        public const string Finish = "FINISH";
        public const string Cancel = "CANCEL";
        public const string Reject = "REJECT";
        public static readonly string[] Valid = [Pending, Approve, Finish, Cancel, Reject];
    }

    public static class PrmStatus
    {
        public const string Pending = "PENDING";
        public const string Approve = "APPROVE";
        public const string Finish = "FINISH";
        public const string Cancel = "CANCEL";
        public const string Error = "ERROR";
        public static readonly string[] Valid = [Pending, Approve, Finish, Cancel, Error];
    }

    public static class DateTimeSpecial
    {
        public const string DateMin = "1900-01-01";
        public const string DateMax = "2100-01-01";
    }

    /// <summary>
    /// Mapping trạng thái hội viên → cm_FlagShow theo Card.cs:11484-11490
    /// APPROVE -> 1 (Active), CANCEL -> 0 (Inactive), PENDING -> -1 (None/Mới đăng ký)
    /// </summary>
    public static int FlagShow(string? status) => (status ?? "").Trim().ToUpperInvariant() switch
    {
        MemberStatus.Approve => 1,
        MemberStatus.Cancel => 0,
        _ => -1
    };

    /// <summary>
    /// Công thức tính ngày hết hạn kỳ xét hạng port 1:1 từ idn.Loyalty.Utils/Utils.cs:199 (StdDateEndMonthOfNextYear):
    /// Lấy ngày đầu tháng của EffDateStart, cộng 1 năm, cộng 1 tháng, trừ 1 ngày → ngày cuối tháng của năm sau.
    /// VD: 2026-08-15 → 2027-08-31.
    /// </summary>
    public static string StdDateEndMonthOfNextYear(DateTime dt)
    {
        var firstDay = new DateTime(dt.Year, dt.Month, 1);
        return firstDay.AddYears(1).AddMonths(1).AddDays(-1).ToString("yyyy-MM-dd");
    }

    public static string? StdDateEndMonthOfNextYear(string? dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr)) return null;
        return DateTime.TryParse(dateStr, out var dt) ? StdDateEndMonthOfNextYear(dt) : null;
    }
}

/// <summary>
/// Mã lỗi chuẩn port 1:1 từ Error.Loyalty.cs, Error.Loyalty.1.cs, Error.DMS.Chain.cs
/// </summary>
public static class LoyaltyErrors
{
    // Crd_Member_CheckDB
    public const string Crd_Member_CheckDB_MemberNotFound = "ErridnLoyalty.Crd_Member_CheckDB_MemberNotFound";
    public const string Crd_Member_CheckDB_MemberExist = "ErridnLoyalty.Crd_Member_CheckDB_MemberExist";
    public const string Crd_Member_CheckDB_RegisStatusNotMatched = "ErridnLoyalty.Crd_Member_CheckDB_RegisStatusNotMatched";
    public const string Crd_Member_CheckDB_MemberStatusNotMatched = "ErridnLoyalty.Crd_Member_CheckDB_MemberStatusNotMatched";

    // Crd_Member_SaveX
    public const string Crd_Member_SaveX_InvalidMemberNo = "ErridnLoyalty.Crd_Member_SaveX_InvalidMemberNo";
    public const string Crd_Member_SaveX_InvalidRegisStatus = "ErridnLoyalty.Crd_Member_SaveX_InvalidRegisStatus";
    public const string Crd_Member_SaveX_InvalidOrgID = "ErridnLoyalty.Crd_Member_SaveX_InvalidOrgID";
    public const string Crd_Member_SaveX_InvalidSourceRegisType = "ErridnLoyalty.Crd_Member_SaveX_InvalidSourceRegisType";
    public const string Crd_Member_SaveX_InvalidVIN = "ErridnLoyalty.Crd_Member_SaveX_InvalidVIN";
    public const string Crd_Member_SaveX_CarNoExistedOtherMember = "ErridnLoyalty.Crd_Member_SaveX_CarNoExistedOtherMember";
    public const string Crd_Member_SaveX_CarNoExistedActiveMember = "ErridnLoyalty.Crd_Member_SaveX_CarNoExistedActiveMember";
    public const string Crd_Member_SaveX_VINExistedOtherMember = "ErridnLoyalty.Crd_Member_SaveX_VINExistedOtherMember";
    public const string Crd_Member_SaveX_VINExistedActiveMember = "ErridnLoyalty.Crd_Member_SaveX_VINExistedActiveMember";
    public const string Crd_Member_SaveX_InvalidValues = "ErridnLoyalty.Crd_Member_SaveX_InvalidValues";
    public const string Crd_Member_SaveX_IDCardNoIntroAndIDCardNoIsDuplicate = "ErridnLoyalty.Crd_Member_SaveX_IDCardNoIntroAndIDCardNoIsDuplicate";
    public const string Crd_Member_SaveX_InvalidMemberNoIntro = "ErridnLoyalty.Crd_Member_SaveX_InvalidMemberNoIntro";
    public const string Crd_Member_SaveX_RemarkNotAllowNull = "ErridnLoyalty.Crd_Member_SaveX_RemarkNotAllowNull";
    public const string Crd_Member_SaveX_InvalidPointVoucherNewCar = "ErridnLoyalty.Crd_Member_SaveX_InvalidPointVoucherNewCar";
    public const string Crd_Member_SaveX_InvalidCardType = "ErridnLoyalty.Crd_Member_SaveX_InvalidCardType";
    public const string Crd_Member_SaveX_InvalidPurchaseType = "ErridnLoyalty.Crd_Member_SaveX_InvalidPurchaseType";
    public const string Crd_Member_SaveX_MemberFilePathNotAllowNull = "ErridnLoyalty.Crd_Member_SaveX_MemberFilePathNotAllowNull";

    // Crd_Member_Delete / Cancel / Finish / GetByListVIN / AddAndApprByDMS
    public const string Crd_Member_Delete_InvalidMemberNo = "ErridnLoyalty.Crd_Member_Delete_InvalidMemberNo";
    public const string Crd_Member_CancelX_InvalidCardType = "ErridnLoyalty.Crd_Member_CancelX_InvalidCardType";
    public const string Crd_Member_FinishX_CardNoInvalid = "ErridnLoyalty.Crd_Member_FinishX_CardNoInvalid";
    public const string Crd_Member_GetByListVINX_Input_Crd_MemberTblNotFound = "ErridnLoyalty.Crd_Member_GetByListVINX_Input_Crd_MemberTblNotFound";
    public const string Crd_Member_GetByListVINX_Input_InvalidstrVIN = "ErridnLoyalty.Crd_Member_GetByListVINX_Input_InvalidstrVIN";
    public const string Crd_Member_AddAndApprByDMSX_InvalidDLCodeRegis = "ErridnLoyalty.Crd_Member_AddAndApprByDMSX_InvalidDLCodeRegis";
    public const string Crd_Member_AddAndApprByDMSX_ExistCarInfo = "ErridnLoyalty.Crd_Member_AddAndApprByDMSX_ExistCarInfo";
    public const string Crd_Member_AddAndApprByDMSX_InvalidVIN = "ErridnLoyalty.Crd_Member_AddAndApprByDMSX_InvalidVIN";
    public const string Crd_Member_AddAndApprByDMSX_InvalidMemberActiveDate = "ErridnLoyalty.Crd_Member_AddAndApprByDMSX_InvalidMemberActiveDate";

    // Mst_NNT
    public const string Mst_NNT_CheckDB_NNTNotFound = "ErridnLoyalty.Mst_NNT_CheckDB_NNTNotFound";
    public const string Mst_NNT_CheckDB_NNTExist = "ErridnLoyalty.Mst_NNT_CheckDB_NNTExist";
    public const string Mst_NNT_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_NNT_CheckDB_FlagActiveNotMatched";
    public const string Mst_NNT_CheckDB_StatusNotMatched = "ErridnLoyalty.Mst_NNT_CheckDB_StatusNotMatched";
    public const string Mst_NNT_CheckDB_RegisterStatusNotMatched = "ErridnLoyalty.Mst_NNT_CheckDB_RegisterStatusNotMatched";
    public const string Mst_NNT_Create_InvalidMST = "ErridnLoyalty.Mst_NNT_Create_InvalidNNTCode";
    public const string Mst_NNT_Create_InvalidNNTFullName = "ErridnLoyalty.Mst_NNT_Create_InvalidNNTFullName";
    public const string Mst_NNT_Create_InvalidNNTAddress = "ErridnLoyalty.Mst_NNT_Create_InvalidNNTAddress";
    public const string Mst_NNT_Create_InvalidPresentBy = "ErridnLoyalty.Mst_NNT_Create_InvalidPresentBy";
    public const string Mst_NNT_Create_InvalidNNTPosition = "ErridnLoyalty.Mst_NNT_Create_InvalidNNTPosition";
    public const string Mst_NNT_Create_InvalidContactName = "ErridnLoyalty.Mst_NNT_Create_InvalidContactName";
    public const string Mst_NNT_Create_InvalidContactPhone = "ErridnLoyalty.Mst_NNT_Create_InvalidContactPhone";
    public const string Mst_NNT_Create_InvalidContactEmail = "ErridnLoyalty.Mst_NNT_CMst_NNT_Create_InvalidContactEmailreate_Invalid";
    public const string Mst_NNT_Create_InvalidTotalNetworkID = "ErridnLoyalty.Mst_NNT_Create_InvalidTotalNetworkID";
    public const string Mst_NNT_Update_InvalidNNTFullName = "ErridnLoyalty.Mst_NNT_Update_InvalidNNTFullName";
    public const string Mst_NNT_Update_InvalidNNTAddress = "ErridnLoyalty.Mst_NNT_Update_InvalidNNTAddress";
    public const string Mst_NNT_Update_InvalidPresentBy = "ErridnLoyalty.Mst_NNT_Update_InvalidPresentBy";
    public const string Mst_NNT_Update_InvalidNNTPosition = "ErridnLoyalty.Mst_NNT_Update_InvalidNNTPosition";
    public const string Mst_NNT_Update_InvalidContactName = "ErridnLoyalty.Mst_NNT_Update_InvalidContactName";
    public const string Mst_NNT_Update_InvalidContactPhone = "ErridnLoyalty.Mst_NNT_Update_InvalidContactPhone";
    public const string Mst_NNT_Update_InvalidContactEmail = "ErridnLoyalty.Mst_NNT_CMst_NNT_Update_InvalidContactEmailreate_Invalid";

    // Crd_Card (Wave 2: Crd_CardController.cs + Card.cs)
    public const string Crd_Card_CheckDB_CardNotFound = "ErridnLoyalty.Crd_Card_CheckDB_CardNotFound";
    public const string Crd_Card_CheckDB_CardExist = "ErridnLoyalty.Crd_Card_CheckDB_CardExist";
    public const string Crd_Card_CheckDB_CardStatusNotMatched = "ErridnLoyalty.Crd_Card_CheckDB_CardStatusNotMatched";
    public const string Crd_Card_CheckDB_InvalidEffDateStartAfterSysDate = "ErridnLoyalty.Crd_Card_CheckDB_InvalidEffDateStartAfterSysDate";
    public const string Crd_Card_CheckDB_InvalidEffDateEndBeforeSysDate = "ErridnLoyalty.Crd_Card_CheckDB_InvalidEffDateEndBeforeSysDate";
    public const string Crd_Card_AddX_InvalidCardNo = "ErridnLoyalty.Crd_Card_AddX_InvalidCardNo";
    public const string Crd_Card_InvalidMemberNo = "invalid_MemberNo";
    public const string Crd_Card_InvalidCardNo = "invalid_CardNo";
    public const string Crd_Card_RequestException_CardDealerUseExceptionTblNotFound = "ErridnLoyalty.Crd_Card_RequestException_CardDealerUseExceptionTblNotFound";
    public const string Crd_Card_RequestException_CardDealerUseExceptionTblInvalid = "ErridnLoyalty.Crd_Card_RequestException_CardDealerUseExceptionTblInvalid";
    public const string Crd_Card_RequestException_ExistedCardNoException = "ErridnLoyalty.Crd_Card_RequestException_ExistedCardNoException";
    public const string Crd_Card_ApprException_CardNoExceptionInvalid = "ErridnLoyalty.Crd_Card_ApprException_CardNoExceptionInvalid";
    public const string Crd_Card_ApprException_CardNoActiveInvalid = "ErridnLoyalty.Crd_Card_ApprException_CardNoActiveInvalid";

    // Crd_CardRank (Wave 2: Crd_CardRankController.cs + CardRank.cs)
    public const string Crd_CardRank_CheckDB_CardRankNotFound = "ErridnLoyalty.Crd_CardRank_CheckDB_CardRankNotFound";
    public const string Crd_CardRank_CheckDB_CardRankExist = "ErridnLoyalty.Crd_CardRank_CheckDB_CardRankExist";
    public const string Crd_CardRank_Add_Input_InvalidValue = "ErridnLoyalty.Crd_CardRank_Add_Input_InvalidValue";
    public const string Crd_Card_RankKeep_Input_Crd_CardTblNotFound = "ErridnLoyalty.Crd_Card_RankKeep_Input_Crd_CardTblNotFound";
    public const string Crd_Card_RankKeep_Input_InvalidIEffDateEndBeforeSysDate = "ErridnLoyalty.Crd_Card_RankKeep_Input_InvalidIEffDateEndBeforeSysDate";
    public const string Crd_Card_RankDown_Input_Crd_CardTblNotFound = "ErridnLoyalty.Crd_Card_RankDown_Input_Crd_CardTblNotFound";
    public const string Crd_Card_RankDown_Input_InvalidIEffDateEndBeforeSysDate = "ErridnLoyalty.Crd_Card_RankDown_Input_InvalidIEffDateEndBeforeSysDate";
    public const string Crd_CardRankPolicy_Perform_InvalidRankCardTypeUse = "ErridnLoyalty.Crd_CardRankPolicy_Perform_InvalidRankCardTypeUse";

    // Crd_CardTransaction (Wave 2)
    public const string Crd_CardTransaction_InvalidDealPointType = "ErridnLoyalty.Crd_CardTransaction_InvalidDealPointType";
    public const string Crd_CardTransaction_InsufficientPoint = "ErridnLoyalty.Crd_CardTransaction_InsufficientPoint";
    public const string Crd_CardTransaction_InvalidAmountOrPoint = "ErridnLoyalty.Crd_CardTransaction_InvalidAmountOrPoint";

    // Crd_MemberVoucher & Crd_MemberVoucherTransaction (Wave 3)
    public const string WAS_OSCarSv_Crd_MemberVoucher_Get = "ErridnLoyalty.WAS_OSCarSv_Crd_MemberVoucher_Get";
    public const string OSCarSv_Crd_MemberVoucher_Get = "ErridnLoyalty.OSCarSv_Crd_MemberVoucher_Get";
    public const string Crd_MemberVoucher_CheckDB_MemberVoucherNotFound = "ErridnLoyalty.Crd_MemberVoucher_CheckDB_MemberVoucherNotFound";
    public const string Crd_MemberVoucher_CheckDB_MemberVoucherExist = "ErridnLoyalty.Crd_MemberVoucher_CheckDB_MemberVoucherExist";
    public const string Crd_MemberVoucher_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Crd_MemberVoucher_CheckDB_FlagActiveNotMatched";
    public const string Crd_MemberVoucherTransaction_Perform_QtyChangeOverThreshold = "ErridnLoyalty.Crd_MemberVoucherTransaction_Perform_QtyChangeOverThreshold";
    public const string Crd_MemberVoucherTransaction_Perform_InvalidPointUseOrVoucherExpire = "ErridnLoyalty.Crd_MemberVoucherTransaction_Perform_InvalidPointUseOrVoucherExpire";
    public const string Crd_MemberVoucherTransaction_Perform_InvalidPointUseOrInvalidQtyUseOrVoucherExpire = "ErridnLoyalty.Crd_MemberVoucherTransaction_Perform_InvalidPointUseOrInvalidQtyUseOrVoucherExpire";
    public const string WAS_Crd_MemberVoucherTransaction_Get = "ErridnLoyalty.WAS_Crd_MemberVoucherTransaction_Get";
    public const string Crd_MemberVoucherTransaction_Get = "ErridnLoyalty.Crd_MemberVoucherTransaction_Get";
    public const string WAS_Crd_MemberVoucherTransaction_Rpt = "ErridnLoyalty.WAS_Crd_MemberVoucherTransaction_Rpt";
    public const string Crd_MemberVoucherTransaction_Rpt = "ErridnLoyalty.Crd_MemberVoucherTransaction_Rpt";

    // Crd_DealUsePromotion (Wave 3)
    public const string Crd_DealUsePromotion_CheckDB_DealUsePrmNoNotFound = "ErridnLoyalty.Crd_DealUsePromotion_CheckDB_DealUsePrmNoNotFound";
    public const string Crd_DealUsePromotion_CheckDB_DealUsePrmNoExist = "ErridnLoyalty.Crd_DealUsePromotion_CheckDB_DealUsePrmNoExist";
    public const string Crd_DealUsePromotion_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Crd_DealUsePromotion_CheckDB_FlagActiveNotMatched";
    public const string Crd_DealUsePromotion_SaveX_Input_Crd_DealUsePromotionDtlTblNotFound = "ErridnLoyalty.Crd_DealUsePromotion_SaveX_Input_Crd_DealUsePromotionDtlTblNotFound";
    public const string Crd_DealUsePromotion_Save = "ErridnLoyalty.Crd_DealUsePromotion_Save";
    public const string WAS_Crd_DealUsePromotion_Save = "ErridnLoyalty.WAS_Crd_DealUsePromotion_Save";
    public const string WAS_Crd_DealUsePromotion_Get = "ErridnLoyalty.WAS_Crd_DealUsePromotion_Get";
    public const string Crd_DealUsePromotion_Get = "ErridnLoyalty.Crd_DealUsePromotion_Get";
    public const string WAS_Crd_Card_GetForPromotion = "ErridnLoyalty.WAS_Crd_Card_GetForPromotion";
    public const string Crd_Card_GetForPromotion = "ErridnLoyalty.Crd_Card_GetForPromotion";
    public const string Crd_DealUsePromotion_Save_Input_InvalidQtyPrChTotal = "ErridnLoyalty.Crd_DealUsePromotion_Save_Input_InvalidQtyPrChTotal";
    public const string WAS_Crd_DealUsePromotion_GetForPromotion = "ErridnLoyalty.WAS_Crd_DealUsePromotion_GetForPromotion";
    public const string Crd_DealUsePromotion_GetForPromotion = "ErridnLoyalty.Crd_DealUsePromotion_GetForPromotion";
    public const string Crd_DealUsePromotion_Get_MemberNotFound = "ErridnLoyalty.Crd_DealUsePromotion_Get_MemberNotFound";
    public const string Crd_DealUsePromotion_Save_Input_QtyProgramOver = "ErridnLoyalty.Crd_DealUsePromotion_Save_Input_QtyProgramOver";
    public const string Crd_DealUsePromotion_Save_Input_QtyPrChTotalOver = "ErridnLoyalty.Crd_DealUsePromotion_Save_Input_QtyPrChTotalOver";
    public const string Mst_PromotionProgram_NotFound = "ErridnLoyalty.Mst_PromotionProgram_CheckDB_NotFound";
    public const string Mst_BirthPolicy_CheckDB_FlagShowNotMatched = "ErridnLoyalty.Mst_BirthPolicy_CheckDB_FlagShowNotMatched";

    // OS_Inos (Wave 3)
    public const string OS_Inos_Package_Get = "ErridnLoyalty.OS_Inos_Package_Get";
    public const string WAS_OS_Inos_Package_Get = "ErridnLoyalty.WAS_OS_Inos_Package_Get";
    public const string OS_Inos_Org_GetMyOrgList = "ErridnLoyalty.OS_Inos_Org_GetMyOrgList";
    public const string OS_Inos_Org_Create = "ErridnLoyalty.OS_Inos_Org_Create";
    public const string OS_Inos_OrgLicense_GetAndSave = "ErridnLoyalty.OS_Inos_OrgLicense_GetAndSave";
    public const string OS_Inos_OrgSolution_GetAndSave = "ErridnLoyalty.OS_Inos_OrgSolution_GetAndSave";
    public const string Inos_AccountService_SendEmailVerificationEmail = "ErridnLoyalty.Inos_AccountService_SendEmailVerificationEmail";
    public const string Inos_AccountService_VerifyEmail = "ErridnLoyalty.Inos_AccountService_VerifyEmail";
    public const string OS_Inos_User_Create = "ErridnLoyalty.OS_Inos_User_Create";
    public const string Inos_OrderService_GetDiscountCode = "ErridnLoyalty.Inos_OrderService_GetDiscountCode";
    public const string Inos_OrderService_CreateOrder = "ErridnLoyalty.Inos_OrderService_CreateOrder";
    public const string Inos_OrderService_CheckOrderStatus = "ErridnLoyalty.Inos_OrderService_CheckOrderStatus";

    // Rpt_PeriodSummary (Wave 4)
    public const string Rpt_PeriodSummary_NoData = "ErridnLoyalty.Rpt_PeriodSummary_NoData";
    public const string Rpt_PeriodSummaryDtl_Invalid = "invalid_Rpt_PeriodSummaryDtl";

    // Sys_User (Wave 4)
    public const string Sys_User_DuplicateUserCode = "ErridnLoyalty.Sys_User_CheckDB_UserCodeExist";
    public const string Sys_User_CheckDB_UserCodeExist = "ErridnLoyalty.Sys_User_CheckDB_UserCodeExist";
    public const string Sys_User_CheckDB_UserCodeNotFound = "ErridnLoyalty.Sys_User_CheckDB_UserCodeNotFound";
    public const string Sys_User_InvalidUserCode = "invalid_usercode";
    public const string Sys_User_InvalidEmail = "invalid_email";
    public const string Sys_User_InvalidDLCPCode = "invalid_DLCPCode";
    public const string Sys_User_NotFound = "ErridnLoyalty.Sys_User_CheckDB_UserCodeNotFound";

    // Crd_MemberChangeInfo (Wave 4)
    public const string Crd_MemberChangeInfo_CheckDB_NotFound = "ErridnLoyalty.Crd_MemberChangeInfo_CheckDB_Crd_MemberChangeInfoNotFound";
    public const string Crd_MemberChangeInfo_CheckDB_Exist = "ErridnLoyalty.Crd_MemberChangeInfo_CheckDB_Crd_MemberChangeInfoExist";
    public const string Crd_MemberChangeInfo_CheckDB_RequestStatusNotMatched = "ErridnLoyalty.Crd_MemberChangeInfo_CheckDB_RequestStatusNotMatched";
    public const string Crd_MemberChangeInfo_SaveX_InvalidMemberNo = "ErridnLoyalty.Crd_MemberChangeInfo_SaveX_InvalidMemberNo";
    public const string Crd_MemberChangeInfo_SaveX_InvalidDLCodeRequest = "ErridnLoyalty.Crd_MemberChangeInfo_SaveX_InvalidDLCodeRequest";
    public const string Crd_MemberChangeInfo_SaveX_InvalidRequestType = "ErridnLoyalty.Crd_MemberChangeInfo_SaveX_InvalidRequestType";
    public const string Crd_MemberChangeInfo_SaveX_InvalidRequestStatus = "ErridnLoyalty.Crd_MemberChangeInfo_SaveX_InvalidRequestStatus";
    public const string Crd_MemberChangeInfo_SaveX_Input_DtlNotFound = "ErridnLoyalty.Crd_MemberChangeInfo_SaveX_Input_Crd_MemberChangeInfoDtlTblNotFound";
    public const string Crd_MemberChangeInfo_Save_Input_DtlInvalid = "ErridnLoyalty.Crd_MemberChangeInfo_Save_Input_Crd_MemberChangeInfoDtlTblInvalid";
    public const string Crd_MemberColumnChange_CheckDB_NotFound = "ErridnLoyalty.Crd_MemberColumnChange_CheckDB_Crd_MemberColumnChangeNotFound";
    public const string Crd_MemberChangeInfo_FinishX_Input_DtlNotFound = "ErridnLoyalty.Crd_MemberChangeInfo_FinishX_Input_Crd_MemberChangeInfoDtlTblNotFound";

    // Mst_Customer (Wave 5: MstCustomerController.cs + Master.1.cs + Error.DMS.Chain.cs)
    public const string Mst_Customer_Save = "ErridnLoyalty.Mst_Customer_Save";
    public const string WAS_Mst_Customer_Save = "ErridnLoyalty.WAS_Mst_Customer_Save";
    public const string Mst_Customer_Get = "ErridnLoyalty.Mst_Customer_Get";
    public const string WAS_Mst_Customer_Get = "ErridnLoyalty.WAS_Mst_Customer_Get";
    public const string Mst_Customer_GetForOrder = "ErridnLoyalty.Mst_Customer_GetForOrder";
    public const string WAS_Mst_Customer_GetForOrder = "ErridnLoyalty.WAS_Mst_Customer_GetForOrder";
    public const string Mst_Customer_CheckDB_CustomerNotFound = "ErridnLoyalty.Mst_Customer_CheckDB_CustomerNotFound";
    public const string Mst_Customer_CheckDB_CustomerExist = "ErridnLoyalty.Mst_Customer_CheckDB_CustomerExist";
    public const string Mst_Customer_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Customer_CheckDB_FlagActiveNotMatched";
    public const string Mst_Customer_Create_InvalidCtmCode = "ErridnLoyalty.Mst_Customer_Create_InvalidCtmCode";
    public const string Mst_Customer_Create_InvalidCtmName = "ErridnLoyalty.Mst_Customer_Create_InvalidCtmName";
    public const string Mst_Customer_Save_Input_Mst_CustomerTblNotFound = "ErridnLoyalty.Mst_Customer_Save_Input_Mst_CustomerTblNotFound";

    // Mst_CustomerGroup (Wave 5: MstCustomerGroupController.cs + Master.1.cs + Error.DMS.Chain.cs)
    public const string Mst_CustomerGroup_Save = "ErridnLoyalty.Mst_CustomerGroup_Save";
    public const string WAS_Mst_CustomerGroup_Save = "ErridnLoyalty.WAS_Mst_CustomerGroup_Save";
    public const string Mst_CustomerGroup_Get = "ErridnLoyalty.Mst_CustomerGroup_Get";
    public const string WAS_Mst_CustomerGroup_Get = "ErridnLoyalty.WAS_Mst_CustomerGroup_Get";
    public const string Mst_CustomerGroup_CheckDB_OrganNotFound = "ErrProductCenter.Mst_CustomerGroup_CheckDB_OrganNotFound";
    public const string Mst_CustomerGroup_CheckDB_OrganExist = "ErrProductCenter.Mst_CustomerGroup_CheckDB_OrganExist";
    public const string Mst_CustomerGroup_CheckDB_FlagActiveNotMatched = "ErrProductCenter.Mst_CustomerGroup_CheckDB_FlagActiveNotMatched";
    public const string Mst_CustomerGroup_Create_InvalidOrgID = "ErrProductCenter.Mst_CustomerGroup_Create_InvalidOrgID";
    public const string Mst_CustomerGroup_Create_InvalidOrganName = "ErrProductCenter.Mst_CustomerGroup_Create_InvalidOrganName";
    public const string Mst_CustomerGroup_Save_Input_Mst_CustomerGroupTblNotFound = "ErridnLoyalty.Mst_CustomerGroup_Save_Input_Mst_CustomerGroupTblNotFound";

    // Mst_CardType (Wave 5: MstCardTypeController.cs + Master.Loyalty.cs + Error.idN.TVAN.cs)
    public const string WAS_Mst_CardType_Get = "ErridnLoyalty.WAS_Mst_CardType_Get";
    public const string Mst_CardType_Get = "ErridnLoyalty.Mst_CardType_Get";
    public const string WAS_Mst_CardType_Create = "ErridnLoyalty.Mst_CardType_Create";
    public const string Mst_CardType_Create = "ErridnLoyalty.Mst_CardType_Create";
    public const string WAS_Mst_CardType_Update = "ErridnLoyalty.WAS_Mst_CardType_Update";
    public const string Mst_CardType_Update = "ErridnLoyalty.Mst_CardType_Update";
    public const string WAS_Mst_CardType_Delete = "ErridnLoyalty.WAS_Mst_CardType_Delete";
    public const string Mst_CardType_Delete = "ErridnLoyalty.Mst_CardType_Delete";
    public const string Mst_CardType_CheckDB_CardTypeNotFound = "ErridnLoyalty.ErridnLoyalty.Mst_CardType_CheckDB_CardTypeNotFound";
    public const string Mst_CardType_CheckDB_CardTypeExist = "ErridnLoyalty.Mst_CardType_CheckDB_CardTypeExist";
    public const string Mst_CardType_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_CardType_CheckDB_FlagActiveNotMatched";
    public const string Mst_CardType_Create_InvalidCardType = "ErridnLoyalty.Mst_CardType_Create_InvalidCardType";
    public const string Mst_CardType_Create_InvalidValue = "ErridnLoyalty.Mst_CardType_Create_InvalidValue";
    public const string Mst_CardType_Create_InvalidCardTypeName = "ErridnLoyalty.Mst_CardType_Create_InvalidCardTypeName";

    // Mst_DealerCP & Map_DealerCP_Org (Wave 6: Mst_DealerCPController.cs + Master.Loyalty.cs + Error.idN.TVAN.cs)
    public const string Mst_DealerCP_Create = "ErridnLoyalty.Mst_DealerCP_Create";
    public const string WAS_Mst_DealerCP_Create = "ErridnLoyalty.WAS_Mst_DealerCP_Create";
    public const string Mst_DealerCP_CheckDB_DLNotFound = "ErridnLoyalty.ErridnLoyalty.Mst_DealerCP_CheckDB_DLNotFound";
    public const string Mst_DealerCP_CheckDB_DLExist = "ErridnLoyalty.Mst_DealerCP_CheckDB_DLExist";
    public const string Mst_DealerCP_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_DealerCP_CheckDB_FlagActiveNotMatched";
    public const string Mst_DealerCP_Create_InvalidDLCPCode = "ErridnLoyalty.Mst_DealerCP_Create_InvalidDLCPCode";
    public const string WAS_Mst_DealerCP_Update = "ErridnLoyalty.WAS_Mst_DealerCP_Update";
    public const string Mst_DealerCP_Update = "ErridnLoyalty.Mst_DealerCP_Update";
    public const string WAS_Mst_DealerCP_Delete = "ErridnLoyalty.WAS_Mst_DealerCP_Delete";
    public const string Mst_DealerCP_Delete = "ErridnLoyalty.Mst_DealerCP_Delete";
    public const string Mst_DealerCP_Get = "ErridnLoyalty.Mst_DealerCP_Get";
    public const string WAS_Mst_DealerCP_Get = "ErridnLoyalty.WAS_Mst_DealerCP_Get";
    public const string Map_DealerCP_Org_Save = "ErridnLoyalty.Map_DealerCP_Org_Save";
    public const string Map_DealerCP_Org_Save_InputTblDtlNotFound = "ErridnLoyalty.Map_DealerCP_Org_Save_InputTblDtlNotFound";
    public const string Map_DealerCP_Org_Save_InvalidValue = "ErridnLoyalty.Map_DealerCP_Org_Save_InvalidValue";

    // Req_MemberRegister (Wave 6: ReqMemberRegisterController.cs + Member.cs + Error.Loyalty.Member.cs)
    public const string Req_MemberRegister_CheckDB_MemberRegisterNotFound = "ErridnLoyalty.Req_MemberRegister_CheckDB_MemberRegisterNotFound";
    public const string Req_MemberRegister_CheckDB_MemberRegisterExist = "ErridnLoyalty.Req_MemberRegister_CheckDB_MemberRegisterExist";
    public const string Req_MemberRegister_CheckDB_ReqMemberRegisterStatusNotMatched = "ErridnLoyalty.Req_MemberRegister_CheckDB_ReqMemberRegisterStatusNotMatched";
    public const string Req_MemberRegister_Save_InvalidReqMemberRegisterCodeSys = "ErridnLoyalty.Req_MemberRegister_Save_InvalidReqMemberRegisterCodeSys";
    public const string Req_MemberRegister_Save_InvalidReqMemberRegisterStatus = "ErridnLoyalty.Req_MemberRegister_Save_InvalidReqMemberRegisterStatus";
    public const string Req_MemberRegister_Appr_InvalidMemberExist = "ErridnLoyalty.Req_MemberRegister_Appr_InvalidMemberExist";
    public const string Req_MemberRegister_Appr_Input_AttachFileTblNotFound = "ErridnLoyalty.Req_MemberRegister_Appr_Input_Req_MemberRegisterAttachFileTblNotFound";
    public const string Req_MemberRegister_Cancel_InvalidRemark = "ErridnLoyalty.Req_MemberRegister_Cancel_InvalidRemark";
    public const string Req_MemberRegister_Reject_InvalidRemark = "ErridnLoyalty.Req_MemberRegister_Reject_InvalidRemark";

    // Prm_VoucherNewCar (Wave 6: Prm_VoucherNewCarController.cs + Promotion.cs + Promotion.Calc.cs + Error.Loyalty.1.cs)
    public const string Prm_VoucherNewCar_CheckDB_VoucherNewCarNotFound = "ErridnLoyalty.Prm_VoucherNewCar_CheckDB_VoucherNewCarNotFound";
    public const string Prm_VoucherNewCar_CheckDB_VoucherNewCarExist = "ErridnLoyalty.Prm_VoucherNewCar_CheckDB_VoucherNewCarExist";
    public const string Prm_VoucherNewCar_CheckDB_StatusNotMatched = "ErridnLoyalty.Prm_VoucherNewCar_CheckDB_StatusNotMatched";
    public const string Prm_VoucherNewCar_Save_InvalidPrmVoucherStatus = "ErridnLoyalty.Prm_VoucherNewCar_Save_InvalidPrmVoucherStatus";
    public const string Prm_VoucherNewCar_Save_InvalidPermission = "ErridnLoyalty.Prm_VoucherNewCar_Save_InvalidPermission";
    public const string Prm_VoucherNewCar_Save_InvalidPrmVoucherName = "ErridnLoyalty.Prm_VoucherNewCar_Save_InvalidPrmVoucherName";
    public const string Prm_VoucherNewCar_Save_InvalidEffDateStart = "ErridnLoyalty.Prm_VoucherNewCar_Save_InvalidEffDateStart";
    public const string Prm_VoucherNewCar_Save_InvalidEffDateEnd = "ErridnLoyalty.Prm_VoucherNewCar_Save_InvalidEffDateEnd";
    public const string Prm_VoucherNewCar_Save_InvalidEffDateStartBeforeEffSysDate = "ErridnLoyalty.Prm_VoucherNewCar_Save_InvalidEffDateStartBeforeEffSysDate";
    public const string Prm_VoucherNewCar_Save_InvalidEffDateStartBeforeEffDateStartPrevious = "ErridnLoyalty.Prm_VoucherNewCar_Save_InvalidEffDateStartBeforeEffDateStartPrevious";
    public const string Prm_VoucherNewCar_Save_InvalidDuplicateEffDateStart = "ErridnLoyalty.Prm_VoucherNewCar_Save_InvalidDuplicateEffDateStart";
    public const string Prm_VoucherNewCar_Save_InvalidEffDateStartBeforeEffDateEnd = "ErridnLoyalty.Prm_VoucherNewCar_Save_InvalidEffDateStartBeforeEffDateEnd";
    public const string PointUseLimitAllModelLimitMustLessThanPointVoucherAllModel = "ErridnLoyalty.PointUseLimitAllModelLimitMustLessThanPointVoucherAllModel";
    public const string Prm_VoucherNewCar_Save_Input_InvalidPointVoucher = "ErridnLoyalty.Prm_VoucherNewCar_Save_Input_InvalidPointVoucher";
    public const string Prm_VoucherNewCar_Save_Input_InvalidPointUseLimit = "ErridnLoyalty.Prm_VoucherNewCar_Save_Input_InvalidPointUseLimit";
    public const string Prm_VoucherNewCar_Save_PointUseLimitMustLessThanPointVoucher = "ErridnLoyalty.Prm_VoucherNewCar_Save_PointUseLimitMustLessThanPointVoucher";
    public const string Prm_VoucherNewCar_Finish_InvalidDuplicateEffDateStart = "ErridnLoyalty.Prm_VoucherNewCar_Finish_InvalidDuplicateEffDateStart";

    // Prm_CarRecommend (Wave 6: Prm_CarRecommendController.cs + Promotion.cs + Error.Loyalty.1.cs)
    public const string Prm_CarRecommend_CheckDB_CarNewNotFound = "ErridnLoyalty.Prm_CarRecommend_CheckDB_CarNewNotFound";
    public const string Prm_CarRecommend_CheckDB_StatusNotMatched = "ErridnLoyalty.Prm_CarRecommend_CheckDB_StatusNotMatched";
    public const string Prm_CarRecommend_Save_InvalidPRMCNStatus = "ErridnLoyalty.Prm_CarRecommend_Save_InvalidPRMCNStatus";
    public const string Prm_CarRecommend_Save_InvalidEffDateStartBeforeEffSysDate = "ErridnLoyalty.Prm_CarRecommend_Save_InvalidEffDateStartBeforeEffSysDate";
    public const string Prm_CarRecommend_Save_InvalidEffDateStartBeforeEffDateStartPrevious = "ErridnLoyalty.Prm_CarRecommend_Save_InvalidEffDateStartBeforeEffDateStartPrevious";
    public const string Prm_CarRecommend_Save_Input_InvalidValue = "ErridnLoyalty.Prm_CarRecommend_Save_Input_InvalidValue";

    // Prm_CarNew (Wave 6: Prm_CarNewController.cs + Promotion.cs + Error.Loyalty.1.cs)
    public const string Prm_CarNew_CheckDB_CarNewNotFound = "ErridnLoyalty.Prm_CarNew_CheckDB_CarNewNotFound";
    public const string Prm_CarNew_CheckDB_StatusNotMatched = "ErridnLoyalty.Prm_CarNew_CheckDB_StatusNotMatched";
    public const string Prm_CarNew_Save_InvalidPRMCNStatus = "ErridnLoyalty.Prm_CarNew_Save_InvalidPRMCNStatus";
    public const string Prm_CarNew_Save_InvalidEffDateStartBeforeEffSysDate = "ErridnLoyalty.Prm_CarNew_Save_InvalidEffDateStartBeforeEffSysDate";
    public const string Prm_CarNew_Save_InvalidEffDateStartBeforeEffDateStartPrevious = "ErridnLoyalty.Prm_CarNew_Save_InvalidEffDateStartBeforeEffDateStartPrevious";
    public const string Prm_CarNew_Save_Input_InvalidValue = "ErridnLoyalty.Prm_CarNew_Save_Input_InvalidValue";

    // Wave 7: CrdCardTransactionInCrease, CrdCardTransactionServiceTurn, CrdDealSerRO, CrdMemberColumnChange,
    // CrdMemberDiscountTransaction, CrdMemberPerformAddPoint, CrdMemberPerformBirhday
    public const string WAS_Crd_CardTransactionInCrease_Get = "ErridnLoyalty.WAS_Crd_CardTransactionInCrease_Get";
    public const string Crd_CardTransactionInCrease_Get = "ErridnLoyalty.Crd_CardTransactionInCrease_Get";
    public const string WAS_Crd_CardTransactionServiceTurn_Get = "ErridnLoyalty.WAS_Crd_CardTransactionServiceTurn_Get";
    public const string Crd_CardTransactionServiceTurn_Get = "ErridnLoyalty.Crd_CardTransactionServiceTurn_Get";

    public const string Crd_DealSerRO_CheckDB_Crd_DealSerRONotFound = "ErridnLoyalty.Crd_DealSerRO_CheckDB_Crd_DealSerRONotFound";
    public const string Crd_DealSerRO_CheckDB_Crd_DealSerROExist = "ErridnLoyalty.Crd_DealSerRO_CheckDB_Crd_DealSerROExist";
    public const string Crd_DealSerRO_CheckDB_DealSerROStatusNotMatched = "ErridnLoyalty.Crd_DealSerRO_CheckDB_DealSerROStatusNotMatched";
    public const string Crd_DealSerRO_Get = "ErridnLoyalty.Crd_DealSerRO_Get";
    public const string WAS_Crd_DealSerRO_Get = "ErridnLoyalty.WAS_Crd_DealSerRO_Get";
    public const string WAS_Crd_DealSerRO_Add = "ErridnLoyalty.WAS_Crd_DealSerRO_Add";
    public const string Crd_DealSerRO_Add = "ErridnLoyalty.Crd_DealSerRO_Add";
    public const string Crd_DealSerRO_Add_Input_Crd_DealSerRODtlTblNotFound = "ErridnLoyalty.Crd_DealSerRO_Add_Input_Crd_DealSerRODtlTblNotFound";
    public const string Crd_DealSerRO_Add_Input_InvalidAmountUse = "ErridnLoyalty.Crd_DealSerRO_Add_Input_InvalidAmountUse";
    public const string Crd_DealSerRO_Add_PlateNoOrVINNotMatchMember = "ErridnLoyalty.Crd_DealSerRO_Add_PlateNoOrVINNotMatchMember";
    public const string Crd_DealSerRO_Add_InvalidPointTotalRank = "ErridnLoyalty.Crd_DealSerRO_Add_InvalidPointTotalRank";
    public const string Crd_DealSerRO_Add_InvalidPointTotal = "ErridnLoyalty.Crd_DealSerRO_Add_InvalidPointTotal";
    public const string Crd_DealSerRO_Add_Input_Crd_DealSerROVoucherTblNotFound = "ErridnLoyalty.Crd_DealSerRO_Add_Input_Crd_DealSerROVoucherTblNotFound";
    public const string Crd_DealSerRO_Add_InvalidPointVoucher = "ErridnLoyalty.Crd_DealSerRO_Add_InvalidPointVoucher";
    public const string Crd_DealSerRO_Add_InvalidTotalDiscount = "ErridnLoyalty.Crd_DealSerRO_Add_InvalidTotalDiscount";
    public const string WAS_Crd_DealSerRO_Calc = "ErridnLoyalty.WAS_Crd_DealSerRO_Calc";
    public const string Crd_DealSerRO_Calc = "ErridnLoyalty.Crd_DealSerRO_Calc";
    public const string Mst_ExpenseType_CheckDB_ExpenseTypeNotFound = "ErridnLoyalty.Mst_ExpenseType_CheckDB_ExpenseTypeNotFound";
    public const string Mst_ExpenseType_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_ExpenseType_CheckDB_FlagActiveNotMatched";

    public const string Crd_MemberColumnChange_Get = "ErridnLoyalty.Crd_MemberColumnChange_Get";
    public const string WAS_Crd_MemberColumnChange_Get = "ErridnLoyalty.WAS_Crd_MemberColumnChange_Get";
    public const string Crd_MemberColumnChange_CheckDB_Crd_MemberColumnChangeExist = "ErridnLoyalty.Crd_MemberColumnChange_CheckDB_Crd_MemberColumnChangeExist";

    public const string Crd_MemberDiscountTransaction_Get = "ErridnLoyalty.Crd_MemberDiscountTransaction_Get";
    public const string WAS_Crd_MemberDiscountTransaction_Get = "ErridnLoyalty.WAS_Crd_MemberDiscountTransaction_Get";

    public const string Crd_Member_PerformBuyNewCar = "ErridnLoyalty.Crd_Member_PerformBuyNewCar";
    public const string WAS_Crd_Member_PerformBuyNewCar = "ErridnLoyalty.WAS_Crd_Member_PerformBuyNewCar";
    public const string WAS_Crd_Member_PerformBirhday = "ErridnLoyalty.WAS_Crd_Member_PerformBirhday";
    public const string Crd_Member_PerformBirhday = "ErridnLoyalty.Crd_Member_PerformBirhday";
    public const string Crd_Member_PerformVCBirhday = "ErridnLoyalty.Crd_Member_PerformVCBirhday";
    public const string WAS_Crd_Member_PerformVCBirhday = "ErridnLoyalty.WAS_Crd_Member_PerformVCBirhday";

    // Wave 8: Customer_DynamicField (Error.DMS.Chain.cs)
    public const string Customer_DynamicField_Get = "ErridnLoyalty.Customer_DynamicField_Get";
    public const string WAS_Customer_DynamicField_Get = "ErridnLoyalty.WAS_Customer_DynamicField_Get";
    public const string Customer_DynamicField_Save = "ErridnLoyalty.Customer_DynamicField_Save";
    public const string WAS_Customer_DynamicField_Save = "ErridnLoyalty.WAS_Customer_DynamicField_Save";
    public const string Customer_DynamicField_SaveX_Input_TblNotFound = "ErridnLoyalty.Customer_DynamicField_SaveX_Input_TblNotFound";
    public const string Customer_DynamicField_SaveX_Input_TblInvalid = "ErridnLoyalty.Customer_DynamicField_SaveX_Input_TblInvalid";
    public const string Customer_DynamicField_Create_InvalidOrgID = "ErridnLoyalty.Customer_DynamicField_Create_InvalidOrgID";
    public const string Customer_DynamicField_CheckDB_OrganNotFound = "ErridnLoyalty.Customer_DynamicField_CheckDB_OrganNotFound";

    // Wave 8: InvF_TempPrint & Mst_TempPrintType (Error.Loyalty.cs)
    public const string InvF_TempPrint_Get = "ErridnLoyalty.InvF_TempPrint_Get";
    public const string WAS_InvF_TempPrint_Get = "ErridnLoyalty.WAS_InvF_TempPrint_Get";
    public const string Mst_TempPrintType_Get = "ErridnLoyalty.Mst_TempPrintType_Get";
    public const string WAS_Mst_TempPrintType_Get = "ErridnLoyalty.WAS_Mst_TempPrintType_Get";

    // Wave 8: Map_DealerCP_Org (bổ sung Get từ Error.idN.TVAN.cs)
    public const string WAS_Map_DealerCP_Org_Get = "ErridnLoyalty.WAS_Map_DealerCP_Org_Get";
    public const string Map_DealerCP_Org_Get = "ErridnLoyalty.Map_DealerCP_Org_Get";

    // Wave 8: Map_DealerDiscount (Error.DMS.Chain.cs)
    public const string Map_DealerDiscount_Get = "ErridnLoyalty.Map_DealerDiscount_Get";
    public const string WAS_Map_DealerDiscount_Get = "ErridnLoyalty.WAS_Map_DealerDiscount_Get";

    // Wave 8: Map_QueryDealer_Member (Error.idN.TVAN.cs)
    public const string Map_QueryDealer_Member_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Map_QueryDealer_Member_CheckDB_FlagActiveNotMatched";
    public const string Map_QueryDealer_Member_CheckDB_DLExist = "ErridnLoyalty.Map_QueryDealer_Member_CheckDB_DLExist";
    public const string Map_QueryDealer_Member_CheckDB_DLNotFound = "ErridnLoyalty.Map_QueryDealer_Member_CheckDB_DLNotFound";
    public const string Map_QueryDealer_Member_Get = "ErridnLoyalty.Map_QueryDealer_Member_Get";
    public const string WAS_Map_QueryDealer_Member_Get = "ErridnLoyalty.WAS_Map_QueryDealer_Member_Get";
    public const string WAS_Map_QueryDealer_Member_Create = "ErridnLoyalty.WAS_Map_QueryDealer_Member_Create";
    public const string Map_QueryDealer_Member_Create = "ErridnLoyalty.Map_QueryDealer_Member_Create";
    public const string Map_QueryDealer_Member_Create_InvalidDLCPCode = "ErridnLoyalty.Map_QueryDealer_Member_Create_InvalidDLCPCode";
    public const string Map_QueryDealer_Member_Create_InvalidPhoneNo = "ErridnLoyalty.Map_QueryDealer_Member_Create_InvalidPhoneNo";

    // Wave 8: Map_UserInNotifyType & Mst_ManageNotify (Error.idN.InBrand.cs)
    public const string Map_UserInNotifyType_CheckDB_UserCodeNotFound = "ErridnLoyalty.Map_UserInNotifyType_CheckDB_UserCodeNotFound";
    public const string Map_UserInNotifyType_CheckDB_UserCodeExist = "ErridnLoyalty.Map_UserInNotifyType_CheckDB_UserCodeExist";
    public const string Map_UserInNotifyType_Get = "ErridnLoyalty.Map_UserInNotifyType_Get";
    public const string WAS_Map_UserInNotifyType_Get = "ErridnLoyalty.WAS_Map_UserInNotifyType_Get";
    public const string Map_UserInNotifyType_Save = "ErridnLoyalty.Map_UserInNotifyType_Save";
    public const string WAS_Map_UserInNotifyType_Save = "ErridnLoyalty.WAS_Map_UserInNotifyType_Save";
    public const string Map_UserInNotifyType_SaveX_Input_InvoiceTblNotFound = "ErridnLoyalty.Map_UserInNotifyType_SaveX_Input_InvoiceTblNotFound";
    public const string Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid = "ErridnLoyalty.Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid";
    public const string Mst_ManageNotify_CheckDB_UserCodeNotFound = "ErridnLoyalty.Mst_ManageNotify_CheckDB_UserCodeNotFound";
    public const string Mst_ManageNotify_CheckDB_UserCodeExist = "ErridnLoyalty.Mst_ManageNotify_CheckDB_OrganExist";
    public const string Mst_ManageNotify_Get = "ErridnLoyalty.Mst_ManageNotify_Get";
    public const string WAS_Mst_ManageNotify_Get = "ErridnLoyalty.WAS_Mst_ManageNotify_Get";
    public const string Mst_ManageNotify_Create = "ErridnLoyalty.Mst_ManageNotify_Create";
    public const string WAS_Mst_ManageNotify_Create = "ErridnLoyalty.WAS_Mst_ManageNotify_Create";
    public const string Mst_ManageNotify_Create_InvalidUserCode = "ErridnLoyalty.Mst_ManageNotify_Create_InvalidUserCode";
    public const string Mst_ManageNotify_Update = "ErridnLoyalty.Mst_ManageNotify_Update";
    public const string Mst_ManageNotify_Delete = "ErridnLoyalty.Mst_ManageNotify_Delete";

    // Wave 8: Mst_Agent (Error.DMS.Chain.cs)
    public const string Mst_Agent_CheckDB_AgentCodeNotFound = "ErridnLoyalty.Mst_Agent_CheckDB_AgentCodeNotFound";
    public const string Mst_Agent_CheckDB_AgentCodeExist = "ErridnLoyalty.Mst_Agent_CheckDB_AgentCodeExist";
    public const string Mst_Agent_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Agent_CheckDB_FlagActiveNotMatched";
    public const string Mst_Agent_Get = "ErridnLoyalty.Mst_Agent_Get";
    public const string WAS_Mst_Agent_Get = "ErridnLoyalty.WAS_Mst_Agent_Get";
    public const string Mst_Agent_Create = "ErridnLoyalty.Mst_Agent_Create";
    public const string WAS_Mst_Agent_Create = "ErridnLoyalty.WAS_Mst_Agent_Create";
    public const string Mst_Agent_Create_InvalidAgentCode = "ErridnLoyalty.Mst_Agent_Create_InvalidAgentCode";
    public const string Mst_Agent_Create_InvalidAgentName = "ErridnLoyalty.Mst_Agent_Create_InvalidAgentName";
    public const string Mst_Agent_Update = "ErridnLoyalty.Mst_Agent_Update";
    public const string WAS_Mst_Agent_Update = "ErridnLoyalty.WAS_Mst_Agent_Update";
    public const string Mst_Agent_Update_InvalidAgentName = "ErridnLoyalty.Mst_Agent_Update_InvalidAgentName";
    public const string Mst_Agent_Delete = "ErridnLoyalty.Mst_Agent_Delete";
    public const string WAS_Mst_Agent_Delete = "ErridnLoyalty.WAS_Mst_Agent_Delete";

    // Wave 8: Mst_Area (Error.DMS.Chain.cs)
    public const string Mst_Area_CheckDB_AreaNotFound = "ErridnLoyalty.Mst_Area_CheckDB_AreaNotFound";
    public const string Mst_Area_CheckDB_AreaExist = "ErridnLoyalty.Mst_Area_CheckDB_AreaExist";
    public const string Mst_Area_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Area_CheckDB_FlagActiveNotMatched";
    public const string Mst_Area_Get = "ErridnLoyalty.Mst_Area_Get";
    public const string WAS_Mst_Area_Get = "ErridnLoyalty.WAS_Mst_Area_Get";
    public const string Mst_Area_Save = "ErridnLoyalty.Mst_Area_Save";
    public const string WAS_Mst_Area_Save = "ErridnLoyalty.WAS_Mst_Area_Save";
    public const string Mst_Area_SaveX_Input_BrandTblNotFound = "ErridnLoyalty.Mst_Area_SaveX_Input_BrandTblNotFound";
    public const string Mst_Area_SaveX_Input_BrandTblInvalid = "ErridnLoyalty.Mst_Area_SaveX_Input_BrandTblInvalid";
    public const string Mst_Area_Create_InvalidOrgID = "ErridnLoyalty.Mst_Area_Create_InvalidOrgID";
    public const string Mst_Area_Create_InvalidAreaName = "ErridnLoyalty.Mst_Area_Create_InvalidAreaName";
    public const string Mst_Area_UpdateX_InvalidAreaName = "ErridnLoyalty.Mst_Area_UpdateX_InvalidAreaName";

    // Wave 9: Mst_BirthPolicy (Error.idN.TVAN.cs:1150-1174)
    public const string Mst_BirthPolicy_CheckDB_BirthPolicyNoNotFound = "ErridnLoyalty.Mst_BirthPolicy_CheckDB_BirthPolicyNoNotFound";
    public const string Mst_BirthPolicy_CheckDB_BirthPolicyNoExist = "ErridnLoyalty.Mst_BirthPolicy_CheckDB_BirthPolicyNoExist";
    public const string Mst_BirthPolicy_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_BirthPolicy_CheckDB_FlagActiveNotMatched";
    public const string Mst_BirthPolicy_SaveX_InvalidBirthPolicyNo = "ErridnLoyalty.Mst_BirthPolicy_SaveX_InvalidBirthPolicyNo";
    public const string Mst_BirthPolicy_SaveX_InvalidValue = "ErridnLoyalty.Mst_BirthPolicy_SaveX_InvalidValue";
    public const string Mst_BirthPolicy_SaveX_InvalidBirthPolicyName = "ErridnLoyalty.Mst_BirthPolicy_SaveX_InvalidBirthPolicyName";
    public const string Mst_BirthPolicy_SaveX_Input_Mst_BirthPolicyDtlTblNotFound = "ErridnLoyalty.Mst_BirthPolicy_SaveX_Input_Mst_BirthPolicyDtlTblNotFound";
    public const string Mst_BirthPolicy_Save = "ErridnLoyalty.Mst_BirthPolicy_Save";
    public const string WAS_Mst_BirthPolicy_Save = "ErridnLoyalty.WAS_Mst_BirthPolicy_Save";
    public const string Mst_BirthPolicy_SaveX_InvalidEffDateStart = "ErridnLoyalty.Mst_BirthPolicy_SaveX_InvalidEffDateStart";
    public const string Mst_BirthPolicy_SaveX_InvalidFlagPointVoucher = "ErridnLoyalty.Mst_BirthPolicy_SaveX_InvalidFlagPointVoucher";
    public const string WAS_Mst_BirthPolicy_Get = "ErridnLoyalty.WAS_Mst_BirthPolicy_Get";
    public const string Mst_BirthPolicy_Get = "ErridnLoyalty.Mst_BirthPolicy_Get";
    public const string Mst_BirthPolicy_Update = "ErridnLoyalty.Mst_BirthPolicy_Update";
    public const string WAS_Mst_BirthPolicy_Update = "ErridnLoyalty.WAS_Mst_BirthPolicy_Update";
    public const string Mst_BirthPolicy_UpdateX_InvalidEffDateStart = "ErridnLoyalty.Mst_BirthPolicy_UpdateX_InvalidEffDateStart";
    public const string Mst_BirthPolicy_UpdateX_InvalidBirthPolicyNo = "ErridnLoyalty.Mst_BirthPolicy_UpdateX_InvalidBirthPolicyNo";
    public const string Mst_BirthPolicy_UpdateX_InvalidValue = "ErridnLoyalty.Mst_BirthPolicy_UpdateX_InvalidValue";
    public const string Mst_BirthPolicy_UpdateX_InvalidBirthPolicyName = "ErridnLoyalty.Mst_BirthPolicy_UpdateX_InvalidBirthPolicyName";
    public const string Mst_BirthPolicy_UpdateX_Input_Mst_BirthPolicyDtlTblNotFound = "ErridnLoyalty.Mst_BirthPolicy_UpdateX_Input_Mst_BirthPolicyDtlTblNotFound";

    // Wave 9: Mst_CarBrand (Error.idN.TVAN.cs:985-1000)
    public const string Mst_CarBrand_Create_InvalidBrandCode = "ErridnLoyalty.Mst_CarBrand_Create_InvalidBrandCode";
    public const string Mst_CarBrand_Create = "ErridnLoyalty.Mst_CarBrand_Create";
    public const string WAS_Mst_CarBrand_Create = "ErridnLoyalty.Mst_CarBrand_Create";
    public const string Mst_CarBrand_CheckDB_BrandNotFound = "ErridnLoyalty.ErridnLoyalty.Mst_CarBrand_CheckDB_BrandNotFound";
    public const string Mst_CarBrand_CheckDB_BrandExist = "ErridnLoyalty.Mst_CarBrand_CheckDB_BrandExist";
    public const string Mst_CarBrand_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_CarBrand_CheckDB_FlagActiveNotMatched";
    public const string Mst_CarBrand_Update = "ErridnLoyalty.Mst_CarBrand_Update";
    public const string WAS_Mst_CarBrand_Update = "ErridnLoyalty.WAS_Mst_CarBrand_Update";
    public const string WAS_Mst_CarBrand_Delete = "ErridnLoyalty.WAS_Mst_CarBrand_Delete";
    public const string Mst_CarBrand_Delete = "ErridnLoyalty.Mst_CarBrand_Delete";
    public const string WAS_Mst_CarBrand_Get = "ErridnLoyalty.WAS_Mst_CarBrand_Get";
    public const string Mst_CarBrand_Get = "ErridnLoyalty.Mst_CarBrand_Get";

    // Wave 9: Mst_CarModel (Error.DMS.Chain.cs:650-671)
    public const string Mst_CarModel_CheckDB_CarModelNotFound = "ErridnLoyalty.Mst_CarModel_CheckDB_CarModelNotFound";
    public const string Mst_CarModel_CheckDB_CarModelExist = "ErridnLoyalty.Mst_CarModel_CheckDB_CarModelExist";
    public const string Mst_CarModel_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_CarModel_CheckDB_FlagActiveNotMatched";
    public const string Mst_CarModel_Get = "ErridnLoyalty.Mst_CarModel_Get";
    public const string WAS_Mst_CarModel_Get = "ErridnLoyalty.WAS_Mst_CarModel_Get";
    public const string Mst_CarModel_Create = "ErridnLoyalty.Mst_CarModel_Create";
    public const string WAS_Mst_CarModel_Create = "ErridnLoyalty.WAS_Mst_CarModel_Create";
    public const string Mst_CarModel_Create_InvalidModelCode = "ErridnLoyalty.Mst_CarModel_Create_InvalidModelCode";
    public const string Mst_CarModel_Create_InvalidModelName = "ErridnLoyalty.Mst_CarModel_Create_InvalidModelName";
    public const string Mst_CarModel_Update = "ErridnLoyalty.Mst_CarModel_Update";
    public const string WAS_Mst_CarModel_Update = "ErridnLoyalty.WAS_Mst_CarModel_Update";
    public const string Mst_CarModel_Update_InvalidModelName = "ErridnLoyalty.Mst_CarModel_Update_InvalidModelName";
    public const string Mst_CarModel_Delete = "ErridnLoyalty.Mst_CarModel_Delete";
    public const string WAS_Mst_CarModel_Delete = "ErridnLoyalty.WAS_Mst_CarModel_Delete";

    // Wave 9: Mst_CertificateGroup (Error.HRM.cs:1024-1033)
    public const string Mst_CertificateGroup_CheckDB_CertificateGroupCodeNotFound = "ErridnLoyalty.Mst_CertificateGroup_CheckDB_CertificateGroupCodeNotFound";
    public const string Mst_CertificateGroup_CheckDB_CertificateGroupCodeExist = "ErridnLoyalty.Mst_CertificateGroup_CheckDB_CertificateGroupCodeExist";
    public const string Mst_CertificateGroup_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_CertificateGroup_CheckDB_FlagActiveNotMatched";
    public const string Mst_CertificateGroup_Get = "ErridnLoyalty.Mst_CertificateGroup_Get";
    public const string WAS_Mst_CertificateGroup_Get = "ErridnLoyalty.WAS_Mst_CertificateGroup_Get";

    // Wave 9: Mst_ColumnConfig (Error.idN.InBrand.cs:933-963)
    public const string WAS_Mst_ColumnConfig_Get = "ErridNTVAN.WAS_Mst_ColumnConfig_Get";
    public const string Mst_ColumnConfig_Get = "ErridNTVAN.Mst_ColumnConfig_Get";
    public const string Mst_ColumnConfig_Create = "ErridNTVAN.Mst_ColumnConfig_Create";
    public const string Mst_ColumnConfig_Create_InvalidTableName = "ErridNTVAN.Mst_ColumnConfig_Create_InvalidTableName";
    public const string Mst_ColumnConfig_Create_InvalidColumnName = "ErridNTVAN.Mst_ColumnConfig_Create_InvalidColumnName";
    public const string Mst_ColumnConfig_Update = "ErridNTVAN.Mst_ColumnConfig_Update";
    public const string Mst_ColumnConfig_Update_InvalidTableName = "ErridNTVAN.Mst_ColumnConfig_Update_InvalidTableName";
    public const string Mst_ColumnConfig_Delete = "ErridNTVAN.Mst_ColumnConfig_Delete";
    public const string Mst_ColumnConfig_CheckDB_ColumnConfigNotFound = "ErridNTVAN.Mst_ColumnConfig_CheckDB_ColumnConfigNotFound";
    public const string Mst_ColumnConfig_CheckDB_ColumnConfigExist = "ErridNTVAN.Mst_ColumnConfig_CheckDB_ColumnConfigExist";
    public const string Mst_ColumnConfig_CheckDB_FlagActiveNotMatched = "ErridNTVAN.Mst_ColumnConfig_CheckDB_FlagActiveNotMatched";
    public const string WAS_Mst_ColumnConfig_Update = "ErridNTVAN.WAS_Mst_ColumnConfig_Update";

    // Wave 9: Mst_Country (Error.DMS.Chain.cs:1244-1274)
    public const string Mst_Country_CheckDB_CountryNotFound = "ErridnLoyalty.Mst_Country_CheckDB_CountryNotFound";
    public const string Mst_Country_CheckDB_CountryExist = "ErridnLoyalty.Mst_Country_CheckDB_CountryExist";
    public const string Mst_Country_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Country_CheckDB_FlagActiveNotMatched";
    public const string Mst_Country_Get = "ErridnLoyalty.Mst_Country_Get";
    public const string WAS_Mst_Country_Get = "ErridnLoyalty.WAS_Mst_Country_Get";
    public const string Mst_Country_Create = "ErridnLoyalty.Mst_Country_Create";
    public const string Mst_Country_Create_InvalidCountryCode = "ErridnLoyalty.Mst_Country_Create_InvalidCountryCode";
    public const string Mst_Country_Create_InvalidCountryName = "ErridnLoyalty.Mst_Country_Create_InvalidCountryName";
    public const string WAS_Mst_Country_Create = "ErridnLoyalty.WAS_Mst_Country_Create";
    public const string Mst_Country_Update = "ErridnLoyalty.Mst_Country_Update";
    public const string Mst_Country_Update_InvalidCountryName = "ErridnLoyalty.Mst_Country_Update_InvalidCountryName";
    public const string WAS_Mst_Country_Update = "ErridnLoyalty.WAS_Mst_Country_Update";
    public const string Mst_Country_Delete = "ErridnLoyalty.Mst_Country_Delete";
    public const string WAS_Mst_Country_Delete = "ErridnLoyalty.WAS_Mst_Country_Delete";

    // Wave 9: Mst_CustomerInArea (Error.idN.TVAN.cs:1557-1560)
    public const string Mst_CustomerInArea_SaveX_Input_BrandTblNotFound = "ErrProductCenter.Mst_CustomerInArea_SaveX_Input_BrandTblNotFound";
    public const string Mst_CustomerInArea_SaveX_Input_BrandTblInvalid = "ErrProductCenter.Mst_CustomerInArea_SaveX_Input_BrandTblInvalid";
    public const string WAS_Mst_CustomerInArea_Save = "ErrProductCenter.WAS_Mst_CustomerInArea_Save";
    public const string Mst_CustomerInArea_Save = "ErrProductCenter.Mst_CustomerInArea_Save";

    // Wave 9: Mst_CustomerInCustomerGroup (Error.DMS.Chain.cs:4497-4506)
    public const string WAS_Mst_CustomerInCustomerGroup_Get = "ErridnLoyalty.Mst_Area_CheckDB_AreaNotFound";
    public const string Mst_CustomerInCustomerGroup_CheckDB_AreaNotFound = "ErridnLoyalty.Mst_CustomerInCustomerGroup_CheckDB_AreaNotFound";
    public const string Mst_CustomerInCustomerGroup_CheckDB_AreaExist = "ErridnLoyalty.Mst_CustomerInCustomerGroup_CheckDB_AreaExist";
    public const string Mst_CustomerInCustomerGroup_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_CustomerInCustomerGroup_CheckDB_FlagActiveNotMatched";
    public const string Mst_CustomerInCustomerGroup_Get = "ErridnLoyalty.Mst_CustomerInCustomerGroup_Get";
    public const string Mst_CustomerInCustomerGroup_SaveX_Input_BrandTblNotFound = "ErridnLoyalty.Mst_CustomerInCustomerGroup_SaveX_Input_BrandTblNotFound";
    public const string Mst_CustomerInCustomerGroup_SaveX_Input_BrandTblInvalid = "ErridnLoyalty.Mst_CustomerInCustomerGroup_SaveX_Input_BrandTblInvalid";
    public const string Mst_CustomerInCustomerGroup_Save = "ErridnLoyalty.Mst_CustomerInCustomerGroup_Save";
    public const string WAS_Mst_CustomerInCustomerGroup_Save = "ErridnLoyalty.WAS_Mst_CustomerInCustomerGroup_Save";

    // Wave 10: Mst_RankPolicy (Error.idN.TVAN.cs:1178-1187)
    public const string WAS_Mst_RankPolicy_Save = "ErridnLoyalty.WAS_Mst_RankPolicy_Save";
    public const string Mst_RankPolicy_Save = "ErridnLoyalty.Mst_RankPolicy_Save";
    public const string Mst_RankPolicy_Save_Input_Mst_RankPolicyTblNotFound = "ErridnLoyalty.Mst_RankPolicy_Save_Input_Mst_RankPolicyTblNotFound";
    public const string Mst_RankPolicy_Save_InvalidValue = "ErridnLoyalty.Mst_RankPolicy_Save_InvalidValue";
    public const string WAS_Mst_RankPolicy_Get = "ErridnLoyalty.WAS_Mst_RankPolicy_Get";
    public const string Mst_RankPolicy_Get = "ErridnLoyalty.Mst_RankPolicy_Get";

    // Wave 10: Mst_PromotionProgram (Error.idN.TVAN.cs:1197-1209)
    public const string Mst_PromotionProgram_CheckDB_PrProgramCodeNotFound = "ErridnLoyalty.Mst_PromotionProgram_CheckDB_PrProgramCodeNotFound";
    public const string Mst_PromotionProgram_CheckDB_PrProgramCodeExist = "ErridnLoyalty.Mst_PromotionProgram_CheckDB_PrProgramCodeExist";
    public const string Mst_PromotionProgram_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_PromotionProgram_CheckDB_FlagActiveNotMatched";
    public const string Mst_PromotionProgram_SaveX_InvalidPrProgramName = "ErridnLoyalty.Mst_PromotionProgram_SaveX_InvalidPrProgramName";
    public const string Mst_PromotionProgram_SaveX_Input_Mst_PromotionProgramDtlTblNotFound = "ErridnLoyalty.Mst_PromotionProgram_SaveX_Input_Mst_PromotionProgramDtlTblNotFound";
    public const string Mst_PromotionProgram_Save = "ErridnLoyalty.Mst_PromotionProgram_Save";
    public const string WAS_Mst_PromotionProgram_Save = "ErridnLoyalty.WAS_Mst_PromotionProgram_Save";
    public const string WAS_Mst_PromotionProgram_Get = "ErridnLoyalty.WAS_Mst_PromotionProgram_Get";
    public const string Mst_PromotionProgram_Get = "ErridnLoyalty.Mst_PromotionProgram_Get";
    public const string Mst_PromotionProgram_Save_Input_Mst_PromotionProgramSpecTblNotFound = "ErridnLoyalty.Mst_PromotionProgram_Save_Input_Mst_PromotionProgramSpecTblNotFound";
    public const string Mst_PromotionProgram_SaveX_InvalidEffDateStart = "ErridnLoyalty.Mst_PromotionProgram_SaveX_InvalidEffDateStart";

    // Wave 10: Mst_ParamPromotion & Mst_ParamPromotionType (Error.idN.TVAN.cs:1024-1028, 1138-1147)
    public const string Mst_ParamPromotionType_CheckDB_ParamPrTypeNotFound = "ErridnLoyalty.Mst_ParamPromotionType_CheckDB_ParamPrTypeNotFound";
    public const string Mst_ParamPromotionType_CheckDB_ParamPrTypeExist = "ErridnLoyalty.Mst_ParamPromotionType_CheckDB_ParamPrTypeExist";
    public const string Mst_ParamPromotion_SaveX_Input_Mst_ParamPromotionTblNotFound = "ErridnLoyalty.Mst_ParamPromotion_SaveX_Input_Mst_ParamPromotionTblNotFound";
    public const string Mst_ParamPromotion_Save = "ErridnLoyalty.Mst_ParamPromotion_Save";
    public const string WAS_Mst_ParamPromotion_Save = "ErridnLoyalty.WAS_Mst_ParamPromotion_Save";
    public const string WAS_Mst_ParamPromotion_Get = "ErridnLoyalty.WAS_Mst_ParamPromotion_Get";
    public const string Mst_ParamPromotion_Get = "ErridnLoyalty.Mst_ParamPromotion_Get";

    // Wave 10: Mst_PolicyMoneyToPointService (Error.idN.TVAN.cs:1092-1105)
    public const string Mst_PolicyMoneyToPointServiceDtl_CheckDB_DLNotFound = "ErridnLoyalty.Mst_PolicyMoneyToPointServiceDtl_CheckDB_DLNotFound";
    public const string Mst_PolicyMoneyToPointServiceDtl_CheckDB_DLExist = "ErridnLoyalty.Mst_PolicyMoneyToPointServiceDtl_CheckDB_DLExist";
    public const string Mst_PolicyMoneyToPointServiceDtl_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_PolicyMoneyToPointServiceDtl_CheckDB_FlagActiveNotMatched";
    public const string Mst_PolicyMoneyToPointService_Save_Input_Mst_PolicyMoneyToPointServiceTblNotFound = "ErridnLoyalty.Mst_PolicyMoneyToPointService_Save_Input_Mst_PolicyMoneyToPointServiceTblNotFound";
    public const string Mst_PolicyMoneyToPointService_Save = "ErridnLoyalty.Mst_PolicyMoneyToPointService_Save";
    public const string WAS_Mst_PolicyMoneyToPointService_Save = "ErridnLoyalty.WAS_Mst_PolicyMoneyToPointService_Save";
    public const string Mst_PolicyMoneyToPointService_Save_InvalidValue = "ErridnLoyalty.Mst_PolicyMoneyToPointService_Save_InvalidValue";
    public const string Mst_PolicyMoneyToPointService_Get = "ErridnLoyalty.Mst_PolicyMoneyToPointService_Get";
    public const string WAS_Mst_PolicyMoneyToPointService_Get = "ErridnLoyalty.WAS_Mst_PolicyMoneyToPointService_Get";

    // Wave 10: Mst_PolicyExpenseType & Mst_ExpenseType (Error.idN.TVAN.cs:1031-1051)
    public const string Mst_ExpenseType_CheckDB_ExpenseTypeExist = "ErridnLoyalty.Mst_ExpenseType_CheckDB_ExpenseTypeExist";
    public const string WAS_Mst_PolicyExpenseType_Save = "ErridnLoyalty.WAS_Mst_PolicyExpenseType_Save";
    public const string Mst_PolicyExpenseType_Save = "ErridnLoyalty.Mst_PolicyExpenseType_Save";
    public const string Mst_PolicyExpenseType_Save_Input_Mst_PolicyExpenseTypeTblNotFound = "ErridnLoyalty.Mst_PolicyExpenseType_Save_Input_Mst_PolicyExpenseTypeTblNotFound";
    public const string Mst_PolicyExpenseType_Save_InvalidValue = "ErridnLoyalty.Mst_PolicyExpenseType_Save_InvalidValue";
    public const string WAS_Mst_PolicyExpenseType_Get = "ErridnLoyalty.WAS_Mst_PolicyExpenseType_Get";
    public const string Mst_PolicyExpenseType_Get = "ErridnLoyalty.Mst_PolicyExpenseType_Get";
    public const string WAS_Mst_ExpenseType_Get = "ErridnLoyalty.WAS_Mst_ExpenseType_Get";
    public const string Mst_ExpenseType_Get = "ErridnLoyalty.Mst_ExpenseType_Get";

    // Wave 10: Mst_ParamSys (Error.idN.TVAN.cs:1190-1195)
    public const string WAS_Mst_ParamSys_Get = "ErridnLoyalty.WAS_Mst_ParamSys_Get";
    public const string Mst_ParamSys_Get = "ErridnLoyalty.Mst_ParamSys_Get";

    // Wave 10: Mst_Province (Error.DMS.Chain.cs:1151-1189)
    public const string Mst_Province_CheckDB_ProvinceNotFound = "ErridnLoyalty.Mst_Province_CheckDB_ProvinceNotFound";
    public const string Mst_Province_CheckDB_ProvinceExist = "ErridnLoyalty.Mst_Province_CheckDB_ProvinceExist";
    public const string Mst_Province_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Province_CheckDB_FlagActiveNotMatched";
    public const string Mst_Province_Get = "ErridnLoyalty.Mst_Province_Get";
    public const string WAS_Mst_Province_Get = "ErridnLoyalty.WAS_Mst_Province_Get";
    public const string Mst_Province_Create = "ErridnLoyalty.Mst_Province_Create";
    public const string Mst_Province_Create_InvalidProvinceCode = "ErridnLoyalty.Mst_Province_Create_InvalidProvinceCode";
    public const string Mst_Province_Create_InvalidProvinceName = "ErridnLoyalty.Mst_Province_Create_InvalidProvinceName";
    public const string WAS_Mst_Province_Create = "ErridnLoyalty.WAS_Mst_Province_Create";
    public const string Mst_Province_Update = "ErridnLoyalty.Mst_Province_Update";
    public const string Mst_Province_Update_InvalidProvinceName = "ErridnLoyalty.Mst_Province_Update_InvalidProvinceName";
    public const string WAS_Mst_Province_Update = "ErridnLoyalty.WAS_Mst_Province_Update";
    public const string Mst_Province_Delete = "ErridnLoyalty.Mst_Province_Delete";
    public const string WAS_Mst_Province_Delete = "ErridnLoyalty.WAS_Mst_Province_Delete";

    // Wave 11: Mst_District (Error.DMS.Chain.cs:1197-1234)
    public const string Mst_District_CheckDB_DistrictNotFound = "ErridnLoyalty.Mst_District_CheckDB_DistrictNotFound";
    public const string Mst_District_CheckDB_DistrictExist = "ErridnLoyalty.Mst_District_CheckDB_DistrictExist";
    public const string Mst_District_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_District_CheckDB_FlagActiveNotMatched";
    public const string Mst_District_Get = "ErridnLoyalty.Mst_District_Get";
    public const string WAS_Mst_District_Get = "ErridnLoyalty.WAS_Mst_District_Get";
    public const string Mst_District_Create = "ErridnLoyalty.Mst_District_Create";
    public const string Mst_District_Create_InvalidDistrictCode = "ErridnLoyalty.Mst_District_Create_InvalidDistrictCode";
    public const string Mst_District_Create_InvalidDistrictName = "ErridnLoyalty.Mst_District_Create_InvalidDistrictName";
    public const string WAS_Mst_District_Create = "ErridnLoyalty.WAS_Mst_District_Create";
    public const string Mst_District_Update = "ErridnLoyalty.Mst_District_Update";
    public const string Mst_District_Update_InvalidDistrictName = "ErridnLoyalty.Mst_District_Update_InvalidDistrictName";
    public const string WAS_Mst_District_Update = "ErridnLoyalty.WAS_Mst_District_Update";
    public const string Mst_District_Delete = "ErridnLoyalty.Mst_District_Delete";
    public const string WAS_Mst_District_Delete = "ErridnLoyalty.WAS_Mst_District_Delete";

    // Wave 11: Mst_GovIDType (Error.idN.TVAN.cs:465-476)
    public const string Mst_GovIDType_CheckDB_GovIDTypeNotFound = "ErridnLoyalty.Mst_GovIDType_CheckDB_GovIDTypeNotFound";
    public const string Mst_GovIDType_CheckDB_GovIDTypeExist = "ErridnLoyalty.Mst_GovIDType_CheckDB_GovIDTypeExist";
    public const string Mst_GovIDType_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_GovIDType_CheckDB_FlagActiveNotMatched";
    public const string Mst_GovIDType_Get = "ErridnLoyalty.Mst_GovIDType_Get";
    public const string WAS_Mst_GovIDType_Get = "ErridnLoyalty.WAS_Mst_GovIDType_Get";

    // Wave 11: Mst_PurchaseType (Error.Loyalty.1.cs:489-497)
    public const string Mst_PurchaseType_CheckDB_PurchaseTypeNotFound = "ErridnLoyalty.Mst_PurchaseType_CheckDB_PurchaseTypeNotFound";
    public const string Mst_PurchaseType_CheckDB_PurchaseTypeExist = "ErridnLoyalty.Mst_PurchaseType_CheckDB_PurchaseTypeExist";
    public const string Mst_PurchaseType_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_PurchaseType_CheckDB_FlagActiveNotMatched";
    public const string WAS_Mst_PurchaseType_Get = "ErridnLoyalty.WAS_Mst_PurchaseType_Get";
    public const string Mst_PurchaseType_Get = "ErridnLoyalty.Mst_PurchaseType_Get";

    // Wave 11: Rpt_MasterData (Error.idN.TVAN.cs:1229-1233 & Error.Loyalty.1.cs:425-429)
    public const string Rpt_MasterData = "ErridnLoyalty.Rpt_MasterData";
    public const string WAS_Rpt_MasterData = "ErridnLoyalty.WAS_Rpt_MasterData";
    public const string WAS_Rpt_MasterData_Get = "ErridnLoyalty.WAS_Rpt_MasterData_Get";
    public const string Rpt_MasterData_Get = "ErridnLoyalty.Rpt_MasterData_Get";
    public const string Rpt_MasterData_Get_InvalidRptDateQuarter = "ErridnLoyalty.Rpt_MasterData_Get_InvalidRptDateQuarter";
    public const string Rpt_MasterData_Get_InvalidRptDateType = "ErridnLoyalty.Rpt_MasterData_Get_InvalidRptDateType";
    public const string Rpt_MasterData_Get_InvalidRptDateYear = "ErridnLoyalty.Rpt_MasterData_Get_InvalidRptDateYear";

    // Wave 11: Sys_Group (Error.DMS.Chain.cs:4131-4164)
    public const string Sys_Group_CheckDB_GroupCodeNotFound = "ErridnLoyalty.Sys_Group_CheckDB_GroupCodeNotFound";
    public const string Sys_Group_CheckDB_GroupCodeExist = "ErridnLoyalty.Sys_Group_CheckDB_GroupCodeExist";
    public const string Sys_Group_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Sys_Group_CheckDB_FlagActiveNotMatched";
    public const string Sys_Group_CheckDB_FlagPublicNotMatched = "ErridnLoyalty.Sys_Group_CheckDB_FlagPublicNotMatched";
    public const string Sys_Group_Get = "ErridnLoyalty.Sys_Group_Get";
    public const string WAS_Sys_Group_Get = "ErridnLoyalty.WAS_Sys_Group_Get";
    public const string Sys_Group_Create = "ErridnLoyalty.Sys_Group_Create";
    public const string Sys_Group_Create_InvalidGroupCode = "ErridnLoyalty.Sys_Group_Create_InvalidGroupCode";
    public const string Sys_Group_Create_InvalidGroupName = "ErridnLoyalty.Sys_Group_Create_InvalidGroupName";
    public const string WAS_Sys_Group_Create = "ErridnLoyalty.WAS_Sys_Group_Create";
    public const string Sys_Group_Update = "ErridnLoyalty.Sys_Group_Update";
    public const string Sys_Group_Update_InvalidGroupCode = "ErridnLoyalty.Sys_Group_Update_InvalidGroupCode";
    public const string Sys_Group_Update_InvalidGroupName = "ErridnLoyalty.Sys_Group_Update_InvalidGroupName";
    public const string WAS_Sys_Group_Update = "ErridnLoyalty.WAS_Sys_Group_Update";
    public const string Sys_Group_Delete = "ErridnLoyalty.Sys_Group_Delete";
    public const string WAS_Sys_Group_Delete = "ErridnLoyalty.WAS_Sys_Group_Delete";

    // Wave 11: Sys_Access (Error.DMS.Chain.cs:4283-4301)
    public const string Sys_Access_CheckDeny = "Sys_Access_CheckDeny";
    public const string Sys_Access_Get = "ErridnLoyalty.Sys_Access_Get";
    public const string WAS_Sys_Access_Get = "ErridnLoyalty.WAS_Sys_Access_Get";
    public const string Sys_Access_Save = "ErridnLoyalty.Sys_Access_Save";
    public const string Sys_Access_Save_InputTblDtlNotFound = "ErridnLoyalty.Sys_Access_Save_InputTblDtlNotFound";
    public const string WAS_Sys_Access_Save = "ErridnLoyalty.WAS_Sys_Access_Save";

    // Wave 11: Sys_Object (Error.DMS.Chain.cs:4308-4318)
    public const string Sys_Object_CheckDB_ObjectCodeNotFound = "ErridnLoyalty.Sys_Object_CheckDB_ObjectCodeNotFound";
    public const string Sys_Object_CheckDB_ObjectCodeExist = "ErridnLoyalty.Sys_Object_CheckDB_ObjectCodeExist";
    public const string Sys_Object_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Sys_Object_CheckDB_FlagActiveNotMatched";
    public const string Sys_Object_Get = "ErridnLoyalty.Sys_Object_Get";
    public const string WAS_Sys_Object_Get = "ErridnLoyalty.WAS_Sys_Object_Get";

    // Wave 12: Sys_UserInGroup (Error.DMS.Chain.cs:4166-4178)
    public const string Sys_User_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Sys_User_CheckDB_FlagActiveNotMatched";
    public const string Sys_UserInGroup_Save = "ErridnLoyalty.Sys_UserInGroup_Save";
    public const string Sys_UserInGroup_Save_InputTblDtlNotFound = "ErridnLoyalty.Sys_UserInGroup_Save_InputTblDtlNotFound";
    public const string WAS_Sys_UserInGroup_Save = "ErridnLoyalty.WAS_Sys_UserInGroup_Save";

    // Wave 12: Mst_Ward (Error.DMS.Chain.cs:1242-1278)
    public const string Mst_Ward_CheckDB_WardNotFound = "ErridnLoyalty.Mst_Ward_CheckDB_WardNotFound";
    public const string Mst_Ward_CheckDB_WardExist = "ErridnLoyalty.Mst_Ward_CheckDB_WardExist";
    public const string Mst_Ward_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Ward_CheckDB_FlagActiveNotMatched";
    public const string Mst_Ward_Get = "ErridnLoyalty.Mst_Ward_Get";
    public const string WAS_Mst_Ward_Get = "ErridnLoyalty.WAS_Mst_Ward_Get";
    public const string WAS_Mst_Ward_Create = "ErridnLoyalty.WAS_Mst_Ward_Create";
    public const string Mst_Ward_Create = "ErridnLoyalty.Mst_Ward_Create";
    public const string Mst_Ward_Create_InvalidWardCode = "ErridnLoyalty.Mst_Ward_Create_InvalidWardCode";
    public const string Mst_Ward_Create_InvalidWardName = "ErridnLoyalty.Mst_Ward_Create_InvalidWardName";
    public const string Mst_Ward_Update = "ErridnLoyalty.Mst_Ward_Update";
    public const string WAS_Mst_Ward_Update = "ErridnLoyalty.WAS_Mst_Ward_Update";
    public const string Mst_Ward_UpdateX = "ErridnLoyalty.Mst_Ward_UpdateX";
    public const string Mst_Ward_UpdateX_InvalidWardName = "ErridnLoyalty.Mst_Ward_UpdateX_InvalidWardName";
    public const string WAS_Mst_Ward_Delete = "ErridnLoyalty.WAS_Mst_Ward_Delete";
    public const string Mst_Ward_Delete = "ErridnLoyalty.Mst_Ward_Delete";

    // Wave 12: Mst_Org (Error.DMS.Chain.cs & Error.idN.TVAN.cs)
    public const string Mst_Org_CheckDB_OrgNotFound = "ErridnLoyalty.Mst_Org_CheckDB_OrgNotFound";
    public const string Mst_Org_CheckDB_OrgExist = "ErridnLoyalty.Mst_Org_CheckDB_OrgExist";
    public const string Mst_Org_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Org_CheckDB_FlagActiveNotMatched";
    public const string Mst_Org_Get = "ErridnLoyalty.Mst_Org_Get";
    public const string WAS_Mst_Org_Get = "ErridnLoyalty.WAS_Mst_Org_Get";
    public const string Mst_Org_Create = "ErridnLoyalty.Mst_Org_Create";
    public const string Mst_Org_Create_InvalidOrgID = "ErridnLoyalty.Mst_Org_Create_InvalidOrgID";

    // Wave 12: Mst_Department (Error.idN.TVAN.cs:813-845 & Error.HRM.cs)
    public const string Mst_Department_CheckDB_DepartmentNotFound = "ErridnLoyalty.Mst_Department_CheckDB_DepartmentNotFound";
    public const string Mst_Department_CheckDB_DepartmentExist = "ErridnLoyalty.Mst_Department_CheckDB_DepartmentExist";
    public const string Mst_Department_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Department_CheckDB_FlagActiveNotMatched";
    public const string Mst_Department_CheckDB_DepartmentNameNotFound = "ErridnLoyalty.Mst_Department_CheckDB_DepartmentNameNotFound";
    public const string Mst_Department_CheckDB_DepartmentNameExist = "ErridnLoyalty.Mst_Department_CheckDB_DepartmentNameExist";
    public const string Mst_Department_Get = "ErridnLoyalty.Mst_Department_Get";
    public const string WAS_Mst_Department_Get = "ErridnLoyalty.WAS_Mst_Department_Get";
    public const string WAS_Mst_Department_Create = "ErridnLoyalty.WAS_Mst_Department_Create";
    public const string Mst_Department_Create = "ErridnLoyalty.Mst_Department_Create";
    public const string Mst_Department_Create_InvalidDepartmentCode = "ErridnLoyalty.Mst_Department_Create_InvalidDepartmentCode";
    public const string Mst_Department_Create_InvalidDepartmentName = "ErridnLoyalty.Mst_Department_Create_InvalidDepartmentName";
    public const string Mst_Department_Create_InvalidOrganCode = "ErridnLoyalty.Mst_Department_Create_InvalidOrganCode";
    public const string WAS_Mst_Department_Update = "ErridnLoyalty.WAS_Mst_Department_Update";
    public const string Mst_Department_Update = "ErridnLoyalty.Mst_Department_Update";
    public const string WAS_Mst_Department_Delete = "ErridnLoyalty.WAS_Mst_Department_Delete";
    public const string Mst_Department_Delete = "ErridnLoyalty.Mst_Department_Delete";
    public const string Mst_Department_UpdateX = "ErridnLoyalty.Mst_Department_UpdateX";
    public const string Mst_Department_UpdateX_InvalidDepartmentName = "ErridnLoyalty.Mst_Department_UpdateX_InvalidDepartmentName";
    public const string Mst_Department_UpdateX_InvalidOrganCode = "ErridnLoyalty.Mst_Department_UpdateX_InvalidOrganCode";
    public const string Mst_Department_DeleteX_ExistStaff_MapDepartment = "ErridnLoyalty.Mst_Department_DeleteX_ExistStaff_MapDepartment";

    // Wave 12: Mst_Position (Error.HRM.cs)
    public const string Mst_Position_CheckDB_PositionCodeNotFound = "ErridnLoyalty.Mst_Position_CheckDB_PositionCodeNotFound";
    public const string Mst_Position_CheckDB_PositionCodeExist = "ErridnLoyalty.Mst_Position_CheckDB_PositionCodeExist";
    public const string Mst_Position_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Position_CheckDB_FlagActiveNotMatched";
    public const string Mst_Position_CheckDB_PositionNameNotFound = "ErridnLoyalty.Mst_Position_CheckDB_PositionNameNotFound";
    public const string Mst_Position_CheckDB_PositionNameExist = "ErridnLoyalty.Mst_Position_CheckDB_PositionNameExist";
    public const string Mst_Position_Get = "ErridnLoyalty.Mst_Position_Get";
    public const string WAS_Mst_Position_Get = "ErridnLoyalty.WAS_Mst_Position_Get";
    public const string WAS_Mst_Position_Create = "ErridnLoyalty.WAS_Mst_Position_Create";
    public const string Mst_Position_Create = "ErridnLoyalty.Mst_Position_Create";
    public const string Mst_Position_CreateX_InvalidOrgID = "ErridnLoyalty.Mst_Position_CreateX_InvalidOrgID";
    public const string Mst_Position_CreateX_InvalidPositionCode = "ErridnLoyalty.Mst_Position_CreateX_InvalidPositionCode";
    public const string Mst_Position_CreateX_InvalidPositionName = "ErridnLoyalty.Mst_Position_CreateX_InvalidPositionName";
    public const string Mst_Position_Update = "ErridnLoyalty.Mst_Position_Update";
    public const string WAS_Mst_Position_Update = "ErridnLoyalty.WAS_Mst_Position_Update";
    public const string Mst_Position_UpdateX_InvalidPositionName = "ErridnLoyalty.Mst_Position_UpdateX_InvalidPositionName";
    public const string WAS_Mst_Position_Delete = "ErridnLoyalty.WAS_Mst_Position_Delete";
    public const string Mst_Position_Delete = "ErridnLoyalty.Mst_Position_Delete";
    public const string Mst_Position_DeleteX_ExistStaff_MapDepartment_PositionCode = "ErridnLoyalty.Mst_Position_DeleteX_ExistStaff_MapDepartment_PositionCode";

    // Wave 12: Mst_Gender (Error.HRM.cs)
    public const string Mst_Gender_Get = "ErridnLoyalty.Mst_Gender_Get";
    public const string WAS_Mst_Gender_Get = "ErridnLoyalty.WAS_Mst_Gender_Get";

    // Wave 12: Mst_Grade (Error.HRM.cs)
    public const string Mst_Grade_CheckDB_GradeCodeNotFound = "ErridnLoyalty.Mst_Grade_CheckDB_GradeCodeNotFound";
    public const string Mst_Grade_CheckDB_GradeCodeExist = "ErridnLoyalty.Mst_Grade_CheckDB_GradeCodeExist";
    public const string Mst_Grade_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Grade_CheckDB_FlagActiveNotMatched";
    public const string Mst_Grade_Get = "ErridnLoyalty.Mst_Grade_Get";
    public const string WAS_Mst_Grade_Get = "ErridnLoyalty.WAS_Mst_Grade_Get";
    public const string WAS_Mst_Grade_Create = "ErridnLoyalty.WAS_Mst_Grade_Create";
    public const string Mst_Grade_Create = "ErridnLoyalty.Mst_Grade_Create";
    public const string Mst_Grade_CreateX_InvalidGradeCode = "ErridnLoyalty.Mst_Grade_CreateX_InvalidGradeCode";
    public const string Mst_Grade_CreateX_InvalidGradeName = "ErridnLoyalty.Mst_Grade_CreateX_InvalidGradeName";
    public const string Mst_Grade_Update = "ErridnLoyalty.Mst_Grade_Update";
    public const string WAS_Mst_Grade_Update = "ErridnLoyalty.WAS_Mst_Grade_Update";
    public const string Mst_Grade_UpdateX_InvalidGradeName = "ErridnLoyalty.Mst_Grade_UpdateX_InvalidGradeName";
    public const string WAS_Mst_Grade_Delete = "ErridnLoyalty.WAS_Mst_Grade_Delete";
    public const string Mst_Grade_Delete = "ErridnLoyalty.Mst_Grade_Delete";

    // Wave 12: Mst_LeaveType (Error.HRM.cs)
    public const string Mst_LeaveType_CheckDB_LeaveTypeCodeNotFound = "ErridnLoyalty.Mst_LeaveType_CheckDB_LeaveTypeCodeNotFound";
    public const string Mst_LeaveType_CheckDB_LeaveTypeCodeExist = "ErridnLoyalty.Mst_LeaveType_CheckDB_LeaveTypeCodeExist";
    public const string Mst_LeaveType_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_LeaveType_CheckDB_FlagActiveNotMatched";
    public const string Mst_LeaveType_Get = "ErridnLoyalty.Mst_LeaveType_Get";
    public const string WAS_Mst_LeaveType_Get = "ErridnLoyalty.WAS_Mst_LeaveType_Get";
    public const string WAS_Mst_LeaveType_Create = "ErridnLoyalty.WAS_Mst_LeaveType_Create";
    public const string Mst_LeaveType_Create = "ErridnLoyalty.Mst_LeaveType_Create";
    public const string Mst_LeaveType_CreateX_InvalidLeaveTypeCode = "ErridnLoyalty.Mst_LeaveType_CreateX_InvalidLeaveTypeCode";
    public const string Mst_LeaveType_CreateX_InvalidLeaveType = "ErridnLoyalty.Mst_LeaveType_CreateX_InvalidLeaveType";
    public const string Mst_LeaveType_CreateX_InvalidFlagUnPaid = "ErridnLoyalty.Mst_LeaveType_CreateX_InvalidFlagUnPaid";
    public const string Mst_LeaveType_CreateX_InvalidFlagInsurance = "ErridnLoyalty.Mst_LeaveType_CreateX_InvalidFlagInsurance";
    public const string Mst_LeaveType_Update = "ErridnLoyalty.Mst_LeaveType_Update";
    public const string WAS_Mst_LeaveType_Update = "ErridnLoyalty.WAS_Mst_LeaveType_Update";
    public const string Mst_LeaveType_UpdateX_InvalidLeaveType = "ErridnLoyalty.Mst_LeaveType_UpdateX_InvalidLeaveType";
    public const string Mst_LeaveType_UpdateX_InvalidFlagUnPaid = "ErridnLoyalty.Mst_LeaveType_UpdateX_InvalidFlagUnPaid";
    public const string Mst_LeaveType_UpdateX_InvalidFlagInsurance = "ErridnLoyalty.Mst_LeaveType_UpdateX_InvalidFlagInsurance";
    public const string WAS_Mst_LeaveType_Delete = "ErridnLoyalty.WAS_Mst_LeaveType_Delete";
    public const string Mst_LeaveType_Delete = "ErridnLoyalty.Mst_LeaveType_Delete";

    // Wave 13: Mst_Discipline (Error.HRM.cs:672-705)
    public const string Mst_Discipline_CheckDB_DisciplineCodeNotFound = "ErridnLoyalty.Mst_Discipline_CheckDB_DisciplineCodeNotFound";
    public const string Mst_Discipline_CheckDB_DisciplineCodeExist = "ErridnLoyalty.Mst_Discipline_CheckDB_DisciplineCodeExist";
    public const string Mst_Discipline_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Discipline_CheckDB_FlagActiveNotMatched";
    public const string Mst_Discipline_Get = "ErridnLoyalty.Mst_Discipline_Get";
    public const string WAS_Mst_Discipline_Get = "ErridnLoyalty.WAS_Mst_Discipline_Get";
    public const string WAS_Mst_Discipline_Create = "ErridnLoyalty.WAS_Mst_Discipline_Create";
    public const string Mst_Discipline_Create = "ErridnLoyalty.Mst_Discipline_Create";
    public const string Mst_Discipline_CreateX_InvalidDisciplineCode = "ErridnLoyalty.Mst_Discipline_CreateX_InvalidDisciplineCode";
    public const string Mst_Discipline_CreateX_InvalidDisciplineName = "ErridnLoyalty.Mst_Discipline_CreateX_InvalidDisciplineName";
    public const string Mst_Discipline_Update = "ErridnLoyalty.Mst_Discipline_Update";
    public const string WAS_Mst_Discipline_Update = "ErridnLoyalty.WAS_Mst_Discipline_Update";
    public const string Mst_Discipline_UpdateX_InvalidDisciplineName = "ErridnLoyalty.Mst_Discipline_UpdateX_InvalidDisciplineName";
    public const string WAS_Mst_Discipline_Delete = "ErridnLoyalty.WAS_Mst_Discipline_Delete";
    public const string Mst_Discipline_Delete = "ErridnLoyalty.Mst_Discipline_Delete";

    // Wave 13: Mst_EthnicCategory (Error.HRM.cs:925-935)
    public const string Mst_EthnicCategory_CheckDB_EthnicCodeNotFound = "ErridnLoyalty.Mst_EthnicCategory_CheckDB_EthnicCodeNotFound";
    public const string Mst_EthnicCategory_CheckDB_EthnicCodeExist = "ErridnLoyalty.Mst_EthnicCategory_CheckDB_EthnicCodeExist";
    public const string Mst_EthnicCategory_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_EthnicCategory_CheckDB_FlagActiveNotMatched";
    public const string Mst_EthnicCategory_Get = "ErridnLoyalty.Mst_EthnicCategory_Get";
    public const string WAS_Mst_EthnicCategory_Get = "ErridnLoyalty.WAS_Mst_EthnicCategory_Get";

    // Wave 13: Mst_FamilyStatus (Error.HRM.cs:953-963)
    public const string Mst_FamilyStatus_CheckDB_FamilyStatusCodeNotFound = "ErridnLoyalty.Mst_FamilyStatus_CheckDB_FamilyStatusCodeNotFound";
    public const string Mst_FamilyStatus_CheckDB_FamilyStatusCodeExist = "ErridnLoyalty.Mst_FamilyStatus_CheckDB_FamilyStatusCodeExist";
    public const string Mst_FamilyStatus_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_FamilyStatus_CheckDB_FlagActiveNotMatched";
    public const string Mst_FamilyStatus_Get = "ErridnLoyalty.Mst_FamilyStatus_Get";
    public const string WAS_Mst_FamilyStatus_Get = "ErridnLoyalty.WAS_Mst_FamilyStatus_Get";

    // Wave 13: Mst_LeaveDay (Error.HRM.cs:553-591)
    public const string Mst_LeaveDay_CheckDB_LeaveDayCodeSysNotFound = "ErridnLoyalty.Mst_LeaveDay_CheckDB_LeaveDayCodeSysNotFound";
    public const string Mst_LeaveDay_CheckDB_LeaveDayCodeSysExist = "ErridnLoyalty.Mst_LeaveDay_CheckDB_LeaveDayCodeSysExist";
    public const string Mst_LeaveDay_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_LeaveDay_CheckDB_FlagActiveNotMatched";
    public const string Mst_LeaveDay_Get = "ErridnLoyalty.Mst_LeaveDay_Get";
    public const string WAS_Mst_LeaveDay_Get = "ErridnLoyalty.WAS_Mst_LeaveDay_Get";
    public const string WAS_Mst_LeaveDay_Create = "ErridnLoyalty.WAS_Mst_LeaveDay_Create";
    public const string Mst_LeaveDay_Create = "ErridnLoyalty.Mst_LeaveDay_Create";
    public const string Mst_LeaveDay_CreateX_InvalidLeaveDayCodeSys = "ErridnLoyalty.Mst_LeaveDay_CreateX_InvalidLeaveDayCodeSys";
    public const string Mst_LeaveDay_CreateX_InvalidNormalLeaveDay = "ErridnLoyalty.Mst_LeaveDay_CreateX_InvalidNormalLeaveDay";
    public const string Mst_LeaveDay_CreateX_InvalidMinDevotedYear = "ErridnLoyalty.Mst_LeaveDay_CreateX_InvalidMinDevotedYear";
    public const string Mst_LeaveDay_CreateX_InvalidLeaveDaySpecial = "ErridnLoyalty.Mst_LeaveDay_CreateX_InvalidLeaveDaySpecial";
    public const string Mst_LeaveDay_CreateX_InvalidLeaveDayJob = "ErridnLoyalty.Mst_LeaveDay_CreateX_InvalidLeaveDayJob";
    public const string Mst_LeaveDay_Update = "ErridnLoyalty.Mst_LeaveDay_Update";
    public const string WAS_Mst_LeaveDay_Update = "ErridnLoyalty.WAS_Mst_LeaveDay_Update";
    public const string Mst_LeaveDay_UpdateX_InvalidNormalLeaveDay = "ErridnLoyalty.Mst_LeaveDay_UpdateX_InvalidNormalLeaveDay";
    public const string Mst_LeaveDay_UpdateX_InvalidMinDevotedYear = "ErridnLoyalty.Mst_LeaveDay_UpdateX_InvalidMinDevotedYear";
    public const string Mst_LeaveDay_UpdateX_InvalidLeaveDaySpecial = "ErridnLoyalty.Mst_LeaveDay_UpdateX_InvalidLeaveDaySpecial";
    public const string Mst_LeaveDay_UpdateX_InvalidLeaveDayJob = "ErridnLoyalty.Mst_LeaveDay_UpdateX_InvalidLeaveDayJob";
    public const string WAS_Mst_LeaveDay_Delete = "ErridnLoyalty.WAS_Mst_LeaveDay_Delete";
    public const string Mst_LeaveDay_Delete = "ErridnLoyalty.Mst_LeaveDay_Delete";

    // Wave 13: Mst_MajorGroup (Error.HRM.cs:852-885)
    public const string Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound = "ErridnLoyalty.Mst_MajorGroup_CheckDB_MajorGroupCodeNotFound";
    public const string Mst_MajorGroup_CheckDB_MajorGroupCodeExist = "ErridnLoyalty.Mst_MajorGroup_CheckDB_MajorGroupCodeExist";
    public const string Mst_MajorGroup_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_MajorGroup_CheckDB_FlagActiveNotMatched";
    public const string Mst_MajorGroup_Get = "ErridnLoyalty.Mst_MajorGroup_Get";
    public const string WAS_Mst_MajorGroup_Get = "ErridnLoyalty.WAS_Mst_MajorGroup_Get";
    public const string WAS_Mst_MajorGroup_Create = "ErridnLoyalty.WAS_Mst_MajorGroup_Create";
    public const string Mst_MajorGroup_Create = "ErridnLoyalty.Mst_MajorGroup_Create";
    public const string Mst_MajorGroup_CreateX_InvalidMajorGroupCode = "ErridnLoyalty.Mst_MajorGroup_CreateX_InvalidMajorGroupCode";
    public const string Mst_MajorGroup_CreateX_InvalidMajorGroupName = "ErridnLoyalty.Mst_MajorGroup_CreateX_InvalidMajorGroupName";
    public const string Mst_MajorGroup_Update = "ErridnLoyalty.Mst_MajorGroup_Update";
    public const string WAS_Mst_MajorGroup_Update = "ErridnLoyalty.WAS_Mst_MajorGroup_Update";
    public const string Mst_MajorGroup_UpdateX_InvalidMajorGroupName = "ErridnLoyalty.Mst_MajorGroup_UpdateX_InvalidMajorGroupName";
    public const string WAS_Mst_MajorGroup_Delete = "ErridnLoyalty.WAS_Mst_MajorGroup_Delete";
    public const string Mst_MajorGroup_Delete = "ErridnLoyalty.Mst_MajorGroup_Delete";

    // Wave 13: Mst_Major (Error.HRM.cs:889-922)
    public const string Mst_Major_CheckDB_MajorCodeNotFound = "ErridnLoyalty.Mst_Major_CheckDB_MajorCodeNotFound";
    public const string Mst_Major_CheckDB_MajorCodeExist = "ErridnLoyalty.Mst_Major_CheckDB_MajorCodeExist";
    public const string Mst_Major_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Major_CheckDB_FlagActiveNotMatched";
    public const string Mst_Major_Get = "ErridnLoyalty.Mst_Major_Get";
    public const string WAS_Mst_Major_Get = "ErridnLoyalty.WAS_Mst_Major_Get";
    public const string WAS_Mst_Major_Create = "ErridnLoyalty.WAS_Mst_Major_Create";
    public const string Mst_Major_Create = "ErridnLoyalty.Mst_Major_Create";
    public const string Mst_Major_CreateX_InvalidMajorCode = "ErridnLoyalty.Mst_Major_CreateX_InvalidMajorCode";
    public const string Mst_Major_CreateX_InvalidMajorName = "ErridnLoyalty.Mst_Major_CreateX_InvalidMajorName";
    public const string Mst_Major_CreateX_InvalidMajorGroupCode = "ErridnLoyalty.Mst_Major_CreateX_InvalidMajorGroupCode";
    public const string Mst_Major_Update = "ErridnLoyalty.Mst_Major_Update";
    public const string WAS_Mst_Major_Update = "ErridnLoyalty.WAS_Mst_Major_Update";
    public const string Mst_Major_UpdateX_InvalidMajorName = "ErridnLoyalty.Mst_Major_UpdateX_InvalidMajorName";
    public const string WAS_Mst_Major_Delete = "ErridnLoyalty.WAS_Mst_Major_Delete";
    public const string Mst_Major_Delete = "ErridnLoyalty.Mst_Major_Delete";

    // Wave 13: Mst_PersonalBackground (Error.HRM.cs:1351-1360)
    public const string Mst_PersonalBackground_CheckDB_PersonalBGCodeNotFound = "ErridnLoyalty.Mst_PersonalBackground_CheckDB_PersonalBGCodeNotFound";
    public const string Mst_PersonalBackground_CheckDB_PersonalBGCodeExist = "ErridnLoyalty.Mst_PersonalBackground_CheckDB_PersonalBGCodeExist";
    public const string Mst_PersonalBackground_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_PersonalBackground_CheckDB_FlagActiveNotMatched";
    public const string Mst_PersonalBackground_Get = "ErridnLoyalty.Mst_PersonalBackground_Get";
    public const string WAS_Mst_PersonalBackground_Get = "ErridnLoyalty.WAS_Mst_PersonalBackground_Get";

    // Wave 13: Mst_Qualification (Error.HRM.cs:743-775)
    public const string Mst_Qualification_CheckDB_QualificationCodeNotFound = "ErridnLoyalty.Mst_Qualification_CheckDB_QualificationCodeNotFound";
    public const string Mst_Qualification_CheckDB_QualificationCodeExist = "ErridnLoyalty.Mst_Qualification_CheckDB_QualificationCodeExist";
    public const string Mst_Qualification_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_Qualification_CheckDB_FlagActiveNotMatched";
    public const string Mst_Qualification_Get = "ErridnLoyalty.Mst_Qualification_Get";
    public const string WAS_Mst_Qualification_Get = "ErridnLoyalty.WAS_Mst_Qualification_Get";
    public const string WAS_Mst_Qualification_Create = "ErridnLoyalty.WAS_Mst_Qualification_Create";
    public const string Mst_Qualification_Create = "ErridnLoyalty.Mst_Qualification_Create";
    public const string Mst_Qualification_CreateX_InvalidQualificationCode = "ErridnLoyalty.Mst_Qualification_CreateX_InvalidQualificationCode";
    public const string Mst_Qualification_CreateX_InvalidQualificationName = "ErridnLoyalty.Mst_Qualification_CreateX_InvalidQualificationName";
    public const string Mst_Qualification_Update = "ErridnLoyalty.Mst_Qualification_Update";
    public const string WAS_Mst_Qualification_Update = "ErridnLoyalty.WAS_Mst_Qualification_Update";
    public const string Mst_Qualification_UpdateX_InvalidQualificationName = "ErridnLoyalty.Mst_Qualification_UpdateX_InvalidQualificationName";
    public const string WAS_Mst_Qualification_Delete = "ErridnLoyalty.WAS_Mst_Qualification_Delete";
    public const string Mst_Qualification_Delete = "ErridnLoyalty.Mst_Qualification_Delete";

    // Wave 14: Mst_QualificationForm (Error.HRM.cs:1009-1020)
    public const string Mst_QualificationForm_CheckDB_QualificationFormCodeNotFound = "ErridnLoyalty.Mst_QualificationForm_CheckDB_QualificationFormCodeNotFound";
    public const string Mst_QualificationForm_CheckDB_QualificationFormCodeExist = "ErridnLoyalty.Mst_QualificationForm_CheckDB_QualificationFormCodeExist";
    public const string Mst_QualificationForm_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_QualificationForm_CheckDB_FlagActiveNotMatched";
    public const string Mst_QualificationForm_Get = "ErridnLoyalty.Mst_QualificationForm_Get";
    public const string WAS_Mst_QualificationForm_Get = "ErridnLoyalty.WAS_Mst_QualificationForm_Get";

    // Wave 14: Mst_ReligionCategory (Error.HRM.cs:939-950)
    public const string Mst_ReligionCategory_CheckDB_ReligionCodeNotFound = "ErridnLoyalty.Mst_ReligionCategory_CheckDB_ReligionCodeNotFound";
    public const string Mst_ReligionCategory_CheckDB_ReligionCodeExist = "ErridnLoyalty.Mst_ReligionCategory_CheckDB_ReligionCodeExist";
    public const string Mst_ReligionCategory_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_ReligionCategory_CheckDB_FlagActiveNotMatched";
    public const string Mst_ReligionCategory_Get = "ErridnLoyalty.Mst_ReligionCategory_Get";
    public const string WAS_Mst_ReligionCategory_Get = "ErridnLoyalty.WAS_Mst_ReligionCategory_Get";

    // Wave 14: Mst_ResignReason (Error.HRM.cs:206-244)
    public const string Mst_ResignReason_CheckDB_ReasonIDNotFound = "ErridnLoyalty.Mst_ResignReason_CheckDB_ReasonIDNotFound";
    public const string Mst_ResignReason_CheckDB_ReasonIDExist = "ErridnLoyalty.Mst_ResignReason_CheckDB_ReasonIDExist";
    public const string Mst_ResignReason_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_ResignReason_CheckDB_FlagActiveNotMatched";
    public const string Mst_ResignReason_CheckDB_ResignReasonNotFound = "ErridnLoyalty.Mst_ResignReason_CheckDB_ResignReasonNotFound";
    public const string Mst_ResignReason_CheckDB_ResignReasonExist = "ErridnLoyalty.Mst_ResignReason_CheckDB_ResignReasonExist";
    public const string Mst_ResignReason_Get = "ErridnLoyalty.Mst_ResignReason_Get";
    public const string WAS_Mst_ResignReason_Get = "ErridnLoyalty.WAS_Mst_ResignReason_Get";
    public const string WAS_Mst_ResignReason_Create = "ErridnLoyalty.WAS_Mst_ResignReason_Create";
    public const string Mst_ResignReason_Create = "ErridnLoyalty.Mst_ResignReason_Create";
    public const string Mst_ResignReason_CreateX_InvalidOrgID = "ErridnLoyalty.Mst_ResignReason_CreateX_InvalidOrgID";
    public const string Mst_ResignReason_CreateX_InvalidReasonID = "ErridnLoyalty.Mst_ResignReason_CreateX_InvalidReasonID";
    public const string Mst_ResignReason_CreateX_InvalidResignReason = "ErridnLoyalty.Mst_ResignReason_CreateX_InvalidResignReason";
    public const string Mst_ResignReason_Update = "ErridnLoyalty.Mst_ResignReason_Update";
    public const string WAS_Mst_ResignReason_Update = "ErridnLoyalty.WAS_Mst_ResignReason_Update";
    public const string Mst_ResignReason_UpdateX_InvalidResignReason = "ErridnLoyalty.Mst_ResignReason_UpdateX_InvalidResignReason";
    public const string WAS_Mst_ResignReason_Delete = "ErridnLoyalty.WAS_Mst_ResignReason_Delete";
    public const string Mst_ResignReason_Delete = "ErridnLoyalty.Mst_ResignReason_Delete";

    // Wave 14: Mst_SkillGroup (Error.HRM.cs:995-1006)
    public const string Mst_SkillGroup_CheckDB_SkillGroupCodeNotFound = "ErridnLoyalty.Mst_SkillGroup_CheckDB_SkillGroupCodeNotFound";
    public const string Mst_SkillGroup_CheckDB_SkillGroupCodeExist = "ErridnLoyalty.Mst_SkillGroup_CheckDB_SkillGroupCodeExist";
    public const string Mst_SkillGroup_CheckDB_FlagActiveNotMatched = "ErridnLoyalty.Mst_SkillGroup_CheckDB_FlagActiveNotMatched";
    public const string Mst_SkillGroup_Get = "ErridnLoyalty.Mst_SkillGroup_Get";
    public const string WAS_Mst_SkillGroup_Get = "ErridnLoyalty.WAS_Mst_SkillGroup_Get";

    // Wave 15: Mst_GovTaxID, Mst_InventoryBlock, Mst_NNTType, Sys_Modules, MasterServer, ReportServer
    public const string Mst_GovTaxID_Get = "ErridnLoyalty.Mst_GovTaxID_Get";
    public const string Mst_GovTaxID_CheckDB_GovTaxIDExist = "ErridnLoyalty.Mst_GovTaxID_CheckDB_GovTaxIDExist";
    public const string Mst_GovTaxID_CheckDB_GovTaxIDNotFound = "ErridnLoyalty.Mst_GovTaxID_CheckDB_GovTaxIDNotFound";
    public const string Mst_InventoryBlock_Get = "ErridnLoyalty.Mst_InventoryBlock_Get";
    public const string Mst_InventoryBlock_CheckDB_InvBlockCodeExist = "ErridnLoyalty.Mst_InventoryBlock_CheckDB_InvBlockCodeExist";
    public const string Mst_InventoryBlock_CheckDB_InvBlockCodeNotFound = "ErridnLoyalty.Mst_InventoryBlock_CheckDB_InvBlockCodeNotFound";
    public const string Mst_NNTType_Get = "ErridnLoyalty.Mst_NNTType_Get";
    public const string Mst_NNTType_CheckDB_NNTTypeExist = "ErridnLoyalty.Mst_NNTType_CheckDB_NNTTypeExist";
    public const string Mst_NNTType_CheckDB_NNTTypeNotFound = "ErridnLoyalty.Mst_NNTType_CheckDB_NNTTypeNotFound";
    public const string Sys_Modules_Get = "ErridnLoyalty.Sys_Modules_Get";
    public const string Sys_Modules_CheckDB_ModuleCodeExist = "ErridnLoyalty.Sys_Modules_CheckDB_ModuleCodeExist";
    public const string Sys_Modules_CheckDB_ModuleCodeNotFound = "ErridnLoyalty.Sys_Modules_CheckDB_ModuleCodeNotFound";
    public const string MasterServer_AuthFailed = "ErridnLoyalty.MasterServer_AuthFailed";
    public const string ReportServer_QueryError = "ErridnLoyalty.ReportServer_QueryError";
}

/// <summary>
/// Bảng Crd_Member (89 cột DB) — port 1:1 từ 12.Dev.Common/idn.Loyalty.Common/Models/Loyalty/Crd_Member.cs
/// và DDL 05.Refs.Biz/Migrate/Script.HuongTTT/20221108.z11.Crd_Member.Crd_Card.sql:89-168 + ALTER 2023-2026.
/// </summary>
[Table("Crd_Member")]
public class CrdMemberEntity
{
    [Key, MaxLength(50)]
    public string MemberNo { get; set; } = "";                      // Mã hội viên (PK) — Crd_Member.cs:11
    [MaxLength(50)] public string NetworkID { get; set; } = "";     // Mã mạng lưới — Crd_Member.cs:12
    [MaxLength(50)] public string OrgID { get; set; } = "";         // Mã tổ chức/đơn vị — Crd_Member.cs:13
    [MaxLength(50)] public string DLCodeRegis { get; set; } = "";   // Đại lý đăng ký hội viên — Crd_Member.cs:14
    [MaxLength(50)] public string? DLCodeExceptionally { get; set; }// Đại lý đặc cách — Crd_Member.cs:15
    [MaxLength(30)] public string RegistrationDate { get; set; } = ""; // Ngày đăng ký hội viên — Crd_Member.cs:16
    [MaxLength(50)] public string CustomerCode { get; set; } = "";  // Mã khách hàng — Crd_Member.cs:17
    [MaxLength(50)] public string ProvinceCode { get; set; } = "";  // Mã Tỉnh/TP — Crd_Member.cs:18
    [MaxLength(50)] public string DistrictCode { get; set; } = "";  // Mã Quận/huyện — Crd_Member.cs:19
    [MaxLength(50)] public string? UserCode_Member { get; set; }    // Mã tài khoản hội viên — Crd_Member.cs:20
    [MaxLength(200)] public string MemberName { get; set; } = "";   // Tên hội viên/Tên khách hàng — Crd_Member.cs:21
    [MaxLength(20)] public string? MemberGender { get; set; }       // Giới tính — Crd_Member.cs:22
    [MaxLength(50)] public string IDCardNo { get; set; } = "";      // CMT/CCCD — Crd_Member.cs:23
    [MaxLength(50)] public string PhoneNo { get; set; } = "";       // Số điện thoại — Crd_Member.cs:24
    [MaxLength(30)] public string DateOfBirth { get; set; } = "";   // Ngày sinh — Crd_Member.cs:25
    [MaxLength(400)] public string MemAddress { get; set; } = "";   // Địa chỉ — Crd_Member.cs:26
    [MaxLength(50)] public string CarNo { get; set; } = "";         // Biển số xe — Crd_Member.cs:27
    [MaxLength(50)] public string VIN { get; set; } = "";           // Số khung (VIN) — Crd_Member.cs:28
    [MaxLength(50)] public string ModelCode { get; set; } = "";     // Mã model xe — Crd_Member.cs:29
    [MaxLength(200)] public string? ModelName { get; set; }         // Tên model xe — Crd_Member.cs:30
    [MaxLength(50)] public string TradeMarkCode { get; set; } = ""; // Hiệu xe — Crd_Member.cs:31
    [MaxLength(30)] public string? EffDateStart { get; set; }       // Ngày hiệu lực kỳ xét hạng từ — Crd_Member.cs:32
    [MaxLength(30)] public string? EffDateEnd { get; set; }         // Ngày hiệu lực kỳ xét hạng đến — Crd_Member.cs:33

    // Điểm / tiền / lượt dịch vụ trong kỳ (dùng double? tránh bẫy SQLite decimal TEXT)
    public double? PointTotal { get; set; }                         // Điểm giao dịch trong kỳ — Crd_Member.cs:34
    public double? PointBlock { get; set; }                         // Điểm phong tỏa — Crd_Member.cs:35
    public double? PointAvail { get; set; }                         // Điểm khả dụng — Crd_Member.cs:36
    public double? AmountTotal { get; set; }                        // Tiền giao dịch trong kỳ — Crd_Member.cs:37
    public double? AmountBlock { get; set; }                        // Tiền phong tỏa — Crd_Member.cs:38
    public double? AmountAvail { get; set; }                        // Doanh thu xét hạng trong kỳ — Crd_Member.cs:39
    public double? QtyVisitTotal { get; set; }                      // Số lần ghé thăm trong kỳ — Crd_Member.cs:40
    public double? QtyVisitBlock { get; set; }                      // Số lượt ghé thăm phong tỏa — Crd_Member.cs:41
    public double? QtyVisitAvail { get; set; }                      // Số lượt dịch vụ khả dụng — Crd_Member.cs:42

    // Đầu kỳ / cuối kỳ
    public double? PointBegin { get; set; }                         // Điểm đầu kỳ — Crd_Member.cs:43
    public double? PointEnd { get; set; }                           // Điểm cuối kỳ (điểm tích lũy tiêu dùng) — Crd_Member.cs:44
    public double? AmountBegin { get; set; }                        // Giá trị tiền đầu kỳ — Crd_Member.cs:45
    public double? AmountEnd { get; set; }                          // Giá trị tiền cuối kỳ — Crd_Member.cs:46
    public double? QtyVisitBegin { get; set; }                      // Số lần ghé thăm đầu kỳ — Crd_Member.cs:47
    public double? QtyVisitEnd { get; set; }                        // Số lần ghé thăm cuối kỳ — Crd_Member.cs:48
    public double? PointCardRank { get; set; }                      // Điểm xét hạng trong kỳ — Crd_Member.cs:49
    public double? AmountCardRank { get; set; }                     // Doanh thu xét hạng — DDL:167

    // Hạng thẻ & kích hoạt
    [MaxLength(50)] public string CardTypeUse { get; set; } = "I";  // Hạng thẻ sử dụng (I/N/S/G/P) — Crd_Member.cs:50
    [MaxLength(50)] public string CardTypeInit { get; set; } = "I"; // Hạng thẻ thực (I/N/S/G/P) — Crd_Member.cs:51
    [MaxLength(30)] public string? MemberActiveDate { get; set; }   // Ngày kích hoạt hội viên — Crd_Member.cs:52
    [MaxLength(10)] public string? FlagExceptionally { get; set; }  // Cờ đặc cách ('1'/'0') — Crd_Member.cs:53

    // Giới thiệu & khuyến mại
    [MaxLength(50)] public string? MemberNoIntro { get; set; }      // Mã hội viên giới thiệu — Crd_Member.cs:54
    [MaxLength(50)] public string? CarNoIntro { get; set; }         // Biển số hội viên giới thiệu — Crd_Member.cs:55
    public double? PointIntro { get; set; }                         // Tặng điểm giới thiệu mua xe — Crd_Member.cs:56
    public double? PointBuyCar { get; set; }                        // Tặng điểm mua xe mới — Crd_Member.cs:57
    public double? PointBuyCreta { get; set; }                      // HTV tặng điểm KM bán hàng (Creta) — Crd_Member.cs:58
    public double? PointVoucherNewCar { get; set; }                 // HTV tặng điểm Voucher xe mới (hạng sử dụng) — Crd_Member.cs:59
    public double? PointVoucher { get; set; }                       // Tổng điểm Voucher còn lại (hạng sử dụng) — Crd_Member.cs:60
    public double? PointActualVoucher { get; set; }                 // Tổng điểm Voucher còn lại (hạng thực) — Crd_Member.cs:61
    public double? PointActualVCNewCar { get; set; }                // Giá trị voucher tặng mua xe mới (hạng thực) — Crd_Member.cs:62
    [MaxLength(100)] public string? DealNo { get; set; }            // Số giao dịch bán lẻ — Crd_Member.cs:63
    [MaxLength(200)] public string? TVBHName { get; set; }          // Tên TVBH — Crd_Member.cs:64

    // Audit & Vòng đời duyệt/hủy
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";// Thời điểm tạo (UTC) — Crd_Member.cs:65
    [MaxLength(50)] public string CreateBy { get; set; } = "";      // Người tạo — Crd_Member.cs:66
    [MaxLength(30)] public string LUDTimeUTC { get; set; } = "";    // Thời điểm cập nhật (UTC) — Crd_Member.cs:67
    [MaxLength(50)] public string LUBy { get; set; } = "";          // Người cập nhật — Crd_Member.cs:68
    [MaxLength(30)] public string? InactiveDTimeUTC { get; set; }   // Thời điểm ngưng hoạt động — Crd_Member.cs:69
    [MaxLength(50)] public string? InactiveBy { get; set; }         // Người ngưng hoạt động — Crd_Member.cs:70
    [MaxLength(30)] public string? RegisAppr1DTimeUTC { get; set; } // Thời điểm duyệt 1 (đại lý) — Crd_Member.cs:71
    [MaxLength(50)] public string? RegisAppr1By { get; set; }       // Người duyệt 1 — Crd_Member.cs:72
    [MaxLength(30)] public string? RegisAppr2DTimeUTC { get; set; } // Thời điểm duyệt 2 (HTV) — Crd_Member.cs:73
    [MaxLength(50)] public string? RegisAppr2By { get; set; }       // Người duyệt 2 — Crd_Member.cs:74
    [MaxLength(30)] public string? RegisFinishDTimeUTC { get; set; }// Thời điểm hoàn tất đăng ký — Crd_Member.cs:75
    [MaxLength(50)] public string? RegisFinishBy { get; set; }      // Người hoàn tất đăng ký — Crd_Member.cs:76
    [MaxLength(30)] public string? RegisCancelDTimeUTC { get; set; }// Thời điểm hủy đăng ký — Crd_Member.cs:77
    [MaxLength(50)] public string? RegisCancelBy { get; set; }      // Người hủy đăng ký — Crd_Member.cs:78
    [MaxLength(30)] public string? ApproveDTimeUTC { get; set; }    // Thời điểm duyệt hội viên — DDL:155
    [MaxLength(50)] public string? ApproveBy { get; set; }          // Người duyệt hội viên — DDL:156
    [MaxLength(30)] public string? CancelDTimeUTC { get; set; }     // Thời điểm hủy hội viên — DDL:157
    [MaxLength(50)] public string? CancelBy { get; set; }           // Người hủy hội viên — DDL:158

    // Trạng thái & hồ sơ đính kèm
    [MaxLength(30)] public string? MemberStatus { get; set; }       // Trạng thái hội viên: PENDING/APPROVE/CANCEL — Crd_Member.cs:79
    [MaxLength(30)] public string? RegisStatus { get; set; }        // Trạng thái đăng ký: PENDING/APPROVE1/APPROVE2/FINISH/CANCEL — Crd_Member.cs:83
    [MaxLength(400)] public string? Remark { get; set; }            // Ghi chú — Crd_Member.cs:89
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }      // Log thời điểm cập nhật cuối — Crd_Member.cs:90
    [MaxLength(50)] public string? LogLUBy { get; set; }            // Log người cập nhật cuối — Crd_Member.cs:91
    [MaxLength(50)] public string? CardSourceCode { get; set; }     // Loại xét kỳ thẻ: NEW/UP/DOWN/KEEP/RENEW — DDL:164
    [MaxLength(30)] public string? CardStatus { get; set; }         // Trạng thái thẻ: PENDING/APPROVE/CANCEL — DDL:165
    [MaxLength(10)] public string? FlagExceptionCard { get; set; }  // Cờ thẻ đặc cách — DDL:166
    [MaxLength(400)] public string? MemberFilePath { get; set; }    // Đường dẫn file đính kèm — Crd_Member.cs:106
    [MaxLength(200)] public string? MemberFileName { get; set; }    // Tên file đính kèm — Crd_Member.cs:107

    // Mở thẻ online (20231019) & thông tin xe mở rộng (20260803)
    [MaxLength(30)] public string? SourceRegisType { get; set; }    // Nguồn mở thẻ: OFF/ON — Crd_Member.cs:114
    [MaxLength(100)] public string? ReqMemberRegisterCodeSys { get; set; } // Số yêu cầu mở thẻ online — Crd_Member.cs:115
    [MaxLength(100)] public string? ReqMemberRegisterCodeOS { get; set; }  // Mã yêu cầu mở thẻ từ HyundaiMe — Crd_Member.cs:116
    [MaxLength(30)] public string? PurchaseType { get; set; }       // Loại thẻ: BUYNEW/BUYADD/BUYUSED/EXCHANGE — Crd_Member.cs:117
    [MaxLength(30)] public string? WarrantyExpiryDate { get; set; } // Ngày hết hạn bảo hành — Crd_Member.cs:119
    [MaxLength(30)] public string? InvoiceDate { get; set; }        // Ngày hóa đơn — Crd_Member.cs:120
    [MaxLength(50)] public string? DLCodeRequest { get; set; }      // Đại lý yêu cầu hủy/thay đổi — Card.cs:14547
    [MaxLength(30)] public string? CalcDTimeUTC { get; set; }       // Thời điểm tính toán/kích hoạt điểm — Card.cs
    public double? PointOpenCard { get; set; }                      // Điểm tặng mở thẻ mới — Card.cs:16715
    public double? PointDebtBalance { get; set; }                   // Nợ điểm âm khi hủy RO đã tiêu — Wave 1B
    [MaxLength(1)] public string? IsFrozen { get; set; } = "0";     // Cờ đóng băng ví điểm ('1'/'0') — Wave 1B
}

/// <summary>
/// Bảng Crd_Card (43 cột DB) — kỳ xét hạng / thẻ hội viên, được sinh tự động khi Save/SaveAndApprove/AddAndApprByDMS
/// và kích hoạt khi Finish. Port 1:1 từ Crd_Card.cs và DDL 20221108.z11.Crd_Member.Crd_Card.sql:34-77.
/// </summary>
[Table("Crd_Card")]
public class CrdCardEntity
{
    [Key, MaxLength(50)] public string CardNo { get; set; } = "";   // Mã thẻ/kỳ xét hạng (PK)
    [MaxLength(50)] public string? CardNoPrev { get; set; }         // Mã thẻ kỳ trước
    [MaxLength(50)] public string NetworkID { get; set; } = "";     // Mã mạng lưới
    [MaxLength(50)] public string MemberNo { get; set; } = "";      // Mã hội viên (FK)
    [MaxLength(50)] public string CardSourceCode { get; set; } = "NEW"; // NEW/UP/DOWN/KEEP/RENEW
    [MaxLength(50)] public string? RankPolicyCode { get; set; }     // Mã chính sách xếp hạng
    [MaxLength(50)] public string? DLCodeExceptionally { get; set; }// Đại lý đặc cách
    public double? PointBonus { get; set; }                         // Điểm thưởng
    public double? PointPurchaseAddCar { get; set; }                // Điểm thưởng mua thêm xe
    [MaxLength(30)] public string? EffDateStart { get; set; }       // Ngày bắt đầu hiệu lực
    [MaxLength(30)] public string? EffDateEnd { get; set; }         // Ngày kết thúc hiệu lực
    public double? PointTotal { get; set; }                         // Điểm tiêu dùng trong kỳ
    public double? PointBlock { get; set; }                         // Điểm phong tỏa
    public double? PointAvail { get; set; }                         // Điểm tiêu dùng còn lại
    public double? AmountTotal { get; set; }                        // Giá trị tích lũy trong kỳ
    public double? AmountBlock { get; set; }                        // Tiền phong tỏa
    public double? AmountAvail { get; set; }                        // Doanh thu xét hạng trong kỳ
    public double? QtyVisitTotal { get; set; }                      // Số lượt dịch vụ
    public double? QtyVisitBlock { get; set; }                      // Số lượt dịch vụ phong tỏa
    public double? QtyVisitAvail { get; set; }                      // Số lượt dịch vụ khả dụng
    public double? PointCardRank { get; set; }                      // Điểm xét hạng
    public double? TotalAmountPeriod { get; set; }                  // Tổng doanh thu kỳ
    [MaxLength(50)] public string CardTypeUse { get; set; } = "I";  // Hạng sử dụng
    [MaxLength(50)] public string CardTypeInit { get; set; } = "I"; // Hạng thực
    [MaxLength(50)] public string? CardTypeUsePrev { get; set; }    // Hạng sử dụng kỳ trước
    [MaxLength(50)] public string? CardTypeInitPrev { get; set; }   // Hạng thực kỳ trước
    [MaxLength(30)] public string? CardActiveDate { get; set; }     // Ngày kích hoạt thẻ
    [MaxLength(10)] public string? FlagExceptionally { get; set; }  // Cờ đặc cách
    [MaxLength(50)] public string? CardTypeUseExpect { get; set; }  // Hạng sử dụng dự kiến
    [MaxLength(50)] public string? CardTypeInitExpect { get; set; } // Hạng thực dự kiến
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";// Thời điểm tạo
    [MaxLength(50)] public string? CreateBy { get; set; }           // Người tạo
    [MaxLength(30)] public string LUDTimeUTC { get; set; } = "";    // Thời điểm cập nhật
    [MaxLength(50)] public string LUBy { get; set; } = "";          // Người cập nhật
    [MaxLength(30)] public string? ApproveDTimeUTC { get; set; }    // Thời điểm duyệt
    [MaxLength(50)] public string? ApproveBy { get; set; }          // Người duyệt
    [MaxLength(30)] public string? CancelDTimeUTC { get; set; }     // Thời điểm hủy
    [MaxLength(50)] public string? CancelBy { get; set; }           // Người hủy
    [MaxLength(30)] public string? CardStatus { get; set; }         // PENDING/APPROVE/CANCEL
    [MaxLength(400)] public string? Remark { get; set; }            // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }      // Log thời điểm cập nhật
    [MaxLength(50)] public string? LogLUBy { get; set; }            // Log người cập nhật
    [MaxLength(30)] public string? RankActionType { get; set; }     // Hành động xét hạng (NEW/UP/DOWN/KEEP/RENEW)
    [MaxLength(50)] public string? OrgID { get; set; }              // Mã tổ chức/đơn vị (SPEC Wave 2)
    [MaxLength(50)] public string? ObjectCode { get; set; }         // Mã đối tượng (SPEC Wave 2)
}

/// <summary>
/// Bảng Map_QueryDealer_Member (8 cột DB) — phân quyền đại lý truy vấn hội viên,
/// được tạo tự động khi Finish/AddAndApprByDMS và tra cứu bởi GetDetailForDMS.
/// </summary>
[Table("Map_QueryDealer_Member")]
public class MapQueryDealerMemberEntity
{
    [MaxLength(50)] public string DLCPCode { get; set; } = "";      // Mã đại lý truy vấn (PK1)
    [MaxLength(50)] public string MemberNo { get; set; } = "";      // Mã hội viên (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";     // Mã mạng lưới
    [MaxLength(30)] public string QueryDate { get; set; } = "";     // Ngày ghi nhận truy vấn
    [MaxLength(400)] public string? Remark { get; set; }            // Ghi chú
    [MaxLength(10)] public string? FlagActive { get; set; }         // Cờ hiệu lực ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }      // Thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }            // Người cập nhật cuối
}

/// <summary>
/// Bảng Crd_CardTransaction (66 cột DB) — sổ cái giao dịch điểm hội viên,
/// sinh side-effect khi Finish (SALES/INTRODUCTION/KMBH/VOUCHERXM) và dùng cho Distribution.
/// </summary>
[Table("Crd_CardTransaction")]
public class CrdCardTransactionEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long AutoId { get; set; }                                // Khóa tự tăng (PK)
    [MaxLength(100)] public string RefNo { get; set; } = "";        // Số tham chiếu giao dịch
    [MaxLength(50)] public string ProjectCode { get; set; } = "LOYALTY"; // Mã dự án
    [MaxLength(50)] public string NetworkID { get; set; } = "";     // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";         // Mã tổ chức
    [MaxLength(50)] public string DLCode { get; set; } = "";        // Mã đại lý phát sinh
    [MaxLength(50)] public string MemberNo { get; set; } = "";      // Mã hội viên
    [MaxLength(50)] public string CardNo { get; set; } = "";        // Mã thẻ hội viên
    [MaxLength(50)] public string CardSourceCode { get; set; } = "NEW"; // Loại kỳ thẻ
    [MaxLength(50)] public string CardTypeUse { get; set; } = "I";  // Hạng sử dụng
    [MaxLength(50)] public string CardTypeInit { get; set; } = "I"; // Hạng thực
    [MaxLength(50)] public string DealPointType { get; set; } = ""; // Loại giao dịch điểm
    [MaxLength(50)] public string? PrProgramCode { get; set; }      // Mã chương trình ưu đãi
    [MaxLength(30)] public string EffDateStart { get; set; } = "";  // Ngày bắt đầu kỳ
    [MaxLength(30)] public string EffDateEnd { get; set; } = "";    // Ngày kết thúc kỳ
    [MaxLength(30)] public string? UsePrmDTime { get; set; }        // Thời điểm dùng ưu đãi
    public double? PointChTotal { get; set; }                       // Điểm biến động tổng
    public double? PointChBlock { get; set; }                       // Điểm biến động phong tỏa
    public double? AmountChTotal { get; set; }                      // Tiền biến động tổng
    public double? AmountChBlock { get; set; }                      // Tiền biến động phong tỏa
    public double? QtyVisitChTotal { get; set; }                    // Lượt dịch vụ biến động
    public double? QtyVisitChBlock { get; set; }                    // Lượt dịch vụ phong tỏa
    public double? QtyPrChTotal { get; set; }                       // SL ưu đãi biến động
    public double? QtyPrChBlock { get; set; }                       // SL ưu đãi phong tỏa
    public double? QtyPrUsed { get; set; }                          // SL ưu đãi đã dùng
    public double? PointRef { get; set; }                           // Điểm tham chiếu
    public double? AmountRef { get; set; }                          // Doanh thu tham chiếu
    public double? PolicyPointUnit { get; set; }                    // Đơn vị điểm chính sách
    public double? PolicyAmountUnit { get; set; }                   // Đơn vị tiền chính sách
    [MaxLength(50)] public string? PolicyCode { get; set; }         // Mã chính sách
    public double? ParamPointUnit { get; set; }                     // Đơn vị điểm tham số
    public double? ParamAmountUnit { get; set; }                    // Đơn vị tiền tham số
    [MaxLength(50)] public string? ParamCode { get; set; }          // Mã tham số
    [MaxLength(10)] public string? FlagViewUI { get; set; }         // Hiển thị UI ('1'/'0')
    [MaxLength(10)] public string? FlagPoint { get; set; }          // Cờ tác động điểm
    [MaxLength(10)] public string? FlagAmount { get; set; }         // Cờ tác động tiền
    [MaxLength(10)] public string? FlagPr { get; set; }             // Cờ tác động ưu đãi
    [MaxLength(100)] public string? FunctionName { get; set; }      // Tên hàm sinh giao dịch
    [MaxLength(50)] public string? FunctionActionType { get; set; } // Loại hành động
    [MaxLength(400)] public string? FunctionRemark { get; set; }    // Diễn giải giao dịch
    [MaxLength(50)] public string? RefType { get; set; }            // Loại chứng từ tham chiếu
    [MaxLength(100)] public string? RefCode00 { get; set; }         // Tham chiếu 00
    [MaxLength(100)] public string? RefCode01 { get; set; }         // Tham chiếu 01
    [MaxLength(100)] public string? RefCode02 { get; set; }         // Tham chiếu 02
    [MaxLength(100)] public string? RefCode03 { get; set; }         // Tham chiếu 03
    [MaxLength(100)] public string? RefCode04 { get; set; }         // Tham chiếu 04
    [MaxLength(100)] public string? RefCode05 { get; set; }         // Tham chiếu 05
    [MaxLength(100)] public string? RefCode06 { get; set; }         // Tham chiếu 06
    [MaxLength(100)] public string? RefCode07 { get; set; }         // Tham chiếu 07
    [MaxLength(100)] public string? RefCode08 { get; set; }         // Tham chiếu 08
    [MaxLength(100)] public string? RefCode09 { get; set; }         // Tham chiếu 09
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";// Thời điểm tạo
    [MaxLength(50)] public string CreateBy { get; set; } = "";      // Người tạo
    [MaxLength(30)] public string LUDTimeUTC { get; set; } = "";    // Thời điểm cập nhật
    [MaxLength(50)] public string LUBy { get; set; } = "";          // Người cập nhật
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }      // Log thời điểm cập nhật
    [MaxLength(50)] public string? LogLUBy { get; set; }            // Log người cập nhật
    public double? PointChRankTotal { get; set; }                   // Điểm biến động xét hạng
    [MaxLength(30)] public string? PointExpiryDTime { get; set; }   // Thời điểm hết hạn điểm
    [MaxLength(30)] public string? PointExpiryDTimeSync { get; set; }// Thời điểm đồng bộ hết hạn điểm
    public double? PointChTotalInit { get; set; }                   // Điểm biến động thực
    public double? AmountChTotalInit { get; set; }                  // Tiền biến động thực
    public double? PointChTotalDiffer { get; set; }                 // Chênh lệch điểm
    public double? AmountChTotalDiffer { get; set; }                // Chênh lệch tiền
    public double? AmountAvailPrevious { get; set; }                // Tiền khả dụng trước giao dịch
    public long? ReversalOfAutoId { get; set; }                     // AutoId bút toán gốc bị đảo — Wave 1B
    [MaxLength(1)] public string? IsReversed { get; set; } = "0";   // Đã bị đảo bút toán ('1'/'0') — Wave 1B
    [MaxLength(100)] public string? MakerUserCode { get; set; }     // Người lập — Wave 1B
    [MaxLength(100)] public string? CheckerUserCode { get; set; }   // Người duyệt — Wave 1B
}

/// <summary>
/// Bảng Mst_NNT (48 cột DB) — Danh mục doanh nghiệp / đại lý / đơn vị (Người nộp thuế).
/// Port 1:1 từ 12.Dev.Common/idn.Loyalty.Common/Models/Mst_NNT.cs và Master.cs / Master.1.cs.
/// </summary>
[Table("Mst_NNT")]
public class MstNntEntity
{
    [Key, MaxLength(50)]
    public string MST { get; set; } = "";                           // Mã số thuế (PK) — Mst_NNT.cs:11
    [MaxLength(50)] public string OrgID { get; set; } = "";         // Mã OrgID — Mst_NNT.cs:13
    [MaxLength(300)] public string NNTFullName { get; set; } = "";  // Tên đầy đủ doanh nghiệp — Mst_NNT.cs:15
    [MaxLength(150)] public string? NNTShortName { get; set; }      // Tên viết tắt doanh nghiệp — Mst_NNT.cs:16
    [MaxLength(50)] public string NetworkID { get; set; } = "";     // Mã mạng lưới — Mst_NNT.cs:18
    [MaxLength(50)] public string? MSTParent { get; set; }          // Đơn vị trực thuộc (MST cha) — Mst_NNT.cs:20
    [MaxLength(300)] public string? MSTBUCode { get; set; }         // Đường dẫn phân cấp BU (tính bởi Mst_NNT_UpdBU) — Mst_NNT.cs:22
    [MaxLength(300)] public string? MSTBUPattern { get; set; }      // Pattern phân cấp BU (MSTBUCode + '%') — Mst_NNT.cs:24
    public int MSTLevel { get; set; } = 1;                          // Cấp độ trong cây tổ chức — Mst_NNT.cs:26
    [MaxLength(50)] public string? ProvinceCode { get; set; }       // Mã Tỉnh/TP — Mst_NNT.cs:28
    [MaxLength(50)] public string? DistrictCode { get; set; }       // Mã Quận/Huyện — Mst_NNT.cs:30
    [MaxLength(50)] public string? DLCode { get; set; }             // Mã đại lý — Mst_NNT.cs:34
    [MaxLength(400)] public string? NNTAddress { get; set; }        // Địa chỉ doanh nghiệp — Mst_NNT.cs:36
    [MaxLength(50)] public string? NNTMobile { get; set; }          // Điện thoại di động — Mst_NNT.cs:38
    [MaxLength(50)] public string? NNTPhone { get; set; }           // Điện thoại cố định — Mst_NNT.cs:40
    [MaxLength(50)] public string? NNTFax { get; set; }             // Số Fax — Mst_NNT.cs:42
    [MaxLength(200)] public string? PresentBy { get; set; }         // Người đại diện pháp luật — Mst_NNT.cs:44
    [MaxLength(100)] public string? BusinessRegNo { get; set; }     // Số giấy phép kinh doanh — Mst_NNT.cs:46
    [MaxLength(100)] public string? NNTPosition { get; set; }       // Chức vụ người đại diện — Mst_NNT.cs:48
    [MaxLength(50)] public string? PresentIDNo { get; set; }        // Số giấy tờ tùy thân người đại diện — Mst_NNT.cs:50
    [MaxLength(50)] public string? PresentIDType { get; set; }      // Loại giấy tờ tùy thân — Mst_NNT.cs:52
    [MaxLength(50)] public string? GovTaxID { get; set; }           // Mã cơ quan thuế quản lý — Mst_NNT.cs:54
    [MaxLength(200)] public string? ContactName { get; set; }       // Tên người liên hệ — Mst_NNT.cs:56
    [MaxLength(50)] public string? ContactPhone { get; set; }       // Điện thoại người liên hệ — Mst_NNT.cs:58
    [MaxLength(150)] public string? ContactEmail { get; set; }      // Email người liên hệ — Mst_NNT.cs:60
    [MaxLength(200)] public string? Website { get; set; }           // Website — Mst_NNT.cs:62
    [MaxLength(100)] public string? CANumber { get; set; }          // Số chứng thư số (CTS) — Mst_NNT.cs:64
    [MaxLength(200)] public string? CAOrg { get; set; }             // Tổ chức cấp CTS — Mst_NNT.cs:66
    [MaxLength(30)] public string? CAEffDTimeUTCStart { get; set; } // Hiệu lực CTS từ — Mst_NNT.cs:68
    [MaxLength(30)] public string? CAEffDTimeUTCEnd { get; set; }   // Hiệu lực CTS đến — Mst_NNT.cs:70
    [MaxLength(50)] public string? PackageCode { get; set; }        // Mã gói dịch vụ — Mst_NNT.cs:72
    [MaxLength(30)] public string? CreatedDate { get; set; }        // Ngày tạo — Mst_NNT.cs:74
    [MaxLength(30)] public string? CreateDTimeUTC { get; set; }     // Thời điểm tạo (UTC) — Master.1.cs:2414
    [MaxLength(50)] public string? CreateBy { get; set; }           // Người tạo — Mst_NNT.cs:78
    [MaxLength(100)] public string? AccNo { get; set; }             // Số tài khoản ngân hàng — Mst_NNT.cs:80
    [MaxLength(200)] public string? AccHolder { get; set; }         // Chủ tài khoản — Mst_NNT.cs:82
    [MaxLength(200)] public string? BankName { get; set; }          // Tên ngân hàng — Mst_NNT.cs:84
    [MaxLength(50)] public string? BizType { get; set; }            // Loại hình tổ chức — Mst_NNT.cs:86
    [MaxLength(50)] public string? BizFieldCode { get; set; }       // Lĩnh vực hoạt động — Mst_NNT.cs:88
    [MaxLength(50)] public string? BizSizeCode { get; set; }        // Quy mô tổ chức — Mst_NNT.cs:90
    [MaxLength(50)] public string? DealerType { get; set; }         // Loại đại lý (NPP/NCC/DEALER) — Mst_NNT.cs:92
    [MaxLength(50)] public string? AreaCode { get; set; }           // Mã vùng thị trường — Mst_NNT.cs:93
    [MaxLength(30)] public string? RegisterStatus { get; set; }     // Trạng thái đăng ký: PENDING/APPROVE/INSERTMQ/CANCEL/FINISH/ERROR — Mst_NNT.cs:95
    [MaxLength(10)] public string? TCTStatus { get; set; }          // Trạng thái TCT ('1'/'0') — Mst_NNT.cs:97
    [MaxLength(10)] public string? FlagActive { get; set; }         // Cờ hoạt động ('1'/'0') — Mst_NNT.cs:99
    [MaxLength(400)] public string? Remark { get; set; }            // Ghi chú — Mst_NNT.cs:101
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }      // Thời điểm cập nhật cuối — Mst_NNT.cs:103
    [MaxLength(50)] public string? LogLUBy { get; set; }            // Người cập nhật cuối — Mst_NNT.cs:105
    [MaxLength(50)] public string? DepartmentCode { get; set; }     // Mã bộ phận mặc định — Mst_NNT.cs:114
    [MaxLength(200)] public string? DepartmentName { get; set; }    // Tên bộ phận mặc định — Mst_NNT.cs:115
    public int? QtyLicense { get; set; }                            // Số lượng bản quyền — Mst_NNT.cs:129
    [MaxLength(300)] public string? CTSPath { get; set; }           // Đường dẫn file CTS — Mst_NNT.cs:131
    [MaxLength(100)] public string? OrgIDSln { get; set; }          // Mã OrgID solution — Mst_NNT.cs:139
}

/// <summary>
/// Bảng Mst_RankPolicy (17 cột DB) — Chính sách ngưỡng lên hạng / duy trì hạng theo từng hạng thẻ (I/N/S/G/P).
/// Port 1:1 từ 12.Dev.Common/idn.Loyalty.Common/Models/Loyalty/Mst_RankPolicy.cs.
/// </summary>
[Table("Mst_RankPolicy")]
public class MstRankPolicyEntity
{
    [Key, MaxLength(50)] public string CardType { get; set; } = ""; // Mã hạng thẻ (PK): I/N/S/G/P — Mst_RankPolicy.cs:11
    [MaxLength(50)] public string RankPolicyCode { get; set; } = "RP2022"; // Mã chính sách xếp hạng — Mst_RankPolicy.cs:12
    public int Value { get; set; }                                  // Thứ tự bậc hạng (I=1, N=5, S=10, G=20, P=30) — Mst_RankPolicy.cs:13
    [MaxLength(50)] public string NetworkID { get; set; } = "";     // Mã mạng lưới — Mst_RankPolicy.cs:14
    public double PointUpBegin { get; set; }                        // Điểm xét hạng tối thiểu để nâng hạng — Mst_RankPolicy.cs:15
    public double PointUpEnd { get; set; }                          // Điểm xét hạng tối đa nâng hạng — Mst_RankPolicy.cs:16
    public double QtyVisitUpBegin { get; set; }                     // Số lượt dịch vụ tối thiểu để nâng hạng — Mst_RankPolicy.cs:17
    public double QtyVisitUpEnd { get; set; }                       // Số lượt dịch vụ tối đa nâng hạng — Mst_RankPolicy.cs:18
    public double PointKeepBegin { get; set; }                      // Điểm xét hạng tối thiểu để duy trì hạng — Mst_RankPolicy.cs:19
    public double PointKeepEnd { get; set; }                        // Điểm xét hạng tối đa duy trì hạng — Mst_RankPolicy.cs:20
    public double QtyVisitKeepBegin { get; set; }                   // Số lượt dịch vụ tối thiểu để duy trì hạng — Mst_RankPolicy.cs:21
    public double QtyVisitKeepEnd { get; set; }                     // Số lượt dịch vụ tối đa duy trì hạng — Mst_RankPolicy.cs:22
    public int QtyMonth { get; set; } = 12;                         // Thời gian duy trì kỳ (tháng) — Mst_RankPolicy.cs:23
    [MaxLength(10)] public string FlagActive { get; set; } = "1";   // Cờ kích hoạt ('1'/'0') — Mst_RankPolicy.cs:24
    [MaxLength(400)] public string? Remark { get; set; }            // Ghi chú — Mst_RankPolicy.cs:25
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }      // Thời điểm cập nhật cuối — Mst_RankPolicy.cs:26
    [MaxLength(50)] public string? LogLUBy { get; set; }            // Người cập nhật cuối — Mst_RankPolicy.cs:27
}

/// <summary>
/// Bảng Crd_CardRank (22 cột DB) — Nhật ký xét/thay đổi hạng thẻ (UP/KEEP/DOWN).
/// Port 1:1 từ Crd_CardRank.cs và DDL 20221026.z11.UpdDB.51.CardRank.Loyalty.sql:294-317.
/// </summary>
[Table("Crd_CardRank")]
public class CrdCardRankEntity
{
    [Key, MaxLength(50)] public string CardRankNo { get; set; } = ""; // Mã phiếu xét hạng (PK) — Crd_CardRank.cs:11
    [MaxLength(50)] public string NetworkID { get; set; } = "";     // Mã mạng lưới — Crd_CardRank.cs:12
    [MaxLength(50)] public string OrgID { get; set; } = "";         // Mã tổ chức — Crd_CardRank.cs:13
    [MaxLength(50)] public string? RankPolicyCode { get; set; }     // Mã chính sách xếp hạng — Crd_CardRank.cs:14
    [MaxLength(50)] public string CardSourceCode { get; set; } = ""; // UP/KEEP/DOWN/NEW — Crd_CardRank.cs:15
    [MaxLength(50)] public string DealPointType { get; set; } = "LOYALTY"; // Loại giao dịch — Crd_CardRank.cs:16
    [MaxLength(200)] public string FunctionName { get; set; } = ""; // Tên hàm thực thi — Crd_CardRank.cs:17
    [MaxLength(200)] public string FunctionActionType { get; set; } = ""; // Hành động — Crd_CardRank.cs:18
    [MaxLength(200)] public string? FunctionRemark { get; set; }    // Diễn giải / ms thực thi — Crd_CardRank.cs:19
    [MaxLength(100)] public string RefType { get; set; } = "ADD";   // Loại tham chiếu — Crd_CardRank.cs:20
    [MaxLength(100)] public string? RefCode00 { get; set; }         // Mã tham chiếu 00 — Crd_CardRank.cs:21
    [MaxLength(100)] public string? RefCode01 { get; set; }         // Mã tham chiếu 01 — Crd_CardRank.cs:22
    [MaxLength(100)] public string? RefCode02 { get; set; }         // Mã tham chiếu 02 — Crd_CardRank.cs:23
    [MaxLength(100)] public string? RefCode03 { get; set; }         // Mã tham chiếu 03 — Crd_CardRank.cs:24
    [MaxLength(100)] public string? RefCode04 { get; set; }         // Mã tham chiếu 04 — Crd_CardRank.cs:25
    [MaxLength(100)] public string? RefCode05 { get; set; }         // Mã tham chiếu 05 — Crd_CardRank.cs:26
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";// Thời điểm tạo (UTC) — Crd_CardRank.cs:27
    [MaxLength(50)] public string CreateBy { get; set; } = "";      // Người tạo — Crd_CardRank.cs:28
    [MaxLength(30)] public string LUDTimeUTC { get; set; } = "";    // Thời điểm cập nhật (UTC) — Crd_CardRank.cs:29
    [MaxLength(50)] public string LUBy { get; set; } = "";          // Người cập nhật — Crd_CardRank.cs:30
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }      // Log thời điểm cập nhật — Crd_CardRank.cs:31
    [MaxLength(50)] public string? LogLUBy { get; set; }            // Log người cập nhật — Crd_CardRank.cs:32
}

/// <summary>
/// Bảng Crd_CardBefore (43 cột DB) — Snapshot trạng thái thẻ TRƯỚC khi xét hạng.
/// Port 1:1 từ Crd_CardBefore.cs và DDL 20221026.z11.UpdDB.51.CardRank.Loyalty.sql:150-194.
/// </summary>
[Table("Crd_CardBefore")]
public class CrdCardBeforeEntity
{
    [MaxLength(50)] public string CardRankNo { get; set; } = "";    // Mã phiếu xét hạng (PK1)
    [MaxLength(50)] public string CardNo { get; set; } = "";        // Mã thẻ (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";     // Mã mạng lưới
    [MaxLength(50)] public string? CardNoPrev { get; set; }         // Mã thẻ kỳ trước
    [MaxLength(50)] public string MemberNo { get; set; } = "";      // Mã hội viên
    [MaxLength(50)] public string CardSourceCode { get; set; } = "";// Loại kỳ thẻ
    [MaxLength(50)] public string? RankPolicyCode { get; set; }     // Mã chính sách xếp hạng
    [MaxLength(50)] public string? DLCodeExceptionally { get; set; }// Đại lý đặc cách
    public double? PointBonus { get; set; }                         // Điểm thưởng
    public double? PointPurchaseAddCar { get; set; }                // Điểm thưởng mua thêm xe
    [MaxLength(30)] public string? EffDateStart { get; set; }       // Ngày bắt đầu hiệu lực
    [MaxLength(30)] public string? EffDateEnd { get; set; }         // Ngày kết thúc hiệu lực
    public double? PointTotal { get; set; }                         // Điểm tiêu dùng trong kỳ
    public double? PointBlock { get; set; }                         // Điểm phong tỏa
    public double? PointAvail { get; set; }                         // Điểm khả dụng
    public double? AmountTotal { get; set; }                        // Giá trị tích lũy
    public double? AmountBlock { get; set; }                        // Tiền phong tỏa
    public double? AmountAvail { get; set; }                        // Doanh thu xét hạng
    public double? QtyVisitTotal { get; set; }                      // Số lượt dịch vụ
    public double? QtyVisitBlock { get; set; }                      // Số lượt phong tỏa
    public double? QtyVisitAvail { get; set; }                      // Số lượt khả dụng
    public double? PointCardRank { get; set; }                      // Điểm xét hạng
    public double? TotalAmountPeriod { get; set; }                  // Tổng doanh thu kỳ
    [MaxLength(50)] public string CardTypeUse { get; set; } = "I";  // Hạng sử dụng
    [MaxLength(50)] public string CardTypeInit { get; set; } = "I"; // Hạng thực
    [MaxLength(50)] public string? CardTypeUsePrev { get; set; }    // Hạng sử dụng kỳ trước
    [MaxLength(50)] public string? CardTypeInitPrev { get; set; }   // Hạng thực kỳ trước
    [MaxLength(30)] public string? CardActiveDate { get; set; }     // Ngày kích hoạt thẻ
    [MaxLength(10)] public string? FlagExceptionally { get; set; }  // Cờ đặc cách
    [MaxLength(50)] public string? CardTypeUseExpect { get; set; }  // Hạng sử dụng dự kiến
    [MaxLength(50)] public string? CardTypeInitExpect { get; set; } // Hạng thực dự kiến
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";// Thời điểm tạo
    [MaxLength(50)] public string? CreateBy { get; set; }           // Người tạo
    [MaxLength(30)] public string LUDTimeUTC { get; set; } = "";    // Thời điểm cập nhật
    [MaxLength(50)] public string LUBy { get; set; } = "";          // Người cập nhật
    [MaxLength(30)] public string? ApproveDTimeUTC { get; set; }    // Thời điểm duyệt
    [MaxLength(50)] public string? ApproveBy { get; set; }          // Người duyệt
    [MaxLength(30)] public string? CancelDTimeUTC { get; set; }     // Thời điểm hủy
    [MaxLength(50)] public string? CancelBy { get; set; }           // Người hủy
    [MaxLength(30)] public string? CardStatus { get; set; }         // Trạng thái thẻ
    [MaxLength(400)] public string? Remark { get; set; }            // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }      // Log thời điểm cập nhật
    [MaxLength(50)] public string? LogLUBy { get; set; }            // Log người cập nhật
}

/// <summary>
/// Bảng Crd_CardAfter (43 cột DB) — Snapshot trạng thái thẻ SAU khi xét hạng.
/// Port 1:1 từ Crd_CardAfter.cs và DDL 20221026.z11.UpdDB.51.CardRank.Loyalty.sql:6-50.
/// </summary>
[Table("Crd_CardAfter")]
public class CrdCardAfterEntity
{
    [MaxLength(50)] public string CardRankNo { get; set; } = "";    // Mã phiếu xét hạng (PK1)
    [MaxLength(50)] public string CardNo { get; set; } = "";        // Mã thẻ (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";     // Mã mạng lưới
    [MaxLength(50)] public string? CardNoPrev { get; set; }         // Mã thẻ kỳ trước
    [MaxLength(50)] public string MemberNo { get; set; } = "";      // Mã hội viên
    [MaxLength(50)] public string CardSourceCode { get; set; } = "";// Loại kỳ thẻ
    [MaxLength(50)] public string? RankPolicyCode { get; set; }     // Mã chính sách xếp hạng
    [MaxLength(50)] public string? DLCodeExceptionally { get; set; }// Đại lý đặc cách
    public double? PointBonus { get; set; }                         // Điểm thưởng
    public double? PointPurchaseAddCar { get; set; }                // Điểm thưởng mua thêm xe
    [MaxLength(30)] public string? EffDateStart { get; set; }       // Ngày bắt đầu hiệu lực
    [MaxLength(30)] public string? EffDateEnd { get; set; }         // Ngày kết thúc hiệu lực
    public double? PointTotal { get; set; }                         // Điểm tiêu dùng trong kỳ
    public double? PointBlock { get; set; }                         // Điểm phong tỏa
    public double? PointAvail { get; set; }                         // Điểm khả dụng
    public double? AmountTotal { get; set; }                        // Giá trị tích lũy
    public double? AmountBlock { get; set; }                        // Tiền phong tỏa
    public double? AmountAvail { get; set; }                        // Doanh thu xét hạng
    public double? QtyVisitTotal { get; set; }                      // Số lượt dịch vụ
    public double? QtyVisitBlock { get; set; }                      // Số lượt phong tỏa
    public double? QtyVisitAvail { get; set; }                      // Số lượt khả dụng
    public double? PointCardRank { get; set; }                      // Điểm xét hạng
    public double? TotalAmountPeriod { get; set; }                  // Tổng doanh thu kỳ
    [MaxLength(50)] public string CardTypeUse { get; set; } = "I";  // Hạng sử dụng
    [MaxLength(50)] public string CardTypeInit { get; set; } = "I"; // Hạng thực
    [MaxLength(50)] public string? CardTypeUsePrev { get; set; }    // Hạng sử dụng kỳ trước
    [MaxLength(50)] public string? CardTypeInitPrev { get; set; }   // Hạng thực kỳ trước
    [MaxLength(30)] public string? CardActiveDate { get; set; }     // Ngày kích hoạt thẻ
    [MaxLength(10)] public string? FlagExceptionally { get; set; }  // Cờ đặc cách
    [MaxLength(50)] public string? CardTypeUseExpect { get; set; }  // Hạng sử dụng dự kiến
    [MaxLength(50)] public string? CardTypeInitExpect { get; set; } // Hạng thực dự kiến
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";// Thời điểm tạo
    [MaxLength(50)] public string? CreateBy { get; set; }           // Người tạo
    [MaxLength(30)] public string LUDTimeUTC { get; set; } = "";    // Thời điểm cập nhật
    [MaxLength(50)] public string LUBy { get; set; } = "";          // Người cập nhật
    [MaxLength(30)] public string? ApproveDTimeUTC { get; set; }    // Thời điểm duyệt
    [MaxLength(50)] public string? ApproveBy { get; set; }          // Người duyệt
    [MaxLength(30)] public string? CancelDTimeUTC { get; set; }     // Thời điểm hủy
    [MaxLength(50)] public string? CancelBy { get; set; }           // Người hủy
    [MaxLength(30)] public string? CardStatus { get; set; }         // Trạng thái thẻ
    [MaxLength(400)] public string? Remark { get; set; }            // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }      // Log thời điểm cập nhật
    [MaxLength(50)] public string? LogLUBy { get; set; }            // Log người cập nhật
}

/// <summary>
/// Bảng Crd_CardDealerUseException (6 cột DB) — Danh sách đại lý được phép sử dụng đặc cách theo kỳ thẻ.
/// Port 1:1 từ Crd_CardDealerUseException.cs và DDL 20260810.CreTb.Crd_CardDealerUseException.sql:11-18.
/// </summary>
[Table("Crd_CardDealerUseException")]
public class CrdCardDealerUseExceptionEntity
{
    [MaxLength(50)] public string CardNo { get; set; } = "";        // Mã kỳ thẻ (PK1) — Crd_CardDealerUseException.cs:11
    [MaxLength(50)] public string DealerCode { get; set; } = "";    // Mã đại lý sử dụng đặc cách (PK2) — Crd_CardDealerUseException.cs:12
    [MaxLength(50)] public string NetworkID { get; set; } = "";     // Mã mạng lưới — DDL:14
    [MaxLength(400)] public string? Remark { get; set; }            // Ghi chú — DDL:15
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }      // Thời điểm cập nhật cuối — DDL:16
    [MaxLength(50)] public string? LogLUBy { get; set; }            // Người cập nhật cuối — DDL:17
}

// =============================================================================
// WAVE 3 ENTITIES: Crd_MemberVoucher, Crd_MemberVoucherTransaction,
// RptPE_MemberVoucherDeCreaseInst, Mst_PromotionProgram*, Crd_DealUsePromotion*, OS_Inos_*
// =============================================================================

/// <summary>
/// Bảng Crd_MemberVoucher (18 cột DB) — Danh sách voucher hiện có của hội viên.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Crd_MemberVoucher.cs và DDL 20250918.z11.Crd_MemberVoucherTransaction.sql:141-162.
/// </summary>
[Table("Crd_MemberVoucher")]
public class CrdMemberVoucherEntity
{
    [MaxLength(50)] public string MemberNo { get; set; } = "";        // Mã hội viên (PK1) — Crd_MemberVoucher.cs:11
    [MaxLength(50)] public string VoucherNo { get; set; } = "";       // Mã voucher (PK2) — Crd_MemberVoucher.cs:12
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới — DDL:144
    public double? PointVCTotal { get; set; }                         // Điểm voucher ban đầu (hạng sử dụng) — Crd_MemberVoucher.cs:13
    public double? PointActualVCTotal { get; set; }                   // Điểm voucher ban đầu (hạng thực) — Crd_MemberVoucher.cs:14
    public double? PointVCRemain { get; set; }                        // Điểm voucher còn lại (hạng sử dụng) — Crd_MemberVoucher.cs:15
    public double? PointActualVCRemain { get; set; }                  // Điểm voucher còn lại (hạng thực) — Crd_MemberVoucher.cs:16
    public double? PointVCLimit { get; set; }                         // Điểm voucher giới hạn mỗi lần sử dụng — Crd_MemberVoucher.cs:17
    [MaxLength(30)] public string? PointExpireDate { get; set; }      // Ngày hết hạn điểm voucher — Crd_MemberVoucher.cs:18
    public double? QtyUseVCLimit { get; set; }                        // Giới hạn số lần sử dụng voucher — Crd_MemberVoucher.cs:19
    public double? QtyUseVCRemain { get; set; }                       // Số lần sử dụng voucher còn lại — Crd_MemberVoucher.cs:20
    [MaxLength(10)] public string? FlagActive { get; set; }           // Cờ hoạt động ('1'/'0') — Crd_MemberVoucher.cs:21
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";  // Thời điểm tạo (UTC) — Crd_MemberVoucher.cs:22
    [MaxLength(50)] public string CreateBy { get; set; } = "";        // Người tạo — Crd_MemberVoucher.cs:23
    [MaxLength(30)] public string? LUDTimeUTC { get; set; }           // Thời điểm cập nhật (UTC) — DDL:152
    [MaxLength(50)] public string? LUBy { get; set; }                 // Người cập nhật — DDL:153
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối — DDL:154
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối — DDL:155
    [MaxLength(30)] public string? VoucherStatus { get; set; } = "AVAILABLE"; // AVAILABLE / USED / EXPIRED / REVOKED — Wave 1B
}

/// <summary>
/// Bảng Crd_MemberVoucherTransaction (37 cột DB) — Sổ cái giao dịch tích/sử dụng voucher của hội viên.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Crd_MemberVoucherTransaction.cs và DDL 20250918.z11.Crd_MemberVoucherTransaction.sql:57-96.
/// </summary>
[Table("Crd_MemberVoucherTransaction")]
public class CrdMemberVoucherTransactionEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long AutoId { get; set; }                                  // Số giao dịch tự tăng (PK) — Crd_MemberVoucherTransaction.cs:11
    [MaxLength(100)] public string RefNo { get; set; } = "";          // Mã giao dịch / Mã voucher (VOUCHERXM) — Crd_MemberVoucherTransaction.cs:12
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới — Crd_MemberVoucherTransaction.cs:13
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức/đơn vị — Crd_MemberVoucherTransaction.cs:14
    [MaxLength(50)] public string DLCode { get; set; } = "";          // Đại lý giao dịch — Crd_MemberVoucherTransaction.cs:15
    [MaxLength(50)] public string MemberNo { get; set; } = "";        // Mã hội viên — Crd_MemberVoucherTransaction.cs:16
    [MaxLength(50)] public string CardNo { get; set; } = "";          // Mã thẻ hội viên — Crd_MemberVoucherTransaction.cs:17
    [MaxLength(50)] public string CardTypeUse { get; set; } = "I";    // Hạng thẻ sử dụng — Crd_MemberVoucherTransaction.cs:18
    [MaxLength(50)] public string CardTypeInit { get; set; } = "I";   // Hạng thẻ thực — Crd_MemberVoucherTransaction.cs:19
    [MaxLength(50)] public string DealPointType { get; set; } = "";   // Loại giao dịch (VOUCHERXM/VOUCHERSD) — Crd_MemberVoucherTransaction.cs:20
    [MaxLength(50)] public string PrmVoucherCode { get; set; } = "";  // Mã chương trình voucher — Crd_MemberVoucherTransaction.cs:21
    [MaxLength(30)] public string EffDateStart { get; set; } = "";    // Ngày hiệu lực CT voucher từ — Crd_MemberVoucherTransaction.cs:22
    [MaxLength(30)] public string EffDateEnd { get; set; } = "";      // Ngày hiệu lực CT voucher đến — Crd_MemberVoucherTransaction.cs:23
    public double? PointChTotal { get; set; }                         // Điểm voucher tích/tiêu (hạng sử dụng) — Crd_MemberVoucherTransaction.cs:24
    public double? PointActualChTotal { get; set; }                   // Điểm voucher tích/tiêu (hạng thực) — Crd_MemberVoucherTransaction.cs:25
    public double? PointVCRemain { get; set; }                        // Điểm còn lại của voucher (hạng sử dụng) — Crd_MemberVoucherTransaction.cs:26
    public double? PointActualVCRemain { get; set; }                  // Điểm còn lại của voucher (hạng thực) — Crd_MemberVoucherTransaction.cs:27
    public double? PointVCLimit { get; set; }                         // Điểm sử dụng tối đa mỗi lần — Crd_MemberVoucherTransaction.cs:28
    [MaxLength(30)] public string? PointExpiryDate { get; set; }      // Ngày hết hạn sử dụng điểm voucher — Crd_MemberVoucherTransaction.cs:29
    public double? PointVCMemberRemain { get; set; }                  // Tổng điểm voucher còn lại của hội viên (hạng sử dụng) — Crd_MemberVoucherTransaction.cs:30
    public double? PointActualVCMemberRM { get; set; }                // Tổng điểm voucher còn lại của hội viên (hạng thực) — Crd_MemberVoucherTransaction.cs:31
    public double? PointVCRO { get; set; }                            // Tổng điểm voucher sử dụng của báo giá (hạng sử dụng) — Crd_MemberVoucherTransaction.cs:32
    public double? PointActualVCRO { get; set; }                      // Tổng điểm voucher sử dụng của báo giá (hạng thực) — Crd_MemberVoucherTransaction.cs:33
    public double? QtyUseVCLimit { get; set; }                        // Max số lần sử dụng voucher — Crd_MemberVoucherTransaction.cs:34
    public double? QtyUseVCRemain { get; set; }                       // Số lần sử dụng voucher còn lại — Crd_MemberVoucherTransaction.cs:35
    [MaxLength(100)] public string? RefCode00 { get; set; }           // Số tham chiếu 00 — Crd_MemberVoucherTransaction.cs:36
    [MaxLength(100)] public string? RefCode01 { get; set; }           // Mã Voucher sử dụng (khi VOUCHERSD) — Crd_MemberVoucherTransaction.cs:37
    [MaxLength(100)] public string? RefCode02 { get; set; }           // Tham chiếu 02 — Crd_MemberVoucherTransaction.cs:38
    [MaxLength(100)] public string? RefCode03 { get; set; }           // Tham chiếu 03 — Crd_MemberVoucherTransaction.cs:39
    [MaxLength(100)] public string? RefCode04 { get; set; }           // Tham chiếu 04 — Crd_MemberVoucherTransaction.cs:40
    [MaxLength(100)] public string? RefCode05 { get; set; }           // Tham chiếu 05 — Crd_MemberVoucherTransaction.cs:41
    [MaxLength(30)] public string CreateDate { get; set; } = "";      // Ngày thực hiện — Crd_MemberVoucherTransaction.cs:42
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";  // Thời điểm tạo (UTC) — Crd_MemberVoucherTransaction.cs:43
    [MaxLength(50)] public string CreateBy { get; set; } = "";        // Người tạo — Crd_MemberVoucherTransaction.cs:44
    [MaxLength(30)] public string? LUDTimeUTC { get; set; }           // Thời điểm cập nhật (UTC) — Crd_MemberVoucherTransaction.cs:45
    [MaxLength(50)] public string? LUBy { get; set; }                 // Người cập nhật — Crd_MemberVoucherTransaction.cs:46
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối — Crd_MemberVoucherTransaction.cs:47
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối — Crd_MemberVoucherTransaction.cs:48
}

/// <summary>
/// Bảng RptPE_MemberVoucherDeCreaseInst (11 cột DB) — Phân bổ tiêu điểm voucher (liên kết giao dịch tích -> tiêu).
/// Port 1:1 từ DDL 20250918.z11.Crd_MemberVoucherTransaction.sql:115-166.
/// </summary>
[Table("RptPE_MemberVoucherDeCreaseInst")]
public class RptPeMemberVoucherDeCreaseInstEntity
{
    [MaxLength(50)] public string RptPEPDCInstNo { get; set; } = "";  // Mã phân bổ (PK1)
    [MaxLength(50)] public string MemberNo { get; set; } = "";        // Mã hội viên (PK2)
    [MaxLength(50)] public string CardNo { get; set; } = "";          // Mã thẻ (PK3)
    public long RefNoIC { get; set; }                                 // AutoId giao dịch tích voucher (PK4)
    public long RefNoDC { get; set; }                                 // AutoId giao dịch tiêu voucher (PK5)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string? VoucherNo { get; set; }            // Mã voucher sử dụng
    public double? PointDeCrease { get; set; }                        // Số điểm giảm trừ (hạng sử dụng)
    public double? PointActualDeCrease { get; set; }                  // Số điểm giảm trừ (hạng thực) — Transaction.cs:4045
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";  // Thời điểm tạo (UTC)
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_PromotionProgram (14 cột DB) — Chương trình ưu đãi dịch vụ theo hạng thẻ.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_PromotionProgram.cs.
/// </summary>
[Table("Mst_PromotionProgram")]
public class MstPromotionProgramEntity
{
    [Key, MaxLength(50)] public string PrProgramCode { get; set; } = ""; // Mã chương trình ưu đãi (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức
    [MaxLength(300)] public string PrProgramName { get; set; } = "";  // Tên chương trình ưu đãi
    [MaxLength(30)] public string EffDateStart { get; set; } = "";    // Hiệu lực từ ngày
    [MaxLength(30)] public string EffDateEnd { get; set; } = "";      // Hiệu lực đến ngày
    [MaxLength(30)] public string? LUDTime { get; set; }              // Thời điểm cập nhật
    [MaxLength(50)] public string? LUBy { get; set; }                 // Người cập nhật
    [MaxLength(10)] public string FlagActive { get; set; } = "1";     // Cờ hiệu lực ('1'/'0')
    [MaxLength(500)] public string? ListDealer { get; set; }          // Danh sách đại lý áp dụng
    [MaxLength(10)] public string FlagAllDL { get; set; } = "1";      // Áp dụng tất cả đại lý ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }              // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật
}

/// <summary>
/// Bảng Mst_PromotionProgramDtl (12 cột DB) — Hạn mức ưu đãi theo từng hạng thẻ của chương trình.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_PromotionProgramDtl.cs.
/// </summary>
[Table("Mst_PromotionProgramDtl")]
public class MstPromotionProgramDtlEntity
{
    [MaxLength(50)] public string PrProgramCode { get; set; } = "";   // Mã chương trình ưu đãi (PK1)
    [MaxLength(50)] public string CardType { get; set; } = "";        // Mã hạng thẻ (PK2): I/N/S/G/P
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức
    public double Qty { get; set; }                                   // Số lượng ưu đãi tối đa trong kỳ
    [MaxLength(50)] public string? Unit { get; set; }                 // Đơn vị tính (Lần/Gói/Lượt)
    [MaxLength(30)] public string? LUDTime { get; set; }              // Thời điểm cập nhật
    [MaxLength(50)] public string? LUBy { get; set; }                 // Người cập nhật
    [MaxLength(10)] public string FlagActive { get; set; } = "1";     // Cờ hiệu lực ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }              // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật
}

/// <summary>
/// Bảng Mst_PromotionProgramSpec (8 cột DB) — Phạm vi đại lý áp dụng chương trình ưu đãi khi FlagAllDL='0'.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_PromotionProgramSpec.cs.
/// </summary>
[Table("Mst_PromotionProgramSpec")]
public class MstPromotionProgramSpecEntity
{
    [MaxLength(50)] public string PrProgramCode { get; set; } = "";   // Mã chương trình ưu đãi (PK1)
    [MaxLength(50)] public string DLCode { get; set; } = "";          // Mã đại lý (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức
    [MaxLength(10)] public string FlagActive { get; set; } = "1";     // Cờ hiệu lực ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }              // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật
}

/// <summary>
/// Bảng Crd_DealUsePromotion (10 cột DB) — Phiếu ghi nhận sử dụng ưu đãi dịch vụ của hội viên.
/// Port 1:1 từ 12.Dev.Common/Models/Crd_DealUsePromotion.cs và Master.Loyalty.cs:15792-15815.
/// </summary>
[Table("Crd_DealUsePromotion")]
public class CrdDealUsePromotionEntity
{
    [Key, MaxLength(50)] public string DealUsePrmNo { get; set; } = ""; // Mã lần giao dịch ưu đãi (PK) — Crd_DealUsePromotion.cs:11
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức
    [MaxLength(50)] public string DLCPCode { get; set; } = "";        // Mã đại lý thực hiện — Crd_DealUsePromotion.cs:12
    [MaxLength(30)] public string UsePrmDTime { get; set; } = "";     // Thời gian sử dụng dịch vụ — Crd_DealUsePromotion.cs:13
    [MaxLength(50)] public string CardNo { get; set; } = "";          // Số thẻ (mã kỳ xét hạng) — Crd_DealUsePromotion.cs:14
    [MaxLength(50)] public string CardType { get; set; } = "";        // Mã hạng thẻ — Crd_DealUsePromotion.cs:15
    [MaxLength(400)] public string? Remark { get; set; }              // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Crd_DealUsePromotionDtl (8 cột DB) — Chi tiết chương trình ưu đãi trong phiếu sử dụng ưu đãi.
/// Port 1:1 từ 12.Dev.Common/Models/Crd_DealUsePromotionDtl.cs và Master.Loyalty.cs:15821-15838.
/// </summary>
[Table("Crd_DealUsePromotionDtl")]
public class CrdDealUsePromotionDtlEntity
{
    [MaxLength(50)] public string DealUsePrmNo { get; set; } = "";    // Mã giao dịch ưu đãi (PK1) — Crd_DealUsePromotionDtl.cs:14
    [MaxLength(50)] public string PrProgramCode { get; set; } = "";   // Mã chương trình ưu đãi (PK2) — Crd_DealUsePromotionDtl.cs:15
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức
    public double QtyPrChTotal { get; set; }                          // Số lượng ưu đãi sử dụng — Crd_DealUsePromotionDtl.cs:32
    public double? QtyPrUsed { get; set; }                            // Số lượng ưu đãi đã sử dụng trước đó — Crd_DealUsePromotionDtl.cs:28
    [MaxLength(400)] public string? Remark { get; set; }              // Ghi chú — Crd_DealUsePromotionDtl.cs:26
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng OS_Inos_Package (14 cột DB) — Gói dịch vụ / bản quyền Inos.
/// Port 1:1 từ 12.Dev.Common/Models/OS_Inos_Package.cs.
/// </summary>
[Table("OS_Inos_Package")]
public class OsInosPackageEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }                                      // ID gói dịch vụ (PK) — OS_Inos_Package.cs:12
    [MaxLength(50)] public string? OrgID { get; set; }                // Mã OrgID — OS_Inos_Package.cs:11
    [MaxLength(200)] public string Name { get; set; } = "";           // Tên gói — OS_Inos_Package.cs:13
    [MaxLength(50)] public string? LicenseType { get; set; }          // Loại bản quyền — OS_Inos_Package.cs:14
    [MaxLength(50)] public string? Subscription { get; set; }         // Chu kỳ thuê bao — OS_Inos_Package.cs:15
    public double Price { get; set; }                                 // Đơn giá — OS_Inos_Package.cs:16
    [MaxLength(300)] public string? ImageUrl { get; set; }            // URL ảnh — OS_Inos_Package.cs:17
    [MaxLength(300)] public string? IntroUrl { get; set; }            // URL giới thiệu — OS_Inos_Package.cs:18
    [MaxLength(500)] public string? Description { get; set; }         // Mô tả ngắn — OS_Inos_Package.cs:19
    [MaxLength(2000)] public string? Detail { get; set; }             // Chi tiết gói — OS_Inos_Package.cs:20
    [MaxLength(10)] public string FlagActive { get; set; } = "1";     // Cờ hiệu lực — OS_Inos_Package.cs:21
    public bool IsDiscountable { get; set; } = true;                  // Cho phép áp mã giảm giá — OS_Inos_Package.cs:24
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật — OS_Inos_Package.cs:22
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật — OS_Inos_Package.cs:23
}

/// <summary>
/// Bảng OS_Inos_Org (16 cột DB) — Danh sách tổ chức trên nền tảng Inos.
/// Port 1:1 từ 12.Dev.Common/Models/OS_Inos_Org.cs.
/// </summary>
[Table("OS_Inos_Org")]
public class OsInosOrgEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }                                      // ID tổ chức Inos (PK) — OS_Inos_Org.cs:11
    public long? ParentId { get; set; }                               // ID tổ chức cha — OS_Inos_Org.cs:13
    [MaxLength(300)] public string Name { get; set; } = "";           // Tên tổ chức — OS_Inos_Org.cs:15
    [MaxLength(50)] public string? BizType { get; set; }              // Loại hình DN — OS_Inos_Org.cs:17
    [MaxLength(50)] public string? BizField { get; set; }             // Lĩnh vực KD — OS_Inos_Org.cs:19
    [MaxLength(50)] public string? OrgSize { get; set; }              // Quy mô DN — OS_Inos_Org.cs:21
    [MaxLength(200)] public string? ContactName { get; set; }         // Người liên hệ — OS_Inos_Org.cs:23
    [MaxLength(150)] public string? Email { get; set; }               // Email — OS_Inos_Org.cs:25
    [MaxLength(50)] public string? PhoneNo { get; set; }              // SĐT — OS_Inos_Org.cs:27
    [MaxLength(500)] public string? Description { get; set; }         // Mô tả — OS_Inos_Org.cs:29
    public bool Enable { get; set; } = true;                          // Kích hoạt — OS_Inos_Org.cs:31
    [MaxLength(50)] public string? CurrentUserRole { get; set; }      // Vai trò user hiện tại — OS_Inos_Org.cs:33
    [MaxLength(10)] public string FlagActive { get; set; } = "1";     // Cờ hiệu lực — OS_Inos_Org.cs:35
    [MaxLength(10)] public string? FlagNetworkExist { get; set; }     // Cờ tồn tại network — OS_Inos_Org.cs:41
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật — OS_Inos_Org.cs:37
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật — OS_Inos_Org.cs:39
}

/// <summary>
/// Bảng OS_Inos_OrgLicense (8 cột DB) — Bản quyền gói dịch vụ của tổ chức.
/// Port 1:1 từ 12.Dev.Common/Models/OS_Inos_OrgLicense.cs.
/// </summary>
[Table("OS_Inos_OrgLicense")]
public class OsInosOrgLicenseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }                                      // ID bản quyền (PK) — OS_Inos_OrgLicense.cs:11
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã OrgID — OS_Inos_OrgLicense.cs:12
    public long PackageId { get; set; }                               // ID gói dịch vụ — OS_Inos_OrgLicense.cs:13
    [MaxLength(30)] public string StartDate { get; set; } = "";       // Ngày bắt đầu — OS_Inos_OrgLicense.cs:14
    [MaxLength(30)] public string EndDate { get; set; } = "";         // Ngày hết hạn — OS_Inos_OrgLicense.cs:15
    [MaxLength(50)] public string LicStatus { get; set; } = "Active"; // Trạng thái bản quyền — OS_Inos_OrgLicense.cs:16
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật — OS_Inos_OrgLicense.cs:17
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật — OS_Inos_OrgLicense.cs:18
}

/// <summary>
/// Bảng OS_Inos_OrgSolution (10 cột DB) — Giải pháp Inos đã kích hoạt cho tổ chức.
/// Port 1:1 từ 12.Dev.Common/Models/OS_Inos_OrgSolution.cs.
/// </summary>
[Table("OS_Inos_OrgSolution")]
public class OsInosOrgSolutionEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }                                      // ID giải pháp (PK) — OS_Inos_OrgSolution.cs:11
    [MaxLength(50)] public string? OrgID { get; set; }                // Mã OrgID
    public long? LicId { get; set; }                                  // ID bản quyền liên kết — OS.Inos.1.cs:712
    public long? PackageId { get; set; }                              // ID gói dịch vụ — OS.Inos.1.cs:713
    [MaxLength(200)] public string? Domain { get; set; }              // Tên miền kích hoạt — OS.Inos.1.cs:719
    [MaxLength(200)] public string Name { get; set; } = "";           // Tên giải pháp — OS_Inos_OrgSolution.cs:12
    public double Price { get; set; }                                 // Giá giải pháp — OS_Inos_OrgSolution.cs:13
    [MaxLength(300)] public string? ImageUrl { get; set; }            // URL ảnh — OS_Inos_OrgSolution.cs:14
    [MaxLength(300)] public string? IntroUrl { get; set; }            // URL giới thiệu — OS_Inos_OrgSolution.cs:15
    [MaxLength(500)] public string? Description { get; set; }         // Mô tả — OS_Inos_OrgSolution.cs:16
    [MaxLength(2000)] public string? Detail { get; set; }             // Chi tiết — OS_Inos_OrgSolution.cs:17
    [MaxLength(10)] public string FlagActive { get; set; } = "1";     // Cờ hiệu lực
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật
}

/// <summary>
/// Bảng OS_Inos_Order (15 cột DB) — Đơn hàng mua/gia hạn bản quyền Inos.
/// Port 1:1 từ 12.Dev.Common/Models/OS_Inos_Order.cs và Inos_LicOrder.cs.
/// </summary>
[Table("OS_Inos_Order")]
public class OsInosOrderEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }                                      // ID đơn hàng (PK) — OS_Inos_Order.cs:11
    public long OrgId { get; set; }                                   // ID tổ chức — OS_Inos_Order.cs:12
    public long? PackageId { get; set; }                              // ID gói dịch vụ — Inos_LicOrderDetail.cs
    [MaxLength(50)] public string? DiscountCode { get; set; }         // Mã giảm giá — OS_Inos_Order.cs:13
    public double TotalCost { get; set; }                             // Tổng tiền thanh toán — OS_Inos_Order.cs:14
    public double DiscountAmount { get; set; }                        // Số tiền giảm — Inos_DiscountCode.cs:14
    [MaxLength(100)] public string? PaymentCode { get; set; }         // Mã thanh toán — OS_Inos_Order.cs:15
    [MaxLength(200)] public string? PaymentStatusDesc { get; set; }   // Mô tả trạng thái TT — OS_Inos_Order.cs:16
    [MaxLength(50)] public string Status { get; set; } = "Pending";   // Pending/Approved/Cancelled — OS_Inos_Order.cs:17
    [MaxLength(30)] public string CreateDTime { get; set; } = "";     // Thời điểm tạo — OS_Inos_Order.cs:18
    [MaxLength(30)] public string? ApproveDTime { get; set; }         // Thời điểm duyệt — OS_Inos_Order.cs:19
    [MaxLength(50)] public string? CreateUserId { get; set; }         // Người tạo — OS_Inos_Order.cs:20
    [MaxLength(400)] public string? Remark { get; set; }              // Ghi chú — OS_Inos_Order.cs:21
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật
}

/// <summary>
/// Bảng OS_Inos_User (10 cột DB) — Tài khoản người dùng Inos và xác thực email.
/// Port 1:1 từ 12.Dev.Common/Models/OS_Inos_User.cs.
/// </summary>
[Table("OS_Inos_User")]
public class OsInosUserEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }                                      // ID người dùng (PK) — OS_Inos_User.cs:11
    [MaxLength(200)] public string Name { get; set; } = "";           // Họ tên — OS_Inos_User.cs:12
    [MaxLength(150)] public string Email { get; set; } = "";          // Email (Unique) — OS_Inos_User.cs:13
    [MaxLength(20)] public string Language { get; set; } = "vi";      // Ngôn ngữ — OS_Inos_User.cs:14
    [MaxLength(20)] public string TimeZone { get; set; } = "7";       // Múi giờ — OS_Inos_User.cs:15
    [MaxLength(300)] public string? Avatar { get; set; }              // Ảnh đại diện — OS_Inos_User.cs:16
    public bool EmailVerified { get; set; }                           // Đã xác thực email
    [System.Text.Json.Serialization.JsonIgnore] [MaxLength(50)] public string? VerificationCode { get; set; }     // Mã xác thực email — OS_Inos_User.cs:23
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật — OS_Inos_User.cs:17
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật — OS_Inos_User.cs:18
}

/// <summary>
/// Bảng OS_Inos_DiscountCode (8 cột DB) — Mã khuyến mại đơn hàng bản quyền Inos.
/// Port 1:1 từ 12.Dev.Common/Models/Inos_DiscountCode.cs.
/// </summary>
[Table("OS_Inos_DiscountCode")]
public class OsInosDiscountCodeEntity
{
    [Key, MaxLength(50)] public string Code { get; set; } = "";       // Mã giảm giá (PK) — Inos_DiscountCode.cs:11
    public int RemainQty { get; set; }                                // Số lượng còn lại — Inos_DiscountCode.cs:12
    [MaxLength(30)] public string DiscountType { get; set; } = "Amount"; // Amount / Percent — Inos_DiscountCode.cs:13
    public double DiscountAmount { get; set; }                        // Giá trị giảm — Inos_DiscountCode.cs:14
    [MaxLength(400)] public string? Description { get; set; }         // Mô tả — Inos_DiscountCode.cs:15
    public bool Enabled { get; set; } = true;                         // Kích hoạt — Inos_DiscountCode.cs:16
    [MaxLength(30)] public string? EffectDateFrom { get; set; }       // Hiệu lực từ — Inos_DiscountCode.cs:17
    [MaxLength(30)] public string? EffectDateTo { get; set; }         // Hiệu lực đến — Inos_DiscountCode.cs:18
}

// =========================================================================
// WAVE 4 ENTITIES (Rpt_PeriodSummary*, Sys_User*, Crd_MemberChangeInfo*)
// =========================================================================

/// <summary>
/// Bảng Rpt_PeriodSummary (22 cột DB) — Báo cáo đối soát điểm theo kỳ tháng &amp; đại lý.
/// Port 1:1 từ 12.Dev.Common/Models/Rpt_PeriodSummary.cs.
/// </summary>
[Table("Rpt_PeriodSummary")]
public class RptPeriodSummaryEntity
{
    [MaxLength(30)] public string PeriodMonth { get; set; } = "";     // Tháng đối soát (PK1, yyyy-MM)
    [MaxLength(50)] public string DLCPCode { get; set; } = "";        // Mã đại lý giao dịch (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức/đơn vị
    public double? ACol { get; set; }                                 // Số điểm tiêu dùng HV tích được từ ĐL trong kỳ
    public double? BCol { get; set; }                                 // Số điểm HV sử dụng tại ĐL trong kỳ
    public double? CCol { get; set; }                                 // Số điểm ĐL chuyển vào quỹ chung vì đặc cách HV
    public double? DCol { get; set; }                                 // Số điểm ĐL nhận từ quỹ chung theo HV đặc cách ĐL khác
    public double? ECol { get; set; }                                 // Số điểm ĐL nhận từ quỹ chung theo HV đặc cách từ HTV
    public double? FCol { get; set; }                                 // Tổng nộp vào quỹ chung
    public double? GCol { get; set; }                                 // Số điểm quỹ chung chuyển cho ĐL
    public double? HCol { get; set; }                                 // Tổng số điểm hết hiệu lực của tháng đối soát
    public double? ICol { get; set; }                                 // Tổng số điểm hết hạn lũy kế tính đến tháng đối soát (tất cả)
    public double? JCol { get; set; }                                 // Tổng số điểm hết hạn lũy kế trong 1 năm tính đến tháng đối soát
    public double? KCol { get; set; }                                 // Điểm tiêu dùng của hội viên hủy trong kỳ
    public double? K1Col { get; set; }                                // Điểm ĐL chuyển quỹ HV theo DV ưu đãi do Bán hạng HV từ ĐL khác
    public double? K2Col { get; set; }                                // Điểm ĐL nhận từ quỹ HV theo DV ưu đãi do Bán hạng HV từ ĐL khác
    public double? LCol { get; set; }                                 // Tổng số điểm hết hạn của tháng đối soát
    public double? PCol { get; set; }                                 // Tổng số điểm ĐL chuyển vào quỹ HV
    public double? QCol { get; set; }                                 // Tổng số điểm quỹ HV chuyển cho ĐL
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Rpt_PeriodSummaryDtl (23 cột DB) — Chi tiết báo cáo đối soát theo ngày giao dịch.
/// Port 1:1 từ 12.Dev.Common/Models/Rpt_PeriodSummaryDtl.cs.
/// </summary>
[Table("Rpt_PeriodSummaryDtl")]
public class RptPeriodSummaryDtlEntity
{
    [MaxLength(30)] public string PeriodMonth { get; set; } = "";     // Tháng đối soát (PK1)
    [MaxLength(50)] public string DLCPCode { get; set; } = "";        // Mã đại lý giao dịch (PK2)
    [MaxLength(30)] public string PeriodMonthDay { get; set; } = "";  // Ngày giao dịch (PK3)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức/đơn vị
    public double? ACol { get; set; }                                 // Số điểm HV tích tại ĐL trong kỳ
    public double? BCol { get; set; }                                 // Số điểm HV sử dụng tại ĐL trong kỳ
    public double? CCol { get; set; }                                 // Số điểm ĐL chuyển vào quỹ chung vì đặc cách HV
    public double? DCol { get; set; }                                 // Số điểm ĐL nhận từ quỹ chung theo HV đặc cách của ĐL khác
    public double? ECol { get; set; }                                 // Điểm ĐL chuyển vào quỹ chung tích từ HTV
    public double? FCol { get; set; }                                 // Tổng số điểm ĐL chuyển vào quỹ chung
    public double? GCol { get; set; }                                 // Tổng số điểm quỹ chung chuyển cho ĐL
    public double? HCol { get; set; }                                 // Tổng số điểm hết hiệu lực của tháng đối soát
    public double? ICol { get; set; }                                 // Tổng số điểm hết hạn lũy kế năm (tất cả)
    public double? JCol { get; set; }                                 // Tổng số điểm hết hạn lũy kế trong 1 năm
    public double? KCol { get; set; }                                 // Điểm tiêu dùng của hội viên hủy trong kỳ
    public double? K1Col { get; set; }                                // Điểm ĐL chuyển quỹ HV theo DV ưu đãi do Bán hạng HV từ ĐL khác
    public double? K2Col { get; set; }                                // Điểm ĐL nhận từ quỹ HV theo DV ưu đãi do Bán hạng HV từ ĐL khác
    public double? LCol { get; set; }                                 // Tổng số điểm hết hạn của tháng đối soát
    public double? PCol { get; set; }                                 // Tổng số điểm ĐL chuyển vào quỹ HV
    public double? QCol { get; set; }                                 // Tổng số điểm quỹ HV chuyển cho ĐL
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Rpt_PeriodSummaryDtl_01 (32 cột DB) — Chi tiết báo cáo đối soát mở rộng (mẫu 20230317).
/// Port 1:1 từ 12.Dev.Common/Models/Rpt_PeriodSummaryDtl_01.cs.
/// </summary>
[Table("Rpt_PeriodSummaryDtl_01")]
public class RptPeriodSummaryDtl01Entity
{
    [MaxLength(30)] public string PeriodMonth { get; set; } = "";     // Tháng đối soát (PK1)
    [MaxLength(50)] public string DLCPCode { get; set; } = "";        // Mã đại lý (PK2)
    [MaxLength(30)] public string PeriodMonthDay { get; set; } = "";  // Ngày đối soát (PK3)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức/đơn vị
    public double? ACol { get; set; }                                 // Điểm tích HV do phát sinh làm dịch vụ tại ĐL trong kỳ
    public double? BCol { get; set; }                                 // Điểm tích từ các CT ngoài Dịch vụ tại ĐL
    public double? CCol { get; set; }                                 // Điểm ĐL chuyển vào Quỹ HV tích từ HTV
    public double? DCol { get; set; }                                 // Tổng điểm tích phát sinh trong kỳ
    public double? ECol { get; set; }                                 // Điểm tiêu có nguồn tích từ làm Dịch vụ tại ĐL
    public double? FCol { get; set; }                                 // Điểm tiêu có nguồn tích từ các CT ngoài Dịch vụ tại ĐL
    public double? LCol { get; set; }                                 // Điểm tiêu có nguồn tích từ HTV
    public double? MCol { get; set; }                                 // Điểm tiêu có nguồn tích từ ĐL khác
    public double? M1Col { get; set; }                                // Điểm tiêu có nguồn tích từ HTV (KMDV)
    public double? M2Col { get; set; }                                // Điểm tiêu có nguồn tích từ HTV (KMBH)
    public double? M3Col { get; set; }                                // Điểm tiêu có nguồn tích từ HTV (KMMT)
    public double? GCol { get; set; }                                 // Tổng điểm tiêu của Đại lý
    public double? HCol { get; set; }                                 // Điểm ĐL chuyển vào quỹ HV vì đặc cách HV
    public double? H1Col { get; set; }                                // Điểm ĐL chuyển vào quỹ HV vì Bán hạng HV
    public double? K1Col { get; set; }                                // Điểm ĐL chuyển quỹ HV theo DV ưu đãi do Bán hạng HV từ ĐL khác
    public double? K2Col { get; set; }                                // Điểm ĐL nhận từ quỹ HV theo DV ưu đãi do Bán hạng HV từ ĐL khác
    public double? ICol { get; set; }                                 // Điểm ĐL nhận từ quỹ HV theo đặc cách của ĐL khác
    public double? I1Col { get; set; }                                // Điểm ĐL nhận từ quỹ HV theo Bán hạng HV của ĐL khác
    public double? QCol { get; set; }                                 // Tổng số điểm ĐL chuyển vào Quỹ HV (Theo ngày)
    public double? RCol { get; set; }                                 // Tổng số điểm Quỹ HV chuyển cho ĐL (Theo ngày)
    public double? SCol { get; set; }                                 // Kết quả đối soát theo kỳ (Ngày/Tháng)
    public double? TCol { get; set; }                                 // Tổng số điểm hết hiệu lực của tháng đối soát
    public double? UCol { get; set; }                                 // Tổng điểm hết hạn do hủy thẻ tại tháng đối soát
    public double? VCol { get; set; }                                 // Tổng số điểm hết hạn lũy kế năm (tính tất cả)
    public double? WCol { get; set; }                                 // Tổng số điểm hết hạn lũy kế trong 1 năm
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Rpt_PeriodSummary_Transaction (24 cột DB) — Chi tiết giao dịch đối soát trong kỳ.
/// Port 1:1 từ 12.Dev.Common/Models/Rpt_PeriodSummary_Transaction.cs.
/// </summary>
[Table("Rpt_PeriodSummary_Transaction")]
public class RptPeriodSummaryTransactionEntity
{
    [MaxLength(30)] public string PeriodMonth { get; set; } = "";     // Tháng đối soát (PK1)
    public long AutoID { get; set; }                                  // Số giao dịch (PK2)
    [MaxLength(100)] public string RefNo { get; set; } = "";          // Mã giao dịch / Số tham chiếu
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức
    [MaxLength(50)] public string DealPointType { get; set; } = "";   // Loại điểm
    [MaxLength(50)] public string DLCode { get; set; } = "";          // Đại lý giao dịch
    [MaxLength(100)] public string? RefCode07 { get; set; }           // Số tham chiếu 07
    [MaxLength(50)] public string MemberNo { get; set; } = "";        // Mã hội viên
    [MaxLength(200)] public string? MemberName { get; set; }          // Tên hội viên
    [MaxLength(50)] public string? CardTypeUse { get; set; }          // Hạng sử dụng
    [MaxLength(50)] public string? CardTypeInit { get; set; }         // Hạng thực
    [MaxLength(50)] public string? DLCodeExceptionally { get; set; }  // Đại lý YC đặc cách
    public double? PointChTotal { get; set; }                         // Số điểm tích hạng sử dụng
    public double? PointChTotalInit { get; set; }                     // Số điểm tích hạng thực
    public double? PointChTotalDiffer { get; set; }                   // Số điểm chênh hạng
    public double? AmountChTotal { get; set; }                        // Số điểm/tiền hạng sử dụng
    public double? AmountChTotalInit { get; set; }                    // Số điểm/tiền hạng thực
    public double? AmountChTotalDiffer { get; set; }                  // Số điểm/tiền chênh hạng
    [MaxLength(30)] public string? PointExpiryDTime { get; set; }     // Hạn sử dụng điểm
    [MaxLength(30)] public string? CreateDTimeUTC { get; set; }       // Ngày giao dịch
    [MaxLength(50)] public string? CardNo { get; set; }               // Mã kỳ xét hạng / thẻ
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Rpt_PeriodSummary_TransactionExceptionally (23 cột DB) — Giao dịch phát sinh đặc cách trong kỳ đối soát.
/// Port 1:1 từ 12.Dev.Common/Models/Rpt_PeriodSummary_TransactionExceptionally.cs.
/// </summary>
[Table("Rpt_PeriodSummary_TransactionExceptionally")]
public class RptPeriodSummaryTransactionExceptionallyEntity
{
    [MaxLength(30)] public string PeriodMonth { get; set; } = "";     // Tháng đối soát (PK1)
    public long AutoID { get; set; }                                  // Số giao dịch (PK2)
    [MaxLength(100)] public string RefNo { get; set; } = "";          // Số tham chiếu
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức
    [MaxLength(50)] public string DealPointType { get; set; } = "";   // Loại điểm
    [MaxLength(50)] public string DLCode { get; set; } = "";          // Đại lý
    [MaxLength(100)] public string? RefCode07 { get; set; }           // Số tham chiếu 07
    [MaxLength(50)] public string MemberNo { get; set; } = "";        // Mã hội viên
    [MaxLength(200)] public string? MemberName { get; set; }          // Họ và tên
    [MaxLength(50)] public string? CardTypeUse { get; set; }          // Hạng sử dụng
    [MaxLength(50)] public string? CardTypeInit { get; set; }         // Hạng thực
    [MaxLength(50)] public string? DLCodeExceptionally { get; set; }  // Đại lý YC đặc cách
    public double? PointChTotal { get; set; }                         // Số điểm hạng sử dụng
    public double? PointChTotalInit { get; set; }                     // Số điểm hạng thực
    public double? PointChTotalDiffer { get; set; }                   // Số điểm chênh hạng
    public double? AmountChTotal { get; set; }                        // Số điểm hạng sử dụng
    public double? AmountChTotalInit { get; set; }                    // Số điểm hạng thực
    public double? AmountChTotalDiffer { get; set; }                  // Số điểm chênh hạng
    [MaxLength(30)] public string? PointExpiryDTime { get; set; }     // Ngày hết hạn SD điểm
    [MaxLength(30)] public string? CreateDTimeUTC { get; set; }       // Ngày giao dịch
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng RptPE_CrdTransationDeCreaseInstPeriodDtl (31 cột DB) — Chi tiết phân bổ tiêu điểm theo kỳ đối soát.
/// Port 1:1 từ 12.Dev.Common/Models/RptPE_CrdTransationDeCreaseInstPeriodDtl.cs.
/// </summary>
[Table("RptPE_CrdTransationDeCreaseInstPeriodDtl")]
public class RptPeCrdTransationDeCreaseInstPeriodDtlEntity
{
    [MaxLength(30)] public string PeriodMonth { get; set; } = "";     // Tháng đối soát (PK1)
    [MaxLength(50)] public string RptPEPDCInstNo { get; set; } = "";  // Mã dòng báo cáo (PK2)
    [MaxLength(50)] public string MemberNo { get; set; } = "";        // Mã hội viên
    [MaxLength(50)] public string? CardNo { get; set; }               // Mã thẻ
    [MaxLength(100)] public string? RefNoIC { get; set; }             // Mã giao dịch tích điểm
    [MaxLength(100)] public string? RefNoDC { get; set; }             // Mã giao dịch tiêu điểm
    [MaxLength(100)] public string? RefNo { get; set; }               // Số RO
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string? CardTypeUseIC { get; set; }        // Hạng sử dụng tích điểm
    [MaxLength(50)] public string? CardTypeInitIC { get; set; }       // Hạng thực tích điểm
    [MaxLength(200)] public string? MemberName { get; set; }          // Tên hội viên
    [MaxLength(50)] public string? CardTypeUseDC { get; set; }        // Hạng sử dụng tiêu điểm
    [MaxLength(50)] public string? CardTypeInitDC { get; set; }       // Hạng thực tiêu điểm
    [MaxLength(30)] public string? CreateDateUTCIC { get; set; }      // Ngày giao dịch tích điểm
    public double? PointInitIC { get; set; }                          // Điểm tích
    [MaxLength(50)] public string? DealPointTypeIC { get; set; }      // Loại tích điểm
    public double? AmountChTotalIC { get; set; }                      // Điểm tích hạng sử dụng
    public double? AmountChTotalInitIC { get; set; }                  // Điểm tích hạng thực
    public double? AmountChTotalDifferIC { get; set; }                // Điểm chênh tích điểm
    [MaxLength(30)] public string? CreateDateUTCDC { get; set; }      // Ngày giao dịch tiêu điểm
    public double? PointInitDC { get; set; }                          // Điểm tiêu
    [MaxLength(50)] public string? DealPointTypeDC { get; set; }      // Loại tiêu điểm
    public double? PointDeCrease { get; set; }                        // Điểm tiêu hạng sử dụng
    public double? PointDeCreaseHTV { get; set; }                     // Điểm tiêu từ Đại lý đặc cách
    public double? PointDeCreaseDealer { get; set; }                  // Điểm tiêu từ đại lý giao dịch tích
    [MaxLength(50)] public string? DLCodeTranIC { get; set; }         // Đại lý giao dịch tích điểm
    [MaxLength(50)] public string? DLCodeExceptionallyIC { get; set; }// Đại lý đặc cách GD tích điểm
    [MaxLength(50)] public string? DLCodeTranDC { get; set; }         // Đại lý giao dịch tiêu điểm
    [MaxLength(50)] public string? DLCodeExceptionallyDC { get; set; }// ĐL YC đặc cách tiêu điểm
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Sys_User (35 cột DB) — Tài khoản người dùng hệ thống &amp; phân quyền theo Org/Đại lý.
/// Port 1:1 từ 12.Dev.Common/Models/Sys_User.cs.
/// </summary>
[Table("Sys_User")]
public class SysUserEntity
{
    [Key, MaxLength(100)] public string UserCode { get; set; } = "";  // Mã người dùng (PK, thường = Email)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(200)] public string UserName { get; set; } = "";       // Tên người dùng
    [System.Text.Json.Serialization.JsonIgnore] [MaxLength(200)] public string? UserPassword { get; set; }        // Mật khẩu
    [MaxLength(50)] public string? PhoneNo { get; set; }              // Số điện thoại
    [MaxLength(150)] public string? EMail { get; set; }               // Địa chỉ Email
    [MaxLength(50)] public string? MST { get; set; }                  // Mã số thuế đơn vị
    [MaxLength(50)] public string? OrganCode { get; set; }            // Mã tổ chức
    [MaxLength(50)] public string? DepartmentCode { get; set; }       // Mã phòng ban
    [MaxLength(100)] public string? Position { get; set; }            // Chức vụ / Vị trí
    [System.Text.Json.Serialization.JsonIgnore] [MaxLength(50)] public string? VerificationCode { get; set; }     // Mã xác thực
    [MaxLength(300)] public string? Avatar { get; set; }              // Ảnh đại diện
    [MaxLength(100)] public string? UUID { get; set; }                // UUID tài khoản
    [MaxLength(10)] public string? FlagDLAdmin { get; set; }          // Cờ quản trị đại lý ('1'/'0')
    [MaxLength(10)] public string? FlagSysAdmin { get; set; }         // Cờ quản trị hệ thống ('1'/'0')
    [MaxLength(10)] public string? FlagNNTAdmin { get; set; }         // Cờ quản trị đơn vị NNT ('1'/'0')
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức/đơn vị (OrgID)
    [MaxLength(50)] public string? CustomerCodeSys { get; set; }      // Mã KH hệ thống
    [MaxLength(50)] public string? CustomerCode { get; set; }         // Mã khách hàng
    [MaxLength(200)] public string? CustomerName { get; set; }        // Tên khách hàng
    [MaxLength(10)] public string FlagActive { get; set; } = "1";     // Trạng thái hoạt động ('1'/'0')
    [MaxLength(100)] public string? ACId { get; set; }                // AccountCenter ID
    [MaxLength(300)] public string? ACAvatar { get; set; }            // AccountCenter Avatar
    [MaxLength(150)] public string? ACEmail { get; set; }             // AccountCenter Email
    [MaxLength(20)] public string? ACLanguage { get; set; }           // AccountCenter Ngôn ngữ
    [MaxLength(200)] public string? ACName { get; set; }              // AccountCenter Tên
    [MaxLength(50)] public string? ACPhone { get; set; }              // AccountCenter SĐT
    [MaxLength(20)] public string? ACTimeZone { get; set; }           // AccountCenter Múi giờ
    [MaxLength(50)] public string? mdcpo_DLCPCode { get; set; }       // Mã đại lý phụ trách
    [MaxLength(200)] public string? mdcp_DLCPName { get; set; }       // Tên đại lý phụ trách
    [MaxLength(50)] public string? mnnt_DealerType { get; set; }      // Loại đơn vị (HO/NPP/DEALER)
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";  // Thời điểm tạo (UTC)
    [MaxLength(30)] public string? UpdateDTimeUTC { get; set; }       // Thời điểm cập nhật (UTC)
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Sys_UserInGroup (6 cột DB) — Phân nhóm quyền người dùng.
/// Port 1:1 từ 12.Dev.Common/Models/Sys_UserInGroup.cs &amp; zTemp.cs:1412-1419.
/// </summary>
[Table("Sys_UserInGroup")]
public class SysUserInGroupEntity
{
    [MaxLength(50)] public string GroupCode { get; set; } = "";       // Mã nhóm quyền (PK1)
    [MaxLength(100)] public string UserCode { get; set; } = "";       // Mã người dùng (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string? MST { get; set; }                  // Mã số thuế
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật
}

/// <summary>
/// Bảng Crd_MemberColumnChange (9 cột DB) — Danh mục cột thông tin hội viên/xe được phép đề nghị thay đổi.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Crd_MemberColumnChange.cs.
/// </summary>
[Table("Crd_MemberColumnChange")]
public class CrdMemberColumnChangeEntity
{
    [Key, MaxLength(50)] public string ColumnCode { get; set; } = ""; // Mã cột thông tin (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức
    [MaxLength(200)] public string ColumnName { get; set; } = "";     // Tên hiển thị cột
    [MaxLength(10)] public string FlagLinkMst { get; set; } = "0";    // Cờ liên kết danh mục ('1'/'0')
    [MaxLength(100)] public string? MasterName { get; set; }          // Tên bảng danh mục liên kết
    [MaxLength(400)] public string? Remark { get; set; }              // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Crd_MemberChangeInfo (26 cột DB) — Đề nghị thay đổi thông tin hội viên/xe hoặc hủy hội viên.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Crd_MemberChangeInfo.cs.
/// </summary>
[Table("Crd_MemberChangeInfo")]
public class CrdMemberChangeInfoEntity
{
    [Key, MaxLength(50)] public string RequestNo { get; set; } = "";  // Số đề nghị (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức
    [MaxLength(50)] public string MemberNo { get; set; } = "";        // Mã hội viên
    [MaxLength(50)] public string DLCodeRequest { get; set; } = "";   // Đại lý đề nghị
    [MaxLength(50)] public string RequestType { get; set; } = "CHANGEINFO"; // CHANGEINFO / CANCELMEMBER / CANCELMEMBERNOTQUERY
    [MaxLength(30)] public string RequestStatus { get; set; } = "PENDING";  // PENDING / APPROVE / FINISH / CANCEL
    [MaxLength(500)] public string? Remark { get; set; }              // Ghi chú đại lý / lý do
    [MaxLength(500)] public string? RemarkHTV { get; set; }           // Ghi chú HTV (duyệt/từ chối)
    [MaxLength(400)] public string? AttachFilePath { get; set; }      // Đường dẫn file đính kèm
    [MaxLength(200)] public string? AttachFileName { get; set; }      // Tên file đính kèm
    public double? AttachFileSize { get; set; }                       // Kích thước file đính kèm
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";  // Thời điểm tạo (UTC)
    [MaxLength(50)] public string CreateBy { get; set; } = "";        // Người tạo
    [MaxLength(30)] public string? LUDTimeUTC { get; set; }           // Thời điểm cập nhật (UTC)
    [MaxLength(50)] public string? LUBy { get; set; }                 // Người cập nhật
    [MaxLength(30)] public string? ApproveDTimeUTC { get; set; }      // Thời điểm duyệt A (UTC)
    [MaxLength(50)] public string? ApproveBy { get; set; }            // Người duyệt A
    [MaxLength(30)] public string? FinishDTimeUTC { get; set; }       // Thời điểm hoàn tất F (UTC)
    [MaxLength(50)] public string? FinishBy { get; set; }             // Người hoàn tất F
    [MaxLength(30)] public string? RejectDTimeUTC { get; set; }       // Thời điểm từ chối (UTC)
    [MaxLength(50)] public string? RejectBy { get; set; }             // Người từ chối
    [MaxLength(200)] public string? ApproveDLCode { get; set; }       // Đơn vị duyệt khóa lúc tạo đề nghị
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Crd_MemberChangeInfoDtl (10 cột DB) — Chi tiết từng trường thông tin thay đổi của đề nghị.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Crd_MemberChangeInfoDtl.cs.
/// </summary>
[Table("Crd_MemberChangeInfoDtl")]
public class CrdMemberChangeInfoDtlEntity
{
    [MaxLength(50)] public string RequestNo { get; set; } = "";       // Số đề nghị (PK1)
    [MaxLength(50)] public string ColumnCode { get; set; } = "";      // Trường thông tin thay đổi (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";       // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";           // Mã tổ chức
    [MaxLength(400)] public string? ColumnValueOld { get; set; }      // Giá trị cũ
    [MaxLength(400)] public string? ColumnValueNew { get; set; }      // Giá trị mới
    [MaxLength(400)] public string? Remark { get; set; }              // Ghi chú
    [MaxLength(30)] public string RequestDtlStatus { get; set; } = "PENDING"; // Trạng thái chi tiết ĐN
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(50)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

// =============================================================================
// WAVE 5: Mst_Customer, Mst_CustomerGroup, Mst_CardType
// =============================================================================

/// <summary>
/// Bảng Mst_Customer (60 cột DB) — Danh mục khách hàng chuẩn CustomerCenter/Loyalty.
/// Port 1:1 từ 12.Dev.Common/Models/CustomerCentrer/Mst_Customer.cs &amp; Master.1.cs:9626-9685.
/// </summary>
[Table("Mst_Customer")]
public class MstCustomerEntity
{
    [MaxLength(50)] public string OrgID { get; set; } = "";            // Mã tổ chức/đơn vị (PK1)
    [MaxLength(50)] public string CustomerCodeSys { get; set; } = "";  // Mã khách hàng hệ thống (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";        // Mã mạng lưới
    [MaxLength(50)] public string CustomerCode { get; set; } = "";     // Mã khách hàng hiển thị
    [MaxLength(50)] public string? CustomerType { get; set; }          // Loại khách hàng (CANHAN / TOCHUC)
    [MaxLength(50)] public string? CustomerGrpCode { get; set; }       // Mã nhóm khách hàng chính
    [MaxLength(50)] public string? CustomerSourceCode { get; set; }    // Nguồn khách hàng
    [MaxLength(250)] public string CustomerName { get; set; } = "";    // Tên khách hàng
    [MaxLength(250)] public string? CustomerNameEN { get; set; }       // Tên khách hàng tiếng Anh
    [MaxLength(20)] public string? CustomerGender { get; set; }        // Giới tính (M/F)
    [MaxLength(50)] public string? CustomerPhoneNo { get; set; }       // Điện thoại cố định
    [MaxLength(50)] public string? CustomerMobilePhone { get; set; }   // Điện thoại di động
    [MaxLength(50)] public string? ProvinceCode { get; set; }          // Mã Tỉnh/Thành phố
    [MaxLength(50)] public string? DistrictCode { get; set; }          // Mã Quận/Huyện
    [MaxLength(50)] public string? WardCode { get; set; }              // Mã Phường/Xã
    [MaxLength(50)] public string? AreaCode { get; set; }              // Mã khu vực
    [MaxLength(250)] public string? CustomerAvatarName { get; set; }   // Tên ảnh đại diện
    [MaxLength(500)] public string? CustomerAvatarSpec { get; set; }   // Thông số ảnh đại diện
    [MaxLength(10)] public string? FlagCustomerAvatarPath { get; set; } // Cờ đường dẫn ảnh đại diện ('1'/'0')
    [MaxLength(400)] public string? CustomerAvatarPath { get; set; }   // Đường dẫn ảnh đại diện
    [MaxLength(500)] public string? CustomerAddress { get; set; }      // Địa chỉ khách hàng
    [MaxLength(150)] public string? CustomerEmail { get; set; }        // Email khách hàng
    [MaxLength(30)] public string? CustomerDateOfBirth { get; set; }   // Ngày sinh / Ngày thành lập
    [MaxLength(50)] public string? GovIDType { get; set; }             // Loại giấy tờ tùy thân
    [MaxLength(50)] public string? GovIDCardNo { get; set; }           // Số giấy tờ (CMT/CCCD/Hộ chiếu)
    [MaxLength(30)] public string? GovIDCardDate { get; set; }         // Ngày cấp giấy tờ
    [MaxLength(250)] public string? GovIDCardPlace { get; set; }       // Nơi cấp giấy tờ
    [MaxLength(50)] public string? TaxCode { get; set; }               // Mã số thuế khách hàng
    [MaxLength(50)] public string? BankCode { get; set; }              // Mã ngân hàng
    [MaxLength(250)] public string? BankName { get; set; }             // Tên ngân hàng
    [MaxLength(50)] public string? BankAccountNo { get; set; }         // Số tài khoản ngân hàng
    [MaxLength(200)] public string? RepresentName { get; set; }        // Người đại diện pháp luật
    [MaxLength(100)] public string? RepresentPosition { get; set; }    // Chức vụ người đại diện
    [MaxLength(100)] public string? UserCodeOwner { get; set; }        // Nhân viên phụ trách chính
    [MaxLength(200)] public string? ContactName { get; set; }          // Người liên hệ
    [MaxLength(50)] public string? ContactPhone { get; set; }          // Điện thoại liên hệ
    [MaxLength(150)] public string? ContactEmail { get; set; }         // Email liên hệ
    [MaxLength(50)] public string? Fax { get; set; }                   // Số Fax
    [MaxLength(300)] public string? Facebook { get; set; }             // Liên kết Facebook
    [MaxLength(250)] public string? InvoiceCustomerName { get; set; }  // Tên người mua hàng trên hóa đơn
    [MaxLength(500)] public string? InvoiceCustomerAddress { get; set; } // Địa chỉ xuất hóa đơn
    [MaxLength(250)] public string? InvoiceOrgName { get; set; }       // Tên đơn vị xuất hóa đơn
    [MaxLength(150)] public string? InvoiceEmailSend { get; set; }     // Email nhận hóa đơn điện tử
    [MaxLength(50)] public string? MST { get; set; }                   // Mã số thuế xuất hóa đơn
    public string? ListOfCustDynamicFieldValue { get; set; }           // Dữ liệu trường động (JSON)
    [MaxLength(10)] public string FlagDealer { get; set; } = "0";      // Cờ là đại lý ('1'/'0')
    [MaxLength(10)] public string FlagSupplier { get; set; } = "0";    // Cờ là nhà cung cấp ('1'/'0')
    [MaxLength(10)] public string FlagEndUser { get; set; } = "0";     // Cờ là người dùng cuối ('1'/'0')
    [MaxLength(10)] public string FlagShipper { get; set; } = "0";     // Cờ là đơn vị vận chuyển ('1'/'0')
    [MaxLength(10)] public string FlagBank { get; set; } = "0";        // Cờ là ngân hàng ('1'/'0')
    [MaxLength(10)] public string FlagInsurrance { get; set; } = "0";  // Cờ là đơn vị bảo hiểm ('1'/'0') — giữ chính tả nguồn
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";   // Thời điểm tạo (UTC)
    [MaxLength(100)] public string CreateBy { get; set; } = "";        // Người tạo
    [MaxLength(30)] public string? LUDTimeUTC { get; set; }           // Thời điểm cập nhật (UTC)
    [MaxLength(100)] public string? LUBy { get; set; }                 // Người cập nhật
    [MaxLength(10)] public string FlagActive { get; set; } = "1";      // Trạng thái hoạt động ('1'/'0')
    [MaxLength(500)] public string? Remark { get; set; }               // Ghi chú
    [MaxLength(100)] public string? Coordinates { get; set; }          // Tọa độ GPS
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng UserOwner_Customer (7 cột DB) — Phân công nhân viên phụ trách khách hàng.
/// Port 1:1 từ 12.Dev.Common/Models/CustomerCentrer/UserOwner_Customer.cs.
/// </summary>
[Table("UserOwner_Customer")]
public class UserOwnerCustomerEntity
{
    [MaxLength(100)] public string UserCode { get; set; } = "";        // Mã nhân viên phụ trách (PK1)
    [MaxLength(50)] public string OrgID { get; set; } = "";            // Mã tổ chức (PK2)
    [MaxLength(50)] public string CustomerCodeSys { get; set; } = "";  // Mã KH hệ thống (PK3)
    [MaxLength(50)] public string NetworkID { get; set; } = "";        // Mã mạng lưới
    [MaxLength(10)] public string FlagActive { get; set; } = "1";      // Trạng thái hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_CustomerInCustomerGroup (6 cột DB) — Liên kết khách hàng thuộc nhóm khách hàng.
/// Port 1:1 từ 12.Dev.Common/Models/CustomerCentrer/Mst_CustomerInCustomerGroup.cs.
/// </summary>
[Table("Mst_CustomerInCustomerGroup")]
public class MstCustomerInCustomerGroupEntity
{
    [MaxLength(50)] public string CustomerGrpCode { get; set; } = "";  // Mã nhóm khách hàng (PK1)
    [MaxLength(50)] public string CustomerCodeSys { get; set; } = "";  // Mã KH hệ thống (PK2)
    [MaxLength(50)] public string OrgID { get; set; } = "";            // Mã tổ chức (PK3)
    [MaxLength(50)] public string NetworkID { get; set; } = "";        // Mã mạng lưới
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_CustomerInArea (6 cột DB) — Liên kết khách hàng theo khu vực.
/// Port 1:1 từ 12.Dev.Common/Models/CustomerCentrer/Mst_CustomerInArea.cs.
/// </summary>
[Table("Mst_CustomerInArea")]
public class MstCustomerInAreaEntity
{
    [MaxLength(50)] public string AreaCode { get; set; } = "";         // Mã khu vực (PK1)
    [MaxLength(50)] public string CustomerCodeSys { get; set; } = "";  // Mã KH hệ thống (PK2)
    [MaxLength(50)] public string OrgID { get; set; } = "";            // Mã tổ chức (PK3)
    [MaxLength(50)] public string NetworkID { get; set; } = "";        // Mã mạng lưới
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }        // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }              // Log người cập nhật cuối
}

/// <summary>
/// Bảng Customer_InCustomer (5 cột DB) — Quan hệ cá nhân thuộc tổ chức khách hàng.
/// Port 1:1 từ 12.Dev.Common/Models/CustomerCentrer/Customer_InCustomer.cs.
/// </summary>
[Table("Customer_InCustomer")]
public class CustomerInCustomerEntity
{
    [MaxLength(50)] public string OrgID { get; set; } = "";                   // Mã tổ chức (PK1)
    [MaxLength(50)] public string CustomerCodeSysPerson { get; set; } = "";   // Mã KH cá nhân (PK2)
    [MaxLength(50)] public string CustomerCodeSysOrg { get; set; } = "";      // Mã KH tổ chức (PK3)
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                     // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_CustomerGroup (12 cột DB) — Danh mục nhóm khách hàng (hỗ trợ cây phân cấp BU).
/// Port 1:1 từ 12.Dev.Common/Models/CustomerCentrer/Mst_CustomerGroup.cs &amp; Const.Main.cs:5080-5094.
/// </summary>
[Table("Mst_CustomerGroup")]
public class MstCustomerGroupEntity
{
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức/đơn vị (PK1)
    [MaxLength(50)] public string CustomerGrpCode { get; set; } = "";        // Mã nhóm khách hàng (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string? CustomerGrpCodeParent { get; set; }       // Mã nhóm khách hàng cha
    [MaxLength(200)] public string? CustomerGrpBUCode { get; set; }          // Đường dẫn mã phân cấp BU
    [MaxLength(200)] public string? CustomerGrpBUPattern { get; set; }       // Mẫu pattern phân cấp BU
    public int CustomerGrpLevel { get; set; } = 1;                           // Cấp độ trong cây nhóm KH
    [MaxLength(250)] public string CustomerGrpName { get; set; } = "";       // Tên nhóm khách hàng
    [MaxLength(500)] public string? CustomerGrpDesc { get; set; }            // Mô tả nhóm khách hàng
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Trạng thái hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_CustomerGroupImages (13 cột DB) — Hình ảnh đính kèm nhóm khách hàng.
/// Port 1:1 từ 12.Dev.Common/Models/CustomerCentrer/Mst_CustomerGroupImages.cs &amp; Const.Main.cs:5095-5110.
/// </summary>
[Table("Mst_CustomerGroupImages")]
public class MstCustomerGroupImagesEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long AutoID { get; set; }                                         // Khóa tự tăng (PK)
    public int Idx { get; set; }                                             // Thứ tự hiển thị
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string CustomerGrpCode { get; set; } = "";        // Mã nhóm khách hàng
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(400)] public string? ImagePath { get; set; }                  // Đường dẫn ảnh
    [MaxLength(250)] public string? ImageName { get; set; }                  // Tên file ảnh
    [MaxLength(500)] public string? ImageDesc { get; set; }                  // Mô tả ảnh
    [MaxLength(10)] public string FlagPrimaryImage { get; set; } = "0";      // Cờ ảnh đại diện chính ('1'/'0')
    [MaxLength(500)] public string? ImageSpec { get; set; }                  // Thông số ảnh
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Trạng thái hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_CardType (7 cột DB) — Danh mục hạng thẻ Loyalty (I/N/S/G/P).
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_CardType.cs &amp; Master.Loyalty.cs:6075-6083.
/// </summary>
[Table("Mst_CardType")]
public class MstCardTypeEntity
{
    [Key, MaxLength(50)]
    public string CardType { get; set; } = "";                               // Mã hạng thẻ (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(250)] public string CardTypeName { get; set; } = "";          // Tên hạng thẻ
    public double Value { get; set; }                                        // Giá trị / Thứ tự cấp bậc thẻ (> 0, duy nhất)
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Trạng thái hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

// =============================================================================
// WAVE 6: Mst_DealerCP, Req_MemberRegister, Prm_VoucherNewCar, Prm_CarRecommend, Prm_CarNew
// =============================================================================

/// <summary>
/// Bảng Mst_DealerCP (14 cột DB) — Danh mục đại lý (cây phân cấp BU từ gốc HO).
/// Port 1:1 từ 12.Dev.Common/idn.Loyalty.Common/Models/Loyalty/Mst_DealerCP.cs &amp; Master.Loyalty.cs:3291-3306.
/// </summary>
[Table("Mst_DealerCP")]
public class MstDealerCpEntity
{
    [Key, MaxLength(50)]
    public string DLCPCode { get; set; } = "";                               // Mã đại lý (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string? DLCPCodeParent { get; set; }              // Mã đại lý cha
    [MaxLength(200)] public string? DLCPBUCode { get; set; }                 // Đường dẫn mã phân cấp BU
    [MaxLength(200)] public string? DLCPBUPattern { get; set; }              // Mẫu pattern phân cấp BU
    public int DLCPLevel { get; set; } = 1;                                  // Cấp độ đại lý trong cây (1 = HO)
    [MaxLength(250)] public string DLCPName { get; set; } = "";              // Tên đại lý
    [MaxLength(50)] public string? DLCPPhoneNo { get; set; }                 // Số điện thoại đại lý
    [MaxLength(10)] public string FlagRoot { get; set; } = "0";              // Cờ đại lý gốc ('1'/'0')
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Trạng thái hoạt động ('1'/'0')
    [MaxLength(10)] public string FlagBirthPoints { get; set; } = "0";       // Cờ tặng điểm sinh nhật ('1'/'0')
    [MaxLength(500)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Map_DealerCP_Org (6 cột DB) — Ánh xạ Đại lý (DLCPCode) ↔ Tổ chức (OrgID).
/// Port 1:1 từ 12.Dev.Common/idn.Loyalty.Common/Models/Loyalty/Map_DealerCP_Org.cs.
/// </summary>
[Table("Map_DealerCP_Org")]
public class MapDealerCpOrgEntity
{
    [MaxLength(50)] public string DLCPCode { get; set; } = "";               // Mã đại lý (PK1)
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức/đơn vị (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Trạng thái hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Req_MemberRegister (44 cột DB) — Yêu cầu đăng ký hội viên trực tuyến (HyundaiMe / App).
/// Port 1:1 từ 12.Dev.Common/Models/Req_MemberRegister.cs, DDL 20231004.UpdDB.60.Member.sql &amp; Member.cs LIVE.
/// </summary>
[Table("Req_MemberRegister")]
public class ReqMemberRegisterEntity
{
    [Key, MaxLength(50)]
    public string ReqMemberRegisterCodeSys { get; set; } = "";               // Mã lượt đăng ký hệ thống (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string ReqMemberRegisterCode { get; set; } = "";  // Mã lượt đăng ký User
    [MaxLength(50)] public string ReqMemberRegisterCodeOS { get; set; } = ""; // Mã lượt đăng ký OS (HyundaiMe)
    [MaxLength(50)] public string DLCodeRegis { get; set; } = "";            // Đại lý đăng ký
    [MaxLength(30)] public string RegisterDate { get; set; } = "";           // Ngày HV đăng ký (yyyy-MM-dd)
    [MaxLength(50)] public string VIN { get; set; } = "";                    // Số khung xe
    [MaxLength(50)] public string CarNo { get; set; } = "";                  // Biển số xe
    [MaxLength(200)] public string? TradeMarkName { get; set; }              // Tên hiệu xe
    [MaxLength(200)] public string? ModelName { get; set; }                  // Tên Model xe
    [MaxLength(200)] public string? CustomerName { get; set; }               // Tên khách hàng
    [MaxLength(50)] public string? CustomerPhoneNo { get; set; }             // Số điện thoại
    [MaxLength(30)] public string? CustomerDateOfBirth { get; set; }         // Ngày sinh
    [MaxLength(50)] public string? CustomerIDNo { get; set; }                // MST/CCCD
    [MaxLength(200)] public string? CustomerEmail { get; set; }              // Email khách hàng
    [MaxLength(400)] public string? CustomerAddress { get; set; }            // Địa chỉ khách hàng
    [MaxLength(50)] public string? GenderCode { get; set; }                  // Mã giới tính
    [MaxLength(100)] public string? GenderName { get; set; }                 // Tên giới tính
    [MaxLength(50)] public string? ProvinceCode { get; set; }                // Mã Tỉnh/TP
    [MaxLength(200)] public string? ProvinceName { get; set; }               // Tên Tỉnh/TP
    [MaxLength(50)] public string? DistrictCode { get; set; }                // Mã Quận/Huyện
    [MaxLength(200)] public string? DistrictName { get; set; }               // Tên Quận/Huyện
    [MaxLength(50)] public string? MemberNoIntro { get; set; }               // Mã hội viên giới thiệu
    [MaxLength(10)] public string FlagIsSyncDMS { get; set; } = "0";         // Trạng thái đồng bộ DMS ('0'/'1')
    [MaxLength(30)] public string? SyncDMSDTime { get; set; }                // Thời điểm đồng bộ DMS
    [MaxLength(100)] public string? SyncDMSBy { get; set; }                  // Người đồng bộ DMS (Member.cs:4431)
    public string? SyncDMSError { get; set; }                                // Chi tiết lỗi đồng bộ DMS
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";         // Thời điểm tạo (UTC)
    [MaxLength(100)] public string CreateBy { get; set; } = "";              // Người tạo
    [MaxLength(30)] public string LUDTimeUTC { get; set; } = "";             // Thời điểm cập nhật (UTC)
    [MaxLength(100)] public string LUBy { get; set; } = "";                  // Người cập nhật
    [MaxLength(30)] public string? ApproveDTimeUTC { get; set; }            // Thời điểm duyệt (UTC)
    [MaxLength(100)] public string? ApproveBy { get; set; }                  // Người duyệt
    [MaxLength(30)] public string? CancelDTimeUTC { get; set; }             // Thời điểm hủy (UTC)
    [MaxLength(100)] public string? CancelBy { get; set; }                   // Người hủy
    [MaxLength(30)] public string? RejectDTimeUTC { get; set; }             // Thời điểm từ chối (UTC)
    [MaxLength(100)] public string? RejectBy { get; set; }                   // Người từ chối
    [MaxLength(30)] public string? FinishDTimeUTC { get; set; }             // Thời điểm hoàn tất (UTC)
    [MaxLength(100)] public string? FinishBy { get; set; }                   // Người hoàn tất
    [MaxLength(30)] public string ReqMemberRegisterStatus { get; set; } = "PENDING"; // PENDING / APPROVE / FINISH / CANCEL / REJECT
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú / Lý do
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Req_MemberRegisterIDAttachFile (9 cột DB) — File đính kèm giấy tờ tùy thân yêu cầu đăng ký.
/// </summary>
[Table("Req_MemberRegisterIDAttachFile")]
public class ReqMemberRegisterIdAttachFileEntity
{
    [MaxLength(50)] public string ReqMemberRegisterCodeSys { get; set; } = ""; // Mã lượt đăng ký (PK1)
    public int Idx { get; set; }                                             // Thứ tự file (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string FileType { get; set; } = "";               // Loại file
    [MaxLength(200)] public string FileName { get; set; } = "";              // Tên file
    [MaxLength(400)] public string? FilePath { get; set; }                   // Đường dẫn file
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Req_MemberRegisterVehicleAttachFile (9 cột DB) — File đính kèm giấy tờ xe yêu cầu đăng ký.
/// </summary>
[Table("Req_MemberRegisterVehicleAttachFile")]
public class ReqMemberRegisterVehicleAttachFileEntity
{
    [MaxLength(50)] public string ReqMemberRegisterCodeSys { get; set; } = ""; // Mã lượt đăng ký (PK1)
    public int Idx { get; set; }                                             // Thứ tự file (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string FileType { get; set; } = "";               // Loại file
    [MaxLength(200)] public string FileName { get; set; } = "";              // Tên file
    [MaxLength(400)] public string? FilePath { get; set; }                   // Đường dẫn file
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Req_MemberRegisterAttachFile (9 cột DB) — File đính kèm xử lý/duyệt/từ chối yêu cầu đăng ký.
/// </summary>
[Table("Req_MemberRegisterAttachFile")]
public class ReqMemberRegisterAttachFileEntity
{
    [MaxLength(50)] public string ReqMemberRegisterCodeSys { get; set; } = ""; // Mã lượt đăng ký (PK1)
    public int Idx { get; set; }                                             // Thứ tự file (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string FileType { get; set; } = "";               // Loại file
    [MaxLength(200)] public string FileName { get; set; } = "";              // Tên file
    [MaxLength(400)] public string? FilePath { get; set; }                   // Đường dẫn file
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Prm_VoucherNewCar (27 cột DB) — Chương trình NPP tặng điểm Voucher xe mới.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Prm_VoucherNewCar.cs, DDL 20250912.CreTb.Prm_VoucherNewCar.sql &amp; Promotion.cs:7007-7008.
/// </summary>
[Table("Prm_VoucherNewCar")]
public class PrmVoucherNewCarEntity
{
    [Key, MaxLength(50)]
    public string PrmVoucherCode { get; set; } = "";                         // Mã chương trình (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(200)] public string PrmVoucherName { get; set; } = "";        // Tên chương trình
    [MaxLength(30)] public string EffDateStart { get; set; } = "";           // Ngày hiệu lực từ (yyyy-MM-dd)
    [MaxLength(30)] public string EffDateEnd { get; set; } = "";             // Ngày hiệu lực đến (yyyy-MM-dd)
    public double QtyDayLimitFDlvDate { get; set; }                            // Số ngày giới hạn từ ngày giao xe
    public double ValidityPeriod { get; set; }                                 // Thời hạn Voucher (tháng/ngày)
    [MaxLength(10)] public string FlagAllModel { get; set; } = "0";          // Cờ áp dụng tất cả Model ('1'/'0')
    public double PointVoucherAllModel { get; set; }                           // Điểm tặng xe mới all Model - hạng sử dụng
    public double PointUseLimitAllModel { get; set; }                          // Điểm sử dụng tối đa/lần dịch vụ all Model
    public double PointActualVCAllModel { get; set; }                          // Điểm tặng xe mới all Model - hạng thực
    public double QtyUseLimitAllModel { get; set; } = 1;                     // Giới hạn số lần sử dụng voucher all Model
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";         // Thời điểm tạo (UTC)
    [MaxLength(100)] public string CreateBy { get; set; } = "";              // Người tạo
    [MaxLength(30)] public string? LUDTimeUTC { get; set; }                  // Thời điểm cập nhật (UTC)
    [MaxLength(100)] public string? LUBy { get; set; }                       // Người cập nhật
    [MaxLength(30)] public string? ApprDTimeUTC { get; set; }                // Thời điểm duyệt A (UTC)
    [MaxLength(100)] public string? ApprBy { get; set; }                     // Người duyệt A
    [MaxLength(30)] public string? FinishDTimeUTC { get; set; }              // Thời điểm duyệt F (UTC)
    [MaxLength(100)] public string? FinishBy { get; set; }                   // Người duyệt F
    [MaxLength(30)] public string? CancelDTimeUTC { get; set; }              // Thời điểm hủy (UTC)
    [MaxLength(100)] public string? CancelBy { get; set; }                   // Người hủy
    [MaxLength(30)] public string PrmVoucherStatus { get; set; } = "PENDING"; // PENDING / APPROVE / FINISH / CANCEL
    [MaxLength(400)] public string? Remark { get; set; }                     // Mô tả
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Prm_VoucherNewCarDtl (10 cột DB) — Chi tiết mức điểm Voucher xe mới theo nhóm Model.
/// </summary>
[Table("Prm_VoucherNewCarDtl")]
public class PrmVoucherNewCarDtlEntity
{
    [MaxLength(50)] public string PrmVoucherCode { get; set; } = "";         // Mã chương trình (PK1)
    public int Idx { get; set; }                                             // Thứ tự dòng (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    public double PointVoucher { get; set; }                                   // Điểm tặng xe mới - hạng sử dụng
    public double PointUseLimit { get; set; }                                  // Điểm sử dụng tối đa mỗi lần dịch vụ
    public double PointActualVoucher { get; set; }                             // Điểm tặng xe mới - hạng thực
    public double QtyUseLimit { get; set; } = 1;                             // Giới hạn số lần sử dụng voucher
    [MaxLength(400)] public string? Remark { get; set; }                     // Mô tả
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Prm_VoucherNewCarSpec (6 cột DB) — Danh sách Model xe áp dụng cho từng nhóm chi tiết Voucher xe mới.
/// </summary>
[Table("Prm_VoucherNewCarSpec")]
public class PrmVoucherNewCarSpecEntity
{
    [MaxLength(50)] public string PrmVoucherCode { get; set; } = "";         // Mã chương trình (PK1)
    public int Idx { get; set; }                                             // Thứ tự dòng Dtl (PK2)
    [MaxLength(50)] public string ModelCode { get; set; } = "";              // Mã Model xe (PK3)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Prm_CarRecommend (24 cột DB) — Chương trình ưu đãi giới thiệu khách mua xe.
/// Port 1:1 từ 12.Dev.Common/Models/Prm_CarRecommend.cs &amp; Promotion.cs:3844-3905.
/// </summary>
[Table("Prm_CarRecommend")]
public class PrmCarRecommendEntity
{
    [Key, MaxLength(50)]
    public string PRMCRCodeSys { get; set; } = "";                           // Mã chương trình hệ thống (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string DLCPCode { get; set; } = "";               // Mã đại lý áp dụng
    [MaxLength(100)] public string PRMCRCode { get; set; } = "";             // Mã chương trình hiển thị
    [MaxLength(200)] public string? PRMCRName { get; set; }                  // Tên chương trình
    [MaxLength(30)] public string EffDateStart { get; set; } = "";           // Ngày hiệu lực từ (yyyy-MM-dd)
    [MaxLength(30)] public string EffDateEnd { get; set; } = "2100-01-01";   // Ngày hiệu lực đến (yyyy-MM-dd)
    [MaxLength(10)] public string FlagAllModel { get; set; } = "0";          // Cờ áp dụng tất cả Model ('1'/'0')
    public double? PointValAllModel { get; set; }                            // Điểm thưởng giới thiệu all Model
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";         // Thời điểm tạo (UTC)
    [MaxLength(100)] public string CreateBy { get; set; } = "";              // Người tạo
    [MaxLength(30)] public string LUDTimeUTC { get; set; } = "";             // Thời điểm cập nhật (UTC)
    [MaxLength(100)] public string LUBy { get; set; } = "";                  // Người cập nhật
    [MaxLength(30)] public string? ApprDTimeUTC { get; set; }                // Thời điểm duyệt A (UTC)
    [MaxLength(100)] public string? ApprBy { get; set; }                     // Người duyệt A
    [MaxLength(30)] public string? FinishDTimeUTC { get; set; }              // Thời điểm duyệt F (UTC)
    [MaxLength(100)] public string? FinishBy { get; set; }                   // Người duyệt F
    [MaxLength(30)] public string? CancelDTimeUTC { get; set; }              // Thời điểm hủy (UTC)
    [MaxLength(100)] public string? CancelBy { get; set; }                   // Người hủy
    [MaxLength(30)] public string PRMCRStatus { get; set; } = "PENDING";     // PENDING / APPROVE / FINISH / CANCEL
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Prm_CarRecommendDtl (9 cột DB) — Chi tiết điểm thưởng giới thiệu xe theo nhóm Model.
/// </summary>
[Table("Prm_CarRecommendDtl")]
public class PrmCarRecommendDtlEntity
{
    [MaxLength(50)] public string PRMCRCodeSys { get; set; } = "";           // Mã chương trình hệ thống (PK1)
    public int Idx { get; set; }                                             // Thứ tự dòng (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    public double PointVal { get; set; }                                       // Điểm thưởng giới thiệu
    [MaxLength(30)] public string PRMCRStatusDtl { get; set; } = "PENDING";  // Trạng thái dòng chi tiết
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Prm_CarRecommendSpec (8 cột DB) — Danh sách Model xe áp dụng cho từng dòng chi tiết giới thiệu xe.
/// </summary>
[Table("Prm_CarRecommendSpec")]
public class PrmCarRecommendSpecEntity
{
    [MaxLength(50)] public string PRMCRCodeSys { get; set; } = "";           // Mã chương trình hệ thống (PK1)
    public int Idx { get; set; }                                             // Thứ tự dòng Dtl (PK2)
    [MaxLength(50)] public string ModelCode { get; set; } = "";              // Mã Model xe (PK3)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(30)] public string PRMCRStatusSpec { get; set; } = "PENDING"; // Trạng thái Spec
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Prm_CarNew (24 cột DB) — Chương trình ưu đãi tặng điểm mua xe mới tại đại lý.
/// Port 1:1 từ 12.Dev.Common/Models/Prm_CarNew.cs &amp; Promotion.cs:860-914.
/// </summary>
[Table("Prm_CarNew")]
public class PrmCarNewEntity
{
    [Key, MaxLength(50)]
    public string PRMCNCodeSys { get; set; } = "";                           // Mã chương trình hệ thống (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string DLCPCode { get; set; } = "";               // Mã đại lý áp dụng
    [MaxLength(100)] public string PRMCNCode { get; set; } = "";             // Mã chương trình hiển thị
    [MaxLength(200)] public string? PRMCNName { get; set; }                  // Tên chương trình
    [MaxLength(30)] public string EffDateStart { get; set; } = "";           // Ngày hiệu lực từ (yyyy-MM-dd)
    [MaxLength(30)] public string EffDateEnd { get; set; } = "2100-01-01";   // Ngày hiệu lực đến (yyyy-MM-dd)
    [MaxLength(10)] public string FlagAllModel { get; set; } = "0";          // Cờ áp dụng tất cả Model ('1'/'0')
    public double? PointValAllModel { get; set; }                            // Điểm tặng mua xe mới all Model
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";         // Thời điểm tạo (UTC)
    [MaxLength(100)] public string CreateBy { get; set; } = "";              // Người tạo
    [MaxLength(30)] public string LUDTimeUTC { get; set; } = "";             // Thời điểm cập nhật (UTC)
    [MaxLength(100)] public string LUBy { get; set; } = "";                  // Người cập nhật
    [MaxLength(30)] public string? ApprDTimeUTC { get; set; }                // Thời điểm duyệt A (UTC)
    [MaxLength(100)] public string? ApprBy { get; set; }                     // Người duyệt A
    [MaxLength(30)] public string? FinishDTimeUTC { get; set; }              // Thời điểm duyệt F (UTC)
    [MaxLength(100)] public string? FinishBy { get; set; }                   // Người duyệt F
    [MaxLength(30)] public string? CancelDTimeUTC { get; set; }              // Thời điểm hủy (UTC)
    [MaxLength(100)] public string? CancelBy { get; set; }                   // Người hủy
    [MaxLength(30)] public string PRMCNStatus { get; set; } = "PENDING";     // PENDING / APPROVE / FINISH / CANCEL
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Prm_CarNewDtl (9 cột DB) — Chi tiết điểm tặng mua xe mới theo nhóm Model.
/// </summary>
[Table("Prm_CarNewDtl")]
public class PrmCarNewDtlEntity
{
    [MaxLength(50)] public string PRMCNCodeSys { get; set; } = "";           // Mã chương trình hệ thống (PK1)
    public int Idx { get; set; }                                             // Thứ tự dòng (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    public double PointVal { get; set; }                                       // Điểm tặng mua xe mới
    [MaxLength(30)] public string PRMCNStatusDtl { get; set; } = "PENDING";  // Trạng thái dòng chi tiết
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Prm_CarNewSpec (8 cột DB) — Danh sách Model xe áp dụng cho từng dòng chi tiết mua xe mới.
/// </summary>
[Table("Prm_CarNewSpec")]
public class PrmCarNewSpecEntity
{
    [MaxLength(50)] public string PRMCNCodeSys { get; set; } = "";           // Mã chương trình hệ thống (PK1)
    public int Idx { get; set; }                                             // Thứ tự dòng Dtl (PK2)
    [MaxLength(50)] public string ModelCode { get; set; } = "";              // Mã Model xe (PK3)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(30)] public string PRMCNStatusSpec { get; set; } = "PENDING"; // Trạng thái Spec
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

// =============================================================================
// WAVE 7: Crd_DealSerRO*, Crd_MemberDiscountTransaction, Mst_BirthPolicy*,
// Mst_ParamSys, Mst_ExpenseType, Mst_PolicyExpenseType, Mst_PolicyMoneyToPointService*,
// RptPE_CrdTransationDeCreaseInst, RptPE_CrdTransationInCreaseHist
// =============================================================================

/// <summary>
/// Bảng Crd_DealSerRO (42 cột DB) — Giao dịch báo giá / quyết toán dịch vụ sửa chữa RO.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Crd_DealSerRO.cs &amp; Card.Deal.cs:12615-12704.
/// </summary>
[Table("Crd_DealSerRO")]
public class CrdDealSerRoEntity
{
    [Key, MaxLength(50)]
    public string DealSerRONo { get; set; } = "";                            // Số báo giá / RO (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string DLCode { get; set; } = "";                 // Mã đại lý
    [MaxLength(50)] public string MemberNo { get; set; } = "";               // Mã hội viên
    [MaxLength(50)] public string CardNo { get; set; } = "";                 // Mã thẻ hội viên
    [MaxLength(50)] public string DealPointType { get; set; } = "CONSUMPTION"; // Loại giao dịch
    [MaxLength(50)] public string CardType { get; set; } = "I";              // Hạng thẻ hiện tại
    [MaxLength(50)] public string? CardTypeExpect { get; set; }             // Hạng thẻ dự kiến sau GD
    [MaxLength(50)] public string? PolicyCode { get; set; }                 // Mã chính sách quy đổi
    [MaxLength(50)] public string? ParamCode { get; set; }                  // Mã tham số hệ thống
    public double? TotalAmountRO { get; set; }                               // Tổng giá trị báo giá RO
    public double? AmountRO { get; set; }                                    // Giá trị báo giá tích điểm
    public double? AmountUse { get; set; }                                   // Số tiền/điểm sử dụng từ RO
    public double? AmountEnd { get; set; }                                   // Giá trị tích lũy trước/sau GD
    public double? AmountTotal { get; set; }                                 // Tiền tặng từ báo giá
    public double? PointTotal { get; set; }                                  // Điểm tích tiêu dùng
    public double? PointAvail { get; set; }                                  // Điểm khả dụng trong kỳ thẻ
    public double? PointEnd { get; set; }                                    // Điểm tích lũy cuối kỳ
    public double? PointRankTotal { get; set; }                              // Điểm tích xét hạng
    public double? PolicyPointUnit { get; set; }                             // Điểm đơn vị theo chính sách
    public double? PolicyAmountUnit { get; set; }                            // Tiền đơn vị theo chính sách
    public double? ParamPointUnit { get; set; }                              // Điểm đơn vị theo tham số
    public double? ParamAmountUnit { get; set; }                             // Tiền đơn vị theo tham số
    public double? PointConsumptionPrm { get; set; }                         // Điểm tích tiêu dùng khuyến mại
    public double? PointVoucher { get; set; }                                // Tổng điểm voucher SD (hạng sử dụng)
    public double? PointActualVoucher { get; set; }                          // Tổng điểm voucher SD (hạng thực)
    public double? TotalDiscount { get; set; }                               // Tổng giá trị chiết khấu
    public double? TotalAmountForDC { get; set; }                            // Tổng giá trị RO dùng tính chiết khấu
    [MaxLength(30)] public string? EffDateEnd { get; set; }                  // Ngày hết hạn kỳ thẻ
    [MaxLength(30)] public string DealSerROStatus { get; set; } = "PENDING"; // Trạng thái RO
    [MaxLength(10)] public string? FlagOnlyPoint { get; set; }               // Cờ chỉ tích điểm ('1'/'0')
    [MaxLength(500)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";         // Thời điểm tạo (UTC)
    [MaxLength(100)] public string CreateBy { get; set; } = "";              // Người tạo
    [MaxLength(30)] public string? LUDTimeUTC { get; set; }                  // Thời điểm cập nhật (UTC)
    [MaxLength(100)] public string? LUBy { get; set; }                       // Người cập nhật
    [MaxLength(30)] public string? ApprDTimeUTC { get; set; }                // Thời điểm duyệt (UTC)
    [MaxLength(100)] public string? ApprBy { get; set; }                     // Người duyệt
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }              // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
    [MaxLength(10)] public string FlagNoServiceTurn { get; set; } = "0";     // Cờ không tính lượt dịch vụ ('1'/'0')
    [MaxLength(64)] public string? IdempotencyKey { get; set; }             // Khóa chống trùng RO — Wave 1B
    [MaxLength(32)] public string? ApprovalStatus { get; set; } = "SETTLED"; // SETTLED / VOIDED — Wave 1B
    [MaxLength(32)] public string? VoidReasonCode { get; set; }             // Mã lý do hủy RO — Wave 1B
    [MaxLength(100)] public string? VoidedBy { get; set; }                   // Người duyệt hủy RO — Wave 1B
    [MaxLength(30)] public string? VoidedDTimeUTC { get; set; }              // Thời điểm hủy RO — Wave 1B
}

/// <summary>
/// Bảng Crd_DealSerRODtl (26 cột DB) — Chi tiết đối tượng thanh toán của báo giá RO.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Crd_DealSerRODtl.cs &amp; Card.Deal.cs:12709-12766.
/// </summary>
[Table("Crd_DealSerRODtl")]
public class CrdDealSerRoDtlEntity
{
    [MaxLength(50)] public string DealSerRONo { get; set; } = "";            // Số báo giá / RO (PK1)
    [MaxLength(50)] public string ExpenseType { get; set; } = "";            // Mã loại đối tượng thanh toán (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string? PolicyExpenseTypeNo { get; set; }        // Mã chính sách đối tượng thanh toán
    public double? Amount { get; set; }                                      // Số tiền thanh toán
    [MaxLength(10)] public string FlagPoint { get; set; } = "1";             // Cờ tính điểm ('1'/'0')
    public double? AmountRate { get; set; }                                  // Tỷ lệ tích điểm
    [MaxLength(10)] public string? FlagDiscount { get; set; }                // Cờ áp chiết khấu ('1'/'0')
    public double? DiscountRate { get; set; }                                // Tỷ lệ chiết khấu (0..100)
    public double? AmountForDC { get; set; }                                 // Giá trị dùng tính chiết khấu
    [MaxLength(100)] public string? FunctionName { get; set; }               // Tên hàm sinh dòng
    [MaxLength(50)] public string? FunctionActionType { get; set; }          // Loại hành động
    [MaxLength(400)] public string? FunctionRemark { get; set; }             // Diễn giải
    [MaxLength(50)] public string? RefType { get; set; }                     // Loại chứng từ tham chiếu
    [MaxLength(100)] public string? RefCode00 { get; set; }                  // Tham chiếu 00
    [MaxLength(100)] public string? RefCode01 { get; set; }                  // Tham chiếu 01
    [MaxLength(100)] public string? RefCode02 { get; set; }                  // Tham chiếu 02
    [MaxLength(100)] public string? RefCode03 { get; set; }                  // Tham chiếu 03
    [MaxLength(100)] public string? RefCode04 { get; set; }                  // Tham chiếu 04
    [MaxLength(100)] public string? RefCode05 { get; set; }                  // Tham chiếu 05
    [MaxLength(30)] public string? DealSerROStatusDtl { get; set; }          // Trạng thái chi tiết RO
    [MaxLength(30)] public string? CreateDTimeUTC { get; set; }              // Thời điểm tạo (UTC)
    [MaxLength(100)] public string? CreateBy { get; set; }                   // Người tạo
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Crd_DealSerROVoucher (7 cột DB) — Danh sách voucher sử dụng trong báo giá RO.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Crd_DealSerROVoucher.cs &amp; DDL 20250918 + 20260813.
/// </summary>
[Table("Crd_DealSerROVoucher")]
public class CrdDealSerRoVoucherEntity
{
    [MaxLength(50)] public string DealSerRONo { get; set; } = "";            // Số báo giá / RO (PK1)
    [MaxLength(50)] public string VoucherNo { get; set; } = "";              // Mã voucher sử dụng (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    public double? PointVCUse { get; set; }                                  // Điểm voucher sử dụng (hạng sử dụng)
    public double? PointActualVCUse { get; set; }                            // Điểm voucher sử dụng (hạng thực)
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Crd_MemberDiscountTransaction (32 cột DB) — Sổ cái giao dịch chiết khấu dịch vụ (DISCOUNTRO).
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Crd_MemberDiscountTransaction.cs &amp; DDL 20260817.
/// </summary>
[Table("Crd_MemberDiscountTransaction")]
public class CrdMemberDiscountTransactionEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long AutoId { get; set; }                                         // Số giao dịch tự tăng (PK)
    [MaxLength(100)] public string RefNo { get; set; } = "";                 // Số tham chiếu (DealSerRONo)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string DLCode { get; set; } = "";                 // Đại lý giao dịch
    [MaxLength(50)] public string MemberNo { get; set; } = "";               // Mã hội viên
    [MaxLength(50)] public string CardNo { get; set; } = "";                 // Mã kỳ xét hạng / thẻ
    [MaxLength(50)] public string CardTypeUse { get; set; } = "I";           // Hạng sử dụng
    [MaxLength(50)] public string CardTypeInit { get; set; } = "I";          // Hạng thực
    [MaxLength(50)] public string CardTypeApply { get; set; } = "I";         // Hạng áp dụng chiết khấu
    [MaxLength(50)] public string DealPointType { get; set; } = "DISCOUNTRO"; // Loại giao dịch
    [MaxLength(50)] public string PolicyCode { get; set; } = "";             // Mã chính sách
    public double? PolicyDiscountRate { get; set; }                          // % chiết khấu theo chính sách
    [MaxLength(50)] public string? DLCodeExceptionally { get; set; }         // Mã đại lý đặc cách
    [MaxLength(10)] public string? FlagExceptionally { get; set; }           // Cờ đặc cách ('1'/'0')
    [MaxLength(30)] public string EffDateStart { get; set; } = "";           // Ngày bắt đầu kỳ xét hạng
    [MaxLength(30)] public string EffDateEnd { get; set; } = "";             // Ngày kết thúc kỳ xét hạng
    public double? PointChTotal { get; set; }                                // Tổng tiền chiết khấu
    public double? AmountForDC { get; set; }                                 // Doanh thu tính chiết khấu
    [MaxLength(30)] public string CreateDate { get; set; } = "";             // Ngày thực hiện (yyyy-MM-dd)
    [MaxLength(100)] public string? RefCode00 { get; set; }                  // Tham chiếu 00
    [MaxLength(100)] public string? RefCode01 { get; set; }                  // Tham chiếu 01
    [MaxLength(100)] public string? RefCode02 { get; set; }                  // Tham chiếu 02
    [MaxLength(100)] public string? RefCode03 { get; set; }                  // Tham chiếu 03
    [MaxLength(100)] public string? RefCode04 { get; set; }                  // Tham chiếu 04
    [MaxLength(100)] public string? RefCode05 { get; set; }                  // Tham chiếu 05
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";         // Thời điểm tạo (UTC)
    [MaxLength(100)] public string CreateBy { get; set; } = "";              // Người tạo
    [MaxLength(30)] public string? LUDTimeUTC { get; set; }                  // Thời điểm cập nhật (UTC)
    [MaxLength(100)] public string? LUBy { get; set; }                       // Người cập nhật
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_ParamSys (6 cột DB) — Tham số quy đổi điểm toàn hệ thống (UNITPOINTTOMONEY...).
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_ParamSys.cs &amp; Mst_Param.sql.
/// </summary>
[Table("Mst_ParamSys")]
public class MstParamSysEntity
{
    [Key, MaxLength(200)] public string ParamCode { get; set; } = "";        // Mã tham số (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(400)] public string? ParamValue { get; set; }                 // Giá trị tham số
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_ExpenseType (7 cột DB) — Danh mục đối tượng thanh toán dịch vụ (ROREPAIR, BAO_HIEM...).
/// </summary>
[Table("Mst_ExpenseType")]
public class MstExpenseTypeEntity
{
    [Key, MaxLength(50)] public string ExpenseType { get; set; } = "";       // Mã đối tượng thanh toán (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string ExpenseTypeName { get; set; } = "";       // Tên đối tượng thanh toán
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_PolicyExpenseType (17 cột DB) — Chính sách tỷ lệ tích điểm, giới hạn &amp; chiết khấu theo đối tượng thanh toán.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_PolicyExpenseType.cs &amp; DDL 20221026 + 20260724.
/// </summary>
[Table("Mst_PolicyExpenseType")]
public class MstPolicyExpenseTypeEntity
{
    [MaxLength(50)] public string PolicyExpenseTypeNo { get; set; } = "";    // Mã chính sách (PK1)
    [MaxLength(50)] public string ExpenseType { get; set; } = "";            // Mã đối tượng thanh toán (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string ExpenseTypeNameActual { get; set; } = ""; // Tên đối tượng thực tế
    [MaxLength(200)] public string? ExpenseTypeName { get; set; }            // Tên hiển thị
    [MaxLength(10)] public string FlagPoint { get; set; } = "1";             // Cờ tính điểm tiêu dùng ('1'/'0')
    public double AmountRate { get; set; } = 1;                              // Tỷ lệ tích điểm
    public double MaxRankReviewPoint { get; set; } = 999999999;              // Điểm xét hạng tối đa
    public double MaxAccumulationPoint { get; set; } = 999999999;            // Điểm tích lũy tối đa
    [MaxLength(10)] public string FlagCountService { get; set; } = "1";      // Cờ tính lượt dịch vụ ('1'/'0')
    [MaxLength(10)] public string FlagPointRank { get; set; } = "1";         // Cờ tính điểm xét hạng ('1'/'0')
    [MaxLength(10)] public string FlagDiscount { get; set; } = "0";          // Cờ chiết khấu dịch vụ ('1'/'0')
    public double DiscountRate { get; set; } = 0;                            // Tỷ lệ chiết khấu đối tượng (0..100)
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_PolicyMoneyToPointService (8 cột DB) — Chính sách quy đổi tiền dịch vụ sang điểm theo kỳ.
/// </summary>
[Table("Mst_PolicyMoneyToPointService")]
public class MstPolicyMoneyToPointServiceEntity
{
    [Key, MaxLength(50)] public string PolicyCode { get; set; } = "";        // Mã chính sách (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(30)] public string EffDateStart { get; set; } = "";           // Hiệu lực từ (yyyy-MM-dd)
    [MaxLength(30)] public string EffDateEnd { get; set; } = "";             // Hiệu lực đến (yyyy-MM-dd)
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
}

/// <summary>
/// Bảng Mst_PolicyMoneyToPointServiceDtl (11 cột DB) — Chi tiết quy đổi tiền→điểm, mốc lượt DV &amp; % chiết khấu theo hạng thẻ.
/// </summary>
[Table("Mst_PolicyMoneyToPointServiceDtl")]
public class MstPolicyMoneyToPointServiceDtlEntity
{
    [MaxLength(50)] public string PolicyCode { get; set; } = "";             // Mã chính sách (PK1)
    [MaxLength(50)] public string CardType { get; set; } = "";               // Hạng thẻ (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    public double ConvertValue { get; set; }                                 // Giá trị quy đổi (VNĐ)
    public double ConvertPoint { get; set; }                                 // Điểm quy đổi tương ứng
    public double ValueRankCardType { get; set; }                            // Mốc doanh thu tính 1 lượt dịch vụ
    public double DiscountRate { get; set; }                                 // % chiết khấu dịch vụ theo hạng thẻ (0..100)
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
}

/// <summary>
/// Bảng Mst_BirthPolicy (12 cột DB) — Chính sách tặng điểm / voucher sinh nhật hội viên.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_BirthPolicy.cs &amp; DDL 20221026 + 20260724.
/// </summary>
[Table("Mst_BirthPolicy")]
public class MstBirthPolicyEntity
{
    [Key, MaxLength(50)] public string BirthPolicyNo { get; set; } = "";     // Mã chính sách sinh nhật (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string? ParamPrType { get; set; }                 // Loại ưu đãi
    [MaxLength(200)] public string? BirthPolicyName { get; set; }            // Tên chương trình sinh nhật
    [MaxLength(30)] public string EffDateStart { get; set; } = "";           // Ngày hiệu lực từ (yyyy-MM-dd)
    [MaxLength(30)] public string EffDateEnd { get; set; } = "2100-01-01";   // Ngày hiệu lực đến (yyyy-MM-dd)
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(10)] public string FlagPoint { get; set; } = "1";             // Cờ tặng điểm sinh nhật ('1'/'0')
    [MaxLength(10)] public string FlagVoucher { get; set; } = "0";           // Cờ tặng voucher sinh nhật ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_BirthPolicyDtl (9 cột DB) — Chi tiết điểm &amp; voucher sinh nhật theo hạng thẻ.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_BirthPolicyDtl.cs &amp; DDL 20221026 + 20260724.
/// </summary>
[Table("Mst_BirthPolicyDtl")]
public class MstBirthPolicyDtlEntity
{
    [MaxLength(50)] public string BirthPolicyNo { get; set; } = "";          // Mã chính sách sinh nhật (PK1)
    [MaxLength(50)] public string CardType { get; set; } = "";               // Hạng thẻ (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    public double Point { get; set; }                                        // Điểm tặng sinh nhật
    public double VoucherValue { get; set; }                                 // Giá trị voucher sinh nhật
    public double VoucherExpireDays { get; set; }                            // Số ngày hiệu lực voucher
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng RptPE_CrdTransationDeCreaseInst (11 cột DB) — Phân bổ tiêu điểm (liên kết giao dịch tích RefNoIC ↔ tiêu RefNoDC).
/// Port 1:1 từ DDL 20221207.z11.45.Transaction.PointExpiry.sql:47-58 &amp; 20230311:4.
/// </summary>
[Table("RptPE_CrdTransationDeCreaseInst")]
public class RptPeCrdTransationDeCreaseInstEntity
{
    [MaxLength(50)] public string RptPEPDCInstNo { get; set; } = "";         // Mã phân bổ (PK1)
    [MaxLength(50)] public string MemberNo { get; set; } = "";               // Mã hội viên (PK2)
    [MaxLength(50)] public string CardNo { get; set; } = "";                 // Mã thẻ (PK3)
    [MaxLength(50)] public string RefNoIC { get; set; } = "";                // AutoId giao dịch tích điểm (PK4)
    [MaxLength(50)] public string RefNoDC { get; set; } = "";                // AutoId giao dịch tiêu điểm (PK5)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    public double? PointDeCrease { get; set; }                               // Số điểm tiêu phân bổ
    [MaxLength(30)] public string? PeriodMonth { get; set; }                 // Tháng kỳ phân bổ (yyyy-MM-01)
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";         // Thời điểm tạo (UTC)
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng RptPE_CrdTransationInCreaseHist (15 cột DB) — Lịch sử chốt điểm hết hạn của giao dịch tích điểm.
/// Port 1:1 từ DDL 20221207.z11.45.Transaction.PointExpiry.sql:208-224.
/// </summary>
[Table("RptPE_CrdTransationInCreaseHist")]
public class RptPeCrdTransationInCreaseHistEntity
{
    [MaxLength(50)] public string RptPEPDCInstNo { get; set; } = "";         // Mã đợt chốt hết hạn (PK1)
    [MaxLength(50)] public string MemberNo { get; set; } = "";               // Mã hội viên (PK2)
    [MaxLength(50)] public string CardNo { get; set; } = "";                 // Mã thẻ (PK3)
    [MaxLength(50)] public string RefNo { get; set; } = "";                  // AutoId giao dịch tích điểm (PK4)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(100)] public string RefType { get; set; } = "";               // Loại chứng từ
    [MaxLength(50)] public string DealPointType { get; set; } = "";          // Loại giao dịch điểm
    [MaxLength(50)] public string DLCode { get; set; } = "";                 // Mã đại lý
    public double? PointInit { get; set; }                                   // Điểm tích ban đầu
    public double? PointUsed { get; set; }                                   // Điểm đã tiêu
    public double? PointExpiry { get; set; }                                 // Điểm hết hạn
    [MaxLength(30)] public string? PointExpiryDTime { get; set; }            // Ngày hết hạn sử dụng điểm
    [MaxLength(30)] public string CreateDTimeUTC { get; set; } = "";         // Thời điểm tạo (UTC)
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

// ============================================================================
// Wave 8 Entities (8 controllers: CustomerDynamicField, InvFTempPrint,
// MapDealerCPOrg, MapDealerDiscount, MapQueryDealerMember,
// MapUserInNotifyType, MstAgent, MstArea)
// ============================================================================

/// <summary>
/// Bảng Customer_DynamicField (6 cột DB) — Cấu hình trường động khách hàng theo OrgID.
/// Port 1:1 từ 12.Dev.Common/Models/CustomerCentrer/Customer_DynamicField.cs &amp; Master.1.cs:7400-8194.
/// </summary>
[Table("Customer_DynamicField")]
public class CustomerDynamicFieldEntity
{
    [Key, MaxLength(50)] public string OrgID { get; set; } = "";             // Mã tổ chức/đơn vị (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    public string? Detail { get; set; }                                      // JSON cấu hình danh sách ParamTypes
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_TempPrintType (7 cột DB) — Danh mục loại mẫu in.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_TempPrintType.cs &amp; MasterData.cs:45736-46050.
/// </summary>
[Table("Mst_TempPrintType")]
public class MstTempPrintTypeEntity
{
    [Key, MaxLength(50)] public string TempPrintType { get; set; } = "";     // Mã loại mẫu in (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string TempPrintName { get; set; } = "";         // Tên loại mẫu in
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng InvF_TempPrint (22 cột DB) — Mẫu in chứng từ / hóa đơn / thẻ hội viên.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/InvF_TempPrint.cs &amp; Const.Main.cs::TblInvF_TempPrint.
/// </summary>
[Table("InvF_TempPrint")]
public class InvFTempPrintEntity
{
    [Key, MaxLength(50)] public string IF_TempPrintNo { get; set; } = "";    // Số/mã mẫu in (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string TempPrintType { get; set; } = "";          // Loại mẫu in
    [MaxLength(200)] public string IF_TempPrintName { get; set; } = "";      // Tên mẫu in
    [MaxLength(400)] public string? LogoFilePath { get; set; }               // Đường dẫn logo
    [MaxLength(400)] public string? BackgroundFilePath { get; set; }         // Đường dẫn hình nền
    public string? TempPrintBody { get; set; }                               // Nội dung HTML/Razor mẫu in
    [MaxLength(250)] public string? NNTName { get; set; }                    // Tên đơn vị hiển thị
    [MaxLength(400)] public string? NNTAddress { get; set; }                 // Địa chỉ đơn vị
    [MaxLength(50)] public string? NNTPhone { get; set; }                    // Số điện thoại đơn vị
    [MaxLength(50)] public string? NNTFax { get; set; }                      // Số fax đơn vị
    [MaxLength(200)] public string? NNTEmail { get; set; }                   // Email đơn vị
    [MaxLength(200)] public string? NNTWebsite { get; set; }                 // Website đơn vị
    [MaxLength(200)] public string? NNTBankName { get; set; }                // Tên ngân hàng
    [MaxLength(100)] public string? NNTAccNo { get; set; }                   // Số tài khoản ngân hàng
    [MaxLength(30)] public string? CreateDTimeUTC { get; set; }              // Thời điểm tạo (UTC)
    [MaxLength(100)] public string? CreateBy { get; set; }                   // Người tạo
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Map_DealerDiscount (5 cột DB) — Ánh xạ Đại lý với mã chiết khấu / ưu đãi.
/// Port 1:1 từ 12.Dev.Common/Models/Map_DealerDiscount.cs &amp; DDL 20191212.z11.CreateTable.Map_DealerDiscount.sql.
/// </summary>
[Table("Map_DealerDiscount")]
public class MapDealerDiscountEntity
{
    [MaxLength(50)] public string DLCode { get; set; } = "";                 // Mã đại lý (PK1)
    [MaxLength(50)] public string DiscountCode { get; set; } = "";           // Mã chiết khấu (PK2)
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_NotifyType (5 cột DB) — Danh mục loại thông báo hệ thống.
/// Port 1:1 từ 12.Dev.Common/Models/Mst_NotifyType.cs &amp; DDL 20200806.z11.CreateTable.MapNotify.sql.
/// </summary>
[Table("Mst_NotifyType")]
public class MstNotifyTypeEntity
{
    [Key, MaxLength(50)] public string NotifyType { get; set; } = "";        // Mã loại thông báo (PK)
    [MaxLength(400)] public string? NotifyDesc { get; set; }                 // Mô tả loại thông báo
    [MaxLength(10)] public string DefaultActive { get; set; } = "1";         // Trạng thái mặc định ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_ManageNotify (4 cột DB) — Danh sách người dùng quản lý nhận thông báo.
/// Port 1:1 từ 12.Dev.Common/Models/Mst_ManageNotify.cs &amp; DDL 20200806.z11.CreateTable.MapNotify.sql.
/// </summary>
[Table("Mst_ManageNotify")]
public class MstManageNotifyEntity
{
    [Key, MaxLength(50)] public string UserCode { get; set; } = "";          // Mã tài khoản người dùng (PK)
    [MaxLength(400)] public string? UserName { get; set; }                   // Tên người dùng
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Map_UserInNotifyType (5 cột DB) — Ma trận phân quyền nhận thông báo theo người dùng &amp; loại thông báo.
/// Port 1:1 từ 12.Dev.Common/Models/Map_UserInNotifyType.cs &amp; DDL 20200806.z11.CreateTable.MapNotify.sql.
/// </summary>
[Table("Map_UserInNotifyType")]
public class MapUserInNotifyTypeEntity
{
    [MaxLength(50)] public string UserCode { get; set; } = "";               // Mã người dùng (PK1)
    [MaxLength(50)] public string NotifyType { get; set; } = "";             // Mã loại thông báo (PK2)
    [MaxLength(10)] public string FlagNotify { get; set; } = "1";            // Cờ bật nhận thông báo ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Province (6 cột DB) — Danh mục Tỉnh/Thành phố.
/// Port 1:1 từ 12.Dev.Common/Models/Mst_Province.cs.
/// </summary>
[Table("Mst_Province")]
public class MstProvinceEntity
{
    [Key, MaxLength(50)] public string ProvinceCode { get; set; } = "";      // Mã tỉnh/thành phố (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string ProvinceName { get; set; } = "";          // Tên tỉnh/thành phố
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_District (7 cột DB) — Danh mục Quận/Huyện theo Tỉnh/Thành phố.
/// Port 1:1 từ 12.Dev.Common/Models/Mst_District.cs.
/// </summary>
[Table("Mst_District")]
public class MstDistrictEntity
{
    [MaxLength(50)] public string ProvinceCode { get; set; } = "";           // Mã tỉnh/thành phố (PK1)
    [MaxLength(50)] public string DistrictCode { get; set; } = "";           // Mã quận/huyện (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string DistrictName { get; set; } = "";          // Tên quận/huyện
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Agent (9 cột DB) — Danh mục Đại lý/Chi nhánh địa bàn theo Tỉnh/Quận.
/// Port 1:1 từ 12.Dev.Common/Models/Mst_Agent.cs &amp; DDL 20191203.z11.CreateTable.Mst_Agent.sql.
/// </summary>
[Table("Mst_Agent")]
public class MstAgentEntity
{
    [Key, MaxLength(50)] public string AgentCode { get; set; } = "";         // Mã agent/đại lý (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string ProvinceCode { get; set; } = "";           // Mã tỉnh/thành phố
    [MaxLength(50)] public string DistrictCode { get; set; } = "";           // Mã quận/huyện
    [MaxLength(200)] public string AgentName { get; set; } = "";             // Tên agent/đại lý
    [MaxLength(400)] public string? AgentAddress { get; set; }               // Địa chỉ agent/đại lý
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Area (12 cột DB) — Danh mục Khu vực/Vùng phân cấp theo OrgID.
/// Port 1:1 từ 12.Dev.Common/Models/CustomerCentrer/Mst_Area.cs &amp; Const.Main.cs::TblMst_Area.
/// </summary>
[Table("Mst_Area")]
public class MstAreaEntity
{
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức/đơn vị (PK1)
    [MaxLength(50)] public string AreaCode { get; set; } = "";               // Mã khu vực (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string? AreaCodeParent { get; set; }              // Mã khu vực cấp cha
    [MaxLength(200)] public string? AreaBUCode { get; set; }                 // Mã đường dẫn cây khu vực
    [MaxLength(250)] public string? AreaBUPattern { get; set; }              // Mẫu tìm kiếm cây khu vực
    public int AreaLevel { get; set; } = 1;                                  // Cấp độ khu vực trên cây
    [MaxLength(200)] public string AreaName { get; set; } = "";              // Tên khu vực
    [MaxLength(400)] public string? AreaDesc { get; set; }                   // Mô tả khu vực
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

// ============================================================================
// Wave 9 Entities (Mst_CarBrand, Mst_CarModel, Mst_CertificateGroup,
// Mst_ColumnConfig, Mst_Country; plus existing Mst_BirthPolicy*,
// Mst_CustomerInArea, Mst_CustomerInCustomerGroup)
// ============================================================================

/// <summary>
/// Bảng Mst_CarBrand (7 cột DB) — Danh mục Nhãn hiệu xe (BrandCode PK).
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_CarBrand.cs &amp; Master.Loyalty.cs:28-1430.
/// </summary>
[Table("Mst_CarBrand")]
public class MstCarBrandEntity
{
    [Key, MaxLength(50)] public string BrandCode { get; set; } = "";         // Mã nhãn hiệu xe (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string BrandName { get; set; } = "";             // Tên nhãn hiệu xe
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_CarModel (8 cột DB) — Danh mục Dòng xe / Model xe theo BrandCode.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_CarModel.cs &amp; Master.Loyalty.cs:1434-2860.
/// </summary>
[Table("Mst_CarModel")]
public class MstCarModelEntity
{
    [Key, MaxLength(50)] public string ModelCode { get; set; } = "";         // Mã model xe (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string BrandCode { get; set; } = "";              // Mã nhãn hiệu xe (FK Mst_CarBrand)
    [MaxLength(200)] public string ModelName { get; set; } = "";             // Tên model xe
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_CertificateGroup (6 cột DB) — Danh mục Nhóm chứng chỉ / giấy tờ tùy thân.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_CertificateGroup.cs &amp; MasterData.cs:44420-44856.
/// </summary>
[Table("Mst_CertificateGroup")]
public class MstCertificateGroupEntity
{
    [Key, MaxLength(50)] public string CertificateGroupCode { get; set; } = ""; // Mã nhóm chứng chỉ (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";                 // Mã mạng lưới
    [MaxLength(200)] public string CertificateGroupName { get; set; } = "";   // Tên nhóm chứng chỉ
    [MaxLength(10)] public string FlagActive { get; set; } = "1";               // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }                  // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                       // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_ColumnConfig (11 cột DB) — Cấu hình định dạng cột hiển thị/xuất dữ liệu theo OrgID + TableName + ColumnName.
/// Port 1:1 từ 12.Dev.Common/Models/Mst_ColumnConfig.cs &amp; Master.1.cs:6158-6900.
/// </summary>
[Table("Mst_ColumnConfig")]
public class MstColumnConfigEntity
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long AutoId { get; set; }                                         // Khóa tự tăng (PK)
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức/đơn vị
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string? ColumnConfigGrpCode { get; set; }         // Mã nhóm cấu hình cột
    [MaxLength(100)] public string TableName { get; set; } = "";             // Tên bảng
    [MaxLength(100)] public string ColumnName { get; set; } = "";            // Tên cột
    [MaxLength(200)] public string? ColumnFormat { get; set; }               // Định dạng hiển thị cột
    [MaxLength(400)] public string? ColumnDesc { get; set; }                 // Mô tả cột
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Country (6 cột DB) — Danh mục Quốc gia.
/// Port 1:1 từ 12.Dev.Common/Models/Mst_Country.cs &amp; Master.cs:3240-4323.
/// </summary>
[Table("Mst_Country")]
public class MstCountryEntity
{
    [Key, MaxLength(50)] public string CountryCode { get; set; } = "";       // Mã quốc gia (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string CountryName { get; set; } = "";           // Tên quốc gia
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

// ============================================================================
// Wave 10 Entities (Mst_ParamPromotion, Mst_ParamPromotionType;
// cộng với các bảng đã có sẵn: Mst_RankPolicy, Mst_PromotionProgram*,
// Mst_PolicyMoneyToPointService*, Mst_PolicyExpenseType, Mst_ExpenseType,
// Mst_ParamSys, Mst_Province)
// ============================================================================

/// <summary>
/// Bảng Mst_ParamPromotion (10 cột DB) — Tham số số ngày áp dụng trước/sau theo chương trình &amp; loại ưu đãi.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_ParamPromotion.cs &amp; Master.Loyalty.cs:11695-12450.
/// </summary>
[Table("Mst_ParamPromotion")]
public class MstParamPromotionEntity
{
    [MaxLength(50)] public string PrProgramCode { get; set; } = "";         // Mã chương trình ưu đãi (PK1)
    [MaxLength(50)] public string ParamPrType { get; set; } = "";           // Loại tham số ưu đãi (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string? PrProgramName { get; set; }             // Tên chương trình ưu đãi
    public double QtyDateBefore { get; set; }                                // Số ngày áp dụng trước
    public double QtyDateAfter { get; set; }                                 // Số ngày áp dụng sau
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_ParamPromotionType (7 cột DB) — Danh mục Loại tham số ưu đãi.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_ParamPromotionType.cs.
/// </summary>
[Table("Mst_ParamPromotionType")]
public class MstParamPromotionTypeEntity
{
    [Key, MaxLength(50)] public string ParamPrType { get; set; } = "";       // Mã loại tham số ưu đãi (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string ParamPrTypeName { get; set; } = "";       // Tên loại tham số ưu đãi
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

// ============================================================================
// Wave 11 Entities (Mst_GovIDType, Mst_PurchaseType, Rpt_MasterData,
// Rpt_MasterDataSpec, Sys_Group, Sys_Object, Sys_Access;
// cộng 2 bảng đã có sẵn: Mst_District, Mst_TempPrintType)
// ============================================================================

/// <summary>
/// Bảng Mst_GovIDType (7 cột DB) — Danh mục Loại giấy tờ tùy thân / Mã cơ quan cấp.
/// Port 1:1 từ 12.Dev.Common/Models/Mst_GovIDType.cs &amp; Master.cs:32284-32600.
/// </summary>
[Table("Mst_GovIDType")]
public class MstGovIDTypeEntity
{
    [Key, MaxLength(50)] public string GovIDType { get; set; } = "";         // Mã loại giấy tờ (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string GovIDTypeName { get; set; } = "";         // Tên loại giấy tờ
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_PurchaseType (7 cột DB) — Danh mục Loại hình mua xe.
/// Port 1:1 từ 12.Dev.Common/Models/Loyalty/Mst_PurchaseType.cs &amp; DDL 20260731.CreTb.Mst_PurchaseType.sql.
/// </summary>
[Table("Mst_PurchaseType")]
public class MstPurchaseTypeEntity
{
    [Key, MaxLength(50)] public string PurchaseType { get; set; } = "";      // Mã loại hình mua xe (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string PurchaseTypeName { get; set; } = "";      // Tên loại hình mua xe
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Rpt_MasterData (48 cột DB) — Báo cáo tổng hợp số liệu Loyalty toàn hệ thống theo tháng.
/// Port 1:1 từ 12.Dev.Common/Models/Rpt_MasterData.cs &amp; DDL 20230731.z11.CreateTable.Rpt_MasterData.sql.
/// </summary>
[Table("Rpt_MasterData")]
public class RptMasterDataEntity
{
    [Key, MaxLength(30)] public string PeriodMonth { get; set; } = "";       // Tháng báo cáo yyyy-MM-01 (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    public double QtyRegistrationCardS { get; set; }                         // Tổng thẻ hội viên phát hành mới trong kỳ hạng S
    public double QtyRegistrationCardG { get; set; }                         // Tổng thẻ hội viên phát hành mới đặc cách hạng G
    public double QtyRegistrationCardP { get; set; }                         // Tổng thẻ hội viên phát hành mới đặc cách hạng P
    public double QtyCardUp { get; set; }                                    // Tổng lượt tăng hạng trong kỳ
    public double QtyCardDown { get; set; }                                  // Tổng lượt xuống hạng trong kỳ
    public double QtyCardKeep { get; set; }                                  // Tổng lượt duy trì hạng trong kỳ
    public double QtyMemberCancel { get; set; }                              // Tổng hội viên hủy trong kỳ
    public double QtyCardS { get; set; }                                     // Tổng thẻ hội viên lũy kế hạng S
    public double QtyCardG { get; set; }                                     // Tổng thẻ hội viên lũy kế hạng G
    public double QtyCardP { get; set; }                                     // Tổng thẻ hội viên lũy kế hạng P
    public double QtyCardExceptionG { get; set; }                            // Tổng số hội viên lũy kế đặc cách hạng G
    public double QtyCardExceptionP { get; set; }                            // Tổng số hội viên lũy kế đặc cách hạng P
    public double QtyServiceDMSPaymented { get; set; }                       // Tổng lượt dịch vụ khách hàng trả tiền trong kỳ (DMS)
    public double QtyServiceDMS { get; set; }                                // Tổng lượt dịch vụ trong kỳ (DMS)
    public double QtyCarUseServiceDMS { get; set; }                          // Tổng số xe làm dịch vụ trong kỳ (DMS)
    public double QtyConsumption { get; set; }                               // Tổng lượt dịch vụ tích điểm tiêu dùng trong kỳ
    public double QtyInCrease { get; set; }                                  // Tổng lượt dịch vụ tích điểm xét hạng trong kỳ
    public double QtyServiceTurn { get; set; }                               // Tổng lượt dịch vụ không thể tiêu điểm
    public double AmountPointInCrease { get; set; }                          // Tổng doanh thu dịch vụ xét hạng trong kỳ
    public double AmountPointUse { get; set; }                               // Tổng doanh thu dịch vụ tiêu dùng trong kỳ
    public double QtyPointUse { get; set; }                                  // Tổng lượt dịch vụ tiêu điểm trong kỳ
    public double QtyMemberPointUse { get; set; }                            // Tổng hội viên tiêu điểm dịch vụ trong kỳ
    public double QtyMemberUsePromotion { get; set; }                        // Tổng số hội viên sử dụng ưu đãi trong kỳ
    public double AmountConsumptionS { get; set; }                           // Tổng doanh thu tích điểm tiêu dùng trong kỳ hạng S
    public double AmountConsumptionG { get; set; }                           // Tổng doanh thu tích điểm tiêu dùng trong kỳ hạng G
    public double AmountConsumptionP { get; set; }                           // Tổng doanh thu tích điểm tiêu dùng trong kỳ hạng P
    public double AmountPointInCreaseS { get; set; }                         // Tổng doanh thu tích điểm xét hạng trong kỳ hạng S
    public double AmountPointInCreaseG { get; set; }                         // Tổng doanh thu tích điểm xét hạng trong kỳ hạng G
    public double AmountPointInCreaseP { get; set; }                         // Tổng doanh thu tích điểm xét hạng trong kỳ hạng P
    public double PointConsumption { get; set; }                             // Tổng điểm tiêu dùng tích dịch vụ trong kỳ
    public double PointSales { get; set; }                                   // Tổng điểm tiêu dùng tích xe mới trong kỳ
    public double PointIntroduction { get; set; }                            // Tổng điểm tiêu dùng tích giới thiệu mua xe trong kỳ
    public double PointBirthday { get; set; }                                // Tổng điểm tiêu dùng tích sinh nhật trong kỳ
    public double PointUse { get; set; }                                     // Tổng điểm tiêu dùng tiêu trong kỳ
    public double PointExpiry { get; set; }                                  // Tổng số điểm hết hạn trong kỳ
    public double PointExpiryAll { get; set; }                               // Tổng số điểm hết hạn lũy kế
    public double PointConsumptionAll { get; set; }                          // Tổng điểm tiêu dùng lũy kế
    public double QtyMemberNotBack6M { get; set; }                           // Tổng thẻ hội viên > 6 tháng chưa quay lại làm dịch vụ
    public double QtyMemberNotBack12M { get; set; }                          // Tổng thẻ hội viên > 12 tháng chưa quay lại làm dịch vụ
    public double QtyMemberBack6M { get; set; }                              // Tổng thẻ hội viên làm dịch vụ 6 tháng gần nhất
    public double QtyService { get; set; }                                   // Tổng lượt dịch vụ của HV 12 tháng gần nhất
    public double PointCancel { get; set; }                                  // Tổng số điểm hủy trong kỳ
    public double PointCancelAll { get; set; }                               // Tổng số điểm hủy lũy kế
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Rpt_MasterDataSpec (37 cột DB) — Báo cáo chi tiết số liệu Loyalty theo Đại lý (DLCPCode) &amp; tháng.
/// Port 1:1 từ 12.Dev.Common/Models/Rpt_MasterDataSpec.cs &amp; DDL 20230731.z11.CreateTable.Rpt_MasterDataSpec.sql.
/// </summary>
[Table("Rpt_MasterDataSpec")]
public class RptMasterDataSpecEntity
{
    [MaxLength(30)] public string PeriodMonth { get; set; } = "";            // Tháng báo cáo yyyy-MM-01 (PK1)
    [MaxLength(50)] public string DLCPCode { get; set; } = "";               // Mã đại lý (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    public double QtyRegistrationCardS { get; set; }                         // Tổng thẻ phát hành mới trong kỳ hạng S
    public double QtyRegistrationCardG { get; set; }                         // Tổng thẻ phát hành mới đặc cách hạng G
    public double QtyRegistrationCardP { get; set; }                         // Tổng thẻ phát hành mới đặc cách hạng P
    public double QtyServiceDMSPaymented { get; set; }                       // Tổng lượt dịch vụ trả tiền trong kỳ (DMS)
    public double QtyServiceDMS { get; set; }                                // Tổng lượt dịch vụ trong kỳ (DMS)
    public double QtyCarUseServiceDMS { get; set; }                          // Tổng số xe làm dịch vụ trong kỳ (DMS)
    public double QtyConsumption { get; set; }                               // Tổng lượt dịch vụ tích điểm tiêu dùng trong kỳ
    public double QtyInCrease { get; set; }                                  // Tổng lượt dịch vụ tích điểm xét hạng trong kỳ
    public double QtyServiceTurn { get; set; }                               // Tổng lượt dịch vụ không thể tiêu điểm
    public double AmountPointInCrease { get; set; }                          // Tổng doanh thu dịch vụ xét hạng trong kỳ
    public double AmountPointUse { get; set; }                               // Tổng doanh thu dịch vụ tiêu dùng trong kỳ
    public double QtyPointUse { get; set; }                                  // Tổng lượt dịch vụ tiêu điểm trong kỳ
    public double QtyMemberPointUse { get; set; }                            // Tổng hội viên tiêu điểm dịch vụ trong kỳ
    public double QtyMemberUsePromotion { get; set; }                        // Tổng số hội viên sử dụng ưu đãi trong kỳ
    public double AmountConsumptionS { get; set; }                           // Doanh thu tích điểm tiêu dùng hạng S
    public double AmountConsumptionG { get; set; }                           // Doanh thu tích điểm tiêu dùng hạng G
    public double AmountConsumptionP { get; set; }                           // Doanh thu tích điểm tiêu dùng hạng P
    public double AmountPointInCreaseS { get; set; }                         // Doanh thu tích điểm xét hạng S
    public double AmountPointInCreaseG { get; set; }                         // Doanh thu tích điểm xét hạng G
    public double AmountPointInCreaseP { get; set; }                         // Doanh thu tích điểm xét hạng P
    public double PointConsumption { get; set; }                             // Điểm tiêu dùng tích dịch vụ trong kỳ
    public double PointSales { get; set; }                                   // Điểm tiêu dùng tích xe mới trong kỳ
    public double PointIntroduction { get; set; }                            // Điểm tiêu dùng tích giới thiệu mua xe trong kỳ
    public double PointBirthday { get; set; }                                // Điểm tiêu dùng tích sinh nhật trong kỳ
    public double PointUse { get; set; }                                     // Điểm tiêu dùng tiêu trong kỳ
    public double PointExpiry { get; set; }                                  // Điểm hết hạn trong kỳ
    public double PointExpiryAll { get; set; }                               // Điểm hết hạn lũy kế
    public double PointConsumptionAll { get; set; }                          // Điểm tiêu dùng lũy kế
    public double QtyService { get; set; }                                   // Tổng lượt dịch vụ của HV 12 tháng gần nhất
    public double PointCancel { get; set; }                                  // Tổng số điểm hủy trong kỳ
    public double PointCancelAll { get; set; }                               // Tổng số điểm hủy lũy kế
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Sys_Group (7 cột DB) — Danh mục Nhóm người dùng phân quyền hệ thống.
/// Port 1:1 từ 12.Dev.Common/Models/Sys_Group.cs &amp; System.cs:2171-3800 + zTemp.cs:1034.
/// </summary>
[Table("Sys_Group")]
public class SysGroupEntity
{
    [Key, MaxLength(50)] public string GroupCode { get; set; } = "";         // Mã nhóm quyền (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string? MST { get; set; }                         // Mã số thuế đơn vị quản lý nhóm
    [MaxLength(200)] public string GroupName { get; set; } = "";             // Tên nhóm quyền
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Sys_Object (9 cột DB) — Danh mục Đối tượng phân quyền (MENU / BUTTON / FUNC).
/// Port 1:1 từ 12.Dev.Common/Models/Sys_Object.cs, RptSv_Sys_Object.cs &amp; 20230731.z11.Insert.Sys_Object.sql.
/// </summary>
[Table("Sys_Object")]
public class SysObjectEntity
{
    [Key, MaxLength(100)] public string ObjectCode { get; set; } = "";       // Mã đối tượng phân quyền (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string ObjectName { get; set; } = "";            // Tên đối tượng
    [MaxLength(50)] public string ServiceCode { get; set; } = "";            // Mã dịch vụ/module
    [MaxLength(50)] public string ObjectType { get; set; } = "";             // Loại đối tượng (MENU / BUTTON / FUNC)
    [MaxLength(10)] public string FlagExecModal { get; set; } = "0";         // Cờ mở modal ('1'/'0')
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Sys_Access (5 cột DB) — Ma trận Phân quyền Nhóm người dùng &amp; Đối tượng chức năng.
/// Port 1:1 từ 12.Dev.Common/Models/Sys_Access.cs &amp; System.cs:514-1365.
/// </summary>
[Table("Sys_Access")]
public class SysAccessEntity
{
    [MaxLength(50)] public string GroupCode { get; set; } = "";              // Mã nhóm quyền (PK1)
    [MaxLength(100)] public string ObjectCode { get; set; } = "";            // Mã đối tượng (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

// ============================================================================
// Wave 12 Entities (Mst_Ward, Mst_Org, Mst_Department, Mst_Position,
// Mst_Gender, Mst_Grade, Mst_LeaveType; cộng Sys_UserInGroup mở rộng NetworkID)
// ============================================================================

/// <summary>
/// Bảng Mst_Ward (8 cột DB) — Danh mục Phường/Xã theo Tỉnh/Thành và Quận/Huyện.
/// Port 1:1 từ 12.Dev.Common/Models/CustomerCentrer/Mst_Ward.cs &amp; Master.1.cs:5689-6155.
/// </summary>
[Table("Mst_Ward")]
public class MstWardEntity
{
    [Key, MaxLength(50)] public string WardCode { get; set; } = "";          // Mã phường/xã (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string ProvinceCode { get; set; } = "";           // Mã tỉnh/thành phố
    [MaxLength(50)] public string DistrictCode { get; set; } = "";           // Mã quận/huyện
    [MaxLength(200)] public string WardName { get; set; } = "";              // Tên phường/xã
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Org (11 cột DB) — Danh mục Tổ chức / Đơn vị phân cấp theo cây OrgParent.
/// Port 1:1 từ 12.Dev.Common/Models/Mst_Org.cs &amp; MasterData.Org.cs:29-1055.
/// </summary>
[Table("Mst_Org")]
public class MstOrgEntity
{
    [Key, MaxLength(50)] public string OrgID { get; set; } = "";             // Mã tổ chức (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string? OrgParent { get; set; }                   // Mã tổ chức cấp cha
    [MaxLength(200)] public string? OrgBUCode { get; set; }                  // Mã đường dẫn cây tổ chức
    [MaxLength(250)] public string? OrgBUPattern { get; set; }               // Mẫu tìm kiếm cây tổ chức
    public int OrgLevel { get; set; } = 1;                                   // Cấp độ tổ chức trên cây
    [MaxLength(50)] public string? MST { get; set; }                         // Mã số thuế liên kết Mst_NNT
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Department (13 cột DB) — Danh mục Phòng ban phân cấp theo OrgID &amp; DepartmentCodeParent.
/// Port 1:1 từ 12.Dev.Common/Models/Mst_Department.cs &amp; Master.cs:29275-30970.
/// </summary>
[Table("Mst_Department")]
public class MstDepartmentEntity
{
    [Key, MaxLength(50)] public string DepartmentCode { get; set; } = "";    // Mã phòng ban (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(50)] public string? DepartmentCodeParent { get; set; }        // Mã phòng ban cấp trên
    [MaxLength(200)] public string? DepartmentBUCode { get; set; }           // Mã đường dẫn cây phòng ban
    [MaxLength(250)] public string? DepartmentBUPattern { get; set; }        // Mẫu tìm kiếm cây phòng ban
    public int DepartmentLevel { get; set; } = 1;                            // Cấp phòng ban
    [MaxLength(50)] public string? MST { get; set; }                         // Mã số thuế
    [MaxLength(200)] public string DepartmentName { get; set; } = "";        // Tên phòng ban
    [MaxLength(400)] public string? DepartmentDesc { get; set; }             // Mô tả phòng ban
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Position (9 cột DB) — Danh mục Chức danh theo Tổ chức (OrgID, PositionCode).
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_Position.cs &amp; MasterData.cs:22912-24450.
/// </summary>
[Table("Mst_Position")]
public class MstPositionEntity
{
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức (PK1)
    [MaxLength(50)] public string PositionCode { get; set; } = "";           // Mã chức danh (PK2)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string PositionName { get; set; } = "";          // Tên chức danh
    [MaxLength(400)] public string? PositionDesc { get; set; }               // Mô tả chức danh
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Gender (7 cột DB) — Danh mục Giới tính.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_Gender.cs &amp; MasterData.cs:29670-30110.
/// </summary>
[Table("Mst_Gender")]
public class MstGenderEntity
{
    [Key, MaxLength(50)] public string GenderCode { get; set; } = "";        // Mã giới tính (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(50)] public string OrgID { get; set; } = "";                  // Mã tổ chức
    [MaxLength(100)] public string Gender { get; set; } = "";                // Tên giới tính
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Grade (7 cột DB) — Danh mục Trình độ chuyên môn / Ngạch bậc.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_Grade.cs &amp; MasterData.cs:35191-36380.
/// </summary>
[Table("Mst_Grade")]
public class MstGradeEntity
{
    [Key, MaxLength(50)] public string GradeCode { get; set; } = "";         // Mã trình độ / ngạch bậc (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string GradeName { get; set; } = "";             // Tên trình độ / ngạch bậc
    [MaxLength(400)] public string? GradeDesc { get; set; }                  // Mô tả
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_LeaveType (9 cột DB) — Danh mục Loại nghỉ phép.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_LeaveType.cs &amp; MasterData.cs:31525-32785.
/// </summary>
[Table("Mst_LeaveType")]
public class MstLeaveTypeEntity
{
    [Key, MaxLength(50)] public string LeaveTypeCode { get; set; } = "";     // Mã loại nghỉ phép (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string LeaveType { get; set; } = "";             // Tên loại nghỉ phép
    [MaxLength(400)] public string? LeaveTypeDesc { get; set; }              // Mô tả loại nghỉ phép
    [MaxLength(10)] public string FlagUnPaid { get; set; } = "0";            // Cờ nghỉ không lương ('1'/'0')
    [MaxLength(10)] public string FlagInsurance { get; set; } = "0";         // Cờ bảo hiểm chi trả ('1'/'0')
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Discipline (7 cột DB) — Danh mục Hình thức kỷ luật.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_Discipline.cs &amp; MasterData.cs:34241-35170.
/// </summary>
[Table("Mst_Discipline")]
public class MstDisciplineEntity
{
    [Key, MaxLength(50)] public string DisciplineCode { get; set; } = "";    // Mã hình thức kỷ luật (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string DisciplineName { get; set; } = "";        // Tên hình thức kỷ luật
    [MaxLength(400)] public string? DisciplineDesc { get; set; }             // Mô tả hình thức kỷ luật
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_EthnicCategory (7 cột DB) — Danh mục Dân tộc.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_EthnicCategory.cs &amp; MasterData.cs:41808-41910.
/// </summary>
[Table("Mst_EthnicCategory")]
public class MstEthnicCategoryEntity
{
    [Key, MaxLength(50)] public string EthnicCode { get; set; } = "";        // Mã dân tộc (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string EthnicName { get; set; } = "";            // Tên dân tộc
    [MaxLength(400)] public string? EthnicDesc { get; set; }                 // Mô tả dân tộc
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_FamilyStatus (7 cột DB) — Danh mục Thành phần gia đình.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_FamilyStatus.cs &amp; MasterData.cs:42702-42800.
/// </summary>
[Table("Mst_FamilyStatus")]
public class MstFamilyStatusEntity
{
    [Key, MaxLength(50)] public string FamilyStatusCode { get; set; } = "";  // Mã thành phần gia đình (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string FamilyStatusName { get; set; } = "";      // Tên thành phần gia đình
    [MaxLength(400)] public string? FamilyStatusDesc { get; set; }           // Mô tả thành phần gia đình
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_LeaveDay (10 cột DB) — Danh mục Cấu hình ngày nghỉ phép năm.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_LeaveDay.cs &amp; MasterData.cs:30323-31520.
/// </summary>
[Table("Mst_LeaveDay")]
public class MstLeaveDayEntity
{
    [Key, MaxLength(50)] public string LeaveDayCodeSys { get; set; } = "";   // Mã số ngày nghỉ phép hệ thống (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    public double NormalLeaveDay { get; set; } = 12;                         // Số ngày phép thông thường
    public double MinDevotedYear { get; set; } = 0;                          // Số năm cống hiến tối thiểu
    public double LeaveDaySpecial { get; set; } = 0;                         // Số ngày phép đặc biệt
    public double LeaveDayJob { get; set; } = 0;                             // Số ngày phép theo nghề nghiệp
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_MajorGroup (7 cột DB) — Danh mục Nhóm chuyên môn / Nhóm ngành.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_MajorGroup.cs &amp; MasterData.cs:39174-40100.
/// </summary>
[Table("Mst_MajorGroup")]
public class MstMajorGroupEntity
{
    [Key, MaxLength(50)] public string MajorGroupCode { get; set; } = "";    // Mã nhóm chuyên môn (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string MajorGroupName { get; set; } = "";        // Tên nhóm chuyên môn
    [MaxLength(400)] public string? MajorGroupDesc { get; set; }             // Mô tả nhóm chuyên môn
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Major (8 cột DB) — Danh mục Chuyên ngành đào tạo (liên kết Mst_MajorGroup).
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_Major.cs &amp; MasterData.cs:40346-41440.
/// </summary>
[Table("Mst_Major")]
public class MstMajorEntity
{
    [Key, MaxLength(50)] public string MajorCode { get; set; } = "";         // Mã chuyên ngành (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string MajorName { get; set; } = "";             // Tên chuyên ngành
    [MaxLength(400)] public string? MajorDesc { get; set; }                  // Mô tả chuyên ngành
    [MaxLength(50)] public string MajorGroupCode { get; set; } = "";         // Mã nhóm chuyên môn (FK -> Mst_MajorGroup)
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_PersonalBackground (7 cột DB) — Danh mục Thành phần bản thân.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_PersonalBackground.cs &amp; MasterData.cs:45212-45320.
/// </summary>
[Table("Mst_PersonalBackground")]
public class MstPersonalBackgroundEntity
{
    [Key, MaxLength(50)] public string PersonalBGCode { get; set; } = "";    // Mã thành phần bản thân (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string PersonalBGName { get; set; } = "";        // Tên thành phần bản thân
    [MaxLength(400)] public string? PersonalBGDesc { get; set; }             // Mô tả thành phần bản thân
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_Qualification (7 cột DB) — Danh mục Trình độ học vấn.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_Qualification.cs &amp; MasterData.cs:36846-37780.
/// </summary>
[Table("Mst_Qualification")]
public class MstQualificationEntity
{
    [Key, MaxLength(50)] public string QualificationCode { get; set; } = ""; // Mã trình độ học vấn (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";              // Mã mạng lưới
    [MaxLength(200)] public string QualificationName { get; set; } = "";     // Tên trình độ học vấn
    [MaxLength(10)] public string FlagActive { get; set; } = "1";            // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                     // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }               // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                    // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_QualificationForm (6 cột DB) — Danh mục Hình thức đào tạo.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_QualificationForm.cs &amp; MasterData.cs:44031-44409.
/// </summary>
[Table("Mst_QualificationForm")]
public class MstQualificationFormEntity
{
    [Key, MaxLength(50)] public string QualificationFormCode { get; set; } = ""; // Mã hình thức đào tạo (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";                  // Mã mạng lưới
    [MaxLength(200)] public string QualificationFormName { get; set; } = "";     // Tên hình thức đào tạo
    [MaxLength(10)] public string FlagActive { get; set; } = "1";                // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }                   // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                        // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_ReligionCategory (7 cột DB) — Danh mục Tôn giáo.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_ReligionCategory.cs &amp; MasterData.cs:41968-42340.
/// </summary>
[Table("Mst_ReligionCategory")]
public class MstReligionCategoryEntity
{
    [Key, MaxLength(50)] public string ReligionCode { get; set; } = "";          // Mã tôn giáo (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";                  // Mã mạng lưới
    [MaxLength(200)] public string ReligionName { get; set; } = "";              // Tên tôn giáo
    [MaxLength(400)] public string? ReligionDesc { get; set; }                   // Mô tả tôn giáo
    [MaxLength(10)] public string FlagActive { get; set; } = "1";                // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }                   // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                        // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_ResignReason (9 cột DB) — Danh mục Lý do nghỉ việc (khóa kép OrgID + ReasonID).
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_ResignReason.cs &amp; MasterData.cs:24464-25967.
/// </summary>
[Table("Mst_ResignReason")]
public class MstResignReasonEntity
{
    [MaxLength(50)] public string ReasonID { get; set; } = "";                   // Mã lý do nghỉ việc (PK2)
    [MaxLength(50)] public string OrgID { get; set; } = "";                      // Mã tổ chức (PK1)
    [MaxLength(50)] public string NetworkID { get; set; } = "";                  // Mã mạng lưới
    [MaxLength(200)] public string ResignReason { get; set; } = "";              // Lý do nghỉ việc
    [MaxLength(400)] public string? ReasonDesc { get; set; }                     // Mô tả lý do nghỉ việc
    [MaxLength(10)] public string FlagActive { get; set; } = "1";                // Cờ hoạt động ('1'/'0')
    [MaxLength(400)] public string? Remark { get; set; }                         // Ghi chú
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }                   // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                        // Log người cập nhật cuối
}

/// <summary>
/// Bảng Mst_SkillGroup (6 cột DB) — Danh mục Nhóm kỹ năng.
/// Port 1:1 từ 12.Dev.Common/Models/HRM/Mst_SkillGroup.cs &amp; MasterData.cs:43584-43960.
/// </summary>
[Table("Mst_SkillGroup")]
public class MstSkillGroupEntity
{
    [Key, MaxLength(50)] public string SkillGroupCode { get; set; } = "";        // Mã nhóm kỹ năng (PK)
    [MaxLength(50)] public string NetworkID { get; set; } = "";                  // Mã mạng lưới
    [MaxLength(200)] public string SkillGroupName { get; set; } = "";            // Tên nhóm kỹ năng
    [MaxLength(10)] public string FlagActive { get; set; } = "1";                // Cờ hoạt động ('1'/'0')
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }                   // Log thời điểm cập nhật cuối
    [MaxLength(100)] public string? LogLUBy { get; set; }                        // Log người cập nhật cuối
}

/// <summary>
/// Bảng Crd_AdjustmentRequest — Hàng đợi phê duyệt Maker-Checker (Hủy RO / Điều chỉnh Sổ cái).
/// </summary>
[Table("Crd_AdjustmentRequest")]
public class CrdAdjustmentRequestEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long AdjId { get; set; }
    [MaxLength(50)] public string AdjCode { get; set; } = "";
    [MaxLength(30)] public string AdjType { get; set; } = "RO_VOID"; // RO_VOID | POINT_ADJUST
    [MaxLength(100)] public string RefNo { get; set; } = "";
    [MaxLength(50)] public string MemberNo { get; set; } = "";
    [MaxLength(50)] public string CardNo { get; set; } = "";
    [MaxLength(50)] public string DLCPCode { get; set; } = "";
    public double PointsDelta { get; set; }
    public double AmountDelta { get; set; }
    [MaxLength(50)] public string ReasonCode { get; set; } = "ERR_BILLING";
    [MaxLength(400)] public string? Remark { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "PENDING"; // PENDING | APPROVED | REJECTED
    [MaxLength(100)] public string MakerUserCode { get; set; } = "";
    [MaxLength(30)] public string MakerDTimeUTC { get; set; } = "";
    [MaxLength(100)] public string? CheckerUserCode { get; set; }
    [MaxLength(30)] public string? CheckerDTimeUTC { get; set; }
    [MaxLength(400)] public string? CheckerRemark { get; set; }
}

/// <summary>
/// Bảng Mst_GovTaxID (16 cột DB) — Danh mục Cơ quan Thuế quản lý theo địa bàn.
/// Port 1:1 từ 12.Dev.Common/idn.Loyalty.Common/Models/Mst_GovTaxID.cs &amp; MstGovTaxIDController.cs.
/// </summary>
[Table("Mst_GovTaxID")]
public class MstGovTaxIDEntity
{
    [Key, MaxLength(50)] public string GovTaxID { get; set; } = "";
    [MaxLength(50)] public string NetworkID { get; set; } = "";
    [MaxLength(50)] public string? GovTaxIDParent { get; set; }
    [MaxLength(200)] public string? GovTaxIDBUCode { get; set; }
    [MaxLength(200)] public string? GovTaxIDBUPattern { get; set; }
    [MaxLength(50)] public string? ProvinceCode { get; set; }
    [MaxLength(50)] public string? DistrictCode { get; set; }
    public int GovTaxIDLevel { get; set; } = 1;
    [MaxLength(200)] public string GovTaxName { get; set; } = "";
    [MaxLength(50)] public string? Level { get; set; }
    [MaxLength(400)] public string? Address { get; set; }
    [MaxLength(200)] public string? ContactEmail { get; set; }
    [MaxLength(50)] public string? ContactPhone { get; set; }
    [MaxLength(10)] public string FlagActive { get; set; } = "1";
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }
    [MaxLength(100)] public string? LogLUBy { get; set; }
}

/// <summary>
/// Bảng Mst_InventoryBlock (11 cột DB) — Danh mục Ô/Khối kho vật tư &amp; quà tặng Loyalty.
/// Port 1:1 từ 12.Dev.Common/idn.Loyalty.Common/Models/Mst_InventoryBlock.cs &amp; MstInventoryBlockController.cs.
/// </summary>
[Table("Mst_InventoryBlock")]
public class MstInventoryBlockEntity
{
    [Key, MaxLength(50)] public string InvBlockCode { get; set; } = "";
    [MaxLength(50)] public string ShelfCode { get; set; } = "";
    [MaxLength(50)] public string NetworkID { get; set; } = "";
    [MaxLength(400)] public string? InvBlockDesc { get; set; }
    public double Length { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    [MaxLength(10)] public string FlagActive { get; set; } = "1";
    [MaxLength(400)] public string? Remark { get; set; }
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }
    [MaxLength(100)] public string? LogLUBy { get; set; }
}

/// <summary>
/// Bảng Mst_NNTType (5 cột DB) — Danh mục Loại hình Đơn vị / Tổ chức (NNT).
/// Port 1:1 từ 12.Dev.Common/idn.Loyalty.Common/Models/Mst_NNTType.cs &amp; MstNNTTypeController.cs.
/// </summary>
[Table("Mst_NNTType")]
public class MstNNTTypeEntity
{
    [Key, MaxLength(50)] public string NNTType { get; set; } = "";
    [MaxLength(200)] public string NNTTypeName { get; set; } = "";
    [MaxLength(10)] public string FlagActive { get; set; } = "1";
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }
    [MaxLength(100)] public string? LogLUBy { get; set; }
}

/// <summary>
/// Bảng Sys_Modules (10 cột DB) — Danh mục Phân hệ / Module bản quyền hệ thống.
/// Port 1:1 từ 12.Dev.Common/idn.Loyalty.Common/Models/Sys_Modules.cs &amp; SysModulesController.cs.
/// </summary>
[Table("Sys_Modules")]
public class SysModulesEntity
{
    [Key, MaxLength(50)] public string ModuleCode { get; set; } = "";
    [MaxLength(50)] public string NetworkID { get; set; } = "";
    [MaxLength(50)] public string SolutionCode { get; set; } = "LOYALTY";
    [MaxLength(200)] public string ModuleName { get; set; } = "";
    [MaxLength(400)] public string? Description { get; set; }
    public int QtyInvoice { get; set; }
    public double ValCapacity { get; set; }
    [MaxLength(10)] public string FlagActive { get; set; } = "1";
    [MaxLength(30)] public string? LogLUDTimeUTC { get; set; }
    [MaxLength(100)] public string? LogLUBy { get; set; }
}
