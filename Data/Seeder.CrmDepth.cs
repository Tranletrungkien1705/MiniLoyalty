using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Models;
using MiniLoyalty.Services;

namespace MiniLoyalty.Data;

public static partial class Seeder
{
    private static async Task SeedCrmDepthAsync(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var effStart = DateTime.UtcNow.AddDays(-60).ToString("yyyy-MM-dd");
        var expireNextYear = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow);
        var expired15 = DateTime.UtcNow.AddDays(-15).ToString("yyyy-MM-dd");

        // 1. Seed 1 cặp hội viên trùng SĐT + CCCD (HV000019 & HV000020) để phục vụ Duplicate Scanner & Merge
        if (!await db.CrdMembers.AnyAsync(m => m.MemberNo == "HV000019"))
        {
            var dupPair = new List<CrdMemberEntity>
            {
                new()
                {
                    MemberNo = "HV000019", NetworkID = "3253935000", OrgID = "3253935001", DLCodeRegis = "DL001",
                    RegistrationDate = effStart, CustomerCode = "CUS001", ProvinceCode = "01", DistrictCode = "005",
                    MemberName = "Phạm Quốc Bảo", MemberGender = "M", IDCardNo = "001085009999", PhoneNo = "0909998877",
                    DateOfBirth = "1985-06-18", MemAddress = "102 Trần Duy Hưng, Cầu Giấy, Hà Nội",
                    CarNo = "30K-998.77", VIN = "RLHJF202600000019", ModelCode = "NX4-CKD", ModelName = "VinaCore SUV 2.0", TradeMarkCode = "VINACORE",
                    EffDateStart = effStart, EffDateEnd = expireNextYear,
                    PointTotal = 3200, PointBlock = 0, PointAvail = 1200, AmountTotal = 24000000, AmountBlock = 0, AmountAvail = 24000000,
                    QtyVisitTotal = 3, QtyVisitBlock = 0, QtyVisitAvail = 3, PointBegin = 0, PointEnd = 1200, AmountEnd = 24000000,
                    PointCardRank = 3200, AmountCardRank = 24000000, CardTypeUse = "S", CardTypeInit = "S",
                    MemberActiveDate = effStart, FlagExceptionally = "0",
                    MemberStatus = LoyaltyConst.MemberStatus.Approve, RegisStatus = LoyaltyConst.RegisStatus.Finish,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardStatus = LoyaltyConst.CardStatus.Approve,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Offline, PurchaseType = LoyaltyConst.PurchaseType.BuyNew,
                    CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn", LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn",
                    RegisFinishDTimeUTC = nowUtc, RegisFinishBy = "admin@htv.vn", ApproveDTimeUTC = nowUtc, ApproveBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn", Remark = "Hồ sơ chính (đăng ký tại DL001)"
                },
                new()
                {
                    MemberNo = "HV000020", NetworkID = "3253935000", OrgID = "3253935002", DLCodeRegis = "DL002",
                    RegistrationDate = today, CustomerCode = "CUS002", ProvinceCode = "79", DistrictCode = "760",
                    MemberName = "Phạm Quốc Bảo (CN2)", MemberGender = "M", IDCardNo = "001085009999", PhoneNo = "0909998877",
                    DateOfBirth = "1985-06-18", MemAddress = "102 Trần Duy Hưng, Hà Nội",
                    CarNo = "51K-998.88", VIN = "RLHJF202600000020", ModelCode = "SU2ID-CKD", ModelName = "VinaCore CUV", TradeMarkCode = "VINACORE",
                    EffDateStart = today, EffDateEnd = expireNextYear,
                    PointTotal = 1800, PointBlock = 0, PointAvail = 800, AmountTotal = 12000000, AmountBlock = 0, AmountAvail = 12000000,
                    QtyVisitTotal = 1, QtyVisitBlock = 0, QtyVisitAvail = 1, PointBegin = 0, PointEnd = 800, AmountEnd = 12000000,
                    PointCardRank = 1800, AmountCardRank = 12000000, CardTypeUse = "N", CardTypeInit = "N",
                    MemberActiveDate = today, FlagExceptionally = "0", PointVoucher = 500, PointActualVoucher = 500,
                    MemberStatus = LoyaltyConst.MemberStatus.Approve, RegisStatus = LoyaltyConst.RegisStatus.Finish,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardStatus = LoyaltyConst.CardStatus.Approve,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Online, PurchaseType = LoyaltyConst.PurchaseType.BuyAdd,
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    RegisFinishDTimeUTC = nowUtc, RegisFinishBy = "admin@htv.vn", ApproveDTimeUTC = nowUtc, ApproveBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn", Remark = "Hồ sơ đăng ký trùng SĐT & CCCD qua kênh Online"
                }
            };
            db.CrdMembers.AddRange(dupPair);

            foreach (var m in dupPair)
            {
                var cardNo = $"{m.MemberNo}-01";
                db.CrdCards.Add(new CrdCardEntity
                {
                    CardNo = cardNo, NetworkID = m.NetworkID, OrgID = m.OrgID, MemberNo = m.MemberNo,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, RankPolicyCode = "RP2022",
                    EffDateStart = m.EffDateStart, EffDateEnd = m.EffDateEnd,
                    PointTotal = m.PointTotal ?? 0, PointBlock = 0, PointAvail = m.PointAvail ?? 0,
                    AmountTotal = m.AmountTotal ?? 0, AmountBlock = 0, AmountAvail = m.AmountAvail ?? 0,
                    QtyVisitTotal = m.QtyVisitTotal ?? 0, QtyVisitBlock = 0, QtyVisitAvail = m.QtyVisitAvail ?? 0,
                    PointCardRank = m.PointCardRank ?? 0, TotalAmountPeriod = m.AmountTotal ?? 0,
                    CardTypeUse = m.CardTypeUse, CardTypeInit = m.CardTypeInit,
                    CardActiveDate = m.MemberActiveDate, FlagExceptionally = "0",
                    CardStatus = LoyaltyConst.CardStatus.Approve, RankActionType = "NEW",
                    CreateDTimeUTC = nowUtc, CreateBy = m.CreateBy, LUDTimeUTC = nowUtc, LUBy = m.LUBy,
                    ApproveDTimeUTC = nowUtc, ApproveBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn", Remark = m.Remark
                });
            }

            if (!await db.CrdMemberVouchers.AnyAsync(v => v.VoucherNo == "VC-DUP-2026-01"))
            {
                db.CrdMemberVouchers.Add(new CrdMemberVoucherEntity
                {
                    MemberNo = "HV000020", VoucherNo = "VC-DUP-2026-01", NetworkID = "3253935000",
                    PointVCTotal = 500, PointActualVCTotal = 500, PointVCRemain = 500, PointActualVCRemain = 500,
                    PointVCLimit = 500, PointExpireDate = expireNextYear, QtyUseVCLimit = 1, QtyUseVCRemain = 1,
                    FlagActive = "1", VoucherStatus = "AVAILABLE",
                    CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn", LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn"
                });
            }

            if (!await db.CrdMemberVouchers.AnyAsync(v => v.VoucherNo == "VC-EXP-2026-01"))
            {
                db.CrdMemberVouchers.Add(new CrdMemberVoucherEntity
                {
                    MemberNo = "HV000004", VoucherNo = "VC-EXP-2026-01", NetworkID = "3253935000",
                    PointVCTotal = 600, PointActualVCTotal = 600, PointVCRemain = 600, PointActualVCRemain = 600,
                    PointVCLimit = 300, PointExpireDate = expired15, QtyUseVCLimit = 2, QtyUseVCRemain = 2,
                    FlagActive = "1", VoucherStatus = "EXPIRED",
                    CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn", LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn"
                });
            }
            await db.SaveChangesAsync();
        }

