using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstCarModelController.cs &amp; Master.Loyalty.cs:1434-2860 — Mst_CarModel
/// (WA_Mst_CarModel_Get / WA_Mst_CarModel_Create / WA_Mst_CarModel_Update / WA_Mst_CarModel_Delete + check BrandCode active + partial PUT anti-wipe).
/// </summary>
[Authorize]
public class MstCarModelController(AppDbContext db) : ControllerBase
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

    private async Task<List<object>> ProjectListAsync(List<MstCarModelEntity> rows)
    {
        var brands = (await db.MstCarBrands.AsNoTracking().ToListAsync())
            .ToDictionary(b => b.BrandCode, b => b.BrandName, StringComparer.OrdinalIgnoreCase);

        return rows.Select(x => (object)new
        {
            x.ModelCode,
            x.NetworkID,
            x.BrandCode,
            x.ModelName,
            x.FlagActive,
            x.Remark,
            x.LogLUDTimeUTC,
            x.LogLUBy,
            mcb_BrandName = brands.TryGetValue(x.BrandCode, out var bn) ? bn : x.BrandCode
        }).ToList();
    }

    // 1. WA_Mst_CarModel_Get (Master.Loyalty.cs:1434)
    [HttpGet("/api/mst-car-model/get"), HttpPost("/api/mst-car-model/get"),
     HttpGet("/Mst_CarModel/Search"), HttpPost("/Mst_CarModel/Search"),
     HttpGet("/Mst_CarModel/GetAllActive"), HttpPost("/Mst_CarModel/GetAllActive"),
     HttpGet("/Mst_CarModel/GetByModelCode"), HttpPost("/Mst_CarModel/GetByModelCode"),
     HttpPost("/MstCarModel/WA_Mst_CarModel_Get")]
    public async Task<IActionResult> Get([FromBody] MstCarModelSearchReq? body = null, [FromQuery] MstCarModelSearchReq? query = null)
    {
        var req = body ?? query ?? new MstCarModelSearchReq();
        var q = db.MstCarModels.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.ModelCode))
        {
            var mc = req.ModelCode.Trim();
            q = q.Where(x => x.ModelCode == mc);
        }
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
                EF.Functions.Like(x.ModelCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.BrandCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ModelName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ModelName, patRaw, "\\") ||
                (x.Remark != null && EF.Functions.Like(x.Remark.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.BrandCode).ThenBy(x => x.ModelCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = await ProjectListAsync(rows);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCarModelController.cs::WA_Mst_CarModel_Get — Mst_CarModel",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_CarModel = projected,
            Data = new { Lst_Mst_CarModel = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_CarModel_Create (Master.Loyalty.cs:1908)
    [HttpPost("/api/mst-car-model/create"), HttpPost("/Mst_CarModel/Create"),
     HttpPost("/MstCarModel/WA_Mst_CarModel_Create")]
    public async Task<IActionResult> Create([FromBody] MstCarModelWriteReq? req)
    {
        var item = req?.Mst_CarModel ?? (req != null ? new MstCarModelItemReq
        {
            ModelCode = req.ModelCode,
            NetworkID = req.NetworkID,
            BrandCode = req.BrandCode,
            ModelName = req.ModelName,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var modelCode = item?.ModelCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(modelCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarModel_Create_InvalidModelCode, Message = "Thiếu ModelCode." });

        if (await db.MstCarModels.AnyAsync(x => x.ModelCode == modelCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarModel_CheckDB_CarModelExist, Message = $"Model xe '{modelCode}' đã tồn tại." });

        var brandCode = item?.BrandCode?.Trim() ?? "";
        var brand = await db.MstCarBrands.AsNoTracking().FirstOrDefaultAsync(b => b.BrandCode == brandCode);
        if (brand == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarBrand_CheckDB_BrandNotFound, Message = $"Không tìm thấy BrandCode '{brandCode}'." });
        if (brand.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarBrand_CheckDB_FlagActiveNotMatched, Message = $"BrandCode '{brandCode}' đang ngừng hoạt động." });

        var now = NowUtc();
        var entity = new MstCarModelEntity
        {
            ModelCode = modelCode,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            BrandCode = brandCode,
            ModelName = item?.ModelName?.Trim() ?? "",
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            Remark = item?.Remark?.Trim(),
            LogLUDTimeUTC = now,
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstCarModels.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCarModelController.cs::WA_Mst_CarModel_Create — Mst_CarModel",
            Mst_CarModel = (await ProjectListAsync([entity]))[0]
        });
    }

    // 3. WA_Mst_CarModel_Update (Master.Loyalty.cs:2251)
    [HttpPost("/api/mst-car-model/update"), HttpPut("/api/mst-car-model/update"),
     HttpPost("/Mst_CarModel/Update"), HttpPut("/Mst_CarModel/Update"),
     HttpPost("/MstCarModel/WA_Mst_CarModel_Update")]
    public async Task<IActionResult> Update([FromBody] MstCarModelWriteReq? req)
    {
        var item = req?.Mst_CarModel ?? (req != null ? new MstCarModelItemReq
        {
            ModelCode = req.ModelCode,
            NetworkID = req.NetworkID,
            BrandCode = req.BrandCode,
            ModelName = req.ModelName,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var modelCode = item?.ModelCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(modelCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarModel_CheckDB_CarModelNotFound, Message = "Thiếu ModelCode." });

        var entity = await db.MstCarModels.FirstOrDefaultAsync(x => x.ModelCode == modelCode);
        if (entity == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarModel_CheckDB_CarModelNotFound, Message = $"Không tìm thấy Mst_CarModel '{modelCode}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_CARMODEL.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("BrandCode", item?.BrandCode) && !string.IsNullOrWhiteSpace(item?.BrandCode))
        {
            var bc = item!.BrandCode!.Trim();
            if (!await db.MstCarBrands.AnyAsync(b => b.BrandCode == bc))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarBrand_CheckDB_BrandNotFound, Message = $"Không tìm thấy BrandCode '{bc}'." });
            entity.BrandCode = bc;
        }
        if (ShouldUpd("ModelName", item?.ModelName) && item?.ModelName != null)
            entity.ModelName = item.ModelName.Trim();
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
            Provenance = "port 1:1 MstCarModelController.cs::WA_Mst_CarModel_Update — Mst_CarModel",
            Mst_CarModel = (await ProjectListAsync([entity]))[0]
        });
    }

    // 4. WA_Mst_CarModel_Delete (Master.Loyalty.cs:2593)
    [HttpPost("/api/mst-car-model/delete"), HttpDelete("/api/mst-car-model/delete"),
     HttpPost("/Mst_CarModel/Delete"), HttpPost("/Mst_CarModel/DeleteMultiple"),
     HttpPost("/MstCarModel/WA_Mst_CarModel_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstCarModelWriteReq? req)
    {
        var modelCode = (req?.Mst_CarModel?.ModelCode ?? req?.ModelCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(modelCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarModel_CheckDB_CarModelNotFound, Message = "Thiếu ModelCode." });

        var entity = await db.MstCarModels.FirstOrDefaultAsync(x => x.ModelCode == modelCode);
        if (entity == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CarModel_CheckDB_CarModelNotFound, Message = $"Không tìm thấy Mst_CarModel '{modelCode}'." });

        db.MstCarModels.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Provenance = "port 1:1 MstCarModelController.cs::WA_Mst_CarModel_Delete — Mst_CarModel", ModelCode = modelCode });
    }
}

public class MstCarModelSearchReq
{
    public string? ModelCode { get; set; }
    public string? BrandCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstCarModelWriteReq
{
    public string? ModelCode { get; set; }
    public string? NetworkID { get; set; }
    public string? BrandCode { get; set; }
    public string? ModelName { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstCarModelItemReq? Mst_CarModel { get; set; }
}

public class MstCarModelItemReq
{
    public string? ModelCode { get; set; }
    public string? NetworkID { get; set; }
    public string? BrandCode { get; set; }
    public string? ModelName { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}
