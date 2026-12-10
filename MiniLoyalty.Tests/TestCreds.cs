namespace MiniLoyalty.Tests;

/// <summary>
/// Thông tin đăng nhập dùng cho test, đọc từ biến môi trường để không hardcode lặp lại.
/// Mặc định trùng dữ liệu seed của DB test (không dùng cho môi trường thật).
/// </summary>
internal static class TestCreds
{
    public static string AdminUser => Environment.GetEnvironmentVariable("TEST_ADMIN_USER") ?? "admin@htv.vn";
    public static string AdminPassword => Environment.GetEnvironmentVariable("TEST_ADMIN_PASSWORD") ?? "Admin@123";
}
