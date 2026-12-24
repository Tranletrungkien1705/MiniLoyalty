using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstRankPolicyController.cs &amp; Master.Loyalty.cs:6770-7600 — Mst_RankPolicy
/// (WA_Mst_RankPolicy_Get / WA_Mst_RankPolicy_Save + auto tính End = Next.Begin - 1 + Scoped anti-wipe + partial PUT Ft_Cols_Upd).
/// </summary>
[Authorize]
public class MstRankPolicyController(AppDbContext db) : ControllerBase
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

    private static object Project(MstRankPolicyEntity x, string? cardTypeName = null) => new
    {
        x.CardType,
        CardTypeName = cardTypeName,
        x.RankPolicyCode,
        x.Value,
        x.NetworkID,
        x.PointUpBegin,
        x.PointUpEnd,
        x.QtyVisitUpBegin,
        x.QtyVisitUpEnd,
        x.PointKeepBegin,
        x.PointKeepEnd,
        x.QtyVisitKeepBegin,
        x.QtyVisitKeepEnd,
        x.QtyMonth,
        x.FlagActive,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    // 1. WA_Mst_RankPolicy_Get (Master.Loyalty.cs:7442)
    [HttpGet("/api/mst-rank-policy/get"), HttpPost("/api/mst-rank-policy/get"),
     HttpGet("/Mst_RankPolicy/Search"), HttpPost("/Mst_RankPolicy/Search"),
     HttpGet("/Mst_RankPolicy/GetAllActive"), HttpPost("/Mst_RankPolicy/GetAllActive"),
     HttpGet("/Mst_RankPolicy/GetByRankPolicyCode"), HttpPost("/Mst_RankPolicy/GetByRankPolicyCode"),
     HttpPost("/MstRankPolicy/WA_Mst_RankPolicy_Get")]
    public async Task<IActionResult> Get([FromBody] MstRankPolicySearchReq? body = null, [FromQuery] MstRankPolicySearchReq? query = null)
    {
        var req = body ?? query ?? new MstRankPolicySearchReq();
        var q = db.MstRankPolicies.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.CardType))
        {
            var ct = req.CardType.Trim();
            q = q.Where(x => x.CardType == ct);
        }
        if (!string.IsNullOrWhiteSpace(req.RankPolicyCode))
        {
            var rpc = req.RankPolicyCode.Trim();
            q = q.Where(x => x.RankPolicyCode == rpc);
        }
        if (!string.IsNullOrWhiteSpace(req.NetworkID))
        {
            var nid = req.NetworkID.Trim();
            q = q.Where(x => x.NetworkID == nid);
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
                EF.Functions.Like(x.CardType.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.RankPolicyCode.ToLower(), pat, "\\") ||
                (x.Remark != null && (EF.Functions.Like(x.Remark.ToLower(), pat, "\\") || EF.Functions.Like(x.Remark, patRaw, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderBy(x => x.Value).ThenBy(x => x.CardType)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var ctMap = await db.MstCardTypes.AsNoTracking()
            .ToDictionaryAsync(c => c.CardType, c => c.CardTypeName);
        var projected = rows.Select(r => Project(r, ctMap.GetValueOrDefault(r.CardType))).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstRankPolicyController.cs::WA_Mst_RankPolicy_Get — Mst_RankPolicy",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_RankPolicy = projected,
            Data = new { Lst_Mst_RankPolicy = projected, Total = myCount }
        });
    }

    // 2. WA_Mst_RankPolicy_Save (Master.Loyalty.cs:6770, 7096)
    [HttpPost("/api/mst-rank-policy/save"), HttpPut("/api/mst-rank-policy/save"),
     HttpPost("/Mst_RankPolicy/Save"), HttpPut("/Mst_RankPolicy/Save"),
     HttpPost("/MstRankPolicy/WA_Mst_RankPolicy_Save")]
    public async Task<IActionResult> Save([FromBody] MstRankPolicySaveReq? req)
    {
        if (req == null || req.Lst_Mst_RankPolicy == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_RankPolicy_Save_Input_Mst_RankPolicyTblNotFound,
                Message = "Thiếu bảng đầu vào Lst_Mst_RankPolicy."
            });
        }

        if (req.Lst_Mst_RankPolicy.Count == 0 && req.Scoped)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_RankPolicy_Save_Input_Mst_RankPolicyTblNotFound,
                Message = "Danh sách Lst_Mst_RankPolicy rỗng khi Scoped=true."
            });
        }

        var now = NowUtc();
        var actor = Actor(req.WAUserCode);
        var networkId = string.IsNullOrWhiteSpace(req.NetworkID) ? "3253935000" : req.NetworkID.Trim();

        var items = req.Lst_Mst_RankPolicy
            .OrderBy(x => x.Value ?? 0)
            .ToList();

        var cardTypes = await db.MstCardTypes.AsNoTracking().ToDictionaryAsync(c => c.CardType, c => c);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var ct = item.CardType?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(ct) || !cardTypes.TryGetValue(ct, out var ctEntity))
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_CardType_CheckDB_CardTypeNotFound,
                    Message = $"Hạng thẻ '{ct}' không tồn tại trong Mst_CardType."
                });
            }
            if (ctEntity.FlagActive != "1")
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_CardType_CheckDB_FlagActiveNotMatched,
                    Message = $"Hạng thẻ '{ct}' đang ngưng hoạt động."
                });
            }

            var ptUpBegin = item.PointUpBegin ?? 0;
            var ptKeepBegin = item.PointKeepBegin ?? 0;
            // Master.Loyalty.cs:7201
            if (ptUpBegin < ptKeepBegin)
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_RankPolicy_Save_InvalidValue,
                    Message = $"Hạng '{ct}': PointUpBegin ({ptUpBegin}) phải >= PointKeepBegin ({ptKeepBegin})."
                });
            }
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            if (req.Scoped)
            {
                var incomingKeys = items.Select(x => x.CardType!.Trim()).ToHashSet();
                var existingMap = await db.MstRankPolicies
                    .Where(x => incomingKeys.Contains(x.CardType))
                    .ToDictionaryAsync(x => x.CardType);

                foreach (var item in items)
                {
                    var ct = item.CardType!.Trim();
                    var rpc = string.IsNullOrWhiteSpace(item.RankPolicyCode) ? "RP2022" : item.RankPolicyCode.Trim();
                    if (existingMap.TryGetValue(ct, out var ent))
                    {
                        if (item.Value.HasValue) ent.Value = item.Value.Value;
                        if (item.PointUpBegin.HasValue) ent.PointUpBegin = item.PointUpBegin.Value;
                        if (item.PointUpEnd.HasValue) ent.PointUpEnd = item.PointUpEnd.Value;
                        if (item.QtyVisitUpBegin.HasValue) ent.QtyVisitUpBegin = item.QtyVisitUpBegin.Value;
                        if (item.QtyVisitUpEnd.HasValue) ent.QtyVisitUpEnd = item.QtyVisitUpEnd.Value;
                        if (item.PointKeepBegin.HasValue) ent.PointKeepBegin = item.PointKeepBegin.Value;
                        if (item.PointKeepEnd.HasValue) ent.PointKeepEnd = item.PointKeepEnd.Value;
                        if (item.QtyVisitKeepBegin.HasValue) ent.QtyVisitKeepBegin = item.QtyVisitKeepBegin.Value;
                        if (item.QtyVisitKeepEnd.HasValue) ent.QtyVisitKeepEnd = item.QtyVisitKeepEnd.Value;
                        if (item.QtyMonth.HasValue) ent.QtyMonth = item.QtyMonth.Value;
                        if (!string.IsNullOrWhiteSpace(item.RankPolicyCode)) ent.RankPolicyCode = rpc;
                        if (!string.IsNullOrWhiteSpace(item.FlagActive)) ent.FlagActive = item.FlagActive.Trim();
                        if (item.Remark != null) ent.Remark = item.Remark.Trim();
                        ent.LogLUDTimeUTC = now;
                        ent.LogLUBy = Actor(item.LogLUBy ?? actor);
                    }
                    else
                    {
                        db.MstRankPolicies.Add(new MstRankPolicyEntity
                        {
                            CardType = ct,
                            RankPolicyCode = rpc,
                                                        Value = item.Value ?? (int)cardTypes[ct].Value,
                            NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? networkId : item.NetworkID.Trim(),
                            PointUpBegin = item.PointUpBegin ?? 0,
                            PointUpEnd = item.PointUpEnd ?? 9999999999,
                            QtyVisitUpBegin = item.QtyVisitUpBegin ?? 0,
                            QtyVisitUpEnd = item.QtyVisitUpEnd ?? 9999999999,
                            PointKeepBegin = item.PointKeepBegin ?? 0,
                            PointKeepEnd = item.PointKeepEnd ?? 9999999999,
                            QtyVisitKeepBegin = item.QtyVisitKeepBegin ?? 0,
                            QtyVisitKeepEnd = item.QtyVisitKeepEnd ?? 9999999999,
                            QtyMonth = item.QtyMonth ?? 12,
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
                // Master.Loyalty.cs:7219-7294: clear & insert with auto End = next.Begin - 1
                var allOld = await db.MstRankPolicies.ToListAsync();
                db.MstRankPolicies.RemoveRange(allOld);
                await db.SaveChangesAsync();

                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    var ct = item.CardType!.Trim();
                    var isLast = i == items.Count - 1;
                    double ptUpEnd = isLast ? (item.PointUpEnd ?? 9999999999) : ((items[i + 1].PointUpBegin ?? 0) - 1);
                    double qvUpEnd = isLast ? (item.QtyVisitUpEnd ?? 9999999999) : ((items[i + 1].QtyVisitUpBegin ?? 0) - 1);
                    double ptKeepEnd = isLast ? (item.PointKeepEnd ?? 9999999999) : ((items[i + 1].PointKeepBegin ?? 0) - 1);
                    double qvKeepEnd = isLast ? (item.QtyVisitKeepEnd ?? 9999999999) : ((items[i + 1].QtyVisitKeepBegin ?? 0) - 1);

                    db.MstRankPolicies.Add(new MstRankPolicyEntity
                    {
                        CardType = ct,
                        RankPolicyCode = string.IsNullOrWhiteSpace(item.RankPolicyCode) ? "RP2022" : item.RankPolicyCode.Trim(),
                                                    Value = item.Value ?? (int)cardTypes[ct].Value,
                        NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? networkId : item.NetworkID.Trim(),
                        PointUpBegin = item.PointUpBegin ?? 0,
                        PointUpEnd = ptUpEnd,
                        QtyVisitUpBegin = item.QtyVisitUpBegin ?? 0,
                        QtyVisitUpEnd = qvUpEnd,
                        PointKeepBegin = item.PointKeepBegin ?? 0,
                        PointKeepEnd = ptKeepEnd,
                        QtyVisitKeepBegin = item.QtyVisitKeepBegin ?? 0,
                        QtyVisitKeepEnd = qvKeepEnd,
                        QtyMonth = item.QtyMonth ?? 12,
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

        var saved = await db.MstRankPolicies.AsNoTracking().OrderBy(x => x.Value).ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstRankPolicyController.cs::WA_Mst_RankPolicy_Save — Mst_RankPolicy",
            Lst_Mst_RankPolicy = saved.Select(r => Project(r, cardTypes.GetValueOrDefault(r.CardType)?.CardTypeName)).ToList()
        });
    }

    // 3. Partial PUT Update anti-wipe (Ft_Cols_Upd) cho 1 dòng CardType
    [HttpPost("/api/mst-rank-policy/update"), HttpPut("/api/mst-rank-policy/update"),
     HttpPost("/Mst_RankPolicy/Update"), HttpPut("/Mst_RankPolicy/Update")]
    public async Task<IActionResult> Update([FromBody] MstRankPolicyUpdateReq? req)
    {
        var item = req?.Mst_RankPolicy ?? (req != null ? new MstRankPolicyItemReq
        {
            CardType = req.CardType,
            RankPolicyCode = req.RankPolicyCode,
            Value = req.Value,
            NetworkID = req.NetworkID,
            PointUpBegin = req.PointUpBegin,
            PointUpEnd = req.PointUpEnd,
            QtyVisitUpBegin = req.QtyVisitUpBegin,
            QtyVisitUpEnd = req.QtyVisitUpEnd,
            PointKeepBegin = req.PointKeepBegin,
            PointKeepEnd = req.PointKeepEnd,
            QtyVisitKeepBegin = req.QtyVisitKeepBegin,
            QtyVisitKeepEnd = req.QtyVisitKeepEnd,
            QtyMonth = req.QtyMonth,
            FlagActive = req.FlagActive,
            Remark = req.Remark,
            LogLUBy = req.LogLUBy
        } : null);

        var ct = item?.CardType?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(ct))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_RankPolicy_Save_InvalidValue, Message = "Thiếu CardType." });

        var entity = await db.MstRankPolicies.FirstOrDefaultAsync(x => x.CardType == ct);
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_CardType_CheckDB_CardTypeNotFound, Message = $"Không tìm thấy Mst_RankPolicy cho CardType '{ct}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpdate(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_RANKPOLICY.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        var newUpBegin = ShouldUpdate("PointUpBegin", item?.PointUpBegin) && item?.PointUpBegin != null ? item.PointUpBegin.Value : entity.PointUpBegin;
        var newKeepBegin = ShouldUpdate("PointKeepBegin", item?.PointKeepBegin) && item?.PointKeepBegin != null ? item.PointKeepBegin.Value : entity.PointKeepBegin;
        if (newUpBegin < newKeepBegin)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_RankPolicy_Save_InvalidValue,
                Message = $"PointUpBegin ({newUpBegin}) phải >= PointKeepBegin ({newKeepBegin})."
            });
        }

        if (ShouldUpdate("RankPolicyCode", item?.RankPolicyCode) && !string.IsNullOrWhiteSpace(item?.RankPolicyCode))
            entity.RankPolicyCode = item!.RankPolicyCode!.Trim();
        if (ShouldUpdate("Value", item?.Value) && item?.Value != null)
            entity.Value = item.Value.Value;
        entity.PointUpBegin = newUpBegin;
        if (ShouldUpdate("PointUpEnd", item?.PointUpEnd) && item?.PointUpEnd != null)
            entity.PointUpEnd = item.PointUpEnd.Value;
        if (ShouldUpdate("QtyVisitUpBegin", item?.QtyVisitUpBegin) && item?.QtyVisitUpBegin != null)
            entity.QtyVisitUpBegin = item.QtyVisitUpBegin.Value;
        if (ShouldUpdate("QtyVisitUpEnd", item?.QtyVisitUpEnd) && item?.QtyVisitUpEnd != null)
            entity.QtyVisitUpEnd = item.QtyVisitUpEnd.Value;
        entity.PointKeepBegin = newKeepBegin;
        if (ShouldUpdate("PointKeepEnd", item?.PointKeepEnd) && item?.PointKeepEnd != null)
            entity.PointKeepEnd = item.PointKeepEnd.Value;
        if (ShouldUpdate("QtyVisitKeepBegin", item?.QtyVisitKeepBegin) && item?.QtyVisitKeepBegin != null)
            entity.QtyVisitKeepBegin = item.QtyVisitKeepBegin.Value;
        if (ShouldUpdate("QtyVisitKeepEnd", item?.QtyVisitKeepEnd) && item?.QtyVisitKeepEnd != null)
            entity.QtyVisitKeepEnd = item.QtyVisitKeepEnd.Value;
        if (ShouldUpdate("QtyMonth", item?.QtyMonth) && item?.QtyMonth != null)
            entity.QtyMonth = item.QtyMonth.Value;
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
            Provenance = "port 1:1 MstRankPolicyController.cs::Update — Mst_RankPolicy",
            Mst_RankPolicy = Project(entity)
        });
    }
}

