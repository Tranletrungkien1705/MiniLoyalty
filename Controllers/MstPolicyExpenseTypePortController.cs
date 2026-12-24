using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstPolicyExpenseTypeController.cs &amp; Master.Loyalty.cs:7876-8600 — Mst_PolicyExpenseType
/// (WA_Mst_PolicyExpenseType_Get / WA_Mst_PolicyExpenseType_Save + validate DiscountRate 0..100 &amp; FlagDiscount!='1'=>DiscountRate==0 + Scoped anti-wipe + partial PUT Ft_Cols_Upd).
/// </summary>
[Authorize]
public class MstPolicyExpenseTypeController(AppDbContext db) : ControllerBase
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

    private static object Project(MstPolicyExpenseTypeEntity x, string? masterExpenseTypeName = null) => new
    {
        x.PolicyExpenseTypeNo,
        x.ExpenseType,
        x.NetworkID,
        x.ExpenseTypeNameActual,
        ExpenseTypeName = x.ExpenseTypeName ?? masterExpenseTypeName,
        x.FlagPoint,
        x.AmountRate,
        x.MaxRankReviewPoint,
        x.MaxAccumulationPoint,
        x.FlagCountService,
        x.FlagPointRank,
        x.FlagDiscount,
        x.DiscountRate,
        x.FlagActive,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_PolicyExpenseType_Get (Master.Loyalty.cs:8499)
    [HttpGet("/api/mst-policy-expense-type/get"), HttpPost("/api/mst-policy-expense-type/get"),
     HttpGet("/Mst_PolicyExpenseType/Search"), HttpPost("/Mst_PolicyExpenseType/Search"),
     HttpGet("/Mst_PolicyExpenseType/GetAllActive"), HttpPost("/Mst_PolicyExpenseType/GetAllActive"),
     HttpGet("/Mst_PolicyExpenseType/GetByPolicyExpenseTypeNo"), HttpPost("/Mst_PolicyExpenseType/GetByPolicyExpenseTypeNo"),
     HttpPost("/MstPolicyExpenseType/WA_Mst_PolicyExpenseType_Get")]
    public async Task<IActionResult> Get([FromBody] MstPolicyExpenseTypeSearchReq? body = null, [FromQuery] MstPolicyExpenseTypeSearchReq? query = null)
    {
        var req = body ?? query ?? new MstPolicyExpenseTypeSearchReq();
        var q = db.MstPolicyExpenseTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.PolicyExpenseTypeNo))
        {
            var no = req.PolicyExpenseTypeNo.Trim();
            q = q.Where(x => x.PolicyExpenseTypeNo == no);
        }
        if (!string.IsNullOrWhiteSpace(req.ExpenseType))
        {
            var et = req.ExpenseType.Trim();
            q = q.Where(x => x.ExpenseType == et);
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
                EF.Functions.Like(x.PolicyExpenseTypeNo.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ExpenseType.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ExpenseTypeNameActual.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.ExpenseTypeNameActual, patRaw, "\\") ||
                (x.Remark != null && (EF.Functions.Like(x.Remark.ToLower(), pat, "\\") || EF.Functions.Like(x.Remark, patRaw, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.PolicyExpenseTypeNo).ThenBy(x => x.ExpenseType)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var etMap = await db.MstExpenseTypes.AsNoTracking()
            .ToDictionaryAsync(e => e.ExpenseType, e => e.ExpenseTypeName);
        var projected = rows.Select(r => Project(r, etMap.GetValueOrDefault(r.ExpenseType))).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPolicyExpenseTypeController.cs::WA_Mst_PolicyExpenseType_Get — Mst_PolicyExpenseType",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_PolicyExpenseType = projected,
            Data = new { Lst_Mst_PolicyExpenseType = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_PolicyExpenseType_Save (Master.Loyalty.cs:7876, 8203)
    [HttpPost("/api/mst-policy-expense-type/save"), HttpPut("/api/mst-policy-expense-type/save"),
     HttpPost("/Mst_PolicyExpenseType/Save"), HttpPut("/Mst_PolicyExpenseType/Save"),
     HttpPost("/MstPolicyExpenseType/WA_Mst_PolicyExpenseType_Save")]
    public async Task<IActionResult> Save([FromBody] MstPolicyExpenseTypeSaveReq? req)
    {
        if (req == null || req.Lst_Mst_PolicyExpenseType == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_PolicyExpenseType_Save_Input_Mst_PolicyExpenseTypeTblNotFound,
                Message = "Thiếu bảng đầu vào Lst_Mst_PolicyExpenseType."
            });
        }

        if (req.Lst_Mst_PolicyExpenseType.Count == 0 && req.Scoped)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_PolicyExpenseType_Save_Input_Mst_PolicyExpenseTypeTblNotFound,
                Message = "Danh sách Lst_Mst_PolicyExpenseType rỗng khi Scoped=true."
            });
        }

        var etMap = await db.MstExpenseTypes.AsNoTracking().ToDictionaryAsync(e => e.ExpenseType, e => e);
        foreach (var item in req.Lst_Mst_PolicyExpenseType)
        {
            var exp = item.ExpenseType?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(exp) || !etMap.TryGetValue(exp, out var etEntity))
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_ExpenseType_CheckDB_ExpenseTypeNotFound,
                    Message = $"Không tìm thấy loại đối tượng '{exp}' trong Mst_ExpenseType."
                });
            }
            if (etEntity.FlagActive != "1")
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_ExpenseType_CheckDB_FlagActiveNotMatched,
                    Message = $"Loại đối tượng '{exp}' đang ngưng hoạt động."
                });
            }

            var disc = item.DiscountRate ?? 0;
            var flagDiscount = string.Equals(item.FlagDiscount?.Trim(), "1", StringComparison.Ordinal) ? "1" : "0";
            // Master.Loyalty.cs:8316, 8332
            if (disc < 0 || disc > 100)
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_PolicyExpenseType_Save_InvalidValue,
                    Message = $"Đối tượng '{exp}': DiscountRate ({disc}) phải nằm trong 0..100."
                });
            }
            if (flagDiscount != "1" && disc != 0)
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_PolicyExpenseType_Save_InvalidValue,
                    Message = $"Đối tượng '{exp}': Khi FlagDiscount != '1' thì DiscountRate phải = 0."
                });
            }
        }

        var now = NowUtc();
        var actor = Actor(req.WAUserCode);
        var networkId = string.IsNullOrWhiteSpace(req.NetworkID) ? "3253935000" : req.NetworkID.Trim();

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            if (req.Scoped)
            {
                var existingList = await db.MstPolicyExpenseTypes.ToListAsync();
                var existingMap = existingList.ToDictionary(x => $"{x.PolicyExpenseTypeNo}|{x.ExpenseType}");
                foreach (var item in req.Lst_Mst_PolicyExpenseType)
                {
                    var no = string.IsNullOrWhiteSpace(item.PolicyExpenseTypeNo) ? "PET-2026" : item.PolicyExpenseTypeNo.Trim();
                    var exp = item.ExpenseType!.Trim();
                    var key = $"{no}|{exp}";
                    if (existingMap.TryGetValue(key, out var ent))
                    {
                        if (item.ExpenseTypeNameActual != null) ent.ExpenseTypeNameActual = item.ExpenseTypeNameActual.Trim();
                        if (item.ExpenseTypeName != null) ent.ExpenseTypeName = item.ExpenseTypeName.Trim();
                        if (!string.IsNullOrWhiteSpace(item.FlagPoint)) ent.FlagPoint = item.FlagPoint.Trim();
                        if (item.AmountRate.HasValue) ent.AmountRate = item.AmountRate.Value;
                        if (item.MaxRankReviewPoint.HasValue) ent.MaxRankReviewPoint = item.MaxRankReviewPoint.Value;
                        if (item.MaxAccumulationPoint.HasValue) ent.MaxAccumulationPoint = item.MaxAccumulationPoint.Value;
                        if (!string.IsNullOrWhiteSpace(item.FlagCountService)) ent.FlagCountService = item.FlagCountService.Trim();
                        if (!string.IsNullOrWhiteSpace(item.FlagPointRank)) ent.FlagPointRank = item.FlagPointRank.Trim();
                        if (!string.IsNullOrWhiteSpace(item.FlagDiscount)) ent.FlagDiscount = item.FlagDiscount.Trim();
                        if (item.DiscountRate.HasValue) ent.DiscountRate = item.DiscountRate.Value;
                        if (!string.IsNullOrWhiteSpace(item.FlagActive)) ent.FlagActive = item.FlagActive.Trim();
                        if (item.Remark != null) ent.Remark = item.Remark.Trim();
                        ent.LogLUDTimeUTC = now;
                        ent.LogLUBy = actor;
                    }
                    else
                    {
                        db.MstPolicyExpenseTypes.Add(BuildNewEntity(item, no, exp, etMap[exp].ExpenseTypeName, networkId, now, actor));
                    }
                }
            }
            else
            {
                var allOld = await db.MstPolicyExpenseTypes.ToListAsync();
                db.MstPolicyExpenseTypes.RemoveRange(allOld);
                await db.SaveChangesAsync();

                foreach (var item in req.Lst_Mst_PolicyExpenseType)
                {
                    var no = string.IsNullOrWhiteSpace(item.PolicyExpenseTypeNo) ? "PET-2026" : item.PolicyExpenseTypeNo.Trim();
                    var exp = item.ExpenseType!.Trim();
                    db.MstPolicyExpenseTypes.Add(BuildNewEntity(item, no, exp, etMap[exp].ExpenseTypeName, networkId, now, actor));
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

        var saved = await db.MstPolicyExpenseTypes.AsNoTracking().OrderBy(x => x.PolicyExpenseTypeNo).ThenBy(x => x.ExpenseType).ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPolicyExpenseTypeController.cs::WA_Mst_PolicyExpenseType_Save — Mst_PolicyExpenseType",
            Lst_Mst_PolicyExpenseType = saved.Select(r => Project(r, etMap.GetValueOrDefault(r.ExpenseType)?.ExpenseTypeName)).ToList()
        });
    }

    private static MstPolicyExpenseTypeEntity BuildNewEntity(
        MstPolicyExpenseTypeItemReq item, string no, string exp, string masterName, string networkId, string now, string actor) => new()
    {
        PolicyExpenseTypeNo = no,
        ExpenseType = exp,
        NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? networkId : item.NetworkID.Trim(),
        ExpenseTypeNameActual = string.IsNullOrWhiteSpace(item.ExpenseTypeNameActual) ? masterName : item.ExpenseTypeNameActual.Trim(),
        ExpenseTypeName = item.ExpenseTypeName?.Trim() ?? masterName,
        FlagPoint = string.Equals(item.FlagPoint?.Trim(), "1", StringComparison.Ordinal) ? "1" : "0",
        AmountRate = item.AmountRate ?? 1.0,
        MaxRankReviewPoint = item.MaxRankReviewPoint ?? 999999999,
        MaxAccumulationPoint = item.MaxAccumulationPoint ?? 999999999,
        FlagCountService = string.Equals(item.FlagCountService?.Trim(), "1", StringComparison.Ordinal) ? "1" : "0",
        FlagPointRank = string.Equals(item.FlagPointRank?.Trim(), "1", StringComparison.Ordinal) ? "1" : "0",
        FlagDiscount = string.Equals(item.FlagDiscount?.Trim(), "1", StringComparison.Ordinal) ? "1" : "0",
        DiscountRate = item.DiscountRate ?? 0,
        FlagActive = string.IsNullOrWhiteSpace(item.FlagActive) ? "1" : item.FlagActive.Trim(),
        Remark = item.Remark?.Trim(),
        LogLUDTimeUTC = now,
        LogLUBy = actor
    };

    // 3. Partial PUT Update anti-wipe (Ft_Cols_Upd)
    [HttpPost("/api/mst-policy-expense-type/update"), HttpPut("/api/mst-policy-expense-type/update"),
     HttpPost("/Mst_PolicyExpenseType/Update"), HttpPut("/Mst_PolicyExpenseType/Update")]
    public async Task<IActionResult> Update([FromBody] MstPolicyExpenseTypeUpdateReq? req)
    {
        var item = req?.Mst_PolicyExpenseType ?? (req != null ? new MstPolicyExpenseTypeItemReq
        {
            PolicyExpenseTypeNo = req.PolicyExpenseTypeNo,
            ExpenseType = req.ExpenseType,
            NetworkID = req.NetworkID,
            ExpenseTypeNameActual = req.ExpenseTypeNameActual,
            ExpenseTypeName = req.ExpenseTypeName,
            FlagPoint = req.FlagPoint,
            AmountRate = req.AmountRate,
            MaxRankReviewPoint = req.MaxRankReviewPoint,
            MaxAccumulationPoint = req.MaxAccumulationPoint,
            FlagCountService = req.FlagCountService,
            FlagPointRank = req.FlagPointRank,
            FlagDiscount = req.FlagDiscount,
            DiscountRate = req.DiscountRate,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var no = item?.PolicyExpenseTypeNo?.Trim() ?? "";
        var exp = item?.ExpenseType?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(no) || string.IsNullOrWhiteSpace(exp))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_PolicyExpenseType_Save, Message = "Thiếu PolicyExpenseTypeNo hoặc ExpenseType." });

        var entity = await db.MstPolicyExpenseTypes.FirstOrDefaultAsync(x => x.PolicyExpenseTypeNo == no && x.ExpenseType == exp);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_ExpenseType_CheckDB_ExpenseTypeNotFound, Message = $"Không tìm thấy Mst_PolicyExpenseType ({no}, {exp})." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpdate(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_POLICYEXPENSETYPE.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        var newFlagDiscount = ShouldUpdate("FlagDiscount", item?.FlagDiscount) && !string.IsNullOrWhiteSpace(item?.FlagDiscount)
            ? item!.FlagDiscount!.Trim()
            : entity.FlagDiscount;
        var newDiscountRate = ShouldUpdate("DiscountRate", item?.DiscountRate) && item?.DiscountRate != null
            ? item.DiscountRate.Value
            : entity.DiscountRate;

        if (newDiscountRate < 0 || newDiscountRate > 100 || (newFlagDiscount != "1" && newDiscountRate != 0))
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_PolicyExpenseType_Save_InvalidValue,
                Message = "DiscountRate phải nằm trong 0..100 và phải = 0 khi FlagDiscount != '1'."
            });
        }

        if (ShouldUpdate("ExpenseTypeNameActual", item?.ExpenseTypeNameActual) && item?.ExpenseTypeNameActual != null)
            entity.ExpenseTypeNameActual = item.ExpenseTypeNameActual.Trim();
        if (ShouldUpdate("ExpenseTypeName", item?.ExpenseTypeName) && item?.ExpenseTypeName != null)
            entity.ExpenseTypeName = item.ExpenseTypeName.Trim();
        if (ShouldUpdate("FlagPoint", item?.FlagPoint) && !string.IsNullOrWhiteSpace(item?.FlagPoint))
            entity.FlagPoint = item!.FlagPoint!.Trim();
        if (ShouldUpdate("AmountRate", item?.AmountRate) && item?.AmountRate != null)
            entity.AmountRate = item.AmountRate.Value;
        if (ShouldUpdate("MaxRankReviewPoint", item?.MaxRankReviewPoint) && item?.MaxRankReviewPoint != null)
            entity.MaxRankReviewPoint = item.MaxRankReviewPoint.Value;
        if (ShouldUpdate("MaxAccumulationPoint", item?.MaxAccumulationPoint) && item?.MaxAccumulationPoint != null)
            entity.MaxAccumulationPoint = item.MaxAccumulationPoint.Value;
        if (ShouldUpdate("FlagCountService", item?.FlagCountService) && !string.IsNullOrWhiteSpace(item?.FlagCountService))
            entity.FlagCountService = item!.FlagCountService!.Trim();
        if (ShouldUpdate("FlagPointRank", item?.FlagPointRank) && !string.IsNullOrWhiteSpace(item?.FlagPointRank))
            entity.FlagPointRank = item!.FlagPointRank!.Trim();
        entity.FlagDiscount = newFlagDiscount;
        entity.DiscountRate = newDiscountRate;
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
            Provenance = "port 1:1 MstPolicyExpenseTypeController.cs::Update — Mst_PolicyExpenseType",
            Mst_PolicyExpenseType = Project(entity)
        });
    }
}

