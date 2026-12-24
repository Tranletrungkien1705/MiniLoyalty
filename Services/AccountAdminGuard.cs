using System.Text.RegularExpressions;
using VinaCore.Core.Security;

namespace MiniLoyalty.Services;

/// <summary>
/// Chỉ quản trị viên được đọc danh sách tài khoản và thành viên nhóm; vai khác chỉ tìm được mã và tên qua đường search (ô chọn người dùng).
/// Chỉ quản trị viên được ghi vào nhóm đường quản lý tài khoản, vai, nhóm quyền, tổ chức và đặt lại mật khẩu của người khác. Các lệnh tìm, xem, xuất nhóm quyền dùng POST vẫn mở.
/// Thêm API quản lý tài khoản mới thì thêm tên nhóm vào mẫu dưới đây.
/// </summary>
public static class AccountAdminGuard
{
    private static readonly Regex AdminOnly = new(
        @"^/(api/sys-(user|group|access|user-in-group|object)|Sys_?(User|Group|Access|UserInGroup|Object))/(?!(WA_\w+_Get|Get\w*|Search|Check\w*|Export\w*|active|by-code|by-mst|check-acc-center|current|export-template)$)|^/(api/os-inos/users|OSInos/WA_OS_Inos_User_Create|api/master-server/inos-(user-activate|org-create)|MasterServer/WA_MstSv_Inos_(User_Activate|Org_BuildAndCreate)|api/orgs/register)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex AdminOnlyRead = new(
        @"^/(api/sys-user|Sys_User)/(?!(search|current|GetForCurrentUser|export-template|ExportTemplate)$)|^/(api/sys-user-in-group|Sys_?UserInGroup)/|^/api/os-inos/users$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Đặt ngay sau bước nhận diện người dùng.</summary>
    public static IApplicationBuilder UseAccountAdminGuard(this IApplicationBuilder app) => app.Use(async (ctx, next) =>
    {
        var method = ctx.Request.Method;
        var write = !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method);
        var path = (ctx.Request.Path.Value ?? "").TrimEnd('/');
        if (ctx.User.Identity?.IsAuthenticated == true
            && (AdminOnlyRead.IsMatch(path) || (write && AdminOnly.IsMatch(path)))
            && !VinaScreenRbacEndpoints.IsAdminPrincipal(ctx.User))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(new { error = "Chỉ quản trị viên được xem và quản lý tài khoản, vai, nhóm quyền và đặt lại mật khẩu của người khác." });
            return;
        }
        await next();
    });
}
