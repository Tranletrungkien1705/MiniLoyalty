using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using Xunit;

namespace MiniLoyalty.Tests;

/// <summary>
/// Unit tests thật cho toàn bộ Wave 1 audit fixes (Crd_Member, Mst_NNT)
/// và Wave 2 (Crd_Card, Crd_CardTransaction, Crd_CardRank).
/// </summary>
public class Wave1And2PortTests
{
    private static async Task<(AppDbContext db, SqliteConnection conn)> NewDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, conn);
    }

    private static (int Status, JsonElement Body) ReadResult(IActionResult res)
    {
        int status = 200;
        object? val = null;
        switch (res)
        {
            case OkObjectResult ok: status = ok.StatusCode ?? 200; val = ok.Value; break;
            case BadRequestObjectResult bad: status = bad.StatusCode ?? 400; val = bad.Value; break;
            case NotFoundObjectResult nf: status = nf.StatusCode ?? 404; val = nf.Value; break;
            case ObjectResult obj: status = obj.StatusCode ?? 500; val = obj.Value; break;
        }
        var json = JsonSerializer.Serialize(val);
        return (status, JsonDocument.Parse(json).RootElement);
    }

    // =========================================================================
    // WAVE 1 AUDIT FIX TESTS
    // =========================================================================

    [Fact]
    public void StdDateEndMonthOfNextYear_MatchesSourceFormula()
    {
        Assert.Equal("2027-08-31", LoyaltyConst.StdDateEndMonthOfNextYear(new DateTime(2026, 8, 15)));
        Assert.Equal("2026-01-31", LoyaltyConst.StdDateEndMonthOfNextYear(new DateTime(2025, 1, 10)));
    }

    [Fact]
    public async Task Wave1_PointIntroCreditsIntroducer_PointVoucherSeparated()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdMemberController(db);
            var introBefore = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000007");
            var introCardBefore = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == "HV000007-01");

            var res = await ctrl.SaveAndApprove(new CrdMemberSaveReq
            {
                MemberName = "Nguyễn Văn Mới",
                PhoneNo = "0911222333",
                IDCardNo = "001099111222",
                CarNo = "30Z-123.45",
                VIN = "RLHJF202600000101", // đủ 17 ký tự
                DLCodeRegis = "DL001",
                CardTypeUse = "N",
                CardTypeInit = "N",
                MemberNoIntro = "HV000007",
                PointIntro = 500,
                PointBuyCar = 1000,
                PointVoucherNewCar = 700
            });
            var (st, body) = ReadResult(res);
            Assert.Equal(200, st);
            var newMemberNo = body.GetProperty("Data").GetProperty("Crd_Member").GetProperty("MemberNo").GetString()!;

            // Hội viên mới: chỉ nhận PointBuyCar (1000), Voucher tách riêng (700) — KHÔNG nhận PointIntro (500)
            var newM = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == newMemberNo);
            Assert.Equal(1000, newM.PointTotal);
            Assert.Equal(1000, newM.PointAvail);
            Assert.Equal(1000, newM.PointEnd);
            Assert.Equal(700, newM.PointVoucher);

            // Người giới thiệu HV000007: được cộng +500 vào PointTotal/PointAvail/PointEnd & thẻ active
            var introAfter = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000007");
            var introCardAfter = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == "HV000007-01");
            Assert.Equal((introBefore.PointTotal ?? 0) + 500, introAfter.PointTotal);
            Assert.Equal((introBefore.PointAvail ?? 0) + 500, introAfter.PointAvail);
            Assert.Equal((introBefore.PointEnd ?? 0) + 500, introAfter.PointEnd);
            Assert.Equal((introCardBefore.PointAvail ?? 0) + 500, introCardAfter.PointAvail);

            var introTx = await db.CrdCardTransactions.AsNoTracking()
                .FirstOrDefaultAsync(t => t.DealPointType == LoyaltyConst.DealPointType.Introduction && t.RefNo == $"INTRO-{newMemberNo}");
            Assert.NotNull(introTx);
            Assert.Equal("HV000007", introTx!.MemberNo);
            Assert.Equal("HV000007-01", introTx.CardNo);
        }
    }

    [Fact]
    public async Task Wave1_SaveGuards_Vin17_MemberFilePath_PendingUpsert()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdMemberController(db);

            // 1. VIN != 17 ký tự
            var badVin = ReadResult(await ctrl.Save(new CrdMemberSaveReq
            {
                MemberName = "Test", PhoneNo = "0909111222", CarNo = "30A-999.01", VIN = "SHORTVIN"
            }));
            Assert.Equal(400, badVin.Status);
            Assert.Equal(LoyaltyErrors.Crd_Member_SaveX_InvalidVIN, badVin.Body.GetProperty("ErrorCode").GetString());

            // 2. Đặc cách thiếu MemberFilePath
            var badFile = ReadResult(await ctrl.Save(new CrdMemberSaveReq
            {
                MemberName = "Test", PhoneNo = "0909111222", CarNo = "30A-999.01", VIN = "RLHJF202600000102",
                CardTypeUse = "P", CardTypeInit = "N", Remark = "Đặc cách", MemberFilePath = null
            }));
            Assert.Equal(400, badFile.Status);
            Assert.Equal(LoyaltyErrors.Crd_Member_SaveX_MemberFilePathNotAllowNull, badFile.Body.GetProperty("ErrorCode").GetString());

            // 3. Upsert khi PENDING giữ nguyên CreateDTimeUTC/CreateBy
            var first = ReadResult(await ctrl.Save(new CrdMemberSaveReq
            {
                MemberNo = "HV900001", MemberName = "Draft 1", PhoneNo = "0909111222", CarNo = "30A-999.02",
                VIN = "RLHJF202600000103", Actor = "creator@htv.vn"
            }));
            Assert.Equal(200, first.Status);
            var createdAt = (await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV900001")).CreateDTimeUTC;

            var upsert = ReadResult(await ctrl.Save(new CrdMemberSaveReq
            {
                MemberNo = "HV900001", MemberName = "Draft 2 Updated", PhoneNo = "0909111222", CarNo = "30A-999.02",
                VIN = "RLHJF202600000103", Actor = "editor@htv.vn"
            }));
            Assert.Equal(200, upsert.Status);
            var updated = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV900001");
            Assert.Equal("Draft 2 Updated", updated.MemberName);
            Assert.Equal(createdAt, updated.CreateDTimeUTC);
            Assert.Equal("creator@htv.vn", updated.CreateBy);
        }
    }

    [Fact]
    public async Task Wave1_BuyUsedDeactivatesOldByVin_AndDmsExchangeRenamesOldCarNo()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdMemberController(db);

            // 1. BUYUSED theo VIN của HV000008 -> InActive HV000008 & hủy thẻ HV000008-01
            var buyUsed = ReadResult(await ctrl.SaveAndApprove(new CrdMemberSaveReq
            {
                MemberName = "Chủ Mới Mua Lại Xe", PhoneNo = "0981111222", IDCardNo = "001085999000",
                CarNo = "51K-888.99", VIN = "RLHJF100000000008",
                DLCodeRegis = "DL002", PurchaseType = "BUYUSED", CardTypeUse = "N", CardTypeInit = "N"
            }));
            Assert.Equal(200, buyUsed.Status);
            var old08 = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000008");
            var oldCard08 = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == "HV000008-01");
            Assert.Equal(LoyaltyConst.MemberStatus.Cancel, old08.MemberStatus);
            Assert.Equal(LoyaltyConst.CardStatus.Cancel, oldCard08.CardStatus);

            // 2. AddAndApprByDMS: trùng cả 3 (CCCD + BSX + VIN) -> ExistCarInfo
            var dupAll3 = ReadResult(await ctrl.AddAndApprByDMS(new CrdMemberDmsAddReq
            {
                DLCodeRegis = "DL001", MemberActiveDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                IDCardNo = "001089007777", CarNo = "30L-777.77", VIN = "RLHJF100000000007",
                MemberName = "Hoàng Quốc Việt", PhoneNo = "0907777777"
            }));
            Assert.Equal(400, dupAll3.Status);
            Assert.Equal(LoyaltyErrors.Crd_Member_AddAndApprByDMSX_ExistCarInfo, dupAll3.Body.GetProperty("ErrorCode").GetString());

            // 3. AddAndApprByDMS: trùng BSX (30L-777.77) nhưng VIN mới -> EXCHANGE + đổi CarNo cũ = DLCodeRegis + VIN + kế thừa hạng G
            var exchange = ReadResult(await ctrl.AddAndApprByDMS(new CrdMemberDmsAddReq
            {
                DLCodeRegis = "DL001", MemberActiveDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                IDCardNo = "001089007777", CarNo = "30L-777.77", VIN = "RLHJF202699999999",
                MemberName = "Hoàng Quốc Việt", PhoneNo = "0907777777"
            }));
            Assert.Equal(200, exchange.Status);
            Assert.Equal(LoyaltyConst.PurchaseType.Exchange, exchange.Body.GetProperty("AutoPurchaseType").GetString());
            Assert.Equal("G", exchange.Body.GetProperty("InheritedCardType").GetString());

            var old07 = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000007");
            Assert.Equal("DL001RLHJF100000000007", old07.CarNo);
        }
    }

    [Fact]
    public async Task Wave1_MstNnt_Guards_Hierarchy_AndExactMstFilter()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstNNTController(db);

            // Guard Update thiếu NNTAddress -> InvalidNNTAddress
            var badAddr = ReadResult(await ctrl.Update(new MstNntSaveReq { MST = "0100100001-001", NNTAddress = "" }));
            Assert.Equal(400, badAddr.Status);
            Assert.Equal(LoyaltyErrors.Mst_NNT_Update_InvalidNNTAddress, badAddr.Body.GetProperty("ErrorCode").GetString());

            // Guard ChildRegistry thiếu PresentBy -> InvalidPresentBy
            var badChild = ReadResult(await ctrl.ChildRegistry(new MstNntSaveReq
            {
                MST = "0100100001-099", MSTParent = "0100100001", NNTFullName = "Child Co",
                NNTAddress = "HN", PresentBy = "", ContactEmail = "a@b.vn"
            }));
            Assert.Equal(400, badChild.Status);
            Assert.Equal(LoyaltyErrors.Mst_NNT_Create_InvalidPresentBy, badChild.Body.GetProperty("ErrorCode").GetString());

            // Tạo child hợp lệ -> tự tính MSTBUCode & MSTLevel
            var okChild = ReadResult(await ctrl.ChildRegistry(new MstNntSaveReq
            {
                MST = "0100100001-099", MSTParent = "0100100001", NNTFullName = "Hyundai Child 99",
                NNTAddress = "Hà Nội", PresentBy = "Nguyễn A", NNTPosition = "GĐ",
                ContactName = "Chị B", ContactPhone = "0901234567", ContactEmail = "child99@htv.vn"
            }));
            Assert.Equal(200, okChild.Status);
            var childData = okChild.Body.GetProperty("Data");
            Assert.Equal("ALL.0100100001.0100100001-099", childData.GetProperty("MSTBUCode").GetString());
            Assert.Equal(3, childData.GetProperty("MSTLevel").GetInt32());

            // Exact MST filter: MST="0100100001" chỉ trả đúng 1 dòng (không dính -001, -002...)
            var exactRes = ReadResult(await ctrl.Get(new MstNntSearchReq { MST = "0100100001" }));
            Assert.Equal(200, exactRes.Status);
            Assert.Equal(1, exactRes.Body.GetProperty("MyCount").GetInt32());
        }
    }

    // =========================================================================
    // WAVE 2 TESTS: Crd_Card, Crd_CardTransaction, Crd_CardRank
    // =========================================================================

    [Fact]
    public async Task Wave2_CrdCard_GetDetailNew_Guards_And_PartialUpdatePreservesCols()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdCardController(db);

            // Empty CardNo -> invalid_CardNo
            var emptyCard = ReadResult(await ctrl.GetDetailMemberNew("HV000008", ""));
            Assert.Equal(400, emptyCard.Status);
            Assert.Equal(LoyaltyErrors.Crd_Card_InvalidCardNo, emptyCard.Body.GetProperty("ErrorCode").GetString());

            // Thẻ hết hạn (HV000001-01 có EffDateEnd=2026-01-31) -> InvalidEffDateEndBeforeSysDate
            var expired = ReadResult(await ctrl.GetDetailMemberNew("HV000001", "HV000001-01"));
            Assert.Equal(400, expired.Status);
            Assert.Equal(LoyaltyErrors.Crd_Card_CheckDB_InvalidEffDateEndBeforeSysDate, expired.Body.GetProperty("ErrorCode").GetString());

            // Thẻ active HV000008-01 (Hạng S, 2000 điểm XH >= PointUpBegin 1500, 2 lượt < QtyVisitUpBegin 3 -> thiếu 1 lượt, 0đ)
            var okCalc = ReadResult(await ctrl.GetDetailMemberNew("HV000008", "HV000008-01"));
            Assert.Equal(200, okCalc.Status);
            var cardDto = okCalc.Body.GetProperty("Data").GetProperty("Crd_Card");
            Assert.Equal(0, cardDto.GetProperty("RevenueMiss").GetDouble());
            Assert.Equal(1, cardDto.GetProperty("QtyVisitMiss").GetDouble());

            // Partial Update chỉ đổi Remark -> PointTotal, PointAvail, CardTypeUse cũ giữ nguyên
            var before = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == "HV000008-01");
            var upd = ReadResult(await ctrl.Update(new CrdCardSaveReq { CardNo = "HV000008-01", Remark = "Updated Note" }));
            Assert.Equal(200, upd.Status);
            var after = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == "HV000008-01");
            Assert.Equal("Updated Note", after.Remark);
            Assert.Equal(before.PointTotal, after.PointTotal);
            Assert.Equal(before.PointAvail, after.PointAvail);
            Assert.Equal(before.CardTypeUse, after.CardTypeUse);
        }
    }

    [Fact]
    public async Task Wave2_CrdCard_RequestAndApproveException_Lifecycle()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdCardController(db);

            // Guard thiếu danh sách đại lý -> CardDealerUseExceptionTblInvalid
            var badEx = ReadResult(await ctrl.RequestException(new CrdCardRequestExceptionReq
            {
                CardNo = "HV000008-01", CardTypeUse = "P", DealerUseExceptions = []
            }));
            Assert.Equal(400, badEx.Status);
            Assert.Equal(LoyaltyErrors.Crd_Card_RequestException_CardDealerUseExceptionTblInvalid, badEx.Body.GetProperty("ErrorCode").GetString());

            // Gửi yêu cầu đặc cách hợp lệ -> tạo thẻ PENDING mới + Crd_CardDealerUseException
            var reqOk = ReadResult(await ctrl.RequestException(new CrdCardRequestExceptionReq
            {
                CardNo = "HV000008-01", CardTypeUse = "P", DLCodeExceptionally = "DL002",
                DealerUseExceptions = ["DL001", "DL002"], Remark = "VIP"
            }));
            Assert.Equal(200, reqOk.Status);
            var newCardNo = reqOk.Body.GetProperty("NewCardNo").GetString()!;

            // Chặn tạo trùng yêu cầu đang PENDING
            var dupReq = ReadResult(await ctrl.RequestException(new CrdCardRequestExceptionReq
            {
                CardNo = "HV000008-01", CardTypeUse = "P", DealerUseExceptions = ["DL002"]
            }));
            Assert.Equal(400, dupReq.Status);
            Assert.Equal(LoyaltyErrors.Crd_Card_RequestException_ExistedCardNoException, dupReq.Body.GetProperty("ErrorCode").GetString());

            // Duyệt đặc cách -> hủy thẻ cũ HV000008-01, kích hoạt thẻ mới, cập nhật Crd_Member
            var apprOk = ReadResult(await ctrl.ApprException(new CrdCardActionReq { CardNo = newCardNo }));
            Assert.Equal(200, apprOk.Status);
            var oldCard = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == "HV000008-01");
            var newCard = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == newCardNo);
            var member = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000008");
            Assert.Equal(LoyaltyConst.CardStatus.Cancel, oldCard.CardStatus);
            Assert.Equal(LoyaltyConst.CardStatus.Approve, newCard.CardStatus);
            Assert.Equal("P", member.CardTypeUse);
            Assert.Equal("1", member.FlagExceptionally);
        }
    }

    [Fact]
    public async Task Wave2_CrdCardTransaction_EarnConvert_RedeemGuard_PromoFilter()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdCardTransactionController(db);
            var cardBefore = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == "HV000008-01");

            // 1. Tích điểm từ AmountChTotal = 2.000.000 VNĐ -> quy đổi 2.000 điểm & cộng vào số dư
            var earn = ReadResult(await ctrl.Create(new CrdCardTxCreateReq
            {
                CardNo = "HV000008-01", DealPointType = "POINTINCREASE", AmountChTotal = 2_000_000, DLCode = "DL002"
            }));
            Assert.Equal(200, earn.Status);
            Assert.Equal((cardBefore.PointAvail ?? 0) + 2000, earn.Body.GetProperty("Data").GetProperty("CardPointAvail").GetDouble());
            Assert.Equal((cardBefore.PointCardRank ?? 0) + 2000, earn.Body.GetProperty("Data").GetProperty("CardPointCardRank").GetDouble());

            // 2. Tiêu điểm vượt số dư -> InsufficientPoint
            var overUse = ReadResult(await ctrl.Create(new CrdCardTxCreateReq
            {
                CardNo = "HV000008-01", DealPointType = "POINTUSE", PointRef = 999_999
            }));
            Assert.Equal(400, overUse.Status);
            Assert.Equal(LoyaltyErrors.Crd_CardTransaction_InsufficientPoint, overUse.Body.GetProperty("ErrorCode").GetString());

            // 3. Tiêu điểm hợp lệ (500 điểm) -> trừ đúng 500
            var okUse = ReadResult(await ctrl.Create(new CrdCardTxCreateReq
            {
                CardNo = "HV000008-01", DealPointType = "POINTUSE", PointRef = 500
            }));
            Assert.Equal(200, okUse.Status);
            Assert.Equal((cardBefore.PointAvail ?? 0) + 1500, okUse.Body.GetProperty("Data").GetProperty("CardPointAvail").GetDouble());

            // 4. SearchDetailCrdDealUsePromotion chỉ trả PRPROGRAM
            var promo = ReadResult(await ctrl.SearchDetailCrdDealUsePromotion());
            Assert.Equal(200, promo.Status);
            var list = promo.Body.GetProperty("Data").GetProperty("DataList");
            Assert.True(list.GetArrayLength() >= 1);
            foreach (var item in list.EnumerateArray())
                Assert.Equal(LoyaltyConst.DealPointType.PrProgram, item.GetProperty("DealPointType").GetString());
        }
    }

    [Fact]
    public async Task Wave2_CrdCardRank_Rules20260810_Keep_Down_Up_Snapshot()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new CrdCardRankController(db);
            var policies = await db.MstRankPolicies.AsNoTracking().ToListAsync();

            // 1. Luật 20260810: Hạng N không duy trì -> hết kỳ xuống I (HV000004-01 đang hạng N, 700đ, 1 lượt, EffDateEnd=2026-07-31)
            var cardN = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == "HV000004-01");
            var memN = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000004");
            var evalN = CrdCardRankController.EvaluateCardRank(cardN, memN, policies);
            Assert.Equal("I", evalN.CardTypeUseExpect);
            Assert.Equal("DOWN", evalN.RankActionType);

            // 2. Luật 20260810: P có 700đ, 1 lượt (không đủ G-keep=1500,3; đủ S-keep=500,1) -> tụt thẳng xuống S (bỏ qua N)
            var cardP = new CrdCardEntity { CardNo = "TEST-P", CardTypeUse = "P", CardTypeInit = "P" };
            var memP = new CrdMemberEntity { PointCardRank = 700, QtyVisitAvail = 1 };
            var evalP = CrdCardRankController.EvaluateCardRank(cardP, memP, policies);
            Assert.Equal("S", evalP.CardTypeUseExpect);
            Assert.Equal("DOWN", evalP.RankActionType);

            // 3. Guard: Thẻ chưa hết kỳ (HV000007-01 EffDateEnd=nextYearEnd) không cho ApproveRankKeep
            var earlyKeep = ReadResult(await ctrl.ApproveRankKeep(new CrdCardRankApproveReq { CardNo = "HV000007-01" }));
            Assert.Equal(400, earlyKeep.Status);
            Assert.Equal(LoyaltyErrors.Crd_Card_RankKeep_Input_InvalidIEffDateEndBeforeSysDate, earlyKeep.Body.GetProperty("ErrorCode").GetString());

            // 4. Thực thi ApproveRankDown trên HV000004-01 (N -> I) -> sinh Crd_CardRank + Before/After + thẻ mới I APPROVE
            var downOk = ReadResult(await ctrl.ApproveRankDown(new CrdCardRankApproveReq { CardNo = "HV000004-01" }));
            Assert.Equal(200, downOk.Status);
            var old04 = await db.CrdCards.AsNoTracking().FirstAsync(c => c.CardNo == "HV000004-01");
            var mem04 = await db.CrdMembers.AsNoTracking().FirstAsync(m => m.MemberNo == "HV000004");
            Assert.Equal(LoyaltyConst.CardStatus.Cancel, old04.CardStatus);
            Assert.Equal("I", mem04.CardTypeUse);
            Assert.Equal(LoyaltyConst.CardSourceCode.Down, mem04.CardSourceCode);

            // 5. Thực thi ApproveRankUp trên HV000007-01 (G -> P: có 6500đ >= 5000 & 4 lượt >= 4)
            var upOk = ReadResult(await ctrl.ApproveRankUp(new CrdCardRankApproveReq { CardNo = "HV000007-01" }));
            Assert.Equal(200, upOk.Status);
            Assert.Equal("P", upOk.Body.GetProperty("NewCardType").GetString());

            // 6. SearchForMember trả về lịch sử Crd_CardRank + Before + After cho HV000004
            var hist = ReadResult(await ctrl.SearchForMember(new CrdCardRankMemberSearchReq { MemberNo = "HV000004" }));
            Assert.Equal(200, hist.Status);
            Assert.True(hist.Body.GetProperty("Data").GetProperty("Lst_Crd_CardRank").GetArrayLength() >= 1);
            Assert.True(hist.Body.GetProperty("Data").GetProperty("Lst_Crd_CardBefore").GetArrayLength() >= 1);
            Assert.True(hist.Body.GetProperty("Data").GetProperty("Lst_Crd_CardAfter").GetArrayLength() >= 1);
        }
    }
}
