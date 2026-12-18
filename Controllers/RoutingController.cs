using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniLoyalty.Services;

namespace MiniLoyalty.Controllers;

/// <summary>
/// CRM BIZ-DEPTH: Định tuyến tiền thẩm định (RoutingForm), phân công Round-Robin có trọng số &amp; phục hồi No-Show / Voucher hết hạn.
/// </summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
[Authorize]
public class RoutingController(IRoutingAndReengagementService routingSvc) : ControllerBase
{
    private string ResolveActor()
    {
        var u = User;
        return (u?.FindFirst("email")?.Value ?? u?.FindFirst("sub")?.Value ?? u?.Identity?.Name ?? "admin@htv.vn").Trim();
    }

    // --- Routing Forms ---
    [HttpGet("routing-forms")]
    public async Task<IActionResult> GetRoutingForms(CancellationToken ct)
        => Ok(new { items = await routingSvc.GetRoutingFormsAsync(ct) });

    [HttpPost("routing-forms")]
    public async Task<IActionResult> SaveRoutingForm([FromBody] SaveRoutingFormRequest? req, CancellationToken ct)
    {
        if (req == null) return BadRequest(new { success = false, error = "Dữ liệu biểu mẫu không hợp lệ." });
        try
        {
            var saved = await routingSvc.SaveRoutingFormAsync(req, ResolveActor(), ct);
            return Ok(new { success = true, item = saved });
        }
        catch (ArgumentException ex) { return BadRequest(new { success = false, error = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { success = false, error = ex.Message }); }
    }

    [HttpDelete("routing-forms/{id:long}")]
    public async Task<IActionResult> DeleteRoutingForm(long id, CancellationToken ct)
    {
        var ok = await routingSvc.DeleteRoutingFormAsync(id, ct);
        return ok ? Ok(new { success = true, id }) : NotFound(new { success = false, error = "Không tìm thấy biểu mẫu định tuyến." });
    }

    [HttpPost("routing-forms/{id:long}/evaluate")]
    public async Task<IActionResult> EvaluateRoutingForm(long id, [FromBody] EvaluateRoutingRequest? req, CancellationToken ct)
    {
        try
        {
            var res = await routingSvc.EvaluateRoutingFormAsync(id, req ?? new EvaluateRoutingRequest(), ResolveActor(), ct);
            return Ok(res);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { success = false, error = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { success = false, error = ex.Message }); }
    }

    // --- Weighted Round-Robin Assignment Policies & Queue ---
    [HttpGet("assignment-policies")]
    public async Task<IActionResult> GetAssignmentPolicies(CancellationToken ct)
        => Ok(new { items = await routingSvc.GetAssignmentPoliciesAsync(ct) });

    [HttpPost("assignment-policies")]
    public async Task<IActionResult> SaveAssignmentPolicy([FromBody] SaveAssignmentPolicyRequest? req, CancellationToken ct)
    {
        if (req == null) return BadRequest(new { success = false, error = "Dữ liệu chính sách phân công không hợp lệ." });
        try
        {
            var saved = await routingSvc.SaveAssignmentPolicyAsync(req, ct);
            return Ok(new { success = true, item = saved });
        }
        catch (ArgumentException ex) { return BadRequest(new { success = false, error = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { success = false, error = ex.Message }); }
    }

    [HttpPost("assignments/round-robin/next")]
    public async Task<IActionResult> AssignNext([FromBody] RoundRobinNextRequest? req, CancellationToken ct)
    {
        try
        {
            var res = await routingSvc.AssignNextRoundRobinAsync(req ?? new RoundRobinNextRequest(), ResolveActor(), ct);
            return Ok(res);
        }
        catch (InvalidOperationException ex) { return BadRequest(new { success = false, error = ex.Message }); }
    }

    [HttpGet("assignments/queue")]
    public async Task<IActionResult> GetAssignmentQueue([FromQuery] string? status, CancellationToken ct)
        => Ok(new { items = await routingSvc.GetAssignmentQueueAsync(status, ct) });

    // --- Re-engagement & No-Show Auto-Recovery ---
    [HttpGet("reengagement/queue")]
    public async Task<IActionResult> GetReengagementQueue([FromQuery] string? kind, [FromQuery] string? status, CancellationToken ct)
        => Ok(await routingSvc.GetReengagementQueueAsync(kind, status, ct));

    [HttpPost("bookings")]
    public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest? req, CancellationToken ct)
    {
        if (req == null) return BadRequest(new { success = false, error = "Dữ liệu lịch hẹn không hợp lệ." });
        try
        {
            var item = await routingSvc.CreateBookingAsync(req, ResolveActor(), ct);
            return Ok(new { success = true, item });
        }
        catch (ArgumentException ex) { return BadRequest(new { success = false, error = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { success = false, error = ex.Message }); }
    }

    [HttpPost("bookings/{id:long}/mark-noshow")]
    public async Task<IActionResult> MarkBookingNoShow(long id, [FromBody] MarkNoShowRequest? req, CancellationToken ct)
    {
        try
        {
            var res = await routingSvc.MarkBookingNoShowAsync(id, req, ResolveActor(), ct);
            return Ok(res);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { success = false, error = ex.Message }); }
    }

    [HttpPost("reengagement/scan-and-trigger")]
    public async Task<IActionResult> ScanAndTrigger(CancellationToken ct)
        => Ok(await routingSvc.ScanAndTriggerReengagementAsync(ResolveActor(), ct));

    [HttpPost("reengagement/{id:long}/advance")]
    public async Task<IActionResult> AdvanceReengagement(long id, [FromBody] AdvanceReengagementRequest? req, CancellationToken ct)
    {
        try
        {
            var item = await routingSvc.AdvanceReengagementAsync(id, req, ResolveActor(), ct);
            return Ok(new { success = true, item });
        }
        catch (KeyNotFoundException ex) { return NotFound(new { success = false, error = ex.Message }); }
    }
}
