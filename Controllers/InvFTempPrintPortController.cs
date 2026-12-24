using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 InvFTempPrintController.cs &amp; MasterData.cs:45306-46050 — InvF_TempPrint &amp; Mst_TempPrintType
/// (WA_InvF_TempPrint_Get + Save partial PUT anti-wipe + Delete).
/// </summary>
[Authorize]
public class InvFTempPrintController(AppDbContext db) : ControllerBase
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

    private static object Project(InvFTempPrintEntity x, Dictionary<string, string> typeNames) => new
    {
        x.IF_TempPrintNo,
        x.NetworkID,
        x.OrgID,
        x.TempPrintType,
        TempPrintName = typeNames.TryGetValue(x.TempPrintType, out var tn) ? tn : x.TempPrintType,
        TempPrintTypeName = typeNames.TryGetValue(x.TempPrintType, out var tn2) ? tn2 : x.TempPrintType,
        x.IF_TempPrintName,
        x.LogoFilePath,
        x.BackgroundFilePath,
        x.TempPrintBody,
        x.NNTName,
        x.NNTAddress,
        x.NNTPhone,
        x.NNTFax,
        x.NNTEmail,
        x.NNTWebsite,
        x.NNTBankName,
        x.NNTAccNo,
        x.CreateDTimeUTC,
        x.CreateBy,
        x.Remark,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_InvF_TempPrint_Get (MasterData.cs:45627)
    [HttpGet("/api/invf-temp-print/get"), HttpPost("/api/invf-temp-print/get"),
     HttpGet("/InvF_TempPrint/Get"), HttpPost("/InvF_TempPrint/Get"),
     HttpPost("/InvFTempPrint/WA_InvF_TempPrint_Get")]
    public async Task<IActionResult> Get([FromBody] InvFTempPrintSearchReq? body = null, [FromQuery] InvFTempPrintSearchReq? query = null)
    {
        var req = body ?? query ?? new InvFTempPrintSearchReq();
        var q = db.InvFTempPrints.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.IF_TempPrintNo))
        {
            var no = req.IF_TempPrintNo.Trim();
            q = q.Where(x => x.IF_TempPrintNo == no);
        }
        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.TempPrintType))
        {
            var tp = req.TempPrintType.Trim();
            q = q.Where(x => x.TempPrintType == tp);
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
                EF.Functions.Like(x.IF_TempPrintNo.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.IF_TempPrintName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.IF_TempPrintName, patRaw, "\\") ||
                (x.NNTName != null && EF.Functions.Like(x.NNTName.ToLower(), pat, "\\")));
        }

        var rows = await q.OrderByDescending(x => x.IF_TempPrintNo).AsNoTracking().ToListAsync();
        var types = await db.MstTempPrintTypes.AsNoTracking().ToListAsync();
        var typeNames = types.ToDictionary(t => t.TempPrintType, t => t.TempPrintName, StringComparer.OrdinalIgnoreCase);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 InvFTempPrintController.cs::WA_InvF_TempPrint_Get — InvF_TempPrint",
            MySummaryTable = new { MyCount = rows.Count },
            Lst_InvF_TempPrint = rows.Select(r => Project(r, typeNames)).ToList(),
            Lst_Mst_TempPrintType = types,
            Data = new { Lst_InvF_TempPrint = rows.Select(r => Project(r, typeNames)).ToList(), Total = rows.Count }
        });
    }

    [HttpGet("/api/invf-temp-print/types"), HttpPost("/api/invf-temp-print/types")]
    public async Task<IActionResult> GetTypes()
    {
        var types = await db.MstTempPrintTypes.AsNoTracking().OrderBy(x => x.TempPrintType).ToListAsync();
        return Ok(new { Success = true, Lst_Mst_TempPrintType = types });
    }

    // 2. Save (Create / Partial PUT Anti-Wipe)
    [HttpPost("/api/invf-temp-print/save"), HttpPut("/api/invf-temp-print/save"),
     HttpPost("/InvF_TempPrint/Save"), HttpPut("/InvF_TempPrint/Save")]
    public async Task<IActionResult> Save([FromBody] InvFTempPrintSaveReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.IF_TempPrintNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.InvF_TempPrint_Get, Message = "IF_TempPrintNo là bắt buộc." });

        var no = req.IF_TempPrintNo.Trim();
        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? req.LogLUBy);
        var existing = await db.InvFTempPrints.FirstOrDefaultAsync(x => x.IF_TempPrintNo == no);

        if (existing == null)
        {
            if (string.IsNullOrWhiteSpace(req.IF_TempPrintName))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.InvF_TempPrint_Get, Message = "IF_TempPrintName là bắt buộc khi tạo mới." });

            var entity = new InvFTempPrintEntity
            {
                IF_TempPrintNo = no,
                NetworkID = string.IsNullOrWhiteSpace(req.NetworkID) ? "3253935000" : req.NetworkID.Trim(),
                OrgID = string.IsNullOrWhiteSpace(req.OrgID) ? "3253935000" : req.OrgID.Trim(),
                TempPrintType = string.IsNullOrWhiteSpace(req.TempPrintType) ? "RO" : req.TempPrintType.Trim(),
                IF_TempPrintName = req.IF_TempPrintName.Trim(),
                LogoFilePath = req.LogoFilePath?.Trim(),
                BackgroundFilePath = req.BackgroundFilePath?.Trim(),
                TempPrintBody = req.TempPrintBody,
                NNTName = req.NNTName?.Trim(),
                NNTAddress = req.NNTAddress?.Trim(),
                NNTPhone = req.NNTPhone?.Trim(),
                NNTFax = req.NNTFax?.Trim(),
                NNTEmail = req.NNTEmail?.Trim(),
                NNTWebsite = req.NNTWebsite?.Trim(),
                NNTBankName = req.NNTBankName?.Trim(),
                NNTAccNo = req.NNTAccNo?.Trim(),
                CreateDTimeUTC = now,
                CreateBy = actor,
                Remark = req.Remark?.Trim(),
                FlagActive = req.FlagActive == "0" ? "0" : "1",
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.InvFTempPrints.Add(entity);
            await db.SaveChangesAsync();
            var types = await db.MstTempPrintTypes.AsNoTracking().ToListAsync();
            var typeNames = types.ToDictionary(t => t.TempPrintType, t => t.TempPrintName, StringComparer.OrdinalIgnoreCase);
            return Ok(new { Success = true, Action = "CREATE", Data = Project(entity, typeNames) });
        }

        // Partial PUT anti-wipe
        if (!string.IsNullOrWhiteSpace(req.NetworkID)) existing.NetworkID = req.NetworkID.Trim();
        if (!string.IsNullOrWhiteSpace(req.OrgID)) existing.OrgID = req.OrgID.Trim();
        if (!string.IsNullOrWhiteSpace(req.TempPrintType)) existing.TempPrintType = req.TempPrintType.Trim();
        if (req.IF_TempPrintName != null) existing.IF_TempPrintName = req.IF_TempPrintName.Trim();
        if (req.LogoFilePath != null) existing.LogoFilePath = req.LogoFilePath.Trim();
        if (req.BackgroundFilePath != null) existing.BackgroundFilePath = req.BackgroundFilePath.Trim();
        if (req.TempPrintBody != null) existing.TempPrintBody = req.TempPrintBody;
        if (req.NNTName != null) existing.NNTName = req.NNTName.Trim();
        if (req.NNTAddress != null) existing.NNTAddress = req.NNTAddress.Trim();
        if (req.NNTPhone != null) existing.NNTPhone = req.NNTPhone.Trim();
        if (req.NNTFax != null) existing.NNTFax = req.NNTFax.Trim();
        if (req.NNTEmail != null) existing.NNTEmail = req.NNTEmail.Trim();
        if (req.NNTWebsite != null) existing.NNTWebsite = req.NNTWebsite.Trim();
        if (req.NNTBankName != null) existing.NNTBankName = req.NNTBankName.Trim();
        if (req.NNTAccNo != null) existing.NNTAccNo = req.NNTAccNo.Trim();
        if (req.Remark != null) existing.Remark = req.Remark.Trim();
        if (req.FlagActive != null) existing.FlagActive = req.FlagActive == "0" ? "0" : "1";
        existing.LogLUDTimeUTC = now;
        existing.LogLUBy = actor;

        await db.SaveChangesAsync();
        var tList = await db.MstTempPrintTypes.AsNoTracking().ToListAsync();
        var tMap = tList.ToDictionary(t => t.TempPrintType, t => t.TempPrintName, StringComparer.OrdinalIgnoreCase);
        return Ok(new { Success = true, Action = "UPDATE", Data = Project(existing, tMap) });
    }

    // 3. Delete
    [HttpPost("/api/invf-temp-print/delete"), HttpDelete("/api/invf-temp-print/delete"),
     HttpPost("/InvF_TempPrint/Delete")]
    public async Task<IActionResult> Delete([FromBody] InvFTempPrintKeyReq? body = null, [FromQuery] string? IF_TempPrintNo = null)
    {
        var no = (body?.IF_TempPrintNo ?? IF_TempPrintNo ?? "").Trim();
        if (string.IsNullOrWhiteSpace(no))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.InvF_TempPrint_Get, Message = "IF_TempPrintNo là bắt buộc." });

        var existing = await db.InvFTempPrints.FirstOrDefaultAsync(x => x.IF_TempPrintNo == no);
        if (existing == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.InvF_TempPrint_Get, Message = $"Không tìm thấy mẫu in {no}." });

        db.InvFTempPrints.Remove(existing);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, Deleted = no });
    }
}

public class InvFTempPrintSearchReq
{
    public string? IF_TempPrintNo { get; set; }
    public string? OrgID { get; set; }
    public string? TempPrintType { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
}

public class InvFTempPrintSaveReq
{
    public string? IF_TempPrintNo { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? TempPrintType { get; set; }
    public string? IF_TempPrintName { get; set; }
    public string? LogoFilePath { get; set; }
    public string? BackgroundFilePath { get; set; }
    public string? TempPrintBody { get; set; }
    public string? NNTName { get; set; }
    public string? NNTAddress { get; set; }
    public string? NNTPhone { get; set; }
    public string? NNTFax { get; set; }
    public string? NNTEmail { get; set; }
    public string? NNTWebsite { get; set; }
    public string? NNTBankName { get; set; }
    public string? NNTAccNo { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? WAUserCode { get; set; }
    public string? LogLUBy { get; set; }
}

public class InvFTempPrintKeyReq
{
    public string? IF_TempPrintNo { get; set; }
}
