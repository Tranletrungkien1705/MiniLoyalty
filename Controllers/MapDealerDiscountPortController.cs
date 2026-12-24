using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MapDealerDiscountController.cs &amp; MasterData.cs:18212-18593 — Map_DealerDiscount
/// (WA_Map_DealerDiscount_Get + Save/Partial PUT Anti-Wipe + Delete).
/// </summary>
[Authorize]
public class MapDealerDiscountController(AppDbContext db) : ControllerBase
{

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(MapDealerDiscountEntity x) => new
    {
        x.DLCode,
        x.DiscountCode,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Map_DealerDiscount_Get (MasterData.cs:18498)
    [HttpGet("/api/map-dealer-discount/get"), HttpPost("/api/map-dealer-discount/get"),
     HttpGet("/Map_DealerDiscount/Get"), HttpPost("/Map_DealerDiscount/Get"),
     HttpPost("/MapDealerDiscount/WA_Map_DealerDiscount_Get")]
    public async Task<IActionResult> Get([FromBody] MapDealerDiscountSearchReq? body = null, [FromQuery] MapDealerDiscountSearchReq? query = null)
    {
        var req = body ?? query ?? new MapDealerDiscountSearchReq();
        var q = db.MapDealerDiscounts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.DLCode))
        {
            var dl = req.DLCode.Trim();
            q = q.Where(x => x.DLCode == dl);
        }
        if (!string.IsNullOrWhiteSpace(req.DiscountCode))
        {
            var dc = req.DiscountCode.Trim();
            q = q.Where(x => x.DiscountCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flg = req.FlagActive.Trim();
            q = q.Where(x => x.FlagActive == flg);
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            q = q.Where(x =>
                EF.Functions.Like(x.DLCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.DiscountCode.ToLower(), pat, "\\"));
        }

        var rows = await q.OrderBy(x => x.DLCode).ThenBy(x => x.DiscountCode).AsNoTracking().ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MapDealerDiscountController.cs::WA_Map_DealerDiscount_Get — Map_DealerDiscount",
            MySummaryTable = new { MyCount = rows.Count },
            Lst_Map_DealerDiscount = rows.Select(Project).ToList(),
            Data = new { Lst_Map_DealerDiscount = rows.Select(Project).ToList(), Total = rows.Count }
        });
    }

    // 2. Save / Partial PUT Anti-Wipe
    [HttpPost("/api/map-dealer-discount/save"), HttpPut("/api/map-dealer-discount/save"),
     HttpPost("/Map_DealerDiscount/Save"), HttpPut("/Map_DealerDiscount/Save")]
    public async Task<IActionResult> Save([FromBody] MapDealerDiscountSaveReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.DLCode) || string.IsNullOrWhiteSpace(req.DiscountCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerDiscount_Get, Message = "DLCode và DiscountCode là bắt buộc." });

        var dl = req.DLCode.Trim();
        var dc = req.DiscountCode.Trim();
        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? req.LogLUBy);

        var existing = await db.MapDealerDiscounts.FirstOrDefaultAsync(x => x.DLCode == dl && x.DiscountCode == dc);
        if (existing == null)
        {
            var entity = new MapDealerDiscountEntity
            {
                DLCode = dl,
                DiscountCode = dc,
                FlagActive = req.FlagActive == "0" ? "0" : "1",
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.MapDealerDiscounts.Add(entity);
            await db.SaveChangesAsync();
            return Ok(new { Success = true, Action = "CREATE", Data = Project(entity) });
        }

        if (req.FlagActive != null) existing.FlagActive = req.FlagActive == "0" ? "0" : "1";
        existing.LogLUDTimeUTC = now;
        existing.LogLUBy = actor;
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Action = "UPDATE", Data = Project(existing) });
    }

    // 3. Delete
    [HttpPost("/api/map-dealer-discount/delete"), HttpDelete("/api/map-dealer-discount/delete"),
     HttpPost("/Map_DealerDiscount/Delete")]
    public async Task<IActionResult> Delete([FromBody] MapDealerDiscountKeyReq? body = null, [FromQuery] string? DLCode = null, [FromQuery] string? DiscountCode = null)
    {
        var dl = (body?.DLCode ?? DLCode ?? "").Trim();
        var dc = (body?.DiscountCode ?? DiscountCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(dl) || string.IsNullOrWhiteSpace(dc))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerDiscount_Get, Message = "DLCode và DiscountCode là bắt buộc." });

        var existing = await db.MapDealerDiscounts.FirstOrDefaultAsync(x => x.DLCode == dl && x.DiscountCode == dc);
        if (existing == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Map_DealerDiscount_Get, Message = $"Không tìm thấy ({dl}, {dc})." });

        db.MapDealerDiscounts.Remove(existing);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Deleted = new { DLCode = dl, DiscountCode = dc } });
    }
}

public class MapDealerDiscountSearchReq
{
    public string? DLCode { get; set; }
    public string? DiscountCode { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
}

public class MapDealerDiscountSaveReq
{
    public string? DLCode { get; set; }
    public string? DiscountCode { get; set; }
    public string? FlagActive { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
}

public class MapDealerDiscountKeyReq
{
    public string? DLCode { get; set; }
    public string? DiscountCode { get; set; }
}
