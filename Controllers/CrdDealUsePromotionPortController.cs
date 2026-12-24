using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 Crd_DealUsePromotionController.cs + CrdDealUsePromotionController.cs — Crd_DealUsePromotion
/// (Search, GetByMemberNo, GetByPhoneNo, GetForMemberNo, Save + guard hạn mức/1 lần/ngày + Crd_CardTransaction PRPROGRAM,
/// Update partial, GetDeals).
/// </summary>
[Authorize]
public class CrdDealUsePromotionController(AppDbContext db) : ControllerBase
{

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

    private async Task<List<object>> ComputeEligiblePromotionsAsync(CrdCardEntity card, CrdMemberEntity member)
    {
        var today = TodayStr();
        var programs = await db.MstPromotionPrograms.AsNoTracking()
            .Where(p => p.FlagActive == "1"
                && string.Compare(p.EffDateStart, today) <= 0
                && string.Compare(p.EffDateEnd, today) >= 0)
            .ToListAsync();

        var programCodes = programs.Select(p => p.PrProgramCode).ToList();
        var dtlMap = await db.MstPromotionProgramDtls.AsNoTracking()
            .Where(d => programCodes.Contains(d.PrProgramCode)
                && d.FlagActive == "1"
                && d.CardType.ToUpper() == card.CardTypeUse.ToUpper())
            .ToDictionaryAsync(d => d.PrProgramCode, StringComparer.OrdinalIgnoreCase);

        var specs = await db.MstPromotionProgramSpecs.AsNoTracking()
            .Where(s => programCodes.Contains(s.PrProgramCode) && s.FlagActive == "1")
            .ToListAsync();
        var specsByProg = specs.GroupBy(s => s.PrProgramCode)
            .ToDictionary(g => g.Key, g => g.Select(x => x.DLCode).ToList(), StringComparer.OrdinalIgnoreCase);

        // Tổng đã sử dụng trên kỳ thẻ này (Master.Loyalty.cs:15303-15325)
        var usedRows = await (from d in db.CrdDealUsePromotions.AsNoTracking()
                              join dtl in db.CrdDealUsePromotionDtls.AsNoTracking() on d.DealUsePrmNo equals dtl.DealUsePrmNo
                              where d.CardNo == card.CardNo && d.CardType.ToUpper() == card.CardTypeUse.ToUpper()
                              group dtl by dtl.PrProgramCode into g
                              select new { PrProgramCode = g.Key, Used = g.Sum(x => x.QtyPrChTotal) })
            .ToDictionaryAsync(x => x.PrProgramCode, x => x.Used, StringComparer.OrdinalIgnoreCase);

        var result = new List<object>();
        foreach (var p in programs)
        {
            if (!dtlMap.TryGetValue(p.PrProgramCode, out var dtl)) continue;
            specsByProg.TryGetValue(p.PrProgramCode, out var dlList);
            if (p.FlagAllDL != "1")
            {
                if (dlList == null || !dlList.Any(dl => string.Equals(dl, member.DLCodeRegis, StringComparison.OrdinalIgnoreCase)))
                    continue;
            }

            usedRows.TryGetValue(p.PrProgramCode, out var qtyUsed);
            var qtyRemain = dtl.Qty - qtyUsed;
            if (qtyRemain <= 0) continue;

            result.Add(new
            {
                p.PrProgramCode,
                p.PrProgramName,
                p.EffDateStart,
                p.EffDateEnd,
                ListDealer = p.FlagAllDL == "1" ? "Tất cả" : string.Join(",", dlList ?? []),
                FlagShow = "1",
                Remark = dtl.Remark ?? p.Remark,
                QtyPr = dtl.Qty,
                QtyPrUsed = qtyUsed,
                QtyRemain = qtyRemain,
                QtyPrChTotal = 0,
                dtl.Unit,
                card.CardNo,
                card.CardTypeUse,
                member.MemberNo,
                member.IDCardNo
            });
        }
        return result;
    }

