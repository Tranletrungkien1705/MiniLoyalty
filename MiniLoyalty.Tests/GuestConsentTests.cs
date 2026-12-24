using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Xunit;

namespace MiniLoyalty.Tests;

// Chạy đúng Program.cs của app: chỉ đường ghi đồng thuận lúc đăng ký mở cho khách.
public sealed class GuestConsentTests : IDisposable
{
    private const string Consent = "/api/v1/consent";
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"miniloyalty_consent_{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _app;

    public GuestConsentTests() => _app = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_db}");
    });

    [Fact]
    public async Task Khach_LuuDuocDongThuan_QuaLuotBi429_CacDuongKhacVan401()
    {
        using var guest = _app.CreateClient();
        guest.DefaultRequestHeaders.Add("CF-Connecting-IP", "203.0.113.7");
        Task<HttpResponseMessage> Accept(int i) => guest.PostAsJsonAsync($"{Consent}/accept",
            new { email = $"khach{i}@thu.vn", fullName = "Người Thử", systemCode = "MiniLoyalty", consentProfileAndLogin = true });

        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync($"{Consent}/policy")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Accept(0)).StatusCode);

        foreach (var path in new[] { "me", "export", "me?email=khach0@thu.vn", "export?email=khach0@thu.vn" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync($"{Consent}/{path}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await guest.PostAsJsonAsync($"{Consent}/revoke", new { email = "khach0@thu.vn" })).StatusCode);

        var last = HttpStatusCode.OK;
        for (var i = 1; i <= 25; i++) last = (await Accept(i)).StatusCode;
        Assert.Equal(HttpStatusCode.TooManyRequests, last);
    }

    public void Dispose()
    {
        _app.Dispose();
        SqliteConnection.ClearAllPools();
        try { File.Delete(_db); }
        catch (IOException ex) { Console.Error.WriteLine($"Chưa xóa được DB thử: {ex.Message}"); }
    }
}
