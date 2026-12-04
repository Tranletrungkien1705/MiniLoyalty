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
