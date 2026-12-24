using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Services;

/// <summary>
/// Thông tin tổng quan nền tảng Hyundai Membership Loyalty (port 1:1 HomeController/About).
/// </summary>
public sealed record SystemAboutDto(
    string ProductName,
    string Version,
    string SourceOrigin,
    string OperatorName,
    string Description,
    int TotalDealers,
    int TotalMembers,
    int TotalCards,
    int ActivePromotions,
    IReadOnlyList<string> CoreCapabilities);

/// <summary>
/// Thông tin đầu mối hỗ trợ &amp; mạng lưới đại lý (port 1:1 HomeController/Contact).
/// </summary>
public sealed record SystemContactDto(
    string Hotline,
    string SupportEmail,
    string IntegrationEmail,
    string Headquarters,
    string WorkingHours,
    IReadOnlyList<DealerHotlineDto> Dealers);

/// <summary>
/// Thông tin liên hệ từng đại lý 3S từ bảng Mst_NNT / Mst_DealerCP.
/// </summary>
public sealed record DealerHotlineDto(
    string DealerCode,
    string DealerName,
    string Phone,
    string Address,
    string Email,
    string Status);

/// <summary>
/// Thông tin cổng dịch vụ API &amp; hướng dẫn tích hợp DMS/HyundaiMe (port 1:1 HomeController/Index).
/// </summary>
public sealed record SystemPortalDto(
    string GatewayTitle,
    string EnvironmentName,
    string DatabaseProvider,
    int RegisteredEndpoints,
    IReadOnlyList<ApiDirectoryItemDto> Directory);

/// <summary>
/// Mô tả một nhóm API nghiệp vụ trong danh mục cổng tích hợp.
/// </summary>
public sealed record ApiDirectoryItemDto(
    string GroupName,
    string Method,
    string Endpoint,
    string Description);

/// <summary>
/// Kết quả tiếp nhận yêu cầu hỗ trợ từ màn hình Liên hệ.
/// </summary>
public sealed record ContactInquiryResultDto(
    string TicketCode,
    string ReceivedAtUtc,
    string Message);

/// <summary>
/// Yêu cầu gửi phản hồi / hỗ trợ kỹ thuật trên cổng Liên hệ.
/// </summary>
public sealed class ContactInquiryReq
{
    /// <summary>Họ tên người gửi.</summary>
    public string FullName { get; set; } = "";
    /// <summary>Email liên hệ phản hồi.</summary>
    public string Email { get; set; } = "";
    /// <summary>Mã đại lý (nếu có).</summary>
    public string? DealerCode { get; set; }
    /// <summary>Chủ đề yêu cầu hỗ trợ.</summary>
    public string Subject { get; set; } = "";
    /// <summary>Nội dung chi tiết.</summary>
    public string Content { get; set; } = "";
}

/// <summary>
/// Dịch vụ cung cấp thông tin giới thiệu, liên hệ đại lý và danh mục cổng WebAPI (SOLID DIP/SRP).
/// </summary>
public interface ISystemInfoService
{
    /// <summary>Lấy thông tin giới thiệu hệ thống và số liệu vận hành thực tế từ CSDL.</summary>
    Task<SystemAboutDto> GetAboutAsync(CancellationToken ct = default);

    /// <summary>Lấy thông tin tổng đài hỗ trợ và danh bạ đại lý 3S từ CSDL.</summary>
    Task<SystemContactDto> GetContactAsync(CancellationToken ct = default);

    /// <summary>Lấy thông tin cổng WebAPI tích hợp DMS/HyundaiMe.</summary>
    Task<SystemPortalDto> GetPortalAsync(CancellationToken ct = default);

    /// <summary>Ghi nhận phiếu yêu cầu hỗ trợ từ người dùng hệ thống.</summary>
    Task<ContactInquiryResultDto> SubmitInquiryAsync(ContactInquiryReq req, string? actor = null, CancellationToken ct = default);
}

/// <summary>
/// Cài đặt chuẩn <see cref="ISystemInfoService"/> truy vấn dữ liệu từ EF Core (an toàn cả Postgres và SQLite).
/// </summary>
public sealed class SystemInfoService(AppDbContext db) : ISystemInfoService
{
    /// <inheritdoc />
    public async Task<SystemAboutDto> GetAboutAsync(CancellationToken ct = default)
    {
        var totalDealers = await db.MstDealerCps.AsNoTracking().CountAsync(x => x.FlagActive == "1", ct);
        var totalMembers = await db.CrdMembers.AsNoTracking().CountAsync(ct);
        var totalCards = await db.CrdCards.AsNoTracking().CountAsync(ct);
        var activePromos = await db.MstPromotionPrograms.AsNoTracking().CountAsync(x => x.FlagActive == "1", ct);

        return new SystemAboutDto(
            ProductName: "VinaCore Membership Loyalty",
            Version: "10.2.0 Enterprise",
            SourceOrigin: "2022.7.Loyalty (1:1 Port)",
            OperatorName: "VinaCore Auto Việt Nam (VCV)",
            Description: "Nền tảng quản trị Khách hàng Thân thiết toàn mạng lưới đại lý 3S: Quản lý hồ sơ hội viên, phát hành & xét hạng thẻ I/N/S/G/P, tích/tiêu điểm tại xưởng dịch vụ RO đa dòng, chương trình ưu đãi & e-voucher xe mới, đối soát công nợ kỳ và tích hợp đồng bộ DMS / VinaCore App.",
            TotalDealers: totalDealers,
            TotalMembers: totalMembers,
            TotalCards: totalCards,
            ActivePromotions: activePromos,
            CoreCapabilities:
            [
                "Phê duyệt hội viên 2 cấp (Đại lý APPROVE1 → HTV APPROVE2 → Kích hoạt thẻ FINISH)",
                "Chính sách xếp hạng & gia hạn thẻ tự động theo kỳ (Nâng / Giữ / Hạ hạng & Đặc cách chéo đại lý)",
                "Quyết toán lệnh sửa chữa dịch vụ RO đa dòng (Crd_DealSerRO + Chiết khấu hạng + Voucher)",
                "Phát hành & đối soát Voucher mua xe mới, điểm thưởng sinh nhật tự động",
                "Trung tâm 12 báo cáo đối soát kỳ (Rpt_PeriodSummary) và nhật ký phân bổ FIFO"
            ]);
    }

