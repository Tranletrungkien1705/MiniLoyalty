namespace MiniLoyalty.Data;

/// <summary>Ngữ cảnh tenant của request hiện tại. Middleware set OrgId (từ X-Api-Key), DbContext đọc để lọc.</summary>
public interface ITenantContext
{
    Guid OrgId { get; set; }
}

public sealed class TenantContext : ITenantContext
{
    /// <summary>Org mặc định (dữ liệu seed + UI không kèm ApiKey). Cố định để ổn định qua các lần khởi động.</summary>
    public static readonly Guid DefaultOrgId = new("11111111-1111-1111-1111-111111111111");
    /// <summary>Khóa mẫu các bản trước đã ghi vào DB và nằm trong mã nguồn: ngoài Development không bao giờ nhận.</summary>
    public const string DefaultApiKey = "demo-loyalty";
    public static bool AcceptsKey(string? key, bool isDevelopment) => !string.IsNullOrWhiteSpace(key) && (isDevelopment || key != DefaultApiKey);

    public Guid OrgId { get; set; } = DefaultOrgId;
}
