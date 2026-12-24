using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstCardTypeController.cs &amp; Mst_CardTypeController.cs — Mst_CardType
/// (WA_Mst_CardType_Get, WA_Mst_CardType_Create, WA_Mst_CardType_Update, WA_Mst_CardType_Delete,
/// Search, GetAllActive, GetByCardType, DeleteMultiple, Export, ExportTemplate).
/// </summary>
[Authorize]
public class MstCardTypeController(AppDbContext db) : ControllerBase
{

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
        return $"%{s}%";
    }

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }
    private static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";

    private static object ProjectCardType(MstCardTypeEntity x) => new
    {
        x.CardType, x.NetworkID, x.CardTypeName, x.Value, x.FlagActive, x.LogLUDTimeUTC, x.LogLUBy
    };

    private IQueryable<MstCardTypeEntity> ApplyCardTypeFilter(MstCardTypeSearchReq req)
    {
        var q = db.MstCardTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.CardType))
        {
            var ct = req.CardType.Trim();
            q = q.Where(x => x.CardType == ct);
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
                EF.Functions.Like(x.CardTypeName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CardTypeName, patRaw, "\\") ||
                EF.Functions.Like(x.CardType.ToLower(), pat, "\\"));
        }
        return q;
    }

    // =========================================================================
    // 1. WA_Mst_CardType_Get & Search / GetAllActive / GetByCardType
    // =========================================================================
    [HttpPost("/api/mst-card-type/get"), HttpGet("/api/mst-card-type/get"),
     HttpPost("/MstCardType/WA_Mst_CardType_Get")]
    public async Task<IActionResult> Get([FromBody] MstCardTypeSearchReq? body = null, [FromQuery] MstCardTypeSearchReq? query = null)
    {
        var req = body ?? query ?? new MstCardTypeSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyCardTypeFilter(req);
        var myCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Value).ThenBy(x => x.CardType)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCardTypeController.cs::WA_Mst_CardType_Get — Mst_CardType",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_CardType = rows.Select(ProjectCardType).ToList()
        });
    }

    [HttpGet("/api/mst-card-type/search"), HttpPost("/api/mst-card-type/search"),
     HttpGet("/Mst_CardType/Search"), HttpPost("/Mst_CardType/Search")]
    public async Task<IActionResult> Search([FromQuery] MstCardTypeSearchReq? query = null, [FromBody] MstCardTypeSearchReq? body = null)
    {
        var req = body ?? query ?? new MstCardTypeSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 10 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyCardTypeFilter(req);
        var itemCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.Value).ThenBy(x => x.CardType)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = itemCount == 0 ? 0 : (int)Math.Ceiling((double)itemCount / pageSize);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Mst_CardTypeController.cs::Search — Mst_CardType",
            Data = new
            {
                PageIndex = pageIndex,
                PageSize = pageSize,
                ItemCount = itemCount,
                PageCount = pageCount,
                DataList = rows.Select(ProjectCardType).ToList()
            }
        });
    }

    [HttpGet("/api/mst-card-type/get-all-active"), HttpPost("/api/mst-card-type/get-all-active"),
     HttpGet("/Mst_CardType/GetAllActive"), HttpPost("/Mst_CardType/GetAllActive")]
    public async Task<IActionResult> GetAllActive()
    {
        var rows = await db.MstCardTypes.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .OrderBy(x => x.Value).ThenBy(x => x.CardType)
            .ToListAsync();
        return Ok(new { Success = true, Data = rows.Select(ProjectCardType).ToList(), Lst_Mst_CardType = rows.Select(ProjectCardType).ToList() });
    }

    [HttpGet("/api/mst-card-type/by-code"), HttpGet("/api/mst-card-type/{cardType}"),
     HttpGet("/Mst_CardType/GetByCardType"), HttpPost("/Mst_CardType/GetByCardType")]
    public async Task<IActionResult> GetByCardType([FromQuery] string? CardType = null, [FromRoute(Name = "cardType")] string? routeCardType = null)
    {
        var code = (routeCardType ?? CardType ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidCardType, Message = "Thiếu CardType." });

        var entity = await db.MstCardTypes.AsNoTracking().FirstOrDefaultAsync(x => x.CardType == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_CheckDB_CardTypeNotFound, Message = $"Không tìm thấy hạng thẻ: {code}" });

        return Ok(new { Success = true, Data = ProjectCardType(entity) });
    }

    // =========================================================================
    // 2. WA_Mst_CardType_Create (MstCardTypeController.cs:21 → Master.Loyalty.cs:5738)
    // =========================================================================
    [HttpPost("/api/mst-card-type/create"), HttpPost("/MstCardType/WA_Mst_CardType_Create"), HttpPost("/Mst_CardType/Create")]
    public async Task<IActionResult> Create([FromBody] MstCardTypeSaveReq? req)
    {
        var item = req?.Mst_CardType ?? req;
        var cardType = (item?.CardType ?? "").Trim();
        if (string.IsNullOrWhiteSpace(cardType))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidCardType, Message = "Mã hạng thẻ (CardType) không được trống." });

        // Guard trùng PK (exact ==)
        if (await db.MstCardTypes.AnyAsync(x => x.CardType == cardType))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_CheckDB_CardTypeExist, Message = $"Hạng thẻ {cardType} đã tồn tại." });

        var name = (item?.CardTypeName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidCardTypeName, Message = "Tên hạng thẻ (CardTypeName) không được trống." });

        // Guard Master.Loyalty.cs:6031-6066: Value > 0 và không được trùng Value
        var val = item?.Value ?? 0;
        if (val <= 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidValue, Message = "Giá trị (Value) hạng thẻ phải > 0." });

        if (await db.MstCardTypes.AnyAsync(x => x.Value == val))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidValue, Message = $"Giá trị (Value={val}) đã tồn tại ở hạng thẻ khác." });

        var now = NowUtc();
        var actor = Actor(req?.WAUserCode ?? req?.Actor);
        var entity = new MstCardTypeEntity
        {
            CardType = cardType,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? "3253935000" : item!.NetworkID!.Trim(),
            CardTypeName = name,
            Value = val,
            FlagActive = "1",
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.MstCardTypes.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCardTypeController.cs::WA_Mst_CardType_Create — Mst_CardType",
            Data = ProjectCardType(entity)
        });
    }

    // =========================================================================
    // 3. WA_Mst_CardType_Update (MstCardTypeController.cs:93 → Master.Loyalty.cs:6100)
    //    Partial Update theo Ft_Cols_Upd và chống wipe cột khi Ft_Cols_Upd không truyền
    // =========================================================================
    [HttpPost("/api/mst-card-type/update"), HttpPut("/api/mst-card-type/update"),
     HttpPost("/MstCardType/WA_Mst_CardType_Update"), HttpPost("/Mst_CardType/Update")]
    public async Task<IActionResult> Update([FromBody] MstCardTypeSaveReq? req)
    {
        var item = req?.Mst_CardType ?? req;
        var cardType = (item?.CardType ?? "").Trim();
        if (string.IsNullOrWhiteSpace(cardType))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidCardType, Message = "Thiếu CardType." });

        var entity = await db.MstCardTypes.FirstOrDefaultAsync(x => x.CardType == cardType);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_CheckDB_CardTypeNotFound, Message = $"Không tìm thấy hạng thẻ: {cardType}" });

        var colsUpd = (req?.Ft_Cols_Upd ?? "").Trim().ToUpperInvariant();
        var hasColFilter = !string.IsNullOrEmpty(colsUpd);

        bool updName = hasColFilter ? colsUpd.Contains("MST_CARDTYPE.CARDTYPENAME") : item?.CardTypeName != null;
        bool updValue = hasColFilter ? colsUpd.Contains("MST_CARDTYPE.VALUE") : item?.Value != null;
        bool updFlag = hasColFilter ? colsUpd.Contains("MST_CARDTYPE.FLAGACTIVE") : item?.FlagActive != null;

        if (updName)
        {
            var newName = (item?.CardTypeName ?? "").Trim();
            if (string.IsNullOrWhiteSpace(newName))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidCardTypeName, Message = "Tên hạng thẻ không được trống." });
            entity.CardTypeName = newName;
        }
        if (updValue && item?.Value != null)
        {
            var newVal = item.Value.Value;
            if (newVal <= 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidValue, Message = "Giá trị (Value) hạng thẻ phải > 0." });
            if (await db.MstCardTypes.AnyAsync(x => x.CardType != entity.CardType && x.Value == newVal))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidValue, Message = $"Giá trị (Value={newVal}) đã tồn tại ở hạng thẻ khác." });
            entity.Value = newVal;
        }
        if (updFlag && item?.FlagActive != null)
        {
            entity.FlagActive = NormFlag(item.FlagActive, entity.FlagActive);
        }
        if (item?.NetworkID != null && !hasColFilter)
        {
            entity.NetworkID = item.NetworkID.Trim();
        }

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? req?.Actor);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCardTypeController.cs::WA_Mst_CardType_Update — Mst_CardType",
            Data = ProjectCardType(entity)
        });
    }

    // =========================================================================
    // 4. WA_Mst_CardType_Delete & DeleteMultiple (MstCardTypeController.cs:166 → Master.Loyalty.cs:6428)
    // =========================================================================
    [HttpPost("/api/mst-card-type/delete"), HttpDelete("/api/mst-card-type/delete"),
     HttpDelete("/api/mst-card-type/{cardType}"),
     HttpPost("/MstCardType/WA_Mst_CardType_Delete"), HttpPost("/Mst_CardType/Delete")]
    public async Task<IActionResult> Delete([FromBody] MstCardTypeDeleteReq? body = null, [FromRoute(Name = "cardType")] string? routeCardType = null, [FromQuery] string? CardType = null)
    {
        var code = (routeCardType ?? body?.CardType ?? body?.Mst_CardType?.CardType ?? CardType ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidCardType, Message = "invalid_CartType" });

        var entity = await db.MstCardTypes.FirstOrDefaultAsync(x => x.CardType == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_CheckDB_CardTypeNotFound, Message = $"Không tìm thấy hạng thẻ: {code}" });

        db.MstCardTypes.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, DeletedCardType = entity.CardType });
    }

    [HttpPost("/api/mst-card-type/delete-multiple"), HttpPost("/Mst_CardType/DeleteMultiple")]
    public async Task<IActionResult> DeleteMultiple([FromBody] List<MstCardTypeDeleteReq>? items)
    {
        if (items == null || items.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_Create_InvalidCardType, Message = "Danh sách xóa trống." });

        var codes = items.Select(x => (x.CardType ?? "").Trim()).Where(x => x.Length > 0).Distinct().ToList();
        var entities = await db.MstCardTypes.Where(x => codes.Contains(x.CardType)).ToListAsync();
        if (entities.Count != codes.Count)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_CheckDB_CardTypeNotFound, Message = "Một hoặc nhiều hạng thẻ không tồn tại." });

        db.MstCardTypes.RemoveRange(entities);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, DeletedCount = entities.Count });
    }

    [HttpGet("/api/mst-card-type/export"), HttpGet("/Mst_CardType/Export")]
    public async Task<IActionResult> Export([FromQuery] MstCardTypeSearchReq query)
    {
        var rows = await ApplyCardTypeFilter(query).OrderBy(x => x.Value).ThenBy(x => x.CardType).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("CardType,CardTypeName,Value,FlagActive,NetworkID,LogLUDTimeUTC");
        foreach (var r in rows)
            sb.AppendLine(string.Join(",", Csv(r.CardType), Csv(r.CardTypeName), r.Value, Csv(r.FlagActive), Csv(r.NetworkID), Csv(r.LogLUDTimeUTC)));
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "Mst_CardType.csv");
    }

    [HttpGet("/api/mst-card-type/export-template"), HttpGet("/Mst_CardType/ExportTemplate")]
    public IActionResult ExportTemplate()
    {
        var sb = new StringBuilder();
        sb.AppendLine("CardType,CardTypeName,Value");
        sb.AppendLine("\"DIAMOND\",\"Kim cuong\",40");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "Mst_CardType_Template.csv");
    }

    private static string NormFlag(string? v, string fallback)
    {
        if (string.IsNullOrWhiteSpace(v)) return fallback;
        var s = v.Trim().ToLowerInvariant();
        return (s == "1" || s == "true" || s == "y" || s == "yes") ? "1" : "0";
    }
}

public class MstCardTypeSearchReq
{
    public string? CardType { get; set; }
    public string? NetworkID { get; set; }
    public string? KeyWord { get; set; }
    public string? FlagActive { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 10;
}

public class MstCardTypeItemReq
{
    public string? CardType { get; set; }
    public string? NetworkID { get; set; }
    public string? CardTypeName { get; set; }
    public double? Value { get; set; }
    public string? FlagActive { get; set; }
}

public class MstCardTypeSaveReq : MstCardTypeItemReq
{
    public string? WAUserCode { get; set; }
    public string? Actor { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstCardTypeItemReq? Mst_CardType { get; set; }
}

public class MstCardTypeDeleteReq
{
    public string? CardType { get; set; }
    public MstCardTypeItemReq? Mst_CardType { get; set; }
}
