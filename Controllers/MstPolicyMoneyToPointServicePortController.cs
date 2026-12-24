using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstPolicyMoneyToPointServiceController.cs &amp; Master.Loyalty.cs:17574-18460 — Mst_PolicyMoneyToPointService &amp; Mst_PolicyMoneyToPointServiceDtl
/// (WA_Mst_PolicyMoneyToPointService_Get / WA_Mst_PolicyMoneyToPointService_Save + Validate DiscountRate 0..100 + deactivate old policies + partial PUT anti-wipe).
/// </summary>
[Authorize]
public class MstPolicyMoneyToPointServiceController(AppDbContext db) : ControllerBase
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

    private static object ProjectHeader(MstPolicyMoneyToPointServiceEntity x) => new
    {
        x.PolicyCode,
        x.NetworkID,
        x.EffDateStart,
        x.EffDateEnd,
        x.FlagActive,
        x.Remark,
        x.LogLUBy,
        x.LogLUDTimeUTC
    };

    private static object ProjectDtl(MstPolicyMoneyToPointServiceDtlEntity d) => new
    {
        d.PolicyCode,
        d.CardType,
        d.NetworkID,
        d.ConvertValue,
        d.ConvertPoint,
        d.ValueRankCardType,
        d.DiscountRate,
        d.FlagActive,
        d.Remark,
        d.LogLUBy,
        d.LogLUDTimeUTC
    };

    // 1. WA_Mst_PolicyMoneyToPointService_Get (Master.Loyalty.cs:18379)
    [HttpGet("/api/mst-policy-money-to-point-service/get"), HttpPost("/api/mst-policy-money-to-point-service/get"),
     HttpGet("/Mst_PolicyMoneyToPointService/Search"), HttpPost("/Mst_PolicyMoneyToPointService/Search"),
     HttpGet("/Mst_PolicyMoneyToPointService/GetAllActive"), HttpPost("/Mst_PolicyMoneyToPointService/GetAllActive"),
     HttpGet("/Mst_PolicyMoneyToPointService/GetByPolicyCode"), HttpPost("/Mst_PolicyMoneyToPointService/GetByPolicyCode"),
     HttpPost("/MstPolicyMoneyToPointService/WA_Mst_PolicyMoneyToPointService_Get")]
    public async Task<IActionResult> Get([FromBody] MstPolicyMoneySearchReq? body = null, [FromQuery] MstPolicyMoneySearchReq? query = null)
    {
        var req = body ?? query ?? new MstPolicyMoneySearchReq();
        var q = db.MstPolicyMoneyToPointServices.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.PolicyCode))
        {
            var pc = req.PolicyCode.Trim();
            q = q.Where(x => x.PolicyCode == pc);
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
                EF.Functions.Like(x.PolicyCode.ToLower(), pat, "\\") ||
                (x.Remark != null && (EF.Functions.Like(x.Remark.ToLower(), pat, "\\") || EF.Functions.Like(x.Remark, patRaw, "\\"))));
        }

        var myCount = await q.CountAsync();
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var rows = await q.OrderByDescending(x => x.FlagActive).ThenByDescending(x => x.LogLUDTimeUTC).ThenBy(x => x.PolicyCode)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var codes = rows.Select(x => x.PolicyCode).ToList();
        var dtls = codes.Count == 0
            ? []
            : await db.MstPolicyMoneyToPointServiceDtls.AsNoTracking()
                .Where(d => codes.Contains(d.PolicyCode))
                .OrderBy(d => d.PolicyCode).ThenBy(d => d.CardType)
                .ToListAsync();

        var projected = rows.Select(ProjectHeader).ToList();
        var projectedDtls = dtls.Select(ProjectDtl).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPolicyMoneyToPointServiceController.cs::WA_Mst_PolicyMoneyToPointService_Get — Mst_PolicyMoneyToPointService",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_PolicyMoneyToPointService = projected,
            Lst_Mst_PolicyMoneyToPointServiceDtl = projectedDtls,
            Data = new
            {
                Mst_PolicyMoneyToPointService = projected.FirstOrDefault(),
                Lst_Mst_PolicyMoneyToPointService = projectedDtls,
                Lst_Mst_PolicyMoneyToPointServiceHeader = projected,
                Total = myCount
            }
        });
    }

    // 2. WA_Mst_PolicyMoneyToPointService_Save (Master.Loyalty.cs:17574, 17995)
    [HttpPost("/api/mst-policy-money-to-point-service/save"), HttpPut("/api/mst-policy-money-to-point-service/save"),
     HttpPost("/Mst_PolicyMoneyToPointService/Save"), HttpPut("/Mst_PolicyMoneyToPointService/Save"),
     HttpPost("/MstPolicyMoneyToPointService/WA_Mst_PolicyMoneyToPointService_Save")]
    public async Task<IActionResult> Save([FromBody] MstPolicyMoneySaveReq? req)
    {
        if (req == null || req.Mst_PolicyMoneyToPointService == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_PolicyMoneyToPointService_Save, Message = "Thiếu payload Mst_PolicyMoneyToPointService." });

        var hdr = req.Mst_PolicyMoneyToPointService;
        var policyCode = hdr.PolicyCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(policyCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_PolicyMoneyToPointService_Save, Message = "Thiếu PolicyCode." });

        if (req.Lst_Mst_PolicyMoneyToPointServiceDtl == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_PolicyMoneyToPointService_Save_Input_Mst_PolicyMoneyToPointServiceTblNotFound,
                Message = "Thiếu bảng chi tiết Lst_Mst_PolicyMoneyToPointServiceDtl."
            });
        }

        var cardTypes = await db.MstCardTypes.AsNoTracking().ToDictionaryAsync(c => c.CardType, c => c);
        foreach (var d in req.Lst_Mst_PolicyMoneyToPointServiceDtl)
        {
            var ct = d.CardType?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(ct) || !cardTypes.TryGetValue(ct, out var ctEntity))
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_CardType_CheckDB_CardTypeNotFound,
                    Message = $"Hạng thẻ '{ct}' không tồn tại."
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
            var disc = d.DiscountRate ?? 0;
            // Master.Loyalty.cs:18173: 0 <= DiscountRate <= 100
            if (disc < 0 || disc > 100 || (d.ConvertValue ?? 0) < 0 || (d.ConvertPoint ?? 0) < 0)
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_PolicyMoneyToPointService_Save_InvalidValue,
                    Message = $"Hạng '{ct}': giá trị DiscountRate ({disc}) phải nằm trong 0..100 và ConvertValue/ConvertPoint >= 0."
                });
            }
        }

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? hdr.LogLUBy);
        var networkId = string.IsNullOrWhiteSpace(hdr.NetworkID) ? (req.NetworkID?.Trim() ?? "3253935000") : hdr.NetworkID.Trim();
        var flagActive = string.IsNullOrWhiteSpace(hdr.FlagActive) ? "1" : hdr.FlagActive.Trim();

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var existing = await db.MstPolicyMoneyToPointServices.FirstOrDefaultAsync(x => x.PolicyCode == policyCode);
            if (existing == null)
            {
                existing = new MstPolicyMoneyToPointServiceEntity
                {
                    PolicyCode = policyCode,
                    NetworkID = networkId,
                    EffDateStart = string.IsNullOrWhiteSpace(hdr.EffDateStart) ? now[..10] : hdr.EffDateStart.Trim(),
                    EffDateEnd = string.IsNullOrWhiteSpace(hdr.EffDateEnd) ? LoyaltyConst.DateTimeSpecial.DateMax : hdr.EffDateEnd.Trim(),
                    FlagActive = flagActive,
                    Remark = hdr.Remark?.Trim(),
                    LogLUBy = actor,
                    LogLUDTimeUTC = now
                };
                db.MstPolicyMoneyToPointServices.Add(existing);
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(hdr.EffDateStart)) existing.EffDateStart = hdr.EffDateStart.Trim();
                if (!string.IsNullOrWhiteSpace(hdr.EffDateEnd)) existing.EffDateEnd = hdr.EffDateEnd.Trim();
                existing.FlagActive = flagActive;
                if (hdr.Remark != null) existing.Remark = hdr.Remark.Trim();
                existing.LogLUBy = actor;
                existing.LogLUDTimeUTC = now;
            }

            var oldDtls = await db.MstPolicyMoneyToPointServiceDtls.Where(d => d.PolicyCode == policyCode).ToListAsync();
            db.MstPolicyMoneyToPointServiceDtls.RemoveRange(oldDtls);
            await db.SaveChangesAsync();

            foreach (var d in req.Lst_Mst_PolicyMoneyToPointServiceDtl)
            {
                db.MstPolicyMoneyToPointServiceDtls.Add(new MstPolicyMoneyToPointServiceDtlEntity
                {
                    PolicyCode = policyCode,
                    CardType = d.CardType!.Trim(),
                    NetworkID = networkId,
                    ConvertValue = d.ConvertValue ?? 1000,
                    ConvertPoint = d.ConvertPoint ?? 0,
                    ValueRankCardType = d.ValueRankCardType ?? 0,
                    DiscountRate = d.DiscountRate ?? 0,
                    FlagActive = flagActive,
                    Remark = d.Remark?.Trim(),
                    LogLUBy = actor,
                    LogLUDTimeUTC = now
                });
            }

            // Master.Loyalty.cs:18328-18345: khi lưu chính sách active mới, ngưng kích hoạt các chính sách khác
            if (flagActive == "1" && !req.KeepOthersActive)
            {
                var otherHdrs = await db.MstPolicyMoneyToPointServices
                    .Where(x => x.PolicyCode != policyCode && x.FlagActive == "1")
                    .ToListAsync();
                foreach (var oh in otherHdrs) oh.FlagActive = "0";

                var otherDtls = await db.MstPolicyMoneyToPointServiceDtls
                    .Where(d => d.PolicyCode != policyCode && d.FlagActive == "1")
                    .ToListAsync();
                foreach (var od in otherDtls) od.FlagActive = "0";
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

        var savedHdr = await db.MstPolicyMoneyToPointServices.AsNoTracking().FirstAsync(x => x.PolicyCode == policyCode);
        var savedDtls = await db.MstPolicyMoneyToPointServiceDtls.AsNoTracking().Where(d => d.PolicyCode == policyCode).OrderBy(d => d.CardType).ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPolicyMoneyToPointServiceController.cs::WA_Mst_PolicyMoneyToPointService_Save — Mst_PolicyMoneyToPointService",
            Mst_PolicyMoneyToPointService = ProjectHeader(savedHdr),
            Lst_Mst_PolicyMoneyToPointServiceDtl = savedDtls.Select(ProjectDtl).ToList()
        });
    }

    // 3. Partial PUT Update anti-wipe (Ft_Cols_Upd)
    [HttpPost("/api/mst-policy-money-to-point-service/update"), HttpPut("/api/mst-policy-money-to-point-service/update"),
     HttpPost("/Mst_PolicyMoneyToPointService/Update"), HttpPut("/Mst_PolicyMoneyToPointService/Update")]
    public async Task<IActionResult> Update([FromBody] MstPolicyMoneyUpdateReq? req)
    {
        var hdr = req?.Mst_PolicyMoneyToPointService;
        var policyCode = (hdr?.PolicyCode ?? req?.PolicyCode)?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(policyCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_PolicyMoneyToPointService_Save, Message = "Thiếu PolicyCode." });

        var existing = await db.MstPolicyMoneyToPointServices.FirstOrDefaultAsync(x => x.PolicyCode == policyCode);
        if (existing == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_PolicyMoneyToPointService_Get, Message = $"Không tìm thấy PolicyCode '{policyCode}'." });

        var cols = (req?.Ft_Cols_Upd ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToUpperInvariant())
            .ToHashSet();
        var hasColFilter = cols.Count > 0;
        bool ShouldUpdate(string col, object? val) => hasColFilter
            ? (cols.Contains($"MST_POLICYMONEYTOPOINTSERVICE.{col}".ToUpperInvariant()) || cols.Contains(col.ToUpperInvariant()))
            : val != null;

        var effStart = hdr?.EffDateStart ?? req?.EffDateStart;
        var effEnd = hdr?.EffDateEnd ?? req?.EffDateEnd;
        var flagActive = hdr?.FlagActive ?? req?.FlagActive;
        var remark = hdr?.Remark ?? req?.Remark;

        if (ShouldUpdate("EffDateStart", effStart) && !string.IsNullOrWhiteSpace(effStart))
            existing.EffDateStart = effStart.Trim();
        if (ShouldUpdate("EffDateEnd", effEnd) && !string.IsNullOrWhiteSpace(effEnd))
            existing.EffDateEnd = effEnd.Trim();
        if (ShouldUpdate("FlagActive", flagActive) && !string.IsNullOrWhiteSpace(flagActive))
            existing.FlagActive = flagActive.Trim();
        if (ShouldUpdate("Remark", remark) && remark != null)
            existing.Remark = remark.Trim();

        existing.LogLUDTimeUTC = NowUtc();
        existing.LogLUBy = Actor(req?.WAUserCode ?? hdr?.LogLUBy);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstPolicyMoneyToPointServiceController.cs::Update — Mst_PolicyMoneyToPointService",
            Mst_PolicyMoneyToPointService = ProjectHeader(existing)
        });
    }
}

public class MstPolicyMoneySearchReq
{
    public string? PolicyCode { get; set; }
    public string? FlagActive { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstPolicyMoneySaveReq
{
    public string? NetworkID { get; set; }
    public string? WAUserCode { get; set; }
    public bool KeepOthersActive { get; set; } = false;
    public MstPolicyMoneyHeaderReq? Mst_PolicyMoneyToPointService { get; set; }
    public List<MstPolicyMoneyDtlReq>? Lst_Mst_PolicyMoneyToPointServiceDtl { get; set; }
}

public class MstPolicyMoneyUpdateReq
{
    public string? PolicyCode { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? WAUserCode { get; set; }
    public string? Ft_Cols_Upd { get; set; }
    public MstPolicyMoneyHeaderReq? Mst_PolicyMoneyToPointService { get; set; }
}

public class MstPolicyMoneyHeaderReq
{
    public string? PolicyCode { get; set; }
    public string? NetworkID { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstPolicyMoneyDtlReq
{
    public string? CardType { get; set; }
    public double? ConvertValue { get; set; }
    public double? ConvertPoint { get; set; }
    public double? ValueRankCardType { get; set; }
    public double? DiscountRate { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
}
