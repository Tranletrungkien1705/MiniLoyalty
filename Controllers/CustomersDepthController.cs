using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

/// <summary>
/// CRM BIZ-DEPTH: Phát hiện trùng lặp hồ sơ hội viên/khách hàng, gộp song song đối soát điểm &amp; làm giàu dữ liệu (MST/SĐT/Domain/VIN).
/// </summary>
[ApiController]
[Route("api/v1/customers")]
[Produces("application/json")]
[Authorize]
public class CustomersDepthController(IDeduplicateService dedupSvc) : ControllerBase
{
    private string ResolveActor()
    {
        var u = User;
        return (u?.FindFirst("email")?.Value ?? u?.FindFirst("sub")?.Value ?? u?.Identity?.Name ?? "admin@htv.vn").Trim();
    }

    [HttpGet("duplicates")]
    public async Task<IActionResult> GetDuplicates([FromQuery] string? q, CancellationToken ct)
    {
        var res = await dedupSvc.FindDuplicatesAsync(q, ct);
        return Ok(res);
    }

    [HttpPost("merge")]
    public async Task<IActionResult> Merge([FromBody] MergeDuplicateRequest? req, CancellationToken ct)
    {
        if (req == null)
            return BadRequest(new { success = false, error = "Dữ liệu yêu cầu gộp không hợp lệ." });

        try
        {
            var res = await dedupSvc.MergeDuplicateAsync(req, ResolveActor(), ct);
            return Ok(res);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { success = false, error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, error = ex.Message });
        }
    }

    [HttpPost("{id}/enrich")]
    public async Task<IActionResult> Enrich(string id, [FromBody] EnrichCustomerRequest? req, CancellationToken ct)
    {
        try
        {
            var res = await dedupSvc.EnrichCustomerAsync(id, req, ResolveActor(), ct);
            return Ok(res);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { success = false, error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, error = ex.Message });
        }
    }
}
