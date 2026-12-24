using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstWardController.cs &amp; Master.1.cs:5689-6155 — Mst_Ward
/// (WA_Mst_Ward_Get / GetAllActive / GetWardDetail + Create / Update / Delete + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstWardController(AppDbContext db) : ControllerBase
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

    private static object Project(MstWardEntity x, string? provinceName = null, string? districtName = null) => new
    {
        x.WardCode,
        x.NetworkID,
        x.ProvinceCode,
        x.DistrictCode,
        mp_ProvinceName = provinceName ?? "",
        md_DistrictName = districtName ?? "",
        x.WardName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_Ward_Get (Master.1.cs:5755)
    [HttpGet("/api/mst-ward/get"), HttpPost("/api/mst-ward/get"),
     HttpGet("/Mst_Ward/Search"), HttpPost("/Mst_Ward/Search"),
     HttpGet("/Mst_Ward/GetAllActive"), HttpPost("/Mst_Ward/GetAllActive"),
     HttpGet("/Mst_Ward/GetWardDetail"), HttpPost("/Mst_Ward/GetWardDetail"),
     HttpPost("/MstWard/WA_Mst_Ward_Get")]
    public async Task<IActionResult> Get([FromBody] MstWardSearchReq? body = null, [FromQuery] MstWardSearchReq? query = null)
    {
        var req = body ?? query ?? new MstWardSearchReq();
        var q = db.MstWards.AsNoTracking().AsQueryable();

        var isGetAllActive = HttpContext?.Request.Path.Value?.EndsWith("/GetAllActive", StringComparison.OrdinalIgnoreCase) == true;
        var flagFilter = !string.IsNullOrWhiteSpace(req.FlagActive) ? req.FlagActive : (isGetAllActive ? "1" : null);

        if (!string.IsNullOrWhiteSpace(req.WardCode))
        {
            var wc = req.WardCode.Trim();
            q = q.Where(x => x.WardCode == wc);
        }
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
        if (!string.IsNullOrWhiteSpace(flagFilter))
        {
            var flags = flagFilter.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (flags.Count > 0) q = q.Where(x => flags.Contains(x.FlagActive));
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            var patRaw = $"%{req.KeyWord.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.WardCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ProvinceCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.DistrictCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.WardName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.WardName, patRaw, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.WardCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var pCodes = rows.Select(r => r.ProvinceCode).Distinct().ToList();
        var provMap = await db.MstProvinces.AsNoTracking()
            .Where(p => pCodes.Contains(p.ProvinceCode))
            .ToDictionaryAsync(p => p.ProvinceCode, p => p.ProvinceName);
        var distList = await db.MstDistricts.AsNoTracking()
            .Where(d => pCodes.Contains(d.ProvinceCode))
            .ToListAsync();
        var distMap = distList.ToDictionary(d => (d.ProvinceCode, d.DistrictCode), d => d.DistrictName);

        var projected = rows.Select(r => Project(
            r,
            provMap.GetValueOrDefault(r.ProvinceCode),
            distMap.GetValueOrDefault((r.ProvinceCode, r.DistrictCode)))).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstWardController.cs::WA_Mst_Ward_Get — Mst_Ward",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Ward = projected,
            Data = new { Lst_Mst_Ward = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_Ward_Create
    [HttpPost("/api/mst-ward/create"), HttpPost("/Mst_Ward/Create"),
     HttpPost("/MstWard/WA_Mst_Ward_Create")]
    public async Task<IActionResult> Create([FromBody] MstWardWriteReq? req)
    {
        var item = req?.Mst_Ward ?? (req != null ? new MstWardItemReq
        {
            WardCode = req.WardCode,
            ProvinceCode = req.ProvinceCode,
            DistrictCode = req.DistrictCode,
            NetworkID = req.NetworkID,
            WardName = req.WardName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var wCode = item?.WardCode?.Trim() ?? "";
        var pCode = item?.ProvinceCode?.Trim() ?? "";
        var dCode = item?.DistrictCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(wCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Ward_Create_InvalidWardCode, Message = "Thiếu WardCode." });

        if (await db.MstWards.AnyAsync(x => x.WardCode == wCode))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Ward_CheckDB_WardExist, Message = $"Phường/Xã '{wCode}' đã tồn tại." });

        var prov = await db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == pCode);
        if (prov == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_ProvinceNotFound, Message = $"Không tìm thấy tỉnh/thành '{pCode}'." });
        if (prov.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_FlagActiveNotMatched, Message = $"Tỉnh/thành '{pCode}' không hoạt động." });

        var dist = await db.MstDistricts.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == pCode && x.DistrictCode == dCode);
        if (dist == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_CheckDB_DistrictNotFound, Message = $"Không tìm thấy quận/huyện '{pCode}/{dCode}'." });
        if (dist.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_CheckDB_FlagActiveNotMatched, Message = $"Quận/huyện '{pCode}/{dCode}' không hoạt động." });

        var wName = item?.WardName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(wName))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Ward_Create_InvalidWardName, Message = "Thiếu WardName." });

        var entity = new MstWardEntity
        {
            WardCode = wCode,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            ProvinceCode = pCode,
            DistrictCode = dCode,
            WardName = wName,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstWards.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstWardController.cs::WA_Mst_Ward_Create — Mst_Ward",
            Mst_Ward = Project(entity, prov.ProvinceName, dist.DistrictName)
        });
    }

    // 3. WA_Mst_Ward_Update (partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-ward/update"), HttpPut("/api/mst-ward/update"),
     HttpPost("/Mst_Ward/Update"), HttpPut("/Mst_Ward/Update"),
     HttpPost("/MstWard/WA_Mst_Ward_Update")]
    public async Task<IActionResult> Update([FromBody] MstWardWriteReq? req)
    {
        var item = req?.Mst_Ward ?? (req != null ? new MstWardItemReq
        {
            WardCode = req.WardCode,
            ProvinceCode = req.ProvinceCode,
            DistrictCode = req.DistrictCode,
            NetworkID = req.NetworkID,
            WardName = req.WardName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var wCode = item?.WardCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(wCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Ward_CheckDB_WardNotFound, Message = "Thiếu WardCode." });

        var entity = await db.MstWards.FirstOrDefaultAsync(x => x.WardCode == wCode);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Ward_CheckDB_WardNotFound, Message = $"Không tìm thấy phường/xã '{wCode}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_WARD.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        var targetProv = ShouldUpd("ProvinceCode", item?.ProvinceCode) && !string.IsNullOrWhiteSpace(item?.ProvinceCode)
            ? item!.ProvinceCode!.Trim()
            : entity.ProvinceCode;
        var targetDist = ShouldUpd("DistrictCode", item?.DistrictCode) && !string.IsNullOrWhiteSpace(item?.DistrictCode)
            ? item!.DistrictCode!.Trim()
            : entity.DistrictCode;

        var prov = await db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == targetProv);
        if (prov == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_ProvinceNotFound, Message = $"Không tìm thấy tỉnh/thành '{targetProv}'." });
        if (prov.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_FlagActiveNotMatched, Message = $"Tỉnh/thành '{targetProv}' không hoạt động." });

        var dist = await db.MstDistricts.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == targetProv && x.DistrictCode == targetDist);
        if (dist == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_CheckDB_DistrictNotFound, Message = $"Không tìm thấy quận/huyện '{targetProv}/{targetDist}'." });
        if (dist.FlagActive != "1")
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_District_CheckDB_FlagActiveNotMatched, Message = $"Quận/huyện '{targetProv}/{targetDist}' không hoạt động." });

        entity.ProvinceCode = targetProv;
        entity.DistrictCode = targetDist;

        if (ShouldUpd("WardName", item?.WardName) && item?.WardName != null)
        {
            var name = item.WardName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Ward_UpdateX_InvalidWardName, Message = "WardName không được rỗng." });
            entity.WardName = name;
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
            Provenance = "port 1:1 MstWardController.cs::WA_Mst_Ward_Update — Mst_Ward",
            Mst_Ward = Project(entity, prov.ProvinceName, dist.DistrictName)
        });
    }

    // 4. WA_Mst_Ward_Delete
    [HttpPost("/api/mst-ward/delete"), HttpDelete("/api/mst-ward/delete"),
     HttpPost("/Mst_Ward/Delete"),
     HttpPost("/MstWard/WA_Mst_Ward_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstWardWriteReq? body = null, [FromQuery] string? wardCode = null)
    {
        var wCode = (body?.WardCode ?? body?.Mst_Ward?.WardCode ?? wardCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(wCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Ward_CheckDB_WardNotFound, Message = "Thiếu WardCode." });

        var entity = await db.MstWards.FirstOrDefaultAsync(x => x.WardCode == wCode);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Ward_CheckDB_WardNotFound, Message = $"Không tìm thấy phường/xã '{wCode}'." });

        db.MstWards.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstWardController.cs::WA_Mst_Ward_Delete — Mst_Ward",
            WardCode = wCode
        });
    }
}

public class MstWardSearchReq
{
    public string? WardCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstWardWriteReq
{
    public string? WardCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? NetworkID { get; set; }
    public string? WardName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstWardItemReq? Mst_Ward { get; set; }
}

public class MstWardItemReq
{
    public string? WardCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? NetworkID { get; set; }
    public string? WardName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
