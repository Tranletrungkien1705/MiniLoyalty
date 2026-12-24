using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Crd_MemberController.cs — Crd_Member (17 WebAPI actions từ 13.ClientGate/Crd_MemberController.cs
/// kết hợp 16 Biz actions từ 11.BackEnd/CrdMemberController.cs → Card.cs LIVE + Transaction.cs).
/// </summary>
[Authorize]
public class CrdMemberController(AppDbContext db) : ControllerBase
{
    // --- MVC View ---

    // =========================================================================
    // HELPER: Like escape (bẫy #18/#31 SQLite/Postgres), chuẩn hóa chuỗi, sinh mã, chiếu đủ 89 cột + enrich
    // =========================================================================
    private static string LikePat(string raw)
    {
        var s = raw.Trim().ToLowerInvariant()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
        return $"%{s}%";
    }

    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private static string TodayStr() => DateTime.UtcNow.ToString("yyyy-MM-dd");
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }

    private static string? UtcToLocalStr(string? utcStr, double offsetHours = 7)
    {
        if (string.IsNullOrWhiteSpace(utcStr)) return utcStr;
        if (DateTime.TryParseExact(utcStr.Trim(), ["yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt.AddHours(offsetHours).ToString("yyyy-MM-dd HH:mm:ss");
        return utcStr;
    }

    private async Task<string> GenMemberNoAsync()
    {
        // Port GenMemberNo (Card.cs:28016): sinh mã HV + 6 chữ số tăng dần không trùng
        var existing = await db.CrdMembers.AsNoTracking()
            .Where(x => EF.Functions.Like(x.MemberNo.ToLower(), "hv%", "\\"))
            .Select(x => x.MemberNo)
            .ToListAsync();
        long maxNum = 0;
        foreach (var code in existing)
        {
            if (code.Length >= 3 && long.TryParse(code[2..], out var n) && n > maxNum) maxNum = n;
        }
        return $"HV{(maxNum + 1):D6}";
    }

    private async Task<string> GenCardNoAsync(string memberNo)
    {
        var count = await db.CrdCards.AsNoTracking().CountAsync(c => c.MemberNo == memberNo);
        return $"{memberNo}-{(count + 1):D2}";
    }

    private async Task<List<object>> ProjectMembersAsync(List<CrdMemberEntity> list, double utcOffset = 7)
    {
        if (list.Count == 0) return [];
        var memberNos = list.Select(x => x.MemberNo).ToList();

        // Subquery top 1 thẻ mới nhất (Card.cs:11460-11468)
        var cards = await db.CrdCards.AsNoTracking()
            .Where(c => memberNos.Contains(c.MemberNo))
            .OrderByDescending(c => c.CreateDTimeUTC)
            .ToListAsync();
        var latestCardMap = cards
            .GroupBy(c => c.MemberNo)
            .ToDictionary(g => g.Key, g => g.First());

        // Enrich tên đại lý từ Mst_NNT
        var dlCodes = list.SelectMany(m => new[] { m.DLCodeRegis, m.DLCodeExceptionally })
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct()
            .ToList();
        var dealerMap = await db.MstNnts
            .Where(n => n.DLCode != null && dlCodes.Contains(n.DLCode))
            .GroupBy(n => n.DLCode!)
            .ToDictionaryAsync(g => g.Key, g => g.First().NNTFullName);

        return list.Select(m =>
        {
            latestCardMap.TryGetValue(m.MemberNo, out var cc);
            dealerMap.TryGetValue(m.DLCodeRegis ?? "", out var dlName);
            string? dlExcepName = null;
            if (!string.IsNullOrWhiteSpace(m.DLCodeExceptionally))
                dealerMap.TryGetValue(m.DLCodeExceptionally, out dlExcepName);

            return (object)new
            {
                // 89 cột DB Crd_Member (trả đủ 100%, chống lỗi câm §12)
                m.MemberNo, m.NetworkID, m.OrgID, m.DLCodeRegis, m.DLCodeExceptionally,
                m.RegistrationDate, m.CustomerCode, m.ProvinceCode, m.DistrictCode, m.UserCode_Member,
                m.MemberName, m.MemberGender, m.IDCardNo, m.PhoneNo, m.DateOfBirth, m.MemAddress,
                m.CarNo, m.VIN, m.ModelCode, m.ModelName, m.TradeMarkCode, m.EffDateStart, m.EffDateEnd,
                m.PointTotal, m.PointBlock, m.PointAvail, m.AmountTotal, m.AmountBlock, m.AmountAvail,
                m.QtyVisitTotal, m.QtyVisitBlock, m.QtyVisitAvail,
                m.PointBegin, m.PointEnd, m.AmountBegin, m.AmountEnd, m.QtyVisitBegin, m.QtyVisitEnd,
                m.PointCardRank, m.AmountCardRank,
                m.CardTypeUse, m.CardTypeInit, m.MemberActiveDate, m.FlagExceptionally,
                m.MemberNoIntro, m.CarNoIntro, m.PointIntro, m.PointBuyCar, m.PointBuyCreta,
                m.PointVoucherNewCar, m.PointVoucher, m.PointActualVoucher, m.PointActualVCNewCar,
                m.DealNo, m.TVBHName,
                m.CreateDTimeUTC, m.CreateBy, m.LUDTimeUTC, m.LUBy,
                m.InactiveDTimeUTC, m.InactiveBy,
                m.RegisAppr1DTimeUTC, m.RegisAppr1By, m.RegisAppr2DTimeUTC, m.RegisAppr2By,
                RegisFinishDTimeUTC = UtcToLocalStr(m.RegisFinishDTimeUTC, utcOffset),
                m.RegisFinishBy, m.RegisCancelDTimeUTC, m.RegisCancelBy,
                m.ApproveDTimeUTC, m.ApproveBy, m.CancelDTimeUTC, m.CancelBy,
                m.MemberStatus, m.RegisStatus, m.Remark, m.LogLUDTimeUTC, m.LogLUBy,
                m.CardSourceCode, m.CardStatus, m.FlagExceptionCard,
                m.MemberFilePath, m.MemberFileName,
                m.SourceRegisType, m.ReqMemberRegisterCodeSys, m.ReqMemberRegisterCodeOS,
                m.PurchaseType, m.WarrantyExpiryDate, m.InvoiceDate,
                m.DLCodeRequest, m.CalcDTimeUTC, m.PointOpenCard,
                // Enrich chuẩn nguồn
                cc_CardNo = cc?.CardNo,
                cm_FlagShow = LoyaltyConst.FlagShow(m.MemberStatus),
                mcs_CardSourceName = m.CardSourceCode,
                mdcp_DLCPCode = m.DLCodeRegis,
                mdcp_DLCPName = dlName,
                mdcpe_DLCPCodeExcep = m.DLCodeExceptionally,
                mdcpe_DLCPNameExcep = dlExcepName
            };
        }).ToList();
    }

    private IQueryable<CrdMemberEntity> ApplyMemberSearchFilter(IQueryable<CrdMemberEntity> q, CrdMemberSearchReq req)
    {
        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var exactOrg = req.OrgID.Trim().ToLowerInvariant();
            q = q.Where(x => x.OrgID.ToLower() == exactOrg);
        }
        if (!string.IsNullOrWhiteSpace(req.MemberNo))
        {
            var p = LikePat(req.MemberNo);
            q = q.Where(x => EF.Functions.Like(x.MemberNo.ToLower(), p, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.MemberName))
        {
            var p = LikePat(req.MemberName);
            q = q.Where(x => EF.Functions.Like(x.MemberName.ToLower(), p, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.PhoneNo))
        {
            var p = LikePat(req.PhoneNo);
            q = q.Where(x => EF.Functions.Like(x.PhoneNo.ToLower(), p, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.CarNo))
        {
            var p = LikePat(req.CarNo);
            q = q.Where(x => EF.Functions.Like(x.CarNo.ToLower(), p, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.VIN))
        {
            var p = LikePat(req.VIN);
            q = q.Where(x => EF.Functions.Like(x.VIN.ToLower(), p, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.DLCodeRegis))
        {
            var dl = req.DLCodeRegis.Trim().ToLowerInvariant();
            q = q.Where(x => EF.Functions.Like(x.DLCodeRegis.ToLower(), dl, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(req.RegisStatus))
        {
            var st = req.RegisStatus.Trim().ToUpperInvariant();
            q = q.Where(x => x.RegisStatus != null && x.RegisStatus.ToUpper() == st);
        }
        if (!string.IsNullOrWhiteSpace(req.SourceRegisType))
        {
            var src = req.SourceRegisType.Trim().ToUpperInvariant();
            q = q.Where(x => x.SourceRegisType != null && x.SourceRegisType.ToUpper() == src);
        }
        if (!string.IsNullOrWhiteSpace(req.CardTypeUse))
        {
            var ranks = req.CardTypeUse.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(r => r.ToUpperInvariant()).ToList();
            if (ranks.Count == 1)
            {
                var r0 = ranks[0];
                q = q.Where(x => x.CardTypeUse != null && x.CardTypeUse.ToUpper() == r0);
            }
            else if (ranks.Count > 1)
            {
                q = q.Where(x => x.CardTypeUse != null && ranks.Contains(x.CardTypeUse.ToUpper()));
            }
        }
        if (!string.IsNullOrWhiteSpace(req.FlagExceptionally))
        {
            var fe = req.FlagExceptionally.Trim();
            q = q.Where(x => x.FlagExceptionally == fe);
        }
        if (req.MinPointAvail.HasValue)
        {
            var minPt = req.MinPointAvail.Value;
            q = q.Where(x => (x.PointAvail ?? 0) >= minPt);
        }
        if (!string.IsNullOrWhiteSpace(req.RegistrationDateFrom))
        {
            var d = req.RegistrationDateFrom.Trim();
            q = q.Where(x => string.Compare(x.RegistrationDate, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.RegistrationDateTo))
        {
            var d = req.RegistrationDateTo.Trim();
            q = q.Where(x => string.Compare(x.RegistrationDate, d) <= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.MemberActiveDateFrom))
        {
            var d = req.MemberActiveDateFrom.Trim();
            q = q.Where(x => x.MemberActiveDate != null && string.Compare(x.MemberActiveDate, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.MemberActiveDateTo))
        {
            var d = req.MemberActiveDateTo.Trim();
            q = q.Where(x => x.MemberActiveDate != null && string.Compare(x.MemberActiveDate, d) <= 0);
        }
        // Mapping cm_FlagShow giống hệt Crd_MemberController.cs:1650-1665
        if (!string.IsNullOrWhiteSpace(req.cm_FlagShow))
        {
            var fs = req.cm_FlagShow.Trim();
            if (fs == "1") q = q.Where(x => x.MemberStatus == LoyaltyConst.MemberStatus.Approve);
            else if (fs == "0") q = q.Where(x => x.MemberStatus == LoyaltyConst.MemberStatus.Cancel);
            else if (fs == "-1") q = q.Where(x => x.MemberStatus == LoyaltyConst.MemberStatus.Pending);
        }
        if (!string.IsNullOrWhiteSpace(req.MemberStatus))
        {
            var ms = req.MemberStatus.Trim().ToUpperInvariant();
            q = q.Where(x => x.MemberStatus != null && x.MemberStatus.ToUpper() == ms);
        }
        return q;
    }

    // =========================================================================
    // 1. Search (WebAPI: Crd_Member/Search → Biz: WA_Crd_Member_GetRegister)
    // =========================================================================
    [HttpPost("/api/crd-member/search"), HttpGet("/api/crd-member/search")]
    [HttpPost("/Crd_Member/Search"), HttpPost("/api/crd-member/get-register")]
    public async Task<IActionResult> Search([FromBody] CrdMemberSearchReq? body = null, [FromQuery] CrdMemberSearchReq? query = null)
    {
        var req = body ?? query ?? new CrdMemberSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = ApplyMemberSearchFilter(db.CrdMembers.AsNoTracking(), req);
        var itemCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.MemberNo)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var projected = await ProjectMembersAsync(rows);
        var pageCount = pageSize == 0 ? 0 : (itemCount + pageSize - 1) / pageSize;

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_MemberController.cs::Search -> WA_Crd_Member_GetRegister — Crd_Member",
            Data = new { PageIndex = pageIndex, PageSize = pageSize, ItemCount = itemCount, PageCount = pageCount, DataList = projected }
        });
    }

    // =========================================================================
    // 2. WA_Crd_Member_Get (Biz: Card.cs:11352 — GUARD MemberStatus = 'APPROVE')
    // =========================================================================
    [HttpPost("/api/crd-member/get"), HttpPost("/CrdMember/WA_Crd_Member_Get")]
    public async Task<IActionResult> GetActiveMembers([FromBody] CrdMemberSearchReq? body = null)
    {
        var req = body ?? new CrdMemberSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 50 : Math.Min(req.Ft_PageSize, 200);

        // GUARD nguồn Card.cs:11422: and cmb.MemberStatus = 'APPROVE' (luôn ép cứng)
        var q = ApplyMemberSearchFilter(
            db.CrdMembers.AsNoTracking().Where(x => x.MemberStatus == LoyaltyConst.MemberStatus.Approve),
            req);

        if (!string.IsNullOrWhiteSpace(req.DLCPCode))
        {
            var dlcp = req.DLCPCode.Trim().ToLowerInvariant();
            var allowedMembers = db.MapQueryDealerMembers
                .Where(mp => EF.Functions.Like(mp.DLCPCode.ToLower(), dlcp, "\\"))
                .Select(mp => mp.MemberNo);
            q = q.Where(x => allowedMembers.Contains(x.MemberNo));
        }

        var myCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.MemberNo).Skip(pageIndex * pageSize).Take(pageSize).ToListAsync();
        var projected = await ProjectMembersAsync(rows);

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 CrdMemberController.cs::WA_Crd_Member_Get — Crd_Member",
            MyCount = myCount,
            Lst_Crd_Member = projected
        });
    }

    // =========================================================================
    // 3. GetByMemberNo (WebAPI: Crd_MemberController.cs:142 — guard APPROVE)
    // =========================================================================
    [HttpGet("/api/crd-member/by-member-no"), HttpPost("/api/crd-member/by-member-no"), HttpGet("/Crd_Member/GetByMemberNo")]
    public async Task<IActionResult> GetByMemberNo([FromQuery] string? memberNo, [FromQuery] string? dlcpCode)
    {
        if (string.IsNullOrWhiteSpace(memberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNo, Message = "Thiếu MemberNo." });

        var key = memberNo.Trim().ToLowerInvariant();
        var q = db.CrdMembers.AsNoTracking()
            .Where(x => EF.Functions.Like(x.MemberNo.ToLower(), key, "\\") && x.MemberStatus == LoyaltyConst.MemberStatus.Approve);

        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim().ToLowerInvariant();
            var allowed = db.MapQueryDealerMembers.Where(m => EF.Functions.Like(m.DLCPCode.ToLower(), dl, "\\")).Select(m => m.MemberNo);
            q = q.Where(x => allowed.Contains(x.MemberNo));
        }

        var found = await q.FirstOrDefaultAsync();
        if (found == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên đang hoạt động: {memberNo}" });

        var proj = await ProjectMembersAsync([found]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 4. GetByPhoneNo (WebAPI: Crd_MemberController.cs:219 — guard APPROVE)
    // =========================================================================
    [HttpGet("/api/crd-member/by-phone"), HttpPost("/api/crd-member/by-phone"), HttpGet("/Crd_Member/GetByPhoneNo")]
    public async Task<IActionResult> GetByPhoneNo([FromQuery] string? phoneNo)
    {
        if (string.IsNullOrWhiteSpace(phoneNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidValues, Message = "Thiếu PhoneNo." });

        var p = phoneNo.Trim().ToLowerInvariant();
        var list = await db.CrdMembers.AsNoTracking()
            .Where(x => EF.Functions.Like(x.PhoneNo.ToLower(), p, "\\") && x.MemberStatus == LoyaltyConst.MemberStatus.Approve)
            .OrderBy(x => x.MemberNo)
            .ToListAsync();

        var proj = await ProjectMembersAsync(list);
        return Ok(new { Success = true, Data = new { Lst_Crd_Member = proj } });
    }

    // =========================================================================
    // 5. GetByCarNo (WebAPI: Crd_MemberController.cs:293 — guard APPROVE)
    // =========================================================================
    [HttpGet("/api/crd-member/by-car-no"), HttpPost("/api/crd-member/by-car-no"), HttpGet("/Crd_Member/GetByCarNo")]
    public async Task<IActionResult> GetByCarNo([FromQuery] string? carNo)
    {
        if (string.IsNullOrWhiteSpace(carNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidValues, Message = "Thiếu CarNo." });

        var p = carNo.Trim().ToLowerInvariant();
        var found = await db.CrdMembers.AsNoTracking()
            .Where(x => EF.Functions.Like(x.CarNo.ToLower(), p, "\\") && x.MemberStatus == LoyaltyConst.MemberStatus.Approve)
            .FirstOrDefaultAsync();

        if (found == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên với biển số: {carNo}" });

        var proj = await ProjectMembersAsync([found]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 6. GetDetailForDMS (WebAPI: Crd_MemberController.cs:369 — OR CarNo/VIN + Map_QueryDealer_Member)
    // =========================================================================
    [HttpGet("/api/crd-member/detail-for-dms"), HttpPost("/api/crd-member/detail-for-dms"), HttpGet("/Crd_Member/GetDetailForDMS")]
    public async Task<IActionResult> GetDetailForDMS([FromQuery] string? carNo, [FromQuery] string? vin, [FromQuery] string? dlcpCode)
    {
        if (string.IsNullOrWhiteSpace(carNo) && string.IsNullOrWhiteSpace(vin))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidValues, Message = "Cần cung cấp CarNo hoặc VIN." });

        var carLower = carNo?.Trim().ToLowerInvariant();
        var vinLower = vin?.Trim().ToLowerInvariant();

        var q = db.CrdMembers.AsNoTracking().Where(x => x.MemberStatus == LoyaltyConst.MemberStatus.Approve);
        if (!string.IsNullOrEmpty(carLower) && !string.IsNullOrEmpty(vinLower))
            q = q.Where(x => EF.Functions.Like(x.CarNo.ToLower(), carLower, "\\") || EF.Functions.Like(x.VIN.ToLower(), vinLower, "\\"));
        else if (!string.IsNullOrEmpty(carLower))
            q = q.Where(x => EF.Functions.Like(x.CarNo.ToLower(), carLower, "\\"));
        else
            q = q.Where(x => EF.Functions.Like(x.VIN.ToLower(), vinLower!, "\\"));

        var found = await q.FirstOrDefaultAsync();
        if (found == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Data = (object?)null });

        var flagIsDLQuery = 1;
        if (!string.IsNullOrWhiteSpace(dlcpCode))
        {
            var dl = dlcpCode.Trim().ToLowerInvariant();
            var hasMap = await db.MapQueryDealerMembers.AnyAsync(mp =>
                mp.MemberNo == found.MemberNo && EF.Functions.Like(mp.DLCPCode.ToLower(), dl, "\\"));
            flagIsDLQuery = hasMap ? 1 : 0;
        }

        var proj = await ProjectMembersAsync([found]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0], FlagIsDLQuery = flagIsDLQuery } });
    }

    // =========================================================================
    // 7. GetRegisterByMemberNo (WebAPI: Crd_MemberController.cs:571 — không lọc APPROVE)
    // =========================================================================
    [HttpGet("/api/crd-member/register-by-member-no"), HttpPost("/api/crd-member/register-by-member-no"), HttpGet("/Crd_Member/GetRegisterByMemberNo")]
    public async Task<IActionResult> GetRegisterByMemberNo([FromQuery] string? memberNo)
    {
        if (string.IsNullOrWhiteSpace(memberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNo, Message = "Thiếu MemberNo." });

        var key = memberNo.Trim().ToLowerInvariant();
        var found = await db.CrdMembers.AsNoTracking()
            .FirstOrDefaultAsync(x => EF.Functions.Like(x.MemberNo.ToLower(), key, "\\"));

        if (found == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hồ sơ đăng ký: {memberNo}" });

        var proj = await ProjectMembersAsync([found]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 8. GetCalcPointBuyCreta (WebAPI: Crd_MemberController.cs:659 → Card.cs:21347)
    //    Công thức nguồn: Nếu CardTypeUse=='P' && ModelCode=='SU2ID-CKD' && VIN chưa nhận PointBuyCreta -> 3,000,000; ngược lại 0.
    // =========================================================================
    [HttpGet("/api/crd-member/calc-point-buy-creta"), HttpPost("/api/crd-member/calc-point-buy-creta")]
    [HttpPost("/Crd_Member/GetCalcPointBuyCreta"), HttpPost("/CrdMember/WA_Crd_MemberRegis_CalcPointBuyCreta")]
    public async Task<IActionResult> GetCalcPointBuyCreta([FromBody] CalcCretaReq? body = null, [FromQuery] CalcCretaReq? query = null)
    {
        var req = body ?? query ?? new CalcCretaReq();
        double pointBuyCreta = 0;
        var reason = "Không đủ điều kiện (yêu cầu CardTypeUse='P', ModelCode='SU2ID-CKD', VIN hợp lệ và chưa hưởng KM)";

        if (!string.IsNullOrWhiteSpace(req.VIN)
            && string.Equals(req.CardTypeUse?.Trim(), LoyaltyConst.CardType.P, StringComparison.OrdinalIgnoreCase)
            && string.Equals(req.ModelCode?.Trim() ?? "SU2ID-CKD", "SU2ID-CKD", StringComparison.OrdinalIgnoreCase))
        {
            var vinLower = req.VIN.Trim().ToLowerInvariant();
            var alreadyClaimed = await db.CrdMembers.AnyAsync(x =>
                EF.Functions.Like(x.VIN.ToLower(), vinLower, "\\")
                && x.RegisStatus == LoyaltyConst.RegisStatus.Finish
                && (x.PointBuyCreta ?? 0) > 0);
            if (!alreadyClaimed)
            {
                pointBuyCreta = 3_000_000;
                reason = "Thỏa điều kiện CT Creta (CardTypeUse=P, ModelCode=SU2ID-CKD, chưa hưởng KM)";
            }
            else
            {
                reason = "VIN đã được nhận khuyến mại Creta ở hồ sơ hoàn tất trước đó.";
            }
        }

        return Ok(new
        {
            Success = true,
            Data = new
            {
                Crd_MemberRegisCalcPoint = new
                {
                    req.MemberNo, req.CardTypeUse, req.DLCodeRegis, req.CarNo, req.VIN, req.PhoneNo, req.IDCardNo,
                    PointBuyCreta = pointBuyCreta,
                    Reason = reason
                }
            }
        });
    }

    // =========================================================================
    // 9. WA_Crd_Member_GetByListVIN (Biz: Card.cs:11826)
    // =========================================================================
    [HttpPost("/api/crd-member/by-list-vin"), HttpPost("/CrdMember/WA_Crd_Member_GetByListVIN")]
    public async Task<IActionResult> GetByListVIN([FromBody] ListVinReq? req)
    {
        if (req?.Vins == null || req.Vins.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_GetByListVINX_Input_Crd_MemberTblNotFound, Message = "Danh sách VIN không được rỗng." });

        var cleaned = req.Vins.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim().ToLowerInvariant()).Distinct().ToList();
        if (cleaned.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_GetByListVINX_Input_InvalidstrVIN, Message = "VIN không hợp lệ." });

        var rows = await db.CrdMembers.AsNoTracking()
            .Where(x => cleaned.Contains(x.VIN.ToLower()))
            .OrderBy(x => x.MemberNo)
            .ToListAsync();

        var proj = await ProjectMembersAsync(rows);
        return Ok(new { Success = true, Count = proj.Count, Lst_Crd_Member = proj });
    }

    // =========================================================================
    // 10. WA_OSDMS_Crd_Member_GetByCardNo (Biz: Card.cs:20134)
    // =========================================================================
    [HttpPost("/api/crd-member/by-card-no"), HttpGet("/api/crd-member/by-card-no"), HttpPost("/CrdMember/WA_OSDMS_Crd_Member_GetByCardNo")]
    public async Task<IActionResult> GetByCardNo([FromQuery] string? cardNo, [FromBody] CardNoReq? body = null)
    {
        var code = cardNo ?? body?.CardNo;
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_FinishX_CardNoInvalid, Message = "Thiếu CardNo." });

        var key = code.Trim().ToLowerInvariant();
        var card = await db.CrdCards.AsNoTracking().FirstOrDefaultAsync(c => EF.Functions.Like(c.CardNo.ToLower(), key, "\\"));
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy thẻ: {code}" });

        var member = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo == card.MemberNo);
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên của thẻ: {code}" });

        var proj = await ProjectMembersAsync([member]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0], Crd_Card = card } });
    }

    // =========================================================================
    // CORE VALIDATION + SAVE HELPER (port 1:1 Crd_Member_SaveX_New20260805 — Card.cs:9188)
    // =========================================================================
    private async Task<(bool Ok, int Status, string? ErrorCode, string? Message, CrdMemberEntity? Entity, CrdCardEntity? Card)>
        SaveMemberCoreAsync(CrdMemberSaveReq req)
    {
        var now = NowUtc();
        var actor = Actor(req.Actor);
        var cardTypeUse = (req.CardTypeUse ?? LoyaltyConst.CardType.I).Trim().ToUpperInvariant();
        var cardTypeInit = (req.CardTypeInit ?? cardTypeUse).Trim().ToUpperInvariant();
        var flagExcep = (req.FlagExceptionally ?? (cardTypeUse != cardTypeInit ? "1" : "0")).Trim();
        var sourceRegis = string.IsNullOrWhiteSpace(req.SourceRegisType) ? LoyaltyConst.SourceRegisType.Offline : req.SourceRegisType.Trim().ToUpperInvariant();
        var purchaseType = string.IsNullOrWhiteSpace(req.PurchaseType) ? LoyaltyConst.PurchaseType.BuyNew : req.PurchaseType.Trim().ToUpperInvariant();
        var orgId = (req.OrgID ?? "3253935001").Trim();
        var networkId = (req.NetworkID ?? "3253935000").Trim();

        // Guard 1: OrgID
        if (string.IsNullOrWhiteSpace(orgId))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_InvalidOrgID, "OrgID không được rỗng.", null, null);

        // Guard 2: CardTypeUse & CardTypeInit hợp lệ (I/N/S/G/P)
        if (!LoyaltyConst.CardType.Valid.Contains(cardTypeUse) || !LoyaltyConst.CardType.Valid.Contains(cardTypeInit))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_InvalidCardType, "CardTypeUse/CardTypeInit phải thuộc I, N, S, G, P.", null, null);

        // Guard 3: PurchaseType hợp lệ nếu có
        if (!string.IsNullOrWhiteSpace(purchaseType) && !LoyaltyConst.PurchaseType.Valid.Contains(purchaseType))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_InvalidPurchaseType, "PurchaseType phải thuộc BUYNEW/BUYADD/BUYUSED/EXCHANGE.", null, null);

        // Guard 4: SourceRegisType (ON/OFF) — Card.cs:9499
        if (!LoyaltyConst.SourceRegisType.Valid.Contains(sourceRegis))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_InvalidSourceRegisType, "SourceRegisType phải là ON hoặc OFF.", null, null);

        // Guard 5: VIN bắt buộc đủ 17 ký tự — Card.cs:9538-9549
        if (string.IsNullOrWhiteSpace(req.VIN) || req.VIN.Trim().Length != 17)
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_InvalidVIN, "Số khung (VIN) phải đủ 17 ký tự.", null, null);

        // Guard 6: MemberName, PhoneNo, CarNo bắt buộc
        if (string.IsNullOrWhiteSpace(req.MemberName) || string.IsNullOrWhiteSpace(req.PhoneNo) || string.IsNullOrWhiteSpace(req.CarNo))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_InvalidValues, "Cần đủ MemberName, PhoneNo, CarNo.", null, null);

        // Guard 7: Các điểm không được âm — Card.cs:9661-9746
        if ((req.PointBuyCar ?? 0) < 0 || (req.PointIntro ?? 0) < 0 || (req.PointBuyCreta ?? 0) < 0 || (req.PointVoucherNewCar ?? 0) < 0)
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_InvalidValues, "PointBuyCar / PointIntro / PointBuyCreta / PointVoucherNewCar không được < 0.", null, null);

        // Guard 8: Nếu đặc cách (FlagExceptionally == "1" hoặc CardTypeUse != CardTypeInit) thì bắt buộc có Remark + MemberFilePath
        if ((flagExcep == "1" || cardTypeUse != cardTypeInit) && string.IsNullOrWhiteSpace(req.Remark))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_RemarkNotAllowNull, "Đăng ký đặc cách bắt buộc nhập Remark.", null, null);
        if ((flagExcep == "1" || cardTypeUse != cardTypeInit) && string.IsNullOrWhiteSpace(req.MemberFilePath))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_MemberFilePathNotAllowNull, "Đăng ký đặc cách bắt buộc đính kèm hồ sơ (MemberFilePath).", null, null);

        var memberNo = string.IsNullOrWhiteSpace(req.MemberNo) ? await GenMemberNoAsync() : req.MemberNo.Trim();
        var carNoLower = req.CarNo.Trim().ToLowerInvariant();
        var vinLower = req.VIN.Trim().ToLowerInvariant();

        // Guard 9: Kiểm tra trùng CarNo/VIN ở hồ sơ đang chờ (PENDING/APPROVE1/APPROVE2) hoặc đang hoạt động (FINISH + APPROVE) — Card.cs:9558-9655
        var pendingStatuses = new[] { LoyaltyConst.RegisStatus.Pending, LoyaltyConst.RegisStatus.Approve1, LoyaltyConst.RegisStatus.Approve2 };

        if (await db.CrdMembers.AnyAsync(x => x.MemberNo != memberNo && EF.Functions.Like(x.CarNo.ToLower(), carNoLower, "\\") && x.RegisStatus != null && pendingStatuses.Contains(x.RegisStatus)))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_CarNoExistedOtherMember, $"Biển số {req.CarNo} đã tồn tại ở hồ sơ đăng ký khác đang xử lý.", null, null);

        if (await db.CrdMembers.AnyAsync(x => x.MemberNo != memberNo && EF.Functions.Like(x.CarNo.ToLower(), carNoLower, "\\") && x.RegisStatus == LoyaltyConst.RegisStatus.Finish && x.MemberStatus == LoyaltyConst.MemberStatus.Approve))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_CarNoExistedActiveMember, $"Biển số {req.CarNo} đã thuộc hội viên đang hoạt động.", null, null);

        if (await db.CrdMembers.AnyAsync(x => x.MemberNo != memberNo && EF.Functions.Like(x.VIN.ToLower(), vinLower, "\\") && x.RegisStatus != null && pendingStatuses.Contains(x.RegisStatus)))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_VINExistedOtherMember, $"Số VIN {req.VIN} đã tồn tại ở hồ sơ đăng ký khác đang xử lý.", null, null);

        if (await db.CrdMembers.AnyAsync(x => x.MemberNo != memberNo && EF.Functions.Like(x.VIN.ToLower(), vinLower, "\\") && x.RegisStatus == LoyaltyConst.RegisStatus.Finish && x.MemberStatus == LoyaltyConst.MemberStatus.Approve))
            return (false, 400, LoyaltyErrors.Crd_Member_SaveX_VINExistedActiveMember, $"Số VIN {req.VIN} đã thuộc hội viên đang hoạt động.", null, null);

        // Guard 10: Giới thiệu mua xe (PointIntro > 0) — Card.cs:9698-9728
        if ((req.PointIntro ?? 0) > 0)
        {
            if (string.IsNullOrWhiteSpace(req.MemberNoIntro))
                return (false, 400, LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNoIntro, "Cần MemberNoIntro hợp lệ khi PointIntro > 0.", null, null);

            var introKey = req.MemberNoIntro.Trim().ToLowerInvariant();
            var introMember = await db.CrdMembers.FirstOrDefaultAsync(x =>
                EF.Functions.Like(x.MemberNo.ToLower(), introKey, "\\")
                && x.RegisStatus == LoyaltyConst.RegisStatus.Finish
                && x.MemberStatus == LoyaltyConst.MemberStatus.Approve);
            if (introMember == null)
                return (false, 400, LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNoIntro, $"Hội viên giới thiệu {req.MemberNoIntro} không tồn tại hoặc chưa kích hoạt.", null, null);

            if (!string.IsNullOrWhiteSpace(req.IDCardNo)
                && string.Equals(introMember.IDCardNo.Trim(), req.IDCardNo.Trim(), StringComparison.OrdinalIgnoreCase))
                return (false, 400, LoyaltyErrors.Crd_Member_SaveX_IDCardNoIntroAndIDCardNoIsDuplicate, "CMT/CCCD của hội viên mới trùng với hội viên giới thiệu.", null, null);
        }

        // Guard 11: Nếu MemberNo đã tồn tại: chỉ cho UPSERT khi đang PENDING (giữ CreateDTimeUTC/CreateBy)
        var existing = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo == memberNo);
        if (existing != null)
        {
            if (!string.Equals(existing.RegisStatus, LoyaltyConst.RegisStatus.Pending, StringComparison.OrdinalIgnoreCase))
                return (false, 400, LoyaltyErrors.Crd_Member_SaveX_InvalidRegisStatus, $"Hồ sơ {memberNo} có RegisStatus={existing.RegisStatus}, chỉ cho lưu khi PENDING.", null, null);

            existing.NetworkID = networkId;
            existing.OrgID = orgId;
            existing.DLCodeRegis = (req.DLCodeRegis ?? existing.DLCodeRegis).Trim();
            existing.DLCodeExceptionally = string.IsNullOrWhiteSpace(req.DLCodeExceptionally) ? (flagExcep == "1" ? existing.DLCodeRegis : null) : req.DLCodeExceptionally.Trim();
            existing.MemberName = req.MemberName.Trim();
            if (!string.IsNullOrWhiteSpace(req.MemberGender)) existing.MemberGender = req.MemberGender.Trim();
            if (req.IDCardNo != null) existing.IDCardNo = req.IDCardNo.Trim();
            existing.PhoneNo = req.PhoneNo.Trim();
            if (!string.IsNullOrWhiteSpace(req.DateOfBirth)) existing.DateOfBirth = req.DateOfBirth.Trim();
            if (req.MemAddress != null) existing.MemAddress = req.MemAddress.Trim();
            existing.CarNo = req.CarNo.Trim();
            existing.VIN = req.VIN.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(req.ModelCode)) existing.ModelCode = req.ModelCode.Trim();
            if (req.ModelName != null) existing.ModelName = req.ModelName.Trim();
            if (!string.IsNullOrWhiteSpace(req.TradeMarkCode)) existing.TradeMarkCode = req.TradeMarkCode.Trim();
            existing.CardTypeUse = cardTypeUse;
            existing.CardTypeInit = cardTypeInit;
            existing.FlagExceptionally = flagExcep;
            existing.FlagExceptionCard = flagExcep;
            existing.MemberNoIntro = req.MemberNoIntro?.Trim();
            existing.CarNoIntro = req.CarNoIntro?.Trim();
            existing.PointIntro = req.PointIntro ?? 0;
            existing.PointBuyCar = req.PointBuyCar ?? 0;
            existing.PointBuyCreta = req.PointBuyCreta ?? 0;
            existing.PointVoucherNewCar = req.PointVoucherNewCar ?? 0;
            existing.PointActualVCNewCar = req.PointActualVCNewCar ?? 0;
            existing.MemberFilePath = req.MemberFilePath?.Trim() ?? existing.MemberFilePath;
            existing.MemberFileName = req.MemberFileName?.Trim() ?? existing.MemberFileName;
            existing.SourceRegisType = sourceRegis;
            existing.PurchaseType = purchaseType;
            existing.WarrantyExpiryDate = req.WarrantyExpiryDate?.Trim() ?? existing.WarrantyExpiryDate;
            existing.InvoiceDate = req.InvoiceDate?.Trim() ?? existing.InvoiceDate;
            existing.Remark = req.Remark?.Trim();
            existing.LUDTimeUTC = now;
            existing.LUBy = actor;
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;

            var existingCard = await db.CrdCards.Where(c => c.MemberNo == existing.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Pending)
                .OrderByDescending(c => c.CreateDTimeUTC).FirstOrDefaultAsync();
            if (existingCard != null)
            {
                existingCard.CardTypeUse = existing.CardTypeUse;
                existingCard.CardTypeInit = existing.CardTypeInit;
                existingCard.FlagExceptionally = existing.FlagExceptionally;
                existingCard.DLCodeExceptionally = existing.DLCodeExceptionally;
                existingCard.PointPurchaseAddCar = existing.PointBuyCar ?? 0;
                existingCard.Remark = existing.Remark;
                existingCard.LUDTimeUTC = now;
                existingCard.LUBy = actor;
                existingCard.LogLUDTimeUTC = now;
                existingCard.LogLUBy = actor;
            }
            await db.SaveChangesAsync();
            return (true, 200, null, null, existing, existingCard);
        }

        var entity = new CrdMemberEntity
        {
            MemberNo = memberNo,
            NetworkID = networkId,
            OrgID = orgId,
            DLCodeRegis = (req.DLCodeRegis ?? "DL001").Trim(),
            DLCodeExceptionally = string.IsNullOrWhiteSpace(req.DLCodeExceptionally) ? (flagExcep == "1" ? (req.DLCodeRegis ?? "DL001").Trim() : null) : req.DLCodeExceptionally.Trim(),
            RegistrationDate = string.IsNullOrWhiteSpace(req.RegistrationDate) ? TodayStr() : req.RegistrationDate.Trim(),
            CustomerCode = string.IsNullOrWhiteSpace(req.CustomerCode) ? $"CUS-{memberNo}" : req.CustomerCode.Trim(),
            ProvinceCode = (req.ProvinceCode ?? "01").Trim(),
            DistrictCode = (req.DistrictCode ?? "001").Trim(),
            UserCode_Member = req.UserCode_Member?.Trim(),
            MemberName = req.MemberName.Trim(),
            MemberGender = req.MemberGender?.Trim() ?? "M",
            IDCardNo = (req.IDCardNo ?? "").Trim(),
            PhoneNo = req.PhoneNo.Trim(),
            DateOfBirth = string.IsNullOrWhiteSpace(req.DateOfBirth) ? "1990-01-01" : req.DateOfBirth.Trim(),
            MemAddress = (req.MemAddress ?? "").Trim(),
            CarNo = req.CarNo.Trim(),
            VIN = req.VIN.Trim().ToUpperInvariant(),
            ModelCode = (req.ModelCode ?? "VINACORE").Trim(),
            ModelName = req.ModelName?.Trim(),
            TradeMarkCode = (req.TradeMarkCode ?? "VINACORE").Trim(),
            PointTotal = 0, PointBlock = 0, PointAvail = 0,
            AmountTotal = 0, AmountBlock = 0, AmountAvail = 0,
            QtyVisitTotal = 0, QtyVisitBlock = 0, QtyVisitAvail = 0,
            PointBegin = 0, PointEnd = 0, AmountBegin = 0, AmountEnd = 0, QtyVisitBegin = 0, QtyVisitEnd = 0,
            PointCardRank = 0, AmountCardRank = 0,
            CardTypeUse = cardTypeUse,
            CardTypeInit = cardTypeInit,
            FlagExceptionally = flagExcep,
            MemberNoIntro = req.MemberNoIntro?.Trim(),
            CarNoIntro = req.CarNoIntro?.Trim(),
            PointIntro = req.PointIntro ?? 0,
            PointBuyCar = req.PointBuyCar ?? 0,
            PointBuyCreta = req.PointBuyCreta ?? 0,
            PointVoucherNewCar = req.PointVoucherNewCar ?? 0,
            PointVoucher = 0,
            PointActualVoucher = 0,
            PointActualVCNewCar = req.PointActualVCNewCar ?? 0,
            DealNo = req.DealNo?.Trim(),
            TVBHName = req.TVBHName?.Trim(),
            MemberFilePath = req.MemberFilePath?.Trim(),
            MemberFileName = req.MemberFileName?.Trim(),
            SourceRegisType = sourceRegis,
            ReqMemberRegisterCodeSys = req.ReqMemberRegisterCodeSys?.Trim(),
            ReqMemberRegisterCodeOS = req.ReqMemberRegisterCodeOS?.Trim(),
            PurchaseType = purchaseType,
            WarrantyExpiryDate = req.WarrantyExpiryDate?.Trim(),
            InvoiceDate = req.InvoiceDate?.Trim(),
            MemberStatus = LoyaltyConst.MemberStatus.Pending,
            RegisStatus = LoyaltyConst.RegisStatus.Pending,
            CardSourceCode = LoyaltyConst.CardSourceCode.New,
            CardStatus = LoyaltyConst.CardStatus.Pending,
            FlagExceptionCard = flagExcep,
            Remark = req.Remark?.Trim(),
            CreateDTimeUTC = now, CreateBy = actor,
            LUDTimeUTC = now, LUBy = actor,
            LogLUDTimeUTC = now, LogLUBy = actor
        };

        // Side-effect nguồn (Card.cs:598 Crd_Card_AddX): luôn sinh thẻ PENDING đi kèm khi đăng ký
        var cardNo = await GenCardNoAsync(memberNo);
        var card = new CrdCardEntity
        {
            CardNo = cardNo,
            NetworkID = entity.NetworkID,
            MemberNo = entity.MemberNo,
            CardSourceCode = LoyaltyConst.CardSourceCode.New,
            DLCodeExceptionally = entity.DLCodeExceptionally,
            PointBonus = 0,
            PointPurchaseAddCar = entity.PointBuyCar ?? 0,
            PointTotal = 0, PointBlock = 0, PointAvail = 0,
            AmountTotal = 0, AmountBlock = 0, AmountAvail = 0,
            QtyVisitTotal = 0, QtyVisitBlock = 0, QtyVisitAvail = 0,
            PointCardRank = 0, TotalAmountPeriod = 0,
            CardTypeUse = entity.CardTypeUse,
            CardTypeInit = entity.CardTypeInit,
            FlagExceptionally = entity.FlagExceptionally,
            CardStatus = LoyaltyConst.CardStatus.Pending,
            RankActionType = "NEW",
            Remark = entity.Remark,
            CreateDTimeUTC = now, CreateBy = actor,
            LUDTimeUTC = now, LUBy = actor,
            LogLUDTimeUTC = now, LogLUBy = actor
        };

        db.CrdMembers.Add(entity);
        db.CrdCards.Add(card);
        await db.SaveChangesAsync();
        return (true, 200, null, null, entity, card);
    }

    // =========================================================================
    // CORE FINISH HELPER (port 1:1 Crd_Member_FinishX_New20250918 — Card.cs:17796)
    // =========================================================================
    private async Task<(bool Ok, int Status, string? ErrorCode, string? Message, CrdMemberEntity? Entity)>
        FinishMemberCoreAsync(string memberNo, string actor, string? remark)
    {
        var entity = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo == memberNo);
        if (entity == null)
            return (false, 404, LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, $"Không tìm thấy hội viên {memberNo}.", null);

        // Guard MemberStatus == PENDING
        if (!string.Equals(entity.MemberStatus, LoyaltyConst.MemberStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return (false, 400, LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, $"MemberStatus={entity.MemberStatus}, yêu cầu PENDING.", null);

        // Guard RegisStatus theo CardTypeUse == CardTypeInit (Card.cs:17867-17895)
        var isNormal = string.Equals(entity.CardTypeUse, entity.CardTypeInit, StringComparison.OrdinalIgnoreCase);
        var expectedRegis = isNormal ? LoyaltyConst.RegisStatus.Pending : LoyaltyConst.RegisStatus.Approve2;
        if (!string.Equals(entity.RegisStatus, expectedRegis, StringComparison.OrdinalIgnoreCase))
            return (false, 400, LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched,
                $"Hồ sơ {(isNormal ? "thường" : "đặc cách")} yêu cầu RegisStatus={expectedRegis} trước khi Finish (hiện tại: {entity.RegisStatus}).", null);

        // Tìm thẻ PENDING để kích hoạt (Card.cs:18098-18145)
        var pendingCard = await db.CrdCards
            .Where(c => c.MemberNo == entity.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Pending)
            .OrderByDescending(c => c.CreateDTimeUTC)
            .FirstOrDefaultAsync();
        if (pendingCard == null)
            return (false, 400, LoyaltyErrors.Crd_Member_FinishX_CardNoInvalid, $"Không tìm thấy thẻ PENDING để kích hoạt cho {memberNo}.", null);

        var now = NowUtc();
        var effStart = TodayStr();
        var effEnd = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow); // Công thức chuẩn Utils.cs:199

        // 1. Cập nhật Crd_Member → FINISH / APPROVE
        entity.RegisStatus = LoyaltyConst.RegisStatus.Finish;
        entity.MemberStatus = LoyaltyConst.MemberStatus.Approve;
        entity.CardStatus = LoyaltyConst.CardStatus.Approve;
        entity.MemberActiveDate = effStart;
        entity.EffDateStart = effStart;
        entity.EffDateEnd = effEnd;
        entity.RegisFinishDTimeUTC = now;
        entity.RegisFinishBy = actor;
        entity.ApproveDTimeUTC = now;
        entity.ApproveBy = actor;
        entity.LUDTimeUTC = now;
        entity.LUBy = actor;
        entity.LogLUDTimeUTC = now;
        entity.LogLUBy = actor;
        if (!string.IsNullOrWhiteSpace(remark)) entity.Remark = remark.Trim();

        // 2. Kích hoạt Crd_Card → APPROVE
        pendingCard.CardStatus = LoyaltyConst.CardStatus.Approve;
        pendingCard.CardActiveDate = effStart;
        pendingCard.EffDateStart = effStart;
        pendingCard.EffDateEnd = effEnd;
        pendingCard.ApproveDTimeUTC = now;
        pendingCard.ApproveBy = actor;
        pendingCard.LUDTimeUTC = now;
        pendingCard.LUBy = actor;
        pendingCard.LogLUDTimeUTC = now;
        pendingCard.LogLUBy = actor;

        // 3. Side-effect Map_QueryDealer_Member (Card.cs:18047)
        if (!await db.MapQueryDealerMembers.AnyAsync(mp => mp.DLCPCode == entity.DLCodeRegis && mp.MemberNo == entity.MemberNo))
        {
            db.MapQueryDealerMembers.Add(new MapQueryDealerMemberEntity
            {
                DLCPCode = entity.DLCodeRegis,
                MemberNo = entity.MemberNo,
                NetworkID = entity.NetworkID,
                QueryDate = effStart,
                FlagActive = "1",
                Remark = "Tự động phân quyền đại lý khi Finish",
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }

        // 4. Side-effect giao dịch điểm khi Finish (Card.cs:18189-18280 + Transaction.AddPoint.cs:738-785, 2865-3016)
        entity.CalcDTimeUTC = now;
        double addedPoints = 0;
        void AddTx(string dealPointType, double pts, string refPrefix, string funcRemark, string targetMemberNo, string targetCardNo, string targetCardSource, string targetUse, string targetInit, string flagPoint = "1")
        {
            if (pts <= 0) return;
            db.CrdCardTransactions.Add(new CrdCardTransactionEntity
            {
                RefNo = $"{refPrefix}-{entity.MemberNo}",
                ProjectCode = "LOYALTY",
                NetworkID = entity.NetworkID,
                OrgID = entity.OrgID,
                DLCode = entity.DLCodeRegis,
                MemberNo = targetMemberNo,
                CardNo = targetCardNo,
                CardSourceCode = targetCardSource,
                CardTypeUse = targetUse,
                CardTypeInit = targetInit,
                DealPointType = dealPointType,
                EffDateStart = effStart,
                EffDateEnd = effEnd,
                PointChTotal = pts,
                PointRef = pts,
                AmountChTotal = 0,
                QtyVisitChTotal = 0,
                FlagViewUI = "1",
                FlagPoint = flagPoint,
                FlagAmount = "0",
                FunctionName = "Crd_Member_FinishX_New20250918",
                FunctionActionType = "FINISH",
                FunctionRemark = funcRemark,
                CreateDTimeUTC = now, CreateBy = actor,
                LUDTimeUTC = now, LUBy = actor,
                LogLUDTimeUTC = now, LogLUBy = actor
            });
        }

        // 4a. PointBuyCar & PointBuyCreta cộng cho chính hội viên mới
        if ((entity.PointBuyCar ?? 0) > 0)
        {
            addedPoints += entity.PointBuyCar!.Value;
            AddTx(LoyaltyConst.DealPointType.Sales, entity.PointBuyCar.Value, "BUYCAR", "Crd_Member_PerformBuyNewCarX: Tặng điểm mua xe mới",
                entity.MemberNo, pendingCard.CardNo, pendingCard.CardSourceCode, entity.CardTypeUse, entity.CardTypeInit);
        }
        if (!isNormal && (entity.PointBuyCreta ?? 0) > 0)
        {
            addedPoints += entity.PointBuyCreta!.Value;
            AddTx(LoyaltyConst.DealPointType.KMBH, entity.PointBuyCreta.Value, "CRETA", "Crd_Member_PerformBuyCretaX: Tặng điểm KM bán hàng",
                entity.MemberNo, pendingCard.CardNo, pendingCard.CardSourceCode, entity.CardTypeUse, entity.CardTypeInit);
        }

        // 4b. PointIntro cộng cho NGƯỜI GIỚI THIỆU (MemberNoIntro) & thẻ APPROVE của họ (Transaction.AddPoint.cs:738-785)
        if ((entity.PointIntro ?? 0) > 0 && !string.IsNullOrWhiteSpace(entity.MemberNoIntro))
        {
            var introKey = entity.MemberNoIntro.Trim().ToLowerInvariant();
            var introMember = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo.ToLower() == introKey);
            if (introMember != null)
            {
                var introCard = await db.CrdCards
                    .Where(c => c.MemberNo == introMember.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve)
                    .OrderByDescending(c => c.CreateDTimeUTC)
                    .FirstOrDefaultAsync();
                var ptsIntro = entity.PointIntro!.Value;
                introMember.PointTotal = (introMember.PointTotal ?? 0) + ptsIntro;
                introMember.PointAvail = (introMember.PointAvail ?? 0) + ptsIntro;
                introMember.PointEnd = (introMember.PointEnd ?? 0) + ptsIntro;
                introMember.LUDTimeUTC = now; introMember.LUBy = actor;
                introMember.LogLUDTimeUTC = now; introMember.LogLUBy = actor;
                if (introCard != null)
                {
                    introCard.PointTotal = (introCard.PointTotal ?? 0) + ptsIntro;
                    introCard.PointAvail = (introCard.PointAvail ?? 0) + ptsIntro;
                    introCard.LUDTimeUTC = now; introCard.LUBy = actor;
                    introCard.LogLUDTimeUTC = now; introCard.LogLUBy = actor;
                }
                AddTx(LoyaltyConst.DealPointType.Introduction, ptsIntro, "INTRO",
                    $"Crd_Member_PerformIntroX: Tặng điểm giới thiệu HV {entity.MemberNo}",
                    introMember.MemberNo, introCard?.CardNo ?? "", introCard?.CardSourceCode ?? LoyaltyConst.CardSourceCode.New,
                    introCard?.CardTypeUse ?? introMember.CardTypeUse, introCard?.CardTypeInit ?? introMember.CardTypeInit);
            }
        }

        // 4c. PointVoucherNewCar tách riêng vào sổ voucher (PointVoucher / PointActualVoucher), KHÔNG cộng vào PointTotal/PointAvail/PointEnd (Transaction.AddPoint.cs:2865-3016)
        if ((entity.PointVoucherNewCar ?? 0) > 0)
        {
            var vcPts = entity.PointVoucherNewCar!.Value;
            entity.PointVoucher = (entity.PointVoucher ?? 0) + vcPts;
            entity.PointActualVoucher = (entity.PointActualVoucher ?? 0) + (entity.PointActualVCNewCar ?? vcPts);
            AddTx(LoyaltyConst.DealPointType.VoucherXM, vcPts, "VOUCHERXM", "Crd_Member_PerformVoucherNewCarX: Tặng điểm Voucher xe mới (sổ riêng)",
                entity.MemberNo, pendingCard.CardNo, pendingCard.CardSourceCode, entity.CardTypeUse, entity.CardTypeInit, flagPoint: "0");
        }

        if (addedPoints > 0)
        {
            entity.PointTotal = (entity.PointTotal ?? 0) + addedPoints;
            entity.PointAvail = (entity.PointAvail ?? 0) + addedPoints;
            entity.PointEnd = (entity.PointEnd ?? 0) + addedPoints;
            pendingCard.PointTotal = (pendingCard.PointTotal ?? 0) + addedPoints;
            pendingCard.PointAvail = (pendingCard.PointAvail ?? 0) + addedPoints;
        }

        await db.SaveChangesAsync();
        return (true, 200, null, null, entity);
    }

    // =========================================================================
    // 11. Save (WebAPI: Crd_Member/Save → Biz: WA_Crd_Member_Save)
    // =========================================================================
    [HttpPost("/api/crd-member/save"), HttpPost("/Crd_Member/Save"), HttpPost("/CrdMember/WA_Crd_Member_Save")]
    public async Task<IActionResult> Save([FromBody] CrdMemberSaveReq? req)
    {
        if (req == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidValues, Message = "Body JSON rỗng." });

        var res = await SaveMemberCoreAsync(req);
        if (!res.Ok)
            return StatusCode(res.Status, new { Success = false, ErrorCode = res.ErrorCode, Message = res.Message });

        var proj = await ProjectMembersAsync([res.Entity!]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0], Crd_Card = res.Card } });
    }

    // =========================================================================
    // 12. SaveAndApprove (WebAPI: Crd_Member/SaveAndApprove → Biz: Crd_Member_SaveAndApprove_New20260805)
    // =========================================================================
    [HttpPost("/api/crd-member/save-and-approve"), HttpPost("/Crd_Member/SaveAndApprove"), HttpPost("/CrdMember/WA_Crd_Member_SaveAndApprove")]
    public async Task<IActionResult> SaveAndApprove([FromBody] CrdMemberSaveReq? req)
    {
        if (req == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidValues, Message = "Body JSON rỗng." });

        // Nếu mua lại xe (BUYUSED) theo VIN (Card.cs:19676-19724) hoặc EXCHANGE theo OldMemberNo → InActive hội viên cũ
        if (string.Equals(req.PurchaseType?.Trim(), LoyaltyConst.PurchaseType.BuyUsed, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(req.VIN))
        {
            var vinLower = req.VIN.Trim().ToLowerInvariant();
            var oldByVin = await db.CrdMembers.Where(x => x.VIN.ToLower() == vinLower
                && x.RegisStatus == LoyaltyConst.RegisStatus.Finish && x.MemberStatus == LoyaltyConst.MemberStatus.Approve).ToListAsync();
            foreach (var oldM in oldByVin)
            {
                var now = NowUtc();
                var actorName = Actor(req.Actor);
                oldM.MemberStatus = LoyaltyConst.MemberStatus.Cancel;
                oldM.InactiveDTimeUTC = now;
                oldM.InactiveBy = actorName;
                oldM.DLCodeRequest = req.DLCodeRegis?.Trim();
                oldM.LUDTimeUTC = now; oldM.LUBy = actorName;
                oldM.LogLUDTimeUTC = now; oldM.LogLUBy = actorName;
                var activeCards = await db.CrdCards.Where(c => c.MemberNo == oldM.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve).ToListAsync();
                foreach (var c in activeCards)
                {
                    c.CardStatus = LoyaltyConst.CardStatus.Cancel;
                    c.CancelDTimeUTC = now; c.CancelBy = actorName;
                    c.LUDTimeUTC = now; c.LUBy = actorName;
                }
            }
            if (oldByVin.Count > 0) await db.SaveChangesAsync();
        }
        else if (string.Equals(req.PurchaseType?.Trim(), LoyaltyConst.PurchaseType.Exchange, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(req.OldMemberNo))
        {
            var oldM = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo == req.OldMemberNo.Trim()
                && x.RegisStatus == LoyaltyConst.RegisStatus.Finish && x.MemberStatus == LoyaltyConst.MemberStatus.Approve);
            if (oldM != null)
            {
                var now = NowUtc();
                oldM.MemberStatus = LoyaltyConst.MemberStatus.Cancel;
                oldM.InactiveDTimeUTC = now;
                oldM.InactiveBy = Actor(req.Actor);
                oldM.DLCodeRequest = req.DLCodeRegis?.Trim();
                oldM.LUDTimeUTC = now;
                oldM.LUBy = Actor(req.Actor);
                var activeCards = await db.CrdCards.Where(c => c.MemberNo == oldM.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve).ToListAsync();
                foreach (var c in activeCards) { c.CardStatus = LoyaltyConst.CardStatus.Cancel; c.CancelDTimeUTC = now; c.CancelBy = Actor(req.Actor); }
                await db.SaveChangesAsync();
            }
        }

        var saved = await SaveMemberCoreAsync(req);
        if (!saved.Ok)
            return StatusCode(saved.Status, new { Success = false, ErrorCode = saved.ErrorCode, Message = saved.Message });

        var entity = saved.Entity!;
        var actor = Actor(req.Actor);
        var isNormal = string.Equals(entity.CardTypeUse, entity.CardTypeInit, StringComparison.OrdinalIgnoreCase);

        if (isNormal)
        {
            var fin = await FinishMemberCoreAsync(entity.MemberNo, actor, req.Remark);
            if (!fin.Ok)
                return StatusCode(fin.Status, new { Success = false, ErrorCode = fin.ErrorCode, Message = fin.Message });
            entity = fin.Entity!;
        }
        else
        {
            // Đặc cách: tự động duyệt cấp 1 đại lý → APPROVE1 (Card.cs:19849)
            var now = NowUtc();
            entity.RegisStatus = LoyaltyConst.RegisStatus.Approve1;
            entity.RegisAppr1DTimeUTC = now;
            entity.RegisAppr1By = actor;
            entity.LUDTimeUTC = now;
            entity.LUBy = actor;
            entity.LogLUDTimeUTC = now;
            entity.LogLUBy = actor;
            await db.SaveChangesAsync();
        }

        var proj = await ProjectMembersAsync([entity]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 13. Update (WebAPI: Crd_Member/Update → Biz: Crd_Member_UpdateX_New20221227 — guard PENDING/PENDING)
    // =========================================================================
    [HttpPost("/api/crd-member/update"), HttpPut("/api/crd-member/update"), HttpPost("/Crd_Member/Update"), HttpPost("/CrdMember/WA_Crd_Member_Update")]
    public async Task<IActionResult> Update([FromBody] CrdMemberUpdateReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNo, Message = "Thiếu MemberNo." });

        var entity = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo == req.MemberNo.Trim());
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {req.MemberNo}." });

        // Guard Card.cs:13003: RegisStatus=PENDING & MemberStatus=PENDING
        if (!string.Equals(entity.RegisStatus, LoyaltyConst.RegisStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"Chỉ được sửa hồ sơ khi RegisStatus=PENDING (hiện: {entity.RegisStatus})." });
        if (!string.Equals(entity.MemberStatus, LoyaltyConst.MemberStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"Chỉ được sửa hồ sơ khi MemberStatus=PENDING (hiện: {entity.MemberStatus})." });

        // 12 cột chuẩn trong Crd_MemberController.cs:967-978 (chặn chuỗi rỗng ghi đè NOT NULL)
        if (!string.IsNullOrWhiteSpace(req.MemberName)) entity.MemberName = req.MemberName.Trim();
        if (!string.IsNullOrWhiteSpace(req.MemberGender)) entity.MemberGender = req.MemberGender.Trim();
        if (!string.IsNullOrWhiteSpace(req.IDCardNo)) entity.IDCardNo = req.IDCardNo.Trim();
        if (!string.IsNullOrWhiteSpace(req.PhoneNo)) entity.PhoneNo = req.PhoneNo.Trim();
        if (!string.IsNullOrWhiteSpace(req.DateOfBirth)) entity.DateOfBirth = req.DateOfBirth.Trim();
        if (!string.IsNullOrWhiteSpace(req.MemAddress)) entity.MemAddress = req.MemAddress.Trim();
        if (!string.IsNullOrWhiteSpace(req.ProvinceCode)) entity.ProvinceCode = req.ProvinceCode.Trim();
        if (!string.IsNullOrWhiteSpace(req.DistrictCode)) entity.DistrictCode = req.DistrictCode.Trim();
        if (req.MemberNoIntro != null) entity.MemberNoIntro = string.IsNullOrWhiteSpace(req.MemberNoIntro) ? null : req.MemberNoIntro.Trim();
        if (req.CarNoIntro != null) entity.CarNoIntro = string.IsNullOrWhiteSpace(req.CarNoIntro) ? null : req.CarNoIntro.Trim();
        if (req.PointIntro.HasValue)
        {
            if (req.PointIntro.Value < 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidValues, Message = "PointIntro không được < 0." });
            entity.PointIntro = req.PointIntro.Value;
        }
        if (req.Remark != null) entity.Remark = req.Remark.Trim();

        var now = NowUtc();
        var actor = Actor(req.Actor);
        entity.LUDTimeUTC = now; entity.LUBy = actor;
        entity.LogLUDTimeUTC = now; entity.LogLUBy = actor;
        await db.SaveChangesAsync();

        var proj = await ProjectMembersAsync([entity]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 14. UpdateInfor (WebAPI: Crd_Member/UpdateInfor → Biz: Crd_Member_UpdateX_Infor — guard FINISH/APPROVE, chỉ sửa cột khác rỗng)
    // =========================================================================
    [HttpPost("/api/crd-member/update-infor"), HttpPut("/api/crd-member/update-infor"), HttpPost("/Crd_Member/UpdateInfor"), HttpPost("/CrdMember/WA_Crd_Member_UpdateInfor")]
    public async Task<IActionResult> UpdateInfor([FromBody] CrdMemberUpdateReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNo, Message = "Thiếu MemberNo." });

        var entity = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo == req.MemberNo.Trim());
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {req.MemberNo}." });

        // Guard Card.cs:13436: RegisStatus=FINISH & MemberStatus=APPROVE
        if (!string.Equals(entity.RegisStatus, LoyaltyConst.RegisStatus.Finish, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"UpdateInfor yêu cầu RegisStatus=FINISH (hiện: {entity.RegisStatus})." });
        if (!string.Equals(entity.MemberStatus, LoyaltyConst.MemberStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"UpdateInfor yêu cầu MemberStatus=APPROVE (hiện: {entity.MemberStatus})." });

        // Chỉ cập nhật cột khác rỗng (Crd_MemberController.cs:1047-1063) — tránh set NULL đè cột NOT NULL
        if (!string.IsNullOrWhiteSpace(req.MemberName)) entity.MemberName = req.MemberName.Trim();
        if (!string.IsNullOrWhiteSpace(req.MemberGender)) entity.MemberGender = req.MemberGender.Trim();
        if (!string.IsNullOrWhiteSpace(req.IDCardNo)) entity.IDCardNo = req.IDCardNo.Trim();
        if (!string.IsNullOrWhiteSpace(req.PhoneNo)) entity.PhoneNo = req.PhoneNo.Trim();
        if (!string.IsNullOrWhiteSpace(req.DateOfBirth)) entity.DateOfBirth = req.DateOfBirth.Trim();
        if (!string.IsNullOrWhiteSpace(req.MemAddress)) entity.MemAddress = req.MemAddress.Trim();
        if (!string.IsNullOrWhiteSpace(req.ProvinceCode)) entity.ProvinceCode = req.ProvinceCode.Trim();
        if (!string.IsNullOrWhiteSpace(req.DistrictCode)) entity.DistrictCode = req.DistrictCode.Trim();
        if (!string.IsNullOrWhiteSpace(req.ModelCode)) entity.ModelCode = req.ModelCode.Trim();
        if (!string.IsNullOrWhiteSpace(req.ModelName)) entity.ModelName = req.ModelName.Trim();
        if (!string.IsNullOrWhiteSpace(req.CarNo)) entity.CarNo = req.CarNo.Trim();
        if (!string.IsNullOrWhiteSpace(req.VIN)) entity.VIN = req.VIN.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(req.TradeMarkCode)) entity.TradeMarkCode = req.TradeMarkCode.Trim();
        if (!string.IsNullOrWhiteSpace(req.Remark)) entity.Remark = req.Remark.Trim();

        var now = NowUtc();
        var actor = Actor(req.Actor);
        entity.LUDTimeUTC = now; entity.LUBy = actor;
        entity.LogLUDTimeUTC = now; entity.LogLUBy = actor;
        await db.SaveChangesAsync();

        var proj = await ProjectMembersAsync([entity]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 15. Delete (WebAPI: Crd_Member/Delete → Biz: Crd_Member_DeleteX — guard RegisStatus in PENDING/CANCEL & MemberStatus=PENDING)
    // =========================================================================
    [HttpPost("/api/crd-member/delete"), HttpDelete("/api/crd-member/{memberNo}"), HttpPost("/Crd_Member/Delete"), HttpPost("/CrdMember/WA_Crd_Member_Delete")]
    public async Task<IActionResult> Delete([FromBody] CrdMemberActionReq? body = null, [FromRoute] string? memberNo = null)
    {
        var code = memberNo ?? body?.MemberNo;
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_Delete_InvalidMemberNo, Message = "Thiếu MemberNo." });

        var entity = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo == code.Trim());
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {code}." });

        // Guard Card.cs:14096-14097
        var allowedRegis = new[] { LoyaltyConst.RegisStatus.Pending, LoyaltyConst.RegisStatus.Cancel };
        if (entity.RegisStatus == null || !allowedRegis.Contains(entity.RegisStatus, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"Chỉ được xóa khi RegisStatus là PENDING hoặc CANCEL (hiện: {entity.RegisStatus})." });
        if (!string.Equals(entity.MemberStatus, LoyaltyConst.MemberStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"Chỉ được xóa khi MemberStatus là PENDING (hiện: {entity.MemberStatus})." });

        var cards = await db.CrdCards.Where(c => c.MemberNo == entity.MemberNo).ToListAsync();
        db.CrdCards.RemoveRange(cards);
        db.CrdMembers.Remove(entity);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, DeletedMemberNo = entity.MemberNo, DeletedCards = cards.Count });
    }

    // =========================================================================
    // 16. Cancel (WebAPI: Crd_Member/Cancel → Biz: Crd_Member_CancelX — guard APPROVE1/APPROVE2 & CardTypeUse != CardTypeInit)
    // =========================================================================
    [HttpPost("/api/crd-member/cancel"), HttpPost("/Crd_Member/Cancel"), HttpPost("/CrdMember/WA_Crd_Member_Cancel")]
    public async Task<IActionResult> Cancel([FromBody] CrdMemberActionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNo, Message = "Thiếu MemberNo." });

        var entity = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo == req.MemberNo.Trim());
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {req.MemberNo}." });

        // Guard Card.cs:14366-14382
        var allowedRegis = new[] { LoyaltyConst.RegisStatus.Approve1, LoyaltyConst.RegisStatus.Approve2 };
        if (entity.RegisStatus == null || !allowedRegis.Contains(entity.RegisStatus, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"Chỉ được hủy khi RegisStatus là APPROVE1 hoặc APPROVE2 (hiện: {entity.RegisStatus})." });
        if (!string.Equals(entity.MemberStatus, LoyaltyConst.MemberStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"MemberStatus phải là PENDING (hiện: {entity.MemberStatus})." });
        if (string.Equals(entity.CardTypeUse, entity.CardTypeInit, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CancelX_InvalidCardType, Message = "Không được hủy hồ sơ thường (CardTypeUse == CardTypeInit)." });

        var now = NowUtc();
        var actor = Actor(req.Actor);
        entity.RegisStatus = LoyaltyConst.RegisStatus.Cancel;
        entity.MemberStatus = LoyaltyConst.MemberStatus.Pending;
        entity.RegisCancelDTimeUTC = now;
        entity.RegisCancelBy = actor;
        entity.LUDTimeUTC = now; entity.LUBy = actor;
        entity.LogLUDTimeUTC = now; entity.LogLUBy = actor;
        if (!string.IsNullOrWhiteSpace(req.Remark)) entity.Remark = req.Remark.Trim();

        await db.SaveChangesAsync();
        var proj = await ProjectMembersAsync([entity]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 17. ApproveByDealer (WebAPI: Crd_Member/ApproveByDealer → Biz: Crd_Member_ApproveByDealer)
    //     Nếu CardTypeUse == CardTypeInit → gọi Finish luôn; ngược lại → APPROVE1
    // =========================================================================
    [HttpPost("/api/crd-member/approve-by-dealer"), HttpPost("/Crd_Member/ApproveByDealer"), HttpPost("/CrdMember/WA_Crd_Member_ApproveByDealer")]
    public async Task<IActionResult> ApproveByDealer([FromBody] CrdMemberActionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNo, Message = "Thiếu MemberNo." });

        var entity = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo == req.MemberNo.Trim());
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {req.MemberNo}." });

        if (!string.Equals(entity.RegisStatus, LoyaltyConst.RegisStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"ApproveByDealer yêu cầu RegisStatus=PENDING (hiện: {entity.RegisStatus})." });
        if (!string.Equals(entity.MemberStatus, LoyaltyConst.MemberStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"ApproveByDealer yêu cầu MemberStatus=PENDING (hiện: {entity.MemberStatus})." });

        var actor = Actor(req.Actor);
        if (string.Equals(entity.CardTypeUse, entity.CardTypeInit, StringComparison.OrdinalIgnoreCase))
        {
            var fin = await FinishMemberCoreAsync(entity.MemberNo, actor, req.Remark);
            if (!fin.Ok)
                return StatusCode(fin.Status, new { Success = false, ErrorCode = fin.ErrorCode, Message = fin.Message });
            var projFin = await ProjectMembersAsync([fin.Entity!]);
            return Ok(new { Success = true, Flow = "AUTO_FINISH", Data = new { Crd_Member = projFin[0] } });
        }

        var now = NowUtc();
        entity.RegisStatus = LoyaltyConst.RegisStatus.Approve1;
        entity.RegisAppr1DTimeUTC = now;
        entity.RegisAppr1By = actor;
        entity.LUDTimeUTC = now; entity.LUBy = actor;
        entity.LogLUDTimeUTC = now; entity.LogLUBy = actor;
        if (!string.IsNullOrWhiteSpace(req.Remark)) entity.Remark = req.Remark.Trim();

        await db.SaveChangesAsync();
        var proj = await ProjectMembersAsync([entity]);
        return Ok(new { Success = true, Flow = "APPROVE1", Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 18. Approve (WebAPI: Crd_Member/Approve → Biz: Crd_Member_ApproveX — APPROVE1 → APPROVE2)
    // =========================================================================
    [HttpPost("/api/crd-member/approve"), HttpPost("/Crd_Member/Approve"), HttpPost("/CrdMember/WA_Crd_Member_Approve")]
    public async Task<IActionResult> Approve([FromBody] CrdMemberActionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNo, Message = "Thiếu MemberNo." });

        var entity = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo == req.MemberNo.Trim());
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {req.MemberNo}." });

        if (!string.Equals(entity.RegisStatus, LoyaltyConst.RegisStatus.Approve1, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_RegisStatusNotMatched, Message = $"Approve (cấp 2) yêu cầu RegisStatus=APPROVE1 (hiện: {entity.RegisStatus})." });
        if (!string.Equals(entity.MemberStatus, LoyaltyConst.MemberStatus.Pending, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberStatusNotMatched, Message = $"Approve yêu cầu MemberStatus=PENDING (hiện: {entity.MemberStatus})." });

        var now = NowUtc();
        var actor = Actor(req.Actor);
        entity.RegisStatus = LoyaltyConst.RegisStatus.Approve2;
        entity.RegisAppr2DTimeUTC = now;
        entity.RegisAppr2By = actor;
        entity.LUDTimeUTC = now; entity.LUBy = actor;
        entity.LogLUDTimeUTC = now; entity.LogLUBy = actor;
        if (!string.IsNullOrWhiteSpace(req.Remark)) entity.Remark = req.Remark.Trim();

        await db.SaveChangesAsync();
        var proj = await ProjectMembersAsync([entity]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 19. Finish (WebAPI: Crd_Member/Finish → Biz: Crd_Member_FinishX_New20250918)
    // =========================================================================
    [HttpPost("/api/crd-member/finish"), HttpPost("/Crd_Member/Finish"), HttpPost("/CrdMember/WA_Crd_Member_Finish")]
    public async Task<IActionResult> Finish([FromBody] CrdMemberActionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNo, Message = "Thiếu MemberNo." });

        var res = await FinishMemberCoreAsync(req.MemberNo.Trim(), Actor(req.Actor), req.Remark);
        if (!res.Ok)
            return StatusCode(res.Status, new { Success = false, ErrorCode = res.ErrorCode, Message = res.Message });

        var proj = await ProjectMembersAsync([res.Entity!]);
        return Ok(new { Success = true, Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 20. WA_Crd_Member_Distribution (Biz: Transaction.cs:2016)
    //     Phân bổ / đồng bộ lại tổng điểm, tiền, lượt dịch vụ từ Crd_CardTransaction về Crd_Member & Crd_Card
    // =========================================================================
    [HttpPost("/api/crd-member/distribution"), HttpPost("/CrdMember/WA_Crd_Member_Distribution")]
    public async Task<IActionResult> Distribution([FromBody] CrdMemberActionReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.MemberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_SaveX_InvalidMemberNo, Message = "Thiếu MemberNo." });

        var entity = await db.CrdMembers.FirstOrDefaultAsync(x => x.MemberNo == req.MemberNo.Trim());
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {req.MemberNo}." });

        var txs = await db.CrdCardTransactions.Where(t => t.MemberNo == entity.MemberNo).AsNoTracking().ToListAsync();
        var sumPoint = txs.Sum(t => t.PointChTotal ?? 0);
        var sumAmount = txs.Sum(t => t.AmountChTotal ?? 0);
        var sumVisit = txs.Sum(t => t.QtyVisitChTotal ?? 0);

        entity.PointTotal = sumPoint;
        entity.PointAvail = Math.Max(0, sumPoint - (entity.PointBlock ?? 0));
        entity.PointEnd = entity.PointAvail;
        entity.AmountTotal = sumAmount;
        entity.AmountAvail = Math.Max(0, sumAmount - (entity.AmountBlock ?? 0));
        entity.AmountEnd = entity.AmountAvail;
        entity.QtyVisitTotal = sumVisit;
        entity.QtyVisitAvail = Math.Max(0, sumVisit - (entity.QtyVisitBlock ?? 0));
        entity.LogLUDTimeUTC = NowUtc();
        entity.LogLUBy = Actor(req.Actor);

        var latestCard = await db.CrdCards.Where(c => c.MemberNo == entity.MemberNo)
            .OrderByDescending(c => c.CreateDTimeUTC).FirstOrDefaultAsync();
        if (latestCard != null)
        {
            latestCard.PointTotal = entity.PointTotal;
            latestCard.PointAvail = entity.PointAvail;
            latestCard.AmountTotal = entity.AmountTotal;
            latestCard.AmountAvail = entity.AmountAvail;
            latestCard.QtyVisitTotal = entity.QtyVisitTotal;
            latestCard.QtyVisitAvail = entity.QtyVisitAvail;
            latestCard.LogLUDTimeUTC = entity.LogLUDTimeUTC;
            latestCard.LogLUBy = entity.LogLUBy;
        }

        await db.SaveChangesAsync();
        var proj = await ProjectMembersAsync([entity]);
        return Ok(new { Success = true, TransactionCount = txs.Count, Data = new { Crd_Member = proj[0] } });
    }

    // =========================================================================
    // 21. WA_Crd_Member_AddAndApprByDMS (Biz: Card.cs:32891)
    //     Tự xác định PurchaseType (BUYNEW/BUYADD/EXCHANGE) theo CCCD/CarNo/VIN, kế thừa hạng != 'I', kích hoạt ngay
    // =========================================================================
    [HttpPost("/api/crd-member/add-and-appr-by-dms"), HttpPost("/CrdMember/WA_Crd_Member_AddAndApprByDMS")]
    public async Task<IActionResult> AddAndApprByDMS([FromBody] CrdMemberDmsAddReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.DLCodeRegis))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_AddAndApprByDMSX_InvalidDLCodeRegis, Message = "Thiếu DLCodeRegis." });
        if (string.IsNullOrWhiteSpace(req.VIN) || req.VIN.Trim().Length != 17)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_AddAndApprByDMSX_InvalidVIN, Message = "VIN phải đủ 17 ký tự." });
        if (string.IsNullOrWhiteSpace(req.MemberActiveDate) || !DateTime.TryParse(req.MemberActiveDate, out var activeDt))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_AddAndApprByDMSX_InvalidMemberActiveDate, Message = "MemberActiveDate không hợp lệ." });

        var vinLower = req.VIN.Trim().ToLowerInvariant();
        var carLower = (req.CarNo ?? "").Trim().ToLowerInvariant();
        var idLower = (req.IDCardNo ?? "").Trim().ToLowerInvariant();

        var activeMembers = await db.CrdMembers
            .Where(x => x.MemberStatus == LoyaltyConst.MemberStatus.Approve && x.RegisStatus == LoyaltyConst.RegisStatus.Finish)
            .ToListAsync();

        var prevByCccd = string.IsNullOrEmpty(idLower) ? [] : activeMembers.Where(x => x.IDCardNo.Trim().ToLowerInvariant() == idLower).ToList();
        var prevByCarNo = string.IsNullOrEmpty(carLower) ? [] : activeMembers.Where(x => x.CarNo.Trim().ToLowerInvariant() == carLower).ToList();
        var prevByVin = activeMembers.Where(x => x.VIN.Trim().ToLowerInvariant() == vinLower).ToList();

        // Guard Card.cs:33128 — chỉ ném ExistCarInfo khi CẢ 3 (CCCD + BSX + VIN) cùng tồn tại active
        if (prevByCccd.Count > 0 && prevByCarNo.Count > 0 && prevByVin.Count > 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_AddAndApprByDMSX_ExistCarInfo, Message = "CCCD + Biển số + VIN đều đang tồn tại hội viên hoạt động." });

        // Xác định PurchaseType & kế thừa hạng từ CCCD (Card.cs:33149-33200)
        var cardType = LoyaltyConst.CardType.N;
        var purchaseType = LoyaltyConst.PurchaseType.BuyNew;
        void InheritRankFromCccd()
        {
            if (prevByCccd.Count == 0) return;
            var bestRank = prevByCccd
                .OrderByDescending(x => LoyaltyConst.CardType.RankOrder.GetValueOrDefault(x.CardTypeInit, 0))
                .First().CardTypeInit;
            if (!string.Equals(bestRank, LoyaltyConst.CardType.I, StringComparison.OrdinalIgnoreCase))
                cardType = bestRank;
        }

        if (prevByCarNo.Count > 0)
        {
            // BSX đã tồn tại -> EXCHANGE, kế thừa hạng != I và đổi CarNo hội viên cũ thành DLCodeRegis + VIN
            purchaseType = LoyaltyConst.PurchaseType.Exchange;
            InheritRankFromCccd();
            var nowEx = NowUtc();
            var actorEx = Actor(req.Actor ?? "DMS_SYNC");
            foreach (var oldM in prevByCarNo)
            {
                oldM.CarNo = $"{oldM.DLCodeRegis}{oldM.VIN}";
                oldM.LUDTimeUTC = nowEx;
                oldM.LUBy = actorEx;
                oldM.LogLUDTimeUTC = nowEx;
                oldM.LogLUBy = actorEx;
            }
        }
        else if (prevByCccd.Count > 0)
        {
            purchaseType = LoyaltyConst.PurchaseType.BuyAdd;
            InheritRankFromCccd();
        }

        var now = NowUtc();
        var actor = Actor(req.Actor ?? "DMS_SYNC");
        var memberNo = await GenMemberNoAsync();
        var effStart = activeDt.ToString("yyyy-MM-dd");
        var effEnd = LoyaltyConst.StdDateEndMonthOfNextYear(activeDt);

        var entity = new CrdMemberEntity
        {
            MemberNo = memberNo,
            NetworkID = req.NetworkID ?? "3253935000",
            OrgID = req.OrgID ?? "3253935001",
            DLCodeRegis = req.DLCodeRegis.Trim(),
            RegistrationDate = effStart,
            MemberActiveDate = effStart,
            CustomerCode = req.CustomerCode ?? $"DMS-{memberNo}",
            ProvinceCode = req.ProvinceCode ?? "01",
            DistrictCode = req.DistrictCode ?? "001",
            MemberName = (req.MemberName ?? "Khách hàng DMS").Trim(),
            MemberGender = req.MemberGender ?? "M",
            IDCardNo = (req.IDCardNo ?? "").Trim(),
            PhoneNo = (req.PhoneNo ?? "").Trim(),
            DateOfBirth = req.DateOfBirth ?? "1990-01-01",
            MemAddress = req.MemAddress ?? "",
            CarNo = (req.CarNo ?? "").Trim(),
            VIN = req.VIN.Trim().ToUpperInvariant(),
            ModelCode = req.ModelCode ?? "VINACORE",
            ModelName = req.ModelName,
            TradeMarkCode = req.TradeMarkCode ?? "VINACORE",
            EffDateStart = effStart,
            EffDateEnd = effEnd,
            CardTypeUse = cardType,
            CardTypeInit = cardType,
            FlagExceptionally = "0",
            PurchaseType = purchaseType,
            SourceRegisType = LoyaltyConst.SourceRegisType.Offline,
            WarrantyExpiryDate = req.WarrantyExpiryDate,
            InvoiceDate = req.InvoiceDate,
            MemberStatus = LoyaltyConst.MemberStatus.Approve,
            RegisStatus = LoyaltyConst.RegisStatus.Finish,
            CardSourceCode = LoyaltyConst.CardSourceCode.New,
            CardStatus = LoyaltyConst.CardStatus.Approve,
            CreateDTimeUTC = now, CreateBy = actor,
            LUDTimeUTC = now, LUBy = actor,
            RegisFinishDTimeUTC = now, RegisFinishBy = actor,
            ApproveDTimeUTC = now, ApproveBy = actor,
            LogLUDTimeUTC = now, LogLUBy = actor,
            Remark = req.Remark ?? "Tự động mở & duyệt từ DMS"
        };

        var cardNo = await GenCardNoAsync(memberNo);
        var card = new CrdCardEntity
        {
            CardNo = cardNo, NetworkID = entity.NetworkID, MemberNo = memberNo,
            CardSourceCode = LoyaltyConst.CardSourceCode.New,
            EffDateStart = effStart, EffDateEnd = effEnd,
            CardTypeUse = cardType, CardTypeInit = cardType,
            CardActiveDate = effStart, FlagExceptionally = "0",
            CardStatus = LoyaltyConst.CardStatus.Approve, RankActionType = "NEW",
            CreateDTimeUTC = now, CreateBy = actor, LUDTimeUTC = now, LUBy = actor,
            ApproveDTimeUTC = now, ApproveBy = actor, LogLUDTimeUTC = now, LogLUBy = actor
        };

        db.CrdMembers.Add(entity);
        db.CrdCards.Add(card);
        db.MapQueryDealerMembers.Add(new MapQueryDealerMemberEntity
        {
            DLCPCode = entity.DLCodeRegis, MemberNo = memberNo, NetworkID = entity.NetworkID,
            QueryDate = effStart, FlagActive = "1", LogLUDTimeUTC = now, LogLUBy = actor, Remark = "DMS Auto"
        });
        await db.SaveChangesAsync();

        var proj = await ProjectMembersAsync([entity]);
        return Ok(new { Success = true, AutoPurchaseType = purchaseType, InheritedCardType = cardType, Data = new { Crd_Member = proj[0], Crd_Card = card } });
    }

    // =========================================================================
    // 22. Export (WebAPI: Crd_MemberController.cs:1432 — xuất đúng 24 cột GetImportDicColums)
    // =========================================================================
    [HttpGet("/api/crd-member/export"), HttpPost("/api/crd-member/export"), HttpGet("/Crd_Member/Export")]
    public async Task<IActionResult> Export([FromQuery] CrdMemberSearchReq? query = null, [FromBody] CrdMemberSearchReq? body = null)
    {
        var req = body ?? query ?? new CrdMemberSearchReq();
        var rows = await ApplyMemberSearchFilter(db.CrdMembers.AsNoTracking(), req)
            .OrderBy(x => x.MemberNo)
            .ToListAsync();

        if (rows.Count == 0)
            return BadRequest(new { Success = false, Message = "Không có dữ liệu" });

        var memberNos = rows.Select(x => x.MemberNo).ToList();
        var cards = await db.CrdCards.AsNoTracking()
            .Where(c => memberNos.Contains(c.MemberNo))
            .OrderByDescending(c => c.CreateDTimeUTC)
            .ToListAsync();
        var cardMap = cards.GroupBy(c => c.MemberNo).ToDictionary(g => g.Key, g => g.First().CardNo);

        static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder();
        // Đúng 24 cột theo Crd_MemberController.cs:1545-1574
        sb.AppendLine("Đại lý phát hành,Mã thẻ hội viên,Hạng sử dụng,Hạng thực,Ngày đăng ký,Ngày kích hoạt hội viên,Trạng thái,Tên khách hàng,CMND/CCCD,Số điện thoại,Tỉnh/TP,Biển số xe,Số VIN,Model,Ngày hết hạn bảo hành,Ngày hóa đơn,Mã kỳ xét hạng,Ngày bắt đầu kỳ xét hạng,Ngày duyệt F,Người duyệt,Đại lý YC đặc cách,Loại xét kỳ thẻ,Nguồn mở thẻ,Mã lượt đăng ký");
        foreach (var m in rows)
        {
            cardMap.TryGetValue(m.MemberNo, out var ccNo);
            sb.AppendLine(string.Join(",",
                Csv(m.DLCodeRegis), Csv(m.MemberNo), Csv(m.CardTypeUse), Csv(m.CardTypeInit),
                Csv(m.RegistrationDate), Csv(m.MemberActiveDate), Csv(m.RegisStatus), Csv(m.MemberName),
                Csv(m.IDCardNo), Csv(m.PhoneNo), Csv(m.ProvinceCode), Csv(m.CarNo), Csv(m.VIN),
                Csv(m.ModelName ?? m.ModelCode), Csv(m.WarrantyExpiryDate), Csv(m.InvoiceDate),
                Csv(ccNo), Csv(m.EffDateStart), Csv(UtcToLocalStr(m.RegisFinishDTimeUTC)), Csv(m.RegisFinishBy),
                Csv(m.DLCodeExceptionally), Csv(m.CardSourceCode), Csv(m.SourceRegisType), Csv(m.ReqMemberRegisterCodeSys)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"Crd_Member_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");
    }
}

public class CrdMemberSearchReq
{
    public string? OrgID { get; set; }
    public string? RegistrationDateFrom { get; set; }
    public string? RegistrationDateTo { get; set; }
    public string? MemberActiveDateFrom { get; set; }
    public string? MemberActiveDateTo { get; set; }
    public string? DLCodeRegis { get; set; }
    public string? DLCPCode { get; set; }
    public string? PhoneNo { get; set; }
    public string? MemberNo { get; set; }
    public string? RegisStatus { get; set; }
    public string? MemberStatus { get; set; }
    public string? CarNo { get; set; }
    public string? MemberName { get; set; }
    public string? VIN { get; set; }
    public string? cm_FlagShow { get; set; }
    public string? SourceRegisType { get; set; }
    public string? CardTypeUse { get; set; }
    public string? FlagExceptionally { get; set; }
    public double? MinPointAvail { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 20;
}

public class CrdMemberSaveReq
{
    public string? MemberNo { get; set; }
    public string? OldMemberNo { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? DLCodeRegis { get; set; }
    public string? DLCodeExceptionally { get; set; }
    public string? RegistrationDate { get; set; }
    public string? CustomerCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? UserCode_Member { get; set; }
    public string? MemberName { get; set; }
    public string? MemberGender { get; set; }
    public string? IDCardNo { get; set; }
    public string? PhoneNo { get; set; }
    public string? DateOfBirth { get; set; }
    public string? MemAddress { get; set; }
    public string? CarNo { get; set; }
    public string? VIN { get; set; }
    public string? ModelCode { get; set; }
    public string? ModelName { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? CardTypeUse { get; set; }
    public string? CardTypeInit { get; set; }
    public string? FlagExceptionally { get; set; }
    public string? MemberNoIntro { get; set; }
    public string? CarNoIntro { get; set; }
    public double? PointIntro { get; set; }
    public double? PointBuyCar { get; set; }
    public double? PointBuyCreta { get; set; }
    public double? PointVoucherNewCar { get; set; }
    public double? PointActualVCNewCar { get; set; }
    public string? DealNo { get; set; }
    public string? TVBHName { get; set; }
    public string? Remark { get; set; }
    public string? MemberFilePath { get; set; }
    public string? MemberFileName { get; set; }
    public string? SourceRegisType { get; set; }
    public string? ReqMemberRegisterCodeSys { get; set; }
    public string? ReqMemberRegisterCodeOS { get; set; }
    public string? PurchaseType { get; set; }
    public string? WarrantyExpiryDate { get; set; }
    public string? InvoiceDate { get; set; }
    public string? Actor { get; set; }
}

public class CrdMemberUpdateReq
{
    public string MemberNo { get; set; } = "";
    public string? MemberName { get; set; }
    public string? MemberGender { get; set; }
    public string? IDCardNo { get; set; }
    public string? PhoneNo { get; set; }
    public string? DateOfBirth { get; set; }
    public string? MemAddress { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? MemberNoIntro { get; set; }
    public string? CarNoIntro { get; set; }
    public double? PointIntro { get; set; }
    public string? ModelCode { get; set; }
    public string? ModelName { get; set; }
    public string? CarNo { get; set; }
    public string? VIN { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class CrdMemberActionReq
{
    public string MemberNo { get; set; } = "";
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class CalcCretaReq
{
    public string? MemberNo { get; set; }
    public string? CardTypeUse { get; set; }
    public string? DLCodeRegis { get; set; }
    public string? CarNo { get; set; }
    public string? VIN { get; set; }
    public string? PhoneNo { get; set; }
    public string? IDCardNo { get; set; }
    public string? ModelCode { get; set; }
}

public class ListVinReq
{
    public List<string> Vins { get; set; } = [];
}

public class CardNoReq
{
    public string? CardNo { get; set; }
}

public class CrdMemberDmsAddReq
{
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? DLCodeRegis { get; set; }
    public string? MemberActiveDate { get; set; }
    public string? CustomerCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? MemberName { get; set; }
    public string? MemberGender { get; set; }
    public string? IDCardNo { get; set; }
    public string? PhoneNo { get; set; }
    public string? DateOfBirth { get; set; }
    public string? MemAddress { get; set; }
    public string? CarNo { get; set; }
    public string? VIN { get; set; }
    public string? ModelCode { get; set; }
    public string? ModelName { get; set; }
    public string? TradeMarkCode { get; set; }
    public string? WarrantyExpiryDate { get; set; }
    public string? InvoiceDate { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}