    // =========================================================================
    // 1. Search (Crd_DealUsePromotionController.cs:124 — tìm thẻ APPROVE theo SĐT/BSX/VIN/MemberNo)
    // =========================================================================
    [HttpGet("/api/crd-deal-use-promotion/search"), HttpPost("/api/crd-deal-use-promotion/search"),
     HttpGet("/Crd_DealUsePromotion/Search"), HttpPost("/Crd_DealUsePromotion/Search")]
    public async Task<IActionResult> Search([FromBody] DealPromoSearchReq? body = null, [FromQuery] DealPromoSearchReq? query = null)
    {
        var req = body ?? query ?? new DealPromoSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var mq = db.CrdMembers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(req.MemberNo))
        {
            var mNo = req.MemberNo.Trim().ToLowerInvariant();
            mq = mq.Where(m => m.MemberNo.ToLower() == mNo);
        }
        if (!string.IsNullOrWhiteSpace(req.PhoneNo))
        {
            var ph = req.PhoneNo.Trim().ToLowerInvariant();
            mq = mq.Where(m => m.PhoneNo.ToLower() == ph);
        }
        if (!string.IsNullOrWhiteSpace(req.IDCardNo))
        {
            var idc = req.IDCardNo.Trim().ToLowerInvariant();
            mq = mq.Where(m => m.IDCardNo.ToLower() == idc);
        }
        if (!string.IsNullOrWhiteSpace(req.VIN))
        {
            var vin = req.VIN.Trim().ToLowerInvariant();
            mq = mq.Where(m => m.VIN.ToLower() == vin);
        }
        if (!string.IsNullOrWhiteSpace(req.DLCode))
        {
            var dl = req.DLCode.Trim().ToUpperInvariant();
            mq = mq.Where(m => m.DLCodeRegis.ToUpper() == dl);
        }
        if (!string.IsNullOrWhiteSpace(req.Q))
        {
            var pat = LikePat(req.Q);
            mq = mq.Where(m => EF.Functions.Like(m.MemberName.ToLower(), pat, "\\")
                || EF.Functions.Like(m.PhoneNo.ToLower(), pat, "\\")
                || EF.Functions.Like(m.CarNo.ToLower(), pat, "\\")
                || EF.Functions.Like(m.MemberNo.ToLower(), pat, "\\"));
        }

