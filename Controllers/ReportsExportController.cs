using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

/// <summary>
/// Cổng xuất báo cáo chuẩn chính thức cho phân hệ Báo cáo &amp; Phân tích Loyalty.
/// </summary>
[ApiController]
[Route("api/v1/reports")]
[Authorize]
public sealed class ReportsExportController(ILoyaltyExportService exportSvc) : ControllerBase
{
    private const string XlsxMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("bao-cao-phan-bo-diem.xlsx")]
    public async Task<IActionResult> BaoCaoPhanBoDiemXlsx(
        [FromQuery] string? periodMonth = null,
        [FromQuery] string? dlcpCode = null,
        CancellationToken ct = default)
    {
        var bytes = await exportSvc.ExportOfficialBaoCaoPhanBoDiemXlsxAsync(periodMonth, dlcpCode, ct);
        return File(bytes, XlsxMime, "BaoCaoPhanBoDiem.xlsx");
    }
}
