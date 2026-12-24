using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstBirthPolicyController.cs &amp; Master.Loyalty.cs:9600-11690 — Mst_BirthPolicy &amp; Mst_BirthPolicyDtl
/// (WA_Mst_BirthPolicy_Get / WA_Mst_BirthPolicy_Save / WA_Mst_BirthPolicy_Update + FlagPoint XOR FlagVoucher + partial anti-wipe).
/// </summary>
[Authorize]
public class MstBirthPolicyController(AppDbContext db) : ControllerBase
{

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private static string TodayVn() => DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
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

    private static string ComputeFlagShow(MstBirthPolicyEntity x, string todayVn)
    {
        var start = x.EffDateStart ?? "";
        var end = string.IsNullOrWhiteSpace(x.EffDateEnd) ? LoyaltyConst.DateTimeSpecial.DateMax : x.EffDateEnd!;
        return string.CompareOrdinal(start, todayVn) <= 0 && string.CompareOrdinal(todayVn, end) <= 0 ? "1" : "0";
    }

    private static object ProjectPolicy(MstBirthPolicyEntity x, string todayVn) => new
    {
        x.BirthPolicyNo,
        x.NetworkID,
        x.ParamPrType,
        x.BirthPolicyName,
        x.EffDateStart,
        x.EffDateEnd,
        x.FlagActive,
        x.FlagPoint,
        x.FlagVoucher,
        x.Remark,
        x.LogLUDTimeUTC,
        x.LogLUBy,
        FlagShow = ComputeFlagShow(x, todayVn)
    };

    private static object ProjectDtl(MstBirthPolicyDtlEntity d) => new
    {
        d.BirthPolicyNo,
        d.CardType,
        d.NetworkID,
        d.Point,
        d.VoucherValue,
        d.VoucherExpireDays,
        d.Remark,
        d.LogLUDTimeUTC,
        d.LogLUBy
    };

