using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniLoyalty.Models;

/// <summary>
/// Nhật ký gộp hồ sơ trùng lặp hội viên / khách hàng (Crd_Member / Mst_Customer),
/// lưu vết đối soát điểm trước/sau gộp và số lượng chứng từ/voucher đã chuyển chủ.
/// </summary>
[Table("Crm_MergeAuditRecord")]
public class MergeAuditRecord
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [MaxLength(50)] public string OrgID { get; set; } = "3253935000";
    [MaxLength(30)] public string EntityType { get; set; } = "Member"; // Member | Customer
    [MaxLength(80)] public string WinnerId { get; set; } = "";
    [MaxLength(80)] public string LoserId { get; set; } = "";
    [MaxLength(200)] public string WinnerName { get; set; } = "";
    [MaxLength(200)] public string LoserName { get; set; } = "";
    [MaxLength(500)] public string MatchReasons { get; set; } = "";
    public string? FieldSelectionsJson { get; set; }
    public double WinnerPointsBefore { get; set; }
    public double LoserPointsBefore { get; set; }
    public double MergedPointsAfter { get; set; }
    public int RelinkedCardsCount { get; set; }
    public int RelinkedTransactionsCount { get; set; }
    public int RelinkedVouchersCount { get; set; }
    public int RelinkedOrdersCount { get; set; }
    [MaxLength(100)] public string MergedBy { get; set; } = "SYSTEM";
    [MaxLength(40)] public string MergedAtUtc { get; set; } = "";
}

/// <summary>
/// Lịch sử làm giàu dữ liệu khách hàng / hội viên từ MST, nhà mạng SĐT, tên miền email và biển số/VIN.
/// </summary>
[Table("Crm_CustomerEnrichmentLog")]
public class CustomerEnrichmentLog
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [MaxLength(50)] public string OrgID { get; set; } = "3253935000";
    [MaxLength(80)] public string CustomerId { get; set; } = "";
    [MaxLength(30)] public string EntityType { get; set; } = "Member";
    [MaxLength(50)] public string? TaxCode { get; set; }
    [MaxLength(50)] public string? PhoneNo { get; set; }
    [MaxLength(120)] public string? EmailDomain { get; set; }
    public string? EnrichedFieldsJson { get; set; }
    [MaxLength(400)] public string SourceSummary { get; set; } = "";
    [MaxLength(100)] public string EnrichedBy { get; set; } = "SYSTEM";
    [MaxLength(40)] public string EnrichedAtUtc { get; set; } = "";
}

/// <summary>
/// Biểu mẫu định tuyến tiền thẩm định (Pre-Qualification Tier Routing Form) theo hạng thẻ, điểm và dòng xe/dịch vụ.
/// </summary>
[Table("Crm_RoutingForm")]
public class RoutingForm
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [MaxLength(50)] public string OrgID { get; set; } = "3253935000";
    [MaxLength(50)] public string Code { get; set; } = "";
    [MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
    public long DefaultPolicyId { get; set; }
    public string RulesJson { get; set; } = "[]";
    public bool IsActive { get; set; } = true;
    [MaxLength(100)] public string CreatedBy { get; set; } = "SYSTEM";
    [MaxLength(40)] public string CreatedAtUtc { get; set; } = "";
    [MaxLength(40)] public string UpdatedAtUtc { get; set; } = "";
}

/// <summary>
/// Chính sách phân công CSKH / Cố vấn Loyalty theo Round-Robin có trọng số (Weighted Round-Robin).
/// </summary>
[Table("Crm_AssignmentPolicy")]
public class AssignmentPolicy
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [MaxLength(50)] public string OrgID { get; set; } = "3253935000";
    [MaxLength(50)] public string Code { get; set; } = "";
    [MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(40)] public string Strategy { get; set; } = "WEIGHTED_ROUND_ROBIN";
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    [MaxLength(40)] public string CreatedAtUtc { get; set; } = "";
    [MaxLength(40)] public string UpdatedAtUtc { get; set; } = "";
}

/// <summary>
/// Tư vấn viên / CSKH tham gia vòng xoay phân công có trọng số trong AssignmentPolicy.
/// </summary>
[Table("Crm_AssignmentAdvisor")]
public class AssignmentAdvisor
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [MaxLength(50)] public string OrgID { get; set; } = "3253935000";
    public long PolicyId { get; set; }
    [MaxLength(100)] public string UserCode { get; set; } = "";
    [MaxLength(150)] public string DisplayName { get; set; } = "";
    [MaxLength(100)] public string Department { get; set; } = "CSKH 3S";
    [MaxLength(50)] public string TierSpecialty { get; set; } = "P,G,S";
    [MaxLength(50)] public string DealerCode { get; set; } = "HTV";
    public int Weight { get; set; } = 1;
    public int CurrentCount { get; set; }
    public int CurrentWeight { get; set; }
    public int MaxActiveLoad { get; set; } = 25;
    public bool IsAvailable { get; set; } = true;
    [MaxLength(40)] public string? LastAssignedAtUtc { get; set; }
}

