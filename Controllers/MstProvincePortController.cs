using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstProvinceController.cs &amp; Master.cs:591-1470 — Mst_Province
/// (WA_Mst_Province_Get / WA_Mst_Province_Create / WA_Mst_Province_Update / WA_Mst_Province_Delete + partial PUT Ft_Cols_Upd anti-wipe).
/// </summary>
[Authorize]
public class MstProvinceController(AppDbContext db) : ControllerBase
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

    private static object Project(MstProvinceEntity x) => new
    {
        x.ProvinceCode,
        x.NetworkID,
        x.ProvinceName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_Province_Get (Master.cs:1109)
    [HttpGet("/api/mst-province/get"), HttpPost("/api/mst-province/get"),
     HttpGet("/Mst_Province/Search"), HttpPost("/Mst_Province/Search"),
     HttpGet("/Mst_Province/GetAllActive"), HttpPost("/Mst_Province/GetAllActive"),
     HttpGet("/Mst_Province/GetByProvinceCode"), HttpPost("/Mst_Province/GetByProvinceCode"),
     HttpPost("/MstProvince/WA_Mst_Province_Get")]
    public async Task<IActionResult> Get([FromBody] MstProvinceSearchReq? body = null, [FromQuery] MstProvinceSearchReq? query = null)
    {
        var req = body ?? query ?? new MstProvinceSearchReq();
        var q = db.MstProvinces.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.ProvinceCode))
        {
            var pc = req.ProvinceCode.Trim();
            q = q.Where(x => x.ProvinceCode == pc);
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
                EF.Functions.Like(x.ProvinceCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ProvinceName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ProvinceName, patRaw, "\\"));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.ProvinceCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstProvinceController.cs::WA_Mst_Province_Get — Mst_Province",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Province = projected,
            Data = new { Lst_Mst_Province = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_Province_Create (Master.cs:591, 1215)
    [HttpPost("/api/mst-province/create"), HttpPost("/Mst_Province/Create"),
     HttpPost("/MstProvince/WA_Mst_Province_Create")]
    public async Task<IActionResult> Create([FromBody] MstProvinceWriteReq? req)
    {
        var item = req?.Mst_Province ?? (req != null ? new MstProvinceItemReq
        {
            ProvinceCode = req.ProvinceCode,
            NetworkID = req.NetworkID,
            ProvinceName = req.ProvinceName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.ProvinceCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_Create_InvalidProvinceCode, Message = "Thiếu ProvinceCode." });

        if (await db.MstProvinces.AnyAsync(x => x.ProvinceCode == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_ProvinceExist, Message = $"Tỉnh/Thành phố '{code}' đã tồn tại." });

        var name = item?.ProvinceName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_Create_InvalidProvinceName, Message = "Thiếu ProvinceName." });

        var entity = new MstProvinceEntity
        {
            ProvinceCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            ProvinceName = name,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstProvinces.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstProvinceController.cs::WA_Mst_Province_Create — Mst_Province",
            Mst_Province = Project(entity)
        });
    }

    // 3. WA_Mst_Province_Update (Master.cs:744, 1299 — partial PUT Ft_Cols_Upd anti-wipe)
    [HttpPost("/api/mst-province/update"), HttpPut("/api/mst-province/update"),
     HttpPost("/Mst_Province/Update"), HttpPut("/Mst_Province/Update"),
     HttpPost("/MstProvince/WA_Mst_Province_Update")]
    public async Task<IActionResult> Update([FromBody] MstProvinceWriteReq? req)
    {
        var item = req?.Mst_Province ?? (req != null ? new MstProvinceItemReq
        {
            ProvinceCode = req.ProvinceCode,
            NetworkID = req.NetworkID,
            ProvinceName = req.ProvinceName,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.ProvinceCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_ProvinceNotFound, Message = "Thiếu ProvinceCode." });

        var entity = await db.MstProvinces.FirstOrDefaultAsync(x => x.ProvinceCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_ProvinceNotFound, Message = $"Không tìm thấy tỉnh '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpdate(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_PROVINCE.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpdate("ProvinceName", item?.ProvinceName) && item?.ProvinceName != null)
        {
            var name = item.ProvinceName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_Update_InvalidProvinceName, Message = "ProvinceName không được rỗng." });
            entity.ProvinceName = name;
        }
        if (ShouldUpdate("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstProvinceController.cs::WA_Mst_Province_Update — Mst_Province",
            Mst_Province = Project(entity)
        });
    }

    // 4. WA_Mst_Province_Delete (Master.cs:895, 1387)
    [HttpPost("/api/mst-province/delete"), HttpDelete("/api/mst-province/delete"),
     HttpPost("/Mst_Province/Delete"),
     HttpPost("/MstProvince/WA_Mst_Province_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstProvinceWriteReq? body = null, [FromQuery] string? provinceCode = null)
    {
        var code = (body?.ProvinceCode ?? body?.Mst_Province?.ProvinceCode ?? provinceCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_ProvinceNotFound, Message = "Thiếu ProvinceCode." });

        var entity = await db.MstProvinces.FirstOrDefaultAsync(x => x.ProvinceCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Province_CheckDB_ProvinceNotFound, Message = $"Không tìm thấy tỉnh '{code}'." });

        db.MstProvinces.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Provenance = "port 1:1 MstProvinceController.cs::WA_Mst_Province_Delete — Mst_Province", ProvinceCode = code });
    }
}

public class MstProvinceSearchReq
{
    public string? ProvinceCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstProvinceWriteReq
{
    public string? ProvinceCode { get; set; }
    public string? NetworkID { get; set; }
    public string? ProvinceName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstProvinceItemReq? Mst_Province { get; set; }
}

public class MstProvinceItemReq
{
    public string? ProvinceCode { get; set; }
    public string? NetworkID { get; set; }
    public string? ProvinceName { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