    /// <inheritdoc />
    public async Task<SystemContactDto> GetContactAsync(CancellationToken ct = default)
    {
        var nnts = await db.MstNnts.AsNoTracking()
            .Where(x => x.DLCode != null && x.DLCode != "ALL")
            .OrderBy(x => x.DLCode)
            .Take(20)
            .ToListAsync(ct);

        var dealers = nnts.Select(x => new DealerHotlineDto(
            DealerCode: x.DLCode ?? x.MST,
            DealerName: x.NNTFullName ?? x.NNTShortName ?? x.MST,
            Phone: x.NNTPhone ?? x.ContactPhone ?? "1900 5612 12",
            Address: x.NNTAddress ?? "Việt Nam",
            Email: x.ContactEmail ?? "loyalty@vinacore.vn",
            Status: x.FlagActive == "1" ? "Hoạt động" : "Tạm ngưng"
        )).ToList();

        return new SystemContactDto(
            Hotline: "1900 5612 12 (Nhánh 2 — Loyalty & CSKH)",
            SupportEmail: "loyalty-support@vinacore.vn",
            IntegrationEmail: "api-dms@vinacore.vn",
            Headquarters: "Tầng 12, Tòa nhà Thành Công, 79 Dịch Vọng Hậu, Cầu Giấy, Hà Nội",
            WorkingHours: "Thứ 2 – Thứ 7 · 08:00 – 17:30 (GMT+7)",
            Dealers: dealers);
    }

    /// <inheritdoc />
    public async Task<SystemPortalDto> GetPortalAsync(CancellationToken ct = default)
    {
        var provider = db.Database.IsNpgsql() ? "Neon PostgreSQL" : "SQLite Local";
        var memberCount = await db.CrdMembers.AsNoTracking().CountAsync(ct);
        var txCount = await db.CrdCardTransactions.AsNoTracking().CountAsync(ct);

        IReadOnlyList<ApiDirectoryItemDto> directory =
        [
            new("Hội viên Loyalty", "POST", "/api/crd-member/search", $"Tra cứu & lọc 89 cột hồ sơ hội viên ({memberCount} hồ sơ)"),
            new("Phát hành & Xét hạng Thẻ", "POST", "/api/crd-card-rank/search-for-member", "Kiểm tra điều kiện nâng/giữ/hạ hạng thẻ theo chính sách RP2022"),
            new("Quyết toán RO đa dòng", "POST", "/api/crd-deal-ser-ro/add", "Tính điểm tích, chiết khấu hạng thẻ và khấu trừ Voucher tại xưởng"),
            new("Tích điểm DMS tự động", "POST", "/api/ext/auto-earn", "Đồng bộ giao dịch mua xe/sửa xe từ hệ thống DMS ngoài"),
            new("Sổ cái Điểm thẻ", "POST", "/api/crd-card-transaction/search", $"Truy vấn lịch sử biến động điểm & lượt dịch vụ ({txCount} giao dịch)"),
            new("Voucher & Ưu đãi", "GET", "/api/crd-member-voucher/list", "Quản lý phát hành và tiêu dùng Voucher hội viên"),
            new("Đối soát Kỳ", "GET", "/api/rpt-period-summary/search", "Báo cáo tổng hợp & bù trừ công nợ điểm giữa HTV và Đại lý"),
            new("Kiểm tra Sức khỏe", "GET", "/healthz", "Endpoint giám sát uptime hệ thống (trả về 200 OK)")
        ];

        return new SystemPortalDto(
            GatewayTitle: "Cổng WebAPI VinaCore Membership Loyalty",
            EnvironmentName: Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
            DatabaseProvider: provider,
            RegisteredEndpoints: 82,
            Directory: directory);
    }

    /// <inheritdoc />
    public async Task<ContactInquiryResultDto> SubmitInquiryAsync(ContactInquiryReq req, string? actor = null, CancellationToken ct = default)
    {
        var ticket = $"CSKH-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        db.ContactInquiries.Add(new ContactInquiry
        {
            TicketCode = ticket, FullName = req.FullName.Trim(), Email = req.Email.Trim(), DealerCode = req.DealerCode?.Trim(),
            Subject = req.Subject.Trim(), Content = req.Content?.Trim() ?? "", CreatedBy = actor, CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return new ContactInquiryResultDto(
            TicketCode: ticket,
            ReceivedAtUtc: DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
            Message: $"Đã tiếp nhận yêu cầu '{req.Subject.Trim()}' (Mã phiếu {ticket}). Bộ phận CSKH HTV sẽ phản hồi qua {req.Email.Trim()}.");
    }
}
