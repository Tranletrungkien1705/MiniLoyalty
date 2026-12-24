using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 CustomerDynamicFieldController.cs &amp; Master.1.cs:7400-8194 — Customer_DynamicField
/// (WA_Customer_DynamicField_Get / WA_Customer_DynamicField_Save + partial PUT anti-wipe).
/// </summary>
[Authorize]
public class CustomerDynamicFieldController(AppDbContext db) : ControllerBase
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

    private static List<CustomerDynamicFieldParamDto> ParseParamTypes(string? detail)
    {
        if (string.IsNullOrWhiteSpace(detail)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<CustomerDynamicFieldParamDto>>(detail,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
        }
        catch { return []; }
    }

    private static object Project(CustomerDynamicFieldEntity x) => new
    {
        x.OrgID,
        x.NetworkID,
        x.Detail,
        ParamTypes = ParseParamTypes(x.Detail),
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Customer_DynamicField_Get (Master.1.cs:7400)
    [HttpGet("/api/customer-dynamic-field/get"), HttpPost("/api/customer-dynamic-field/get"),
     HttpGet("/Customer_DynamicField/Get"), HttpPost("/Customer_DynamicField/Get"),
     HttpPost("/CustomerDynamicField/WA_Customer_DynamicField_Get")]
    public async Task<IActionResult> Get([FromBody] CustomerDynamicFieldSearchReq? body = null, [FromQuery] CustomerDynamicFieldSearchReq? query = null)
    {
        var req = body ?? query ?? new CustomerDynamicFieldSearchReq();
        var q = db.CustomerDynamicFields.AsNoTracking().AsQueryable();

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
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flg = req.FlagActive.Trim();
            q = q.Where(x => x.FlagActive == flg);
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            var patRaw = $"%{req.KeyWord.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.OrgID.ToLower(), pat, "\\") ||
                (x.Detail != null && (EF.Functions.Like(x.Detail.ToLower(), pat, "\\") || EF.Functions.Like(x.Detail, patRaw, "\\"))));
        }

        var rows = await q.OrderBy(x => x.OrgID).AsNoTracking().ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 CustomerDynamicFieldController.cs::WA_Customer_DynamicField_Get — Customer_DynamicField",
            MySummaryTable = new { MyCount = rows.Count },
            Lst_Customer_DynamicField = rows.Select(Project).ToList(),
            Data = new { Lst_Customer_DynamicField = rows.Select(Project).ToList(), Total = rows.Count }
        });
    }

    // 2. WA_Customer_DynamicField_Save (Master.1.cs:7813 & 8143)
    [HttpPost("/api/customer-dynamic-field/save"), HttpPut("/api/customer-dynamic-field/save"),
     HttpPost("/Customer_DynamicField/Save"), HttpPut("/Customer_DynamicField/Save"),
     HttpPost("/CustomerDynamicField/WA_Customer_DynamicField_Save")]
    public async Task<IActionResult> Save([FromBody] CustomerDynamicFieldSaveReq? req)
    {
        if (req == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Customer_DynamicField_SaveX_Input_TblNotFound, Message = "Thiếu payload Customer_DynamicField." });

        List<CustomerDynamicFieldItemReq> items;
        if (req.Lst_Customer_DynamicField != null)
            items = req.Lst_Customer_DynamicField;
        else if (req.Customer_DynamicField != null)
            items = [req.Customer_DynamicField];
        else if (!string.IsNullOrWhiteSpace(req.OrgID))
            items = [new CustomerDynamicFieldItemReq { OrgID = req.OrgID, NetworkID = req.NetworkID, Detail = req.Detail, ParamTypes = req.ParamTypes, FlagActive = req.FlagActive }];
        else
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Customer_DynamicField_SaveX_Input_TblNotFound, Message = "Thiếu bảng Customer_DynamicField." });

        if (items.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Customer_DynamicField_SaveX_Input_TblInvalid, Message = "Danh sách Customer_DynamicField rỗng." });

        var isDelete = string.Equals(req.FlagIsDelete?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "Y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? req.LogLUBy);
        var saved = new List<CustomerDynamicFieldEntity>();
        var deleted = new List<string>();

        foreach (var item in items)
        {
            var oid = (item.OrgID ?? "").Trim();
            if (string.IsNullOrWhiteSpace(oid))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Customer_DynamicField_Create_InvalidOrgID, Message = "OrgID không được để trống." });

            var existing = await db.CustomerDynamicFields.FirstOrDefaultAsync(x => x.OrgID == oid);
            if (isDelete)
            {
                if (existing != null)
                {
                    db.CustomerDynamicFields.Remove(existing);
                    deleted.Add(oid);
                }
                continue;
            }

            string? resolvedDetail = item.Detail;
            if (resolvedDetail == null && item.ParamTypes != null)
                resolvedDetail = JsonSerializer.Serialize(item.ParamTypes);

            if (existing == null)
            {
                var entity = new CustomerDynamicFieldEntity
                {
                    OrgID = oid,
                    NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? "3253935000" : item.NetworkID.Trim(),
                    Detail = resolvedDetail ?? "[]",
                    FlagActive = item.FlagActive == "0" ? "0" : "1",
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.CustomerDynamicFields.Add(entity);
                saved.Add(entity);
            }
            else
            {
                // Partial PUT anti-wipe: chỉ cập nhật field được gửi lên
                if (!string.IsNullOrWhiteSpace(item.NetworkID)) existing.NetworkID = item.NetworkID.Trim();
                if (resolvedDetail != null) existing.Detail = resolvedDetail;
                if (item.FlagActive != null) existing.FlagActive = item.FlagActive == "0" ? "0" : "1";
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                saved.Add(existing);
            }
        }

        await db.SaveChangesAsync();
        return Ok(new
        {
            Success = true,
            Action = isDelete ? "DELETE" : "SAVE",
            SavedCount = saved.Count,
            Deleted = deleted,
            Lst_Customer_DynamicField = saved.Select(Project).ToList()
        });
    }
}

public class CustomerDynamicFieldSearchReq
{
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
}

public class CustomerDynamicFieldParamDto
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public int DataType { get; set; } = 1;
    public int ControlType { get; set; } = 1;
    public string? DefaultValue { get; set; }
}

public class CustomerDynamicFieldItemReq
{
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? Detail { get; set; }
    public List<CustomerDynamicFieldParamDto>? ParamTypes { get; set; }
    public string? FlagActive { get; set; }
}

public class CustomerDynamicFieldSaveReq
{
    public string? FlagIsDelete { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? Detail { get; set; }
    public List<CustomerDynamicFieldParamDto>? ParamTypes { get; set; }
    public string? FlagActive { get; set; }
    public CustomerDynamicFieldItemReq? Customer_DynamicField { get; set; }
    public List<CustomerDynamicFieldItemReq>? Lst_Customer_DynamicField { get; set; }
}
