using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstAgentController.cs &amp; MasterData.cs:11016-12340 — Mst_Agent
/// (WA_Mst_Agent_Get / WA_Mst_Agent_Create / WA_Mst_Agent_Update / WA_Mst_Agent_Delete).
/// </summary>
[Authorize]
public class MstAgentController(AppDbContext db) : ControllerBase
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

    private async Task<List<object>> ProjectAgentsAsync(List<MstAgentEntity> rows)
    {
        var provinces = (await db.MstProvinces.AsNoTracking().ToListAsync())
            .ToDictionary(p => p.ProvinceCode, p => p, StringComparer.OrdinalIgnoreCase);
        var districts = (await db.MstDistricts.AsNoTracking().ToListAsync())
            .ToDictionary(d => $"{d.ProvinceCode}|{d.DistrictCode}", d => d, StringComparer.OrdinalIgnoreCase);

        return rows.Select(a =>
        {
            provinces.TryGetValue(a.ProvinceCode, out var mp);
            districts.TryGetValue($"{a.ProvinceCode}|{a.DistrictCode}", out var md);
            return (object)new
            {
                a.AgentCode,
                a.NetworkID,
                a.ProvinceCode,
                a.DistrictCode,
                a.AgentName,
                a.AgentAddress,
                a.FlagActive,
                a.LogLUDTimeUTC,
                a.LogLUBy,
                md_DistrictCode = md?.DistrictCode ?? a.DistrictCode,
                md_DistrictName = md?.DistrictName,
                mp_ProvinceCode = mp?.ProvinceCode ?? a.ProvinceCode,
                mp_ProvinceName = mp?.ProvinceName
            };
        }).ToList();
    }

    [HttpGet("/api/mst-agent/locations"), HttpPost("/api/mst-agent/locations")]
    public async Task<IActionResult> Locations()
    {
        var provinces = await db.MstProvinces.AsNoTracking().OrderBy(p => p.ProvinceCode).ToListAsync();
        var districts = await db.MstDistricts.AsNoTracking().OrderBy(d => d.ProvinceCode).ThenBy(d => d.DistrictCode).ToListAsync();
        return Ok(new { Success = true, Lst_Mst_Province = provinces, Lst_Mst_District = districts });
    }

    // 1. WA_Mst_Agent_Get (MasterData.cs:11385)
    [HttpGet("/api/mst-agent/get"), HttpPost("/api/mst-agent/get"),
     HttpGet("/Mst_Agent/Get"), HttpPost("/Mst_Agent/Get"),
     HttpPost("/MstAgent/WA_Mst_Agent_Get")]
    public async Task<IActionResult> Get([FromBody] MstAgentSearchReq? body = null, [FromQuery] MstAgentSearchReq? query = null)
    {
        var req = body ?? query ?? new MstAgentSearchReq();
        var q = db.MstAgents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.AgentCode))
        {
            var ac = req.AgentCode.Trim();
            q = q.Where(x => x.AgentCode == ac);
        }
        if (!string.IsNullOrWhiteSpace(req.ProvinceCode))
        {
            var pc = req.ProvinceCode.Trim();
            q = q.Where(x => x.ProvinceCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(req.DistrictCode))
        {
            var dc = req.DistrictCode.Trim();
            q = q.Where(x => x.DistrictCode == dc);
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
                EF.Functions.Like(x.AgentCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.AgentName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.AgentName, patRaw, "\\") ||
                (x.AgentAddress != null && EF.Functions.Like(x.AgentAddress.ToLower(), pat, "\\")));
        }

        var rows = await q.OrderBy(x => x.AgentCode).AsNoTracking().ToListAsync();
        var projected = await ProjectAgentsAsync(rows);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstAgentController.cs::WA_Mst_Agent_Get — Mst_Agent",
            MySummaryTable = new { MyCount = projected.Count },
            Lst_Mst_Agent = projected,
            Data = new { Lst_Mst_Agent = projected, Total = projected.Count }
        });
    }

    // 2. WA_Mst_Agent_Create (MasterData.cs:11479 & 11683)
    [HttpPost("/api/mst-agent/create"), HttpPost("/Mst_Agent/Create"),
     HttpPost("/MstAgent/WA_Mst_Agent_Create")]
    public async Task<IActionResult> Create([FromBody] MstAgentReq? req)
    {
        var src = req?.Mst_Agent ?? req;
        var code = (src?.AgentCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Agent_Create_InvalidAgentCode, Message = "AgentCode không hợp lệ." });

        if (await db.MstAgents.AnyAsync(x => x.AgentCode == code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Agent_CheckDB_AgentCodeExist, Message = $"AgentCode '{code}' đã tồn tại." });

        var name = (src?.AgentName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Agent_Create_InvalidAgentName, Message = "AgentName không được để trống." });

        var entity = new MstAgentEntity
        {
            AgentCode = code,
            NetworkID = string.IsNullOrWhiteSpace(src?.NetworkID) ? "3253935000" : src!.NetworkID!.Trim(),
            ProvinceCode = string.IsNullOrWhiteSpace(src?.ProvinceCode) ? "01" : src!.ProvinceCode!.Trim(),
            DistrictCode = string.IsNullOrWhiteSpace(src?.DistrictCode) ? "009" : src!.DistrictCode!.Trim(),
            AgentName = name,
            AgentAddress = src?.AgentAddress?.Trim(),
            FlagActive = "1",
            LogLUDTimeUTC = NowUtc(),
            LogLUBy = Actor(req?.WAUserCode ?? src?.LogLUBy)
        };
        db.MstAgents.Add(entity);
        await db.SaveChangesAsync();

        var projected = await ProjectAgentsAsync([entity]);
        return Ok(new { Success = true, Action = "CREATE", Data = projected[0] });
    }

    // 3. WA_Mst_Agent_Update (MasterData.cs:11790 & 11998) + Partial PUT Anti-Wipe
    [HttpPost("/api/mst-agent/update"), HttpPut("/api/mst-agent/update"),
     HttpPost("/Mst_Agent/Update"), HttpPut("/Mst_Agent/Update"),
     HttpPost("/MstAgent/WA_Mst_Agent_Update")]
    public async Task<IActionResult> Update([FromBody] MstAgentReq? req)
    {
        var src = req?.Mst_Agent ?? req;
        var code = (src?.AgentCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Agent_CheckDB_AgentCodeNotFound, Message = "Thiếu AgentCode." });

        var existing = await db.MstAgents.FirstOrDefaultAsync(x => x.AgentCode == code);
        if (existing == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Agent_CheckDB_AgentCodeNotFound, Message = $"Không tìm thấy AgentCode '{code}'." });

        var ftCols = (req?.Ft_Cols_Upd ?? "").Trim();
        var hasExplicitCols = !string.IsNullOrWhiteSpace(ftCols);
        bool ShouldUpdate(string col) => !hasExplicitCols || ftCols.Contains(col, StringComparison.OrdinalIgnoreCase);

        if (ShouldUpdate("Mst_Agent.AgentName") && src?.AgentName != null)
        {
            var newName = src.AgentName.Trim();
            if (string.IsNullOrWhiteSpace(newName))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Agent_Update_InvalidAgentName, Message = "AgentName không hợp lệ." });
            existing.AgentName = newName;
        }
        if (ShouldUpdate("Mst_Agent.AgentAddress") && src?.AgentAddress != null)
            existing.AgentAddress = src.AgentAddress.Trim();
        if (ShouldUpdate("Mst_Agent.FlagActive") && src?.FlagActive != null)
            existing.FlagActive = src.FlagActive == "0" ? "0" : "1";
        if (ShouldUpdate("Mst_Agent.ProvinceCode") && !string.IsNullOrWhiteSpace(src?.ProvinceCode))
            existing.ProvinceCode = src.ProvinceCode.Trim();
        if (ShouldUpdate("Mst_Agent.DistrictCode") && !string.IsNullOrWhiteSpace(src?.DistrictCode))
            existing.DistrictCode = src.DistrictCode.Trim();

        existing.LogLUDTimeUTC = NowUtc();
        existing.LogLUBy = Actor(req?.WAUserCode ?? src?.LogLUBy);

        await db.SaveChangesAsync();
        var projected = await ProjectAgentsAsync([existing]);
        return Ok(new { Success = true, Action = "UPDATE", Data = projected[0] });
    }

    // 4. WA_Mst_Agent_Delete (MasterData.cs:12096 & 12284)
    [HttpPost("/api/mst-agent/delete"), HttpDelete("/api/mst-agent/delete"),
     HttpPost("/Mst_Agent/Delete"), HttpPost("/MstAgent/WA_Mst_Agent_Delete")]
    public async Task<IActionResult> Delete([FromBody] MstAgentReq? body = null, [FromQuery] string? AgentCode = null)
    {
        var code = (body?.Mst_Agent?.AgentCode ?? body?.AgentCode ?? AgentCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Agent_CheckDB_AgentCodeNotFound, Message = "AgentCode là bắt buộc." });

        var existing = await db.MstAgents.FirstOrDefaultAsync(x => x.AgentCode == code);
        if (existing == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Agent_CheckDB_AgentCodeNotFound, Message = $"Không tìm thấy AgentCode '{code}'." });

        db.MstAgents.Remove(existing);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Deleted = code });
    }
}

public class MstAgentSearchReq
{
    public string? AgentCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
}

public class MstAgentReq
{
    public string? AgentCode { get; set; }
    public string? NetworkID { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? AgentName { get; set; }
    public string? AgentAddress { get; set; }
    public string? FlagActive { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
    public MstAgentReq? Mst_Agent { get; set; }
}
