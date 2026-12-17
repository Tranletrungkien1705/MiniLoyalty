using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

[ApiController]
[Route("api/v1/export")]
[Authorize]
public class ExportController(ILoyaltyExportService exportSvc) : ControllerBase
{
    private const string XlsxMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string PdfMime = "application/pdf";

    [HttpGet("loyalty.xlsx")]
    public async Task<IActionResult> LoyaltyXlsx(CancellationToken ct)
    {
        var bytes = await exportSvc.ExportLoyaltyXlsxAsync(ct);
        return File(bytes, XlsxMime, $"hoi-vien-loyalty-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    [HttpGet("loyalty.pdf")]
    public async Task<IActionResult> LoyaltyPdf(CancellationToken ct)
    {
        var bytes = await exportSvc.ExportLoyaltyPdfAsync(ct);
        return File(bytes, PdfMime, $"bao-cao-loyalty-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
    }

    [HttpGet("bao-cao-phan-bo-diem.xlsx")]
    public async Task<IActionResult> BaoCaoPhanBoDiemXlsx(
        [FromQuery] string? periodMonth = null,
        [FromQuery] string? dlcpCode = null,
        CancellationToken ct = default)
    {
        var bytes = await exportSvc.ExportBaoCaoPhanBoDiemXlsxAsync(periodMonth, dlcpCode, ct);
        return File(bytes, XlsxMime, "BaoCaoPhanBoDiem.xlsx");
    }

    [HttpGet("bao-cao-phan-bo-diem.pdf")]
    public async Task<IActionResult> BaoCaoPhanBoDiemPdf(
        [FromQuery] string? periodMonth = null,
        [FromQuery] string? dlcpCode = null,
        CancellationToken ct = default)
    {
        var bytes = await exportSvc.ExportBaoCaoPhanBoDiemPdfAsync(periodMonth, dlcpCode, ct);
        return File(bytes, PdfMime, "BaoCaoPhanBoDiem.pdf");
    }

    [HttpGet("members/{id}/card.pdf")]
    public async Task<IActionResult> MemberCardPdf(string id, CancellationToken ct)
    {
        var bytes = await exportSvc.ExportMemberCardPdfAsync(id, ct);
        if (bytes == null) return NotFound(new { error = $"Không tìm thấy hội viên '{id}'." });
        return File(bytes, PdfMime, $"sao-ke-hoi-vien-{id}.pdf");
    }

    [HttpPost("table.xlsx")]
    public IActionResult TableXlsx([FromBody] TableExportRequest req)
    {
        var bytes = exportSvc.ExportTableXlsx(req);
        return File(bytes, XlsxMime, EnsureExt(req.FileName, "du-lieu-loyalty", ".xlsx"));
    }

    [HttpPost("table.pdf")]
    public IActionResult TablePdf([FromBody] TableExportRequest req)
    {
        var bytes = exportSvc.ExportTablePdf(req);
        return File(bytes, PdfMime, EnsureExt(req.FileName, "bao-cao-loyalty", ".pdf"));
    }

    private static string EnsureExt(string? raw, string fallback, string ext)
    {
        var baseName = string.IsNullOrWhiteSpace(raw) ? fallback : Path.GetFileNameWithoutExtension(raw.Trim());
        return string.IsNullOrWhiteSpace(baseName) ? fallback + ext : baseName + ext;
    }
}