/// <summary>
/// Hàng đợi phân công & lịch hẹn tư vấn Loyalty / Dịch vụ 3S.
/// </summary>
[Table("Crm_AssignmentQueue")]
public class AssignmentQueueItem
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [MaxLength(50)] public string OrgID { get; set; } = "3253935000";
    [MaxLength(60)] public string TicketCode { get; set; } = "";
    public long PolicyId { get; set; }
    public long? FormId { get; set; }
    [MaxLength(50)] public string MemberNo { get; set; } = "";
    [MaxLength(200)] public string MemberName { get; set; } = "";
    [MaxLength(50)] public string? PhoneNo { get; set; }
    [MaxLength(20)] public string CardTypeUse { get; set; } = "I";
    [MaxLength(50)] public string QualificationTier { get; set; } = "STANDARD";
    [MaxLength(30)] public string Priority { get; set; } = "NORMAL";
    [MaxLength(100)] public string AdvisorUserCode { get; set; } = "";
    [MaxLength(150)] public string AdvisorName { get; set; } = "";
    [MaxLength(400)] public string? Reason { get; set; }
    [MaxLength(30)] public string Status { get; set; } = "ASSIGNED"; // ASSIGNED | IN_PROGRESS | COMPLETED | NOSHOW
    [MaxLength(40)] public string? ScheduledAtUtc { get; set; }
    [MaxLength(40)] public string CreatedAtUtc { get; set; } = "";
    [MaxLength(40)] public string UpdatedAtUtc { get; set; } = "";
}

/// <summary>
/// Hàng đợi & chuỗi tự động phục hồi No-Show / Voucher hết hạn / Hội viên ít tương tác (Re-engagement & No-Show Auto-Recovery).
/// </summary>
[Table("Crm_ReengagementSequence")]
public class ReengagementSequence
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [MaxLength(50)] public string OrgID { get; set; } = "3253935000";
    [MaxLength(60)] public string Code { get; set; } = "";
    [MaxLength(40)] public string Kind { get; set; } = "BOOKING_NOSHOW"; // BOOKING_NOSHOW | EXPIRED_VOUCHER | IDLE_MEMBER
    [MaxLength(50)] public string MemberNo { get; set; } = "";
    [MaxLength(200)] public string MemberName { get; set; } = "";
    [MaxLength(50)] public string? PhoneNo { get; set; }
    [MaxLength(20)] public string CardTypeUse { get; set; } = "I";
    [MaxLength(80)] public string? ReferenceCode { get; set; }
    [MaxLength(50)] public string? DealerCode { get; set; }
    [MaxLength(40)] public string? ScheduledAtUtc { get; set; }
    [MaxLength(40)] public string Status { get; set; } = "SCHEDULED"; // SCHEDULED | NOSHOW | RECOVERY_QUEUED | REENGAGED | RECOVERED | CLOSED
    public int RecoveryStep { get; set; }
    [MaxLength(50)] public string RecoveryChannel { get; set; } = "ZALO_OA"; // ZALO_OA | SMS | CALL_ADVISOR | BONUS_VOUCHER
    public double BonusPointsOffered { get; set; }
    [MaxLength(100)] public string? AssignedAdvisor { get; set; }
    [MaxLength(40)] public string? NextActionAtUtc { get; set; }
    [MaxLength(40)] public string? LastAttemptAtUtc { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
    [MaxLength(40)] public string CreatedAtUtc { get; set; } = "";
    [MaxLength(40)] public string UpdatedAtUtc { get; set; } = "";
}

public class ContactInquiry : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    [MaxLength(40)] public string TicketCode { get; set; } = "";
    [MaxLength(200)] public string FullName { get; set; } = "";
    [MaxLength(200)] public string Email { get; set; } = "";
    [MaxLength(50)] public string? DealerCode { get; set; }
    [MaxLength(300)] public string Subject { get; set; } = "";
    public string Content { get; set; } = "";
    [MaxLength(200)] public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Bộ lọc & phân khúc hội viên đã lưu (SavedView) đồng bộ cùng VinaCoreSavedViews.
/// </summary>
[Table("Crm_SavedView")]
public class SavedView
{
    [Key, MaxLength(64)]
    public string Id { get; set; } = "";

    [MaxLength(50)] public string OrgID { get; set; } = "3253935000";
    [MaxLength(128)] public string OwnerKey { get; set; } = "system";
    [MaxLength(64)] public string AppCode { get; set; } = "miniloyalty";
    [MaxLength(128)] public string ScreenKey { get; set; } = "crd-members";
    [MaxLength(128)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
    public string FiltersJson { get; set; } = "{}";
    public bool IsPinned { get; set; }
    public bool IsShared { get; set; } = true;
    [MaxLength(30)] public string SegmentKind { get; set; } = "PRESET";
    [MaxLength(40)] public string CreatedAtUtc { get; set; } = "";
    [MaxLength(40)] public string UpdatedAtUtc { get; set; } = "";
}
