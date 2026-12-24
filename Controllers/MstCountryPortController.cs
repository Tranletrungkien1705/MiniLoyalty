using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstCountryController.cs &amp; Master.cs:3240-4323 — Mst_Country
/// (WA_Mst_Country_Get / WA_Mst_Country_Create / WA_Mst_Country_Update / WA_Mst_Country_Delete + partial PUT anti-wipe).
/// </summary>
[Authorize]
public class MstCountryController(AppDbContext db) : ControllerBase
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

    private static object Project(MstCountryEntity x) => new
    {
        x.CountryCode,
        x.NetworkID,
        x.CountryName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_Country_Get (Master.cs:3987)
    [HttpGet("/api/mst-country/get"), HttpPost("/api/mst-country/get"),
     HttpGet("/Mst_Country/GetAllActive"), HttpPost("/Mst_Country/GetAllActive"),
     HttpGet("/Mst_Country/Get"), HttpPost("/Mst_Country/Get"),
     HttpPost("/MstCountry/WA_Mst_Country_Get")]
    public async Task<IActionResult> Get([FromBody] MstCountrySearchReq? body = null, [FromQuery] MstCountrySearchReq? query = null)
    {
        var req = body ?? query ?? new MstCountrySearchReq();
        var q = db.MstCountries.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.CountryCode))
        {
            var cc = req.CountryCode.Trim();
            q = q.Where(x => x.CountryCode == cc);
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
                EF.Functions.Like(x.CountryCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CountryName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CountryName, patRaw, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.CountryCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCountryController.cs::WA_Mst_Country_Get — Mst_Country",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Country = projected,
            Data = new { Lst_Mst_Country = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_Country_Create (Master.cs:4088)
    [HttpPost("/api/mst-country/create"), HttpPost("/Mst_Country/Create"),
     HttpPost("/MstCountry/WA_Mst_Country_Create")]
    public async Task<IActionResult> Create([FromBody] MstCountryWriteReq? req)
    {
        var item = req?.Mst_Country ?? (req != null ? new MstCountryItemReq
        {
            CountryCode = req.CountryCode,
            NetworkID = req.NetworkID,
            CountryName = req.CountryName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.CountryCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Country_Create_InvalidCountryCode, Message = "Thiếu CountryCode." });

        if (await db.MstCountries.AnyAsync(x => x.CountryCode == code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Country_CheckDB_CountryExist, Message = $"Quốc gia '{code}' đã tồn tại." });

        var name = item?.CountryName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Country_Create_InvalidCountryName, Message = "Thiếu CountryName." });

        var now = NowUtc();
        var entity = new MstCountryEntity
        {
            CountryCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            CountryName = name,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = now,
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstCountries.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCountryController.cs::WA_Mst_Country_Create — Mst_Country",
            Mst_Country = Project(entity)
        });
    }

    // 3. WA_Mst_Country_Update (Master.cs:4166)
    [HttpPost("/api/mst-country/update"), HttpPut("/api/mst-country/update"),
     HttpPost("/Mst_Country/Update"), HttpPut("/Mst_Country/Update"),
     HttpPost("/MstCountry/WA_Mst_Country_Update")]
    public async Task<IActionResult> Update([FromBody] MstCountryWriteReq? req)
    {
        var item = req?.Mst_Country ?? (req != null ? new MstCountryItemReq
        {
            CountryCode = req.CountryCode,
            NetworkID = req.NetworkID,
            CountryName = req.CountryName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.CountryCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Country_CheckDB_CountryNotFound, Message = "Thiếu CountryCode." });

        var entity = await db.MstCountries.FirstOrDefaultAsync(x => x.CountryCode == code);
        if (entity == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Country_CheckDB_CountryNotFound, Message = $"Không tìm thấy Mst_Country '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_COUNTRY.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("CountryName", item?.CountryName))
        {
            var newName = item?.CountryName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(newName))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Country_Update_InvalidCountryName, Message = "CountryName không được rỗng." });
            entity.CountryName = newName;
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
            Provenance = "port 1:1 MstCountryController.cs::WA_Mst_Country_Update — Mst_Country",
            Mst_Country = Project(entity)
        });
    }

    // 4. WA_Mst_Country_Delete (Master.cs:4247)
    [HttpPost("/api/mst-country/delete"), HttpDelete("/api/mst-country/delete"),
     HttpPost("/Mst_Country/Delete"), HttpPost("/MstCountry/WA_Mst_Country_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstCountryWriteReq? req)
    {
        var code = (req?.Mst_Country?.CountryCode ?? req?.CountryCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Country_CheckDB_CountryNotFound, Message = "Thiếu CountryCode." });

        var entity = await db.MstCountries.FirstOrDefaultAsync(x => x.CountryCode == code);
        if (entity == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Country_CheckDB_CountryNotFound, Message = $"Không tìm thấy Mst_Country '{code}'." });

        db.MstCountries.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Provenance = "port 1:1 MstCountryController.cs::WA_Mst_Country_Delete — Mst_Country", CountryCode = code });
    }
}

public class MstCountrySearchReq
{
    public string? CountryCode { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstCountryWriteReq
{
    public string? CountryCode { get; set; }
    public string? NetworkID { get; set; }
    public string? CountryName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstCountryItemReq? Mst_Country { get; set; }
}

public class MstCountryItemReq
{
    public string? CountryCode { get; set; }
    public string? NetworkID { get; set; }
    public string? CountryName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
