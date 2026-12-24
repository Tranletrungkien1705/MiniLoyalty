using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MapQueryDealerMemberController.cs &amp; Master.Loyalty.cs:19971-21172 — Map_QueryDealer_Member
/// (WA_Map_QueryDealer_Member_Get / WA_Map_QueryDealer_Member_Create + partial PUT anti-wipe + Delete).
/// </summary>
[Authorize]
public class MapQueryDealerMemberController(AppDbContext db) : ControllerBase
{

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private static string TodayUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd");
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

    // 1. WA_Map_QueryDealer_Member_Get (Master.Loyalty.cs:20707)
    [HttpGet("/api/map-query-dealer-member/get"), HttpPost("/api/map-query-dealer-member/get"),
     HttpGet("/Map_QueryDealer_Member/Get"), HttpPost("/Map_QueryDealer_Member/Get"),
     HttpPost("/MapQueryDealerMember/WA_Map_QueryDealer_Member_Get")]
    public async Task<IActionResult> Get([FromBody] MapQueryDealerMemberGetReq? body = null, [FromQuery] MapQueryDealerMemberGetReq? query = null)
    {
        var req = body ?? query ?? new MapQueryDealerMemberGetReq();
        var q = db.MapQueryDealerMembers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.DLCPCode))
        {
            var dl = req.DLCPCode.Trim();
            q = q.Where(x => x.DLCPCode == dl);
        }
        if (!string.IsNullOrWhiteSpace(req.MemberNo))
        {
            var mno = req.MemberNo.Trim();
            q = q.Where(x => x.MemberNo == mno);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flg = req.FlagActive.Trim();
            q = q.Where(x => x.FlagActive == flg);
        }

        var rows = await q.OrderByDescending(x => x.LogLUDTimeUTC).ThenBy(x => x.DLCPCode).AsNoTracking().ToListAsync();

        var dealers = (await db.MstDealerCps.AsNoTracking().ToListAsync())
            .ToDictionary(d => d.DLCPCode, d => d, StringComparer.OrdinalIgnoreCase);
        var members = (await db.CrdMembers.AsNoTracking().ToListAsync())
            .GroupBy(m => $"{m.OrgID}|{m.MemberNo}", StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var memberByNo = members.Values
            .GroupBy(m => m.MemberNo, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var provinces = (await db.MstProvinces.AsNoTracking().ToListAsync())
            .ToDictionary(p => p.ProvinceCode, p => p.ProvinceName, StringComparer.OrdinalIgnoreCase);

        var enriched = rows.Select(r =>
        {
            dealers.TryGetValue(r.DLCPCode, out var dl);
            memberByNo.TryGetValue(r.MemberNo, out var cm);
            string? provName = cm != null && provinces.TryGetValue(cm.ProvinceCode, out var pn) ? pn : null;
            return new
            {
                r.DLCPCode,
                DLCPName = dl?.DLCPName ?? r.DLCPCode,
                r.MemberNo,
                r.NetworkID,
                r.QueryDate,
                r.Remark,
                r.FlagActive,
                r.LogLUDTimeUTC,
                r.LogLUBy,
                CarNo = cm?.CarNo,
                VIN = cm?.VIN,
                PhoneNo = cm?.PhoneNo,
                CardTypeUse = cm?.CardTypeUse,
                MemberName = cm?.MemberName,
                ModelCode = cm?.ModelCode,
                DLCodeRegis = cm?.DLCodeRegis,
                ProvinceName = provName,
                ModelName = cm?.ModelName,
                ModelCodeName = cm != null ? $"{cm.ModelCode} - {cm.ModelName}" : null
            };
        }).AsEnumerable();

        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var kw = req.KeyWord.Trim().ToLowerInvariant();
            enriched = enriched.Where(x =>
                x.DLCPCode.ToLowerInvariant().Contains(kw) ||
                x.MemberNo.ToLowerInvariant().Contains(kw) ||
                (x.MemberName != null && x.MemberName.ToLowerInvariant().Contains(kw)) ||
                (x.PhoneNo != null && x.PhoneNo.ToLowerInvariant().Contains(kw)) ||
                (x.CarNo != null && x.CarNo.ToLowerInvariant().Contains(kw)) ||
                (x.VIN != null && x.VIN.ToLowerInvariant().Contains(kw)));
        }

        var result = enriched.ToList();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MapQueryDealerMemberController.cs::WA_Map_QueryDealer_Member_Get — Map_QueryDealer_Member",
            MySummaryTable = new { MyCount = result.Count },
            Lst_Map_QueryDealer_Member = result,
            Data = new { Lst_Map_QueryDealer_Member = result, Total = result.Count }
        });
    }

    // 2. WA_Map_QueryDealer_Member_Create (Master.Loyalty.cs:20201-20360)
    [HttpPost("/api/map-query-dealer-member/create"), HttpPost("/Map_QueryDealer_Member/Create"),
     HttpPost("/MapQueryDealerMember/WA_Map_QueryDealer_Member_Create")]
    public async Task<IActionResult> Create([FromBody] MapQueryDealerMemberCreateReq? req)
    {
        if (req == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_QueryDealer_Member_Create, Message = "Thiếu payload Map_QueryDealer_Member." });

        var src = req.Map_QueryDealer_Member ?? req;
        var dlcp = (src.DLCPCode ?? "").Trim();
        var memberNo = (src.MemberNo ?? "").Trim();
        var phoneNo = (src.PhoneNo ?? "").Trim();

        var member = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo == memberNo);
        if (member == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {memberNo}." });

        if (!string.Equals(member.RegisStatus, LoyaltyConst.RegisStatus.Finish, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = "Hội viên chưa hoàn tất đăng ký (FINISH)." });

        if (!string.Equals(member.MemberStatus, LoyaltyConst.MemberStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = "Hội viên chưa được duyệt (APPROVE)." });

        if (string.IsNullOrWhiteSpace(dlcp))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_QueryDealer_Member_Create_InvalidDLCPCode, Message = "DLCPCode không hợp lệ." });

        if (string.IsNullOrWhiteSpace(phoneNo) || !string.Equals(member.PhoneNo?.Trim(), phoneNo, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_QueryDealer_Member_Create_InvalidPhoneNo, Message = "Số điện thoại không khớp với hội viên." });

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? src.LogLUBy);
        var netId = string.IsNullOrWhiteSpace(src.NetworkID) ? "3253935000" : src.NetworkID.Trim();

        var existing = await db.MapQueryDealerMembers.FirstOrDefaultAsync(x => x.DLCPCode == dlcp && x.MemberNo == memberNo);
        if (existing != null)
        {
            // Master.Loyalty.cs:20313 — giữ nguyên QueryDate gốc khi đại lý truy vấn lại
            if (src.Remark != null) existing.Remark = src.Remark.Trim();
            existing.FlagActive = "1";
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;
            await db.SaveChangesAsync();
            return Ok(new { Success = true, Action = "UPDATE", Data = existing });
        }

        var entity = new MapQueryDealerMemberEntity
        {
            DLCPCode = dlcp,
            MemberNo = memberNo,
            NetworkID = netId,
            QueryDate = TodayUtc(),
            Remark = src.Remark?.Trim(),
            FlagActive = "1",
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.MapQueryDealerMembers.Add(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Action = "CREATE", Data = entity });
    }

    // 3. Partial PUT Anti-Wipe
    [HttpPut("/api/map-query-dealer-member/save"), HttpPost("/api/map-query-dealer-member/save")]
    public async Task<IActionResult> SavePartial([FromBody] MapQueryDealerMemberCreateReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.DLCPCode) || string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_QueryDealer_Member_Create_InvalidDLCPCode, Message = "DLCPCode và MemberNo là bắt buộc." });

        var dlcp = req.DLCPCode.Trim();
        var memberNo = req.MemberNo.Trim();
        var existing = await db.MapQueryDealerMembers.FirstOrDefaultAsync(x => x.DLCPCode == dlcp && x.MemberNo == memberNo);
        if (existing == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Map_QueryDealer_Member_CheckDB_DLNotFound, Message = $"Không tìm thấy ({dlcp}, {memberNo})." });

        if (!string.IsNullOrWhiteSpace(req.NetworkID)) existing.NetworkID = req.NetworkID.Trim();
        if (!string.IsNullOrWhiteSpace(req.QueryDate)) existing.QueryDate = req.QueryDate.Trim();
        if (req.Remark != null) existing.Remark = req.Remark.Trim();
        if (req.FlagActive != null) existing.FlagActive = req.FlagActive == "0" ? "0" : "1";
        existing.LogLUDTimeUTC = NowUtc();
        existing.LogLUBy = Actor(req.WAUserCode ?? req.LogLUBy);

        await db.SaveChangesAsync();
        return Ok(new { Success = true, Action = "UPDATE", Data = existing });
    }

    // 4. Delete
    [HttpPost("/api/map-query-dealer-member/delete"), HttpDelete("/api/map-query-dealer-member/delete")]
    public async Task<IActionResult> Delete([FromBody] MapQueryDealerMemberKeyReq? body = null, [FromQuery] string? DLCPCode = null, [FromQuery] string? MemberNo = null)
    {
        var dlcp = (body?.DLCPCode ?? DLCPCode ?? "").Trim();
        var memberNo = (body?.MemberNo ?? MemberNo ?? "").Trim();
        if (string.IsNullOrWhiteSpace(dlcp) || string.IsNullOrWhiteSpace(memberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Map_QueryDealer_Member_Create_InvalidDLCPCode, Message = "DLCPCode và MemberNo là bắt buộc." });

        var existing = await db.MapQueryDealerMembers.FirstOrDefaultAsync(x => x.DLCPCode == dlcp && x.MemberNo == memberNo);
        if (existing == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Map_QueryDealer_Member_CheckDB_DLNotFound, Message = $"Không tìm thấy ({dlcp}, {memberNo})." });

        db.MapQueryDealerMembers.Remove(existing);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Deleted = new { DLCPCode = dlcp, MemberNo = memberNo } });
    }
}

public class MapQueryDealerMemberGetReq
{
    public string? DLCPCode { get; set; }
    public string? MemberNo { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
}

public class MapQueryDealerMemberCreateReq
{
    public string? DLCPCode { get; set; }
    public string? MemberNo { get; set; }
    public string? NetworkID { get; set; }
    public string? QueryDate { get; set; }
    public string? PhoneNo { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
    public MapQueryDealerMemberCreateReq? Map_QueryDealer_Member { get; set; }
}

public class MapQueryDealerMemberKeyReq
{
    public string? DLCPCode { get; set; }
    public string? MemberNo { get; set; }
}