        var matchedMembers = await mq.ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);
        var mNos = matchedMembers.Keys.ToList();

        var cq = db.CrdCards.AsNoTracking()
            .Where(c => c.CardStatus == LoyaltyConst.CardStatus.Approve && mNos.Contains(c.MemberNo));
        if (!string.IsNullOrWhiteSpace(req.CardNo))
        {
            var cNo = req.CardNo.Trim().ToLowerInvariant();
            cq = cq.Where(c => c.CardNo.ToLower() == cNo);
        }

        var itemCount = await cq.CountAsync();
        var cards = await cq.OrderByDescending(c => c.LogLUDTimeUTC)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .AsNoTracking().ToListAsync();

        var list = cards.Select(c =>
        {
            matchedMembers.TryGetValue(c.MemberNo, out var cm);
            return (object)new
            {
                c.CardNo, c.MemberNo, c.CardTypeUse, c.CardTypeInit, c.CardStatus,
                c.EffDateStart, c.EffDateEnd, c.PointAvail, c.PointCardRank, c.QtyVisitAvail,
                cm?.MemberName, cm?.PhoneNo, cm?.IDCardNo, cm?.VIN, cm?.CarNo,
                DLCode = cm?.DLCodeRegis
            };
        }).ToList();

        var pageCount = pageSize == 0 ? 0 : (itemCount + pageSize - 1) / pageSize;
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_DealUsePromotionController.cs::Search — Crd_DealUsePromotion",
            Data = new { PageIndex = pageIndex, PageSize = pageSize, ItemCount = itemCount, PageCount = pageCount, DataList = list }
        });
    }

    // =========================================================================
    // 2. GetDeals (Danh sách phiếu Crd_DealUsePromotion đã ghi nhận)
    // =========================================================================
    [HttpGet("/api/crd-deal-use-promotion/deals"), HttpPost("/api/crd-deal-use-promotion/deals"),
     HttpGet("/Crd_DealUsePromotion/GetDeals"), HttpPost("/Crd_DealUsePromotion/GetDeals")]
    public async Task<IActionResult> GetDeals([FromBody] DealPromoSearchReq? body = null, [FromQuery] DealPromoSearchReq? query = null)
    {
        var req = body ?? query ?? new DealPromoSearchReq();
        var q = db.CrdDealUsePromotions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(req.DealCode))
        {
            var dc = req.DealCode.Trim().ToLowerInvariant();
            q = q.Where(d => d.DealUsePrmNo.ToLower() == dc);
        }
        if (!string.IsNullOrWhiteSpace(req.CardNo))
        {
            var cn = req.CardNo.Trim().ToLowerInvariant();
            q = q.Where(d => d.CardNo.ToLower() == cn);
        }
        if (!string.IsNullOrWhiteSpace(req.DLCode))
        {
            var dl = req.DLCode.Trim().ToUpperInvariant();
            q = q.Where(d => d.DLCPCode.ToUpper() == dl);
        }
        if (!string.IsNullOrWhiteSpace(req.UsePrmDTimeFrom))
        {
            var d = req.UsePrmDTimeFrom.Trim();
            q = q.Where(x => string.Compare(x.UsePrmDTime, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.UsePrmDTimeTo))
        {
            var d = req.UsePrmDTimeTo.Trim();
            if (d.Length == 10) d += " 23:59:59";
            q = q.Where(x => string.Compare(x.UsePrmDTime, d) <= 0);
        }

        var deals = await q.OrderByDescending(d => d.LogLUDTimeUTC).Take(200).AsNoTracking().ToListAsync();
        var cardNos = deals.Select(d => d.CardNo).Distinct().ToList();
        var cards = await db.CrdCards.AsNoTracking().Where(c => cardNos.Contains(c.CardNo))
            .ToDictionaryAsync(c => c.CardNo, StringComparer.OrdinalIgnoreCase);
        var memberNos = cards.Values.Select(c => c.MemberNo).Distinct().ToList();
        var members = await db.CrdMembers.AsNoTracking().Where(m => memberNos.Contains(m.MemberNo))
            .ToDictionaryAsync(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);

        var dealNos = deals.Select(d => d.DealUsePrmNo).ToList();
        var dtls = await db.CrdDealUsePromotionDtls.AsNoTracking()
            .Where(dtl => dealNos.Contains(dtl.DealUsePrmNo))
            .ToListAsync();
        var dtlByDeal = dtls.GroupBy(x => x.DealUsePrmNo).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var rows = new List<object>();
        foreach (var d in deals)
        {
            cards.TryGetValue(d.CardNo, out var cc);
            CrdMemberEntity? cm = null;
            if (cc != null) members.TryGetValue(cc.MemberNo, out cm);

            if (!string.IsNullOrWhiteSpace(req.MemberNo) && !string.Equals(cm?.MemberNo, req.MemberNo.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrWhiteSpace(req.PhoneNo) && !string.Equals(cm?.PhoneNo, req.PhoneNo.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrWhiteSpace(req.VIN) && !string.Equals(cm?.VIN, req.VIN.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrWhiteSpace(req.IDCardNo) && !string.Equals(cm?.IDCardNo, req.IDCardNo.Trim(), StringComparison.OrdinalIgnoreCase)) continue;

            dtlByDeal.TryGetValue(d.DealUsePrmNo, out var dList);
            rows.Add(new
            {
                DealCode = d.DealUsePrmNo,
                d.DealUsePrmNo,
                d.CardNo,
                d.CardType,
                MemberNo = cc?.MemberNo,
                cm?.MemberName,
                cm?.PhoneNo,
                cm?.IDCardNo,
                cm?.VIN,
                cm?.CarNo,
                DLCode = d.DLCPCode,
                d.DLCPCode,
                d.UsePrmDTime,
                d.Remark,
                d.LogLUDTimeUTC,
                d.LogLUBy,
                Details = dList ?? []
            });
        }

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_DealUsePromotionController.cs::GetDeals — Crd_DealUsePromotion",
            Data = new { DataList = rows }
        });
    }

    // =========================================================================
    // 3. GetByMemberNo (Crd_DealUsePromotionController.cs:298)
    // =========================================================================
    [HttpGet("/api/crd-deal-use-promotion/get-by-member"), HttpPost("/api/crd-deal-use-promotion/get-by-member"),
     HttpGet("/Crd_DealUsePromotion/GetByMemberNo"), HttpPost("/Crd_DealUsePromotion/GetByMemberNo")]
    public async Task<IActionResult> GetByMemberNo([FromQuery] string? MemberNo = null, [FromBody] DealPromoMemberReq? body = null)
    {
        var memberNo = (MemberNo ?? body?.MemberNo ?? "").Trim();
        if (string.IsNullOrWhiteSpace(memberNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_Get_MemberNotFound, Message = "Thiếu MemberNo." });

        var member = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo.ToLower() == memberNo.ToLower());
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_Get_MemberNotFound, Message = $"Không tìm thấy hội viên {memberNo}." });

        var card = await db.CrdCards.AsNoTracking()
            .Where(c => c.MemberNo == member.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve)
            .OrderByDescending(c => c.CreateDTimeUTC)
            .FirstOrDefaultAsync();
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = $"Hội viên {memberNo} không có thẻ APPROVE." });

        var eligible = await ComputeEligiblePromotionsAsync(card, member);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_DealUsePromotionController.cs::GetByMemberNo — Crd_DealUsePromotion",
            Data = new
            {
                Crd_Card = new
                {
                    card.CardNo, card.MemberNo, card.CardTypeUse, card.CardTypeInit, card.CardStatus,
                    card.EffDateStart, card.EffDateEnd, card.PointAvail, card.PointCardRank,
                    member.MemberName, member.PhoneNo, member.IDCardNo, member.VIN, member.CarNo, member.DLCodeRegis
                },
                Lst_Crd_DealUsePromotionDtl = eligible
            }
        });
    }

    // =========================================================================
    // 4. GetByPhoneNo (Crd_DealUsePromotionController.cs:378)
    // =========================================================================
    [HttpGet("/api/crd-deal-use-promotion/get-by-phone"), HttpPost("/api/crd-deal-use-promotion/get-by-phone"),
     HttpGet("/Crd_DealUsePromotion/GetByPhoneNo"), HttpPost("/Crd_DealUsePromotion/GetByPhoneNo")]
    public async Task<IActionResult> GetByPhoneNo([FromQuery] string? PhoneNo = null, [FromBody] DealPromoPhoneReq? body = null)
    {
        var phoneNo = (PhoneNo ?? body?.PhoneNo ?? "").Trim();
        if (string.IsNullOrWhiteSpace(phoneNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_Get_MemberNotFound, Message = "Thiếu PhoneNo." });

        var member = await db.CrdMembers.AsNoTracking()
            .Where(m => m.PhoneNo.ToLower() == phoneNo.ToLower() && m.MemberStatus == LoyaltyConst.MemberStatus.Approve)
            .OrderByDescending(m => m.CreateDTimeUTC)
            .FirstOrDefaultAsync();
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_Get_MemberNotFound, Message = $"Không tìm thấy hội viên SĐT {phoneNo}." });

        var card = await db.CrdCards.AsNoTracking()
            .Where(c => c.MemberNo == member.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve)
            .OrderByDescending(c => c.CreateDTimeUTC)
            .FirstOrDefaultAsync();
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = $"Hội viên {member.MemberNo} không có thẻ APPROVE." });

        var eligible = await ComputeEligiblePromotionsAsync(card, member);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_DealUsePromotionController.cs::GetByPhoneNo — Crd_DealUsePromotion",
            Data = new
            {
                Crd_Card = new
                {
                    card.CardNo, card.MemberNo, card.CardTypeUse, card.CardTypeInit, card.CardStatus,
                    card.EffDateStart, card.EffDateEnd, card.PointAvail, card.PointCardRank,
                    member.MemberName, member.PhoneNo, member.IDCardNo, member.VIN, member.CarNo, member.DLCodeRegis
                },
                Lst_Crd_DealUsePromotionDtl = eligible
            }
        });
    }

    // =========================================================================
    // 5. GetForMemberNo (Crd_DealUsePromotionController.cs:208 — tab ưu đãi hội viên)
    // =========================================================================
    [HttpGet("/api/crd-deal-use-promotion/get-for-member"), HttpPost("/api/crd-deal-use-promotion/get-for-member"),
     HttpGet("/Crd_DealUsePromotion/GetForMemberNo"), HttpPost("/Crd_DealUsePromotion/GetForMemberNo")]
    public async Task<IActionResult> GetForMemberNo([FromQuery] DealPromoSearchReq? query = null, [FromBody] DealPromoSearchReq? body = null)
    {
        var req = body ?? query ?? new DealPromoSearchReq();
        var mq = db.CrdMembers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(req.MemberNo))
        {
            var mNo = req.MemberNo.Trim().ToLowerInvariant();
            mq = mq.Where(m => m.MemberNo.ToLower() == mNo);
        }
        if (!string.IsNullOrWhiteSpace(req.IDCardNo))
        {
            var idc = req.IDCardNo.Trim().ToLowerInvariant();
            mq = mq.Where(m => m.IDCardNo.ToLower() == idc);
        }
        if (!string.IsNullOrWhiteSpace(req.PhoneNo))
        {
            var ph = req.PhoneNo.Trim().ToLowerInvariant();
            mq = mq.Where(m => m.PhoneNo.ToLower() == ph);
        }
        if (!string.IsNullOrWhiteSpace(req.VIN))
        {
            var vin = req.VIN.Trim().ToLowerInvariant();
            mq = mq.Where(m => m.VIN.ToLower() == vin);
        }

        var members = await mq.AsNoTracking().ToListAsync();
        var memberNos = members.Select(m => m.MemberNo).ToList();

        var txQ = db.CrdCardTransactions.AsNoTracking()
            .Where(t => t.DealPointType == LoyaltyConst.DealPointType.PrProgram && memberNos.Contains(t.MemberNo));
        if (!string.IsNullOrWhiteSpace(req.CardNo))
        {
            var cn = req.CardNo.Trim().ToLowerInvariant();
            txQ = txQ.Where(t => t.CardNo.ToLower() == cn);
        }
        if (!string.IsNullOrWhiteSpace(req.DLCode))
        {
            var dl = req.DLCode.Trim().ToUpperInvariant();
            txQ = txQ.Where(t => t.DLCode.ToUpper() == dl);
        }
        if (!string.IsNullOrWhiteSpace(req.UsePrmDTimeFrom))
        {
            var d = req.UsePrmDTimeFrom.Trim();
            txQ = txQ.Where(t => t.UsePrmDTime != null && string.Compare(t.UsePrmDTime, d) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(req.UsePrmDTimeTo))
        {
            var d = req.UsePrmDTimeTo.Trim();
            if (d.Length == 10) d += " 23:59:59";
            txQ = txQ.Where(t => t.UsePrmDTime != null && string.Compare(t.UsePrmDTime, d) <= 0);
        }

        var txRows = await txQ.OrderByDescending(t => t.AutoId).Take(200).AsNoTracking().ToListAsync();
        var progMap = await db.MstPromotionPrograms.AsNoTracking()
            .ToDictionaryAsync(p => p.PrProgramCode, StringComparer.OrdinalIgnoreCase);

        var eligibleAll = new List<object>();
        if (members.Count == 1)
        {
            var card = await db.CrdCards.AsNoTracking()
                .Where(c => c.MemberNo == members[0].MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve)
                .OrderByDescending(c => c.CreateDTimeUTC)
                .FirstOrDefaultAsync();
            if (card != null)
                eligibleAll = await ComputeEligiblePromotionsAsync(card, members[0]);
        }

        var txProjected = txRows.Select(t =>
        {
            MstPromotionProgramEntity? p = null;
            if (!string.IsNullOrWhiteSpace(t.PrProgramCode)) progMap.TryGetValue(t.PrProgramCode, out p);
            return (object)new
            {
                t.AutoId, t.RefNo, t.DLCode, t.MemberNo, t.CardNo, t.CardTypeUse, t.DealPointType,
                t.PrProgramCode, PrProgramName = p?.PrProgramName ?? t.PrProgramCode,
                t.QtyPrChTotal, t.QtyPrUsed, t.UsePrmDTime, t.CreateDTimeUTC, t.FunctionRemark
            };
        }).ToList();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 Crd_DealUsePromotionController.cs::GetForMemberNo — Crd_DealUsePromotion",
            Data = new
            {
                Lst_Crd_DealUsePromotionDtl = eligibleAll,
                Lst_Crd_CardTransaction = txProjected
            }
        });
    }

    // =========================================================================
    // 6. Save (Crd_DealUsePromotionController.cs:32 → Master.Loyalty.cs:15549)
    // =========================================================================
    [HttpPost("/api/crd-deal-use-promotion/save"), HttpPost("/Crd_DealUsePromotion/Save"),
     HttpPost("/CrdDealUsePromotion/WA_Crd_DealUsePromotion_Save")]
    public async Task<IActionResult> Save([FromBody] DealPromoSaveReq? req)
    {
        if (req == null || req.Lst_Crd_DealUsePromotionDtl == null || req.Lst_Crd_DealUsePromotionDtl.Count == 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_SaveX_Input_Crd_DealUsePromotionDtlTblNotFound, Message = "Danh sách Lst_Crd_DealUsePromotionDtl không được rỗng." });

        if (string.IsNullOrWhiteSpace(req.CardNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_InvalidCardNo, Message = "CardNo không được để trống." });

        var cardNo = req.CardNo.Trim();
        var card = await db.CrdCards.FirstOrDefaultAsync(c => c.CardNo == cardNo);
        if (card == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardNotFound, Message = $"Không tìm thấy thẻ {cardNo}." });
        if (!string.Equals(card.CardStatus, LoyaltyConst.CardStatus.Approve, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Card_CheckDB_CardStatusNotMatched, Message = $"Thẻ {cardNo} chưa APPROVE ({card.CardStatus})." });

        var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == card.MemberNo);
        if (member == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_Member_CheckDB_MemberNotFound, Message = $"Không tìm thấy hội viên {card.MemberNo}." });

        var dlcpCode = string.IsNullOrWhiteSpace(req.DLCPCode) ? member.DLCodeRegis : req.DLCPCode.Trim();
        var dealerExists = await db.MstNnts.AsNoTracking().AnyAsync(n => n.DLCode != null && n.DLCode.ToUpper() == dlcpCode.ToUpper() && n.FlagActive == "1");
        if (!dealerExists)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_NNT_CheckDB_NNTNotFound, Message = $"Đại lý {dlcpCode} không tồn tại hoặc không hoạt động." });

        var dealNo = string.IsNullOrWhiteSpace(req.DealUsePrmNo)
            ? $"PRM-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : req.DealUsePrmNo.Trim();
        if (await db.CrdDealUsePromotions.AnyAsync(d => d.DealUsePrmNo == dealNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_CheckDB_DealUsePrmNoExist, Message = $"Mã giao dịch ưu đãi {dealNo} đã tồn tại." });

        var now = NowUtc();
        var actor = Actor(req.Actor);
        var usePrmDTime = string.IsNullOrWhiteSpace(req.UsePrmDTime) ? now : req.UsePrmDTime.Trim();
        var useDate = usePrmDTime.Length >= 10 ? usePrmDTime[..10] : TodayStr();
        var cardType = string.IsNullOrWhiteSpace(req.CardType) ? card.CardTypeUse : req.CardType.Trim().ToUpperInvariant();

        await using var tx = await db.Database.BeginTransactionAsync();

        var header = new CrdDealUsePromotionEntity
        {
            DealUsePrmNo = dealNo,
            NetworkID = card.NetworkID,
            OrgID = card.OrgID ?? member.OrgID,
            DLCPCode = dlcpCode,
            UsePrmDTime = usePrmDTime,
            CardNo = card.CardNo,
            CardType = cardType,
            Remark = req.Remark,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.CrdDealUsePromotions.Add(header);

        foreach (var item in req.Lst_Crd_DealUsePromotionDtl)
        {
            var prCode = (item.PrProgramCode ?? "").Trim();
            var prog = await db.MstPromotionPrograms.AsNoTracking().FirstOrDefaultAsync(p => p.PrProgramCode == prCode && p.FlagActive == "1");
            if (prog == null)
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_PromotionProgram_NotFound, Message = $"Chương trình ưu đãi {prCode} không tồn tại hoặc ngưng hoạt động." });

            // Guard hiệu lực ngày EffDateStart <= useDate <= EffDateEnd (Master.Loyalty.cs:13107-13177, 15720-15727)
            if ((!string.IsNullOrWhiteSpace(prog.EffDateStart) && string.Compare(useDate, prog.EffDateStart, StringComparison.Ordinal) < 0)
                || (!string.IsNullOrWhiteSpace(prog.EffDateEnd) && string.Compare(useDate, prog.EffDateEnd, StringComparison.Ordinal) > 0))
            {
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_BirthPolicy_CheckDB_FlagShowNotMatched, Message = $"Chương trình ưu đãi {prCode} đã hết hạn hoặc chưa đến kỳ hiệu lực ({prog.EffDateStart}..{prog.EffDateEnd})." });
            }

            // Guard phạm vi đại lý Mst_PromotionProgramSpec khi FlagAllDL != "1"
            if (prog.FlagAllDL != "1")
            {
                var inDealerSpec = await db.MstPromotionProgramSpecs.AsNoTracking()
                    .AnyAsync(s => s.PrProgramCode == prCode && s.DLCode.ToUpper() == dlcpCode.ToUpper() && s.FlagActive == "1");
                if (!inDealerSpec)
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_Save, Message = $"Đại lý {dlcpCode} không thuộc phạm vi áp dụng chương trình {prCode}." });
            }

            if (item.QtyPrChTotal <= 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_Save_Input_InvalidQtyPrChTotal, Message = $"QtyPrChTotal của {prCode} phải > 0." });

            var progDtl = await db.MstPromotionProgramDtls.AsNoTracking()
                .FirstOrDefaultAsync(d => d.PrProgramCode == prCode && d.CardType.ToUpper() == cardType.ToUpper() && d.FlagActive == "1");
            if (progDtl == null)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_Save_Input_InvalidQtyPrChTotal, Message = $"Hạng thẻ {cardType} không được hưởng chương trình {prCode}." });

            // Guard 1: tổng đã dùng + mới <= hạn mức Mst_PromotionProgramDtl.Qty (Master.Loyalty.cs:15865-15916)
            var usedBefore = await (from d in db.CrdDealUsePromotions.AsNoTracking()
                                    join dtl in db.CrdDealUsePromotionDtls.AsNoTracking() on d.DealUsePrmNo equals dtl.DealUsePrmNo
                                    where d.CardNo == card.CardNo && d.CardType.ToUpper() == cardType.ToUpper() && dtl.PrProgramCode == prCode
                                    select dtl.QtyPrChTotal).SumAsync();
            if (usedBefore + item.QtyPrChTotal > progDtl.Qty)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_Save_Input_InvalidQtyPrChTotal, Message = $"Số lượng sử dụng ({usedBefore + item.QtyPrChTotal}) vượt hạn mức ({progDtl.Qty}) của {prCode}." });

            // Guard 2: Trong 1 ngày + 1 chương trình + 1 hội viên số lượng không > 1 (Master.Loyalty.cs:15919-16004)
            var memberCardNos = await db.CrdCards.AsNoTracking().Where(c => c.MemberNo == member.MemberNo).Select(c => c.CardNo).ToListAsync();
            var usedSameDay = await (from d in db.CrdDealUsePromotions.AsNoTracking()
                                     join dtl in db.CrdDealUsePromotionDtls.AsNoTracking() on d.DealUsePrmNo equals dtl.DealUsePrmNo
                                     where memberCardNos.Contains(d.CardNo)
                                        && dtl.PrProgramCode == prCode
                                        && d.UsePrmDTime.StartsWith(useDate)
                                     select dtl.QtyPrChTotal).SumAsync();
            if (usedSameDay + item.QtyPrChTotal > 1)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_Save_Input_QtyPrChTotalOver, Message = $"Trong ngày {useDate}, hội viên {member.MemberNo} đã vượt quá 1 lượt ưu đãi {prCode}." });

            db.CrdDealUsePromotionDtls.Add(new CrdDealUsePromotionDtlEntity
            {
                DealUsePrmNo = dealNo,
                PrProgramCode = prCode,
                NetworkID = card.NetworkID,
                OrgID = card.OrgID ?? member.OrgID,
                QtyPrChTotal = item.QtyPrChTotal,
                QtyPrUsed = usedBefore,
                Remark = item.Remark,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });

            // Side-effect: Crd_CardTransaction PRPROGRAM (Transaction.AddPoint.cs:1182-1254)
            db.CrdCardTransactions.Add(new CrdCardTransactionEntity
            {
                RefNo = dealNo,
                ProjectCode = "LOYALTY",
                NetworkID = card.NetworkID,
                OrgID = card.OrgID ?? member.OrgID,
                DLCode = dlcpCode,
                MemberNo = member.MemberNo,
                CardNo = card.CardNo,
                CardSourceCode = card.CardSourceCode,
                CardTypeUse = card.CardTypeUse,
                CardTypeInit = card.CardTypeInit,
                DealPointType = LoyaltyConst.DealPointType.PrProgram,
                PrProgramCode = prCode,
                EffDateStart = card.EffDateStart ?? "",
                EffDateEnd = card.EffDateEnd ?? "",
                UsePrmDTime = usePrmDTime,
                PointChTotal = 0,
                AmountChTotal = 0,
                QtyVisitChTotal = 0,
                QtyPrChTotal = item.QtyPrChTotal,
                QtyPrUsed = usedBefore + item.QtyPrChTotal,
                PolicyCode = "UNITPOINTTOMONEY",
                ParamPointUnit = 1,
                ParamAmountUnit = 1000,
                ParamCode = "UNITPOINTTOMONEY",
                FlagViewUI = "1",
                FlagPoint = "0",
                FlagAmount = "0",
                FlagPr = "1",
                FunctionName = "Crd_DealUsePromotion_PerformX",
                FunctionActionType = "ADD",
                FunctionRemark = string.IsNullOrWhiteSpace(item.Remark) ? $"Sử dụng ưu đãi {prog.PrProgramName}" : item.Remark.Trim(),
                RefType = "CRD_CARD",
                CreateDTimeUTC = now, CreateBy = actor, LUDTimeUTC = now, LUBy = actor, LogLUDTimeUTC = now, LogLUBy = actor
            });
        }

        member.LUDTimeUTC = now; member.LUBy = actor;
        member.LogLUDTimeUTC = now; member.LogLUBy = actor;

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(new
        {
            Success = true,
            DealUsePrmNo = dealNo,
            DealCode = dealNo,
            Data = new { Crd_DealUsePromotion = header }
        });
    }

    // =========================================================================
    // 7. Update partial (KHÔNG wipe các cột không truyền)
    // =========================================================================
    [HttpPut("/api/crd-deal-use-promotion/update"), HttpPost("/api/crd-deal-use-promotion/update"), HttpPut("/Crd_DealUsePromotion/Update")]
    public async Task<IActionResult> Update([FromBody] DealPromoUpdateReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.DealUsePrmNo))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_CheckDB_DealUsePrmNoNotFound, Message = "Thiếu DealUsePrmNo." });

        var deal = await db.CrdDealUsePromotions.FirstOrDefaultAsync(d => d.DealUsePrmNo == req.DealUsePrmNo.Trim());
        if (deal == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Crd_DealUsePromotion_CheckDB_DealUsePrmNoNotFound, Message = $"Không tìm thấy phiếu {req.DealUsePrmNo}." });

        if (!string.IsNullOrWhiteSpace(req.DLCPCode)) deal.DLCPCode = req.DLCPCode.Trim();
        if (!string.IsNullOrWhiteSpace(req.UsePrmDTime)) deal.UsePrmDTime = req.UsePrmDTime.Trim();
        if (req.Remark != null) deal.Remark = req.Remark;

        deal.LogLUDTimeUTC = NowUtc();
        deal.LogLUBy = Actor(req.Actor);
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Data = new { Crd_DealUsePromotion = deal } });
    }
}