        // 2. Seed Weighted Round-Robin Assignment Policies & Advisors
        long vipPolicyId = 0;
        long stdPolicyId = 0;
        if (!await db.AssignmentPolicies.AnyAsync())
        {
            var polVip = new AssignmentPolicy
            {
                Code = "POL-VIP-CSKH",
                Name = "Phân công CSKH Hạng Vàng / Bạch kim (Weighted Round-Robin)",
                Strategy = "WEIGHTED_ROUND_ROBIN",
                Description = "Ưu tiên phân bổ theo trọng số cho chuyên viên cao cấp phụ trách hội viên hạng P/G và khách hàng Doanh nghiệp.",
                IsActive = true,
                CreatedAtUtc = nowUtc,
                UpdatedAtUtc = nowUtc
            };
            var polStd = new AssignmentPolicy
            {
                Code = "POL-STD-3S",
                Name = "Phân công Tư vấn Dịch vụ & Phục hồi No-Show 3S",
                Strategy = "WEIGHTED_ROUND_ROBIN",
                Description = "Xoay vòng cân bằng tải giữa cố vấn dịch vụ các đại lý 3S khi có lịch hẹn hoặc tái kích hoạt voucher hết hạn.",
                IsActive = true,
                CreatedAtUtc = nowUtc,
                UpdatedAtUtc = nowUtc
            };
            db.AssignmentPolicies.AddRange(polVip, polStd);
            await db.SaveChangesAsync();

            vipPolicyId = polVip.Id;
            stdPolicyId = polStd.Id;

            db.AssignmentAdvisors.AddRange(
                new AssignmentAdvisor { PolicyId = vipPolicyId, UserCode = "cskh.minhanh@htv.vn", DisplayName = "Nguyễn Minh Anh", Department = "VIP Care HTV", TierSpecialty = "P,G", DealerCode = "HTV", Weight = 5, MaxActiveLoad = 30, IsAvailable = true, CurrentCount = 2 },
                new AssignmentAdvisor { PolicyId = vipPolicyId, UserCode = "dl001@vinacoredongdo.vn", DisplayName = "Nguyễn Thu Hà (Đông Đô)", Department = "CSKH DL001", TierSpecialty = "P,G,S", DealerCode = "DL001", Weight = 3, MaxActiveLoad = 25, IsAvailable = true, CurrentCount = 1 },
                new AssignmentAdvisor { PolicyId = vipPolicyId, UserCode = "dl002@vinacoregiadinh.vn", DisplayName = "Lê Kim Ngân (Gia Định)", Department = "CSKH DL002", TierSpecialty = "P,G,S", DealerCode = "DL002", Weight = 2, MaxActiveLoad = 25, IsAvailable = true, CurrentCount = 1 },
                new AssignmentAdvisor { PolicyId = stdPolicyId, UserCode = "cskh.hoangnam@htv.vn", DisplayName = "Trần Hoàng Nam", Department = "Tái kích hoạt 3S", TierSpecialty = "S,N,I", DealerCode = "HTV", Weight = 4, MaxActiveLoad = 40, IsAvailable = true, CurrentCount = 3 },
                new AssignmentAdvisor { PolicyId = stdPolicyId, UserCode = "cskh.lanhuong@htv.vn", DisplayName = "Phạm Lan Hương", Department = "Tái kích hoạt 3S", TierSpecialty = "S,N,I", DealerCode = "DL001", Weight = 2, MaxActiveLoad = 35, IsAvailable = true, CurrentCount = 1 }
            );
            await db.SaveChangesAsync();
        }
        else
        {
            vipPolicyId = await db.AssignmentPolicies.OrderBy(p => p.Id).Select(p => p.Id).FirstOrDefaultAsync();
            stdPolicyId = await db.AssignmentPolicies.OrderByDescending(p => p.Id).Select(p => p.Id).FirstOrDefaultAsync();
        }

