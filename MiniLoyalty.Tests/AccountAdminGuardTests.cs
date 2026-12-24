using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MiniLoyalty.Tests;

// Chạy đúng Program.cs của app. Tiêu đề X-Test-Role thay cho phiên đăng nhập thật.
public sealed class AccountAdminGuardTests : IDisposable
{
    private static readonly string[] AccountRoutes =
    [
        "POST /api/sys-user/create",
        "POST /api/sys-user/create-cp",
        "PUT /api/sys-user/update",
        "DELETE /api/sys-user/delete",
        "POST /api/sys-user/delete-multiple",
        "POST /api/sys-user/import",
        "POST /api/sys-group/create",
        "PUT /api/sys-group/update",
        "POST /api/sys-group/delete",
        "POST /api/sys-group/delete-multiple",
        "PUT /api/sys-user-in-group/save",
        "PUT /api/sys-access/save",
        "POST /api/os-inos/users",
        "POST /api/master-server/inos-user-activate",
        "POST /api/master-server/inos-org-create",
        "POST /api/orgs/register",
        "POST /Sys_User/Create",
        "POST /Sys_User/Update",
        "POST /Sys_User/Delete",
        "POST /Sys_Group/Create",
        "POST /Sys_UserInGroup/Save",
        "POST /Sys_Access/SaveFuncInMenu",
        "POST /SysGroup/WA_Sys_Group_Update",
        "POST /SysAccess/WA_Sys_Access_Save",
        "POST /SysUserInGroup/WA_Sys_UserInGroup_Save",
        "POST /OSInos/WA_OS_Inos_User_Create",
        "POST /MasterServer/WA_MstSv_Inos_User_Activate",
    ];

