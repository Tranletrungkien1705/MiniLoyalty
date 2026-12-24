using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// Port 1:1 MstInventoryBlockController.cs — Mst_InventoryBlock (Kho kệ quà tặng &amp; ấn phẩm Loyalty).
/// </summary>
[Authorize]
public class MstInventoryBlockController(AppDbContext db) : ControllerBase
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

    private static object Project(MstInventoryBlockEntity x) => new
    {
        x.InvBlockCode,
        x.ShelfCode,
        x.NetworkID,
        x.InvBlockDesc,
        x.Length,
        x.Width,
        x.Height,
        VolumeCm3 = Math.Round(x.Length * x.Width * x.Height, 2),
        x.FlagActive,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    [HttpGet("/api/mst-inventory-block/get"), HttpPost("/api/mst-inventory-block/get"),
     HttpGet("/Mst_InventoryBlock/Search"), HttpPost("/Mst_InventoryBlock/Search"),
     HttpGet("/Mst_InventoryBlock/GetAllActive"), HttpPost("/Mst_InventoryBlock/GetAllActive"),
     HttpPost("/MstInventoryBlock/WA_Mst_InventoryBlock_Get")]
    public async Task<IActionResult> Get([FromBody] MstInventoryBlockSearchReq? body = null, [FromQuery] MstInventoryBlockSearchReq? query = null)
    {
        var req = body ?? query ?? new MstInventoryBlockSearchReq();
        var q = db.MstInventoryBlocks.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.InvBlockCode))
        {
            var code = req.InvBlockCode.Trim();
            q = q.Where(x => x.InvBlockCode == code);
        }
        if (!string.IsNullOrWhiteSpace(req.ShelfCode))
        {
            var sc = req.ShelfCode.Trim();
            q = q.Where(x => x.ShelfCode == sc);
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
                EF.Functions.Like(x.InvBlockCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ShelfCode.ToLower(), pat, "\\") ||
                (x.InvBlockDesc != null && (EF.Functions.Like(x.InvBlockDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.InvBlockDesc, patRaw, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.ShelfCode).ThenBy(x => x.InvBlockCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_InventoryBlock = projected,
            Data = new { Lst_Mst_InventoryBlock = projected, Total = myCount }
        });
    }

    [HttpPost("/api/mst-inventory-block/create"), HttpPost("/Mst_InventoryBlock/Create"),
     HttpPost("/MstInventoryBlock/WA_Mst_InventoryBlock_Create")]
    public async Task<IActionResult> Create([FromBody] MstInventoryBlockWriteReq? req)
    {
        var item = req?.Mst_InventoryBlock ?? (req != null ? new MstInventoryBlockItemReq
        {
            InvBlockCode = req.InvBlockCode,
            ShelfCode = req.ShelfCode,
            NetworkID = req.NetworkID,
            InvBlockDesc = req.InvBlockDesc,
            Length = req.Length,
            Width = req.Width,
            Height = req.Height,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.InvBlockCode?.Trim() ?? "";
        var shelf = item?.ShelfCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(shelf))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_InventoryBlock_Get, Message = "Thiếu InvBlockCode hoặc ShelfCode." });

        if (await db.MstInventoryBlocks.AnyAsync(x => x.InvBlockCode == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Mst_InventoryBlock_CheckDB_InvBlockCodeExist, Message = $"Ô kho '{code}' đã tồn tại." });

        var entity = new MstInventoryBlockEntity
        {
            InvBlockCode = code,
            ShelfCode = shelf,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            InvBlockDesc = item?.InvBlockDesc?.Trim(),
            Length = item?.Length ?? 0,
            Width = item?.Width ?? 0,
            Height = item?.Height ?? 0,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            Remark = item?.Remark?.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstInventoryBlocks.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Mst_InventoryBlock = Project(entity) });
    }

    [HttpPost("/api/mst-inventory-block/update"), HttpPut("/api/mst-inventory-block/update"),
     HttpPost("/Mst_InventoryBlock/Update"), HttpPut("/Mst_InventoryBlock/Update"),
     HttpPost("/MstInventoryBlock/WA_Mst_InventoryBlock_Update")]
    public async Task<IActionResult> Update([FromBody] MstInventoryBlockWriteReq? req)
    {
        var item = req?.Mst_InventoryBlock ?? (req != null ? new MstInventoryBlockItemReq
        {
            InvBlockCode = req.InvBlockCode,
            ShelfCode = req.ShelfCode,
            NetworkID = req.NetworkID,
            InvBlockDesc = req.InvBlockDesc,
            Length = req.Length,
            Width = req.Width,
            Height = req.Height,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.InvBlockCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_InventoryBlock_CheckDB_InvBlockCodeNotFound, Message = "Thiếu InvBlockCode." });

        var entity = await db.MstInventoryBlocks.FirstOrDefaultAsync(x => x.InvBlockCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_InventoryBlock_CheckDB_InvBlockCodeNotFound, Message = $"Không tìm thấy ô kho '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_INVENTORYBLOCK.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("ShelfCode", item?.ShelfCode) && !string.IsNullOrWhiteSpace(item?.ShelfCode))
            entity.ShelfCode = item!.ShelfCode!.Trim();
        if (ShouldUpd("InvBlockDesc", item?.InvBlockDesc)) entity.InvBlockDesc = item?.InvBlockDesc?.Trim();
        if (ShouldUpd("Length", item?.Length) && item?.Length != null) entity.Length = item.Length.Value;
        if (ShouldUpd("Width", item?.Width) && item?.Width != null) entity.Width = item.Width.Value;
        if (ShouldUpd("Height", item?.Height) && item?.Height != null) entity.Height = item.Height.Value;
        if (ShouldUpd("Remark", item?.Remark)) entity.Remark = item?.Remark?.Trim();
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive)) entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpd("NetworkID", item?.NetworkID) && !string.IsNullOrWhiteSpace(item?.NetworkID)) entity.NetworkID = item!.NetworkID!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Mst_InventoryBlock = Project(entity) });
    }

    [HttpPost("/api/mst-inventory-block/delete"), HttpDelete("/api/mst-inventory-block/delete"),
     HttpPost("/Mst_InventoryBlock/Delete"),
     HttpPost("/MstInventoryBlock/WA_Mst_InventoryBlock_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstInventoryBlockWriteReq? body = null, [FromQuery] string? invBlockCode = null)
    {
        var code = (body?.InvBlockCode ?? body?.Mst_InventoryBlock?.InvBlockCode ?? invBlockCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_InventoryBlock_CheckDB_InvBlockCodeNotFound, Message = "Thiếu InvBlockCode." });

        var entity = await db.MstInventoryBlocks.FirstOrDefaultAsync(x => x.InvBlockCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_InventoryBlock_CheckDB_InvBlockCodeNotFound, Message = $"Không tìm thấy ô kho '{code}'." });

        db.MstInventoryBlocks.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, InvBlockCode = code });
    }
}

public class MstInventoryBlockSearchReq
{
    public string? InvBlockCode { get; set; }
    public string? ShelfCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstInventoryBlockWriteReq
{
    public string? InvBlockCode { get; set; }
    public string? ShelfCode { get; set; }
    public string? NetworkID { get; set; }
    public string? InvBlockDesc { get; set; }
    public double? Length { get; set; }
    public double? Width { get; set; }
    public double? Height { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstInventoryBlockItemReq? Mst_InventoryBlock { get; set; }
}

public class MstInventoryBlockItemReq
{
    public string? InvBlockCode { get; set; }
    public string? ShelfCode { get; set; }
    public string? NetworkID { get; set; }
    public string? InvBlockDesc { get; set; }
    public double? Length { get; set; }
    public double? Width { get; set; }
    public double? Height { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}
