using Microsoft.AspNetCore.Mvc;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

/// <summary>
/// Controller trang chủ, giới thiệu hệ thống, liên hệ &amp; cổng WebAPI (port 1:1 HomeController.cs).
/// </summary>
public class HomeController(ISystemInfoService sysInfo) : Controller
{
    /// <summary>
    /// Phục vụ trực tiếp ứng dụng React SPA Hyundai Membership Loyalty tại "/" (HTTP 200, không redirect /index.html).
    /// </summary>
    public IActionResult Index([FromServices] IWebHostEnvironment env)
        => PhysicalFile(Path.Combine(env.WebRootPath, "index.html"), "text/html; charset=utf-8");

    /// <summary>
    /// Cổng thông tin WebAPI &amp; tích hợp DMS/HyundaiMe (port 1:1 01.Realse/Views/Home/Index.cshtml).
    /// </summary>
    [HttpGet("/Home/ApiPortal")]
    public async Task<IActionResult> ApiPortal()
    {
        ViewData["Title"] = "Cổng WebAPI Loyalty";
        ViewBag.Portal = await sysInfo.GetPortalAsync();
        return View("~/Views/Home/Index.cshtml");
    }

    /// <summary>
    /// Trang giới thiệu nền tảng Hyundai Membership Loyalty (port 1:1 01.RealseAPI/Views/Home/About.cshtml).
    /// </summary>
    public async Task<IActionResult> About()
    {
        var model = await sysInfo.GetAboutAsync();
        ViewData["Title"] = "Giới thiệu hệ thống";
        ViewBag.Title = "Giới thiệu";
        ViewBag.Message = model.Description;
        return View(model);
    }

    /// <summary>
    /// Trang liên hệ hỗ trợ kỹ thuật &amp; tổng đài đại lý 3S (port 1:1 01.RealseAPI/Views/Home/Contact.cshtml).
    /// </summary>
    public async Task<IActionResult> Contact()
    {
        var model = await sysInfo.GetContactAsync();
        ViewData["Title"] = "Liên hệ & Hỗ trợ";
        ViewBag.Title = "Liên hệ";
        ViewBag.Message = "Kênh tiếp nhận hỗ trợ vận hành & tích hợp API Hyundai Membership Loyalty.";
        return View(model);
    }
}

/// <summary>
/// Controller giao diện Razor legacy tại đường dẫn /Legacy.
/// </summary>
public class LegacyController(ILoyaltyService svc) : Controller
{
    /// <summary>
    /// Hiển thị bảng điều khiển Razor cũ cho mục đích đối chiếu tương thích.
    /// </summary>
    public async Task<IActionResult> Index()
    {
        ViewBag.Dash = await svc.DashboardAsync();
        ViewBag.Top = (await svc.MembersAsync(null, null)).Take(6).ToList();
        return View("~/Views/Home/Index.cshtml");
    }
}