    private readonly string _db = Path.Combine(Path.GetTempPath(), $"miniloyalty_guard_{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _app;

    public AccountAdminGuardTests() => _app = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_db}");
        b.ConfigureServices(s => s.AddTransient<IStartupFilter, TestUser>());
    });

    private sealed class TestUser : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((ctx, go) =>
            {
                var role = ctx.Request.Headers["X-Test-Role"].ToString();
                if (role != "") ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new("sub", "u1"), new("name", "u1"), new("email", "u1@thu.vn"), new("role", role)], "Test", "name", "role"));
                return go();
            });
            next(app);
        };
    }

    private HttpClient Client(string role)
    {
        var client = _app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        return client;
    }

    // Mọi dòng của các bảng tài khoản, nhóm, quyền, tổ chức.
    private List<string> Rows()
    {
        using var conn = new SqliteConnection($"Data Source={_db}");
        conn.Open();
        List<string> Read(string sql)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            using var r = cmd.ExecuteReader();
            var rows = new List<string>();
            while (r.Read()) rows.Add(string.Join('|', Enumerable.Range(0, r.FieldCount).Select(i => r.IsDBNull(i) ? "" : r.GetValue(i).ToString())));
            return rows;
        }
        return Read("SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name")
            .Where(t => Regex.IsMatch(t, "Sys|User|Group|Org|Inos|Agent|Account"))
            .SelectMany(t => Read($"SELECT * FROM \"{t}\"").Select(row => $"{t}|{row}")).ToList();
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string route)
    {
        var parts = route.Split(' ');
        return await client.SendAsync(new HttpRequestMessage(new HttpMethod(parts[0]), parts[1]) { Content = JsonContent.Create(new { }) });
    }

    [Fact]
    public async Task VaiThuong_BiChanMoiNhomDuongTaiKhoan_CoSoDuLieuKhongDoi_QuanTriVanLamDuoc()
    {
        using var admin = Client("Admin");
        await admin.GetAsync("/healthz");
        var before = Rows();
        Assert.NotEmpty(before);
        foreach (var role in new[] { "Sales", "Dealer", "User" })
        {
            using var low = Client(role);
            foreach (var route in AccountRoutes)
            {
                var res = await SendAsync(low, route);
                Assert.True(res.StatusCode == HttpStatusCode.Forbidden && (await res.Content.ReadAsStringAsync()).Contains("error"), $"{role} {route}: {res.StatusCode}");
            }
            Assert.NotEqual(HttpStatusCode.Forbidden, (await SendAsync(low, "POST /api/sys-user/search")).StatusCode);
        }
        Assert.Equal(before, Rows());

        var created = await admin.PostAsJsonAsync("/api/sys-user/create", new { UserCode = "moi@thu.vn", UserName = "Người Mới", EMail = "moi@thu.vn", UserPassword = "Mk-thu-123", MST = "0100100001" });
        Assert.True(created.StatusCode == HttpStatusCode.OK, await created.Content.ReadAsStringAsync());
        Assert.NotEqual(before, Rows());
        foreach (var route in AccountRoutes)
            Assert.NotEqual(HttpStatusCode.Forbidden, (await SendAsync(admin, route)).StatusCode);
    }

    [Fact]
    public async Task DanhSachTaiKhoan_VaiThuongChiThayMaVaTen_QuanTriThayDu()
    {
        using var admin = Client("Admin");
        var created = await admin.PostAsJsonAsync("/api/sys-user/create", new { UserCode = "xem.thu", UserName = "Người Xem Thử", EMail = "", PhoneNo = "0909123987", UserPassword = "Mk-thu-123", MST = "0100100001" });
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        Assert.Contains("0909123987", await admin.GetStringAsync("/api/sys-user/search?KeyWord=0909123987"));
        string[] closed = ["/api/sys-user/active", "/Sys_User/GetAllActive", "/api/sys-user/by-mst?MST=0100100001", "/Sys_User/GetByMST", "/api/sys-user/by-code?UserCode=xem.thu", "/Sys_User/GetByUserCode",
            "/api/sys-user/export", "/Sys_User/Export", "/api/sys-user/check-acc-center?Email=a@thu.vn", "/api/sys-user-in-group/get", "/Sys_UserInGroup/Search", "/api/os-inos/users"];
        foreach (var role in new[] { "Sales", "Dealer", "User" })
        {
            using var low = Client(role);
            foreach (var url in closed)
                Assert.True((await low.GetAsync(url)).StatusCode == HttpStatusCode.Forbidden, $"{role} {url}");
            foreach (var url in new[] { "/api/sys-user/search?KeyWord=xem.thu", "/Sys_User/Search?KeyWord=xem.thu", "/api/sys-user/current?UserCode=xem.thu" })
            {
                using var doc = System.Text.Json.JsonDocument.Parse(await low.GetStringAsync(url));
                var data = doc.RootElement.GetProperty("data");
                var user = data.TryGetProperty("dataList", out var list) ? list[0] : data;
                Assert.Equal(["userCode", "userName"], user.EnumerateObject().Select(p => p.Name));
            }
            Assert.DoesNotContain("xem.thu", await low.GetStringAsync("/api/sys-user/search?KeyWord=0909123987"));
        }
        foreach (var url in closed)
            Assert.NotEqual(HttpStatusCode.Forbidden, (await admin.GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("Sales")]
    [InlineData("Dealer")]
    public async Task XinMaCuaTaiKhoanKhac_BiTuChoi(string role)
    {
        using var client = Client(role);
        using var admin = Client("Admin");
        (await admin.PostAsJsonAsync("/api/sys-user/create", new { UserCode = "nguoi.khac@thu.vn", UserName = "Người Khác", EMail = "nguoi.khac@thu.vn", UserPassword = "Mk-thu-123", MST = "0100100001" })).EnsureSuccessStatusCode();
        foreach (var path in new[] { "/api/master-server/access-token", "/MasterServer/WA_MstSv_Sys_User_GetAccessToken" })
            foreach (var password in new[] { null, "", "sai-mat-khau" })
            {
                var res = await client.PostAsJsonAsync(path, new { UserCode = "nguoi.khac@thu.vn", UserPassword = password });
                Assert.True(res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.BadRequest, $"{path}: {res.StatusCode}");
                Assert.DoesNotContain("AccessToken\":\"", await res.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
            }
    }

    [Fact]
    public async Task MaMSTS_KhongMoDuocApiNao_QuaAuthorizationCookieHayThamSo()
    {
        using var admin = Client("Admin");
        (await admin.PostAsJsonAsync("/api/sys-user/create", new { UserCode = "quantri.msts@thu.vn", UserName = "Quản Trị Thử", EMail = "quantri.msts@thu.vn", UserPassword = "Mk-thu-123", MST = "0100100001", FlagSysAdmin = "1" })).EnsureSuccessStatusCode();
        var issued = await admin.PostAsJsonAsync("/api/master-server/access-token", new { UserCode = "quantri.msts@thu.vn", UserPassword = "Mk-thu-123" });
        issued.EnsureSuccessStatusCode();
        var token = (await issued.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("accessToken").GetString()!;
        Assert.StartsWith("MSTS.", token);

        using var guest = _app.CreateClient(new() { HandleCookies = false });
        var q = Uri.EscapeDataString(token);
        var ways = new (string Name, string Query, string? Header, string Value)[]
        {
            ("Bearer", "", "Authorization", $"Bearer {token}"),
            ("Authorization trần", "", "Authorization", token),
            ("cookie", "", "Cookie", string.Join("; ", new[] { "vc_access_token", "vc_sso_session", "accessToken", "AccessToken" }.Select(c => $"{c}={q}"))),
            ("tham số accessToken", $"?accessToken={q}", null, ""),
            ("tham số access_token", $"?access_token={q}", null, ""),
        };
        foreach (var (name, query, header, value) in ways)
            foreach (var (method, path) in new[] { ("POST", "/api/sys-user/search"), ("POST", "/api/sys-user/create"), ("POST", "/Sys_User/Create") })
            {
                using var req = new HttpRequestMessage(new HttpMethod(method), path + query) { Content = JsonContent.Create(new { UserCode = "lot@thu.vn", accessToken = token }) };
                if (header != null) Assert.True(req.Headers.TryAddWithoutValidation(header, value));
                var res = await guest.SendAsync(req);
                Assert.True(res.StatusCode == HttpStatusCode.Unauthorized, $"{name} {path}: {(int)res.StatusCode}");
            }
        Assert.DoesNotContain(Rows(), r => r.Contains("lot@thu.vn"));
    }

    public void Dispose()
    {
        _app.Dispose();
        SqliteConnection.ClearAllPools();
        try { File.Delete(_db); }
        catch (IOException ex) { Console.Error.WriteLine($"Chưa xóa được DB thử: {ex.Message}"); }
    }
}
