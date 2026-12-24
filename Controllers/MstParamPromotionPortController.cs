using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstParamPromotionController.cs &amp; Master.Loyalty.cs:11695-12450 — Mst_ParamPromotion &amp; Mst_ParamPromotionType
/// (WA_Mst_ParamPromotion_Get / WA_Mst_ParamPromotion_Save + Scoped anti-wipe + partial PUT Ft_Cols_Upd).
/// </summary>
[Authorize]
public class MstParamPromotionController(AppDbContext db) : ControllerBase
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

    private static object Project(MstParamPromotionEntity x, string? paramPrTypeName = null) => new
    {
        x.PrProgramCode,
        x.ParamPrType,
        ParamPrTypeName = paramPrTypeName,
        x.NetworkID,
        x.PrProgramName,
        x.QtyDateBefore,
        x.QtyDateAfter,
        x.FlagActive,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_ParamPromotion_Get (Master.Loyalty.cs:12170)
    [HttpGet("/api/mst-param-promotion/get"), HttpPost("/api/mst-param-promotion/get"),
     HttpGet("/Mst_ParamPromotion/Search"), HttpPost("/Mst_ParamPromotion/Search"),
     HttpGet("/Mst_ParamPromotion/GetAllActive"), HttpPost("/Mst_ParamPromotion/GetAllActive"),
     HttpGet("/Mst_ParamPromotion/GetByPrProgramCode"), HttpPost("/Mst_ParamPromotion/GetByPrProgramCode"),
     HttpPost("/MstParamPromotion/WA_Mst_ParamPromotion_Get")]
    public async Task<IActionResult> Get([FromBody] MstParamPromotionSearchReq? body = null, [FromQuery] MstParamPromotionSearchReq? query = null)
    {
        var req = body ?? query ?? new MstParamPromotionSearchReq();
        var q = db.MstParamPromotions.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.PrProgramCode))
        {
            var code = req.PrProgramCode.Trim();
            q = q.Where(x => x.PrProgramCode == code);
        }
        if (!string.IsNullOrWhiteSpace(req.ParamPrType))
        {
            var pt = req.ParamPrType.Trim();
            q = q.Where(x => x.ParamPrType == pt);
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
                EF.Functions.Like(x.PrProgramCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ParamPrType.ToLower(), pat, "\\") ||
                (x.PrProgramName != null && (EF.Functions.Like(x.PrProgramName.ToLower(), pat, "\\") || EF.Functions.Like(x.PrProgramName, patRaw, "\\"))) ||
                (x.Remark != null && EF.Functions.Like(x.Remark.ToLower(), pat, "\\")));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.PrProgramCode).ThenBy(x => x.ParamPrType)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var typeMap = await db.MstParamPromotionTypes.AsNoTracking()
            .ToDictionaryAsync(t => t.ParamPrType, t => t.ParamPrTypeName);
        var projected = rows.Select(r => Project(r, typeMap.GetValueOrDefault(r.ParamPrType))).ToList();
        var types = await db.MstParamPromotionTypes.AsNoTracking().OrderBy(t => t.ParamPrType).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstParamPromotionController.cs::WA_Mst_ParamPromotion_Get — Mst_ParamPromotion",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_ParamPromotion = projected,
            Lst_Mst_ParamPromotionType = types,
            Data = new { Lst_Mst_ParamPromotion = projected, Lst_Mst_ParamPromotionType = types, Total = myCount }
        });
    }

    // 2. WA_Mst_ParamPromotion_Save (Master.Loyalty.cs:11695-12169)
    [HttpPost("/api/mst-param-promotion/save"), HttpPut("/api/mst-param-promotion/save"),
     HttpPost("/Mst_ParamPromotion/Save"), HttpPut("/Mst_ParamPromotion/Save"),
     HttpPost("/MstParamPromotion/WA_Mst_ParamPromotion_Save")]
    public async Task<IActionResult> Save([FromBody] MstParamPromotionSaveReq? req)
    {
        if (req == null || req.Lst_Mst_ParamPromotion == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_ParamPromotion_SaveX_Input_Mst_ParamPromotionTblNotFound,
                Message = "Thiếu bảng đầu vào Lst_Mst_ParamPromotion."
            });
        }

        if (req.Lst_Mst_ParamPromotion.Count == 0 && req.Scoped)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_ParamPromotion_SaveX_Input_Mst_ParamPromotionTblNotFound,
                Message = "Danh sách Lst_Mst_ParamPromotion rỗng khi Scoped=true."
            });
        }

        var now = NowUtc();
        var actor = Actor(req.WAUserCode);
        var networkId = string.IsNullOrWhiteSpace(req.NetworkID) ? "3253935000" : req.NetworkID.Trim();

        var prgMap = await db.MstPromotionPrograms.AsNoTracking()
            .ToDictionaryAsync(p => p.PrProgramCode, p => p);
        var typeMap = await db.MstParamPromotionTypes.AsNoTracking()
            .ToDictionaryAsync(t => t.ParamPrType, t => t);

        foreach (var item in req.Lst_Mst_ParamPromotion)
        {
            var code = item.PrProgramCode?.Trim() ?? "";
            var pt = item.ParamPrType?.Trim() ?? "";
            // Master.Loyalty.cs:11787: check PrProgramCode in Mst_PromotionProgram
            if (string.IsNullOrWhiteSpace(code) || !prgMap.TryGetValue(code, out var prg))
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_PromotionProgram_CheckDB_PrProgramCodeNotFound,
                    Message = $"Không tìm thấy chương trình ưu đãi '{code}'."
                });
            }
            if (prg.FlagActive != "1")
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_PromotionProgram_CheckDB_FlagActiveNotMatched,
                    Message = $"Chương trình ưu đãi '{code}' đang ngưng hoạt động."
                });
            }
            if (string.IsNullOrWhiteSpace(pt) || (typeMap.Count > 0 && !typeMap.ContainsKey(pt)))
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_ParamPromotionType_CheckDB_ParamPrTypeNotFound,
                    Message = $"Loại tham số '{pt}' không hợp lệ."
                });
            }
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            if (req.Scoped)
            {
                var existingList = await db.MstParamPromotions.ToListAsync();
                var existingMap = existingList.ToDictionary(x => $"{x.PrProgramCode}|{x.ParamPrType}");
                foreach (var item in req.Lst_Mst_ParamPromotion)
                {
                    var code = item.PrProgramCode!.Trim();
                    var pt = item.ParamPrType!.Trim();
                    var key = $"{code}|{pt}";
                    var prgName = item.PrProgramName?.Trim() ?? prgMap[code].PrProgramName;
                    if (existingMap.TryGetValue(key, out var ent))
                    {
                        if (item.PrProgramName != null) ent.PrProgramName = prgName;
                        if (item.QtyDateBefore.HasValue) ent.QtyDateBefore = item.QtyDateBefore.Value;
                        if (item.QtyDateAfter.HasValue) ent.QtyDateAfter = item.QtyDateAfter.Value;
                        if (!string.IsNullOrWhiteSpace(item.FlagActive)) ent.FlagActive = item.FlagActive.Trim();
                        if (item.Remark != null) ent.Remark = item.Remark.Trim();
                        ent.LogLUDTimeUTC = now;
                        ent.LogLUBy = Actor(item.LogLUBy ?? actor);
                    }
                    else
                    {
                        db.MstParamPromotions.Add(new MstParamPromotionEntity
                        {
                            PrProgramCode = code,
                            ParamPrType = pt,
                            NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? networkId : item.NetworkID.Trim(),
                            PrProgramName = prgName,
                            QtyDateBefore = item.QtyDateBefore ?? 0,
                            QtyDateAfter = item.QtyDateAfter ?? 0,
                            FlagActive = string.IsNullOrWhiteSpace(item.FlagActive) ? "1" : item.FlagActive.Trim(),
                            Remark = item.Remark?.Trim(),
                            LogLUDTimeUTC = now,
                            LogLUBy = Actor(item.LogLUBy ?? actor)
                        });
                    }
                }
            }
            else
            {
                var allOld = await db.MstParamPromotions.ToListAsync();
                db.MstParamPromotions.RemoveRange(allOld);
                await db.SaveChangesAsync();

                foreach (var item in req.Lst_Mst_ParamPromotion)
                {
                    var code = item.PrProgramCode!.Trim();
                    var pt = item.ParamPrType!.Trim();
                    db.MstParamPromotions.Add(new MstParamPromotionEntity
                    {
                        PrProgramCode = code,
                        ParamPrType = pt,
                        NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? networkId : item.NetworkID.Trim(),
                        PrProgramName = item.PrProgramName?.Trim() ?? prgMap[code].PrProgramName,
                        QtyDateBefore = item.QtyDateBefore ?? 0,
                        QtyDateAfter = item.QtyDateAfter ?? 0,
                        FlagActive = string.IsNullOrWhiteSpace(item.FlagActive) ? "1" : item.FlagActive.Trim(),
                        Remark = item.Remark?.Trim(),
                        LogLUDTimeUTC = now,
                        LogLUBy = Actor(item.LogLUBy ?? actor)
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

        var saved = await db.MstParamPromotions.AsNoTracking().OrderBy(x => x.PrProgramCode).ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstParamPromotionController.cs::WA_Mst_ParamPromotion_Save — Mst_ParamPromotion",
            Lst_Mst_ParamPromotion = saved.Select(r => Project(r, typeMap.GetValueOrDefault(r.ParamPrType)?.ParamPrTypeName)).ToList()
        });
    }

    // 3. Partial PUT Update anti-wipe (Ft_Cols_Upd)
    [HttpPost("/api/mst-param-promotion/update"), HttpPut("/api/mst-param-promotion/update"),
     HttpPost("/Mst_ParamPromotion/Update"), HttpPut("/Mst_ParamPromotion/Update")]
    public async Task<IActionResult> Update([FromBody] MstParamPromotionUpdateReq? req)
    {
        var item = req?.Mst_ParamPromotion ?? (req != null ? new MstParamPromotionItemReq
        {
            PrProgramCode = req.PrProgramCode,
            ParamPrType = req.ParamPrType,
            NetworkID = req.NetworkID,
            PrProgramName = req.PrProgramName,
            QtyDateBefore = req.QtyDateBefore,
            QtyDateAfter = req.QtyDateAfter,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var code = item?.PrProgramCode?.Trim() ?? "";
        var pt = item?.ParamPrType?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(pt))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_ParamPromotion_Save, Message = "Thiếu PrProgramCode hoặc ParamPrType." });

        var entity = await db.MstParamPromotions.FirstOrDefaultAsync(x => x.PrProgramCode == code && x.ParamPrType == pt);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_PromotionProgram_CheckDB_PrProgramCodeNotFound, Message = $"Không tìm thấy Mst_ParamPromotion ({code}, {pt})." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpdate(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_PARAMPROMOTION.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        if (ShouldUpdate("PrProgramName", item?.PrProgramName) && item?.PrProgramName != null)
            entity.PrProgramName = item.PrProgramName.Trim();
        if (ShouldUpdate("QtyDateBefore", item?.QtyDateBefore) && item?.QtyDateBefore != null)
            entity.QtyDateBefore = item.QtyDateBefore.Value;
        if (ShouldUpdate("QtyDateAfter", item?.QtyDateAfter) && item?.QtyDateAfter != null)
            entity.QtyDateAfter = item.QtyDateAfter.Value;
        if (ShouldUpdate("FlagActive", item?.FlagActive) && !string.IsNullOrWhiteSpace(item?.FlagActive))
            entity.FlagActive = item!.FlagActive!.Trim();
        if (ShouldUpdate("Remark", item?.Remark) && item?.Remark != null)
            entity.Remark = item.Remark.Trim();

        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req?.WAUserCode ?? item?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstParamPromotionController.cs::Update — Mst_ParamPromotion",
            Mst_ParamPromotion = Project(entity)
        });
    }
}

public class MstParamPromotionSearchReq
{
    public string? PrProgramCode { get; set; }
    public string? ParamPrType { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstParamPromotionSaveReq
{
    public string? NetworkID { get; set; }
    public string? WAUserCode { get; set; }
    public bool Scoped { get; set; } = false;
    public List<MstParamPromotionItemReq>? Lst_Mst_ParamPromotion { get; set; }
}

public class MstParamPromotionUpdateReq
{
    public string? PrProgramCode { get; set; }
    public string? ParamPrType { get; set; }
    public string? NetworkID { get; set; }
    public string? PrProgramName { get; set; }
    public double? QtyDateBefore { get; set; }
    public double? QtyDateAfter { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstParamPromotionItemReq? Mst_ParamPromotion { get; set; }
}

public class MstParamPromotionItemReq
{
    public string? PrProgramCode { get; set; }
    public string? ParamPrType { get; set; }
    public string? NetworkID { get; set; }
    public string? PrProgramName { get; set; }
    public double? QtyDateBefore { get; set; }
    public double? QtyDateAfter { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}
