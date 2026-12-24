using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// Port 1:1 MstGovTaxIDController.cs — Mst_GovTaxID (Get/Create/Update/Delete + WA_RptSv_Mst_GovTaxID_*).
/// </summary>
[Authorize]
public class MstGovTaxIDController(AppDbContext db) : ControllerBase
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

    private static object Project(MstGovTaxIDEntity x) => new
    {
        x.GovTaxID,
        x.NetworkID,
        x.GovTaxIDParent,
        x.GovTaxIDBUCode,
        x.GovTaxIDBUPattern,
        x.ProvinceCode,
        x.DistrictCode,
        x.GovTaxIDLevel,
        x.GovTaxName,
        x.Level,
        x.Address,
        x.ContactEmail,
        x.ContactPhone,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    [HttpGet("/api/mst-gov-tax-id/get"), HttpPost("/api/mst-gov-tax-id/get"),
     HttpGet("/Mst_GovTaxID/Search"), HttpPost("/Mst_GovTaxID/Search"),
     HttpGet("/Mst_GovTaxID/GetAllActive"), HttpPost("/Mst_GovTaxID/GetAllActive"),
     HttpPost("/MstGovTaxID/WA_Mst_GovTaxID_Get"), HttpPost("/MstGovTaxID/WA_RptSv_Mst_GovTaxID_Get")]
    public async Task<IActionResult> Get([FromBody] MstGovTaxIDSearchReq? body = null, [FromQuery] MstGovTaxIDSearchReq? query = null)
    {
        var req = body ?? query ?? new MstGovTaxIDSearchReq();
        var q = db.MstGovTaxIDs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.GovTaxID))
        {
            var code = req.GovTaxID.Trim();
            q = q.Where(x => x.GovTaxID == code);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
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
                EF.Functions.Like(x.GovTaxID.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.GovTaxName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.GovTaxName, patRaw, "\\") ||
                (x.Address != null && EF.Functions.Like(x.Address.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.GovTaxIDLevel).ThenBy(x => x.GovTaxID)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_GovTaxID = projected,
            Data = new { Lst_Mst_GovTaxID = projected, Total = myCount }
        });
    }

    [HttpPost("/api/mst-gov-tax-id/create"), HttpPost("/Mst_GovTaxID/Create"),
     HttpPost("/MstGovTaxID/WA_Mst_GovTaxID_Create"), HttpPost("/MstGovTaxID/WA_RptSv_Mst_GovTaxID_Create")]
    public async Task<IActionResult> Create([FromBody] MstGovTaxIDWriteReq? req)
    {
        var item = req?.Mst_GovTaxID ?? (req != null ? new MstGovTaxIDItemReq
        {
            GovTaxID = req.GovTaxID,
            NetworkID = req.NetworkID,
            GovTaxIDParent = req.GovTaxIDParent,
            ProvinceCode = req.ProvinceCode,
            DistrictCode = req.DistrictCode,
            GovTaxIDLevel = req.GovTaxIDLevel,
            GovTaxName = req.GovTaxName,
            Level = req.Level,
            Address = req.Address,
            ContactEmail = req.ContactEmail,
            ContactPhone = req.ContactPhone,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.GovTaxID?.Trim() ?? "";
        var name = item?.GovTaxName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovTaxID_Get, Message = "Thiếu GovTaxID hoặc GovTaxName." });

        if (await db.MstGovTaxIDs.AnyAsync(x => x.GovTaxID == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovTaxID_CheckDB_GovTaxIDExist, Message = $"Cơ quan thuế '{code}' đã tồn tại." });

        var parentCode = string.IsNullOrWhiteSpace(item?.GovTaxIDParent) ? "10000" : item!.GovTaxIDParent!.Trim();
        var buCode = $"{parentCode}.{code}";
        var entity = new MstGovTaxIDEntity
        {
            GovTaxID = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            GovTaxIDParent = parentCode,
            GovTaxIDBUCode = buCode,
            GovTaxIDBUPattern = $"{buCode}%",
            ProvinceCode = item?.ProvinceCode?.Trim(),
            DistrictCode = item?.DistrictCode?.Trim(),
            GovTaxIDLevel = item?.GovTaxIDLevel is > 0 ? item.GovTaxIDLevel.Value : 2,
            GovTaxName = name,
            Level = string.IsNullOrWhiteSpace(item?.Level) ? "Chi cục Thuế" : item!.Level!.Trim(),
            Address = item?.Address?.Trim(),
            ContactEmail = item?.ContactEmail?.Trim(),
            ContactPhone = item?.ContactPhone?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstGovTaxIDs.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Mst_GovTaxID = Project(entity) });
    }

    [HttpPost("/api/mst-gov-tax-id/update"), HttpPut("/api/mst-gov-tax-id/update"),
     HttpPost("/Mst_GovTaxID/Update"), HttpPut("/Mst_GovTaxID/Update"),
     HttpPost("/MstGovTaxID/WA_Mst_GovTaxID_Update"), HttpPost("/MstGovTaxID/WA_RptSv_Mst_GovTaxID_Update")]
    public async Task<IActionResult> Update([FromBody] MstGovTaxIDWriteReq? req)
    {
        var item = req?.Mst_GovTaxID ?? (req != null ? new MstGovTaxIDItemReq
        {
            GovTaxID = req.GovTaxID,
            NetworkID = req.NetworkID,
            GovTaxIDParent = req.GovTaxIDParent,
            ProvinceCode = req.ProvinceCode,
            DistrictCode = req.DistrictCode,
            GovTaxIDLevel = req.GovTaxIDLevel,
            GovTaxName = req.GovTaxName,
            Level = req.Level,
            Address = req.Address,
            ContactEmail = req.ContactEmail,
            ContactPhone = req.ContactPhone,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.GovTaxID?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovTaxID_CheckDB_GovTaxIDNotFound, Message = "Thiếu GovTaxID." });

        var entity = await db.MstGovTaxIDs.FirstOrDefaultAsync(x => x.GovTaxID == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovTaxID_CheckDB_GovTaxIDNotFound, Message = $"Không tìm thấy cơ quan thuế '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_GOVTAXID.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("GovTaxName", item?.GovTaxName) && item?.GovTaxName != null)
        {
            var name = item.GovTaxName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovTaxID_Get, Message = "GovTaxName không được rỗng." });
            entity.GovTaxName = name;
        }
        if (ShouldUpd("GovTaxIDParent", item?.GovTaxIDParent)) entity.GovTaxIDParent = item?.GovTaxIDParent?.Trim();
        if (ShouldUpd("ProvinceCode", item?.ProvinceCode)) entity.ProvinceCode = item?.ProvinceCode?.Trim();
        if (ShouldUpd("DistrictCode", item?.DistrictCode)) entity.DistrictCode = item?.DistrictCode?.Trim();
        if (ShouldUpd("GovTaxIDLevel", item?.GovTaxIDLevel) && item?.GovTaxIDLevel is > 0) entity.GovTaxIDLevel = item.GovTaxIDLevel.Value;
        if (ShouldUpd("Level", item?.Level)) entity.Level = item?.Level?.Trim();
        if (ShouldUpd("Address", item?.Address)) entity.Address = item?.Address?.Trim();
        if (ShouldUpd("ContactEmail", item?.ContactEmail)) entity.ContactEmail = item?.ContactEmail?.Trim();
        if (ShouldUpd("ContactPhone", item?.ContactPhone)) entity.ContactPhone = item?.ContactPhone?.Trim();
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive)) entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpd("NetworkID", item?.NetworkID) && !string.IsNullOrWhiteSpace(item?.NetworkID)) entity.NetworkID = item!.NetworkID!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Mst_GovTaxID = Project(entity) });
    }

    [HttpPost("/api/mst-gov-tax-id/delete"), HttpDelete("/api/mst-gov-tax-id/delete"),
     HttpPost("/Mst_GovTaxID/Delete"),
     HttpPost("/MstGovTaxID/WA_Mst_GovTaxID_Delete"), HttpPost("/MstGovTaxID/WA_RptSv_Mst_GovTaxID_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstGovTaxIDWriteReq? body = null, [FromQuery] string? govTaxID = null)
    {
        var code = (body?.GovTaxID ?? body?.Mst_GovTaxID?.GovTaxID ?? govTaxID)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovTaxID_CheckDB_GovTaxIDNotFound, Message = "Thiếu GovTaxID." });

        var entity = await db.MstGovTaxIDs.FirstOrDefaultAsync(x => x.GovTaxID == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_GovTaxID_CheckDB_GovTaxIDNotFound, Message = $"Không tìm thấy cơ quan thuế '{code}'." });

        db.MstGovTaxIDs.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, GovTaxID = code });
    }
}

public class MstGovTaxIDSearchReq
{
    public string? GovTaxID { get; set; }
    public string? NetworkID { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstGovTaxIDWriteReq
{
    public string? GovTaxID { get; set; }
    public string? NetworkID { get; set; }
    public string? GovTaxIDParent { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public int? GovTaxIDLevel { get; set; }
    public string? GovTaxName { get; set; }
    public string? Level { get; set; }
    public string? Address { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstGovTaxIDItemReq? Mst_GovTaxID { get; set; }
}

public class MstGovTaxIDItemReq
{
    public string? GovTaxID { get; set; }
    public string? NetworkID { get; set; }
    public string? GovTaxIDParent { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public int? GovTaxIDLevel { get; set; }
    public string? GovTaxName { get; set; }
    public string? Level { get; set; }
    public string? Address { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