    // 1. WA_Mst_BirthPolicy_Get (Master.Loyalty.cs:10606)
    [HttpGet("/api/mst-birth-policy/get"), HttpPost("/api/mst-birth-policy/get"),
     HttpGet("/Mst_BirthPolicy/Search"), HttpPost("/Mst_BirthPolicy/Search"),
     HttpGet("/Mst_BirthPolicy/GetAllActive"), HttpPost("/Mst_BirthPolicy/GetAllActive"),
     HttpGet("/Mst_BirthPolicy/GetByBirthPolicyNo"), HttpPost("/Mst_BirthPolicy/GetByBirthPolicyNo"),
     HttpPost("/MstBirthPolicy/WA_Mst_BirthPolicy_Get")]
    public async Task<IActionResult> Get([FromBody] MstBirthPolicySearchReq? body = null, [FromQuery] MstBirthPolicySearchReq? query = null)
    {
        var req = body ?? query ?? new MstBirthPolicySearchReq();
        var q = db.MstBirthPolicies.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.BirthPolicyNo))
        {
            var bp = req.BirthPolicyNo.Trim();
            q = q.Where(x => x.BirthPolicyNo == bp);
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
        if (!string.IsNullOrWhiteSpace(req.FlagPoint))
        {
            var fp = req.FlagPoint.Trim();
            q = q.Where(x => x.FlagPoint == fp);
        }
        if (!string.IsNullOrWhiteSpace(req.FlagVoucher))
        {
            var fv = req.FlagVoucher.Trim();
            q = q.Where(x => x.FlagVoucher == fv);
        }
        if (!string.IsNullOrWhiteSpace(req.KeyWord))
        {
            var pat = LikePat(req.KeyWord);
            var patRaw = $"%{req.KeyWord.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.BirthPolicyNo.ToLower(), pat, "\\") ||
                (x.BirthPolicyName != null && (EF.Functions.Like(x.BirthPolicyName.ToLower(), pat, "\\") || EF.Functions.Like(x.BirthPolicyName, patRaw, "\\"))) ||
                (x.Remark != null && EF.Functions.Like(x.Remark.ToLower(), pat, "\\")));
        }

        var todayVn = TodayVn();
        var allFiltered = await q.OrderByDescending(x => x.LogLUDTimeUTC).ThenBy(x => x.BirthPolicyNo).AsNoTracking().ToListAsync();
        if (!string.IsNullOrWhiteSpace(req.FlagShow))
        {
            var fs = req.FlagShow.Trim();
            allFiltered = allFiltered.Where(x => ComputeFlagShow(x, todayVn) == fs).ToList();
        }

        var myCount = allFiltered.Count;
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var paged = allFiltered.Skip(pageIndex * pageSize).Take(pageSize).ToList();

        var bpNos = paged.Select(x => x.BirthPolicyNo).ToList();
        var dtls = bpNos.Count == 0
            ? []
            : await db.MstBirthPolicyDtls.AsNoTracking()
                .Where(d => bpNos.Contains(d.BirthPolicyNo))
                .OrderBy(d => d.BirthPolicyNo).ThenBy(d => d.CardType)
                .ToListAsync();

        var projected = paged.Select(p => ProjectPolicy(p, todayVn)).ToList();
        var projectedDtls = dtls.Select(ProjectDtl).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstBirthPolicyController.cs::WA_Mst_BirthPolicy_Get — Mst_BirthPolicy",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_BirthPolicy = projected,
            Lst_Mst_BirthPolicyDtl = projectedDtls,
            Data = new { Lst_Mst_BirthPolicy = projected, Lst_Mst_BirthPolicyDtl = projectedDtls, Total = myCount }
        });
    }

    // 2. WA_Mst_BirthPolicy_Save (Master.Loyalty.cs:10507 + Mst_BirthPolicy_SaveX:9740-10350)
    [HttpPost("/api/mst-birth-policy/save"), HttpPut("/api/mst-birth-policy/save"),
     HttpPost("/Mst_BirthPolicy/Save"), HttpPut("/Mst_BirthPolicy/Save"),
     HttpPost("/MstBirthPolicy/WA_Mst_BirthPolicy_Save")]
    public async Task<IActionResult> Save([FromBody] MstBirthPolicySaveReq? req)
    {
        if (req == null || req.Mst_BirthPolicy == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_BirthPolicy_Save, Message = "Thiếu payload Mst_BirthPolicy." });

        var hdr = req.Mst_BirthPolicy;
        var bpNo = hdr.BirthPolicyNo?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(bpNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_BirthPolicy_SaveX_InvalidBirthPolicyNo, Message = "Thiếu BirthPolicyNo." });

        var isDelete = string.Equals(req.FlagIsDelete?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "Y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

        var todayVn = TodayVn();
        var existing = await db.MstBirthPolicies.FirstOrDefaultAsync(x => x.BirthPolicyNo == bpNo);

        if (isDelete)
        {
            if (existing == null)
            {
                // Master.Loyalty.cs:9769 — chưa tồn tại khi xóa trả thành công
                return Ok(new { Success = true, Provenance = "port 1:1 MstBirthPolicyController.cs::WA_Mst_BirthPolicy_Save(Delete) — Mst_BirthPolicy", BirthPolicyNo = bpNo });
            }

            // Master.Loyalty.cs:9885 — chỉ cho xóa chính sách có EffDateStart > today
            if (string.CompareOrdinal(existing.EffDateStart ?? "", todayVn) <= 0)
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_BirthPolicy_SaveX_InvalidEffDateStart,
                    Message = $"Chỉ được xóa chính sách có EffDateStart > ngày hiện tại ({todayVn})."
                });
            }

            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                var oldDtls = await db.MstBirthPolicyDtls.Where(d => d.BirthPolicyNo == bpNo).ToListAsync();
                db.MstBirthPolicyDtls.RemoveRange(oldDtls);
                var paramType = existing.ParamPrType;
                var removedStart = existing.EffDateStart;
                var removedLu = existing.LogLUDTimeUTC ?? "";
                db.MstBirthPolicies.Remove(existing);
                await db.SaveChangesAsync();

                // Master.Loyalty.cs:10275-10317 — cập nhật lại EffDateStart/EffDateEnd chính sách liền kề
                var sameTypeList = await db.MstBirthPolicies
                    .Where(x => x.ParamPrType == paramType)
                    .OrderBy(x => x.LogLUDTimeUTC)
                    .ToListAsync();
                var afterPolicy = sameTypeList
                    .FirstOrDefault(x => string.CompareOrdinal(x.LogLUDTimeUTC ?? "", removedLu) > 0);
                if (afterPolicy != null)
                {
                    afterPolicy.EffDateStart = removedStart;
                }
                else
                {
                    var latest = await db.MstBirthPolicies
                        .Where(x => x.ParamPrType == paramType)
                        .OrderByDescending(x => x.LogLUDTimeUTC)
                        .FirstOrDefaultAsync();
                    if (latest != null) latest.EffDateEnd = LoyaltyConst.DateTimeSpecial.DateMax;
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

            return Ok(new { Success = true, Provenance = "port 1:1 MstBirthPolicyController.cs::WA_Mst_BirthPolicy_Save(Delete) — Mst_BirthPolicy", BirthPolicyNo = bpNo });
        }

        // Validate FlagPoint XOR FlagVoucher = đúng 1 cờ '1' (Master.Loyalty.cs:9797)
        var flagPoint = string.Equals(hdr.FlagPoint?.Trim(), "1", StringComparison.Ordinal) ? "1" : "0";
        var flagVoucher = string.Equals(hdr.FlagVoucher?.Trim(), "1", StringComparison.Ordinal) ? "1" : "0";
        if ((flagPoint == "1") == (flagVoucher == "1"))
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_BirthPolicy_SaveX_InvalidFlagPointVoucher,
                Message = "Chỉ được chọn 1 loại tặng: FlagPoint hoặc FlagVoucher = '1' (không cả hai, không cả không)."
            });
        }

        if (string.IsNullOrWhiteSpace(hdr.BirthPolicyName) && existing == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_BirthPolicy_SaveX_InvalidBirthPolicyName,
                Message = "Thiếu tên chính sách BirthPolicyName."
            });
        }

        var effStartRaw = hdr.EffDateStart?.Trim() ?? existing?.EffDateStart ?? "";
        if (!DateTime.TryParse(effStartRaw, out var dtEffStart))
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_BirthPolicy_SaveX_InvalidEffDateStart,
                Message = "Ngày hiệu lực EffDateStart không hợp lệ."
            });
        }
        var effStart = dtEffStart.ToString("yyyy-MM-dd");
        var effEndPre = dtEffStart.AddDays(-1).ToString("yyyy-MM-dd");
        var paramPrType = string.IsNullOrWhiteSpace(hdr.ParamPrType) ? (existing?.ParamPrType ?? "BIRTHDAY") : hdr.ParamPrType.Trim();

        // Master.Loyalty.cs:9841 — không cho trùng/lùi EffDateStart so với chính sách cùng ParamPrType (khác BirthPolicyNo đang lưu)
        var sameTypeOthers = await db.MstBirthPolicies.AsNoTracking()
            .Where(x => x.BirthPolicyNo != bpNo && x.ParamPrType == paramPrType)
            .Select(x => x.EffDateStart)
            .ToListAsync();
        var overlap = sameTypeOthers.Any(es => string.CompareOrdinal(es ?? "", effStart) >= 0);
        if (overlap)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_BirthPolicy_SaveX_InvalidEffDateStart,
                Message = $"EffDateStart ({effStart}) phải lớn hơn ngày hiệu lực của chính sách trước cùng loại ({paramPrType})."
            });
        }

        if (req.Lst_Mst_BirthPolicyDtl == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_BirthPolicy_SaveX_Input_Mst_BirthPolicyDtlTblNotFound,
                Message = "Thiếu bảng chi tiết Lst_Mst_BirthPolicyDtl."
            });
        }

        foreach (var d in req.Lst_Mst_BirthPolicyDtl)
        {
            if (d.VoucherValue < 0 || d.VoucherExpireDays < 0 || (d.VoucherValue > 0 && d.VoucherExpireDays <= 0))
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_BirthPolicy_SaveX_InvalidValue,
                    Message = $"Chi tiết hạng '{d.CardType}': VoucherValue/VoucherExpireDays phải >= 0, và nếu VoucherValue > 0 thì VoucherExpireDays > 0."
                });
            }
        }

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? hdr.LogLUBy);
        var netId = !string.IsNullOrWhiteSpace(hdr.NetworkID) ? hdr.NetworkID.Trim()
            : (!string.IsNullOrWhiteSpace(req.NetworkID) ? req.NetworkID.Trim() : (existing?.NetworkID ?? "3253935000"));

        if (existing == null)
        {
            existing = new MstBirthPolicyEntity
            {
                BirthPolicyNo = bpNo,
                NetworkID = netId,
                ParamPrType = paramPrType,
                BirthPolicyName = hdr.BirthPolicyName?.Trim(),
                EffDateStart = effStart,
                EffDateEnd = string.IsNullOrWhiteSpace(hdr.EffDateEnd) ? LoyaltyConst.DateTimeSpecial.DateMax : hdr.EffDateEnd.Trim(),
                FlagActive = string.IsNullOrWhiteSpace(hdr.FlagActive) ? "1" : hdr.FlagActive.Trim(),
                FlagPoint = flagPoint,
                FlagVoucher = flagVoucher,
                Remark = hdr.Remark?.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.MstBirthPolicies.Add(existing);
        }
        else
        {
            // Partial PUT anti-wipe: giữ nguyên các cột không gửi
            existing.NetworkID = netId;
            existing.ParamPrType = paramPrType;
            if (hdr.BirthPolicyName != null) existing.BirthPolicyName = hdr.BirthPolicyName.Trim();
            existing.EffDateStart = effStart;
            if (!string.IsNullOrWhiteSpace(hdr.EffDateEnd)) existing.EffDateEnd = hdr.EffDateEnd.Trim();
            if (!string.IsNullOrWhiteSpace(hdr.FlagActive)) existing.FlagActive = hdr.FlagActive.Trim();
            existing.FlagPoint = flagPoint;
            existing.FlagVoucher = flagVoucher;
            if (hdr.Remark != null) existing.Remark = hdr.Remark.Trim();
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;
        }

        // Replace Dtl cho BirthPolicyNo
        var curDtls = await db.MstBirthPolicyDtls.Where(d => d.BirthPolicyNo == bpNo).ToListAsync();
        db.MstBirthPolicyDtls.RemoveRange(curDtls);
        foreach (var d in req.Lst_Mst_BirthPolicyDtl.Where(x => !string.IsNullOrWhiteSpace(x.CardType)))
        {
            db.MstBirthPolicyDtls.Add(new MstBirthPolicyDtlEntity
            {
                BirthPolicyNo = bpNo,
                CardType = d.CardType!.Trim(),
                NetworkID = string.IsNullOrWhiteSpace(d.NetworkID) ? netId : d.NetworkID.Trim(),
                Point = d.Point,
                VoucherValue = d.VoucherValue,
                VoucherExpireDays = d.VoucherExpireDays,
                Remark = d.Remark?.Trim(),
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }

        // Update pre program EffDateEnd = effStart - 1 ngày (Master.Loyalty.cs:10246-10270)
        var prevPolicy = await db.MstBirthPolicies
            .Where(x => x.BirthPolicyNo != bpNo && x.ParamPrType == paramPrType)
            .OrderByDescending(x => x.LogLUDTimeUTC)
            .FirstOrDefaultAsync();
        if (prevPolicy != null)
            prevPolicy.EffDateEnd = effEndPre;

        await db.SaveChangesAsync();
        var savedDtls = await db.MstBirthPolicyDtls.AsNoTracking().Where(d => d.BirthPolicyNo == bpNo).OrderBy(d => d.CardType).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstBirthPolicyController.cs::WA_Mst_BirthPolicy_Save — Mst_BirthPolicy",
            Mst_BirthPolicy = ProjectPolicy(existing, todayVn),
            Lst_Mst_BirthPolicyDtl = savedDtls.Select(ProjectDtl).ToList()
        });
    }

    // 3. WA_Mst_BirthPolicy_Update (Master.Loyalty.cs:11600 + Mst_BirthPolicy_UpdateX:11093-11450)
    [HttpPost("/api/mst-birth-policy/update"), HttpPut("/api/mst-birth-policy/update"),
     HttpPost("/Mst_BirthPolicy/Update"), HttpPut("/Mst_BirthPolicy/Update"),
     HttpPost("/MstBirthPolicy/WA_Mst_BirthPolicy_Update")]
    public async Task<IActionResult> Update([FromBody] MstBirthPolicySaveReq? req)
    {
        if (req == null || req.Mst_BirthPolicy == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.WAS_Mst_BirthPolicy_Update, Message = "Thiếu payload Mst_BirthPolicy." });

        var hdr = req.Mst_BirthPolicy;
        var bpNo = hdr.BirthPolicyNo?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(bpNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_BirthPolicy_UpdateX_InvalidBirthPolicyNo, Message = "Thiếu BirthPolicyNo." });

        var flagPoint = string.Equals(hdr.FlagPoint?.Trim(), "1", StringComparison.Ordinal) ? "1" : "0";
        var flagVoucher = string.Equals(hdr.FlagVoucher?.Trim(), "1", StringComparison.Ordinal) ? "1" : "0";
        if ((flagPoint == "1") == (flagVoucher == "1"))
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_BirthPolicy_SaveX_InvalidFlagPointVoucher,
                Message = "Chỉ được chọn 1 loại tặng: FlagPoint hoặc FlagVoucher = '1' (không cả hai, không cả không)."
            });
        }

        var existing = await db.MstBirthPolicies.FirstOrDefaultAsync(x => x.BirthPolicyNo == bpNo);
        if (existing == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_BirthPolicy_CheckDB_BirthPolicyNoNotFound, Message = $"Không tìm thấy Mst_BirthPolicy '{bpNo}'." });

        var todayVn = TodayVn();
        // Master.Loyalty.cs:11177 — không cho sửa chính sách đã qua ngày hiệu lực (EffDateStart < today)
        if (string.CompareOrdinal(existing.EffDateStart ?? "", todayVn) < 0)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_BirthPolicy_UpdateX_InvalidEffDateStart,
                Message = $"Chính sách '{bpNo}' có EffDateStart ({existing.EffDateStart}) < ngày hiện tại ({todayVn}), không được cập nhật."
            });
        }

        if (req.Lst_Mst_BirthPolicyDtl == null)
        {
            return BadRequest(new
            {
                Success = false,
                ErrorCode = LoyaltyErrors.Mst_BirthPolicy_UpdateX_Input_Mst_BirthPolicyDtlTblNotFound,
                Message = "Thiếu bảng chi tiết Lst_Mst_BirthPolicyDtl."
            });
        }

        foreach (var d in req.Lst_Mst_BirthPolicyDtl)
        {
            if (d.VoucherValue < 0 || d.VoucherExpireDays < 0 || (d.VoucherValue > 0 && d.VoucherExpireDays <= 0))
            {
                return BadRequest(new
                {
                    Success = false,
                    ErrorCode = LoyaltyErrors.Mst_BirthPolicy_UpdateX_InvalidValue,
                    Message = $"Chi tiết hạng '{d.CardType}': VoucherValue/VoucherExpireDays phải >= 0, và nếu VoucherValue > 0 thì VoucherExpireDays > 0."
                });
            }
        }

        var now = NowUtc();
        var actor = Actor(req.WAUserCode ?? hdr.LogLUBy);

        // Partial PUT anti-wipe: giữ nguyên ParamPrType, EffDateStart, EffDateEnd, BirthPolicyName/Remark nếu không gửi
        if (!string.IsNullOrWhiteSpace(hdr.FlagActive)) existing.FlagActive = hdr.FlagActive.Trim();
        existing.FlagPoint = flagPoint;
        existing.FlagVoucher = flagVoucher;
        if (hdr.BirthPolicyName != null) existing.BirthPolicyName = hdr.BirthPolicyName.Trim();
        if (hdr.Remark != null) existing.Remark = hdr.Remark.Trim();
        existing.LogLUDTimeUTC = now;
        existing.LogLUBy = actor;

        var existingDtls = await db.MstBirthPolicyDtls.Where(d => d.BirthPolicyNo == bpNo).ToListAsync();
        var dtlMap = existingDtls.ToDictionary(x => x.CardType, StringComparer.OrdinalIgnoreCase);

        foreach (var d in req.Lst_Mst_BirthPolicyDtl.Where(x => !string.IsNullOrWhiteSpace(x.CardType)))
        {
            var ct = d.CardType!.Trim();
            if (dtlMap.TryGetValue(ct, out var cur))
            {
                cur.Point = d.Point;
                cur.VoucherValue = d.VoucherValue;
                cur.VoucherExpireDays = d.VoucherExpireDays;
                if (d.Remark != null) cur.Remark = d.Remark.Trim();
                cur.LogLUDTimeUTC = now;
                cur.LogLUBy = actor;
            }
            else
            {
                db.MstBirthPolicyDtls.Add(new MstBirthPolicyDtlEntity
                {
                    BirthPolicyNo = bpNo,
                    CardType = ct,
                    NetworkID = string.IsNullOrWhiteSpace(d.NetworkID) ? existing.NetworkID : d.NetworkID.Trim(),
                    Point = d.Point,
                    VoucherValue = d.VoucherValue,
                    VoucherExpireDays = d.VoucherExpireDays,
                    Remark = d.Remark?.Trim(),
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                });
            }
        }

        await db.SaveChangesAsync();
        var updatedDtls = await db.MstBirthPolicyDtls.AsNoTracking().Where(d => d.BirthPolicyNo == bpNo).OrderBy(d => d.CardType).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstBirthPolicyController.cs::WA_Mst_BirthPolicy_Update — Mst_BirthPolicy",
            Mst_BirthPolicy = ProjectPolicy(existing, todayVn),
            Lst_Mst_BirthPolicyDtl = updatedDtls.Select(ProjectDtl).ToList()
        });
    }

    [HttpPost("/api/mst-birth-policy/delete"), HttpDelete("/api/mst-birth-policy/delete"),
     HttpPost("/Mst_BirthPolicy/Delete")]
    public Task<IActionResult> Delete([FromBody] MstBirthPolicyKeyReq? req)
        => Save(new MstBirthPolicySaveReq
        {
            FlagIsDelete = "1",
            Mst_BirthPolicy = new MstBirthPolicyInputReq { BirthPolicyNo = req?.BirthPolicyNo }
        });
}

