using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstCustomerInAreaController.cs &amp; Master.1.cs:14070-14452 — Mst_CustomerInArea
/// (WA_Mst_CustomerInArea_Save + Get tra cứu theo OrgID/CustomerCodeSys/AreaCode, multi-org ToDictionary key $"{OrgID}|{Code}", anti-wipe).
/// </summary>
[Authorize]
public class MstCustomerInAreaController(AppDbContext db) : ControllerBase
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

    [HttpGet("/api/mst-customer-in-area/get"), HttpPost("/api/mst-customer-in-area/get"),
     HttpGet("/Mst_CustomerInArea/Get"), HttpPost("/Mst_CustomerInArea/Get")]
    public async Task<IActionResult> Get([FromBody] MstCustomerInAreaGetReq? body = null, [FromQuery] MstCustomerInAreaGetReq? query = null)
    {
        var req = body ?? query ?? new MstCustomerInAreaGetReq();
        var q = db.MstCustomerInAreas.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerCodeSys))
        {
            var ccs = req.CustomerCodeSys.Trim();
            q = q.Where(x => x.CustomerCodeSys == ccs);
        }
        if (!string.IsNullOrWhiteSpace(req.AreaCode))
        {
            var ac = req.AreaCode.Trim();
            q = q.Where(x => x.AreaCode == ac);
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            q = q.Where(x =>
                EF.Functions.Like(x.OrgID.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CustomerCodeSys.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.AreaCode.ToLower(), pat, "\\"));
        }

        var rows = await q.OrderBy(x => x.OrgID).ThenBy(x => x.CustomerCodeSys).ThenBy(x => x.AreaCode).AsNoTracking().ToListAsync();

        // Multi-org composite key $"{OrgID}|{Code}" tránh va chạm key giữa các Org
        var customers = (await db.MstCustomers.AsNoTracking().ToListAsync())
            .ToDictionary(c => $"{c.OrgID}|{c.CustomerCodeSys}", c => c, StringComparer.OrdinalIgnoreCase);
        var areas = (await db.MstAreas.AsNoTracking().ToListAsync())
            .ToDictionary(a => $"{a.OrgID}|{a.AreaCode}", a => a, StringComparer.OrdinalIgnoreCase);

        var projected = rows.Select(r =>
        {
            customers.TryGetValue($"{r.OrgID}|{r.CustomerCodeSys}", out var mc);
            areas.TryGetValue($"{r.OrgID}|{r.AreaCode}", out var ma);
            return new
            {
                r.OrgID,
                r.CustomerCodeSys,
                r.AreaCode,
                r.NetworkID,
                r.LogLUDTimeUTC,
                r.LogLUBy,
                mc_CustomerCode = mc?.CustomerCode ?? r.CustomerCodeSys,
                mc_CustomerName = mc?.CustomerName ?? "",
                ma_AreaName = ma?.AreaName ?? r.AreaCode
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCustomerInAreaController.cs::Get — Mst_CustomerInArea",
            MySummaryTable = new { MyCount = projected.Count },
            Lst_Mst_CustomerInArea = projected,
            Data = new { Lst_Mst_CustomerInArea = projected, Total = projected.Count }
        });
    }

    // WA_Mst_CustomerInArea_Save (Master.1.cs:14360 + Mst_CustomerInArea_SaveX:14070-14235)
    [HttpPost("/api/mst-customer-in-area/save"), HttpPut("/api/mst-customer-in-area/save"),
     HttpPost("/Mst_CustomerInArea/Save"), HttpPut("/Mst_CustomerInArea/Save"),
     HttpPost("/MstCustomerInArea/WA_Mst_CustomerInArea_Save")]
    public async Task<IActionResult> Save([FromBody] MstCustomerInAreaSaveReq? req)
    {
        if (req == null || req.Lst_Mst_CustomerInArea == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_CustomerInArea_SaveX_Input_BrandTblNotFound,
                Message = "Thiếu bảng Lst_Mst_CustomerInArea."
            });
        }

        if (req.Lst_Mst_CustomerInArea.Count == 0)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_CustomerInArea_SaveX_Input_BrandTblInvalid,
                Message = "Danh sách Lst_Mst_CustomerInArea rỗng."
            });
        }

        var isDelete = string.Equals(req.FlagIsDelete?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "Y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? req.LogLUBy);

        var cleaned = req.Lst_Mst_CustomerInArea
            .Where(x => !string.IsNullOrWhiteSpace(x.OrgID) && !string.IsNullOrWhiteSpace(x.CustomerCodeSys))
            .Select(x => new
            {
                OrgID = x.OrgID!.Trim(),
                CustomerCodeSys = x.CustomerCodeSys!.Trim(),
                AreaCode = x.AreaCode?.Trim() ?? "",
                NetworkID = string.IsNullOrWhiteSpace(x.NetworkID) ? (req.NetworkID?.Trim() ?? "3253935000") : x.NetworkID!.Trim()
            })
            .ToList();

        if (cleaned.Count == 0)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_CustomerInArea_SaveX_Input_BrandTblInvalid,
                Message = "Thiếu OrgID hoặc CustomerCodeSys trong Lst_Mst_CustomerInArea."
            });
        }

        // Anti-wipe: chỉ xóa phạm vi cặp (OrgID, CustomerCodeSys) có trong request — giữ nguyên các KH/Org khác!
        var targetPairs = cleaned.Select(x => $"{x.OrgID}|{x.CustomerCodeSys}").Distinct(StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var orgIds = cleaned.Select(x => x.OrgID).Distinct().ToList();
        var custCodes = cleaned.Select(x => x.CustomerCodeSys).Distinct().ToList();

        var existingRows = await db.MstCustomerInAreas
            .Where(x => orgIds.Contains(x.OrgID) && custCodes.Contains(x.CustomerCodeSys))
            .ToListAsync();
        var toDelete = existingRows.Where(x => targetPairs.Contains($"{x.OrgID}|{x.CustomerCodeSys}")).ToList();

        if (isDelete && req.FlagDeleteSingle)
        {
            var singleKeys = cleaned.Where(x => !string.IsNullOrWhiteSpace(x.AreaCode))
                .Select(x => $"{x.OrgID}|{x.CustomerCodeSys}|{x.AreaCode}")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            toDelete = existingRows.Where(x => singleKeys.Contains($"{x.OrgID}|{x.CustomerCodeSys}|{x.AreaCode}")).ToList();
        }

        db.MstCustomerInAreas.RemoveRange(toDelete);

        var inserted = new List<MstCustomerInAreaEntity>();
        if (!isDelete)
        {
            var dedup = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in cleaned.Where(x => !string.IsNullOrWhiteSpace(x.AreaCode)))
            {
                var k = $"{item.OrgID}|{item.CustomerCodeSys}|{item.AreaCode}";
                if (!dedup.Add(k)) continue;
                var ent = new MstCustomerInAreaEntity
                {
                    OrgID = item.OrgID,
                    CustomerCodeSys = item.CustomerCodeSys,
                    AreaCode = item.AreaCode,
                    NetworkID = item.NetworkID,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.MstCustomerInAreas.Add(ent);
                inserted.Add(ent);
            }
        }

        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCustomerInAreaController.cs::WA_Mst_CustomerInArea_Save — Mst_CustomerInArea",
            DeletedCount = toDelete.Count,
            SavedCount = inserted.Count,
            Lst_Mst_CustomerInArea = inserted
        });
    }
}

public class MstCustomerInAreaGetReq
{
    public string? OrgID { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? AreaCode { get; set; }
    public string? KeyWord { get; set; }
}

public class MstCustomerInAreaSaveReq
{
    public string? FlagIsDelete { get; set; }
    public bool FlagDeleteSingle { get; set; } = false;
    public string? NetworkID { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
    public List<MstCustomerInAreaRowReq>? Lst_Mst_CustomerInArea { get; set; }
}

public class MstCustomerInAreaRowReq
{
    public string? OrgID { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? AreaCode { get; set; }
    public string? NetworkID { get; set; }
}