        // 3. Seed Pre-Qualification Tier Routing Forms
        if (!await db.RoutingForms.AnyAsync())
        {
            var vipRules = new[]
            {
                new RoutingRuleSpec("Hội viên Bạch kim (P) / >= 3.000 điểm", ["P"], 3000, null, null, null, "PLATINUM_VIP", "HIGH", vipPolicyId),
                new RoutingRuleSpec("Hội viên Vàng (G) / >= 1.500 điểm", ["G"], 1500, null, null, null, "GOLD_PRIORITY", "HIGH", vipPolicyId),
                new RoutingRuleSpec("Hội viên Bạc & Xe mới (S/N)", ["S", "N"], 0, null, null, null, "SILVER_STANDARD", "MEDIUM", stdPolicyId)
            };
            var reengageRules = new[]
            {
                new RoutingRuleSpec("Khôi phục No-Show VIP (P/G)", ["P", "G"], 0, null, null, "NOSHOW", "VIP_RECOVERY", "HIGH", vipPolicyId),
                new RoutingRuleSpec("Tái kích hoạt Voucher hết hạn", null, 0, null, null, "VOUCHER_EXPIRED", "VOUCHER_REENGAGE", "MEDIUM", stdPolicyId)
            };

            db.RoutingForms.AddRange(
                new RoutingForm
                {
                    Code = "RF-TIER-3S",
                    Name = "Biểu mẫu Tiền thẩm định & Định tuyến theo Hạng thẻ",
                    Description = "Tự động phân loại hội viên theo hạng thẻ I/N/S/G/P & điểm khả dụng trước khi điều phối Round-Robin.",
                    DefaultPolicyId = stdPolicyId,
                    RulesJson = JsonSerializer.Serialize(vipRules),
                    IsActive = true,
                    CreatedBy = "admin@htv.vn",
                    CreatedAtUtc = nowUtc,
                    UpdatedAtUtc = nowUtc
                },
                new RoutingForm
                {
                    Code = "RF-RECOVERY",
                    Name = "Biểu mẫu Định tuyến Phục hồi No-Show & Voucher hết hạn",
                    Description = "Ưu tiên điều phối cố vấn cấp cao nếu khách VIP vắng mặt lịch bảo dưỡng hoặc có voucher giá trị cao sắp hết hạn.",
                    DefaultPolicyId = stdPolicyId,
                    RulesJson = JsonSerializer.Serialize(reengageRules),
                    IsActive = true,
                    CreatedBy = "admin@htv.vn",
                    CreatedAtUtc = nowUtc,
                    UpdatedAtUtc = nowUtc
                }
            );
            await db.SaveChangesAsync();
        }

