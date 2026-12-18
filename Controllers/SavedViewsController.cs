using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using VinaCore.Core.SavedViews;

namespace MiniLoyalty.Controllers;

/// <summary>
/// Quản lý phân khúc hội viên &amp; bộ lọc tùy biến (SavedView) gắn liền với VinaSavedViewsStore và Crm_SavedView.
/// </summary>
[ApiController]
[Route("api/v1/saved-views")]
[Produces("application/json")]
[Authorize]
public class SavedViewsController(AppDbContext db, VinaSavedViewStore? store = null) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    private string ResolveOwnerKey()
    {
        var uid = User?.FindFirstValue("sub")
            ?? User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User?.FindFirstValue("email")
            ?? User?.FindFirstValue(ClaimTypes.Email);
        return string.IsNullOrWhiteSpace(uid) ? "anonymous" : uid.Trim().ToLowerInvariant();
    }

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

    [HttpGet("segments")]
    public async Task<IActionResult> GetSegments([FromQuery] string? appCode, [FromQuery] string? screenKey, CancellationToken ct)
    {
        var app = string.IsNullOrWhiteSpace(appCode) ? "miniloyalty" : appCode.Trim().ToLowerInvariant();
        var screen = string.IsNullOrWhiteSpace(screenKey) ? "crd-members" : screenKey.Trim().ToLowerInvariant();

        var presets = await db.SavedViews.AsNoTracking()
            .Where(s => s.AppCode == app && s.ScreenKey == screen)
            .OrderByDescending(s => s.IsPinned)
            .ThenBy(s => s.Name)
            .ToListAsync(ct);

        var members = await db.CrdMembers.AsNoTracking().ToListAsync(ct);
        var expCutoff = DateTime.UtcNow.AddDays(30).ToString("yyyy-MM-dd");
        var expiringMemberNos = (await db.CrdMemberVouchers.AsNoTracking()
                .Where(v => (v.PointVCRemain ?? 0) > 0 && v.PointExpireDate != null && string.Compare(v.PointExpireDate, expCutoff) <= 0)
                .Select(v => v.MemberNo)
                .Distinct()
                .ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var items = presets.Select(p =>
        {
            var filters = ParseFilters(p.FiltersJson);
            var cnt = CountMatchingMembers(members, expiringMemberNos, filters);
            return new
            {
                p.Id,
                p.Name,
                p.Description,
                p.AppCode,
                p.ScreenKey,
                p.FiltersJson,
                filters,
                p.IsPinned,
                p.IsShared,
                p.SegmentKind,
                count = cnt
            };
        }).ToList();

        List<VinaSavedViewRecord> userViews = [];
        if (store != null)
        {
            userViews = (await store.ListAsync(ResolveOwnerKey(), app, screen, ct)).ToList();
        }

        return Ok(new
        {
            success = true,
            totalMembers = members.Count,
            segments = items,
            userViews
        });
    }

    [HttpPost("segments")]
    public async Task<IActionResult> SaveSegment([FromBody] SaveSegmentReq? req, CancellationToken ct)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { success = false, error = "Tên phân khúc/bộ lọc không được để trống." });

        var now = NowUtc();
        var id = string.IsNullOrWhiteSpace(req.Id) ? $"seg_{Guid.NewGuid():N}"[..16] : req.Id.Trim();
        var existing = await db.SavedViews.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (existing == null)
        {
            existing = new SavedView
            {
                Id = id,
                OwnerKey = ResolveOwnerKey(),
                AppCode = string.IsNullOrWhiteSpace(req.AppCode) ? "miniloyalty" : req.AppCode.Trim().ToLowerInvariant(),
                ScreenKey = string.IsNullOrWhiteSpace(req.ScreenKey) ? "crd-members" : req.ScreenKey.Trim().ToLowerInvariant(),
                SegmentKind = "CUSTOM",
                CreatedAtUtc = now
            };
            db.SavedViews.Add(existing);
        }

        existing.Name = req.Name.Trim();
        existing.Description = req.Description?.Trim();
        existing.FiltersJson = string.IsNullOrWhiteSpace(req.FiltersJson) ? "{}" : req.FiltersJson.Trim();
        existing.IsPinned = req.IsPinned;
        existing.IsShared = req.IsShared;
        existing.UpdatedAtUtc = now;

        await db.SaveChangesAsync(ct);

        if (store != null)
        {
            await store.SaveAsync(ResolveOwnerKey(), new CreateSavedViewRequest(
                existing.AppCode, existing.ScreenKey, existing.Name, existing.FiltersJson, existing.IsPinned), ct);
        }

        return Ok(new { success = true, item = existing });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateSavedView(string id, [FromBody] SaveSegmentReq? req, CancellationToken ct)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { success = false, error = "Cần tên bộ lọc." });

        var seg = await db.SavedViews.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (seg == null)
            return NotFound(new { success = false, error = "Không tìm thấy phân khúc đã lưu." });

        seg.Name = req.Name.Trim();
        seg.Description = req.Description?.Trim();
        if (!string.IsNullOrWhiteSpace(req.FiltersJson)) seg.FiltersJson = req.FiltersJson.Trim();
        seg.IsPinned = req.IsPinned;
        seg.IsShared = req.IsShared;
        seg.UpdatedAtUtc = NowUtc();
        await db.SaveChangesAsync(ct);
        return Ok(new { success = true, item = seg });
    }

    [HttpDelete("segments/{id}")]
    public async Task<IActionResult> DeleteSegment(string id, CancellationToken ct)
    {
        var seg = await db.SavedViews.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (seg == null) return NotFound(new { success = false, error = "Không tìm thấy phân khúc để xóa." });
        db.SavedViews.Remove(seg);
        await db.SaveChangesAsync(ct);
        return Ok(new { success = true, id });
    }

    [HttpPost("filter-members")]
    public async Task<IActionResult> FilterMembers([FromBody] CustomMemberFilterReq? req, CancellationToken ct)
    {
        var f = req ?? new CustomMemberFilterReq();
        var members = await db.CrdMembers.AsNoTracking().OrderBy(m => m.MemberNo).ToListAsync(ct);
        var expCutoff = DateTime.UtcNow.AddDays(30).ToString("yyyy-MM-dd");
        var expiringMemberNos = (await db.CrdMemberVouchers.AsNoTracking()
                .Where(v => (v.PointVCRemain ?? 0) > 0 && v.PointExpireDate != null && string.Compare(v.PointExpireDate, expCutoff) <= 0)
                .Select(v => v.MemberNo)
                .Distinct()
                .ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var matched = FilterMemberList(members, expiringMemberNos, f).ToList();
        return Ok(new
        {
            success = true,
            total = matched.Count,
            items = matched
        });
    }

    private static CustomMemberFilterReq ParseFilters(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new CustomMemberFilterReq();
        try { return JsonSerializer.Deserialize<CustomMemberFilterReq>(json, JsonOpts) ?? new CustomMemberFilterReq(); }
        catch (JsonException) { return new CustomMemberFilterReq(); }
    }

    private static int CountMatchingMembers(List<CrdMemberEntity> members, HashSet<string> expiring, CustomMemberFilterReq f)
        => FilterMemberList(members, expiring, f).Count();

    private static IEnumerable<CrdMemberEntity> FilterMemberList(List<CrdMemberEntity> members, HashSet<string> expiring, CustomMemberFilterReq f)
    {
        IEnumerable<CrdMemberEntity> q = members;
        if (!string.IsNullOrWhiteSpace(f.CardTypeUse))
        {
            var ranks = f.CardTypeUse.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => x.ToUpperInvariant()).ToHashSet();
            if (ranks.Count > 0) q = q.Where(m => ranks.Contains((m.CardTypeUse ?? "").ToUpperInvariant()));
        }
        if (!string.IsNullOrWhiteSpace(f.RegisStatus))
        {
            var st = f.RegisStatus.Trim().ToUpperInvariant();
            q = q.Where(m => string.Equals(m.RegisStatus, st, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(f.SourceRegisType))
        {
            var src = f.SourceRegisType.Trim().ToUpperInvariant();
            q = q.Where(m => string.Equals(m.SourceRegisType, src, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(f.DLCodeRegis))
        {
            var dl = f.DLCodeRegis.Trim().ToUpperInvariant();
            q = q.Where(m => string.Equals(m.DLCodeRegis, dl, StringComparison.OrdinalIgnoreCase));
        }
        if (f.OnlyException == true)
            q = q.Where(m => m.FlagExceptionally == "1");
        if (f.OnlyActive == true)
            q = q.Where(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve);
        if (f.MinPointAvail.HasValue)
            q = q.Where(m => (m.PointAvail ?? 0) >= f.MinPointAvail.Value);
        if (f.HasExpiringVoucher == true)
            q = q.Where(m => expiring.Contains(m.MemberNo));
        return q;
    }
}

public sealed class SaveSegmentReq
{
    public string? Id { get; set; }
    public string? AppCode { get; set; }
    public string? ScreenKey { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? FiltersJson { get; set; }
    public bool IsPinned { get; set; }
    public bool IsShared { get; set; } = true;
}

public sealed class CustomMemberFilterReq
{
    public string? CardTypeUse { get; set; }
    public string? RegisStatus { get; set; }
    public string? SourceRegisType { get; set; }
    public string? DLCodeRegis { get; set; }
    public bool? OnlyException { get; set; }
    public bool? OnlyActive { get; set; }
    public double? MinPointAvail { get; set; }
    public bool? HasExpiringVoucher { get; set; }
}
