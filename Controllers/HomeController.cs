using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

/// <summary>
/// Controller cổng thông tin hệ thống, giới thiệu &amp; liên hệ hỗ trợ (Pure JSON API cho React SPA).
/// </summary>
[ApiController]
[Authorize]
public class HomeController(ISystemInfoService sysInfo) : ControllerBase
{
    /// <summary>
    /// Cổng thông tin WebAPI &amp; tích hợp DMS/HyundaiMe.
    /// </summary>
    [HttpGet("/Home/ApiPortal")]
    public async Task<IActionResult> ApiPortal(CancellationToken ct)
        => Ok(await sysInfo.GetPortalAsync(ct));

    /// <summary>
    /// Thông tin giới thiệu nền tảng Hyundai Membership Loyalty.
    /// </summary>
    [HttpGet("/Home/About")]
    public async Task<IActionResult> About(CancellationToken ct)
        => Ok(await sysInfo.GetAboutAsync(ct));

    /// <summary>
    /// Thông tin liên hệ hỗ trợ kỹ thuật &amp; tổng đài đại lý 3S.
    /// </summary>
    [HttpGet("/Home/Contact")]
    public async Task<IActionResult> Contact(CancellationToken ct)
        => Ok(await sysInfo.GetContactAsync(ct));
}