public class MstBirthPolicySearchReq
{
    public string? BirthPolicyNo { get; set; }
    public string? ParamPrType { get; set; }
    public string? FlagActive { get; set; }
    public string? FlagPoint { get; set; }
    public string? FlagVoucher { get; set; }
    public string? FlagShow { get; set; }
    public string? KeyWord { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 50;
}

public class MstBirthPolicySaveReq
{
    public string? FlagIsDelete { get; set; }
    public string? NetworkID { get; set; }
    public string? WAUserCode { get; set; }
    public MstBirthPolicyInputReq? Mst_BirthPolicy { get; set; }
    public List<MstBirthPolicyDtlInputReq>? Lst_Mst_BirthPolicyDtl { get; set; }
}

public class MstBirthPolicyInputReq
{
    public string? BirthPolicyNo { get; set; }
    public string? NetworkID { get; set; }
    public string? ParamPrType { get; set; }
    public string? BirthPolicyName { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public string? FlagActive { get; set; }
    public string? FlagPoint { get; set; }
    public string? FlagVoucher { get; set; }
    public string? Remark { get; set; }
    public string? LogLUBy { get; set; }
}

public class MstBirthPolicyDtlInputReq
{
    public string? CardType { get; set; }
    public string? NetworkID { get; set; }
    public double Point { get; set; }
    public double VoucherValue { get; set; }
    public double VoucherExpireDays { get; set; }
    public string? Remark { get; set; }
}

public class MstBirthPolicyKeyReq
{
    public string? BirthPolicyNo { get; set; }
}