public class MstPolicyExpenseTypeSearchReq
{
    public string? PolicyExpenseTypeNo { get; set; }
    public string? ExpenseType { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstPolicyExpenseTypeSaveReq
{
    public string? NetworkID { get; set; }
    public string? WAUserCode { get; set; }
    public bool Scoped { get; set; } = false;
    public List<MstPolicyExpenseTypeItemReq>? Lst_Mst_PolicyExpenseType { get; set; }
}

public class MstPolicyExpenseTypeUpdateReq
{
    public string? PolicyExpenseTypeNo { get; set; }
    public string? ExpenseType { get; set; }
    public string? NetworkID { get; set; }
    public string? ExpenseTypeNameActual { get; set; }
    public string? ExpenseTypeName { get; set; }
    public string? FlagPoint { get; set; }
    public double? AmountRate { get; set; }
    public double? MaxRankReviewPoint { get; set; }
    public double? MaxAccumulationPoint { get; set; }
    public string? FlagCountService { get; set; }
    public string? FlagPointRank { get; set; }
    public string? FlagDiscount { get; set; }
    public double? DiscountRate { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstPolicyExpenseTypeItemReq? Mst_PolicyExpenseType { get; set; }
}

public class MstPolicyExpenseTypeItemReq
{
    public string? PolicyExpenseTypeNo { get; set; }
    public string? ExpenseType { get; set; }
    public string? NetworkID { get; set; }
    public string? ExpenseTypeNameActual { get; set; }
    public string? ExpenseTypeName { get; set; }
    public string? FlagPoint { get; set; }
    public double? AmountRate { get; set; }
    public double? MaxRankReviewPoint { get; set; }
    public double? MaxAccumulationPoint { get; set; }
    public string? FlagCountService { get; set; }
    public string? FlagPointRank { get; set; }
    public string? FlagDiscount { get; set; }
    public double? DiscountRate { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}