        // 4. Seed Assignment Queue & Re-engagement / No-Show Recovery Sequences
        if (!await db.AssignmentQueueItems.AnyAsync())
        {
            db.AssignmentQueueItems.AddRange(
                new AssignmentQueueItem
                {
                    TicketCode = "ASG-2026-0001", PolicyId = vipPolicyId, FormId = 1,
                    MemberNo = "HV000001", MemberName = "Nguyễn Văn An", PhoneNo = "0901111111",
                    CardTypeUse = "P", QualificationTier = "PLATINUM_VIP", Priority = "HIGH",
                    AdvisorUserCode = "cskh.minhanh@htv.vn", AdvisorName = "Nguyễn Minh Anh",
                    Reason = "Chăm sóc gia hạn hạng Bạch kim & đặt lịch bảo dưỡng 40.000km",
                    Status = "ASSIGNED", ScheduledAtUtc = nowUtc, CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc
                },
                new AssignmentQueueItem
                {
                    TicketCode = "ASG-2026-0002", PolicyId = vipPolicyId, FormId = 1,
                    MemberNo = "HV000007", MemberName = "Hoàng Quốc Việt", PhoneNo = "0907777777",
                    CardTypeUse = "G", QualificationTier = "GOLD_PRIORITY", Priority = "HIGH",
                    AdvisorUserCode = "dl001@vinacoredongdo.vn", AdvisorName = "Nguyễn Thu Hà (Đông Đô)",
                    Reason = "Tư vấn nâng hạng Bạch kim kỳ mới",
                    Status = "IN_PROGRESS", ScheduledAtUtc = nowUtc, CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.ReengagementSequences.AnyAsync())
        {
            db.ReengagementSequences.AddRange(
                new ReengagementSequence
                {
                    Code = "BK-2026-0101", Kind = "BOOKING_NOSHOW",
                    MemberNo = "HV000002", MemberName = "Trần Thị Bình", PhoneNo = "0902222222", CardTypeUse = "G",
                    ReferenceCode = "APPT-DL001-881", DealerCode = "DL001",
                    ScheduledAtUtc = DateTime.UtcNow.AddHours(3).ToString("yyyy-MM-dd HH:mm:ss"),
                    Status = "SCHEDULED", RecoveryStep = 0, RecoveryChannel = "ZALO_OA",
                    BonusPointsOffered = 200, AssignedAdvisor = "dl001@vinacoredongdo.vn",
                    Notes = "Lịch hẹn bảo dưỡng định kỳ 20.000km tại VinaCore Đông Đô",
                    CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc
                },
                new ReengagementSequence
                {
                    Code = "BK-2026-0102", Kind = "BOOKING_NOSHOW",
                    MemberNo = "HV000003", MemberName = "Lê Hoàng Cường", PhoneNo = "0903333333", CardTypeUse = "S",
                    ReferenceCode = "APPT-DL002-552", DealerCode = "DL002",
                    ScheduledAtUtc = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd HH:mm:ss"),
                    Status = "RECOVERY_QUEUED", RecoveryStep = 1, RecoveryChannel = "ZALO_OA",
                    BonusPointsOffered = 200, AssignedAdvisor = "cskh.hoangnam@htv.vn",
                    NextActionAtUtc = DateTime.UtcNow.AddHours(2).ToString("yyyy-MM-dd HH:mm:ss"),
                    LastAttemptAtUtc = nowUtc,
                    Notes = "Khách lỡ lịch hẹn bảo dưỡng — đang chạy chuỗi phục hồi bước 1 (+200 điểm tái hẹn).",
                    CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc
                },
                new ReengagementSequence
                {
                    Code = "RE-VC-2026-01", Kind = "EXPIRED_VOUCHER",
                    MemberNo = "HV000004", MemberName = "Phạm Thu Dung", PhoneNo = "0904444444", CardTypeUse = "N",
                    ReferenceCode = "VC-EXP-2026-01", DealerCode = "DL002",
                    ScheduledAtUtc = expired15,
                    Status = "RECOVERY_QUEUED", RecoveryStep = 1, RecoveryChannel = "CALL_ADVISOR",
                    BonusPointsOffered = 150, AssignedAdvisor = "cskh.lanhuong@htv.vn",
                    NextActionAtUtc = DateTime.UtcNow.AddHours(5).ToString("yyyy-MM-dd HH:mm:ss"),
                    Notes = "Voucher VC-EXP-2026-01 (600 điểm) hết hạn — đề xuất gia hạn 14 ngày kèm 150 điểm tri ân.",
                    CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc
                }
            );
            await db.SaveChangesAsync();
        }

        // 5. Seed Saved Views / Member Segments
        if (!await db.SavedViews.AnyAsync())
        {
            db.SavedViews.AddRange(
                new SavedView
                {
                    Id = "seg-vip-gp", AppCode = "miniloyalty", ScreenKey = "crd-members",
                    Name = "VIP Vàng / Bạch kim", Description = "Hội viên hạng Gold (G) và Platinum (P)",
                    FiltersJson = "{\"CardTypeUse\":\"G,P\"}", IsPinned = true, IsShared = true, SegmentKind = "PRESET",
                    CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc
                },
                new SavedView
                {
                    Id = "seg-pending-2step", AppCode = "miniloyalty", ScreenKey = "crd-members",
                    Name = "Chờ duyệt cấp Đại lý/HTV", Description = "Hồ sơ đang ở bước PENDING/APPROVE1/APPROVE2",
                    FiltersJson = "{\"RegisStatus\":\"PENDING\"}", IsPinned = true, IsShared = true, SegmentKind = "PRESET",
                    CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc
                },
                new SavedView
                {
                    Id = "seg-online", AppCode = "miniloyalty", ScreenKey = "crd-members",
                    Name = "Đăng ký Trực tuyến", Description = "Hội viên mở thẻ qua kênh Online",
                    FiltersJson = "{\"SourceRegisType\":\"ON\"}", IsPinned = false, IsShared = true, SegmentKind = "PRESET",
                    CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc
                },
                new SavedView
                {
                    Id = "seg-exception", AppCode = "miniloyalty", ScreenKey = "crd-members",
                    Name = "Hội viên Đặc cách", Description = "Thẻ cấp vượt hạng thực (FlagExceptionally=1)",
                    FiltersJson = "{\"onlyException\":true}", IsPinned = false, IsShared = true, SegmentKind = "PRESET",
                    CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc
                },
                new SavedView
                {
                    Id = "seg-high-points", AppCode = "miniloyalty", ScreenKey = "crd-members",
                    Name = "Điểm khả dụng >= 1.500", Description = "Nhóm hội viên sẵn sàng đổi quà / sử dụng ưu đãi",
                    FiltersJson = "{\"MinPointAvail\":1500}", IsPinned = true, IsShared = true, SegmentKind = "PRESET",
                    CreatedAtUtc = nowUtc, UpdatedAtUtc = nowUtc
                }
            );
            await db.SaveChangesAsync();
        }
    }
}
