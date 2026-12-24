using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstDistrictController.cs &amp; Master.cs:1729-2450 — Mst_District
/// (WA_Mst_District_Get / WA_Mst_District_Create / WA_Mst_District_Update / WA_Mst_District_Delete + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstDistrictController(AppDbContext db) : ControllerBase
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

    private static object Project(MstDistrictEntity x, string? provinceName = null) => new
    {
        x.DistrictCode,
        x.ProvinceCode,
        mp_ProvinceName = provinceName ?? "",
        x.NetworkID,
        x.DistrictName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_District_Get (Master.cs:1801)
    [HttpGet("/api/mst-district/get"), HttpPost("/api/mst-district/get"),
     HttpGet("/Mst_District/Search"), HttpPost("/Mst_District/Search"),
     HttpGet("/Mst_District/GetDetail"), HttpPost("/Mst_District/GetDetail"),
     HttpGet("/Mst_District/GetByProvinceCode"), HttpPost("/Mst_District/GetByProvinceCode"),
     HttpGet("/Mst_District/GetAllActive"), HttpPost("/Mst_District/GetAllActive"),
     HttpPost("/MstDistrict/WA_Mst_District_Get")]
    public async Task<IActionResult> Get([FromBody] MstDistrictSearchReq? body = null, [FromQuery] MstDistrictSearchReq? query = null)
    {
        var req = body ?? query ?? new MstDistrictSearchReq();
        var q = db.MstDistricts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.ProvinceCode))
        {
            var pc = req.ProvinceCode.Trim();
            q = q.Where(x => x.ProvinceCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(req.DistrictCode))
        {
            var dc = req.DistrictCode.Trim();
            q = q.Where(x => x.DistrictCode == dc);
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
                EF.Functions.Like(x.DistrictCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ProvinceCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.DistrictName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.DistrictName, patRaw, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.DistrictCode).ThenBy(x => x.ProvinceCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var pCodes = rows.Select(r => r.ProvinceCode).Distinct().ToList();
        var provMap = await db.MstProvinces.AsNoTracking()
            .Where(p => pCodes.Contains(p.ProvinceCode))
            .ToDictionaryAsync(p => p.ProvinceCode, p => p.ProvinceName);

        var projected = rows.Select(r => Project(r, provMap.GetValueOrDefault(r.ProvinceCode))).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstDistrictController.cs::WA_Mst_District_Get — Mst_District",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_District = projected,
            Data = new { Lst_Mst_District = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_District_Create (Master.cs:2024)
    [HttpPost("/api/mst-district/create"), HttpPost("/Mst_District/Create"),
     HttpPost("/MstDistrict/WA_Mst_District_Create")]
    public async Task<IActionResult> Create([FromBody] MstDistrictWriteReq? req)
    {
        var item = req?.Mst_District ?? (req != null ? new MstDistrictItemReq
        {
            DistrictCode = req.DistrictCode,
            ProvinceCode = req.ProvinceCode,
            NetworkID = req.NetworkID,
            DistrictName = req.DistrictName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var dCode = item?.DistrictCode?.Trim() ?? "";
        var pCode = item?.ProvinceCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(dCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_Create_InvalidDistrictCode, Message = "Thiếu DistrictCode." });

        // Master.cs:2097 Mst_District_CheckDB(No)
        if (await db.MstDistricts.AnyAsync(x => x.ProvinceCode == pCode && x.DistrictCode == dCode))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_CheckDB_DistrictExist, Message = $"Quận/Huyện '{pCode}/{dCode}' đã tồn tại." });

        // Master.cs:2108 Mst_Province_CheckDB(Yes, Active)
        var prov = await db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == pCode);
        if (prov == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_ProvinceNotFound, Message = $"Không tìm thấy tỉnh/thành '{pCode}'." });
        if (prov.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_FlagActiveNotMatched, Message = $"Tỉnh/thành '{pCode}' không hoạt động." });

        var dName = item?.DistrictName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(dName))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_Create_InvalidDistrictName, Message = "Thiếu DistrictName." });

        var entity = new MstDistrictEntity
        {
            DistrictCode = dCode,
            ProvinceCode = pCode,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            DistrictName = dName,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstDistricts.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstDistrictController.cs::WA_Mst_District_Create — Mst_District",
            Mst_District = Project(entity, prov.ProvinceName)
        });
    }

    // 3. WA_Mst_District_Update (Master.cs:2194 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-district/update"), HttpPut("/api/mst-district/update"),
     HttpPost("/Mst_District/Update"), HttpPut("/Mst_District/Update"),
     HttpPost("/MstDistrict/WA_Mst_District_Update")]
    public async Task<IActionResult> Update([FromBody] MstDistrictWriteReq? req)
    {
        var item = req?.Mst_District ?? (req != null ? new MstDistrictItemReq
        {
            DistrictCode = req.DistrictCode,
            ProvinceCode = req.ProvinceCode,
            NetworkID = req.NetworkID,
            DistrictName = req.DistrictName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var dCode = item?.DistrictCode?.Trim() ?? "";
        var pCode = item?.ProvinceCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(dCode) || string.IsNullOrWhiteSpace(pCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_CheckDB_DistrictNotFound, Message = "Thiếu ProvinceCode hoặc DistrictCode." });

        var entity = await db.MstDistricts.FirstOrDefaultAsync(x => x.ProvinceCode == pCode && x.DistrictCode == dCode);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_CheckDB_DistrictNotFound, Message = $"Không tìm thấy quận/huyện '{pCode}/{dCode}'." });

        var prov = await db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == pCode);
        if (prov == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_ProvinceNotFound, Message = $"Không tìm thấy tỉnh/thành '{pCode}'." });
        if (prov.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_FlagActiveNotMatched, Message = $"Tỉnh/thành '{pCode}' không hoạt động." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_DISTRICT.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("DistrictName", item?.DistrictName) && item?.DistrictName != null)
        {
            var name = item.DistrictName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_Update_InvalidDistrictName, Message = "DistrictName không được rỗng." });
            entity.DistrictName = name;
        }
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
            Provenance = "port 1:1 MstDistrictController.cs::WA_Mst_District_Update — Mst_District",
            Mst_District = Project(entity, prov.ProvinceName)
        });
    }

    // 4. WA_Mst_District_Delete (Master.cs:2360)
    [HttpPost("/api/mst-district/delete"), HttpDelete("/api/mst-district/delete"),
     HttpPost("/Mst_District/Delete"),
     HttpPost("/MstDistrict/WA_Mst_District_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstDistrictWriteReq? body = null, [FromQuery] string? provinceCode = null, [FromQuery] string? districtCode = null)
    {
        var pCode = (body?.ProvinceCode ?? body?.Mst_District?.ProvinceCode ?? provinceCode)?.Trim() ?? "";
        var dCode = (body?.DistrictCode ?? body?.Mst_District?.DistrictCode ?? districtCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(pCode) || string.IsNullOrWhiteSpace(dCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_CheckDB_DistrictNotFound, Message = "Thiếu ProvinceCode hoặc DistrictCode." });

        var entity = await db.MstDistricts.FirstOrDefaultAsync(x => x.ProvinceCode == pCode && x.DistrictCode == dCode);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_CheckDB_DistrictNotFound, Message = $"Không tìm thấy quận/huyện '{pCode}/{dCode}'." });

        db.MstDistricts.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstDistrictController.cs::WA_Mst_District_Delete — Mst_District",
            ProvinceCode = pCode,
            DistrictCode = dCode
        });
    }
}

public class MstDistrictSearchReq
{
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstDistrictWriteReq
{
    public string? DistrictCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? NetworkID { get; set; }
    public string? DistrictName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstDistrictItemReq? Mst_District { get; set; }
}

public class MstDistrictItemReq
{
    public string? DistrictCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? NetworkID { get; set; }
    public string? DistrictName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
