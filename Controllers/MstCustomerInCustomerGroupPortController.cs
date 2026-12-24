using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstCustomerInCustomerGroupController.cs &amp; Master.1.cs:6950-7331 — Mst_CustomerInCustomerGroup
/// (WA_Mst_CustomerInCustomerGroup_Save + Get enrich Mst_Customer &amp; Mst_CustomerGroup với multi-org key $"{OrgID}|{Code}" + anti-wipe).
/// </summary>
[Authorize]
public class MstCustomerInCustomerGroupController(AppDbContext db) : ControllerBase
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

    [HttpGet("/api/mst-customer-in-customer-group/get"), HttpPost("/api/mst-customer-in-customer-group/get"),
     HttpGet("/Mst_CustomerInCustomerGroup/Get"), HttpPost("/Mst_CustomerInCustomerGroup/Get")]
    public async Task<IActionResult> Get([FromBody] MstCustomerInCustomerGroupGetReq? body = null, [FromQuery] MstCustomerInCustomerGroupGetReq? query = null)
    {
        var req = body ?? query ?? new MstCustomerInCustomerGroupGetReq();
        var q = db.MstCustomerInCustomerGroups.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerGrpCode))
        {
            var gc = req.CustomerGrpCode.Trim();
            q = q.Where(x => x.CustomerGrpCode == gc);
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerCodeSys))
        {
            var ccs = req.CustomerCodeSys.Trim();
            q = q.Where(x => x.CustomerCodeSys == ccs);
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            q = q.Where(x =>
                EF.Functions.Like(x.OrgID.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CustomerGrpCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CustomerCodeSys.ToLower(), pat, "\\"));
        }

        var rows = await q.OrderBy(x => x.OrgID).ThenBy(x => x.CustomerGrpCode).ThenBy(x => x.CustomerCodeSys).AsNoTracking().ToListAsync();

        // Multi-org composite key $"{OrgID}|{Code}" tránh va chạm key giữa các Org
        var customers = (await db.MstCustomers.AsNoTracking().ToListAsync())
            .ToDictionary(c => $"{c.OrgID}|{c.CustomerCodeSys}", c => c, StringComparer.OrdinalIgnoreCase);
        var groups = (await db.MstCustomerGroups.AsNoTracking().ToListAsync())
            .ToDictionary(g => $"{g.OrgID}|{g.CustomerGrpCode}", g => g, StringComparer.OrdinalIgnoreCase);

        var projected = rows.Select(r =>
        {
            customers.TryGetValue($"{r.OrgID}|{r.CustomerCodeSys}", out var mc);
            groups.TryGetValue($"{r.OrgID}|{r.CustomerGrpCode}", out var mcg);
            return new
            {
                r.OrgID,
                r.CustomerGrpCode,
                r.CustomerCodeSys,
                r.NetworkID,
                r.LogLUDTimeUTC,
                r.LogLUBy,
                mc_CustomerCodeSys = mc?.CustomerCodeSys ?? r.CustomerCodeSys,
                mc_CustomerCode = mc?.CustomerCode ?? r.CustomerCodeSys,
                mc_CustomerName = mc?.CustomerName ?? "",
                mcg_CustomerGrpCode = mcg?.CustomerGrpCode ?? r.CustomerGrpCode,
                mcg_CustomerGrpName = mcg?.CustomerGrpName ?? r.CustomerGrpCode,
                mcg_FlagActive = mcg?.FlagActive ?? "1"
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCustomerInCustomerGroupController.cs::Get — Mst_CustomerInCustomerGroup",
            MySummaryTable = new { MyCount = projected.Count },
            Lst_Mst_CustomerInCustomerGroup = projected,
            Data = new { Lst_Mst_CustomerInCustomerGroup = projected, Total = projected.Count }
        });
    }

    // WA_Mst_CustomerInCustomerGroup_Save (Master.1.cs:7241 + Mst_CustomerInCustomerGroup_SaveX:6950-7117)
    [HttpPost("/api/mst-customer-in-customer-group/save"), HttpPut("/api/mst-customer-in-customer-group/save"),
     HttpPost("/Mst_CustomerInCustomerGroup/Save"), HttpPut("/Mst_CustomerInCustomerGroup/Save"),
     HttpPost("/MstCustomerInCustomerGroup/WA_Mst_CustomerInCustomerGroup_Save")]
    public async Task<IActionResult> Save([FromBody] MstCustomerInCustomerGroupSaveReq? req)
    {
        if (req == null || req.Lst_Mst_CustomerInCustomerGroup == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_CustomerInCustomerGroup_SaveX_Input_BrandTblNotFound,
                Message = "Thiếu bảng Lst_Mst_CustomerInCustomerGroup."
            });
        }

        if (req.Lst_Mst_CustomerInCustomerGroup.Count == 0)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_CustomerInCustomerGroup_SaveX_Input_BrandTblInvalid,
                Message = "Danh sách Lst_Mst_CustomerInCustomerGroup rỗng."
            });
        }

        var isDelete = string.Equals(req.FlagIsDelete?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "Y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? req.LogLUBy);

        var cleaned = req.Lst_Mst_CustomerInCustomerGroup
            .Where(x => !string.IsNullOrWhiteSpace(x.OrgID) && !string.IsNullOrWhiteSpace(x.CustomerGrpCode))
            .Select(x => new
            {
                OrgID = x.OrgID!.Trim(),
                CustomerGrpCode = x.CustomerGrpCode!.Trim(),
                CustomerCodeSys = x.CustomerCodeSys?.Trim() ?? "",
                NetworkID = string.IsNullOrWhiteSpace(x.NetworkID) ? (req.NetworkID?.Trim() ?? "3253935000") : x.NetworkID!.Trim()
            })
            .ToList();

        if (cleaned.Count == 0)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_CustomerInCustomerGroup_SaveX_Input_BrandTblInvalid,
                Message = "Thiếu OrgID hoặc CustomerGrpCode trong Lst_Mst_CustomerInCustomerGroup."
            });
        }

        // Anti-wipe: chỉ xóa phạm vi cặp (OrgID, CustomerGrpCode) có trong request — giữ nguyên các nhóm/Org khác!
        var targetPairs = cleaned.Select(x => $"{x.OrgID}|{x.CustomerGrpCode}").Distinct(StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var orgIds = cleaned.Select(x => x.OrgID).Distinct().ToList();
        var grpCodes = cleaned.Select(x => x.CustomerGrpCode).Distinct().ToList();

        var existingRows = await db.MstCustomerInCustomerGroups
            .Where(x => orgIds.Contains(x.OrgID) && grpCodes.Contains(x.CustomerGrpCode))
            .ToListAsync();
        var toDelete = existingRows.Where(x => targetPairs.Contains($"{x.OrgID}|{x.CustomerGrpCode}")).ToList();

        if (isDelete && req.FlagDeleteSingle)
        {
            var singleKeys = cleaned.Where(x => !string.IsNullOrWhiteSpace(x.CustomerCodeSys))
                .Select(x => $"{x.OrgID}|{x.CustomerGrpCode}|{x.CustomerCodeSys}")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            toDelete = existingRows.Where(x => singleKeys.Contains($"{x.OrgID}|{x.CustomerGrpCode}|{x.CustomerCodeSys}")).ToList();
        }

        db.MstCustomerInCustomerGroups.RemoveRange(toDelete);

        var inserted = new List<MstCustomerInCustomerGroupEntity>();
        if (!isDelete)
        {
            var dedup = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in cleaned.Where(x => !string.IsNullOrWhiteSpace(x.CustomerCodeSys)))
            {
                var k = $"{item.OrgID}|{item.CustomerGrpCode}|{item.CustomerCodeSys}";
                if (!dedup.Add(k)) continue;
                var ent = new MstCustomerInCustomerGroupEntity
                {
                    OrgID = item.OrgID,
                    CustomerGrpCode = item.CustomerGrpCode,
                    CustomerCodeSys = item.CustomerCodeSys,
                    NetworkID = item.NetworkID,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.MstCustomerInCustomerGroups.Add(ent);
                inserted.Add(ent);
            }
        }

        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCustomerInCustomerGroupController.cs::WA_Mst_CustomerInCustomerGroup_Save — Mst_CustomerInCustomerGroup",
            DeletedCount = toDelete.Count,
            SavedCount = inserted.Count,
            Lst_Mst_CustomerInCustomerGroup = inserted
        });
    }
}

public class MstCustomerInCustomerGroupGetReq
{
    public string? OrgID { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? KeyWord { get; set; }
}

public class MstCustomerInCustomerGroupSaveReq
{
    public string? FlagIsDelete { get; set; }
    public bool FlagDeleteSingle { get; set; } = false;
    public string? NetworkID { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
    public List<MstCustomerInCustomerGroupItemReq>? Lst_Mst_CustomerInCustomerGroup { get; set; }
}

public class MstCustomerInCustomerGroupItemReq
{
    public string? OrgID { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? NetworkID { get; set; }
}
