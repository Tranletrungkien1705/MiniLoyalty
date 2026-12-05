using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 CrdMemberColumnChangeController.cs &amp; Card.cs:32050-32520 — Crd_MemberColumnChange
/// (Search / WA_Crd_MemberColumnChange_Get / Save (Create + Partial PUT Anti-Wipe) / Delete).
/// </summary>
public class CrdMemberColumnChangeController(AppDbContext db) : Controller
{
    [HttpGet("/CrdMemberColumnChange")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Danh mục cột thay đổi hội viên (Crd_MemberColumnChange)";
        return View();
    }

    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{s}%";
    }

    private static object Project(CrdMemberColumnChangeEntity x) => new
    {
        x.ColumnCode,
        x.NetworkID,
        x.OrgID,
        x.ColumnName,
        x.FlagLinkMst,
        x.MasterName,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    [HttpGet("/api/crd-member-column-change/search"), HttpPost("/api/crd-member-column-change/search"),
     HttpGet("/Crd_MemberColumnChange/Search"), HttpPost("/Crd_MemberColumnChange/Search"),
     HttpPost("/CrdMemberColumnChange/WA_Crd_MemberColumnChange_Get")]
    public async Task<IActionResult> Search([FromBody] MemberColumnChangeSearchReq? body = null, [FromQuery] MemberColumnChangeSearchReq? query = null)
    {
        var req = body ?? query ?? new MemberColumnChangeSearchReq();
        var q = db.CrdMemberColumnChanges.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.ColumnCode))
            q = q.Where(x => x.ColumnCode == req.ColumnCode.Trim());
        if (!string.IsNullOrWhiteSpace(req.FlagLinkMst))
            q = q.Where(x => x.FlagLinkMst == req.FlagLinkMst.Trim());
        if (!string.IsNullOrWhiteSpace(req.OrgID))
            q = q.Where(x => x.OrgID == req.OrgID.Trim());

        var kw = string.IsNullOrWhiteSpace(req.ColumnName) ? req.KeyWord : req.ColumnName;
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var pat = LikePat(kw);
            var patRaw = $"%{kw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.ColumnCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ColumnName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ColumnName, patRaw, "\\") ||
                (x.MasterName != null && EF.Functions.Like(x.MasterName.ToLower(), pat, "\\")));
        }

        var list = await q.OrderBy(x => x.ColumnCode).ToListAsync();
        return Ok(new
        {
            Success = true,
            Data = new
            {
                Lst_Crd_MemberColumnChange = list.Select(Project).ToList(),
                Total = list.Count
            }
        });
    }

    [HttpPost("/api/crd-member-column-change/save"), HttpPut("/api/crd-member-column-change/save"),
     HttpPost("/Crd_MemberColumnChange/Save"), HttpPut("/Crd_MemberColumnChange/Save")]
    public async Task<IActionResult> Save([FromBody] MemberColumnChangeSaveReq req)
    {
        if (string.IsNullOrWhiteSpace(req.ColumnCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberColumnChange_Get, ErrorMessage = "ColumnCode là bắt buộc." });

        var code = req.ColumnCode.Trim();
        var existing = await db.CrdMemberColumnChanges.FirstOrDefaultAsync(x => x.ColumnCode == code);
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var actor = string.IsNullOrWhiteSpace(req.LogLUBy) ? "admin@htv.vn" : req.LogLUBy.Trim();

        if (existing == null)
        {
            if (string.IsNullOrWhiteSpace(req.ColumnName))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberColumnChange_Get, ErrorMessage = "ColumnName là bắt buộc khi tạo mới." });

            var entity = new CrdMemberColumnChangeEntity
            {
                ColumnCode = code,
                NetworkID = string.IsNullOrWhiteSpace(req.NetworkID) ? "HTV" : req.NetworkID.Trim(),
                OrgID = string.IsNullOrWhiteSpace(req.OrgID) ? "HTV" : req.OrgID.Trim(),
                ColumnName = req.ColumnName.Trim(),
                FlagLinkMst = req.FlagLinkMst == "1" ? "1" : "0",
                MasterName = req.MasterName?.Trim(),
                Remark = req.Remark?.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.CrdMemberColumnChanges.Add(entity);
            await db.SaveChangesAsync();
            return Ok(new { Success = true, Data = Project(entity), Action = "CREATE" });
        }

        if (req.IsCreateOnly)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberColumnChange_CheckDB_Crd_MemberColumnChangeExist, ErrorMessage = $"ColumnCode '{code}' đã tồn tại." });

        // Partial PUT anti-wipe: chỉ ghi đè trường được gửi lên
        if (!string.IsNullOrWhiteSpace(req.NetworkID)) existing.NetworkID = req.NetworkID.Trim();
        if (!string.IsNullOrWhiteSpace(req.OrgID)) existing.OrgID = req.OrgID.Trim();
        if (req.ColumnName != null) existing.ColumnName = req.ColumnName.Trim();
        if (req.FlagLinkMst != null) existing.FlagLinkMst = req.FlagLinkMst == "1" ? "1" : "0";
        if (req.MasterName != null) existing.MasterName = string.IsNullOrWhiteSpace(req.MasterName) ? null : req.MasterName.Trim();
        if (req.Remark != null) existing.Remark = req.Remark.Trim();
        existing.LogLUDTimeUTC = now;
        existing.LogLUBy = actor;

        await db.SaveChangesAsync();
        return Ok(new { Success = true, Data = Project(existing), Action = "UPDATE" });
    }

    [HttpPost("/api/crd-member-column-change/delete"), HttpDelete("/api/crd-member-column-change/delete"),
     HttpPost("/Crd_MemberColumnChange/Delete"), HttpDelete("/Crd_MemberColumnChange/Delete")]
    public async Task<IActionResult> Delete([FromBody] MemberColumnChangeDeleteReq? body = null, [FromQuery] string? columnCode = null)
    {
        var code = (body?.ColumnCode ?? columnCode ?? "").Trim();
        if (string.IsNullOrEmpty(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberColumnChange_Get, ErrorMessage = "ColumnCode là bắt buộc." });

        var entity = await db.CrdMemberColumnChanges.FirstOrDefaultAsync(x => x.ColumnCode == code);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_MemberColumnChange_Get, ErrorMessage = $"Không tìm thấy cột '{code}'." });

        db.CrdMemberColumnChanges.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Deleted = code });
    }
}

public class MemberColumnChangeSearchReq
{
    public string? ColumnCode { get; set; }
    public string? ColumnName { get; set; }
    public string? FlagLinkMst { get; set; }
    public string? OrgID { get; set; }
    public string? KeyWord { get; set; }
}

public class MemberColumnChangeSaveReq
{
    public string ColumnCode { get; set; } = "";
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? ColumnName { get; set; }
    public string? FlagLinkMst { get; set; }
    public string? MasterName { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
    public bool IsCreateOnly { get; set; }
}

public class MemberColumnChangeDeleteReq
{
    public string? ColumnCode { get; set; }
}
