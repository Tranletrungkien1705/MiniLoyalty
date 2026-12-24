using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// Port 1:1 SysModulesController.cs — Sys_Modules (Phân hệ bản quyền hệ thống + WA_RptSv_Sys_Modules_*).
/// </summary>
[Authorize]
public class SysModulesController(AppDbContext db) : ControllerBase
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

    private static object Project(SysModulesEntity x) => new
    {
        x.ModuleCode,
        x.NetworkID,
        x.SolutionCode,
        x.ModuleName,
        x.Description,
        x.QtyInvoice,
        x.ValCapacity,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    [HttpGet("/api/sys-modules/get"), HttpPost("/api/sys-modules/get"),
     HttpGet("/Sys_Modules/Search"), HttpPost("/Sys_Modules/Search"),
     HttpGet("/Sys_Modules/GetAllActive"), HttpPost("/Sys_Modules/GetAllActive"),
     HttpPost("/SysModules/WA_Sys_Modules_Get"), HttpPost("/SysModules/WA_RptSv_Sys_Modules_Get")]
    public async Task<IActionResult> Get([FromBody] SysModulesSearchReq? body = null, [FromQuery] SysModulesSearchReq? query = null)
    {
        var req = body ?? query ?? new SysModulesSearchReq();
        var q = db.SysModules.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.ModuleCode))
        {
            var code = req.ModuleCode.Trim();
            q = q.Where(x => x.ModuleCode == code);
        }
        if (!string.IsNullOrWhiteSpace(req.SolutionCode))
        {
            var sc = req.SolutionCode.Trim();
            q = q.Where(x => x.SolutionCode == sc);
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
                EF.Functions.Like(x.ModuleCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ModuleName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ModuleName, patRaw, "\\") ||
                (x.Description != null && EF.Functions.Like(x.Description.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.ModuleCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            MySummaryTable = new { MyCount = myCount },
            Lst_Sys_Modules = projected,
            Data = new { Lst_Sys_Modules = projected, Total = myCount }
        });
    }

    [HttpPost("/api/sys-modules/create"), HttpPost("/Sys_Modules/Create"),
     HttpPost("/SysModules/WA_Sys_Modules_Create"), HttpPost("/SysModules/WA_RptSv_Sys_Modules_Create")]
    public async Task<IActionResult> Create([FromBody] SysModulesWriteReq? req)
    {
        var item = req?.Sys_Modules ?? (req != null ? new SysModulesItemReq
        {
            ModuleCode = req.ModuleCode,
            NetworkID = req.NetworkID,
            SolutionCode = req.SolutionCode,
            ModuleName = req.ModuleName,
            Description = req.Description,
            QtyInvoice = req.QtyInvoice,
            ValCapacity = req.ValCapacity,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.ModuleCode?.Trim() ?? "";
        var name = item?.ModuleName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Modules_Get, Message = "Thiếu ModuleCode hoặc ModuleName." });

        if (await db.SysModules.AnyAsync(x => x.ModuleCode == code))
            return Conflict(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Modules_CheckDB_ModuleCodeExist, Message = $"Phân hệ '{code}' đã tồn tại." });

        var entity = new SysModulesEntity
        {
            ModuleCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item?.NetworkID) ? (req?.NetworkID?.Trim() ?? "3253935000") : item!.NetworkID!.Trim(),
            SolutionCode = string.IsNullOrWhiteSpace(item?.SolutionCode) ? "LOYALTY" : item!.SolutionCode!.Trim(),
            ModuleName = name,
            Description = item?.Description?.Trim(),
            QtyInvoice = item?.QtyInvoice ?? 0,
            ValCapacity = item?.ValCapacity ?? 0,
            FlagActive = string.IsNullOrWhiteSpace(item?.FlagActive) ? "1" : item!.FlagActive!.Trim(),
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy)
        };
        db.SysModules.Add(entity);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Sys_Modules = Project(entity) });
    }

    [HttpPost("/api/sys-modules/update"), HttpPut("/api/sys-modules/update"),
     HttpPost("/Sys_Modules/Update"), HttpPut("/Sys_Modules/Update"),
     HttpPost("/SysModules/WA_Sys_Modules_Update"), HttpPost("/SysModules/WA_RptSv_Sys_Modules_Update")]
    public async Task<IActionResult> Update([FromBody] SysModulesWriteReq? req)
    {
        var item = req?.Sys_Modules ?? (req != null ? new SysModulesItemReq
        {
            ModuleCode = req.ModuleCode,
            NetworkID = req.NetworkID,
            SolutionCode = req.SolutionCode,
            ModuleName = req.ModuleName,
            Description = req.Description,
            QtyInvoice = req.QtyInvoice,
            ValCapacity = req.ValCapacity,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.ModuleCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Modules_CheckDB_ModuleCodeNotFound, Message = "Thiếu ModuleCode." });

        var entity = await db.SysModules.FirstOrDefaultAsync(x => x.ModuleCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Modules_CheckDB_ModuleCodeNotFound, Message = $"Không tìm thấy phân hệ '{code}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"SYS_MODULES.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("ModuleName", item?.ModuleName) && item?.ModuleName != null)
        {
            var name = item.ModuleName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Modules_Get, Message = "ModuleName không được rỗng." });
            entity.ModuleName = name;
        }
        if (ShouldUpd("SolutionCode", item?.SolutionCode) && !string.IsNullOrWhiteSpace(item?.SolutionCode)) entity.SolutionCode = item!.SolutionCode!.Trim();
        if (ShouldUpd("Description", item?.Description)) entity.Description = item?.Description?.Trim();
        if (ShouldUpd("QtyInvoice", item?.QtyInvoice) && item?.QtyInvoice != null) entity.QtyInvoice = item.QtyInvoice.Value;
        if (ShouldUpd("ValCapacity", item?.ValCapacity) && item?.ValCapacity != null) entity.ValCapacity = item.ValCapacity.Value;
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive)) entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpd("NetworkID", item?.NetworkID) && !string.IsNullOrWhiteSpace(item?.NetworkID)) entity.NetworkID = item!.NetworkID!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Sys_Modules = Project(entity) });
    }

    [HttpPost("/api/sys-modules/delete"), HttpDelete("/api/sys-modules/delete"),
     HttpPost("/Sys_Modules/Delete"),
     HttpPost("/SysModules/WA_Sys_Modules_Delete"), HttpPost("/SysModules/WA_RptSv_Sys_Modules_Delete")]
    public async Task<IActionResult> Delete([FromBody] SysModulesWriteReq? body = null, [FromQuery] string? moduleCode = null)
    {
        var code = (body?.ModuleCode ?? body?.Sys_Modules?.ModuleCode ?? moduleCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Modules_CheckDB_ModuleCodeNotFound, Message = "Thiếu ModuleCode." });

        var entity = await db.SysModules.FirstOrDefaultAsync(x => x.ModuleCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Sys_Modules_CheckDB_ModuleCodeNotFound, Message = $"Không tìm thấy phân hệ '{code}'." });

        db.SysModules.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, ModuleCode = code });
    }
}

public class SysModulesSearchReq
{
    public string? ModuleCode { get; set; }
    public string? SolutionCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class SysModulesWriteReq
{
    public string? ModuleCode { get; set; }
    public string? NetworkID { get; set; }
    public string? SolutionCode { get; set; }
    public string? ModuleName { get; set; }
    public string? Description { get; set; }
    public int? QtyInvoice { get; set; }
    public double? ValCapacity { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public SysModulesItemReq? Sys_Modules { get; set; }
}

public class SysModulesItemReq
{
    public string? ModuleCode { get; set; }
    public string? NetworkID { get; set; }
    public string? SolutionCode { get; set; }
    public string? ModuleName { get; set; }
    public string? Description { get; set; }
    public int? QtyInvoice { get; set; }
    public double? ValCapacity { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
