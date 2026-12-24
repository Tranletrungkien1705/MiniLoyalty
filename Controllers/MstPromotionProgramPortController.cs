using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstPromotionProgramController.cs &amp; Master.Loyalty.cs:13179-14400 — Mst_PromotionProgram, Mst_PromotionProgramDtl, Mst_PromotionProgramSpec
/// (WA_Mst_PromotionProgram_Get / WA_Mst_PromotionProgram_Save / Update / Delete + EffDateStart &gt; today delete guard + partial PUT anti-wipe).
/// </summary>
[Authorize]
public class MstPromotionProgramController(AppDbContext db) : ControllerBase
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

    private static object ProjectHeader(MstPromotionProgramEntity x, int rowSeq = 0) => new
    {
        MyIdxSeq = rowSeq,
        x.PrProgramCode,
        x.NetworkID,
        x.OrgID,
        x.PrProgramName,
        x.EffDateStart,
        x.EffDateEnd,
        x.LUDTime,
        x.LUBy,
        x.FlagActive,
        x.ListDealer,
        x.FlagAllDL,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectDtl(MstPromotionProgramDtlEntity d) => new
    {
        d.PrProgramCode,
        d.CardType,
        d.NetworkID,
        d.OrgID,
        d.Qty,
        d.Unit,
        d.LUDTime,
        d.LUBy,
        d.FlagActive,
        d.Remark,
        d.LogLUDTimeUTC,
        d.LogLUBy
    };

    private static object ProjectSpec(MstPromotionProgramSpecEntity s) => new
    {
        s.PrProgramCode,
        s.DLCode,
        s.NetworkID,
        s.OrgID,
        s.FlagActive,
        s.Remark,
        s.LogLUDTimeUTC,
        s.LogLUBy
    };

    // 1. WA_Mst_PromotionProgram_Get (Master.Loyalty.cs:13997)
    [HttpGet("/api/mst-promotion-program/get"), HttpPost("/api/mst-promotion-program/get"),
     HttpGet("/Mst_PromotionProgram/Search"), HttpPost("/Mst_PromotionProgram/Search"),
     HttpGet("/Mst_PromotionProgram/GetAllActive"), HttpPost("/Mst_PromotionProgram/GetAllActive"),
     HttpGet("/Mst_PromotionProgram/GetByPrProgramCode"), HttpPost("/Mst_PromotionProgram/GetByPrProgramCode"),
     HttpPost("/MstPromotionProgram/WA_Mst_PromotionProgram_Get")]
    public async Task<IActionResult> Get([FromBody] MstPromotionProgramSearchReq? body = null, [FromQuery] MstPromotionProgramSearchReq? query = null)
    {
        var req = body ?? query ?? new MstPromotionProgramSearchReq();
        var q = db.MstPromotionPrograms.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.PrProgramCode))
        {
            var code = req.PrProgramCode.Trim();
            q = q.Where(x => x.PrProgramCode == code);
        }
        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flags = req.FlagActive.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (flags.Count > 0) q = q.Where(x => flags.Contains(x.FlagActive));
        }
        if (!string.IsNullOrWhiteSpace(req.FlagAllDL))
        {
            var fa = req.FlagAllDL.Trim();
            q = q.Where(x => x.FlagAllDL == fa);
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            var patRaw = $"%{req.KeyWord.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.PrProgramCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.PrProgramName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.PrProgramName, patRaw, "\\") ||
                (x.Remark != null && (EF.Functions.Like(x.Remark.ToLower(), pat, "\\") || EF.Functions.Like(x.Remark, patRaw, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderByDescending(x => x.LogLUDTimeUTC).ThenBy(x => x.PrProgramCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var codes = rows.Select(x => x.PrProgramCode).ToList();
        var dtls = codes.Count == 0
            ? []
            : await db.MstPromotionProgramDtls.AsNoTracking()
                .Where(d => codes.Contains(d.PrProgramCode))
                .OrderBy(d => d.PrProgramCode).ThenBy(d => d.CardType)
                .ToListAsync();
        var specs = codes.Count == 0
            ? []
            : await db.MstPromotionProgramSpecs.AsNoTracking()
                .Where(s => codes.Contains(s.PrProgramCode))
                .OrderBy(s => s.PrProgramCode).ThenBy(s => s.DLCode)
                .ToListAsync();

        var projected = rows.Select((r, idx) => ProjectHeader(r, pageIndex * pageSize + idx + 1)).ToList();
        var projectedDtls = dtls.Select(ProjectDtl).ToList();
        var projectedSpecs = specs.Select(ProjectSpec).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPromotionProgramController.cs::WA_Mst_PromotionProgram_Get — Mst_PromotionProgram",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_PromotionProgram = projected,
            Lst_Mst_PromotionProgramDtl = projectedDtls,
            Lst_Mst_PromotionProgramSpec = projectedSpecs,
            Data = new
            {
                Mst_PromotionProgram = projected.FirstOrDefault(),
                Lst_Mst_PromotionProgram = projected,
                Lst_Mst_PromotionProgramDtl = projectedDtls,
                Lst_Mst_PromotionProgramSpec = projectedSpecs,
                Total = myCount
            }
        });
    }

    // 2. WA_Mst_PromotionProgram_Save (Master.Loyalty.cs:13179-13825)
    [HttpPost("/api/mst-promotion-program/save"), HttpPut("/api/mst-promotion-program/save"),
     HttpPost("/Mst_PromotionProgram/Save"), HttpPut("/Mst_PromotionProgram/Save"),
     HttpPost("/MstPromotionProgram/WA_Mst_PromotionProgram_Save")]
    public async Task<IActionResult> Save([FromBody] MstPromotionProgramSaveReq? req)
    {
        if (req == null || req.Mst_PromotionProgram == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_PromotionProgram_Save, Message = "Thiếu payload Mst_PromotionProgram." });

        var hdr = req.Mst_PromotionProgram;
        var code = hdr.PrProgramCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_PromotionProgram_Save, Message = "Thiếu PrProgramCode." });

        var isDelete = string.Equals(req.FlagIsDelete?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "Y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

        if (isDelete)
            return await DeleteInternal(code);

        var existing = await db.MstPromotionPrograms.FirstOrDefaultAsync(x => x.PrProgramCode == code);
        var name = hdr.PrProgramName?.Trim() ?? existing?.PrProgramName ?? "";
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_PromotionProgram_SaveX_InvalidPrProgramName,
                Message = "Thiếu tên chương trình PrProgramName."
            });
        }

        if (req.Lst_Mst_PromotionProgramDtl == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_PromotionProgram_SaveX_Input_Mst_PromotionProgramDtlTblNotFound,
                Message = "Thiếu bảng chi tiết Lst_Mst_PromotionProgramDtl."
            });
        }

        if (req.Lst_Mst_PromotionProgramSpec == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_PromotionProgram_Save_Input_Mst_PromotionProgramSpecTblNotFound,
                Message = "Thiếu bảng phạm vi đại lý Lst_Mst_PromotionProgramSpec."
            });
        }

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? hdr.LogLUBy);
        var networkId = string.IsNullOrWhiteSpace(hdr.NetworkID) ? (req.NetworkID?.Trim() ?? existing?.NetworkID ?? "3253935000") : hdr.NetworkID.Trim();
        var orgId = string.IsNullOrWhiteSpace(hdr.OrgID) ? (req.OrgID?.Trim() ?? existing?.OrgID ?? "3253935000") : hdr.OrgID.Trim();

        var cols = (req.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpdate(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_PROMOTIONPROGRAM.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            if (existing == null)
            {
                existing = new MstPromotionProgramEntity
                {
                    PrProgramCode = code,
                    NetworkID = networkId,
                    OrgID = orgId,
                    PrProgramName = name,
                    EffDateStart = string.IsNullOrWhiteSpace(hdr.EffDateStart) ? now[..10] : hdr.EffDateStart.Trim(),
                    EffDateEnd = string.IsNullOrWhiteSpace(hdr.EffDateEnd) ? LoyaltyConst.DateTimeSpecial.DateMax : hdr.EffDateEnd.Trim(),
                    LUDTime = now,
                    LUBy = actor,
                    FlagActive = string.IsNullOrWhiteSpace(hdr.FlagActive) ? "1" : hdr.FlagActive.Trim(),
                    ListDealer = hdr.ListDealer?.Trim(),
                    FlagAllDL = string.IsNullOrWhiteSpace(hdr.FlagAllDL) ? "1" : hdr.FlagAllDL.Trim(),
                    Remark = hdr.Remark?.Trim(),
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.MstPromotionPrograms.Add(existing);
            }
            else
            {
                if (ShouldUpdate("PrProgramName", hdr.PrProgramName)) existing.PrProgramName = name;
                if (ShouldUpdate("EffDateStart", hdr.EffDateStart) && !string.IsNullOrWhiteSpace(hdr.EffDateStart))
                    existing.EffDateStart = hdr.EffDateStart.Trim();
                if (ShouldUpdate("EffDateEnd", hdr.EffDateEnd) && !string.IsNullOrWhiteSpace(hdr.EffDateEnd))
                    existing.EffDateEnd = hdr.EffDateEnd.Trim();
                if (ShouldUpdate("FlagAllDL", hdr.FlagAllDL) && !string.IsNullOrWhiteSpace(hdr.FlagAllDL))
                    existing.FlagAllDL = hdr.FlagAllDL.Trim();
                if (ShouldUpdate("FlagActive", hdr.FlagActive) && !string.IsNullOrWhiteSpace(hdr.FlagActive))
                    existing.FlagActive = hdr.FlagActive.Trim();
                if (ShouldUpdate("ListDealer", hdr.ListDealer) && hdr.ListDealer != null)
                    existing.ListDealer = hdr.ListDealer.Trim();
                if (ShouldUpdate("Remark", hdr.Remark) && hdr.Remark != null)
                    existing.Remark = hdr.Remark.Trim();
                existing.LUDTime = now;
                existing.LUBy = actor;
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
            }

            if (!hasColFilter)
            {
                var oldDtls = await db.MstPromotionProgramDtls.Where(d => d.PrProgramCode == code).ToListAsync();
                db.MstPromotionProgramDtls.RemoveRange(oldDtls);
                var oldSpecs = await db.MstPromotionProgramSpecs.Where(s => s.PrProgramCode == code).ToListAsync();
                db.MstPromotionProgramSpecs.RemoveRange(oldSpecs);
                await db.SaveChangesAsync();

                foreach (var d in req.Lst_Mst_PromotionProgramDtl)
                {
                    var ct = d.CardType?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(ct)) continue;
                    db.MstPromotionProgramDtls.Add(new MstPromotionProgramDtlEntity
                    {
                        PrProgramCode = code,
                        CardType = ct,
                        NetworkID = networkId,
                        OrgID = orgId,
                        Qty = d.Qty ?? 0,
                        Unit = d.Unit?.Trim() ?? "Lần",
                        LUDTime = now,
                        LUBy = actor,
                        FlagActive = string.IsNullOrWhiteSpace(d.FlagActive) ? "1" : d.FlagActive.Trim(),
                        Remark = d.Remark?.Trim(),
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }

                foreach (var s in req.Lst_Mst_PromotionProgramSpec)
                {
                    var dl = s.DLCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(dl)) continue;
                    db.MstPromotionProgramSpecs.Add(new MstPromotionProgramSpecEntity
                    {
                        PrProgramCode = code,
                        DLCode = dl,
                        NetworkID = networkId,
                        OrgID = orgId,
                        FlagActive = string.IsNullOrWhiteSpace(s.FlagActive) ? "1" : s.FlagActive.Trim(),
                        Remark = s.Remark?.Trim(),
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        var dtlSaved = await db.MstPromotionProgramDtls.AsNoTracking().Where(d => d.PrProgramCode == code).ToListAsync();
        var specSaved = await db.MstPromotionProgramSpecs.AsNoTracking().Where(s => s.PrProgramCode == code).ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPromotionProgramController.cs::WA_Mst_PromotionProgram_Save — Mst_PromotionProgram",
            Mst_PromotionProgram = ProjectHeader(existing, 1),
            Lst_Mst_PromotionProgramDtl = dtlSaved.Select(ProjectDtl).ToList(),
            Lst_Mst_PromotionProgramSpec = specSaved.Select(ProjectSpec).ToList()
        });
    }

    // 3. Update (hỗ trợ Mst_PromotionProgramController.cs:480 — nếu FlagActive=='0' cập nhật EffDateEnd + partial PUT anti-wipe)
    [HttpPost("/api/mst-promotion-program/update"), HttpPut("/api/mst-promotion-program/update"),
     HttpPost("/Mst_PromotionProgram/Update"), HttpPut("/Mst_PromotionProgram/Update")]
    public async Task<IActionResult> Update([FromBody] MstPromotionProgramSaveReq? req)
    {
        if (req == null || req.Mst_PromotionProgram == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_PromotionProgram_Save, Message = "Thiếu payload Mst_PromotionProgram." });

        var hdr = req.Mst_PromotionProgram;
        var code = hdr.PrProgramCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_PromotionProgram_Save, Message = "Thiếu PrProgramCode." });

        var existing = await db.MstPromotionPrograms.FirstOrDefaultAsync(x => x.PrProgramCode == code);
        if (existing == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_PromotionProgram_CheckDB_PrProgramCodeNotFound, Message = $"Không tìm thấy chương trình '{code}'." });

        if (string.Equals(hdr.FlagActive?.Trim(), "0", StringComparison.Ordinal) && string.IsNullOrWhiteSpace(hdr.EffDateEnd))
            hdr.EffDateEnd = NowUtc();

        req.Lst_Mst_PromotionProgramDtl ??= [];
        req.Lst_Mst_PromotionProgramSpec ??= [];
        if (string.IsNullOrWhiteSpace(req.Ft_Cols_Upd) && req.Lst_Mst_PromotionProgramDtl.Count == 0 && req.Lst_Mst_PromotionProgramSpec.Count == 0)
        {
            // Partial header update without wiping existing Dtl/Spec
            var updCols = new List<string>();
            if (hdr.PrProgramName != null) updCols.Add("Mst_PromotionProgram.PrProgramName");
            if (hdr.EffDateStart != null) updCols.Add("Mst_PromotionProgram.EffDateStart");
            if (hdr.EffDateEnd != null) updCols.Add("Mst_PromotionProgram.EffDateEnd");
            if (hdr.FlagAllDL != null) updCols.Add("Mst_PromotionProgram.FlagAllDL");
            if (hdr.FlagActive != null) updCols.Add("Mst_PromotionProgram.FlagActive");
            if (hdr.ListDealer != null) updCols.Add("Mst_PromotionProgram.ListDealer");
            if (hdr.Remark != null) updCols.Add("Mst_PromotionProgram.Remark");
            if (updCols.Count > 0) req.Ft_Cols_Upd = string.Join(",", updCols);
        }

        return await Save(req);
    }

    // 4. Delete (Master.Loyalty.cs:13300-13330 — chặn xóa nếu EffDateStart > today)
    [HttpPost("/api/mst-promotion-program/delete"), HttpDelete("/api/mst-promotion-program/delete"),
     HttpPost("/Mst_PromotionProgram/Delete")]
    public async Task<IActionResult> Delete([FromBody] MstPromotionProgramDeleteReq? body = null, [FromQuery] string? prProgramCode = null)
    {
        var code = (body?.PrProgramCode ?? body?.Mst_PromotionProgram?.PrProgramCode ?? prProgramCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_PromotionProgram_Save, Message = "Thiếu PrProgramCode." });

        return await DeleteInternal(code);
    }

    private async Task<IActionResult> DeleteInternal(string code)
    {
        var existing = await db.MstPromotionPrograms.FirstOrDefaultAsync(x => x.PrProgramCode == code);
        if (existing == null)
        {
            return Ok(new { Success = true, Provenance = "port 1:1 MstPromotionProgramController.cs::Delete — Mst_PromotionProgram", PrProgramCode = code });
        }

        var nowUtc = NowUtc();
        // Master.Loyalty.cs:13307: chặn xóa khi t.EffDateStart > today
        if (string.CompareOrdinal(existing.EffDateStart ?? "", nowUtc) > 0)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_PromotionProgram_SaveX_InvalidEffDateStart,
                Message = $"Không được xóa chương trình '{code}' có EffDateStart ({existing.EffDateStart}) > hiện tại."
            });
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var specs = await db.MstPromotionProgramSpecs.Where(s => s.PrProgramCode == code).ToListAsync();
            db.MstPromotionProgramSpecs.RemoveRange(specs);
            var dtls = await db.MstPromotionProgramDtls.Where(d => d.PrProgramCode == code).ToListAsync();
            db.MstPromotionProgramDtls.RemoveRange(dtls);
            db.MstPromotionPrograms.Remove(existing);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return Ok(new { Success = true, Provenance = "port 1:1 MstPromotionProgramController.cs::Delete — Mst_PromotionProgram", PrProgramCode = code });
    }
}

public class MstPromotionProgramSearchReq
{
    public string? PrProgramCode { get; set; }
    public string? OrgID { get; set; }
    public string? FlagActive { get; set; }
    public string? FlagAllDL { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstPromotionProgramSaveReq
{
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? WAUserCode { get; set; }
    public string? FlagIsDelete { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstPromotionProgramItemReq? Mst_PromotionProgram { get; set; }
    public List<MstPromotionProgramDtlReq>? Lst_Mst_PromotionProgramDtl { get; set; }
    public List<MstPromotionProgramSpecReq>? Lst_Mst_PromotionProgramSpec { get; set; }
}

public class MstPromotionProgramDeleteReq
{
    public string? PrProgramCode { get; set; }
    public MstPromotionProgramItemReq? Mst_PromotionProgram { get; set; }
}

public class MstPromotionProgramItemReq
{
    public string? PrProgramCode { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? PrProgramName { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public string? FlagActive { get; set; }
    public string? ListDealer { get; set; }
    public string? FlagAllDL { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstPromotionProgramDtlReq
{
    public string? CardType { get; set; }
    public double? Qty { get; set; }
    public string? Unit { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
}

public class MstPromotionProgramSpecReq
{
    public string? DLCode { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
}
