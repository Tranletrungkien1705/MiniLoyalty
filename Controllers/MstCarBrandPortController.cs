using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstCarBrandController.cs &amp; Master.Loyalty.cs:28-1430 — Mst_CarBrand
/// (WA_Mst_CarBrand_Get / WA_Mst_CarBrand_Create / WA_Mst_CarBrand_Update / WA_Mst_CarBrand_Delete + partial PUT anti-wipe).
/// </summary>
[Authorize]
public class MstCarBrandController(AppDbContext db) : ControllerBase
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

    private static object Project(MstCarBrandEntity x) => new
    {
        x.BrandCode,
        x.NetworkID,
        x.BrandName,
        x.FlagActive,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_CarBrand_Get (Master.Loyalty.cs:93)
    [HttpGet("/api/mst-car-brand/get"), HttpPost("/api/mst-car-brand/get"),
     HttpGet("/Mst_CarBrand/Search"), HttpPost("/Mst_CarBrand/Search"),
     HttpGet("/Mst_CarBrand/GetAllActive"), HttpPost("/Mst_CarBrand/GetAllActive"),
     HttpGet("/Mst_CarBrand/GetByBrandCode"), HttpPost("/Mst_CarBrand/GetByBrandCode"),
     HttpPost("/MstCarBrand/WA_Mst_CarBrand_Get")]
    public async Task<IActionResult> Get([FromBody] MstCarBrandSearchReq? body = null, [FromQuery] MstCarBrandSearchReq? query = null)
    {
        var req = body ?? query ?? new MstCarBrandSearchReq();
        var q = db.MstCarBrands.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.BrandCode))
        {
            var bc = req.BrandCode.Trim();
            q = q.Where(x => x.BrandCode == bc);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flags = req.FlagActive.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (flags.Count > 0) q = q.Where(x => flags.Contains(x.FlagActive));
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            var patRaw = $"%{req.KeyWord.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.BrandCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.BrandName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.BrandName, patRaw, "\\") ||
                (x.Remark != null && EF.Functions.Like(x.Remark.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.BrandCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCarBrandController.cs::WA_Mst_CarBrand_Get — Mst_CarBrand",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_CarBrand = projected,
            Data = new { Lst_Mst_CarBrand = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_CarBrand_Create (Master.Loyalty.cs:502)
    [HttpPost("/api/mst-car-brand/create"), HttpPost("/Mst_CarBrand/Create"),
     HttpPost("/MstCarBrand/WA_Mst_CarBrand_Create")]
    public async Task<IActionResult> Create([FromBody] MstCarBrandWriteReq? req)
    {
        var item = req?.Mst_CarBrand ?? (req != null ? new MstCarBrandItemReq
        {
            BrandCode = req.BrandCode,
            NetworkID = req.NetworkID,
            BrandName = req.BrandName,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var brandCode = item?.BrandCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(brandCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarBrand_Create_InvalidBrandCode, Message = "Thiếu BrandCode." });

        if (await db.MstCarBrands.AnyAsync(x => x.BrandCode == brandCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarBrand_CheckDB_BrandExist, Message = $"Nhãn hiệu xe '{brandCode}' đã tồn tại." });

        var now = NowUtc();
        var entity = new MstCarBrandEntity
        {
            BrandCode = brandCode,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            BrandName = item?.BrandName?.Trim() ?? "",
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            Remark = item?.Remark?.Trim(),
            LogLUDTimeUTC = now,
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstCarBrands.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCarBrandController.cs::WA_Mst_CarBrand_Create — Mst_CarBrand",
            Mst_CarBrand = Project(entity)
        });
    }

    // 3. WA_Mst_CarBrand_Update (Master.Loyalty.cs:829)
    [HttpPost("/api/mst-car-brand/update"), HttpPut("/api/mst-car-brand/update"),
     HttpPost("/Mst_CarBrand/Update"), HttpPut("/Mst_CarBrand/Update"),
     HttpPost("/MstCarBrand/WA_Mst_CarBrand_Update")]
    public async Task<IActionResult> Update([FromBody] MstCarBrandWriteReq? req)
    {
        var item = req?.Mst_CarBrand ?? (req != null ? new MstCarBrandItemReq
        {
            BrandCode = req.BrandCode,
            NetworkID = req.NetworkID,
            BrandName = req.BrandName,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var brandCode = item?.BrandCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(brandCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarBrand_CheckDB_BrandNotFound, Message = "Thiếu BrandCode." });

        var entity = await db.MstCarBrands.FirstOrDefaultAsync(x => x.BrandCode == brandCode);
        if (entity == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarBrand_CheckDB_BrandNotFound, Message = $"Không tìm thấy Mst_CarBrand '{brandCode}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_CARBRAND.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("BrandName", item?.BrandName) && item?.BrandName != null)
            entity.BrandName = item.BrandName.Trim();
        if (ShouldUpd("Remark", item?.Remark) && item?.Remark != null)
            entity.Remark = item.Remark.Trim();
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpd("NetworkID", item?.NetworkID) && !string.IsNullOrWhiteSpace(item?.NetworkID))
            entity.NetworkID = item!.NetworkID!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCarBrandController.cs::WA_Mst_CarBrand_Update — Mst_CarBrand",
            Mst_CarBrand = Project(entity)
        });
    }

    // 4. WA_Mst_CarBrand_Delete (Master.Loyalty.cs:1157)
    [HttpPost("/api/mst-car-brand/delete"), HttpDelete("/api/mst-car-brand/delete"),
     HttpPost("/Mst_CarBrand/Delete"), HttpPost("/Mst_CarBrand/DeleteMultiple"),
     HttpPost("/MstCarBrand/WA_Mst_CarBrand_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstCarBrandWriteReq? req)
    {
        var brandCode = (req?.Mst_CarBrand?.BrandCode ?? req?.BrandCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(brandCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarBrand_CheckDB_BrandNotFound, Message = "Thiếu BrandCode." });

        var entity = await db.MstCarBrands.FirstOrDefaultAsync(x => x.BrandCode == brandCode);
        if (entity == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarBrand_CheckDB_BrandNotFound, Message = $"Không tìm thấy Mst_CarBrand '{brandCode}'." });

        db.MstCarBrands.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Provenance = "port 1:1 MstCarBrandController.cs::WA_Mst_CarBrand_Delete — Mst_CarBrand", BrandCode = brandCode });
    }
}

public class MstCarBrandSearchReq
{
    public string? BrandCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstCarBrandWriteReq
{
    public string? BrandCode { get; set; }
    public string? NetworkID { get; set; }
    public string? BrandName { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstCarBrandItemReq? Mst_CarBrand { get; set; }
}

public class MstCarBrandItemReq
{
    public string? BrandCode { get; set; }
    public string? NetworkID { get; set; }
    public string? BrandName { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}
