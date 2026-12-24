using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// REST CRUD chuẩn hóa /api/v1/master/* cho các danh mục hạ tầng &amp; thuế:
/// - /api/v1/master/gov-tax-id (MstGovTaxID — Cơ quan thuế / Mã cơ quan thuế)
/// - /api/v1/master/inventory-blocks (MstInventoryBlock — Khối tồn kho / Block kho thưởng)
/// - /api/v1/master/nnt-types (MstNNTType — Loại hình người nộp thuế / doanh nghiệp)
/// Dùng chung các DbSet hiện có trong AppDbContext (không tạo bảng trùng lặp).
/// </summary>
[ApiController]
[Route("api/v1/master")]
[Produces("application/json")]
[Authorize]
public sealed class MasterV1Controller(AppDbContext db) : ControllerBase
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

    private static object ProjectGovTaxId(MstGovTaxIDEntity x) => new
    {
        id = x.GovTaxID,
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

    private static object ProjectInventoryBlock(MstInventoryBlockEntity x) => new
    {
        id = x.InvBlockCode,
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

    private static object ProjectNntType(MstNNTTypeEntity x) => new
    {
        id = x.NNTType,
        x.NNTType,
        x.NNTTypeName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // =========================================================================
    // 1. /api/v1/master/gov-tax-id (MstGovTaxID)
    // =========================================================================

    [HttpGet("gov-tax-id")]
    public async Task<IActionResult> ListGovTaxIds(
        [FromQuery] string? q = null,
        [FromQuery] string? search = null,
        [FromQuery] string? keyword = null,
        [FromQuery] string? provinceCode = null,
        [FromQuery] string? flagActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var term = !string.IsNullOrWhiteSpace(q) ? q : (!string.IsNullOrWhiteSpace(search) ? search : keyword);
        var query = db.MstGovTaxIDs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var pc = provinceCode.Trim();
            query = query.Where(x => x.ProvinceCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            query = query.Where(x => x.FlagActive == fa);
        }
        if (!string.IsNullOrWhiteSpace(term))
        {
            var pat = LikePat(term);
            var patRaw = $"%{term.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            query = query.Where(x =>
                EF.Functions.Like(x.GovTaxID.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.GovTaxName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.GovTaxName, patRaw, "\\") ||
                (x.Address != null && EF.Functions.Like(x.Address.ToLower(), pat, "\\")));
        }

        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 200);
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(x => x.GovTaxIDLevel)
            .ThenBy(x => x.GovTaxID)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .AsNoTracking().ToListAsync(ct);

        return Ok(new
        {
            success = true,
            items = rows.Select(ProjectGovTaxId).ToList(),
            total,
            page = safePage,
            pageSize = safeSize
        });
    }

    [HttpGet("gov-tax-id/{id}")]
    public async Task<IActionResult> GetGovTaxId(string id, CancellationToken ct = default)
    {
        var key = id.Trim();
        var entity = await db.MstGovTaxIDs.AsNoTracking().FirstOrDefaultAsync(x => x.GovTaxID == key, ct);
        if (entity is null)
            return NotFound(new { success = false, message = $"Không tìm thấy cơ quan thuế '{key}'." });

        return Ok(new { success = true, item = ProjectGovTaxId(entity) });
    }

    [HttpPost("gov-tax-id")]
    public async Task<IActionResult> CreateGovTaxId([FromBody] MasterGovTaxIdDto? req, CancellationToken ct = default)
    {
        if (req is null)
            return BadRequest(new { success = false, message = "Thiếu dữ liệu cơ quan thuế." });

        var code = (req.GovTaxID ?? req.Code ?? "").Trim();
        var name = (req.GovTaxName ?? req.Name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return BadRequest(new { success = false, message = "Cần nhập đủ GovTaxID và GovTaxName." });

        if (await db.MstGovTaxIDs.AnyAsync(x => x.GovTaxID == code, ct))
            return Conflict(new { success = false, message = $"Mã cơ quan thuế '{code}' đã tồn tại." });

        var parentCode = string.IsNullOrWhiteSpace(req.GovTaxIDParent) ? "10000" : req.GovTaxIDParent.Trim();
        var buCode = $"{parentCode}.{code}";
        var entity = new MstGovTaxIDEntity
        {
            GovTaxID = code,
            NetworkID = string.IsNullOrWhiteSpace(req.NetworkID) ? "3253935000" : req.NetworkID.Trim(),
            GovTaxIDParent = parentCode,
            GovTaxIDBUCode = buCode,
            GovTaxIDBUPattern = $"{buCode}%",
            ProvinceCode = req.ProvinceCode?.Trim(),
            DistrictCode = req.DistrictCode?.Trim(),
            GovTaxIDLevel = req.GovTaxIDLevel is > 0 ? req.GovTaxIDLevel.Value : 2,
            GovTaxName = name,
            Level = string.IsNullOrWhiteSpace(req.Level) ? "Chi cục Thuế" : req.Level.Trim(),
            Address = req.Address?.Trim(),
            ContactEmail = req.ContactEmail?.Trim(),
            ContactPhone = req.ContactPhone?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(req.FlagActive) ? "1" : req.FlagActive.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req.LogLUBy ?? User?.Identity?.Name)
        };

        db.MstGovTaxIDs.Add(entity);
        await db.SaveChangesAsync(ct);

        return Created($"/api/v1/master/gov-tax-id/{Uri.EscapeDataString(entity.GovTaxID)}", new
        {
            success = true,
            item = ProjectGovTaxId(entity)
        });
    }

    [HttpPut("gov-tax-id/{id}")]
    public async Task<IActionResult> UpdateGovTaxId(string id, [FromBody] MasterGovTaxIdDto? req, CancellationToken ct = default)
    {
        if (req is null)
            return BadRequest(new { success = false, message = "Thiếu dữ liệu cập nhật." });

        var key = id.Trim();
        var entity = await db.MstGovTaxIDs.FirstOrDefaultAsync(x => x.GovTaxID == key, ct);
        if (entity is null)
            return NotFound(new { success = false, message = $"Không tìm thấy cơ quan thuế '{key}'." });

        var newName = req.GovTaxName ?? req.Name;
        if (newName is not null)
        {
            if (string.IsNullOrWhiteSpace(newName))
                return BadRequest(new { success = false, message = "GovTaxName không được để trống." });
            entity.GovTaxName = newName.Trim();
        }
        if (req.GovTaxIDParent is not null)
        {
            entity.GovTaxIDParent = req.GovTaxIDParent.Trim();
            entity.GovTaxIDBUCode = $"{entity.GovTaxIDParent}.{entity.GovTaxID}";
            entity.GovTaxIDBUPattern = $"{entity.GovTaxIDBUCode}%";
        }
        if (req.NetworkID is not null && !string.IsNullOrWhiteSpace(req.NetworkID)) entity.NetworkID = req.NetworkID.Trim();
        if (req.ProvinceCode is not null) entity.ProvinceCode = req.ProvinceCode.Trim();
        if (req.DistrictCode is not null) entity.DistrictCode = req.DistrictCode.Trim();
        if (req.GovTaxIDLevel is > 0) entity.GovTaxIDLevel = req.GovTaxIDLevel.Value;
        if (req.Level is not null) entity.Level = req.Level.Trim();
        if (req.Address is not null) entity.Address = req.Address.Trim();
        if (req.ContactEmail is not null) entity.ContactEmail = req.ContactEmail.Trim();
        if (req.ContactPhone is not null) entity.ContactPhone = req.ContactPhone.Trim();
        if (!string.IsNullOrWhiteSpace(req.FlagActive)) entity.FlagActive = req.FlagActive.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req.LogLUBy ?? User?.Identity?.Name);
        await db.SaveChangesAsync(ct);

        return Ok(new { success = true, item = ProjectGovTaxId(entity) });
    }

    [HttpDelete("gov-tax-id/{id}")]
    public async Task<IActionResult> DeleteGovTaxId(string id, CancellationToken ct = default)
    {
        var key = id.Trim();
        var entity = await db.MstGovTaxIDs.FirstOrDefaultAsync(x => x.GovTaxID == key, ct);
        if (entity is null)
            return NotFound(new { success = false, message = $"Không tìm thấy cơ quan thuế '{key}'." });

        db.MstGovTaxIDs.Remove(entity);
        await db.SaveChangesAsync(ct);
        return Ok(new { success = true, deletedId = key });
    }

    // =========================================================================
    // 2. /api/v1/master/inventory-blocks (MstInventoryBlock)
    // =========================================================================

    [HttpGet("inventory-blocks")]
    public async Task<IActionResult> ListInventoryBlocks(
        [FromQuery] string? q = null,
        [FromQuery] string? search = null,
        [FromQuery] string? keyword = null,
        [FromQuery] string? shelfCode = null,
        [FromQuery] string? flagActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var term = !string.IsNullOrWhiteSpace(q) ? q : (!string.IsNullOrWhiteSpace(search) ? search : keyword);
        var query = db.MstInventoryBlocks.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(shelfCode))
        {
            var sc = shelfCode.Trim();
            query = query.Where(x => x.ShelfCode == sc);
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            query = query.Where(x => x.FlagActive == fa);
        }
        if (!string.IsNullOrWhiteSpace(term))
        {
            var pat = LikePat(term);
            var patRaw = $"%{term.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            query = query.Where(x =>
                EF.Functions.Like(x.InvBlockCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ShelfCode.ToLower(), pat, "\\") ||
                (x.InvBlockDesc != null && (EF.Functions.Like(x.InvBlockDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.InvBlockDesc, patRaw, "\\"))));
        }

        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 200);
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(x => x.ShelfCode)
            .ThenBy(x => x.InvBlockCode)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .AsNoTracking().ToListAsync(ct);

        return Ok(new
        {
            success = true,
            items = rows.Select(ProjectInventoryBlock).ToList(),
            total,
            page = safePage,
            pageSize = safeSize
        });
    }

    [HttpGet("inventory-blocks/{id}")]
    public async Task<IActionResult> GetInventoryBlock(string id, CancellationToken ct = default)
    {
        var key = id.Trim();
        var entity = await db.MstInventoryBlocks.AsNoTracking().FirstOrDefaultAsync(x => x.InvBlockCode == key, ct);
        if (entity is null)
            return NotFound(new { success = false, message = $"Không tìm thấy khối kho '{key}'." });

        return Ok(new { success = true, item = ProjectInventoryBlock(entity) });
    }

    [HttpPost("inventory-blocks")]
    public async Task<IActionResult> CreateInventoryBlock([FromBody] MasterInventoryBlockDto? req, CancellationToken ct = default)
    {
        if (req is null)
            return BadRequest(new { success = false, message = "Thiếu dữ liệu khối tồn kho." });

        var code = (req.InvBlockCode ?? req.Code ?? "").Trim();
        var shelf = (req.ShelfCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(shelf))
            return BadRequest(new { success = false, message = "Cần nhập đủ InvBlockCode và ShelfCode." });

        if (await db.MstInventoryBlocks.AnyAsync(x => x.InvBlockCode == code, ct))
            return Conflict(new { success = false, message = $"Mã khối kho '{code}' đã tồn tại." });

        var entity = new MstInventoryBlockEntity
        {
            InvBlockCode = code,
            ShelfCode = shelf,
            NetworkID = string.IsNullOrWhiteSpace(req.NetworkID) ? "3253935000" : req.NetworkID.Trim(),
            InvBlockDesc = (req.InvBlockDesc ?? req.Name)?.Trim(),
            Length = req.Length ?? 0,
            Width = req.Width ?? 0,
            Height = req.Height ?? 0,
            FlagActive = string.IsNullOrWhiteSpace(req.FlagActive) ? "1" : req.FlagActive.Trim(),
            Remark = req.Remark?.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req.LogLUBy ?? User?.Identity?.Name)
        };

        db.MstInventoryBlocks.Add(entity);
        await db.SaveChangesAsync(ct);

        return Created($"/api/v1/master/inventory-blocks/{Uri.EscapeDataString(entity.InvBlockCode)}", new
        {
            success = true,
            item = ProjectInventoryBlock(entity)
        });
    }

    [HttpPut("inventory-blocks/{id}")]
    public async Task<IActionResult> UpdateInventoryBlock(string id, [FromBody] MasterInventoryBlockDto? req, CancellationToken ct = default)
    {
        if (req is null)
            return BadRequest(new { success = false, message = "Thiếu dữ liệu cập nhật." });

        var key = id.Trim();
        var entity = await db.MstInventoryBlocks.FirstOrDefaultAsync(x => x.InvBlockCode == key, ct);
        if (entity is null)
            return NotFound(new { success = false, message = $"Không tìm thấy khối kho '{key}'." });

        if (!string.IsNullOrWhiteSpace(req.ShelfCode)) entity.ShelfCode = req.ShelfCode.Trim();
        if (!string.IsNullOrWhiteSpace(req.NetworkID)) entity.NetworkID = req.NetworkID.Trim();
        var desc = req.InvBlockDesc ?? req.Name;
        if (desc is not null) entity.InvBlockDesc = desc.Trim();
        if (req.Length.HasValue) entity.Length = req.Length.Value;
        if (req.Width.HasValue) entity.Width = req.Width.Value;
        if (req.Height.HasValue) entity.Height = req.Height.Value;
        if (req.Remark is not null) entity.Remark = req.Remark.Trim();
        if (!string.IsNullOrWhiteSpace(req.FlagActive)) entity.FlagActive = req.FlagActive.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req.LogLUBy ?? User?.Identity?.Name);
        await db.SaveChangesAsync(ct);

        return Ok(new { success = true, item = ProjectInventoryBlock(entity) });
    }

    [HttpDelete("inventory-blocks/{id}")]
    public async Task<IActionResult> DeleteInventoryBlock(string id, CancellationToken ct = default)
    {
        var key = id.Trim();
        var entity = await db.MstInventoryBlocks.FirstOrDefaultAsync(x => x.InvBlockCode == key, ct);
        if (entity is null)
            return NotFound(new { success = false, message = $"Không tìm thấy khối kho '{key}'." });

        db.MstInventoryBlocks.Remove(entity);
        await db.SaveChangesAsync(ct);
        return Ok(new { success = true, deletedId = key });
    }

    // =========================================================================
    // 3. /api/v1/master/nnt-types (MstNNTType)
    // =========================================================================

    [HttpGet("nnt-types")]
    public async Task<IActionResult> ListNntTypes(
        [FromQuery] string? q = null,
        [FromQuery] string? search = null,
        [FromQuery] string? keyword = null,
        [FromQuery] string? flagActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var term = !string.IsNullOrWhiteSpace(q) ? q : (!string.IsNullOrWhiteSpace(search) ? search : keyword);
        var query = db.MstNNTTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            query = query.Where(x => x.FlagActive == fa);
        }
        if (!string.IsNullOrWhiteSpace(term))
        {
            var pat = LikePat(term);
            var patRaw = $"%{term.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            query = query.Where(x =>
                EF.Functions.Like(x.NNTType.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.NNTTypeName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.NNTTypeName, patRaw, "\\"));
        }

        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 200);
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(x => x.NNTType)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .AsNoTracking().ToListAsync(ct);

        return Ok(new
        {
            success = true,
            items = rows.Select(ProjectNntType).ToList(),
            total,
            page = safePage,
            pageSize = safeSize
        });
    }

    [HttpGet("nnt-types/{id}")]
    public async Task<IActionResult> GetNntType(string id, CancellationToken ct = default)
    {
        var key = id.Trim();
        var entity = await db.MstNNTTypes.AsNoTracking().FirstOrDefaultAsync(x => x.NNTType == key, ct);
        if (entity is null)
            return NotFound(new { success = false, message = $"Không tìm thấy loại hình NNT '{key}'." });

        return Ok(new { success = true, item = ProjectNntType(entity) });
    }

    [HttpPost("nnt-types")]
    public async Task<IActionResult> CreateNntType([FromBody] MasterNntTypeDto? req, CancellationToken ct = default)
    {
        if (req is null)
            return BadRequest(new { success = false, message = "Thiếu dữ liệu loại hình NNT." });

        var code = (req.NNTType ?? req.Code ?? "").Trim();
        var name = (req.NNTTypeName ?? req.Name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return BadRequest(new { success = false, message = "Cần nhập đủ NNTType và NNTTypeName." });

        if (await db.MstNNTTypes.AnyAsync(x => x.NNTType == code, ct))
            return Conflict(new { success = false, message = $"Loại hình NNT '{code}' đã tồn tại." });

        var entity = new MstNNTTypeEntity
        {
            NNTType = code,
            NNTTypeName = name,
            FlagActive = string.IsNullOrWhiteSpace(req.FlagActive) ? "1" : req.FlagActive.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req.LogLUBy ?? User?.Identity?.Name)
        };

        db.MstNNTTypes.Add(entity);
        await db.SaveChangesAsync(ct);

        return Created($"/api/v1/master/nnt-types/{Uri.EscapeDataString(entity.NNTType)}", new
        {
            success = true,
            item = ProjectNntType(entity)
        });
    }

    [HttpPut("nnt-types/{id}")]
    public async Task<IActionResult> UpdateNntType(string id, [FromBody] MasterNntTypeDto? req, CancellationToken ct = default)
    {
        if (req is null)
            return BadRequest(new { success = false, message = "Thiếu dữ liệu cập nhật." });

        var key = id.Trim();
        var entity = await db.MstNNTTypes.FirstOrDefaultAsync(x => x.NNTType == key, ct);
        if (entity is null)
            return NotFound(new { success = false, message = $"Không tìm thấy loại hình NNT '{key}'." });

        var newName = req.NNTTypeName ?? req.Name;
        if (newName is not null)
        {
            if (string.IsNullOrWhiteSpace(newName))
                return BadRequest(new { success = false, message = "NNTTypeName không được để trống." });
            entity.NNTTypeName = newName.Trim();
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive)) entity.FlagActive = req.FlagActive.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req.LogLUBy ?? User?.Identity?.Name);
        await db.SaveChangesAsync(ct);

        return Ok(new { success = true, item = ProjectNntType(entity) });
    }

    [HttpDelete("nnt-types/{id}")]
    public async Task<IActionResult> DeleteNntType(string id, CancellationToken ct = default)
    {
        var key = id.Trim();
        var entity = await db.MstNNTTypes.FirstOrDefaultAsync(x => x.NNTType == key, ct);
        if (entity is null)
            return NotFound(new { success = false, message = $"Không tìm thấy loại hình NNT '{key}'." });

        db.MstNNTTypes.Remove(entity);
        await db.SaveChangesAsync(ct);
        return Ok(new { success = true, deletedId = key });
    }
}

public sealed class MasterGovTaxIdDto
{
    public string? GovTaxID { get; set; }
    public string? Code { get; set; }
    public string? NetworkID { get; set; }
    public string? GovTaxIDParent { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public int? GovTaxIDLevel { get; set; }
    public string? GovTaxName { get; set; }
    public string? Name { get; set; }
    public string? Level { get; set; }
    public string? Address { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}

public sealed class MasterInventoryBlockDto
{
    public string? InvBlockCode { get; set; }
    public string? Code { get; set; }
    public string? ShelfCode { get; set; }
    public string? NetworkID { get; set; }
    public string? InvBlockDesc { get; set; }
    public string? Name { get; set; }
    public double? Length { get; set; }
    public double? Width { get; set; }
    public double? Height { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}

public sealed class MasterNntTypeDto
{
    public string? NNTType { get; set; }
    public string? Code { get; set; }
    public string? NNTTypeName { get; set; }
    public string? Name { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
