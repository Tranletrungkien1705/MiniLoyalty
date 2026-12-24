using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using MiniLoyalty.Services;
using Xunit;

namespace MiniLoyalty.Tests;

public class LegacyReadOnlyGuardTests
{
    // Vai trống = chưa đăng nhập: để bước kiểm đăng nhập trả 401.
    [Theory]
    [InlineData("Viewer", "POST", "/Crd_Member/Save", false)]
    [InlineData("Viewer", "POST", "/crd_member/finish/", false)]
    [InlineData("Viewer", "POST", "/MstNNT/WA_Mst_NNT_Update", false)]
    [InlineData("Viewer", "POST", "/Crd_DealSerRO/Add", false)]
    [InlineData("Viewer", "DELETE", "/Crd_Member/Search", false)]
    [InlineData("Viewer", "POST", "/Crd_Member/Search", true)]
    [InlineData("Viewer", "POST", "/mst_area/get/", true)]
    [InlineData("Viewer", "POST", "/MasterServer/WA_MstSv_Sys_User_Login", true)]
    [InlineData("Sales", "POST", "/Crd_Member/Save", true)]
    [InlineData("Admin", "POST", "/Crd_Member/Save", true)]
    [InlineData("", "POST", "/Crd_Member/Save", true)]
    [InlineData("Viewer", "GET", "/", true)]
    [InlineData("Viewer", "POST", "/api/auth/logout", true)]
    [InlineData("Viewer", "POST", "/api/auth/refresh", true)]
    [InlineData("Viewer", "POST", "/api/v1/i18n/language", true)]
    public async Task VaiChiXem_BiChanLenhGhi_ODuongCu(string role, string method, string path, bool allowed)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Method = method;
        ctx.Request.Path = path;
        if (role != "") ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("role", role), new Claim("email", "a@b.vn")], "test", "name", "role"));

        var reached = false;
        var app = new ApplicationBuilder(new ServiceCollection().AddLogging().BuildServiceProvider());
        app.UseLegacyReadOnlyGuard();
        app.Run(_ => { reached = true; return Task.CompletedTask; });
        ctx.RequestServices = app.ApplicationServices;
        await app.Build()(ctx);

        Assert.Equal(allowed, reached);
        Assert.Equal(allowed ? 200 : 403, ctx.Response.StatusCode);
    }
}
