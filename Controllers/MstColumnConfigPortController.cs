using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstColumnConfigController.cs &amp; Master.1.cs:6158-6900 — Mst_ColumnConfig
/// (WA_Mst_ColumnConfig_Get / WA_Mst_ColumnConfig_Update theo composite key OrgID + TableName + ColumnName + partial PUT anti-wipe).
/// </summary>
[Authorize]
public class MstColumnConfigController(AppDbContext db) : ControllerBase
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

    private static object Project(MstColumnConfigEntity x) => new
    {
        x.AutoId,
        x.OrgID,
        x.NetworkID,
        x.ColumnConfigGrpCode,
        x.TableName,
        x.ColumnName,
        x.ColumnFormat,
        x.ColumnDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_ColumnConfig_Get (Master.1.cs:6510)
    [HttpGet("/api/mst-column-config/get"), HttpPost("/api/mst-column-config/get"),
     HttpGet("/Mst_ColumnConfig/Get"), HttpPost("/Mst_ColumnConfig/Get"),
     HttpPost("/MstColumnConfig/WA_Mst_ColumnConfig_Get")]
    public async Task<IActionResult> Get([FromBody] MstColumnConfigSearchReq? body = null, [FromQuery] MstColumnConfigSearchReq? query = null)
    {
        var req = body ?? query ?? new MstColumnConfigSearchReq();
        var q = db.MstColumnConfigs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
        }
        if (!string.IsNullOrWhiteSpace(req.ColumnConfigGrpCode))
        {
            var grp = req.ColumnConfigGrpCode.Trim();
            q = q.Where(x => x.ColumnConfigGrpCode == grp);
        }
        if (!string.IsNullOrWhiteSpace(req.TableName))
        {
            var tn = req.TableName.Trim();
            q = q.Where(x => x.TableName == tn);
        }
        if (!string.IsNullOrWhiteSpace(req.ColumnName))
        {
            var cn = req.ColumnName.Trim();
            q = q.Where(x => x.ColumnName == cn);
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
                EF.Functions.Like(x.TableName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ColumnName.ToLower(), pat, "\\") ||
                (x.ColumnDesc != null && (EF.Functions.Like(x.ColumnDesc.ToLower(), pat, "\\") || EF.Functions.Like(x.ColumnDesc, patRaw, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.OrgID).ThenBy(x => x.TableName).ThenBy(x => x.ColumnName)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var projected = rows.Select(Project).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstColumnConfigController.cs::WA_Mst_ColumnConfig_Get — Mst_ColumnConfig",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_ColumnConfig = projected,
            Data = new { Lst_Mst_ColumnConfig = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_ColumnConfig_Update (Master.1.cs:6813 + Mst_ColumnConfig_Update_New20200220:6615)
    [HttpPost("/api/mst-column-config/update"), HttpPut("/api/mst-column-config/update"),
     HttpPost("/Mst_ColumnConfig/Update"), HttpPut("/Mst_ColumnConfig/Update"),
     HttpPost("/MstColumnConfig/WA_Mst_ColumnConfig_Update")]
    public async Task<IActionResult> Update([FromBody] MstColumnConfigUpdateReq? req)
    {
        var item = req?.Mst_ColumnConfig ?? (req != null ? new MstColumnConfigItemReq
        {
            OrgID = req.OrgID,
            NetworkID = req.NetworkID,
            ColumnConfigGrpCode = req.ColumnConfigGrpCode,
            TableName = req.TableName,
            ColumnName = req.ColumnName,
            ColumnFormat = req.ColumnFormat,
            ColumnDesc = req.ColumnDesc,
            FlagActive = req.FlagActive,
            LogLUBy = req.LogLUBy
        } : null);

        var orgId = (item?.OrgID ?? req?.OrgID)?.Trim() ?? "";
        var tableName = item?.TableName?.Trim() ?? "";
        var columnName = item?.ColumnName?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(orgId) || string.IsNullOrWhiteSpace(tableName) || string.IsNullOrWhiteSpace(columnName))
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_ColumnConfig_Update_InvalidTableName,
                Message = "Thiếu OrgID / TableName / ColumnName."
            });
        }

        // Exact == lookup (Master.1.cs:6174-6176)
        var entity = await db.MstColumnConfigs.FirstOrDefaultAsync(x =>
            x.OrgID == orgId && x.TableName == tableName && x.ColumnName == columnName);
        if (entity == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_ColumnConfig_CheckDB_ColumnConfigNotFound,
                Message = $"Không tìm thấy Mst_ColumnConfig ({orgId}, {tableName}, {columnName})."
            });
        }

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpd(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_COLUMNCONFIG.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpd("ColumnFormat", item?.ColumnFormat) && item?.ColumnFormat != null)
            entity.ColumnFormat = item.ColumnFormat.Trim();
        if (ShouldUpd("ColumnDesc", item?.ColumnDesc) && item?.ColumnDesc != null)
            entity.ColumnDesc = item.ColumnDesc.Trim();
        if (ShouldUpd("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpd("ColumnConfigGrpCode", item?.ColumnConfigGrpCode) && !string.IsNullOrWhiteSpace(item?.ColumnConfigGrpCode))
            entity.ColumnConfigGrpCode = item!.ColumnConfigGrpCode!.Trim();
        if (ShouldUpd("NetworkID", item?.NetworkID) && !string.IsNullOrWhiteSpace(item?.NetworkID))
            entity.NetworkID = item!.NetworkID!.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstColumnConfigController.cs::WA_Mst_ColumnConfig_Update — Mst_ColumnConfig",
            Mst_ColumnConfig = Project(entity)
        });
    }
}

public class MstColumnConfigSearchReq
{
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? ColumnConfigGrpCode { get; set; }
    public string? TableName { get; set; }
    public string? ColumnName { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstColumnConfigUpdateReq
{
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? ColumnConfigGrpCode { get; set; }
    public string? TableName { get; set; }
    public string? ColumnName { get; set; }
    public string? ColumnFormat { get; set; }
    public string? ColumnDesc { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstColumnConfigItemReq? Mst_ColumnConfig { get; set; }
}

public class MstColumnConfigItemReq
{
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? ColumnConfigGrpCode { get; set; }
    public string? TableName { get; set; }
    public string? ColumnName { get; set; }
    public string? ColumnFormat { get; set; }
    public string? ColumnDesc { get; set; }
    public string? FlagActive { get; set; }
    public string? LogLUBy { get; set; }
}
