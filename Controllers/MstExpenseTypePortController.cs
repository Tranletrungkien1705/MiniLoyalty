using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstExpenseTypeController.cs &amp; Master.Loyalty.cs:8933-9020 — Mst_ExpenseType
/// (WA_Mst_ExpenseType_Get + CRUD &amp; partial PUT anti-wipe).
/// </summary>
[Authorize]
public class MstExpenseTypeController(AppDbContext db) : ControllerBase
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

    private static object Project(MstExpenseTypeEntity x) => new
    {
        x.ExpenseType,
        x.NetworkID,
        x.ExpenseTypeName,
        x.FlagActive,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_ExpenseType_Get (Master.Loyalty.cs:8933)
    [HttpGet("/api/mst-expense-type/get"), HttpPost("/api/mst-expense-type/get"),
     HttpGet("/Mst_ExpenseType/Search"), HttpPost("/Mst_ExpenseType/Search"),
     HttpGet("/Mst_ExpenseType/GetAllActive"), HttpPost("/Mst_ExpenseType/GetAllActive"),
     HttpGet("/Mst_ExpenseType/GetByExpenseType"), HttpPost("/Mst_ExpenseType/GetByExpenseType"),
     HttpPost("/MstExpenseType/WA_Mst_ExpenseType_Get")]
    public async Task<IActionResult> Get([FromBody] MstExpenseTypeSearchReq? body = null, [FromQuery] MstExpenseTypeSearchReq? query = null)
    {
        var req = body ?? query ?? new MstExpenseTypeSearchReq();
        var q = db.MstExpenseTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.ExpenseType))
        {
            var et = req.ExpenseType.Trim();
            q = q.Where(x => x.ExpenseType == et);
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
                EF.Functions.Like(x.ExpenseType.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ExpenseTypeName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ExpenseTypeName, patRaw, "\\") ||
                (x.Remark != null && (EF.Functions.Like(x.Remark.ToLower(), pat, "\\") || EF.Functions.Like(x.Remark, patRaw, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.ExpenseType)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstExpenseTypeController.cs::WA_Mst_ExpenseType_Get — Mst_ExpenseType",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_ExpenseType = projected,
            Data = new { Lst_Mst_ExpenseType = projected, Total = myCount }
        });
    }

    // 2. Create
    [HttpPost("/api/mst-expense-type/create"), HttpPost("/Mst_ExpenseType/Create")]
    public async Task<IActionResult> Create([FromBody] MstExpenseTypeWriteReq? req)
    {
        var item = req?.Mst_ExpenseType ?? (req != null ? new MstExpenseTypeItemReq
        {
            ExpenseType = req.ExpenseType,
            NetworkID = req.NetworkID,
            ExpenseTypeName = req.ExpenseTypeName,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.ExpenseType?.Trim() ?? "";
        var name = item?.ExpenseTypeName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ExpenseType_Get, Message = "Thiếu ExpenseType hoặc ExpenseTypeName." });

        if (await db.MstExpenseTypes.AnyAsync(x => x.ExpenseType == code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ExpenseType_CheckDB_ExpenseTypeExist, Message = $"Đối tượng '{code}' đã tồn tại." });

        var entity = new MstExpenseTypeEntity
        {
            ExpenseType = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            ExpenseTypeName = name,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            Remark = item?.Remark?.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.MstExpenseTypes.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstExpenseTypeController.cs::Create — Mst_ExpenseType",
            Mst_ExpenseType = Project(entity)
        });
    }

    // 3. Partial PUT Update (Ft_Cols_Upd)
    [HttpPost("/api/mst-expense-type/update"), HttpPut("/api/mst-expense-type/update"),
     HttpPost("/Mst_ExpenseType/Update"), HttpPut("/Mst_ExpenseType/Update")]
    public async Task<IActionResult> Update([FromBody] MstExpenseTypeWriteReq? req)
    {
        var item = req?.Mst_ExpenseType ?? (req != null ? new MstExpenseTypeItemReq
        {
            ExpenseType = req.ExpenseType,
            NetworkID = req.NetworkID,
            ExpenseTypeName = req.ExpenseTypeName,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.ExpenseType?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ExpenseType_CheckDB_ExpenseTypeNotFound, Message = "Thiếu ExpenseType." });

        var entity = await db.MstExpenseTypes.FirstOrDefaultAsync(x => x.ExpenseType == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ExpenseType_CheckDB_ExpenseTypeNotFound, Message = $"Không tìm thấy đối tượng '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpdate(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_EXPENSETYPE.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpdate("ExpenseTypeName", item?.ExpenseTypeName) && item?.ExpenseTypeName != null)
        {
            var name = item.ExpenseTypeName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ExpenseType_Get, Message = "ExpenseTypeName không được rỗng." });
            entity.ExpenseTypeName = name;
        }
        if (ShouldUpdate("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpdate("Remark", item?.Remark) && item?.Remark != null)
            entity.Remark = item.Remark.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstExpenseTypeController.cs::Update — Mst_ExpenseType",
            Mst_ExpenseType = Project(entity)
        });
    }

    // 4. Delete
    [HttpPost("/api/mst-expense-type/delete"), HttpDelete("/api/mst-expense-type/delete"),
     HttpPost("/Mst_ExpenseType/Delete")]
    public async Task<IActionResult> Delete([FromBody] MstExpenseTypeWriteReq? body = null, [FromQuery] string? expenseType = null)
    {
        var code = (body?.ExpenseType ?? body?.Mst_ExpenseType?.ExpenseType ?? expenseType)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ExpenseType_CheckDB_ExpenseTypeNotFound, Message = "Thiếu ExpenseType." });

        var entity = await db.MstExpenseTypes.FirstOrDefaultAsync(x => x.ExpenseType == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ExpenseType_CheckDB_ExpenseTypeNotFound, Message = $"Không tìm thấy đối tượng '{code}'." });

        db.MstExpenseTypes.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Provenance = "port 1:1 MstExpenseTypeController.cs::Delete — Mst_ExpenseType", ExpenseType = code });
    }
}

public class MstExpenseTypeSearchReq
{
    public string? ExpenseType { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstExpenseTypeWriteReq
{
    public string? ExpenseType { get; set; }
    public string? NetworkID { get; set; }
    public string? ExpenseTypeName { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstExpenseTypeItemReq? Mst_ExpenseType { get; set; }
}

public class MstExpenseTypeItemReq
{
    public string? ExpenseType { get; set; }
    public string? NetworkID { get; set; }
    public string? ExpenseTypeName { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}