public class MstRankPolicySearchReq
{
    public string? CardType { get; set; }
    public string? RankPolicyCode { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstRankPolicySaveReq
{
    public string? NetworkID { get; set; }
    public string? WAUserCode { get; set; }
    public bool Scoped { get; set; } = false;
    public List<MstRankPolicyItemReq>? Lst_Mst_RankPolicy { get; set; }
}

public class MstRankPolicyUpdateReq
{
    public string? CardType { get; set; }
    public string? RankPolicyCode { get; set; }
    public int? Value { get; set; }
    public string? NetworkID { get; set; }
    public double? PointUpBegin { get; set; }
    public double? PointUpEnd { get; set; }
    public double? QtyVisitUpBegin { get; set; }
    public double? QtyVisitUpEnd { get; set; }
    public double? PointKeepBegin { get; set; }
    public double? PointKeepEnd { get; set; }
    public double? QtyVisitKeepBegin { get; set; }
    public double? QtyVisitKeepEnd { get; set; }
    public int? QtyMonth { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstRankPolicyItemReq? Mst_RankPolicy { get; set; }
}

public class MstRankPolicyItemReq
{
    public string? CardType { get; set; }
    public string? RankPolicyCode { get; set; }
    public int? Value { get; set; }
    public string? NetworkID { get; set; }
    public double? PointUpBegin { get; set; }
    public double? PointUpEnd { get; set; }
    public double? QtyVisitUpBegin { get; set; }
    public double? QtyVisitUpEnd { get; set; }
    public double? PointKeepBegin { get; set; }
    public double? PointKeepEnd { get; set; }
    public double? QtyVisitKeepBegin { get; set; }
    public double? QtyVisitKeepEnd { get; set; }
    public int? QtyMonth { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}