public class DealPromoSearchReq
{
    public string? DealCode { get; set; }
    public string? CardNo { get; set; }
    public string? IDCardNo { get; set; }
    public string? UsePrmDTimeFrom { get; set; }
    public string? UsePrmDTimeTo { get; set; }
    public string? DLCode { get; set; }
    public string? MemberNo { get; set; }
    public string? VIN { get; set; }
    public string? PhoneNo { get; set; }
    public string? Q { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 20;
}
public class DealPromoMemberReq { public string? MemberNo { get; set; } }
public class DealPromoPhoneReq { public string? PhoneNo { get; set; } }
public class DealPromoSaveReq
{
    public string? DealUsePrmNo { get; set; }
    public string? DLCPCode { get; set; }
    public string? UsePrmDTime { get; set; }
    public string? CardNo { get; set; }
    public string? CardType { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
    public List<DealPromoDtlItemReq> Lst_Crd_DealUsePromotionDtl { get; set; } = [];
}
public class DealPromoDtlItemReq
{
    public string? PrProgramCode { get; set; }
    public double QtyPrChTotal { get; set; }
    public string? Remark { get; set; }
}
public class DealPromoUpdateReq
{
    public string? DealUsePrmNo { get; set; }
    public string? DLCPCode { get; set; }
    public string? UsePrmDTime { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}
