using System.Data;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using MiniLoyalty.Models;
using MiniLoyalty.Services;

namespace MiniLoyalty.Data;

public static partial class Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await VinaCore.Data.VinaEfSchemaHealer.EnsureSchemaAsync(db);
        await MigratePostgresAsync(db);   // DB cloud cũ: thêm Orgs + cột OrgId nếu thiếu
        await EnsurePortedTablesAsync(db); // Bẫy #28: tạo bảng/thêm cột mới idempotent cho cả SQLite lẫn Postgres

        // Org mặc định (tenant cho dữ liệu seed + UI không kèm ApiKey).
        if (!await db.Orgs.AnyAsync(o => o.Id == TenantContext.DefaultOrgId))
        {
            db.Orgs.Add(new Org { Id = TenantContext.DefaultOrgId, Name = "Demo Loyalty", ApiKey = TenantContext.DefaultApiKey });
            await db.SaveChangesAsync();
        }

        if (!await db.RankTiers.AnyAsync())
        {
            db.RankTiers.AddRange(
                new RankTier { Name = "Thành viên", MinLifetimePoints = 0, DiscountPercent = 0, ColorHex = "#94a3b8", SortOrder = 0 },
                new RankTier { Name = "Bạc", MinLifetimePoints = 500, DiscountPercent = 3, ColorHex = "#9ca3af", SortOrder = 1 },
                new RankTier { Name = "Vàng", MinLifetimePoints = 2000, DiscountPercent = 5, ColorHex = "#f59e0b", SortOrder = 2 },
                new RankTier { Name = "Bạch kim", MinLifetimePoints = 5000, DiscountPercent = 8, ColorHex = "#6366f1", SortOrder = 3 },
                new RankTier { Name = "Kim cương", MinLifetimePoints = 10000, DiscountPercent = 10, ColorHex = "#06b6d4", SortOrder = 4 });
            await db.SaveChangesAsync();
        }
        if (!await db.Rewards.AnyAsync())
        {
            db.Rewards.AddRange(
                new Reward { Name = "Voucher giảm 50.000đ", PointCost = 500, Description = "Áp dụng đơn từ 300.000đ" },
                new Reward { Name = "Voucher giảm 100.000đ", PointCost = 900, Description = "Áp dụng đơn từ 500.000đ" },
                new Reward { Name = "Freeship toàn quốc", PointCost = 300, Description = "Miễn phí vận chuyển 1 đơn" },
                new Reward { Name = "Quà sinh nhật đặc biệt", PointCost = 1500, Description = "Set quà tặng thành viên VIP", Stock = 20 });
            await db.SaveChangesAsync();
        }
        if (!await db.Members.AnyAsync())
        {
            var tiers = await db.RankTiers.OrderBy(t => t.SortOrder).ToListAsync();
            RankTier Rank(int lp) => tiers.Last(t => lp >= t.MinLifetimePoints);
            int n = 0;
            Member M(string name, string phone, int lp, int bal)
            {
                n++;
                var r = Rank(lp);
                return new Member
                {
                    Code = $"HV{DateTime.Now:yy}{n:D5}", Name = name, Phone = phone, Points = bal, LifetimePoints = lp,
                    RankTierId = r.Id, JoinedAt = DateTime.Now.AddMonths(-n * 2),
                    Dob = new DateTime(1990 + n, ((n * 3) % 12) + 1, ((n * 5) % 27) + 1),
                    Transactions = [ new PointTransaction { Type = PointTxType.Adjust, Points = lp, BalanceAfter = bal, Note = "Số dư đầu kỳ", CreatedAt = DateTime.Now.AddMonths(-n * 2) } ]
                };
            }
            db.Members.AddRange(
                M("Nguyễn Văn An", "0901111111", 12500, 3200),
                M("Trần Thị Bình", "0902222222", 6200, 1800),
                M("Lê Hoàng Cường", "0903333333", 2400, 900),
                M("Phạm Thu Dung", "0904444444", 700, 350),
                M("Vũ Minh Đức", "0905555555", 120, 120)
            );
            await db.SaveChangesAsync();
        }

        await SeedWave1Async(db);
        await SeedWave2Async(db);
        await SeedWave3Async(db);
        await SeedWave4Async(db);
        await SeedWave5Async(db);
        await SeedWave6Async(db);
        await SeedWave7Async(db);
        await SeedWave8Async(db);
        await SeedWave9Async(db);
        await SeedWave10Async(db);
        await SeedWave11Async(db);
        await SeedWave12Async(db);
        await SeedWave13Async(db);
        await SeedWave14Async(db);
        await SeedWave15MissingMastersAsync(db);
        await UpsertGlobalAdminsAsync(db);
        await SeedEnterpriseRichDataAsync(db);
        await SeedCrmDepthAsync(db);
    }

    private static readonly Type[] PortedEntityTypes =
    [
        typeof(CrdMemberEntity),
        typeof(CrdCardEntity),
        typeof(CrdCardTransactionEntity),
        typeof(MapQueryDealerMemberEntity),
        typeof(MstNntEntity),
        typeof(MstRankPolicyEntity),
        typeof(CrdCardRankEntity),
        typeof(CrdCardBeforeEntity),
        typeof(CrdCardAfterEntity),
        typeof(CrdCardDealerUseExceptionEntity),
        // Wave 3
        typeof(CrdMemberVoucherEntity),
        typeof(CrdMemberVoucherTransactionEntity),
        typeof(RptPeMemberVoucherDeCreaseInstEntity),
        typeof(MstPromotionProgramEntity),
        typeof(MstPromotionProgramDtlEntity),
        typeof(MstPromotionProgramSpecEntity),
        typeof(CrdDealUsePromotionEntity),
        typeof(CrdDealUsePromotionDtlEntity),
        typeof(OsInosPackageEntity),
        typeof(OsInosOrgEntity),
        typeof(OsInosOrgLicenseEntity),
        typeof(OsInosOrgSolutionEntity),
        typeof(OsInosOrderEntity),
        typeof(OsInosUserEntity),
        typeof(OsInosDiscountCodeEntity),
        // Wave 4
        typeof(RptPeriodSummaryEntity),
        typeof(RptPeriodSummaryDtlEntity),
        typeof(RptPeriodSummaryDtl01Entity),
        typeof(RptPeriodSummaryTransactionEntity),
        typeof(RptPeriodSummaryTransactionExceptionallyEntity),
        typeof(RptPeCrdTransationDeCreaseInstPeriodDtlEntity),
        typeof(SysUserEntity),
        typeof(SysUserInGroupEntity),
        typeof(CrdMemberColumnChangeEntity),
        typeof(CrdMemberChangeInfoEntity),
        typeof(CrdMemberChangeInfoDtlEntity),
        // Wave 5
        typeof(MstCustomerEntity),
        typeof(UserOwnerCustomerEntity),
        typeof(MstCustomerInCustomerGroupEntity),
        typeof(MstCustomerInAreaEntity),
        typeof(CustomerInCustomerEntity),
        typeof(MstCustomerGroupEntity),
        typeof(MstCustomerGroupImagesEntity),
        typeof(MstCardTypeEntity),
        // Wave 6
        typeof(MstDealerCpEntity),
        typeof(MapDealerCpOrgEntity),
        typeof(ReqMemberRegisterEntity),
        typeof(ReqMemberRegisterIdAttachFileEntity),
        typeof(ReqMemberRegisterVehicleAttachFileEntity),
        typeof(ReqMemberRegisterAttachFileEntity),
        typeof(PrmVoucherNewCarEntity),
        typeof(PrmVoucherNewCarDtlEntity),
        typeof(PrmVoucherNewCarSpecEntity),
        typeof(PrmCarRecommendEntity),
        typeof(PrmCarRecommendDtlEntity),
        typeof(PrmCarRecommendSpecEntity),
        typeof(PrmCarNewEntity),
        typeof(PrmCarNewDtlEntity),
        typeof(PrmCarNewSpecEntity),
        // Wave 7
        typeof(CrdDealSerRoEntity),
        typeof(CrdDealSerRoDtlEntity),
        typeof(CrdDealSerRoVoucherEntity),
        typeof(CrdMemberDiscountTransactionEntity),
        typeof(MstParamSysEntity),
        typeof(MstExpenseTypeEntity),
        typeof(MstPolicyExpenseTypeEntity),
        typeof(MstPolicyMoneyToPointServiceEntity),
        typeof(MstPolicyMoneyToPointServiceDtlEntity),
        typeof(MstBirthPolicyEntity),
        typeof(MstBirthPolicyDtlEntity),
        typeof(RptPeCrdTransationDeCreaseInstEntity),
        typeof(RptPeCrdTransationInCreaseHistEntity),
        // Wave 8
        typeof(CustomerDynamicFieldEntity),
        typeof(MstTempPrintTypeEntity),
        typeof(InvFTempPrintEntity),
        typeof(MapDealerDiscountEntity),
        typeof(MstNotifyTypeEntity),
        typeof(MstManageNotifyEntity),
        typeof(MapUserInNotifyTypeEntity),
        typeof(MstProvinceEntity),
        typeof(MstDistrictEntity),
        typeof(MstAgentEntity),
        typeof(MstAreaEntity),
        // Wave 9
        typeof(MstCarBrandEntity),
        typeof(MstCarModelEntity),
        typeof(MstCertificateGroupEntity),
        typeof(MstColumnConfigEntity),
        typeof(MstCountryEntity),
        // Wave 10
        typeof(MstParamPromotionEntity),
        typeof(MstParamPromotionTypeEntity),
        // Wave 11
        typeof(MstGovIDTypeEntity),
        typeof(MstPurchaseTypeEntity),
        typeof(RptMasterDataEntity),
        typeof(RptMasterDataSpecEntity),
        typeof(SysGroupEntity),
        typeof(SysObjectEntity),
        typeof(SysAccessEntity),
        // Wave 12
        typeof(MstWardEntity),
        typeof(MstOrgEntity),
        typeof(MstDepartmentEntity),
        typeof(MstPositionEntity),
        typeof(MstGenderEntity),
        typeof(MstGradeEntity),
        typeof(MstLeaveTypeEntity),
        // Wave 13
        typeof(MstDisciplineEntity),
        typeof(MstEthnicCategoryEntity),
        typeof(MstFamilyStatusEntity),
        typeof(MstLeaveDayEntity),
        typeof(MstMajorGroupEntity),
        typeof(MstMajorEntity),
        typeof(MstPersonalBackgroundEntity),
        typeof(MstQualificationEntity),
        // Wave 14
        typeof(MstQualificationFormEntity),
        typeof(MstReligionCategoryEntity),
        typeof(MstResignReasonEntity),
        typeof(MstSkillGroupEntity),
        typeof(CrdAdjustmentRequestEntity),
        // Wave 15
        typeof(MstGovTaxIDEntity),
        typeof(MstInventoryBlockEntity),
        typeof(MstNNTTypeEntity),
        typeof(SysModulesEntity),
        // CRM BIZ-DEPTH
        typeof(MergeAuditRecord),
        typeof(CustomerEnrichmentLog),
        typeof(RoutingForm),
        typeof(AssignmentPolicy),
        typeof(AssignmentAdvisor),
        typeof(AssignmentQueueItem),
        typeof(ReengagementSequence),
        typeof(SavedView)
    ];

    /// <summary>
    /// Bẫy #28: EnsureCreatedAsync là NO-OP khi file DB đã tồn tại.
    /// Tự sinh CREATE TABLE IF NOT EXISTS và ALTER TABLE ADD COLUMN từ EF metadata cho cả SQLite lẫn Postgres.
    /// </summary>
    private static async Task EnsurePortedTablesAsync(AppDbContext db)
    {
        var isPg = db.Database.IsNpgsql();
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open) await conn.OpenAsync();

        foreach (var clrType in PortedEntityTypes)
        {
            var et = db.Model.FindEntityType(clrType);
            if (et == null) continue;
            var tableName = et.GetTableName()!;
            var schema = isPg ? (et.GetSchema() ?? "miniloyalty") : null;
            var fullTable = isPg ? $"\"{schema}\".\"{tableName}\"" : $"\"{tableName}\"";
            var pkProps = et.FindPrimaryKey()?.Properties ?? [];

            var colDefs = new List<string>();
            foreach (var p in et.GetProperties())
            {
                var col = p.GetColumnName();
                var sqlType = MapSqlType(p, isPg);
                var isIdentityLong = pkProps.Count == 1 && pkProps[0] == p && p.ValueGenerated == ValueGenerated.OnAdd && p.ClrType == typeof(long);
                if (isIdentityLong)
                {
                    colDefs.Add(isPg
                        ? $"\"{col}\" bigint GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY"
                        : $"\"{col}\" INTEGER PRIMARY KEY AUTOINCREMENT");
                }
                else
                {
                    var nullability = p.IsNullable ? "NULL" : $"NOT NULL DEFAULT {DefaultLiteral(p)}";
                    colDefs.Add($"\"{col}\" {sqlType} {nullability}");
                }
            }

            var hasIdentityPk = pkProps.Count == 1 && pkProps[0].ValueGenerated == ValueGenerated.OnAdd && pkProps[0].ClrType == typeof(long);
            if (!hasIdentityPk && pkProps.Count > 0)
            {
                var pkCols = string.Join(", ", pkProps.Select(p => $"\"{p.GetColumnName()}\""));
                colDefs.Add($"PRIMARY KEY ({pkCols})");
            }

            var createSql = $"CREATE TABLE IF NOT EXISTS {fullTable} ({string.Join(", ", colDefs)})";
            using (var createCmd = conn.CreateCommand())
            {
                createCmd.CommandText = createSql;
                await createCmd.ExecuteNonQueryAsync();
            }

            // Kiểm tra cột còn thiếu nếu bảng đã tồn tại từ bản cũ → ALTER TABLE ADD COLUMN idempotent
            var existingCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = isPg
                    ? $"SELECT column_name FROM information_schema.columns WHERE table_schema = '{schema}' AND table_name = '{tableName}'"
                    : $"PRAGMA table_info(\"{tableName}\")";
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    existingCols.Add(isPg ? reader.GetString(0) : reader.GetString(1));
            }

            foreach (var p in et.GetProperties())
            {
                var col = p.GetColumnName();
                if (existingCols.Contains(col)) continue;
                var sqlType = MapSqlType(p, isPg);
                var nullability = p.IsNullable ? "NULL" : $"NOT NULL DEFAULT {DefaultLiteral(p)}";
                var alterSql = isPg
                    ? $"ALTER TABLE {fullTable} ADD COLUMN IF NOT EXISTS \"{col}\" {sqlType} {nullability}"
                    : $"ALTER TABLE {fullTable} ADD COLUMN \"{col}\" {sqlType} {nullability}";
                try
                {
                    using var alterCmd = conn.CreateCommand();
                    alterCmd.CommandText = alterSql;
                    await alterCmd.ExecuteNonQueryAsync();
                }
                catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[VinaCore] Suppressed error: {0}", ex.Message); }
            }
        }
    }

    private static string MapSqlType(IProperty p, bool isPg)
    {
        var t = Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType;
        if (t == typeof(long)) return isPg ? "bigint" : "INTEGER";
        if (t == typeof(int)) return isPg ? "integer" : "INTEGER";
        if (t == typeof(double)) return isPg ? "double precision" : "REAL";
        if (t == typeof(decimal)) return isPg ? "numeric" : "REAL";
        if (t == typeof(bool)) return isPg ? "boolean" : "INTEGER";
        return "TEXT";
    }

    private static string DefaultLiteral(IProperty p)
    {
        var t = Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType;
        if (t == typeof(long) || t == typeof(int) || t == typeof(double) || t == typeof(decimal) || t == typeof(bool))
            return "0";
        return "''";
    }

    private static async Task SeedWave1Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var nextYearEnd = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow);

        // 1. Seed Mst_NNT (Cây tổ chức: ALL -> HTV -> 3 Đại lý)
        if (!await db.MstNnts.AnyAsync())
        {
            db.MstNnts.AddRange(
                new MstNntEntity
                {
                    MST = "ALL", OrgID = "3253935000", NetworkID = "3253935000",
                    NNTFullName = "Hệ thống Loyalty Toàn quốc (Root)", NNTShortName = "ROOT",
                    MSTParent = null, MSTBUCode = "ALL", MSTBUPattern = "ALL%", MSTLevel = 1,
                    ProvinceCode = "01", DistrictCode = "001", DLCode = "HTV",
                    NNTAddress = "Số 79 Dịch Vọng Hậu, Cầu Giấy, Hà Nội", NNTPhone = "1900561212",
                    PresentBy = "Nguyễn Anh Tuấn", NNTPosition = "Tổng Giám đốc",
                    ContactName = "Ban Quản trị Loyalty", ContactPhone = "02437959999", ContactEmail = "loyalty@vinacore.vn",
                    BizType = "TCT", DealerType = "HO", AreaCode = "NORTH",
                    RegisterStatus = LoyaltyConst.RegisterStatus.Finish, TCTStatus = "1", FlagActive = "1",
                    CreatedDate = "2022-07-01", CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", Remark = "Đơn vị gốc toàn mạng lưới"
                },
                new MstNntEntity
                {
                    MST = "0100100001", OrgID = "3253935000", NetworkID = "3253935000",
                    NNTFullName = "Công ty Cổ phần Liên doanh Ô tô VinaCore Auto Việt Nam", NNTShortName = "HTV",
                    MSTParent = "ALL", MSTBUCode = "ALL.0100100001", MSTBUPattern = "ALL.0100100001%", MSTLevel = 2,
                    ProvinceCode = "01", DistrictCode = "005", DLCode = "HTV",
                    NNTAddress = "Tầng 12, Tòa nhà Thành Công, Cầu Giấy, Hà Nội", NNTPhone = "02437959999", NNTMobile = "0901000001",
                    PresentBy = "Lê Ngọc Đức", NNTPosition = "Tổng Giám đốc", BusinessRegNo = "0100100001",
                    GovTaxID = "10100", ContactName = "Trần Minh Quân", ContactPhone = "0901000001", ContactEmail = "admin@htv.vn",
                    Website = "https://vinacore.vn", PackageCode = "ENTERPRISE",
                    AccNo = "101000123456", AccHolder = "HTV JSC", BankName = "Vietcombank",
                    BizType = "CP", BizFieldCode = "AUTO", BizSizeCode = "LARGE", DealerType = "NPP", AreaCode = "NORTH",
                    RegisterStatus = LoyaltyConst.RegisterStatus.Approve, TCTStatus = "1", FlagActive = "1",
                    CreatedDate = "2022-07-01", CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", QtyLicense = 500
                },
                new MstNntEntity
                {
                    MST = "0100100001-001", OrgID = "3253935001", NetworkID = "3253935000",
                    NNTFullName = "VinaCore Đông Đô — Đại lý 3S Hà Nội", NNTShortName = "DL001",
                    MSTParent = "0100100001", MSTBUCode = "ALL.0100100001.0100100001-001", MSTBUPattern = "ALL.0100100001.0100100001-001%", MSTLevel = 3,
                    ProvinceCode = "01", DistrictCode = "009", DLCode = "DL001",
                    NNTAddress = "Số 987 Tam Trinh, Hoàng Mai, Hà Nội", NNTPhone = "02436451111", NNTMobile = "0912000111",
                    PresentBy = "Phạm Văn Hùng", NNTPosition = "Giám đốc Đại lý", BusinessRegNo = "0100100001-001",
                    GovTaxID = "10109", ContactName = "Nguyễn Thu Hà", ContactPhone = "0912000111", ContactEmail = "dl001@vinacoredongdo.vn",
                    BizType = "TNHH", BizFieldCode = "AUTO", BizSizeCode = "MEDIUM", DealerType = "DEALER", AreaCode = "NORTH",
                    RegisterStatus = LoyaltyConst.RegisterStatus.Approve, TCTStatus = "1", FlagActive = "1",
                    CreatedDate = "2022-08-01", CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", QtyLicense = 50
                },
                new MstNntEntity
                {
                    MST = "0100100001-002", OrgID = "3253935002", NetworkID = "3253935000",
                    NNTFullName = "VinaCore Gia Định — Đại lý 3S TP.HCM", NNTShortName = "DL002",
                    MSTParent = "0100100001", MSTBUCode = "ALL.0100100001.0100100001-002", MSTBUPattern = "ALL.0100100001.0100100001-002%", MSTLevel = 3,
                    ProvinceCode = "79", DistrictCode = "765", DLCode = "DL002",
                    NNTAddress = "94-96 Phạm Đình Hổ, Quận 6, TP.HCM", NNTPhone = "02839602222", NNTMobile = "0912000222",
                    PresentBy = "Võ Quốc Bảo", NNTPosition = "Giám đốc Đại lý", BusinessRegNo = "0100100001-002",
                    GovTaxID = "70106", ContactName = "Lê Kim Ngân", ContactPhone = "0912000222", ContactEmail = "dl002@vinacoregiadinh.vn",
                    BizType = "CP", BizFieldCode = "AUTO", BizSizeCode = "MEDIUM", DealerType = "DEALER", AreaCode = "SOUTH",
                    RegisterStatus = LoyaltyConst.RegisterStatus.Approve, TCTStatus = "1", FlagActive = "1",
                    CreatedDate = "2022-08-15", CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", QtyLicense = 50
                },
                new MstNntEntity
                {
                    MST = "0100100001-003", OrgID = "3253935003", NetworkID = "3253935000",
                    NNTFullName = "VinaCore Sông Hàn — Đại lý 3S Đà Nẵng (Chờ duyệt)", NNTShortName = "DL003",
                    MSTParent = "0100100001", MSTBUCode = "ALL.0100100001.0100100001-003", MSTBUPattern = "ALL.0100100001.0100100001-003%", MSTLevel = 3,
                    ProvinceCode = "48", DistrictCode = "492", DLCode = "DL003",
                    NNTAddress = "86 Duy Tân, Hải Châu, Đà Nẵng", NNTPhone = "02363783333", NNTMobile = "0912000333",
                    PresentBy = "Đặng Thanh Sơn", NNTPosition = "Giám đốc",
                    ContactName = "Hoàng Thị Mai", ContactPhone = "0912000333", ContactEmail = "dl003@vinacoresonghan.vn",
                    BizType = "TNHH", BizFieldCode = "AUTO", BizSizeCode = "MEDIUM", DealerType = "DEALER", AreaCode = "CENTRAL",
                    RegisterStatus = LoyaltyConst.RegisterStatus.Pending, TCTStatus = "1", FlagActive = "1",
                    CreatedDate = today, CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", QtyLicense = 30
                }
            );
            await db.SaveChangesAsync();
        }

        // 2. Seed Crd_Member + Crd_Card + Map_QueryDealer_Member + Crd_CardTransaction
        if (!await db.CrdMembers.AnyAsync())
        {
            var members = new List<CrdMemberEntity>
            {
                new()
                {
                    MemberNo = "HV000001", NetworkID = "3253935000", OrgID = "3253935001", DLCodeRegis = "DL001",
                    RegistrationDate = "2025-01-10", CustomerCode = "CUS001", ProvinceCode = "01", DistrictCode = "009",
                    MemberName = "Nguyễn Văn An", MemberGender = "M", IDCardNo = "001090001111", PhoneNo = "0901111111",
                    DateOfBirth = "1990-05-15", MemAddress = "12 Giải Phóng, Hà Nội", CarNo = "30A-111.11",
                    VIN = "RLHJF100000000001", ModelCode = "NX4-CKD", ModelName = "VinaCore SUV 2.0", TradeMarkCode = "VINACORE",
                    EffDateStart = "2025-01-10", EffDateEnd = "2026-01-31",
                    PointTotal = 12500, PointBlock = 0, PointAvail = 3200, AmountTotal = 85000000, AmountBlock = 0, AmountAvail = 85000000,
                    QtyVisitTotal = 6, QtyVisitBlock = 0, QtyVisitAvail = 6, PointBegin = 0, PointEnd = 3200, AmountEnd = 85000000,
                    PointCardRank = 12500, AmountCardRank = 85000000, CardTypeUse = "P", CardTypeInit = "P",
                    MemberActiveDate = "2025-01-10", FlagExceptionally = "0", PointBuyCar = 2000, PointVoucherNewCar = 1000, PointVoucher = 1000,
                    MemberStatus = LoyaltyConst.MemberStatus.Approve, RegisStatus = LoyaltyConst.RegisStatus.Finish,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardStatus = LoyaltyConst.CardStatus.Approve,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Offline, PurchaseType = LoyaltyConst.PurchaseType.BuyNew,
                    WarrantyExpiryDate = "2030-01-10", InvoiceDate = "2025-01-08",
                    CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn", LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn",
                    RegisFinishDTimeUTC = nowUtc, RegisFinishBy = "admin@htv.vn", ApproveDTimeUTC = nowUtc, ApproveBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn", Remark = "Hội viên Bạch kim mẫu"
                },
                new()
                {
                    MemberNo = "HV000002", NetworkID = "3253935000", OrgID = "3253935001", DLCodeRegis = "DL001",
                    RegistrationDate = "2025-03-15", CustomerCode = "CUS002", ProvinceCode = "01", DistrictCode = "005",
                    MemberName = "Trần Thị Bình", MemberGender = "F", IDCardNo = "001092002222", PhoneNo = "0902222222",
                    DateOfBirth = "1992-08-20", MemAddress = "45 Cầu Giấy, Hà Nội", CarNo = "30A-222.22",
                    VIN = "RLHJF100000000002", ModelCode = "TM-CKD", ModelName = "VinaCore SUV-D", TradeMarkCode = "VINACORE",
                    EffDateStart = "2025-03-15", EffDateEnd = "2026-03-31",
                    PointTotal = 6200, PointBlock = 0, PointAvail = 1800, AmountTotal = 42000000, AmountBlock = 0, AmountAvail = 42000000,
                    QtyVisitTotal = 4, QtyVisitBlock = 0, QtyVisitAvail = 4, PointBegin = 0, PointEnd = 1800, AmountEnd = 42000000,
                    PointCardRank = 6200, AmountCardRank = 42000000, CardTypeUse = "G", CardTypeInit = "G",
                    MemberActiveDate = "2025-03-15", FlagExceptionally = "0", PointBuyCar = 1500,
                    MemberStatus = LoyaltyConst.MemberStatus.Approve, RegisStatus = LoyaltyConst.RegisStatus.Finish,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardStatus = LoyaltyConst.CardStatus.Approve,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Online, PurchaseType = LoyaltyConst.PurchaseType.BuyNew,
                    WarrantyExpiryDate = "2030-03-15", InvoiceDate = "2025-03-14",
                    CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn", LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn",
                    RegisFinishDTimeUTC = nowUtc, RegisFinishBy = "admin@htv.vn", ApproveDTimeUTC = nowUtc, ApproveBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn", Remark = "Hội viên Vàng mẫu"
                },
                new()
                {
                    MemberNo = "HV000003", NetworkID = "3253935000", OrgID = "3253935002", DLCodeRegis = "DL002",
                    RegistrationDate = "2025-05-01", CustomerCode = "CUS003", ProvinceCode = "79", DistrictCode = "765",
                    MemberName = "Lê Hoàng Cường", MemberGender = "M", IDCardNo = "079088003333", PhoneNo = "0903333333",
                    DateOfBirth = "1988-11-02", MemAddress = "90 Võ Văn Kiệt, TP.HCM", CarNo = "51G-333.33",
                    VIN = "RLHJF100000000003", ModelCode = "SU2ID-CKD", ModelName = "VinaCore CUV", TradeMarkCode = "VINACORE",
                    EffDateStart = "2025-05-01", EffDateEnd = "2026-05-31",
                    PointTotal = 2400, PointBlock = 0, PointAvail = 900, AmountTotal = 18000000, AmountBlock = 0, AmountAvail = 18000000,
                    QtyVisitTotal = 2, QtyVisitBlock = 0, QtyVisitAvail = 2, PointBegin = 0, PointEnd = 900, AmountEnd = 18000000,
                    PointCardRank = 2400, AmountCardRank = 18000000, CardTypeUse = "S", CardTypeInit = "S",
                    MemberActiveDate = "2025-05-01", FlagExceptionally = "0",
                    MemberStatus = LoyaltyConst.MemberStatus.Approve, RegisStatus = LoyaltyConst.RegisStatus.Finish,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardStatus = LoyaltyConst.CardStatus.Approve,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Offline, PurchaseType = LoyaltyConst.PurchaseType.BuyAdd,
                    WarrantyExpiryDate = "2030-05-01", InvoiceDate = "2025-04-30",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    RegisFinishDTimeUTC = nowUtc, RegisFinishBy = "admin@htv.vn", ApproveDTimeUTC = nowUtc, ApproveBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn", Remark = "Hội viên Bạc mẫu"
                },
                new()
                {
                    MemberNo = "HV000004", NetworkID = "3253935000", OrgID = "3253935002", DLCodeRegis = "DL002",
                    RegistrationDate = "2025-07-20", CustomerCode = "CUS004", ProvinceCode = "79", DistrictCode = "760",
                    MemberName = "Phạm Thu Dung", MemberGender = "F", IDCardNo = "079095004444", PhoneNo = "0904444444",
                    DateOfBirth = "1995-02-14", MemAddress = "18 Lê Lợi, Quận 1, TP.HCM", CarNo = "51H-444.44",
                    VIN = "RLHJF100000000004", ModelCode = "HC-CKD", ModelName = "VinaCore Sedan", TradeMarkCode = "VINACORE",
                    EffDateStart = "2025-07-20", EffDateEnd = "2026-07-31",
                    PointTotal = 700, PointBlock = 0, PointAvail = 350, AmountTotal = 6500000, AmountBlock = 0, AmountAvail = 6500000,
                    QtyVisitTotal = 1, QtyVisitBlock = 0, QtyVisitAvail = 1, PointBegin = 0, PointEnd = 350, AmountEnd = 6500000,
                    PointCardRank = 700, AmountCardRank = 6500000, CardTypeUse = "N", CardTypeInit = "N",
                    MemberActiveDate = "2025-07-20", FlagExceptionally = "0",
                    MemberStatus = LoyaltyConst.MemberStatus.Approve, RegisStatus = LoyaltyConst.RegisStatus.Finish,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardStatus = LoyaltyConst.CardStatus.Approve,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Online, PurchaseType = LoyaltyConst.PurchaseType.BuyNew,
                    WarrantyExpiryDate = "2030-07-20", InvoiceDate = "2025-07-18",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    RegisFinishDTimeUTC = nowUtc, RegisFinishBy = "admin@htv.vn", ApproveDTimeUTC = nowUtc, ApproveBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn", Remark = "Hội viên Thường (N) mẫu"
                },
                new()
                {
                    MemberNo = "HV000005", NetworkID = "3253935000", OrgID = "3253935001", DLCodeRegis = "DL001",
                    DLCodeExceptionally = "DL001",
                    RegistrationDate = today, CustomerCode = "CUS005", ProvinceCode = "01", DistrictCode = "009",
                    MemberName = "Vũ Minh Đức", MemberGender = "M", IDCardNo = "001096005555", PhoneNo = "0905555555",
                    DateOfBirth = "1996-09-09", MemAddress = "55 Minh Khai, Hà Nội", CarNo = "30K-555.55",
                    VIN = "RLHJF100000000005", ModelCode = "SU2ID-CKD", ModelName = "VinaCore CUV Đặc biệt", TradeMarkCode = "VINACORE",
                    CardTypeUse = "P", CardTypeInit = "I", FlagExceptionally = "1", PointBuyCar = 1000, PointVoucherNewCar = 500,
                    MemberStatus = LoyaltyConst.MemberStatus.Pending, RegisStatus = LoyaltyConst.RegisStatus.Pending,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardStatus = LoyaltyConst.CardStatus.Pending,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Offline, PurchaseType = LoyaltyConst.PurchaseType.BuyNew,
                    WarrantyExpiryDate = "2031-08-01", InvoiceDate = today,
                    CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn", LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "dl001@vinacoredongdo.vn",
                    Remark = "Đề xuất đặc cách hạng P (chờ duyệt 1 → duyệt 2 → hoàn tất)"
                },
                new()
                {
                    MemberNo = "HV000006", NetworkID = "3253935000", OrgID = "3253935002", DLCodeRegis = "DL002",
                    DLCodeExceptionally = "DL002",
                    RegistrationDate = today, CustomerCode = "CUS006", ProvinceCode = "79", DistrictCode = "765",
                    MemberName = "Đỗ Hải Yến", MemberGender = "F", IDCardNo = "079094006666", PhoneNo = "0906666666",
                    DateOfBirth = "1994-12-01", MemAddress = "210 Nguyễn Trãi, TP.HCM", CarNo = "51K-666.66",
                    VIN = "RLHJF100000000006", ModelCode = "KSV-CKD", ModelName = "VinaCore MPV", TradeMarkCode = "VINACORE",
                    CardTypeUse = "G", CardTypeInit = "N", FlagExceptionally = "1",
                    MemberStatus = LoyaltyConst.MemberStatus.Pending, RegisStatus = LoyaltyConst.RegisStatus.Approve1,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardStatus = LoyaltyConst.CardStatus.Pending,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Online, PurchaseType = LoyaltyConst.PurchaseType.BuyNew,
                    RegisAppr1DTimeUTC = nowUtc, RegisAppr1By = "dl002@vinacoregiadinh.vn",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "dl002@vinacoregiadinh.vn",
                    Remark = "Đã duyệt cấp 1 đại lý, chờ HTV duyệt cấp 2"
                }
            };
            db.CrdMembers.AddRange(members);

            foreach (var m in members)
            {
                var cardNo = $"{m.MemberNo}-01";
                db.CrdCards.Add(new CrdCardEntity
                {
                    CardNo = cardNo, NetworkID = m.NetworkID, MemberNo = m.MemberNo,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, DLCodeExceptionally = m.DLCodeExceptionally,
                    EffDateStart = m.EffDateStart, EffDateEnd = m.EffDateEnd,
                    PointTotal = m.PointTotal ?? 0, PointBlock = 0, PointAvail = m.PointAvail ?? 0,
                    AmountTotal = m.AmountTotal ?? 0, AmountBlock = 0, AmountAvail = m.AmountAvail ?? 0,
                    QtyVisitTotal = m.QtyVisitTotal ?? 0, QtyVisitBlock = 0, QtyVisitAvail = m.QtyVisitAvail ?? 0,
                    PointCardRank = m.PointCardRank ?? 0, TotalAmountPeriod = m.AmountTotal ?? 0,
                    CardTypeUse = m.CardTypeUse, CardTypeInit = m.CardTypeInit,
                    CardActiveDate = m.MemberActiveDate, FlagExceptionally = m.FlagExceptionally,
                    CardStatus = m.CardStatus ?? LoyaltyConst.CardStatus.Pending,
                    RankActionType = "NEW",
                    CreateDTimeUTC = nowUtc, CreateBy = m.CreateBy, LUDTimeUTC = nowUtc, LUBy = m.LUBy,
                    ApproveDTimeUTC = m.ApproveDTimeUTC, ApproveBy = m.ApproveBy,
                    LogLUDTimeUTC = nowUtc, LogLUBy = m.LogLUBy, Remark = m.Remark
                });

                if (m.MemberStatus == LoyaltyConst.MemberStatus.Approve)
                {
                    db.MapQueryDealerMembers.Add(new MapQueryDealerMemberEntity
                    {
                        DLCPCode = m.DLCodeRegis, MemberNo = m.MemberNo, NetworkID = m.NetworkID,
                        QueryDate = m.MemberActiveDate ?? today, FlagActive = "1",
                        LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", Remark = "Đại lý đăng ký mặc định"
                    });

                    db.CrdCardTransactions.Add(new CrdCardTransactionEntity
                    {
                        RefNo = $"OPEN-{m.MemberNo}", ProjectCode = "LOYALTY", NetworkID = m.NetworkID,
                        OrgID = m.OrgID, DLCode = m.DLCodeRegis, MemberNo = m.MemberNo, CardNo = cardNo,
                        CardSourceCode = LoyaltyConst.CardSourceCode.New, CardTypeUse = m.CardTypeUse, CardTypeInit = m.CardTypeInit,
                        DealPointType = LoyaltyConst.DealPointType.Sales,
                        EffDateStart = m.EffDateStart ?? today, EffDateEnd = m.EffDateEnd ?? nextYearEnd,
                        PointChTotal = m.PointTotal ?? 0, AmountChTotal = m.AmountTotal ?? 0, QtyVisitChTotal = m.QtyVisitTotal ?? 0,
                        FlagViewUI = "1", FlagPoint = "1", FlagAmount = "1",
                        FunctionName = "Crd_Member_FinishX", FunctionActionType = "FINISH",
                        FunctionRemark = "Tặng điểm kích hoạt hội viên",
                        CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM", LUDTimeUTC = nowUtc, LUBy = "SYSTEM",
                        LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                    });
                }
            }
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave2Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var start30 = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd");
        var nextYearEnd = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow);

        // 1. Chính sách xếp hạng Mst_RankPolicy (I=1, N=5, S=10, G=20, P=30 theo MBS_CardRank_KeepDown_New20260810.txt)
        if (!await db.MstRankPolicies.AnyAsync())
        {
            db.MstRankPolicies.AddRange(
                new MstRankPolicyEntity
                {
                    CardType = LoyaltyConst.CardType.I, RankPolicyCode = "RP2022", Value = 1, NetworkID = "3253935000",
                    PointUpBegin = 100, PointUpEnd = 999999999, QtyVisitUpBegin = 1, QtyVisitUpEnd = 999,
                    PointKeepBegin = 0, PointKeepEnd = 999999999, QtyVisitKeepBegin = 0, QtyVisitKeepEnd = 999,
                    QtyMonth = 12, FlagActive = "1", Remark = "Thành viên khởi tạo (lên thẳng S)", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstRankPolicyEntity
                {
                    CardType = LoyaltyConst.CardType.N, RankPolicyCode = "RP2022", Value = 5, NetworkID = "3253935000",
                    PointUpBegin = 1500, PointUpEnd = 999999999, QtyVisitUpBegin = 3, QtyVisitUpEnd = 999,
                    PointKeepBegin = 0, PointKeepEnd = 0, QtyVisitKeepBegin = 0, QtyVisitKeepEnd = 0,
                    QtyMonth = 12, FlagActive = "1", Remark = "Hạng N xe mới (không duy trì — hết kỳ về I nếu chưa đủ S)", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstRankPolicyEntity
                {
                    CardType = LoyaltyConst.CardType.S, RankPolicyCode = "RP2022", Value = 10, NetworkID = "3253935000",
                    PointUpBegin = 1500, PointUpEnd = 4999, QtyVisitUpBegin = 3, QtyVisitUpEnd = 999,
                    PointKeepBegin = 500, PointKeepEnd = 999999999, QtyVisitKeepBegin = 1, QtyVisitKeepEnd = 999,
                    QtyMonth = 12, FlagActive = "1", Remark = "Hạng Bạc (Silver)", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstRankPolicyEntity
                {
                    CardType = LoyaltyConst.CardType.G, RankPolicyCode = "RP2022", Value = 20, NetworkID = "3253935000",
                    PointUpBegin = 5000, PointUpEnd = 999999999, QtyVisitUpBegin = 4, QtyVisitUpEnd = 999,
                    PointKeepBegin = 1500, PointKeepEnd = 999999999, QtyVisitKeepBegin = 3, QtyVisitKeepEnd = 999,
                    QtyMonth = 12, FlagActive = "1", Remark = "Hạng Vàng (Gold)", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstRankPolicyEntity
                {
                    CardType = LoyaltyConst.CardType.P, RankPolicyCode = "RP2022", Value = 30, NetworkID = "3253935000",
                    PointUpBegin = 999999999, PointUpEnd = 999999999, QtyVisitUpBegin = 999, QtyVisitUpEnd = 999,
                    PointKeepBegin = 5000, PointKeepEnd = 999999999, QtyVisitKeepBegin = 4, QtyVisitKeepEnd = 999,
                    QtyMonth = 12, FlagActive = "1", Remark = "Hạng Bạch kim (Platinum)", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        // 2. Hội viên & Thẻ còn hiệu lực kỳ hiện tại (phục vụ GetDetailMember_New, RequestException, Tích/Tiêu điểm)
        if (!await db.CrdMembers.AnyAsync(m => m.MemberNo == "HV000007"))
        {
            var activeMembers = new List<CrdMemberEntity>
            {
                new()
                {
                    MemberNo = "HV000007", NetworkID = "3253935000", OrgID = "3253935001", DLCodeRegis = "DL001",
                    RegistrationDate = start30, CustomerCode = "CUS007", ProvinceCode = "01", DistrictCode = "009",
                    MemberName = "Hoàng Quốc Việt", MemberGender = "M", IDCardNo = "001089007777", PhoneNo = "0907777777",
                    DateOfBirth = "1989-04-12", MemAddress = "88 Kim Mã, Hà Nội", CarNo = "30L-777.77",
                    VIN = "RLHJF100000000007", ModelCode = "TM-CKD", ModelName = "VinaCore SUV-D Calligraphy", TradeMarkCode = "VINACORE",
                    EffDateStart = start30, EffDateEnd = nextYearEnd,
                    PointTotal = 6500, PointBlock = 0, PointAvail = 2800, AmountTotal = 48000000, AmountBlock = 0, AmountAvail = 48000000,
                    QtyVisitTotal = 4, QtyVisitBlock = 0, QtyVisitAvail = 4, PointBegin = 500, PointEnd = 3300, AmountEnd = 48000000,
                    PointCardRank = 6500, AmountCardRank = 48000000, CardTypeUse = "G", CardTypeInit = "G",
                    MemberActiveDate = start30, FlagExceptionally = "0",
                    MemberStatus = LoyaltyConst.MemberStatus.Approve, RegisStatus = LoyaltyConst.RegisStatus.Finish,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardStatus = LoyaltyConst.CardStatus.Approve,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Offline, PurchaseType = LoyaltyConst.PurchaseType.BuyNew,
                    CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn", LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn",
                    RegisFinishDTimeUTC = nowUtc, RegisFinishBy = "admin@htv.vn", ApproveDTimeUTC = nowUtc, ApproveBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn", Remark = "Hội viên Vàng kỳ hiện tại (đủ điều kiện lên P)"
                },
                new()
                {
                    MemberNo = "HV000008", NetworkID = "3253935000", OrgID = "3253935002", DLCodeRegis = "DL002",
                    RegistrationDate = start30, CustomerCode = "CUS008", ProvinceCode = "79", DistrictCode = "765",
                    MemberName = "Ngô Thanh Thảo", MemberGender = "F", IDCardNo = "079093008888", PhoneNo = "0908888888",
                    DateOfBirth = "1993-07-22", MemAddress = "120 Nguyễn Văn Linh, TP.HCM", CarNo = "51K-888.88",
                    VIN = "RLHJF100000000008", ModelCode = "SU2ID-CKD", ModelName = "VinaCore CUV", TradeMarkCode = "VINACORE",
                    EffDateStart = start30, EffDateEnd = nextYearEnd,
                    PointTotal = 2000, PointBlock = 0, PointAvail = 1200, AmountTotal = 16000000, AmountBlock = 0, AmountAvail = 16000000,
                    QtyVisitTotal = 2, QtyVisitBlock = 0, QtyVisitAvail = 2, PointBegin = 0, PointEnd = 1200, AmountEnd = 16000000,
                    PointCardRank = 2000, AmountCardRank = 16000000, CardTypeUse = "S", CardTypeInit = "S",
                    MemberActiveDate = start30, FlagExceptionally = "0",
                    MemberStatus = LoyaltyConst.MemberStatus.Approve, RegisStatus = LoyaltyConst.RegisStatus.Finish,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardStatus = LoyaltyConst.CardStatus.Approve,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Online, PurchaseType = LoyaltyConst.PurchaseType.BuyNew,
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    RegisFinishDTimeUTC = nowUtc, RegisFinishBy = "admin@htv.vn", ApproveDTimeUTC = nowUtc, ApproveBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn", Remark = "Hội viên Bạc kỳ hiện tại"
                }
            };
            db.CrdMembers.AddRange(activeMembers);

            foreach (var m in activeMembers)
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
                    ApproveDTimeUTC = m.ApproveDTimeUTC, ApproveBy = m.ApproveBy,
                    LogLUDTimeUTC = nowUtc, LogLUBy = m.LogLUBy, Remark = m.Remark
                });

                db.MapQueryDealerMembers.Add(new MapQueryDealerMemberEntity
                {
                    DLCPCode = m.DLCodeRegis, MemberNo = m.MemberNo, NetworkID = m.NetworkID,
                    QueryDate = today, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", Remark = "Wave 2 active seed"
                });
            }
            await db.SaveChangesAsync();
        }

        // 3. Giao dịch điểm bổ sung (POINTINCREASE / POINTUSE / PRPROGRAM)
        if (!await db.CrdCardTransactions.AnyAsync(t => t.DealPointType == LoyaltyConst.DealPointType.PointIncrease))
        {
            db.CrdCardTransactions.AddRange(
                new CrdCardTransactionEntity
                {
                    RefNo = "RO-2026-0001", ProjectCode = "LOYALTY", NetworkID = "3253935000", OrgID = "3253935001",
                    DLCode = "DL001", MemberNo = "HV000007", CardNo = "HV000007-01",
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardTypeUse = "G", CardTypeInit = "G",
                    DealPointType = LoyaltyConst.DealPointType.PointIncrease, EffDateStart = start30, EffDateEnd = nextYearEnd,
                    PointChTotal = 2000, AmountChTotal = 15000000, QtyVisitChTotal = 1,
                    PointRef = 2000, AmountRef = 15000000, PointChRankTotal = 2000,
                    PolicyPointUnit = 1, PolicyAmountUnit = 1000, PolicyCode = "UNITPOINTTOMONEY",
                    ParamPointUnit = 1, ParamAmountUnit = 1000, ParamCode = "UNITPOINTTOMONEY",
                    FlagViewUI = "1", FlagPoint = "1", FlagAmount = "1",
                    FunctionName = "Crd_DealSerRO_Add", FunctionActionType = "ADD",
                    FunctionRemark = "Tích điểm sửa chữa bảo dưỡng 40.000km",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn", LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "dl001@vinacoredongdo.vn"
                },
                new CrdCardTransactionEntity
                {
                    RefNo = "USE-2026-0001", ProjectCode = "LOYALTY", NetworkID = "3253935000", OrgID = "3253935001",
                    DLCode = "DL001", MemberNo = "HV000007", CardNo = "HV000007-01",
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardTypeUse = "G", CardTypeInit = "G",
                    DealPointType = LoyaltyConst.DealPointType.PointUse, EffDateStart = start30, EffDateEnd = nextYearEnd,
                    PointChTotal = -500, AmountChTotal = -500000, QtyVisitChTotal = 0,
                    PointRef = 500, AmountRef = 500000, PointChRankTotal = 0, AmountAvailPrevious = 3300,
                    FlagViewUI = "1", FlagPoint = "1", FlagAmount = "1",
                    FunctionName = "Crd_CardTransaction_Use", FunctionActionType = "USE",
                    FunctionRemark = "Tiêu điểm thanh toán dịch vụ",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn", LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "dl001@vinacoredongdo.vn"
                },
                new CrdCardTransactionEntity
                {
                    RefNo = "PRM-2026-0001", ProjectCode = "LOYALTY", NetworkID = "3253935000", OrgID = "3253935002",
                    DLCode = "DL002", MemberNo = "HV000008", CardNo = "HV000008-01",
                    CardSourceCode = LoyaltyConst.CardSourceCode.New, CardTypeUse = "S", CardTypeInit = "S",
                    DealPointType = LoyaltyConst.DealPointType.PrProgram, PrProgramCode = "PRM-OIL-2026",
                    UsePrmDTime = nowUtc, EffDateStart = start30, EffDateEnd = nextYearEnd,
                    QtyPrChTotal = 1, QtyPrUsed = 1, PointRef = 0, AmountRef = 0,
                    FlagViewUI = "1", FlagPr = "1",
                    FunctionName = "Crd_DealUsePromotion_Save", FunctionActionType = "USE",
                    FunctionRemark = "Sử dụng ưu đãi thay dầu miễn phí",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "dl002@vinacoregiadinh.vn"
                }
            );
            await db.SaveChangesAsync();
        }

        // 4. Nhật ký xét hạng mẫu Crd_CardRank + Crd_CardBefore + Crd_CardAfter
        if (!await db.CrdCardRanks.AnyAsync())
        {
            db.CrdCardRanks.Add(new CrdCardRankEntity
            {
                CardRankNo = "CR20250001", NetworkID = "3253935000", OrgID = "3253935001",
                RankPolicyCode = "RP2022", CardSourceCode = LoyaltyConst.CardSourceCode.Up,
                DealPointType = LoyaltyConst.DealPointType.Loyalty,
                FunctionName = "Crd_Card_RankUpX", FunctionActionType = "UP",
                FunctionRemark = "Nâng hạng tự động từ G lên P", RefType = "ADD",
                RefCode00 = "HV000001-01", CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM",
                LUDTimeUTC = nowUtc, LUBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.CrdCardBefores.Add(new CrdCardBeforeEntity
            {
                CardRankNo = "CR20250001", CardNo = "HV000001-00", NetworkID = "3253935000",
                MemberNo = "HV000001", CardSourceCode = LoyaltyConst.CardSourceCode.New, RankPolicyCode = "RP2022",
                EffDateStart = "2024-01-10", EffDateEnd = "2025-01-31",
                PointTotal = 12500, PointAvail = 3200, AmountTotal = 85000000, AmountAvail = 85000000,
                QtyVisitTotal = 6, QtyVisitAvail = 6, PointCardRank = 12500, TotalAmountPeriod = 85000000,
                CardTypeUse = "G", CardTypeInit = "G", CardTypeUseExpect = "P", CardTypeInitExpect = "P",
                CardStatus = LoyaltyConst.CardStatus.Cancel, CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM",
                LUDTimeUTC = nowUtc, LUBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.CrdCardAfters.Add(new CrdCardAfterEntity
            {
                CardRankNo = "CR20250001", CardNo = "HV000001-01", NetworkID = "3253935000",
                CardNoPrev = "HV000001-00", MemberNo = "HV000001", CardSourceCode = LoyaltyConst.CardSourceCode.Up,
                RankPolicyCode = "RP2022", EffDateStart = "2025-01-10", EffDateEnd = "2026-01-31",
                PointTotal = 0, PointAvail = 0, AmountTotal = 0, AmountAvail = 0,
                QtyVisitTotal = 0, QtyVisitAvail = 0, PointCardRank = 0, TotalAmountPeriod = 0,
                CardTypeUse = "P", CardTypeInit = "P", CardTypeUsePrev = "G", CardTypeInitPrev = "G",
                CardStatus = LoyaltyConst.CardStatus.Approve, CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM",
                LUDTimeUTC = nowUtc, LUBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave3Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var past10 = DateTime.UtcNow.AddDays(-10).ToString("yyyy-MM-dd");
        var expireNextYear = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd");
        var effStart = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd");

        // 1. Seed Crd_MemberVoucher + Crd_MemberVoucherTransaction + RptPE_MemberVoucherDeCreaseInst
        if (!await db.CrdMemberVouchers.AnyAsync())
        {
            db.CrdMemberVouchers.AddRange(
                new CrdMemberVoucherEntity
                {
                    MemberNo = "HV000001", VoucherNo = "VC-XM-2026-0001", NetworkID = "3253935000",
                    PointVCTotal = 1000, PointActualVCTotal = 1000,
                    PointVCRemain = 700, PointActualVCRemain = 700,
                    PointVCLimit = 500, PointExpireDate = expireNextYear,
                    QtyUseVCLimit = 5, QtyUseVCRemain = 4, FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn", LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                },
                new CrdMemberVoucherEntity
                {
                    MemberNo = "HV000007", VoucherNo = "VC-XM-2026-0007", NetworkID = "3253935000",
                    PointVCTotal = 1500, PointActualVCTotal = 1500,
                    PointVCRemain = 1500, PointActualVCRemain = 1500,
                    PointVCLimit = 500, PointExpireDate = expireNextYear,
                    QtyUseVCLimit = 3, QtyUseVCRemain = 3, FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn", LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                },
                new CrdMemberVoucherEntity
                {
                    MemberNo = "HV000008", VoucherNo = "VC-XM-2026-0008", NetworkID = "3253935000",
                    PointVCTotal = 800, PointActualVCTotal = 800,
                    PointVCRemain = 800, PointActualVCRemain = 800,
                    PointVCLimit = 400, PointExpireDate = expireNextYear,
                    QtyUseVCLimit = 2, QtyUseVCRemain = 2, FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "dl002@vinacoregiadinh.vn"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.CrdMemberVoucherTransactions.AnyAsync())
        {
            var txXm1 = new CrdMemberVoucherTransactionEntity
            {
                RefNo = "VC-XM-2026-0001", NetworkID = "3253935000", OrgID = "3253935001", DLCode = "DL001",
                MemberNo = "HV000001", CardNo = "HV000001-01", CardTypeUse = "P", CardTypeInit = "P",
                DealPointType = LoyaltyConst.DealPointType.VoucherXM, PrmVoucherCode = "PRM-VC-NEWCAR",
                EffDateStart = effStart, EffDateEnd = expireNextYear,
                PointChTotal = 1000, PointActualChTotal = 1000, PointVCRemain = 1000, PointActualVCRemain = 1000,
                PointVCLimit = 500, PointExpiryDate = expireNextYear, PointVCMemberRemain = 1000, PointActualVCMemberRM = 1000,
                QtyUseVCLimit = 5, QtyUseVCRemain = 5,
                RefCode00 = "HDXM-2026-01", CreateDate = past10, CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn",
                LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
            };
            var txXm7 = new CrdMemberVoucherTransactionEntity
            {
                RefNo = "VC-XM-2026-0007", NetworkID = "3253935000", OrgID = "3253935001", DLCode = "DL001",
                MemberNo = "HV000007", CardNo = "HV000007-01", CardTypeUse = "G", CardTypeInit = "G",
                DealPointType = LoyaltyConst.DealPointType.VoucherXM, PrmVoucherCode = "PRM-VC-NEWCAR",
                EffDateStart = effStart, EffDateEnd = expireNextYear,
                PointChTotal = 1500, PointActualChTotal = 1500, PointVCRemain = 1500, PointActualVCRemain = 1500,
                PointVCLimit = 500, PointExpiryDate = expireNextYear, PointVCMemberRemain = 1500, PointActualVCMemberRM = 1500,
                QtyUseVCLimit = 3, QtyUseVCRemain = 3,
                RefCode00 = "HDXM-2026-07", CreateDate = past10, CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn",
                LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
            };
            db.CrdMemberVoucherTransactions.AddRange(txXm1, txXm7);
            await db.SaveChangesAsync();

            var txSd1 = new CrdMemberVoucherTransactionEntity
            {
                RefNo = "RO-VC-2026-0001", NetworkID = "3253935000", OrgID = "3253935001", DLCode = "DL001",
                MemberNo = "HV000001", CardNo = "HV000001-01", CardTypeUse = "P", CardTypeInit = "P",
                DealPointType = LoyaltyConst.DealPointType.VoucherSD, PrmVoucherCode = "PRM-VC-NEWCAR",
                EffDateStart = effStart, EffDateEnd = expireNextYear,
                PointChTotal = -300, PointActualChTotal = -300, PointVCRemain = 700, PointActualVCRemain = 700,
                PointVCLimit = 500, PointExpiryDate = expireNextYear, PointVCMemberRemain = 700, PointActualVCMemberRM = 700,
                PointVCRO = 300, PointActualVCRO = 300, QtyUseVCLimit = 5, QtyUseVCRemain = 4,
                RefCode00 = "RO-2026-8801", RefCode01 = "VC-XM-2026-0001",
                CreateDate = today, CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn",
                LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn", LogLUDTimeUTC = nowUtc, LogLUBy = "dl001@vinacoredongdo.vn"
            };
            db.CrdMemberVoucherTransactions.Add(txSd1);
            await db.SaveChangesAsync();

            db.RptPeMemberVoucherDeCreaseInsts.Add(new RptPeMemberVoucherDeCreaseInstEntity
            {
                RptPEPDCInstNo = "DTBVC.20260101.000001",
                MemberNo = "HV000001", CardNo = "HV000001-01",
                RefNoIC = txXm1.AutoId, RefNoDC = txSd1.AutoId,
                NetworkID = "3253935000", VoucherNo = "VC-XM-2026-0001", PointDeCrease = -300, PointActualDeCrease = -300,
                CreateDTimeUTC = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "dl001@vinacoredongdo.vn"
            });
            await db.SaveChangesAsync();
        }

        // 2. Seed Mst_PromotionProgram + Dtl + Spec + Crd_DealUsePromotion + Dtl
        if (!await db.MstPromotionPrograms.AnyAsync())
        {
            db.MstPromotionPrograms.AddRange(
                new MstPromotionProgramEntity
                {
                    PrProgramCode = "PRM-OIL-2026", NetworkID = "3253935000", OrgID = "3253935000",
                    PrProgramName = "Miễn phí thay dầu định kỳ", EffDateStart = effStart, EffDateEnd = expireNextYear,
                    FlagActive = "1", FlagAllDL = "1", ListDealer = "Tất cả",
                    Remark = "Ưu đãi toàn quốc theo hạng thẻ S/G/P",
                    LUDTime = nowUtc, LUBy = "admin@htv.vn", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                },
                new MstPromotionProgramEntity
                {
                    PrProgramCode = "PRM-WASH-2026", NetworkID = "3253935000", OrgID = "3253935000",
                    PrProgramName = "Miễn phí rửa xe & khử khuẩn nội thất", EffDateStart = effStart, EffDateEnd = expireNextYear,
                    FlagActive = "1", FlagAllDL = "0", ListDealer = "DL001,DL002",
                    Remark = "Áp dụng tại đại lý DL001, DL002",
                    LUDTime = nowUtc, LUBy = "admin@htv.vn", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                },
                new MstPromotionProgramEntity
                {
                    PrProgramCode = "PRM-CHECK-2026", NetworkID = "3253935000", OrgID = "3253935000",
                    PrProgramName = "Kiểm tra xe tổng quát 18 hạng mục", EffDateStart = effStart, EffDateEnd = expireNextYear,
                    FlagActive = "1", FlagAllDL = "1", ListDealer = "Tất cả",
                    Remark = "Áp dụng cho mọi hạng thẻ I/N/S/G/P",
                    LUDTime = nowUtc, LUBy = "admin@htv.vn", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                }
            );

            var dtlList = new List<MstPromotionProgramDtlEntity>();
            foreach (var ct in new[] { "S", "G", "P" })
                dtlList.Add(new MstPromotionProgramDtlEntity { PrProgramCode = "PRM-OIL-2026", CardType = ct, NetworkID = "3253935000", OrgID = "3253935000", Qty = ct == "P" ? 4 : (ct == "G" ? 3 : 2), Unit = "Lần", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" });
            foreach (var ct in new[] { "N", "S", "G", "P" })
                dtlList.Add(new MstPromotionProgramDtlEntity { PrProgramCode = "PRM-WASH-2026", CardType = ct, NetworkID = "3253935000", OrgID = "3253935000", Qty = ct == "P" ? 6 : 4, Unit = "Lượt", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" });
            foreach (var ct in LoyaltyConst.CardType.Valid)
                dtlList.Add(new MstPromotionProgramDtlEntity { PrProgramCode = "PRM-CHECK-2026", CardType = ct, NetworkID = "3253935000", OrgID = "3253935000", Qty = 3, Unit = "Lần", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" });
            db.MstPromotionProgramDtls.AddRange(dtlList);

            db.MstPromotionProgramSpecs.AddRange(
                new MstPromotionProgramSpecEntity { PrProgramCode = "PRM-WASH-2026", DLCode = "DL001", NetworkID = "3253935000", OrgID = "3253935001", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" },
                new MstPromotionProgramSpecEntity { PrProgramCode = "PRM-WASH-2026", DLCode = "DL002", NetworkID = "3253935000", OrgID = "3253935002", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.CrdDealUsePromotions.AnyAsync())
        {
            db.CrdDealUsePromotions.Add(new CrdDealUsePromotionEntity
            {
                DealUsePrmNo = "PRM-2026-0001", NetworkID = "3253935000", OrgID = "3253935002",
                DLCPCode = "DL002", UsePrmDTime = past10 + " 09:30:00", CardNo = "HV000008-01", CardType = "S",
                Remark = "Sử dụng ưu đãi thay dầu miễn phí", LogLUDTimeUTC = nowUtc, LogLUBy = "dl002@vinacoregiadinh.vn"
            });
            db.CrdDealUsePromotionDtls.Add(new CrdDealUsePromotionDtlEntity
            {
                DealUsePrmNo = "PRM-2026-0001", PrProgramCode = "PRM-OIL-2026",
                NetworkID = "3253935000", OrgID = "3253935002", QtyPrChTotal = 1, QtyPrUsed = 0,
                Remark = "Thay dầu định kỳ lần 1", LogLUDTimeUTC = nowUtc, LogLUBy = "dl002@vinacoregiadinh.vn"
            });
            await db.SaveChangesAsync();
        }

        // 3. Seed OS_Inos_*
        if (!await db.OsInosPackages.AnyAsync())
        {
            db.OsInosPackages.AddRange(
                new OsInosPackageEntity
                {
                    OrgID = "3253935000", Name = "Loyalty Standard", LicenseType = "Org", Subscription = "Yearly",
                    Price = 12000000, Description = "Gói tiêu chuẩn cho 1 đại lý 3S", Detail = "Quản lý hội viên, thẻ, tích/tiêu điểm",
                    FlagActive = "1", IsDiscountable = true, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new OsInosPackageEntity
                {
                    OrgID = "3253935000", Name = "Loyalty Enterprise", LicenseType = "Network", Subscription = "Yearly",
                    Price = 48000000, Description = "Gói toàn mạng lưới đại lý HTV", Detail = "Full Loyalty + Voucher + Promotion + DMS Sync",
                    FlagActive = "1", IsDiscountable = true, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.OsInosOrgs.AnyAsync())
        {
            db.OsInosOrgs.AddRange(
                new OsInosOrgEntity
                {
                    ParentId = 0, Name = "VinaCore Auto Việt Nam (HTV)", BizType = "1", BizField = "10",
                    OrgSize = "Large", ContactName = "Trần Minh Quân", Email = "admin@htv.vn", PhoneNo = "0901000001",
                    Description = "Tổng công ty vận hành Loyalty", Enable = true, CurrentUserRole = "Admin",
                    FlagActive = "1", FlagNetworkExist = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new OsInosOrgEntity
                {
                    ParentId = 1, Name = "VinaCore Đông Đô (DL001)", BizType = "2", BizField = "10",
                    OrgSize = "Medium", ContactName = "Nguyễn Thu Hà", Email = "dl001@vinacoredongdo.vn", PhoneNo = "0912000111",
                    Description = "Đại lý 3S Hà Nội", Enable = true, CurrentUserRole = "Member",
                    FlagActive = "1", FlagNetworkExist = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.OsInosOrgLicenses.AnyAsync())
        {
            var pkgId = await db.OsInosPackages.OrderByDescending(p => p.Id).Select(p => p.Id).FirstOrDefaultAsync();
            db.OsInosOrgLicenses.Add(new OsInosOrgLicenseEntity
            {
                OrgID = "3253935000", PackageId = pkgId > 0 ? pkgId : 1,
                StartDate = effStart, EndDate = expireNextYear, LicStatus = "Active",
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.OsInosOrgSolutions.AnyAsync())
        {
            db.OsInosOrgSolutions.Add(new OsInosOrgSolutionEntity
            {
                OrgID = "3253935000", LicId = 1, PackageId = 2, Domain = "loyalty.vinacore.vn",
                Name = "idn.Loyalty V10", Price = 48000000,
                Description = "Giải pháp Loyalty & CSKH Ô tô", Detail = "Module LOYALTYBASE + OSCarSv + DMS Integration",
                FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.OsInosDiscountCodes.AnyAsync())
        {
            db.OsInosDiscountCodes.AddRange(
                new OsInosDiscountCodeEntity
                {
                    Code = "HTV2026", RemainQty = 50, DiscountType = "Percent", DiscountAmount = 10,
                    Description = "Giảm 10% gói bản quyền năm 2026", Enabled = true,
                    EffectDateFrom = effStart, EffectDateTo = expireNextYear
                },
                new OsInosDiscountCodeEntity
                {
                    Code = "LOYALTY2M", RemainQty = 20, DiscountType = "Amount", DiscountAmount = 2000000,
                    Description = "Giảm trực tiếp 2.000.000đ", Enabled = true,
                    EffectDateFrom = effStart, EffectDateTo = expireNextYear
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.OsInosUsers.AnyAsync())
        {
            db.OsInosUsers.Add(new OsInosUserEntity
            {
                Name = "Admin HTV", Email = "admin@htv.vn", Language = "vi", TimeZone = "7",
                EmailVerified = true, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.OsInosOrders.AnyAsync())
        {
            var pkg = await db.OsInosPackages.OrderBy(p => p.Id).FirstOrDefaultAsync();
            var org = await db.OsInosOrgs.OrderBy(o => o.Id).FirstOrDefaultAsync();
            db.OsInosOrders.Add(new OsInosOrderEntity
            {
                OrgId = org?.Id ?? 1, PackageId = pkg?.Id ?? 1, DiscountCode = "HTV2026",
                TotalCost = (pkg?.Price ?? 12000000) * 0.9, DiscountAmount = (pkg?.Price ?? 12000000) * 0.1,
                PaymentCode = "PAY-2026-0001", PaymentStatusDesc = "Đã thanh toán", Status = "Approved",
                CreateDTime = nowUtc, ApproveDTime = nowUtc, CreateUserId = "admin@htv.vn",
                Remark = "Đơn hàng khởi tạo hệ thống", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave4Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var periodCur = DateTime.UtcNow.ToString("yyyy-MM");
        var periodPrev = DateTime.UtcNow.AddMonths(-1).ToString("yyyy-MM");
        var day1 = DateTime.UtcNow.ToString("yyyy-MM-05");
        var day2 = DateTime.UtcNow.ToString("yyyy-MM-12");

        // 1. Seed Rpt_PeriodSummary & Dtl & Transaction & Exceptionally & RptPE
        if (!await db.RptPeriodSummaries.AnyAsync())
        {
            db.RptPeriodSummaries.AddRange(
                new RptPeriodSummaryEntity
                {
                    PeriodMonth = periodCur, DLCPCode = "DL001", NetworkID = "3253935000", OrgID = "3253935001",
                    ACol = 12500, BCol = 4200, CCol = 800, DCol = 500, ECol = 300, FCol = 1100, GCol = 800,
                    HCol = 150, ICol = 450, JCol = 300, KCol = 0, K1Col = 120, K2Col = 80, LCol = 150, PCol = 920, QCol = 580,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new RptPeriodSummaryEntity
                {
                    PeriodMonth = periodCur, DLCPCode = "DL002", NetworkID = "3253935000", OrgID = "3253935002",
                    ACol = 8400, BCol = 2900, CCol = 400, DCol = 650, ECol = 200, FCol = 600, GCol = 850,
                    HCol = 100, ICol = 250, JCol = 180, KCol = 50, K1Col = 90, K2Col = 110, LCol = 100, PCol = 490, QCol = 760,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new RptPeriodSummaryEntity
                {
                    PeriodMonth = periodPrev, DLCPCode = "DL001", NetworkID = "3253935000", OrgID = "3253935001",
                    ACol = 9800, BCol = 3100, CCol = 500, DCol = 400, ECol = 150, FCol = 650, GCol = 550,
                    HCol = 80, ICol = 300, JCol = 200, KCol = 0, K1Col = 60, K2Col = 40, LCol = 80, PCol = 560, QCol = 440,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.RptPeriodSummaryDtls.AnyAsync())
        {
            db.RptPeriodSummaryDtls.AddRange(
                new RptPeriodSummaryDtlEntity
                {
                    PeriodMonth = periodCur, DLCPCode = "DL001", PeriodMonthDay = day1, NetworkID = "3253935000", OrgID = "3253935001",
                    ACol = 7500, BCol = 2500, CCol = 500, DCol = 300, ECol = 200, FCol = 700, GCol = 500,
                    HCol = 100, ICol = 350, JCol = 200, KCol = 0, K1Col = 80, K2Col = 50, LCol = 100, PCol = 580, QCol = 350,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new RptPeriodSummaryDtlEntity
                {
                    PeriodMonth = periodCur, DLCPCode = "DL001", PeriodMonthDay = day2, NetworkID = "3253935000", OrgID = "3253935001",
                    ACol = 5000, BCol = 1700, CCol = 300, DCol = 200, ECol = 100, FCol = 400, GCol = 300,
                    HCol = 50, ICol = 100, JCol = 100, KCol = 0, K1Col = 40, K2Col = 30, LCol = 50, PCol = 340, QCol = 230,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new RptPeriodSummaryDtlEntity
                {
                    PeriodMonth = periodCur, DLCPCode = "DL002", PeriodMonthDay = day1, NetworkID = "3253935000", OrgID = "3253935002",
                    ACol = 8400, BCol = 2900, CCol = 400, DCol = 650, ECol = 200, FCol = 600, GCol = 850,
                    HCol = 100, ICol = 250, JCol = 180, KCol = 50, K1Col = 90, K2Col = 110, LCol = 100, PCol = 490, QCol = 760,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.RptPeriodSummaryDtl01s.AnyAsync())
        {
            db.RptPeriodSummaryDtl01s.AddRange(
                new RptPeriodSummaryDtl01Entity
                {
                    PeriodMonth = periodCur, DLCPCode = "DL001", PeriodMonthDay = day1, NetworkID = "3253935000", OrgID = "3253935001",
                    ACol = 6000, BCol = 1500, CCol = 300, DCol = 7500, ECol = 1800, FCol = 400, LCol = 200, MCol = 300,
                    M1Col = 120, M2Col = 50, M3Col = 30, GCol = 2500, HCol = 500, H1Col = 100, K1Col = 80, K2Col = 50,
                    ICol = 300, I1Col = 40, QCol = 680, RCol = 390, SCol = -290, TCol = 100, UCol = 0, VCol = 350, WCol = 200,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new RptPeriodSummaryDtl01Entity
                {
                    PeriodMonth = periodCur, DLCPCode = "DL002", PeriodMonthDay = day1, NetworkID = "3253935000", OrgID = "3253935002",
                    ACol = 7200, BCol = 1200, CCol = 200, DCol = 8400, ECol = 2100, FCol = 500, LCol = 150, MCol = 300,
                    M1Col = 100, M2Col = 30, M3Col = 20, GCol = 2900, HCol = 400, H1Col = 80, K1Col = 90, K2Col = 110,
                    ICol = 650, I1Col = 60, QCol = 570, RCol = 820, SCol = 250, TCol = 100, UCol = 50, VCol = 250, WCol = 180,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.RptPeriodSummaryTransactions.AnyAsync())
        {
            db.RptPeriodSummaryTransactions.AddRange(
                new RptPeriodSummaryTransactionEntity
                {
                    PeriodMonth = periodCur, AutoID = 1001, RefNo = "RO-DL001-2026001", NetworkID = "3253935000", OrgID = "3253935001",
                    DealPointType = LoyaltyConst.DealPointType.Sales, DLCode = "DL001", RefCode07 = "SV-001",
                    MemberNo = "HV000001", MemberName = "Nguyễn Văn An", CardTypeUse = "P", CardTypeInit = "P",
                    DLCodeExceptionally = "", PointChTotal = 2500, PointChTotalInit = 2500, PointChTotalDiffer = 0,
                    AmountChTotal = 2500, AmountChTotalInit = 2500, AmountChTotalDiffer = 0,
                    PointExpiryDTime = "2027-08-31", CreateDTimeUTC = day1 + " 09:00:00", CardNo = "HV000001-01",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new RptPeriodSummaryTransactionEntity
                {
                    PeriodMonth = periodCur, AutoID = 1002, RefNo = "RO-DL002-2026002", NetworkID = "3253935000", OrgID = "3253935002",
                    DealPointType = LoyaltyConst.DealPointType.PointUse, DLCode = "DL002", RefCode07 = "SV-002",
                    MemberNo = "HV000007", MemberName = "Hoàng Quốc Việt", CardTypeUse = "P", CardTypeInit = "G",
                    DLCodeExceptionally = "DL001", PointChTotal = -800, PointChTotalInit = -500, PointChTotalDiffer = -300,
                    AmountChTotal = 800, AmountChTotalInit = 500, AmountChTotalDiffer = 300,
                    PointExpiryDTime = "2027-08-31", CreateDTimeUTC = day2 + " 14:20:00", CardNo = "HV000007-01",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.RptPeriodSummaryTransactionExceptionallys.AnyAsync())
        {
            db.RptPeriodSummaryTransactionExceptionallys.AddRange(
                new RptPeriodSummaryTransactionExceptionallyEntity
                {
                    PeriodMonth = periodCur, AutoID = 2001, RefNo = "RO-EXC-2026001", NetworkID = "3253935000", OrgID = "3253935001",
                    DealPointType = LoyaltyConst.DealPointType.Sales, DLCode = "DL002", RefCode07 = "EXC-01",
                    MemberNo = "HV000005", MemberName = "Vũ Minh Đức", CardTypeUse = "P", CardTypeInit = "I",
                    DLCodeExceptionally = "DL001", PointChTotal = 1200, PointChTotalInit = 400, PointChTotalDiffer = 800,
                    AmountChTotal = 1200, AmountChTotalInit = 400, AmountChTotalDiffer = 800,
                    PointExpiryDTime = "2027-09-30", CreateDTimeUTC = day1 + " 11:30:00",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.RptPeCrdTransationDeCreaseInstPeriodDtls.AnyAsync())
        {
            db.RptPeCrdTransationDeCreaseInstPeriodDtls.Add(new RptPeCrdTransationDeCreaseInstPeriodDtlEntity
            {
                PeriodMonth = periodCur, RptPEPDCInstNo = "PE-2026-0001", MemberNo = "HV000007", CardNo = "HV000007-01",
                RefNoIC = "RO-2026-0001", RefNoDC = "RO-DL002-2026002", RefNo = "RO-DL002-2026002", NetworkID = "3253935000",
                CardTypeUseIC = "G", CardTypeInitIC = "G", MemberName = "Hoàng Quốc Việt",
                CardTypeUseDC = "P", CardTypeInitDC = "G", CreateDateUTCIC = day1, PointInitIC = 2000, DealPointTypeIC = "SALES",
                AmountChTotalIC = 2000, AmountChTotalInitIC = 2000, AmountChTotalDifferIC = 0,
                CreateDateUTCDC = day2, PointInitDC = 800, DealPointTypeDC = "POINTUSE",
                PointDeCrease = 800, PointDeCreaseHTV = 300, PointDeCreaseDealer = 500,
                DLCodeTranIC = "DL001", DLCodeExceptionallyIC = "", DLCodeTranDC = "DL002", DLCodeExceptionallyDC = "DL001",
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            await db.SaveChangesAsync();
        }

        // 2. Seed Sys_User & Sys_UserInGroup
        if (!await db.SysUsers.AnyAsync())
        {
            var seededUsers = new[]
            {
                new SysUserEntity
                {
                    UserCode = "admin@htv.vn", NetworkID = "3253935000", OrgID = "3253935000",
                    UserName = "Quản trị viên HTV", PhoneNo = "0901000001", EMail = "admin@htv.vn",
                    MST = "0100100001", DepartmentCode = "IT", Position = "Quản trị hệ thống",
                    FlagDLAdmin = "0", FlagSysAdmin = "1", FlagNNTAdmin = "1", FlagActive = "1",
                    ACLanguage = "vi", ACTimeZone = "7", ACName = "Quản trị viên HTV", ACEmail = "admin@htv.vn", ACPhone = "0901000001",
                    mdcpo_DLCPCode = "HTV", mdcp_DLCPName = "VinaCore Auto Việt Nam", mnnt_DealerType = "NPP",
                    CreateDTimeUTC = nowUtc, UpdateDTimeUTC = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new SysUserEntity
                {
                    UserCode = "dl001@vinacoredongdo.vn", NetworkID = "3253935000", OrgID = "3253935001",
                    UserName = "Nguyễn Thu Hà (Đông Đô)", PhoneNo = "0912000111", EMail = "dl001@vinacoredongdo.vn",
                    MST = "0100100001-001", DepartmentCode = "CSKH", Position = "Trưởng phòng CSKH",
                    FlagDLAdmin = "1", FlagSysAdmin = "0", FlagNNTAdmin = "1", FlagActive = "1",
                    ACLanguage = "vi", ACTimeZone = "7", ACName = "Nguyễn Thu Hà", ACEmail = "dl001@vinacoredongdo.vn", ACPhone = "0912000111",
                    mdcpo_DLCPCode = "DL001", mdcp_DLCPName = "VinaCore Đông Đô", mnnt_DealerType = "DEALER",
                    CreateDTimeUTC = nowUtc, UpdateDTimeUTC = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new SysUserEntity
                {
                    UserCode = "dl002@vinacoregiadinh.vn", NetworkID = "3253935000", OrgID = "3253935002",
                    UserName = "Lê Kim Ngân (Gia Định)", PhoneNo = "0912000222", EMail = "dl002@vinacoregiadinh.vn",
                    MST = "0100100001-002", DepartmentCode = "CSKH", Position = "Nhân viên Loyalty",
                    FlagDLAdmin = "1", FlagSysAdmin = "0", FlagNNTAdmin = "0", FlagActive = "1",
                    ACLanguage = "vi", ACTimeZone = "7", ACName = "Lê Kim Ngân", ACEmail = "dl002@vinacoregiadinh.vn", ACPhone = "0912000222",
                    mdcpo_DLCPCode = "DL002", mdcp_DLCPName = "VinaCore Gia Định", mnnt_DealerType = "DEALER",
                    CreateDTimeUTC = nowUtc, UpdateDTimeUTC = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new SysUserEntity
                {
                    UserCode = "inactive@htv.vn", NetworkID = "3253935000", OrgID = "3253935001",
                    UserName = "Nhân viên Đã Nghỉ", PhoneNo = "0909999888", EMail = "inactive@htv.vn",
                    MST = "0100100001-001", DepartmentCode = "SALES", Position = "TVBH",
                    FlagDLAdmin = "0", FlagSysAdmin = "0", FlagNNTAdmin = "0", FlagActive = "0",
                    ACLanguage = "vi", ACTimeZone = "7", ACName = "Nhân viên Đã Nghỉ", ACEmail = "inactive@htv.vn", ACPhone = "0909999888",
                    mdcpo_DLCPCode = "DL001", mdcp_DLCPName = "VinaCore Đông Đô", mnnt_DealerType = "DEALER",
                    CreateDTimeUTC = nowUtc, UpdateDTimeUTC = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            };
            // Mật khẩu seed: env SEED_DEMO_PASSWORD; Production không có env => ngẫu nhiên (chỉ SSO). Dev/test giữ mật khẩu demo.
            var seedPwd = Environment.GetEnvironmentVariable("SEED_DEMO_PASSWORD");
            if (string.IsNullOrWhiteSpace(seedPwd))
                seedPwd = string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Production", StringComparison.OrdinalIgnoreCase)
                    ? Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24))
                    : "Admin@123";
            foreach (var u in seededUsers)
                u.UserPassword = PasswordSecurity.Hash(u, seedPwd);
            db.SysUsers.AddRange(seededUsers);
            db.SysUserInGroups.AddRange(
                new SysUserInGroupEntity { GroupCode = "SYSADMIN", UserCode = "admin@htv.vn", MST = "0100100001", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysUserInGroupEntity { GroupCode = "DEALER_ADMIN", UserCode = "dl001@vinacoredongdo.vn", MST = "0100100001-001", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysUserInGroupEntity { GroupCode = "DEALER_ADMIN", UserCode = "dl002@vinacoregiadinh.vn", MST = "0100100001-002", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 3. Seed Crd_MemberColumnChange & Crd_MemberChangeInfo & Crd_MemberChangeInfoDtl
        if (!await db.CrdMemberColumnChanges.AnyAsync())
        {
            var cols = new (string Code, string Name, string FlagMst, string? Mst)[]
            {
                ("MemberName", "Tên hội viên", "0", null),
                ("MemberGender", "Giới tính", "1", "Mst_Gender"),
                ("IDCardNo", "Số CMT / CCCD", "0", null),
                ("PhoneNo", "Số điện thoại", "0", null),
                ("DateOfBirth", "Ngày sinh", "0", null),
                ("MemAddress", "Địa chỉ", "0", null),
                ("ProvinceCode", "Tỉnh / Thành phố", "1", "Mst_Province"),
                ("DistrictCode", "Quận / Huyện", "1", "Mst_District"),
                ("CarNo", "Biển số xe", "0", null),
                ("VIN", "Số khung (VIN)", "0", null),
                ("ModelCode", "Model xe", "1", "Mst_CarModel"),
                ("TradeMarkCode", "Nhãn hiệu xe", "1", "Mst_CarBrand")
            };
            db.CrdMemberColumnChanges.AddRange(cols.Select(c => new CrdMemberColumnChangeEntity
            {
                ColumnCode = c.Code, NetworkID = "3253935000", OrgID = "3253935000",
                ColumnName = c.Name, FlagLinkMst = c.FlagMst, MasterName = c.Mst,
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            }));
            await db.SaveChangesAsync();
        }

        if (!await db.CrdMemberChangeInfos.AnyAsync())
        {
            var d3 = DateTime.UtcNow.AddDays(-3).ToString("yyyy-MM-dd HH:mm:ss");
            var d1 = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd HH:mm:ss");
            db.CrdMemberChangeInfos.AddRange(
                new CrdMemberChangeInfoEntity
                {
                    RequestNo = "YCDT-2026-0001", NetworkID = "3253935000", OrgID = "3253935001",
                    MemberNo = "HV000001", DLCodeRequest = "DL001", RequestType = LoyaltyConst.RequestType.ChangeInfo,
                    RequestStatus = LoyaltyConst.RequestStatus.Pending,
                    Remark = "Khách hàng đổi số điện thoại và địa chỉ liên hệ",
                    ApproveDLCode = "DL001", CreateDTimeUTC = d1, CreateBy = "dl001@vinacoredongdo.vn",
                    LUDTimeUTC = d1, LUBy = "dl001@vinacoredongdo.vn", LogLUDTimeUTC = d1, LogLUBy = "dl001@vinacoredongdo.vn"
                },
                new CrdMemberChangeInfoEntity
                {
                    RequestNo = "YCDT-2026-0002", NetworkID = "3253935000", OrgID = "3253935001",
                    MemberNo = "HV000002", DLCodeRequest = "DL001", RequestType = LoyaltyConst.RequestType.ChangeInfo,
                    RequestStatus = LoyaltyConst.RequestStatus.Approve,
                    Remark = "Cập nhật biển số xe mới sau đăng ký", RemarkHTV = "Đã kiểm tra đăng ký xe",
                    ApproveDLCode = "DL001", CreateDTimeUTC = d3, CreateBy = "dl001@vinacoredongdo.vn",
                    LUDTimeUTC = d1, LUBy = "admin@htv.vn", ApproveDTimeUTC = d1, ApproveBy = "admin@htv.vn",
                    LogLUDTimeUTC = d1, LogLUBy = "admin@htv.vn"
                },
                new CrdMemberChangeInfoEntity
                {
                    RequestNo = "YCDT-2026-0003", NetworkID = "3253935000", OrgID = "3253935001",
                    MemberNo = "HV000007", DLCodeRequest = "DL001", RequestType = LoyaltyConst.RequestType.ChangeInfo,
                    RequestStatus = LoyaltyConst.RequestStatus.Finish,
                    Remark = "Cập nhật địa chỉ thường trú", RemarkHTV = "Đã hoàn tất đồng bộ",
                    ApproveDLCode = "DL001", CreateDTimeUTC = d3, CreateBy = "dl001@vinacoredongdo.vn",
                    LUDTimeUTC = d1, LUBy = "admin@htv.vn", ApproveDTimeUTC = d3, ApproveBy = "admin@htv.vn",
                    FinishDTimeUTC = d1, FinishBy = "admin@htv.vn",
                    LogLUDTimeUTC = d1, LogLUBy = "admin@htv.vn"
                }
            );
            db.CrdMemberChangeInfoDtls.AddRange(
                new CrdMemberChangeInfoDtlEntity
                {
                    RequestNo = "YCDT-2026-0001", ColumnCode = "PhoneNo", NetworkID = "3253935000", OrgID = "3253935001",
                    ColumnValueOld = "0901111111", ColumnValueNew = "0901119999",
                    Remark = "SĐT mới xác thực OTP", RequestDtlStatus = LoyaltyConst.RequestStatus.Pending,
                    LogLUDTimeUTC = d1, LogLUBy = "dl001@vinacoredongdo.vn"
                },
                new CrdMemberChangeInfoDtlEntity
                {
                    RequestNo = "YCDT-2026-0002", ColumnCode = "CarNo", NetworkID = "3253935000", OrgID = "3253935001",
                    ColumnValueOld = "30A-222.22", ColumnValueNew = "30K-222.99",
                    Remark = "Đổi biển số định danh", RequestDtlStatus = LoyaltyConst.RequestStatus.Approve,
                    LogLUDTimeUTC = d1, LogLUBy = "admin@htv.vn"
                },
                new CrdMemberChangeInfoDtlEntity
                {
                    RequestNo = "YCDT-2026-0003", ColumnCode = "MemAddress", NetworkID = "3253935000", OrgID = "3253935001",
                    ColumnValueOld = "88 Kim Mã, Hà Nội", ColumnValueNew = "88 Kim Mã, Ba Đình, Hà Nội",
                    Remark = "Bổ sung quận/huyện", RequestDtlStatus = LoyaltyConst.RequestStatus.Approve,
                    LogLUDTimeUTC = d1, LogLUBy = "admin@htv.vn"
                }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave5Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        // 1. Seed Mst_CardType (5 hạng thẻ chuẩn I/N/S/G/P)
        if (!await db.MstCardTypes.AnyAsync())
        {
            db.MstCardTypes.AddRange(
                new MstCardTypeEntity { CardType = LoyaltyConst.CardType.I, NetworkID = "3253935000", CardTypeName = "Thành viên khởi tạo (Initial)", Value = 1, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCardTypeEntity { CardType = LoyaltyConst.CardType.N, NetworkID = "3253935000", CardTypeName = "Hạng Thường (New)", Value = 5, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCardTypeEntity { CardType = LoyaltyConst.CardType.S, NetworkID = "3253935000", CardTypeName = "Hạng Bạc (Silver)", Value = 10, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCardTypeEntity { CardType = LoyaltyConst.CardType.G, NetworkID = "3253935000", CardTypeName = "Hạng Vàng (Gold)", Value = 20, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCardTypeEntity { CardType = LoyaltyConst.CardType.P, NetworkID = "3253935000", CardTypeName = "Hạng Bạch kim (Platinum)", Value = 30, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 2. Seed Mst_CustomerGroup + Mst_CustomerGroupImages
        if (!await db.MstCustomerGroups.AnyAsync())
        {
            db.MstCustomerGroups.AddRange(
                new MstCustomerGroupEntity
                {
                    OrgID = "3253935000", CustomerGrpCode = "ALL", NetworkID = "3253935000",
                    CustomerGrpCodeParent = null, CustomerGrpBUCode = "ALL", CustomerGrpBUPattern = "ALL%", CustomerGrpLevel = 1,
                    CustomerGrpName = "Tất cả nhóm khách hàng", CustomerGrpDesc = "Nhóm gốc toàn hệ thống",
                    FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstCustomerGroupEntity
                {
                    OrgID = "3253935000", CustomerGrpCode = "GRP_RETAIL", NetworkID = "3253935000",
                    CustomerGrpCodeParent = "ALL", CustomerGrpBUCode = "ALL.GRP_RETAIL", CustomerGrpBUPattern = "ALL.GRP_RETAIL%", CustomerGrpLevel = 2,
                    CustomerGrpName = "Khách hàng cá nhân", CustomerGrpDesc = "Khách hàng mua xe và bảo dưỡng cá nhân",
                    FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstCustomerGroupEntity
                {
                    OrgID = "3253935000", CustomerGrpCode = "GRP_VIP", NetworkID = "3253935000",
                    CustomerGrpCodeParent = "GRP_RETAIL", CustomerGrpBUCode = "ALL.GRP_RETAIL.GRP_VIP", CustomerGrpBUPattern = "ALL.GRP_RETAIL.GRP_VIP%", CustomerGrpLevel = 3,
                    CustomerGrpName = "Khách hàng VIP / Bạch kim", CustomerGrpDesc = "Nhóm khách hàng ưu tiên chăm sóc đặc biệt",
                    FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstCustomerGroupEntity
                {
                    OrgID = "3253935000", CustomerGrpCode = "GRP_CORP", NetworkID = "3253935000",
                    CustomerGrpCodeParent = "ALL", CustomerGrpBUCode = "ALL.GRP_CORP", CustomerGrpBUPattern = "ALL.GRP_CORP%", CustomerGrpLevel = 2,
                    CustomerGrpName = "Khách hàng doanh nghiệp / Fleet", CustomerGrpDesc = "Doanh nghiệp sở hữu đội xe dịch vụ",
                    FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            db.MstCustomerGroupImages.Add(new MstCustomerGroupImagesEntity
            {
                Idx = 1, OrgID = "3253935000", CustomerGrpCode = "GRP_VIP", NetworkID = "3253935000",
                ImagePath = "/images/groups/vip.png", ImageName = "vip.png", ImageDesc = "Biểu tượng nhóm khách hàng VIP",
                FlagPrimaryImage = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            await db.SaveChangesAsync();
        }

        // 3. Seed Mst_Customer + Mst_CustomerInCustomerGroup + UserOwner_Customer + Mst_CustomerInArea
        if (!await db.MstCustomers.AnyAsync())
        {
            db.MstCustomers.AddRange(
                new MstCustomerEntity
                {
                    OrgID = "3253935001", CustomerCodeSys = "CTMSYS001", NetworkID = "3253935000",
                    CustomerCode = "CUS001", CustomerType = "CANHAN", CustomerGrpCode = "GRP_VIP", CustomerSourceCode = "DEALER",
                    CustomerName = "Nguyễn Văn An", CustomerNameEN = "Nguyen Van An", CustomerGender = "M",
                    CustomerPhoneNo = "02437951111", CustomerMobilePhone = "0901111111",
                    ProvinceCode = "01", DistrictCode = "009", AreaCode = "NORTH",
                    CustomerAddress = "12 Giải Phóng, Hoàng Mai, Hà Nội", CustomerEmail = "an.nguyen@gmail.com", CustomerDateOfBirth = "1990-05-15",
                    GovIDType = "CCCD", GovIDCardNo = "001090001111", GovIDCardDate = "2021-06-01", GovIDCardPlace = "Cục CSQLHC về TTXH",
                    UserCodeOwner = "dl001@vinacoredongdo.vn", FlagEndUser = "1", FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn", LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", Remark = "Khách hàng VIP VinaCore SUV"
                },
                new MstCustomerEntity
                {
                    OrgID = "3253935001", CustomerCodeSys = "CTMSYS002", NetworkID = "3253935000",
                    CustomerCode = "CUS002", CustomerType = "CANHAN", CustomerGrpCode = "GRP_RETAIL", CustomerSourceCode = "ONLINE",
                    CustomerName = "Trần Thị Bình", CustomerNameEN = "Tran Thi Binh", CustomerGender = "F",
                    CustomerMobilePhone = "0902222222", ProvinceCode = "01", DistrictCode = "005", AreaCode = "NORTH",
                    CustomerAddress = "45 Cầu Giấy, Hà Nội", CustomerEmail = "binh.tran@gmail.com", CustomerDateOfBirth = "1992-08-20",
                    GovIDType = "CCCD", GovIDCardNo = "001092002222",
                    UserCodeOwner = "dl001@vinacoredongdo.vn", FlagEndUser = "1", FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn", LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", Remark = "Khách hàng SantaFe"
                },
                new MstCustomerEntity
                {
                    OrgID = "3253935002", CustomerCodeSys = "CTMSYS003", NetworkID = "3253935000",
                    CustomerCode = "CUS003", CustomerType = "TOCHUC", CustomerGrpCode = "GRP_CORP", CustomerSourceCode = "B2B",
                    CustomerName = "Công ty Vận tải Phương Nam", CustomerNameEN = "Phuong Nam Transport JSC",
                    CustomerPhoneNo = "02839603333", CustomerMobilePhone = "0903333333",
                    ProvinceCode = "79", DistrictCode = "765", AreaCode = "SOUTH",
                    CustomerAddress = "90 Võ Văn Kiệt, TP.HCM", CustomerEmail = "contact@phuongnam.vn",
                    TaxCode = "0309988776", MST = "0309988776", RepresentName = "Lê Hoàng Cường", RepresentPosition = "Giám đốc",
                    ContactName = "Lê Hoàng Cường", ContactPhone = "0903333333", ContactEmail = "cuong.le@phuongnam.vn",
                    InvoiceOrgName = "Công ty Vận tải Phương Nam", InvoiceEmailSend = "ketoan@phuongnam.vn", InvoiceCustomerAddress = "90 Võ Văn Kiệt, TP.HCM",
                    UserCodeOwner = "dl002@vinacoregiadinh.vn", FlagEndUser = "1", FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", Remark = "Khách hàng doanh nghiệp đội xe"
                },
                new MstCustomerEntity
                {
                    OrgID = "3253935002", CustomerCodeSys = "CTMSYS004", NetworkID = "3253935000",
                    CustomerCode = "CUS004", CustomerType = "CANHAN", CustomerGrpCode = "GRP_RETAIL", CustomerSourceCode = "ONLINE",
                    CustomerName = "Phạm Thu Dung", CustomerGender = "F",
                    CustomerMobilePhone = "0904444444", ProvinceCode = "79", DistrictCode = "760", AreaCode = "SOUTH",
                    CustomerAddress = "18 Lê Lợi, Quận 1, TP.HCM", CustomerEmail = "dung.pham@gmail.com", CustomerDateOfBirth = "1995-02-14",
                    GovIDType = "CCCD", GovIDCardNo = "079095004444",
                    UserCodeOwner = "dl002@vinacoregiadinh.vn", FlagEndUser = "1", FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstCustomerEntity
                {
                    OrgID = "3253935001", CustomerCodeSys = "CTMSYS005", NetworkID = "3253935000",
                    CustomerCode = "CUS005", CustomerType = "CANHAN", CustomerGrpCode = "GRP_RETAIL", CustomerSourceCode = "WALKIN",
                    CustomerName = "Vũ Minh Đức (Ngừng giao dịch)", CustomerGender = "M",
                    CustomerMobilePhone = "0905555555", ProvinceCode = "01", DistrictCode = "009", AreaCode = "NORTH",
                    CustomerAddress = "55 Minh Khai, Hà Nội", CustomerEmail = "duc.vu@gmail.com",
                    UserCodeOwner = "dl001@vinacoredongdo.vn", FlagEndUser = "1", FlagActive = "0",
                    CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn", LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", Remark = "Khách hàng ngừng hoạt động (FlagActive=0)"
                }
            );
            db.MstCustomerInCustomerGroups.AddRange(
                new MstCustomerInCustomerGroupEntity { CustomerGrpCode = "GRP_VIP", CustomerCodeSys = "CTMSYS001", OrgID = "3253935001", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCustomerInCustomerGroupEntity { CustomerGrpCode = "GRP_RETAIL", CustomerCodeSys = "CTMSYS002", OrgID = "3253935001", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCustomerInCustomerGroupEntity { CustomerGrpCode = "GRP_CORP", CustomerCodeSys = "CTMSYS003", OrgID = "3253935002", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCustomerInCustomerGroupEntity { CustomerGrpCode = "GRP_RETAIL", CustomerCodeSys = "CTMSYS004", OrgID = "3253935002", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            db.UserOwnerCustomers.AddRange(
                new UserOwnerCustomerEntity { UserCode = "dl001@vinacoredongdo.vn", OrgID = "3253935001", CustomerCodeSys = "CTMSYS001", NetworkID = "3253935000", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new UserOwnerCustomerEntity { UserCode = "dl002@vinacoregiadinh.vn", OrgID = "3253935002", CustomerCodeSys = "CTMSYS003", NetworkID = "3253935000", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            db.MstCustomerInAreas.AddRange(
                new MstCustomerInAreaEntity { AreaCode = "NORTH", CustomerCodeSys = "CTMSYS001", OrgID = "3253935001", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCustomerInAreaEntity { AreaCode = "SOUTH", CustomerCodeSys = "CTMSYS003", OrgID = "3253935002", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave6Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var effStart = DateTime.UtcNow.AddDays(-15).ToString("yyyy-MM-dd");
        var nextMonth = DateTime.UtcNow.AddMonths(1).ToString("yyyy-MM-dd");

        // 1. Seed Mst_DealerCP + Map_DealerCP_Org
        if (!await db.MstDealerCps.AnyAsync())
        {
            db.MstDealerCps.AddRange(
                new MstDealerCpEntity
                {
                    DLCPCode = "HO", NetworkID = "3253935000", DLCPCodeParent = null,
                    DLCPBUCode = "HO", DLCPBUPattern = "HO%", DLCPLevel = 1,
                    DLCPName = "Tổng công ty VinaCore Auto (HO)", DLCPPhoneNo = "1900561212",
                    FlagRoot = "1", FlagActive = "1", FlagBirthPoints = "0",
                    Remark = "Đơn vị gốc hệ thống đại lý", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstDealerCpEntity
                {
                    DLCPCode = "DL001", NetworkID = "3253935000", DLCPCodeParent = "HO",
                    DLCPBUCode = "HO.DL001", DLCPBUPattern = "HO.DL001%", DLCPLevel = 2,
                    DLCPName = "VinaCore Đông Đô", DLCPPhoneNo = "02437668899",
                    FlagRoot = "0", FlagActive = "1", FlagBirthPoints = "1",
                    Remark = "Đại lý 3S Hà Nội", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                },
                new MstDealerCpEntity
                {
                    DLCPCode = "DL002", NetworkID = "3253935000", DLCPCodeParent = "HO",
                    DLCPBUCode = "HO.DL002", DLCPBUPattern = "HO.DL002%", DLCPLevel = 2,
                    DLCPName = "VinaCore Gia Định", DLCPPhoneNo = "02838990011",
                    FlagRoot = "0", FlagActive = "1", FlagBirthPoints = "1",
                    Remark = "Đại lý 3S TP.HCM", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                },
                new MstDealerCpEntity
                {
                    DLCPCode = "DL003", NetworkID = "3253935000", DLCPCodeParent = "HO",
                    DLCPBUCode = "HO.DL003", DLCPBUPattern = "HO.DL003%", DLCPLevel = 2,
                    DLCPName = "VinaCore Đà Nẵng", DLCPPhoneNo = "02363889977",
                    FlagRoot = "0", FlagActive = "0", FlagBirthPoints = "0",
                    Remark = "Đại lý tạm ngừng (FlagActive=0)", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                }
            );
            db.MapDealerCpOrgs.AddRange(
                new MapDealerCpOrgEntity { DLCPCode = "HO", OrgID = "3253935000", NetworkID = "3253935000", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MapDealerCpOrgEntity { DLCPCode = "DL001", OrgID = "3253935001", NetworkID = "3253935000", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MapDealerCpOrgEntity { DLCPCode = "DL002", OrgID = "3253935002", NetworkID = "3253935000", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MapDealerCpOrgEntity { DLCPCode = "DL003", OrgID = "3253935003", NetworkID = "3253935000", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 2. Seed Req_MemberRegister + 3 bảng AttachFile
        if (!await db.ReqMemberRegisters.AnyAsync())
        {
            db.ReqMemberRegisters.AddRange(
                new ReqMemberRegisterEntity
                {
                    ReqMemberRegisterCodeSys = "RQMEM.2026.0001", NetworkID = "3253935000", OrgID = "3253935001",
                    ReqMemberRegisterCode = "DKOL-2026-0001", ReqMemberRegisterCodeOS = "HME-20260001",
                    DLCodeRegis = "DL001", RegisterDate = today,
                    VIN = "RLHJF100000009001", CarNo = "30K-900.01", TradeMarkName = "VINACORE", ModelName = "TUCSON",
                    CustomerName = "Ngô Quang Khải", CustomerPhoneNo = "0909111222", CustomerDateOfBirth = "1989-04-12",
                    CustomerIDNo = "001089009001", CustomerEmail = "khai.ngo@gmail.com", CustomerAddress = "102 Láng Hạ, Đống Đa, Hà Nội",
                    GenderCode = "M", GenderName = "Nam", ProvinceCode = "01", ProvinceName = "Hà Nội", DistrictCode = "006", DistrictName = "Đống Đa",
                    MemberNoIntro = "HV000001", FlagIsSyncDMS = "0",
                    CreateDTimeUTC = nowUtc, CreateBy = "app@vinacore.vn", LUDTimeUTC = nowUtc, LUBy = "app@vinacore.vn",
                    ReqMemberRegisterStatus = LoyaltyConst.ReqMemberRegisterStatus.Pending,
                    Remark = "Đăng ký qua ứng dụng VinaCore App", LogLUDTimeUTC = nowUtc, LogLUBy = "app@vinacore.vn"
                },
                new ReqMemberRegisterEntity
                {
                    ReqMemberRegisterCodeSys = "RQMEM.2026.0002", NetworkID = "3253935000", OrgID = "3253935002",
                    ReqMemberRegisterCode = "DKOL-2026-0002", ReqMemberRegisterCodeOS = "HME-20260002",
                    DLCodeRegis = "DL002", RegisterDate = effStart,
                    VIN = "RLHJF100000009002", CarNo = "51K-900.02", TradeMarkName = "VINACORE", ModelName = "SANTA-FE",
                    CustomerName = "Đặng Ngọc Mai", CustomerPhoneNo = "0909333444", CustomerDateOfBirth = "1991-09-25",
                    CustomerIDNo = "079191009002", CustomerEmail = "mai.dang@gmail.com", CustomerAddress = "25 Nguyễn Thị Minh Khai, Quận 1, TP.HCM",
                    GenderCode = "F", GenderName = "Nữ", ProvinceCode = "79", ProvinceName = "TP. Hồ Chí Minh", DistrictCode = "760", DistrictName = "Quận 1",
                    FlagIsSyncDMS = "1", SyncDMSDTime = nowUtc, SyncDMSBy = "dl002@vinacoregiadinh.vn",
                    CreateDTimeUTC = nowUtc, CreateBy = "app@vinacore.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    ApproveDTimeUTC = nowUtc, ApproveBy = "dl002@vinacoregiadinh.vn",
                    ReqMemberRegisterStatus = LoyaltyConst.ReqMemberRegisterStatus.Approve,
                    Remark = "Đã đối chiếu đăng ký xe hợp lệ", LogLUDTimeUTC = nowUtc, LogLUBy = "dl002@vinacoregiadinh.vn"
                },
                new ReqMemberRegisterEntity
                {
                    ReqMemberRegisterCodeSys = "RQMEM.2026.0003", NetworkID = "3253935000", OrgID = "3253935001",
                    ReqMemberRegisterCode = "DKOL-2026-0003", ReqMemberRegisterCodeOS = "HME-20260003",
                    DLCodeRegis = "DL001", RegisterDate = effStart,
                    VIN = "RLHJF100000000001", CarNo = "30A-111.11", TradeMarkName = "VINACORE", ModelName = "SANTA-FE",
                    CustomerName = "Nguyễn Văn An", CustomerPhoneNo = "0901111111", CustomerDateOfBirth = "1990-05-15",
                    CustomerIDNo = "001090001111", CustomerEmail = "an.nguyen@gmail.com", CustomerAddress = "12 Giải Phóng, Hà Nội",
                    GenderCode = "M", GenderName = "Nam", ProvinceCode = "01", ProvinceName = "Hà Nội", DistrictCode = "009", DistrictName = "Hoàng Mai",
                    FlagIsSyncDMS = "1", SyncDMSDTime = nowUtc, SyncDMSBy = "dl001@vinacoredongdo.vn",
                    CreateDTimeUTC = nowUtc, CreateBy = "app@vinacore.vn", LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn",
                    ApproveDTimeUTC = nowUtc, ApproveBy = "dl001@vinacoredongdo.vn", FinishDTimeUTC = nowUtc, FinishBy = "admin@htv.vn",
                    ReqMemberRegisterStatus = LoyaltyConst.ReqMemberRegisterStatus.Finish,
                    Remark = "Đã hoàn tất cấp thẻ HV000001", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                }
            );
            db.ReqMemberRegisterIdAttachFiles.Add(new ReqMemberRegisterIdAttachFileEntity
            {
                ReqMemberRegisterCodeSys = "RQMEM.2026.0001", Idx = 1, NetworkID = "3253935000", OrgID = "3253935001",
                FileType = "jpg", FileName = "cccd_0001.jpg", FilePath = "/uploads/req/cccd_0001.jpg",
                LogLUDTimeUTC = nowUtc, LogLUBy = "app@vinacore.vn"
            });
            db.ReqMemberRegisterVehicleAttachFiles.Add(new ReqMemberRegisterVehicleAttachFileEntity
            {
                ReqMemberRegisterCodeSys = "RQMEM.2026.0001", Idx = 1, NetworkID = "3253935000", OrgID = "3253935001",
                FileType = "jpg", FileName = "dangkyxe_0001.jpg", FilePath = "/uploads/req/dangkyxe_0001.jpg",
                LogLUDTimeUTC = nowUtc, LogLUBy = "app@vinacore.vn"
            });
            db.ReqMemberRegisterAttachFiles.Add(new ReqMemberRegisterAttachFileEntity
            {
                ReqMemberRegisterCodeSys = "RQMEM.2026.0002", Idx = 1, NetworkID = "3253935000", OrgID = "3253935002",
                FileType = "pdf", FileName = "bienban_xacnhan.pdf", FilePath = "/uploads/req/bienban_xacnhan.pdf",
                LogLUDTimeUTC = nowUtc, LogLUBy = "dl002@vinacoregiadinh.vn"
            });
            await db.SaveChangesAsync();
        }

        // 3. Seed Prm_VoucherNewCar + Dtl + Spec
        if (!await db.PrmVoucherNewCars.AnyAsync())
        {
            db.PrmVoucherNewCars.AddRange(
                new PrmVoucherNewCarEntity
                {
                    PrmVoucherCode = "PRM-VNC-2026-01", NetworkID = "3253935000", OrgID = "3253935000",
                    PrmVoucherName = "Tặng điểm Voucher mua xe mới Quý 2026",
                    EffDateStart = effStart, EffDateEnd = LoyaltyConst.DateTimeSpecial.DateMax,
                    QtyDayLimitFDlvDate = 30, ValidityPeriod = 12, FlagAllModel = "0",
                    PointVoucherAllModel = 0, PointUseLimitAllModel = 0, PointActualVCAllModel = 0, QtyUseLimitAllModel = 1,
                    CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn", LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn",
                    ApprDTimeUTC = nowUtc, ApprBy = "admin@htv.vn", FinishDTimeUTC = nowUtc, FinishBy = "admin@htv.vn",
                    PrmVoucherStatus = LoyaltyConst.PrmStatus.Finish, Remark = "Áp dụng theo từng dòng xe Tucson/SantaFe/Creta",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                },
                new PrmVoucherNewCarEntity
                {
                    PrmVoucherCode = "PRM-VNC-2026-02", NetworkID = "3253935000", OrgID = "3253935000",
                    PrmVoucherName = "Dự thảo Voucher xe mới All Model",
                    EffDateStart = nextMonth, EffDateEnd = LoyaltyConst.DateTimeSpecial.DateMax,
                    QtyDayLimitFDlvDate = 45, ValidityPeriod = 12, FlagAllModel = "1",
                    PointVoucherAllModel = 2000, PointUseLimitAllModel = 500, PointActualVCAllModel = 2000, QtyUseLimitAllModel = 1,
                    CreateDTimeUTC = nowUtc, CreateBy = "admin@htv.vn", LUDTimeUTC = nowUtc, LUBy = "admin@htv.vn",
                    PrmVoucherStatus = LoyaltyConst.PrmStatus.Pending, Remark = "Chờ phê duyệt",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                }
            );
            db.PrmVoucherNewCarDtls.AddRange(
                new PrmVoucherNewCarDtlEntity { PrmVoucherCode = "PRM-VNC-2026-01", Idx = 1, NetworkID = "3253935000", PointVoucher = 3000, PointUseLimit = 1000, PointActualVoucher = 3000, QtyUseLimit = 1, Remark = "Nhóm SUV cao cấp", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" },
                new PrmVoucherNewCarDtlEntity { PrmVoucherCode = "PRM-VNC-2026-01", Idx = 2, NetworkID = "3253935000", PointVoucher = 1500, PointUseLimit = 500, PointActualVoucher = 1500, QtyUseLimit = 1, Remark = "Nhóm CUV/Sedan", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" }
            );
            db.PrmVoucherNewCarSpecs.AddRange(
                new PrmVoucherNewCarSpecEntity { PrmVoucherCode = "PRM-VNC-2026-01", Idx = 1, ModelCode = "SANTA-FE", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" },
                new PrmVoucherNewCarSpecEntity { PrmVoucherCode = "PRM-VNC-2026-01", Idx = 1, ModelCode = "TUCSON", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" },
                new PrmVoucherNewCarSpecEntity { PrmVoucherCode = "PRM-VNC-2026-01", Idx = 2, ModelCode = "SU2ID-CKD", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" }
            );
            await db.SaveChangesAsync();
        }

        // 4. Seed Prm_CarRecommend + Dtl + Spec
        if (!await db.PrmCarRecommends.AnyAsync())
        {
            db.PrmCarRecommends.AddRange(
                new PrmCarRecommendEntity
                {
                    PRMCRCodeSys = "PRMCR.2026.0001", NetworkID = "3253935000", OrgID = "3253935001",
                    DLCPCode = "DL001", PRMCRCode = "GT-DL001-2026", PRMCRName = "Thưởng giới thiệu mua xe DL001",
                    EffDateStart = effStart, EffDateEnd = LoyaltyConst.DateTimeSpecial.DateMax,
                    FlagAllModel = "0", PointValAllModel = 0,
                    CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn", LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn",
                    ApprDTimeUTC = nowUtc, ApprBy = "dl001@vinacoredongdo.vn", FinishDTimeUTC = nowUtc, FinishBy = "admin@htv.vn",
                    PRMCRStatus = LoyaltyConst.PrmStatus.Finish, Remark = "Giới thiệu thành công nhận điểm thưởng",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                },
                new PrmCarRecommendEntity
                {
                    PRMCRCodeSys = "PRMCR.2026.0002", NetworkID = "3253935000", OrgID = "3253935002",
                    DLCPCode = "DL002", PRMCRCode = "GT-DL002-2026", PRMCRName = "Dự thảo giới thiệu mua xe DL002",
                    EffDateStart = nextMonth, EffDateEnd = LoyaltyConst.DateTimeSpecial.DateMax,
                    FlagAllModel = "1", PointValAllModel = 1200,
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    PRMCRStatus = LoyaltyConst.PrmStatus.Pending, Remark = "Chờ duyệt",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "dl002@vinacoregiadinh.vn"
                }
            );
            db.PrmCarRecommendDtls.Add(new PrmCarRecommendDtlEntity
            {
                PRMCRCodeSys = "PRMCR.2026.0001", Idx = 1, NetworkID = "3253935000", OrgID = "3253935001",
                PointVal = 1500, PRMCRStatusDtl = LoyaltyConst.PrmStatus.Finish, Remark = "Thưởng giới thiệu SUV",
                LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
            });
            db.PrmCarRecommendSpecs.AddRange(
                new PrmCarRecommendSpecEntity { PRMCRCodeSys = "PRMCR.2026.0001", Idx = 1, ModelCode = "SANTA-FE", NetworkID = "3253935000", OrgID = "3253935001", PRMCRStatusSpec = LoyaltyConst.PrmStatus.Finish, LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" },
                new PrmCarRecommendSpecEntity { PRMCRCodeSys = "PRMCR.2026.0001", Idx = 1, ModelCode = "TUCSON", NetworkID = "3253935000", OrgID = "3253935001", PRMCRStatusSpec = LoyaltyConst.PrmStatus.Finish, LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" }
            );
            await db.SaveChangesAsync();
        }

        // 5. Seed Prm_CarNew + Dtl + Spec
        if (!await db.PrmCarNews.AnyAsync())
        {
            db.PrmCarNews.AddRange(
                new PrmCarNewEntity
                {
                    PRMCNCodeSys = "PRMCN.2026.0001", NetworkID = "3253935000", OrgID = "3253935001",
                    DLCPCode = "DL001", PRMCNCode = "XM-DL001-2026", PRMCNName = "Tặng điểm mua xe mới DL001",
                    EffDateStart = effStart, EffDateEnd = LoyaltyConst.DateTimeSpecial.DateMax,
                    FlagAllModel = "0", PointValAllModel = 0,
                    CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn", LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn",
                    ApprDTimeUTC = nowUtc, ApprBy = "dl001@vinacoredongdo.vn", FinishDTimeUTC = nowUtc, FinishBy = "admin@htv.vn",
                    PRMCNStatus = LoyaltyConst.PrmStatus.Finish, Remark = "Ưu đãi mở thẻ khi mua xe mới",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
                },
                new PrmCarNewEntity
                {
                    PRMCNCodeSys = "PRMCN.2026.0002", NetworkID = "3253935000", OrgID = "3253935002",
                    DLCPCode = "DL002", PRMCNCode = "XM-DL002-2026", PRMCNName = "Dự thảo mua xe mới DL002",
                    EffDateStart = nextMonth, EffDateEnd = LoyaltyConst.DateTimeSpecial.DateMax,
                    FlagAllModel = "1", PointValAllModel = 1000,
                    CreateDTimeUTC = nowUtc, CreateBy = "dl002@vinacoregiadinh.vn", LUDTimeUTC = nowUtc, LUBy = "dl002@vinacoregiadinh.vn",
                    PRMCNStatus = LoyaltyConst.PrmStatus.Pending, Remark = "Chờ duyệt",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "dl002@vinacoregiadinh.vn"
                }
            );
            db.PrmCarNewDtls.Add(new PrmCarNewDtlEntity
            {
                PRMCNCodeSys = "PRMCN.2026.0001", Idx = 1, NetworkID = "3253935000", OrgID = "3253935001",
                PointVal = 2000, PRMCNStatusDtl = LoyaltyConst.PrmStatus.Finish, Remark = "Tặng điểm SUV mới",
                LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn"
            });
            db.PrmCarNewSpecs.AddRange(
                new PrmCarNewSpecEntity { PRMCNCodeSys = "PRMCN.2026.0001", Idx = 1, ModelCode = "SANTA-FE", NetworkID = "3253935000", OrgID = "3253935001", PRMCNStatusSpec = LoyaltyConst.PrmStatus.Finish, LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" },
                new PrmCarNewSpecEntity { PRMCNCodeSys = "PRMCN.2026.0001", Idx = 1, ModelCode = "TUCSON", NetworkID = "3253935000", OrgID = "3253935001", PRMCNStatusSpec = LoyaltyConst.PrmStatus.Finish, LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave7Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).ToString("yyyy-MM-dd");
        var effStart = "2023-07-01";
        var effEnd = LoyaltyConst.DateTimeSpecial.DateMax;
        var nextYearEnd = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow);

        // 1. Seed Mst_ParamSys (UNITPOINTTOMONEY = 1000 VNĐ/điểm hoặc 1 tùy cấu hình; Transaction.AddPoint.cs:269 nhân PointBuyCar * ParamValue)
        if (!await db.MstParamSyss.AnyAsync())
        {
            db.MstParamSyss.AddRange(
                new MstParamSysEntity { ParamCode = "UNITPOINTTOMONEY", NetworkID = "3253935000", ParamValue = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstParamSysEntity { ParamCode = "TS01", NetworkID = "3253935000", ParamValue = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 2. Seed Mst_ExpenseType + Mst_PolicyExpenseType
        if (!await db.MstExpenseTypes.AnyAsync())
        {
            db.MstExpenseTypes.AddRange(
                new MstExpenseTypeEntity { ExpenseType = "ROREPAIR", NetworkID = "3253935000", ExpenseTypeName = "Khách hàng thanh toán sửa chữa (RO)", FlagActive = "1", Remark = "Tính điểm + xét hạng + lượt DV + chiết khấu", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstExpenseTypeEntity { ExpenseType = "INSURANCE", NetworkID = "3253935000", ExpenseTypeName = "Bảo hiểm thanh toán", FlagActive = "1", Remark = "Tính điểm 50% không áp chiết khấu", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstExpenseTypeEntity { ExpenseType = "WARRANTY", NetworkID = "3253935000", ExpenseTypeName = "Bảo hành hãng", FlagActive = "1", Remark = "Không tính điểm", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstPolicyExpenseTypes.AnyAsync())
        {
            db.MstPolicyExpenseTypes.AddRange(
                new MstPolicyExpenseTypeEntity
                {
                    PolicyExpenseTypeNo = "PET-2026", ExpenseType = "ROREPAIR", NetworkID = "3253935000",
                    ExpenseTypeNameActual = "Sửa chữa dịch vụ KH thanh toán", ExpenseTypeName = "Khách hàng thanh toán",
                    FlagPoint = "1", AmountRate = 1.0, MaxRankReviewPoint = 500000, MaxAccumulationPoint = 500000,
                    FlagCountService = "1", FlagPointRank = "1", FlagDiscount = "1", DiscountRate = 100.0,
                    FlagActive = "1", Remark = "Áp dụng toàn phần cho KH thanh toán trực tiếp", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstPolicyExpenseTypeEntity
                {
                    PolicyExpenseTypeNo = "PET-2026", ExpenseType = "INSURANCE", NetworkID = "3253935000",
                    ExpenseTypeNameActual = "Bảo hiểm thanh toán", ExpenseTypeName = "Bảo hiểm",
                    FlagPoint = "1", AmountRate = 0.5, MaxRankReviewPoint = 200000, MaxAccumulationPoint = 200000,
                    FlagCountService = "0", FlagPointRank = "1", FlagDiscount = "0", DiscountRate = 0.0,
                    FlagActive = "1", Remark = "Tích điểm 50%, không chiết khấu", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstPolicyExpenseTypeEntity
                {
                    PolicyExpenseTypeNo = "PET-2026", ExpenseType = "WARRANTY", NetworkID = "3253935000",
                    ExpenseTypeNameActual = "Bảo hành hãng", ExpenseTypeName = "Bảo hành",
                    FlagPoint = "0", AmountRate = 0.0, MaxRankReviewPoint = 0, MaxAccumulationPoint = 0,
                    FlagCountService = "0", FlagPointRank = "0", FlagDiscount = "0", DiscountRate = 0.0,
                    FlagActive = "1", Remark = "Không tính điểm", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        // 3. Seed Mst_PolicyMoneyToPointService + Mst_PolicyMoneyToPointServiceDtl
        if (!await db.MstPolicyMoneyToPointServices.AnyAsync())
        {
            db.MstPolicyMoneyToPointServices.Add(new MstPolicyMoneyToPointServiceEntity
            {
                PolicyCode = "PMPS-2026", NetworkID = "3253935000", EffDateStart = effStart, EffDateEnd = effEnd,
                FlagActive = "1", Remark = "Chính sách quy đổi điểm dịch vụ chuẩn 2026", LogLUBy = "SYSTEM", LogLUDTimeUTC = nowUtc
            });
            db.MstPolicyMoneyToPointServiceDtls.AddRange(
                new MstPolicyMoneyToPointServiceDtlEntity { PolicyCode = "PMPS-2026", CardType = "I", NetworkID = "3253935000", ConvertValue = 1000, ConvertPoint = 1, ValueRankCardType = 500000, DiscountRate = 0, FlagActive = "1", Remark = "Hạng I: 1đ/1.000đ, 0% CK", LogLUBy = "SYSTEM", LogLUDTimeUTC = nowUtc },
                new MstPolicyMoneyToPointServiceDtlEntity { PolicyCode = "PMPS-2026", CardType = "N", NetworkID = "3253935000", ConvertValue = 1000, ConvertPoint = 1, ValueRankCardType = 500000, DiscountRate = 3, FlagActive = "1", Remark = "Hạng N: 1đ/1.000đ, 3% CK", LogLUBy = "SYSTEM", LogLUDTimeUTC = nowUtc },
                new MstPolicyMoneyToPointServiceDtlEntity { PolicyCode = "PMPS-2026", CardType = "S", NetworkID = "3253935000", ConvertValue = 1000, ConvertPoint = 2, ValueRankCardType = 500000, DiscountRate = 5, FlagActive = "1", Remark = "Hạng S: 2đ/1.000đ, 5% CK", LogLUBy = "SYSTEM", LogLUDTimeUTC = nowUtc },
                new MstPolicyMoneyToPointServiceDtlEntity { PolicyCode = "PMPS-2026", CardType = "G", NetworkID = "3253935000", ConvertValue = 1000, ConvertPoint = 3, ValueRankCardType = 500000, DiscountRate = 8, FlagActive = "1", Remark = "Hạng G: 3đ/1.000đ, 8% CK", LogLUBy = "SYSTEM", LogLUDTimeUTC = nowUtc },
                new MstPolicyMoneyToPointServiceDtlEntity { PolicyCode = "PMPS-2026", CardType = "P", NetworkID = "3253935000", ConvertValue = 1000, ConvertPoint = 5, ValueRankCardType = 500000, DiscountRate = 10, FlagActive = "1", Remark = "Hạng P: 5đ/1.000đ, 10% CK", LogLUBy = "SYSTEM", LogLUDTimeUTC = nowUtc }
            );
            await db.SaveChangesAsync();
        }

        // 4. Seed Mst_BirthPolicy + Mst_BirthPolicyDtl
        if (!await db.MstBirthPolicies.AnyAsync())
        {
            db.MstBirthPolicies.Add(new MstBirthPolicyEntity
            {
                BirthPolicyNo = "BP-2026", NetworkID = "3253935000", ParamPrType = "BIRTHDAY",
                BirthPolicyName = "Chính sách Tặng điểm & Voucher Sinh nhật 2026",
                EffDateStart = effStart, EffDateEnd = effEnd,
                FlagActive = "1", FlagPoint = "1", FlagVoucher = "1",
                Remark = "Tặng điểm + voucher sinh nhật cho hội viên kích hoạt",
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.MstBirthPolicyDtls.AddRange(
                new MstBirthPolicyDtlEntity { BirthPolicyNo = "BP-2026", CardType = "I", NetworkID = "3253935000", Point = 200, VoucherValue = 200, VoucherExpireDays = 90, Remark = "Hạng I", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstBirthPolicyDtlEntity { BirthPolicyNo = "BP-2026", CardType = "N", NetworkID = "3253935000", Point = 300, VoucherValue = 300, VoucherExpireDays = 90, Remark = "Hạng N", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstBirthPolicyDtlEntity { BirthPolicyNo = "BP-2026", CardType = "S", NetworkID = "3253935000", Point = 500, VoucherValue = 500, VoucherExpireDays = 90, Remark = "Hạng S", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstBirthPolicyDtlEntity { BirthPolicyNo = "BP-2026", CardType = "G", NetworkID = "3253935000", Point = 1000, VoucherValue = 1000, VoucherExpireDays = 90, Remark = "Hạng G", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstBirthPolicyDtlEntity { BirthPolicyNo = "BP-2026", CardType = "P", NetworkID = "3253935000", Point = 2000, VoucherValue = 2000, VoucherExpireDays = 90, Remark = "Hạng P", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 5. Seed Crd_DealSerRO + Dtl + SERVICETURN + Crd_MemberDiscountTransaction + RptPE_CrdTransationDeCreaseInst
        if (!await db.CrdDealSerRos.AnyAsync())
        {
            db.CrdDealSerRos.Add(new CrdDealSerRoEntity
            {
                DealSerRONo = "RO-2026-0001", NetworkID = "3253935000", OrgID = "3253935001", DLCode = "DL001",
                MemberNo = "HV000007", CardNo = "HV000007-01", DealPointType = LoyaltyConst.DealPointType.Consumption,
                CardType = "G", CardTypeExpect = "G", PolicyCode = "PMPS-2026", ParamCode = "UNITPOINTTOMONEY",
                TotalAmountRO = 15000000, AmountRO = 15000000, AmountUse = 500, AmountEnd = 2800, AmountTotal = 45000,
                PointTotal = 45000, PointAvail = 2800, PointEnd = 3300, PointRankTotal = 45000,
                PolicyPointUnit = 3, PolicyAmountUnit = 1000, ParamPointUnit = 1, ParamAmountUnit = 1,
                PointConsumptionPrm = 0, PointVoucher = 0, PointActualVoucher = 0,
                TotalDiscount = 1200000, TotalAmountForDC = 15000000, EffDateEnd = nextYearEnd,
                DealSerROStatus = LoyaltyConst.CardStatus.Approve, FlagOnlyPoint = "0",
                Remark = "Bảo dưỡng định kỳ 40.000km mẫu", CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn",
                LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn", ApprDTimeUTC = nowUtc, ApprBy = "dl001@vinacoredongdo.vn",
                LogLUDTimeUTC = nowUtc, LogLUBy = "dl001@vinacoredongdo.vn", FlagNoServiceTurn = "0"
            });
            db.CrdDealSerRoDtls.Add(new CrdDealSerRoDtlEntity
            {
                DealSerRONo = "RO-2026-0001", ExpenseType = "ROREPAIR", NetworkID = "3253935000", OrgID = "3253935001",
                PolicyExpenseTypeNo = "PET-2026", Amount = 15000000, FlagPoint = "1", AmountRate = 1.0,
                FlagDiscount = "1", DiscountRate = 100.0, AmountForDC = 15000000,
                FunctionName = "Crd_DealSerRO_Add", FunctionActionType = "ADD", RefType = "CRD_DEALSERRO",
                DealSerROStatusDtl = LoyaltyConst.CardStatus.Approve, CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn",
                LogLUDTimeUTC = nowUtc, LogLUBy = "dl001@vinacoredongdo.vn"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.CrdCardTransactions.AnyAsync(t => t.DealPointType == LoyaltyConst.DealPointType.Serviceturn && t.RefNo == "RO-2026-0001"))
        {
            db.CrdCardTransactions.Add(new CrdCardTransactionEntity
            {
                RefNo = "RO-2026-0001", ProjectCode = "LOYALTY", NetworkID = "3253935000", OrgID = "3253935001",
                DLCode = "DL001", MemberNo = "HV000007", CardNo = "HV000007-01",
                CardSourceCode = LoyaltyConst.CardSourceCode.New, CardTypeUse = "G", CardTypeInit = "G",
                DealPointType = LoyaltyConst.DealPointType.Serviceturn, EffDateStart = today, EffDateEnd = nextYearEnd,
                PointChTotal = 0, AmountChTotal = 0, QtyVisitChTotal = 1,
                PointRef = 0, AmountRef = 15000000, AmountAvailPrevious = 3300,
                PolicyPointUnit = 3, PolicyAmountUnit = 1000, ParamPointUnit = 1, ParamAmountUnit = 1, ParamCode = "UNITPOINTTOMONEY",
                FlagViewUI = "1", FlagPoint = "0", FlagAmount = "1",
                FunctionName = "Crd_DealSerRO_Add", FunctionActionType = "ADD", FunctionRemark = "Ghi nhận lượt dịch vụ RO-2026-0001",
                RefType = "CRD_DEALSERRO", RefCode07 = "RO-2026-0001",
                CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn", LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn",
                LogLUDTimeUTC = nowUtc, LogLUBy = "dl001@vinacoredongdo.vn"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.CrdMemberDiscountTransactions.AnyAsync())
        {
            db.CrdMemberDiscountTransactions.Add(new CrdMemberDiscountTransactionEntity
            {
                RefNo = "RO-2026-0001", NetworkID = "3253935000", OrgID = "3253935001", DLCode = "DL001",
                MemberNo = "HV000007", CardNo = "HV000007-01", CardTypeUse = "G", CardTypeInit = "G", CardTypeApply = "G",
                DealPointType = LoyaltyConst.DealPointType.DiscountRO, PolicyCode = "PMPS-2026", PolicyDiscountRate = 8.0,
                FlagExceptionally = "0", EffDateStart = today, EffDateEnd = nextYearEnd,
                PointChTotal = 1200000, AmountForDC = 15000000, CreateDate = today,
                CreateDTimeUTC = nowUtc, CreateBy = "dl001@vinacoredongdo.vn",
                LUDTimeUTC = nowUtc, LUBy = "dl001@vinacoredongdo.vn", LogLUDTimeUTC = nowUtc, LogLUBy = "dl001@vinacoredongdo.vn"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.RptPeCrdTransationDeCreaseInsts.AnyAsync())
        {
            var icTx = await db.CrdCardTransactions.AsNoTracking()
                .Where(t => t.MemberNo == "HV000007" && (t.AmountChTotal ?? 0) > 0)
                .OrderBy(t => t.AutoId)
                .FirstOrDefaultAsync();
            var dcTx = await db.CrdCardTransactions.AsNoTracking()
                .Where(t => t.MemberNo == "HV000007" && t.DealPointType == LoyaltyConst.DealPointType.PointUse)
                .OrderBy(t => t.AutoId)
                .FirstOrDefaultAsync();
            if (icTx != null && dcTx != null)
            {
                db.RptPeCrdTransationDeCreaseInsts.Add(new RptPeCrdTransationDeCreaseInstEntity
                {
                    RptPEPDCInstNo = "DTB-2026-0001",
                    MemberNo = "HV000007",
                    CardNo = "HV000007-01",
                    RefNoIC = icTx.AutoId.ToString(),
                    RefNoDC = dcTx.AutoId.ToString(),
                    NetworkID = "3253935000",
                    PointDeCrease = Math.Abs(dcTx.AmountChTotal ?? 500),
                    PeriodMonth = monthStart,
                    CreateDTimeUTC = nowUtc,
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                });
                await db.SaveChangesAsync();
            }
        }
    }

    // =========================================================================
    // Wave 8 Seed: Customer_DynamicField, InvF_TempPrint, Mst_TempPrintType,
    // Map_DealerDiscount, Mst_NotifyType, Mst_ManageNotify, Map_UserInNotifyType,
    // Mst_Province, Mst_District, Mst_Agent, Mst_Area
    // =========================================================================
    private static async Task SeedWave8Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        // 1. Customer_DynamicField
        if (!await db.CustomerDynamicFields.AnyAsync())
        {
            db.CustomerDynamicFields.AddRange(
                new CustomerDynamicFieldEntity
                {
                    OrgID = "3253935000",
                    NetworkID = "3253935000",
                    Detail = "[{\"Code\":\"CustomerHobby\",\"Title\":\"Sở thích khách hàng\",\"DataType\":1,\"ControlType\":1,\"DefaultValue\":\"\"},{\"Code\":\"PreferredServiceAdvisor\",\"Title\":\"Cố vấn dịch vụ ưu tiên\",\"DataType\":1,\"ControlType\":1,\"DefaultValue\":\"\"}]",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                },
                new CustomerDynamicFieldEntity
                {
                    OrgID = "3253935001",
                    NetworkID = "3253935000",
                    Detail = "[{\"Code\":\"AnnualKm\",\"Title\":\"Số km bình quân/năm\",\"DataType\":2,\"ControlType\":1,\"DefaultValue\":\"15000\"}]",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        // 2. Mst_TempPrintType + InvF_TempPrint
        if (!await db.MstTempPrintTypes.AnyAsync())
        {
            db.MstTempPrintTypes.AddRange(
                new MstTempPrintTypeEntity { TempPrintType = "CARD", NetworkID = "3253935000", TempPrintName = "Mẫu in thẻ hội viên", Remark = "Thẻ thành viên Loyalty", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstTempPrintTypeEntity { TempPrintType = "RO", NetworkID = "3253935000", TempPrintName = "Mẫu in phiếu báo giá / RO", Remark = "Báo giá & lệnh sửa chữa", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstTempPrintTypeEntity { TempPrintType = "VOUCHER", NetworkID = "3253935000", TempPrintName = "Mẫu in phiếu Voucher", Remark = "E-Voucher ưu đãi", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InvFTempPrints.AnyAsync())
        {
            db.InvFTempPrints.AddRange(
                new InvFTempPrintEntity
                {
                    IF_TempPrintNo = "TP-RO-2026-01",
                    NetworkID = "3253935000",
                    OrgID = "3253935001",
                    TempPrintType = "RO",
                    IF_TempPrintName = "Mẫu in Phiếu dịch vụ VinaCore Đông Đô",
                    LogoFilePath = "/images/vinacore-logo.png",
                    BackgroundFilePath = "/images/ro-bg.png",
                    TempPrintBody = "<div class='print-doc'><h3>PHIẾU DỊCH VỤ {{DealSerRONo}}</h3><p>Hội viên: {{MemberName}} ({{MemberNo}})</p></div>",
                    NNTName = "Công ty CP VinaCore Đông Đô",
                    NNTAddress = "Số 987 Tam Trinh, Hoàng Mai, Hà Nội",
                    NNTPhone = "02436451111",
                    NNTFax = "02436451112",
                    NNTEmail = "cskh@vinacoredongdo.vn",
                    NNTWebsite = "https://vinacoredongdo.vn",
                    NNTBankName = "Vietcombank Hà Nội",
                    NNTAccNo = "0011001234567",
                    CreateDTimeUTC = nowUtc,
                    CreateBy = "SYSTEM",
                    Remark = "Mẫu in chuẩn 2026",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                },
                new InvFTempPrintEntity
                {
                    IF_TempPrintNo = "TP-VC-2026-01",
                    NetworkID = "3253935000",
                    OrgID = "3253935000",
                    TempPrintType = "VOUCHER",
                    IF_TempPrintName = "Mẫu in Voucher Sinh nhật HTV",
                    LogoFilePath = "/images/htv-logo.png",
                    TempPrintBody = "<div class='print-doc'><h3>E-VOUCHER {{VoucherNo}}</h3><p>Giá trị: {{PointVCTotal}}</p></div>",
                    NNTName = "Công ty CP Liên doanh Ô tô VinaCore Auto VN",
                    NNTAddress = "KCN Gián Khẩu, Gia Viễn, Ninh Bình",
                    NNTPhone = "1900561212",
                    NNTEmail = "loyalty@vinacore.vn",
                    CreateDTimeUTC = nowUtc,
                    CreateBy = "SYSTEM",
                    Remark = "Mẫu voucher mặc định toàn mạng lưới",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        // 3. Map_DealerDiscount
        if (!await db.MapDealerDiscounts.AnyAsync())
        {
            db.MapDealerDiscounts.AddRange(
                new MapDealerDiscountEntity { DLCode = "DL001", DiscountCode = "DC_RO_STD", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MapDealerDiscountEntity { DLCode = "DL001", DiscountCode = "DC_VIP_GOLD", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MapDealerDiscountEntity { DLCode = "DL002", DiscountCode = "DC_RO_STD", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 4. Mst_NotifyType + Mst_ManageNotify + Map_UserInNotifyType
        if (!await db.MstNotifyTypes.AnyAsync())
        {
            db.MstNotifyTypes.AddRange(
                new MstNotifyTypeEntity { NotifyType = "MemberApproved", NotifyDesc = "Duyệt hồ sơ hội viên", DefaultActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstNotifyTypeEntity { NotifyType = "RankChanged", NotifyDesc = "Thay đổi hạng thẻ hội viên", DefaultActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstNotifyTypeEntity { NotifyType = "DealSerROCreated", NotifyDesc = "Phát sinh báo giá dịch vụ RO", DefaultActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstNotifyTypeEntity { NotifyType = "BirthdayVoucher", NotifyDesc = "Phát hành voucher sinh nhật", DefaultActive = "0", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstManageNotifies.AnyAsync())
        {
            db.MstManageNotifies.AddRange(
                new MstManageNotifyEntity { UserCode = "admin@htv.vn", UserName = "Quản trị HTV", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstManageNotifyEntity { UserCode = "dl001@vinacoredongdo.vn", UserName = "Admin VinaCore Đông Đô", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MapUserInNotifyTypes.AnyAsync())
        {
            db.MapUserInNotifyTypes.AddRange(
                new MapUserInNotifyTypeEntity { UserCode = "admin@htv.vn", NotifyType = "MemberApproved", FlagNotify = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MapUserInNotifyTypeEntity { UserCode = "admin@htv.vn", NotifyType = "RankChanged", FlagNotify = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MapUserInNotifyTypeEntity { UserCode = "admin@htv.vn", NotifyType = "DealSerROCreated", FlagNotify = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MapUserInNotifyTypeEntity { UserCode = "admin@htv.vn", NotifyType = "BirthdayVoucher", FlagNotify = "0", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MapUserInNotifyTypeEntity { UserCode = "dl001@vinacoredongdo.vn", NotifyType = "MemberApproved", FlagNotify = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MapUserInNotifyTypeEntity { UserCode = "dl001@vinacoredongdo.vn", NotifyType = "DealSerROCreated", FlagNotify = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 5. Mst_Province + Mst_District + Mst_Agent
        if (!await db.MstProvinces.AnyAsync())
        {
            db.MstProvinces.AddRange(
                new MstProvinceEntity { ProvinceCode = "01", NetworkID = "3253935000", ProvinceName = "Thành phố Hà Nội", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstProvinceEntity { ProvinceCode = "79", NetworkID = "3253935000", ProvinceName = "Thành phố Hồ Chí Minh", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstProvinceEntity { ProvinceCode = "48", NetworkID = "3253935000", ProvinceName = "Thành phố Đà Nẵng", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstDistricts.AnyAsync())
        {
            db.MstDistricts.AddRange(
                new MstDistrictEntity { ProvinceCode = "01", DistrictCode = "005", NetworkID = "3253935000", DistrictName = "Quận Cầu Giấy", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstDistrictEntity { ProvinceCode = "01", DistrictCode = "009", NetworkID = "3253935000", DistrictName = "Quận Thanh Xuân", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstDistrictEntity { ProvinceCode = "79", DistrictCode = "760", NetworkID = "3253935000", DistrictName = "Quận 1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstDistrictEntity { ProvinceCode = "79", DistrictCode = "765", NetworkID = "3253935000", DistrictName = "Quận Bình Thạnh", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstDistrictEntity { ProvinceCode = "48", DistrictCode = "492", NetworkID = "3253935000", DistrictName = "Quận Hải Châu", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstAgents.AnyAsync())
        {
            db.MstAgents.AddRange(
                new MstAgentEntity { AgentCode = "AG001", NetworkID = "3253935000", ProvinceCode = "01", DistrictCode = "009", AgentName = "Agent Hà Nội - Thanh Xuân", AgentAddress = "102 Nguyễn Trãi, Thanh Xuân, Hà Nội", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstAgentEntity { AgentCode = "AG002", NetworkID = "3253935000", ProvinceCode = "79", DistrictCode = "765", AgentName = "Agent TP.HCM - Bình Thạnh", AgentAddress = "245 Điện Biên Phủ, Bình Thạnh, TP.HCM", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 6. Mst_Area
        if (!await db.MstAreas.AnyAsync())
        {
            db.MstAreas.AddRange(
                new MstAreaEntity { OrgID = "3253935000", AreaCode = "ALL", NetworkID = "3253935000", AreaCodeParent = null, AreaBUCode = "ALL", AreaBUPattern = "ALL%", AreaLevel = 1, AreaName = "Toàn quốc", AreaDesc = "Vùng gốc toàn hệ thống", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstAreaEntity { OrgID = "3253935000", AreaCode = "NORTH", NetworkID = "3253935000", AreaCodeParent = "ALL", AreaBUCode = "ALL.NORTH", AreaBUPattern = "ALL.NORTH%", AreaLevel = 2, AreaName = "Miền Bắc", AreaDesc = "Khu vực các tỉnh phía Bắc", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstAreaEntity { OrgID = "3253935000", AreaCode = "CENTRAL", NetworkID = "3253935000", AreaCodeParent = "ALL", AreaBUCode = "ALL.CENTRAL", AreaBUPattern = "ALL.CENTRAL%", AreaLevel = 2, AreaName = "Miền Trung", AreaDesc = "Khu vực miền Trung - Tây Nguyên", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstAreaEntity { OrgID = "3253935000", AreaCode = "SOUTH", NetworkID = "3253935000", AreaCodeParent = "ALL", AreaBUCode = "ALL.SOUTH", AreaBUPattern = "ALL.SOUTH%", AreaLevel = 2, AreaName = "Miền Nam", AreaDesc = "Khu vực phía Nam", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstAreaEntity { OrgID = "3253935001", AreaCode = "NORTH", NetworkID = "3253935000", AreaCodeParent = null, AreaBUCode = "NORTH", AreaBUPattern = "NORTH%", AreaLevel = 1, AreaName = "Miền Bắc (Chi nhánh DL001)", AreaDesc = "Phạm vi khu vực của Org DL001", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }
    }

    // =========================================================================
    // Wave 9 Seed: Mst_CarBrand, Mst_CarModel, Mst_CertificateGroup,
    // Mst_ColumnConfig, Mst_Country (Mst_BirthPolicy*, Mst_CustomerInArea,
    // Mst_CustomerInCustomerGroup đã được seed ở Wave 5 & Wave 7)
    // =========================================================================
    private static async Task SeedWave9Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        // 1. Mst_CarBrand
        if (!await db.MstCarBrands.AnyAsync())
        {
            db.MstCarBrands.AddRange(
                new MstCarBrandEntity { BrandCode = "VINACORE", NetworkID = "3253935000", BrandName = "VinaCore", FlagActive = "1", Remark = "Nhãn hiệu xe chủ lực VinaCore Auto", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCarBrandEntity { BrandCode = "GENESIS", NetworkID = "3253935000", BrandName = "Genesis", FlagActive = "1", Remark = "Dòng xe hạng sang Genesis", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCarBrandEntity { BrandCode = "OTHER", NetworkID = "3253935000", BrandName = "Hãng khác", FlagActive = "1", Remark = "Xe ngoài hãng bảo dưỡng tại xưởng", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 2. Mst_CarModel
        if (!await db.MstCarModels.AnyAsync())
        {
            db.MstCarModels.AddRange(
                new MstCarModelEntity { ModelCode = "ACCENT", NetworkID = "3253935000", BrandCode = "VINACORE", ModelName = "VinaCore Sedan", FlagActive = "1", Remark = "Sedan hạng B", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCarModelEntity { ModelCode = "CRETA", NetworkID = "3253935000", BrandCode = "VINACORE", ModelName = "VinaCore CUV", FlagActive = "1", Remark = "B-SUV", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCarModelEntity { ModelCode = "TUCSON", NetworkID = "3253935000", BrandCode = "VINACORE", ModelName = "VinaCore SUV", FlagActive = "1", Remark = "C-SUV", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCarModelEntity { ModelCode = "SANTAFE", NetworkID = "3253935000", BrandCode = "VINACORE", ModelName = "VinaCore SUV-D", FlagActive = "1", Remark = "D-SUV", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCarModelEntity { ModelCode = "G80", NetworkID = "3253935000", BrandCode = "GENESIS", ModelName = "Genesis G80", FlagActive = "1", Remark = "Sedan hạng sang", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 3. Mst_CertificateGroup
        if (!await db.MstCertificateGroups.AnyAsync())
        {
            db.MstCertificateGroups.AddRange(
                new MstCertificateGroupEntity { CertificateGroupCode = "CCCD", NetworkID = "3253935000", CertificateGroupName = "Căn cước công dân", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCertificateGroupEntity { CertificateGroupCode = "CMND", NetworkID = "3253935000", CertificateGroupName = "Chứng minh nhân dân", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCertificateGroupEntity { CertificateGroupCode = "PASSPORT", NetworkID = "3253935000", CertificateGroupName = "Hộ chiếu", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCertificateGroupEntity { CertificateGroupCode = "GPLX", NetworkID = "3253935000", CertificateGroupName = "Giấy phép lái xe", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 4. Mst_ColumnConfig
        if (!await db.MstColumnConfigs.AnyAsync())
        {
            db.MstColumnConfigs.AddRange(
                new MstColumnConfigEntity { OrgID = "3253935000", NetworkID = "3253935000", ColumnConfigGrpCode = "LOYALTY_DEFAULT", TableName = "Crd_Member", ColumnName = "MemberName", ColumnFormat = "UPPER_TRIM", ColumnDesc = "Họ tên hội viên", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstColumnConfigEntity { OrgID = "3253935000", NetworkID = "3253935000", ColumnConfigGrpCode = "LOYALTY_DEFAULT", TableName = "Crd_Member", ColumnName = "DateOfBirth", ColumnFormat = "yyyy-MM-dd", ColumnDesc = "Ngày sinh hội viên", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstColumnConfigEntity { OrgID = "3253935000", NetworkID = "3253935000", ColumnConfigGrpCode = "LOYALTY_DEFAULT", TableName = "Crd_CardTransaction", ColumnName = "PointChTotal", ColumnFormat = "#,##0", ColumnDesc = "Số điểm giao dịch", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstColumnConfigEntity { OrgID = "3253935001", NetworkID = "3253935000", ColumnConfigGrpCode = "DEALER_DEFAULT", TableName = "Crd_Member", ColumnName = "MemberName", ColumnFormat = "TITLE_CASE", ColumnDesc = "Họ tên hội viên chi nhánh DL001", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        // 5. Mst_Country
        if (!await db.MstCountries.AnyAsync())
        {
            db.MstCountries.AddRange(
                new MstCountryEntity { CountryCode = "VN", NetworkID = "3253935000", CountryName = "Việt Nam", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCountryEntity { CountryCode = "KR", NetworkID = "3253935000", CountryName = "Hàn Quốc", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCountryEntity { CountryCode = "JP", NetworkID = "3253935000", CountryName = "Nhật Bản", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCountryEntity { CountryCode = "US", NetworkID = "3253935000", CountryName = "Hoa Kỳ", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }
    }

    // =========================================================================
    // Wave 10 Seed: Mst_ParamPromotionType, Mst_ParamPromotion
    // (Mst_RankPolicy, Mst_PromotionProgram*, Mst_PolicyMoneyToPointService*,
    // Mst_PolicyExpenseType, Mst_ExpenseType, Mst_ParamSys, Mst_Province
    // đã được seed ở Wave 2, 3, 7, 8)
    // =========================================================================
    private static async Task SeedWave10Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        if (!await db.MstParamPromotionTypes.AnyAsync())
        {
            db.MstParamPromotionTypes.AddRange(
                new MstParamPromotionTypeEntity { ParamPrType = "BIRTHDAY", NetworkID = "3253935000", ParamPrTypeName = "Ưu đãi sinh nhật hội viên", FlagActive = "1", Remark = "Áp dụng quanh ngày sinh nhật", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstParamPromotionTypeEntity { ParamPrType = "SERVICE", NetworkID = "3253935000", ParamPrTypeName = "Ưu đãi dịch vụ định kỳ", FlagActive = "1", Remark = "Áp dụng theo kỳ khuyến mại", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstParamPromotionTypeEntity { ParamPrType = "HOLIDAY", NetworkID = "3253935000", ParamPrTypeName = "Ưu đãi dịp lễ", FlagActive = "1", Remark = "Áp dụng theo dịp lễ lớn", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstParamPromotions.AnyAsync())
        {
            db.MstParamPromotions.AddRange(
                new MstParamPromotionEntity { PrProgramCode = "PRM-WASH-2026", ParamPrType = "SERVICE", NetworkID = "3253935000", PrProgramName = "Tặng gói rửa xe & khử khuẩn 2026", QtyDateBefore = 7, QtyDateAfter = 14, FlagActive = "1", Remark = "Cho phép đặt lịch trước 7 ngày, sau 14 ngày", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }
    }

    // =========================================================================
    // Wave 11 Seed: Mst_GovIDType, Mst_PurchaseType, Rpt_MasterData,
    // Rpt_MasterDataSpec, Sys_Group, Sys_Object, Sys_Access
    // (Mst_District, Mst_TempPrintType đã được seed ở Wave 8)
    // =========================================================================
    private static async Task SeedWave11Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        if (!await db.MstGovIDTypes.AnyAsync())
        {
            db.MstGovIDTypes.AddRange(
                new MstGovIDTypeEntity { GovIDType = "CCCD", NetworkID = "3253935000", GovIDTypeName = "Căn cước công dân", Remark = "Thẻ căn cước công dân gắn chip", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGovIDTypeEntity { GovIDType = "CMND", NetworkID = "3253935000", GovIDTypeName = "Chứng minh nhân dân", Remark = "CMND 9/12 số", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGovIDTypeEntity { GovIDType = "PASSPORT", NetworkID = "3253935000", GovIDTypeName = "Hộ chiếu", Remark = "Hộ chiếu phổ thông", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGovIDTypeEntity { GovIDType = "GPKD", NetworkID = "3253935000", GovIDTypeName = "Giấy phép kinh doanh", Remark = "Khách hàng doanh nghiệp", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstPurchaseTypes.AnyAsync())
        {
            db.MstPurchaseTypes.AddRange(
                new MstPurchaseTypeEntity { PurchaseType = "BUYADD", NetworkID = "3253935000", PurchaseTypeName = "Mua thêm xe", Remark = "Hội viên mua thêm xe mới", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstPurchaseTypeEntity { PurchaseType = "BUYNEW", NetworkID = "3253935000", PurchaseTypeName = "Mua mới", Remark = "Khách hàng mua xe mới lần đầu", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstPurchaseTypeEntity { PurchaseType = "BUYUSED", NetworkID = "3253935000", PurchaseTypeName = "Mua lại xe", Remark = "Khách hàng mua xe đã qua sử dụng", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstPurchaseTypeEntity { PurchaseType = "EXCHANGE", NetworkID = "3253935000", PurchaseTypeName = "Đổi xe", Remark = "Thu cũ đổi mới tại đại lý", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.RptMasterDatas.AnyAsync())
        {
            var prev1 = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).AddMonths(-1);
            var prev2 = prev1.AddMonths(-1);
            var m1 = prev1.ToString("yyyy-MM-01");
            var m2 = prev2.ToString("yyyy-MM-01");

            db.RptMasterDatas.AddRange(
                new RptMasterDataEntity
                {
                    PeriodMonth = m2, NetworkID = "3253935000", OrgID = "3253935000",
                    QtyRegistrationCardS = 12, QtyRegistrationCardG = 2, QtyRegistrationCardP = 1,
                    QtyCardUp = 3, QtyCardDown = 1, QtyCardKeep = 8, QtyMemberCancel = 0,
                    QtyCardS = 110, QtyCardG = 38, QtyCardP = 15, QtyCardExceptionG = 2, QtyCardExceptionP = 1,
                    QtyServiceDMSPaymented = 85, QtyServiceDMS = 92, QtyCarUseServiceDMS = 78,
                    QtyConsumption = 45, QtyInCrease = 40, QtyServiceTurn = 10,
                    AmountPointInCrease = 180_000_000, AmountPointUse = 24_000_000,
                    QtyPointUse = 18, QtyMemberPointUse = 15, QtyMemberUsePromotion = 9,
                    AmountConsumptionS = 90_000_000, AmountConsumptionG = 55_000_000, AmountConsumptionP = 35_000_000,
                    AmountPointInCreaseS = 90_000_000, AmountPointInCreaseG = 55_000_000, AmountPointInCreaseP = 35_000_000,
                    PointConsumption = 18000, PointSales = 5000, PointIntroduction = 1200, PointBirthday = 800,
                    PointUse = 4200, PointExpiry = 300, PointExpiryAll = 1500, PointConsumptionAll = 98000,
                    QtyMemberNotBack6M = 12, QtyMemberNotBack12M = 5, QtyMemberBack6M = 95, QtyService = 180,
                    PointCancel = 100, PointCancelAll = 450,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new RptMasterDataEntity
                {
                    PeriodMonth = m1, NetworkID = "3253935000", OrgID = "3253935000",
                    QtyRegistrationCardS = 16, QtyRegistrationCardG = 3, QtyRegistrationCardP = 2,
                    QtyCardUp = 4, QtyCardDown = 0, QtyCardKeep = 11, QtyMemberCancel = 1,
                    QtyCardS = 124, QtyCardG = 42, QtyCardP = 17, QtyCardExceptionG = 3, QtyCardExceptionP = 1,
                    QtyServiceDMSPaymented = 98, QtyServiceDMS = 105, QtyCarUseServiceDMS = 89,
                    QtyConsumption = 54, QtyInCrease = 48, QtyServiceTurn = 12,
                    AmountPointInCrease = 215_000_000, AmountPointUse = 31_000_000,
                    QtyPointUse = 22, QtyMemberPointUse = 19, QtyMemberUsePromotion = 11,
                    AmountConsumptionS = 105_000_000, AmountConsumptionG = 68_000_000, AmountConsumptionP = 42_000_000,
                    AmountPointInCreaseS = 105_000_000, AmountPointInCreaseG = 68_000_000, AmountPointInCreaseP = 42_000_000,
                    PointConsumption = 21500, PointSales = 6000, PointIntroduction = 1500, PointBirthday = 1100,
                    PointUse = 5400, PointExpiry = 250, PointExpiryAll = 1750, PointConsumptionAll = 119500,
                    QtyMemberNotBack6M = 10, QtyMemberNotBack12M = 4, QtyMemberBack6M = 108, QtyService = 210,
                    PointCancel = 50, PointCancelAll = 500,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();

            if (!await db.RptMasterDataSpecs.AnyAsync())
            {
                db.RptMasterDataSpecs.AddRange(
                    new RptMasterDataSpecEntity
                    {
                        PeriodMonth = m2, DLCPCode = "DL001", NetworkID = "3253935000", OrgID = "3253935001",
                        QtyRegistrationCardS = 8, QtyRegistrationCardG = 1, QtyRegistrationCardP = 1,
                        QtyServiceDMSPaymented = 55, QtyServiceDMS = 60, QtyCarUseServiceDMS = 50,
                        QtyConsumption = 30, QtyInCrease = 25, QtyServiceTurn = 6,
                        AmountPointInCrease = 115_000_000, AmountPointUse = 16_000_000,
                        QtyPointUse = 12, QtyMemberPointUse = 10, QtyMemberUsePromotion = 6,
                        AmountConsumptionS = 55_000_000, AmountConsumptionG = 35_000_000, AmountConsumptionP = 25_000_000,
                        AmountPointInCreaseS = 55_000_000, AmountPointInCreaseG = 35_000_000, AmountPointInCreaseP = 25_000_000,
                        PointConsumption = 11500, PointSales = 3000, PointIntroduction = 800, PointBirthday = 500,
                        PointUse = 2700, PointExpiry = 200, PointExpiryAll = 900, PointConsumptionAll = 62000,
                        QtyService = 115, PointCancel = 50, PointCancelAll = 250,
                        LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                    },
                    new RptMasterDataSpecEntity
                    {
                        PeriodMonth = m1, DLCPCode = "DL001", NetworkID = "3253935000", OrgID = "3253935001",
                        QtyRegistrationCardS = 10, QtyRegistrationCardG = 2, QtyRegistrationCardP = 1,
                        QtyServiceDMSPaymented = 64, QtyServiceDMS = 69, QtyCarUseServiceDMS = 58,
                        QtyConsumption = 36, QtyInCrease = 31, QtyServiceTurn = 8,
                        AmountPointInCrease = 140_000_000, AmountPointUse = 21_000_000,
                        QtyPointUse = 15, QtyMemberPointUse = 13, QtyMemberUsePromotion = 7,
                        AmountConsumptionS = 68_000_000, AmountConsumptionG = 44_000_000, AmountConsumptionP = 28_000_000,
                        AmountPointInCreaseS = 68_000_000, AmountPointInCreaseG = 44_000_000, AmountPointInCreaseP = 28_000_000,
                        PointConsumption = 14000, PointSales = 4000, PointIntroduction = 1000, PointBirthday = 700,
                        PointUse = 3500, PointExpiry = 150, PointExpiryAll = 1050, PointConsumptionAll = 76000,
                        QtyService = 138, PointCancel = 25, PointCancelAll = 275,
                        LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                    },
                    new RptMasterDataSpecEntity
                    {
                        PeriodMonth = m1, DLCPCode = "DL002", NetworkID = "3253935000", OrgID = "3253935002",
                        QtyRegistrationCardS = 6, QtyRegistrationCardG = 1, QtyRegistrationCardP = 1,
                        QtyServiceDMSPaymented = 34, QtyServiceDMS = 36, QtyCarUseServiceDMS = 31,
                        QtyConsumption = 18, QtyInCrease = 17, QtyServiceTurn = 4,
                        AmountPointInCrease = 75_000_000, AmountPointUse = 10_000_000,
                        QtyPointUse = 7, QtyMemberPointUse = 6, QtyMemberUsePromotion = 4,
                        AmountConsumptionS = 37_000_000, AmountConsumptionG = 24_000_000, AmountConsumptionP = 14_000_000,
                        AmountPointInCreaseS = 37_000_000, AmountPointInCreaseG = 24_000_000, AmountPointInCreaseP = 14_000_000,
                        PointConsumption = 7500, PointSales = 2000, PointIntroduction = 500, PointBirthday = 400,
                        PointUse = 1900, PointExpiry = 100, PointExpiryAll = 700, PointConsumptionAll = 43500,
                        QtyService = 72, PointCancel = 25, PointCancelAll = 225,
                        LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                    }
                );
                await db.SaveChangesAsync();
            }
        }

        if (!await db.SysGroups.AnyAsync())
        {
            db.SysGroups.AddRange(
                new SysGroupEntity { GroupCode = "ADMIN", NetworkID = "3253935000", MST = "0100100001", GroupName = "Quản trị hệ thống HTV", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysGroupEntity { GroupCode = "HTV_OP", NetworkID = "3253935000", MST = "0100100001", GroupName = "Vận hành Loyalty HTV", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysGroupEntity { GroupCode = "DEALER_MGR", NetworkID = "3253935000", MST = "0100100002", GroupName = "Quản lý Đại lý", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        var soNoNet = await db.SysObjects.Where(x => x.NetworkID == "").ToListAsync();
        if (soNoNet.Count > 0)
        {
            foreach (var r in soNoNet) r.NetworkID = "3253935000";
            await db.SaveChangesAsync();
        }
        if (!await db.SysObjects.AnyAsync())
        {
            db.SysObjects.AddRange(
                new SysObjectEntity { ObjectCode = "MENU_LOYALTY_MEMBER", NetworkID = "3253935000", ObjectName = "Quản lý Hội viên", ServiceCode = "LOYALTY", ObjectType = "MENU", FlagExecModal = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysObjectEntity { ObjectCode = "BTN_MEMBER_APPROVE", NetworkID = "3253935000", ObjectName = "Duyệt hội viên", ServiceCode = "LOYALTY", ObjectType = "BUTTON", FlagExecModal = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysObjectEntity { ObjectCode = "MENU_RPT_MASTERDATA", NetworkID = "3253935000", ObjectName = "Báo cáo tổng hợp MasterData", ServiceCode = "LOYALTY", ObjectType = "MENU", FlagExecModal = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysObjectEntity { ObjectCode = "FUNC_CRD_CARD_RANK", NetworkID = "3253935000", ObjectName = "Xét hạng thẻ định kỳ", ServiceCode = "LOYALTY", ObjectType = "FUNC", FlagExecModal = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysObjectEntity { ObjectCode = "MENU_SYS_ACCESS", NetworkID = "3253935000", ObjectName = "Phân quyền Nhóm người dùng", ServiceCode = "SYS", ObjectType = "MENU", FlagExecModal = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysAccesses.AnyAsync())
        {
            db.SysAccesses.AddRange(
                new SysAccessEntity { GroupCode = "ADMIN", ObjectCode = "MENU_LOYALTY_MEMBER", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysAccessEntity { GroupCode = "ADMIN", ObjectCode = "BTN_MEMBER_APPROVE", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysAccessEntity { GroupCode = "ADMIN", ObjectCode = "MENU_RPT_MASTERDATA", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysAccessEntity { GroupCode = "ADMIN", ObjectCode = "FUNC_CRD_CARD_RANK", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysAccessEntity { GroupCode = "ADMIN", ObjectCode = "MENU_SYS_ACCESS", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysAccessEntity { GroupCode = "HTV_OP", ObjectCode = "MENU_LOYALTY_MEMBER", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysAccessEntity { GroupCode = "HTV_OP", ObjectCode = "MENU_RPT_MASTERDATA", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysAccessEntity { GroupCode = "DEALER_MGR", ObjectCode = "MENU_LOYALTY_MEMBER", NetworkID = "3253935000", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave12Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        // Bổ sung NetworkID nếu Sys_UserInGroup được seed từ bản cũ
        var suigNoNet = await db.SysUserInGroups.Where(x => x.NetworkID == "").ToListAsync();
        if (suigNoNet.Count > 0)
        {
            foreach (var r in suigNoNet) r.NetworkID = "3253935000";
            await db.SaveChangesAsync();
        }
        if (!await db.SysUserInGroups.AnyAsync())
        {
            db.SysUserInGroups.AddRange(
                new SysUserInGroupEntity { GroupCode = "ADMIN", UserCode = "admin@htv.vn", NetworkID = "3253935000", MST = "0100100001", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysUserInGroupEntity { GroupCode = "HTV_OP", UserCode = "admin@htv.vn", NetworkID = "3253935000", MST = "0100100001", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysUserInGroupEntity { GroupCode = "DEALER_MGR", UserCode = "dl001@vinacoredongdo.vn", NetworkID = "3253935000", MST = "0100100001-001", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstWards.AnyAsync())
        {
            db.MstWards.AddRange(
                new MstWardEntity { WardCode = "00166", NetworkID = "3253935000", ProvinceCode = "01", DistrictCode = "005", WardName = "Phường Dịch Vọng Hậu", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstWardEntity { WardCode = "00169", NetworkID = "3253935000", ProvinceCode = "01", DistrictCode = "005", WardName = "Phường Quan Hoa", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstWardEntity { WardCode = "00343", NetworkID = "3253935000", ProvinceCode = "01", DistrictCode = "009", WardName = "Phường Nhân Chính", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstWardEntity { WardCode = "26734", NetworkID = "3253935000", ProvinceCode = "79", DistrictCode = "760", WardName = "Phường Tân Định", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstOrgs.AnyAsync())
        {
            db.MstOrgs.AddRange(
                new MstOrgEntity { OrgID = "3253935000", NetworkID = "3253935000", OrgParent = null, OrgBUCode = "3253935000", OrgBUPattern = "3253935000%", OrgLevel = 1, MST = "ALL", Remark = "Tổ chức gốc HTV", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstOrgEntity { OrgID = "3253935001", NetworkID = "3253935000", OrgParent = "3253935000", OrgBUCode = "3253935000.3253935001", OrgBUPattern = "3253935000.3253935001%", OrgLevel = 2, MST = "0100100001-001", Remark = "Chi nhánh VinaCore Đông Đô", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstOrgEntity { OrgID = "3253935002", NetworkID = "3253935000", OrgParent = "3253935000", OrgBUCode = "3253935000.3253935002", OrgBUPattern = "3253935000.3253935002%", OrgLevel = 2, MST = "0100100001-002", Remark = "Chi nhánh VinaCore Giải Phóng", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstDepartments.AnyAsync())
        {
            db.MstDepartments.AddRange(
                new MstDepartmentEntity { DepartmentCode = "HO", NetworkID = "3253935000", OrgID = "3253935000", DepartmentCodeParent = null, DepartmentBUCode = "HO", DepartmentBUPattern = "HO%", DepartmentLevel = 1, MST = "0100100001", DepartmentName = "Trụ sở chính HTV", DepartmentDesc = "Khối điều hành trung tâm", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstDepartmentEntity { DepartmentCode = "CSKH", NetworkID = "3253935000", OrgID = "3253935000", DepartmentCodeParent = "HO", DepartmentBUCode = "HO.CSKH", DepartmentBUPattern = "HO.CSKH%", DepartmentLevel = 2, MST = "0100100001", DepartmentName = "Phòng Chăm sóc Khách hàng", DepartmentDesc = "Vận hành Loyalty & CSKH", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstDepartmentEntity { DepartmentCode = "IT", NetworkID = "3253935000", OrgID = "3253935000", DepartmentCodeParent = "HO", DepartmentBUCode = "HO.IT", DepartmentBUPattern = "HO.IT%", DepartmentLevel = 2, MST = "0100100001", DepartmentName = "Phòng Công nghệ Thông tin", DepartmentDesc = "Hạ tầng & phần mềm", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstPositions.AnyAsync())
        {
            db.MstPositions.AddRange(
                new MstPositionEntity { OrgID = "3253935000", PositionCode = "DIR", NetworkID = "3253935000", PositionName = "Giám đốc khối", PositionDesc = "Quản lý cấp cao", FlagActive = "1", Remark = "Khối điều hành", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstPositionEntity { OrgID = "3253935000", PositionCode = "MGR", NetworkID = "3253935000", PositionName = "Trưởng phòng", PositionDesc = "Quản lý phòng ban", FlagActive = "1", Remark = "Cấp trưởng phòng", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstPositionEntity { OrgID = "3253935001", PositionCode = "TVBH", NetworkID = "3253935000", PositionName = "Tư vấn bán hàng", PositionDesc = "Tư vấn khách hàng tại đại lý", FlagActive = "1", Remark = "Đại lý", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstGenders.AnyAsync())
        {
            db.MstGenders.AddRange(
                new MstGenderEntity { GenderCode = "MALE", NetworkID = "3253935000", OrgID = "3253935000", Gender = "Nam", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGenderEntity { GenderCode = "FEMALE", NetworkID = "3253935000", OrgID = "3253935000", Gender = "Nữ", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGenderEntity { GenderCode = "OTHER", NetworkID = "3253935000", OrgID = "3253935000", Gender = "Khác", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstGrades.AnyAsync())
        {
            db.MstGrades.AddRange(
                new MstGradeEntity { GradeCode = "LV1", NetworkID = "3253935000", GradeName = "Chuyên viên Bậc 1", GradeDesc = "Bậc khởi điểm", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGradeEntity { GradeCode = "LV2", NetworkID = "3253935000", GradeName = "Chuyên viên Bậc 2", GradeDesc = "Chuyên viên chính", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGradeEntity { GradeCode = "LV3", NetworkID = "3253935000", GradeName = "Chuyên gia / Trưởng nhóm", GradeDesc = "Cấp cao", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstLeaveTypes.AnyAsync())
        {
            db.MstLeaveTypes.AddRange(
                new MstLeaveTypeEntity { LeaveTypeCode = "ANNUAL", NetworkID = "3253935000", LeaveType = "Nghỉ phép năm", LeaveTypeDesc = "Nghỉ hưởng nguyên lương theo phép năm", FlagUnPaid = "0", FlagInsurance = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstLeaveTypeEntity { LeaveTypeCode = "UNPAID", NetworkID = "3253935000", LeaveType = "Nghỉ không lương", LeaveTypeDesc = "Nghỉ việc riêng không hưởng lương", FlagUnPaid = "1", FlagInsurance = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstLeaveTypeEntity { LeaveTypeCode = "SICK", NetworkID = "3253935000", LeaveType = "Nghỉ ốm hưởng BHXH", LeaveTypeDesc = "Nghỉ ốm có giấy xác nhận y tế", FlagUnPaid = "0", FlagInsurance = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave13Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        if (!await db.MstDisciplines.AnyAsync())
        {
            db.MstDisciplines.AddRange(
                new MstDisciplineEntity { DisciplineCode = "KHIENTRACH", NetworkID = "3253935000", DisciplineName = "Khiển trách", DisciplineDesc = "Nhắc nhở bằng văn bản lần đầu", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstDisciplineEntity { DisciplineCode = "CANHCAO", NetworkID = "3253935000", DisciplineName = "Cảnh cáo", DisciplineDesc = "Cảnh cáo toàn đơn vị và lưu hồ sơ", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstDisciplineEntity { DisciplineCode = "SATHAI", NetworkID = "3253935000", DisciplineName = "Sa thải", DisciplineDesc = "Chấm dứt hợp đồng lao động do vi phạm nghiêm trọng", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstEthnicCategories.AnyAsync())
        {
            db.MstEthnicCategories.AddRange(
                new MstEthnicCategoryEntity { EthnicCode = "KINH", NetworkID = "3253935000", EthnicName = "Kinh", EthnicDesc = "Dân tộc Kinh", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstEthnicCategoryEntity { EthnicCode = "TAY", NetworkID = "3253935000", EthnicName = "Tày", EthnicDesc = "Dân tộc Tày", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstEthnicCategoryEntity { EthnicCode = "THAI", NetworkID = "3253935000", EthnicName = "Thái", EthnicDesc = "Dân tộc Thái", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstEthnicCategoryEntity { EthnicCode = "MUONG", NetworkID = "3253935000", EthnicName = "Mường", EthnicDesc = "Dân tộc Mường", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstFamilyStatuses.AnyAsync())
        {
            db.MstFamilyStatuses.AddRange(
                new MstFamilyStatusEntity { FamilyStatusCode = "SINGLE", NetworkID = "3253935000", FamilyStatusName = "Độc thân", FamilyStatusDesc = "Chưa kết hôn", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstFamilyStatusEntity { FamilyStatusCode = "MARRIED", NetworkID = "3253935000", FamilyStatusName = "Đã kết hôn", FamilyStatusDesc = "Đã lập gia đình", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstFamilyStatusEntity { FamilyStatusCode = "DIVORCED", NetworkID = "3253935000", FamilyStatusName = "Ly hôn", FamilyStatusDesc = "Đã ly hôn", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstLeaveDays.AnyAsync())
        {
            db.MstLeaveDays.AddRange(
                new MstLeaveDayEntity { LeaveDayCodeSys = "LD_STD_12", NetworkID = "3253935000", NormalLeaveDay = 12, MinDevotedYear = 0, LeaveDaySpecial = 0, LeaveDayJob = 0, FlagActive = "1", Remark = "Định mức phép chuẩn 12 ngày/năm", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstLeaveDayEntity { LeaveDayCodeSys = "LD_DEV_5Y", NetworkID = "3253935000", NormalLeaveDay = 13, MinDevotedYear = 5, LeaveDaySpecial = 1, LeaveDayJob = 0, FlagActive = "1", Remark = "Thâm niên từ 5 năm (+1 ngày)", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstLeaveDayEntity { LeaveDayCodeSys = "LD_JOB_14", NetworkID = "3253935000", NormalLeaveDay = 14, MinDevotedYear = 0, LeaveDaySpecial = 0, LeaveDayJob = 2, FlagActive = "1", Remark = "Nghề đặc thù (+2 ngày)", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstMajorGroups.AnyAsync())
        {
            db.MstMajorGroups.AddRange(
                new MstMajorGroupEntity { MajorGroupCode = "AUTO", NetworkID = "3253935000", MajorGroupName = "Kỹ thuật Ô tô", MajorGroupDesc = "Nhóm ngành cơ khí và công nghệ ô tô", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstMajorGroupEntity { MajorGroupCode = "IT", NetworkID = "3253935000", MajorGroupName = "Công nghệ Thông tin", MajorGroupDesc = "Nhóm ngành phần mềm & dữ liệu", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstMajorGroupEntity { MajorGroupCode = "ECON", NetworkID = "3253935000", MajorGroupName = "Kinh tế & Quản trị", MajorGroupDesc = "Nhóm ngành kinh doanh, CSKH, tài chính", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstMajors.AnyAsync())
        {
            db.MstMajors.AddRange(
                new MstMajorEntity { MajorCode = "AUTO_TECH", NetworkID = "3253935000", MajorName = "Công nghệ Kỹ thuật Ô tô", MajorDesc = "Bảo dưỡng, sửa chữa & chẩn đoán ô tô", MajorGroupCode = "AUTO", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstMajorEntity { MajorCode = "SE", NetworkID = "3253935000", MajorName = "Kỹ thuật Phần mềm", MajorDesc = "Phát triển hệ thống Loyalty & DMS", MajorGroupCode = "IT", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstMajorEntity { MajorCode = "CRM", NetworkID = "3253935000", MajorName = "Quản trị Quan hệ Khách hàng", MajorDesc = "Chăm sóc khách hàng & hội viên", MajorGroupCode = "ECON", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstPersonalBackgrounds.AnyAsync())
        {
            db.MstPersonalBackgrounds.AddRange(
                new MstPersonalBackgroundEntity { PersonalBGCode = "CNVC", NetworkID = "3253935000", PersonalBGName = "Công nhân viên chức", PersonalBGDesc = "Cán bộ công nhân viên", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstPersonalBackgroundEntity { PersonalBGCode = "SINHVIEN", NetworkID = "3253935000", PersonalBGName = "Học sinh / Sinh viên", PersonalBGDesc = "Đang theo học tại trường", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstPersonalBackgroundEntity { PersonalBGCode = "TDO", NetworkID = "3253935000", PersonalBGName = "Lao động tự do", PersonalBGDesc = "Thành phần lao động tự do", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstQualifications.AnyAsync())
        {
            db.MstQualifications.AddRange(
                new MstQualificationEntity { QualificationCode = "DH", NetworkID = "3253935000", QualificationName = "Đại học", FlagActive = "1", Remark = "Cử nhân / Kỹ sư", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstQualificationEntity { QualificationCode = "CD", NetworkID = "3253935000", QualificationName = "Cao đẳng", FlagActive = "1", Remark = "Cao đẳng nghề / chính quy", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstQualificationEntity { QualificationCode = "THS", NetworkID = "3253935000", QualificationName = "Thạc sĩ", FlagActive = "1", Remark = "Sau đại học", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave14Async(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        if (!await db.MstQualificationForms.AnyAsync())
        {
            db.MstQualificationForms.AddRange(
                new MstQualificationFormEntity { QualificationFormCode = "CHINHQUY", NetworkID = "3253935000", QualificationFormName = "Chính quy", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstQualificationFormEntity { QualificationFormCode = "TAICHUC", NetworkID = "3253935000", QualificationFormName = "Tại chức / Vừa làm vừa học", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstQualificationFormEntity { QualificationFormCode = "TUXA", NetworkID = "3253935000", QualificationFormName = "Đào tạo từ xa", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstReligionCategories.AnyAsync())
        {
            db.MstReligionCategories.AddRange(
                new MstReligionCategoryEntity { ReligionCode = "KHONG", NetworkID = "3253935000", ReligionName = "Không", ReligionDesc = "Không theo tôn giáo", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstReligionCategoryEntity { ReligionCode = "PHAT", NetworkID = "3253935000", ReligionName = "Phật giáo", ReligionDesc = "Phật giáo Việt Nam", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstReligionCategoryEntity { ReligionCode = "THIENCHUA", NetworkID = "3253935000", ReligionName = "Thiên Chúa giáo", ReligionDesc = "Công giáo", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstResignReasons.AnyAsync())
        {
            db.MstResignReasons.AddRange(
                new MstResignReasonEntity { OrgID = "3253935000", ReasonID = "RR_PERSONAL", NetworkID = "3253935000", ResignReason = "Lý do cá nhân / gia đình", ReasonDesc = "Nhân sự chủ động xin nghỉ vì việc gia đình", FlagActive = "1", Remark = "Tự nguyện", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstResignReasonEntity { OrgID = "3253935000", ReasonID = "RR_CAREER", NetworkID = "3253935000", ResignReason = "Chuyển định hướng nghề nghiệp", ReasonDesc = "Chuyển sang lĩnh vực công tác mới", FlagActive = "1", Remark = "Tự nguyện", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstResignReasonEntity { OrgID = "3253935001", ReasonID = "RR_CONTRACT", NetworkID = "3253935000", ResignReason = "Hết hạn hợp đồng lao động", ReasonDesc = "Không gia hạn hợp đồng kỳ tiếp theo", FlagActive = "1", Remark = "Theo kỳ HĐ", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstSkillGroups.AnyAsync())
        {
            db.MstSkillGroups.AddRange(
                new MstSkillGroupEntity { SkillGroupCode = "TECH", NetworkID = "3253935000", SkillGroupName = "Kỹ năng Chuyên môn Kỹ thuật", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstSkillGroupEntity { SkillGroupCode = "CSKH", NetworkID = "3253935000", SkillGroupName = "Kỹ năng Chăm sóc Khách hàng", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstSkillGroupEntity { SkillGroupCode = "MGMT", NetworkID = "3253935000", SkillGroupName = "Kỹ năng Quản lý & Lãnh đạo", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Bổ sung dữ liệu mẫu doanh nghiệp Việt Nam phong phú (idempotent cho cả SQLite &amp; Neon Postgres):
    /// 15+ Hội viên đa hạng, 15+ Thẻ, 20+ Giao dịch điểm, 6+ CT Ưu đãi, 10+ Voucher, 8+ Quyết toán RO.
    /// </summary>
    private static async Task SeedEnterpriseRichDataAsync(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var start45 = DateTime.UtcNow.AddDays(-45).ToString("yyyy-MM-dd");
        var effStart = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd");
        var expireNextYear = LoyaltyConst.StdDateEndMonthOfNextYear(DateTime.UtcNow);

        // 1. Bổ sung Hội viên Loyalty nhanh (/api/v1/members) lên 16+ hội viên đa hạng (Thành viên/Bạc/Vàng/Bạch kim/Kim cương)
        if (!await db.Members.AnyAsync(m => m.Phone == "0913100009"))
        {
            var tiers = await db.RankTiers.OrderBy(t => t.SortOrder).ToListAsync();
            RankTier Rank(int lp) => tiers.Last(t => lp >= t.MinLifetimePoints);
            var idx = await db.Members.CountAsync();
            var quickSamples = new (string Name, string Phone, int Lp, int Bal, string Model)[]
            {
                ("Đinh Gia Bảo", "0913100009", 14800, 5600, "VinaCore Flagship"),
                ("Bùi Thị Ngọc Lan", "0913100010", 11200, 4100, "VinaCore SUV-D"),
                ("Trương Minh Khoa", "0913100011", 7800, 2950, "VinaCore SUV"),
                ("Phan Thị Mỹ Linh", "0913100012", 5400, 2100, "VinaCore MPV"),
                ("Huỳnh Tấn Phát", "0913100013", 3600, 1450, "VinaCore CUV"),
                ("Nguyễn Thị Phương Thảo", "0913100014", 2200, 980, "VinaCore Sedan"),
                ("Lương Văn Hùng", "0913100015", 1350, 620, "VinaCore Sedan-C"),
                ("Đoàn Minh Tú", "0913100016", 850, 410, "VinaCore MPV-X"),
                ("Vương Quốc Anh", "0913100017", 520, 280, "VinaCore Urban"),
                ("Tạ Thị Hồng Nhung", "0913100018", 240, 240, "VinaCore Compact"),
                ("Châu Thanh Sơn", "0913100019", 9600, 3400, "VinaCore EV5"),
                ("Mai Xuân Trường", "0913100020", 4300, 1650, "VinaCore SUV Hybrid"),
            };

            var existingCodes = (await db.Members.Select(m => m.Code).ToListAsync()).ToHashSet();
            foreach (var s in quickSamples)
            {
                idx++;
                var code = $"HV{DateTime.Now:yy}{idx:D5}";
                while (existingCodes.Contains(code))
                {
                    idx++;
                    code = $"HV{DateTime.Now:yy}{idx:D5}";
                }
                existingCodes.Add(code);
                var r = Rank(s.Lp);
                db.Members.Add(new Member
                {
                    Code = code,
                    Name = s.Name,
                    Phone = s.Phone,
                    Points = s.Bal,
                    LifetimePoints = s.Lp,
                    RankTierId = r.Id,
                    JoinedAt = DateTime.Now.AddDays(-idx * 7),
                    Dob = new DateTime(1985 + (idx % 14), ((idx * 2) % 12) + 1, ((idx * 3) % 27) + 1),
                    Transactions =
                    [
                        new PointTransaction
                        {
                            Type = PointTxType.Earn,
                            Points = s.Lp,
                            BalanceAfter = s.Bal,
                            Note = $"Tích điểm mua & bảo dưỡng {s.Model}",
                            RefNo = $"INIT-{code}",
                            CreatedAt = DateTime.Now.AddDays(-idx * 5)
                        }
                    ]
                });
            }
            await db.SaveChangesAsync();
        }

        // 2. Bổ sung 10 Hội viên & Thẻ Crd_Member / Crd_Card (HV000009..HV000018 -> tổng 18 hội viên, 18 thẻ)
        if (!await db.CrdMembers.AnyAsync(m => m.MemberNo == "HV000009"))
        {
            var richSpecs = new (string No, string Name, string Gender, string Phone, string CarNo, string Vin, string ModelCode, string ModelName, string Dealer, string Org, string Rank, double PtTotal, double PtAvail, int Visits, string RegisSt, string MemSt, string CardSt)[]
            {
                ("HV000009", "Đinh Gia Bảo", "M", "0913100009", "30K-901.19", "RLHJF202600000009", "LX2-CKD", "VinaCore Flagship Exclusive", "DL001", "3253935001", "P", 14800, 5600, 7, "FINISH", "APPROVE", "APPROVE"),
                ("HV000010", "Bùi Thị Ngọc Lan", "F", "0913100010", "30K-902.20", "RLHJF202600000010", "TM-CKD", "VinaCore SUV-D Hybrid", "DL001", "3253935001", "P", 11200, 4100, 5, "FINISH", "APPROVE", "APPROVE"),
                ("HV000011", "Trương Minh Khoa", "M", "0913100011", "51K-903.21", "RLHJF202600000011", "NX4-CKD", "VinaCore SUV Turbo", "DL002", "3253935002", "G", 7800, 2950, 4, "FINISH", "APPROVE", "APPROVE"),
                ("HV000012", "Phan Thị Mỹ Linh", "F", "0913100012", "51K-904.22", "RLHJF202600000012", "KSV-CKD", "VinaCore MPV Cao cấp", "DL002", "3253935002", "G", 5400, 2100, 3, "FINISH", "APPROVE", "APPROVE"),
                ("HV000013", "Huỳnh Tấn Phát", "M", "0913100013", "51L-905.23", "RLHJF202600000013", "SU2ID-CKD", "VinaCore CUV Đặc biệt", "DL002", "3253935002", "S", 3600, 1450, 3, "FINISH", "APPROVE", "APPROVE"),
                ("HV000014", "Nguyễn Thị Phương Thảo", "F", "0913100014", "30L-906.24", "RLHJF202600000014", "HC-CKD", "VinaCore Sedan AT", "DL001", "3253935001", "S", 2200, 980, 2, "FINISH", "APPROVE", "APPROVE"),
                ("HV000015", "Lương Văn Hùng", "M", "0913100015", "30L-907.25", "RLHJF202600000015", "CN7-CKD", "VinaCore Sedan-C N-Line", "DL001", "3253935001", "N", 1350, 620, 2, "FINISH", "APPROVE", "APPROVE"),
                ("HV000016", "Đoàn Minh Tú", "M", "0913100016", "51L-908.26", "RLHJF202600000016", "KS-CKD", "VinaCore MPV-X X", "DL002", "3253935002", "N", 850, 410, 1, "FINISH", "APPROVE", "APPROVE"),
                ("HV000017", "Vương Quốc Anh", "M", "0913100017", "30M-909.27", "RLHJF202600000017", "QX-CKD", "VinaCore Urban Turbo", "DL001", "3253935001", "I", 520, 280, 1, "FINISH", "APPROVE", "APPROVE"),
                ("HV000018", "Tạ Thị Hồng Nhung", "F", "0913100018", "30M-910.28", "RLHJF202600000018", "AI3-CKD", "VinaCore Compact Sedan", "DL001", "3253935001", "G", 2400, 1200, 2, "APPROVE2", "PENDING", "PENDING"),
            };

            foreach (var r in richSpecs)
            {
                var isApproved = r.MemSt == LoyaltyConst.MemberStatus.Approve;
                db.CrdMembers.Add(new CrdMemberEntity
                {
                    MemberNo = r.No,
                    NetworkID = "3253935000",
                    OrgID = r.Org,
                    DLCodeRegis = r.Dealer,
                    RegistrationDate = start45,
                    CustomerCode = $"CUS{r.No[^3..]}",
                    ProvinceCode = r.Dealer == "DL001" ? "01" : "79",
                    DistrictCode = r.Dealer == "DL001" ? "009" : "765",
                    MemberName = r.Name,
                    MemberGender = r.Gender,
                    IDCardNo = $"001089{r.No[^6..]}",
                    PhoneNo = r.Phone,
                    DateOfBirth = "1989-08-18",
                    MemAddress = r.Dealer == "DL001" ? "KĐT Mỹ Đình, Nam Từ Liêm, Hà Nội" : "Phú Mỹ Hưng, Quận 7, TP.HCM",
                    CarNo = r.CarNo,
                    VIN = r.Vin,
                    ModelCode = r.ModelCode,
                    ModelName = r.ModelName,
                    TradeMarkCode = "VINACORE",
                    EffDateStart = effStart,
                    EffDateEnd = expireNextYear,
                    PointTotal = r.PtTotal,
                    PointBlock = 0,
                    PointAvail = r.PtAvail,
                    AmountTotal = r.PtTotal * 1000,
                    AmountBlock = 0,
                    AmountAvail = r.PtAvail * 1000,
                    QtyVisitTotal = r.Visits,
                    QtyVisitBlock = 0,
                    QtyVisitAvail = r.Visits,
                    PointBegin = 0,
                    PointEnd = r.PtAvail,
                    AmountEnd = r.PtAvail * 1000,
                    PointCardRank = r.PtTotal,
                    AmountCardRank = r.PtTotal * 1000,
                    CardTypeUse = r.Rank,
                    CardTypeInit = r.Rank,
                    MemberActiveDate = isApproved ? effStart : null,
                    FlagExceptionally = r.RegisSt == "APPROVE2" ? "1" : "0",
                    PointBuyCar = 1000,
                    MemberStatus = r.MemSt,
                    RegisStatus = r.RegisSt,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New,
                    CardStatus = r.CardSt,
                    SourceRegisType = LoyaltyConst.SourceRegisType.Offline,
                    PurchaseType = LoyaltyConst.PurchaseType.BuyNew,
                    WarrantyExpiryDate = "2031-08-01",
                    InvoiceDate = start45,
                    CreateDTimeUTC = nowUtc,
                    CreateBy = "admin@htv.vn",
                    LUDTimeUTC = nowUtc,
                    LUBy = "admin@htv.vn",
                    RegisAppr1DTimeUTC = nowUtc,
                    RegisAppr1By = "dl001@vinacoredongdo.vn",
                    RegisAppr2DTimeUTC = r.RegisSt is "APPROVE2" or "FINISH" ? nowUtc : null,
                    RegisAppr2By = r.RegisSt is "APPROVE2" or "FINISH" ? "admin@htv.vn" : null,
                    RegisFinishDTimeUTC = isApproved ? nowUtc : null,
                    RegisFinishBy = isApproved ? "admin@htv.vn" : null,
                    ApproveDTimeUTC = isApproved ? nowUtc : null,
                    ApproveBy = isApproved ? "admin@htv.vn" : null,
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "admin@htv.vn",
                    Remark = $"Hội viên {r.ModelName} ({r.Rank})"
                });

                db.CrdCards.Add(new CrdCardEntity
                {
                    CardNo = $"{r.No}-01",
                    NetworkID = "3253935000",
                    OrgID = r.Org,
                    MemberNo = r.No,
                    CardSourceCode = LoyaltyConst.CardSourceCode.New,
                    RankPolicyCode = "RP2022",
                    EffDateStart = effStart,
                    EffDateEnd = expireNextYear,
                    PointTotal = r.PtTotal,
                    PointBlock = 0,
                    PointAvail = r.PtAvail,
                    AmountTotal = r.PtTotal * 1000,
                    AmountBlock = 0,
                    AmountAvail = r.PtAvail * 1000,
                    QtyVisitTotal = r.Visits,
                    QtyVisitBlock = 0,
                    QtyVisitAvail = r.Visits,
                    PointCardRank = r.PtTotal,
                    TotalAmountPeriod = r.PtTotal * 1000,
                    CardTypeUse = r.Rank,
                    CardTypeInit = r.Rank,
                    CardActiveDate = isApproved ? effStart : null,
                    FlagExceptionally = r.RegisSt == "APPROVE2" ? "1" : "0",
                    CardStatus = r.CardSt,
                    RankActionType = "NEW",
                    CreateDTimeUTC = nowUtc,
                    CreateBy = "admin@htv.vn",
                    LUDTimeUTC = nowUtc,
                    LUBy = "admin@htv.vn",
                    ApproveDTimeUTC = isApproved ? nowUtc : null,
                    ApproveBy = isApproved ? "admin@htv.vn" : null,
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "admin@htv.vn",
                    Remark = $"Thẻ thành viên {r.ModelName}"
                });
            }
            await db.SaveChangesAsync();
        }

        // 3. Bổ sung 4+ Chương trình Ưu đãi (Mst_PromotionProgram) -> tổng 7 chương trình
        if (!await db.MstPromotionPrograms.AnyAsync(p => p.PrProgramCode == "PRM-BRAKE-2026"))
        {
            var extraPromos = new (string Code, string Name, string Remark, string AllDl)[]
            {
                ("PRM-BRAKE-2026", "Miễn phí bảo dưỡng phanh 4 bánh", "Áp dụng cho hạng Vàng & Bạch kim tại tất cả đại lý 3S", "1"),
                ("PRM-AC-2026", "Vệ sinh giàn lạnh & khử mùi điều hòa", "Ưu đãi mùa hè 2026 cho xe VinaCore", "1"),
                ("PRM-TIRE-2026", "Cân bằng động & đảo lốp định kỳ", "Áp dụng định mức theo hạng thẻ S/G/P", "0"),
                ("PRM-DETAIL-2026", "Phủ gầm & đánh bóng sơn cao cấp", "Đặc quyền hội viên Bạch kim (Platinum)", "1"),
            };
            foreach (var p in extraPromos)
            {
                db.MstPromotionPrograms.Add(new MstPromotionProgramEntity
                {
                    PrProgramCode = p.Code,
                    NetworkID = "3253935000",
                    OrgID = "3253935000",
                    PrProgramName = p.Name,
                    EffDateStart = effStart,
                    EffDateEnd = expireNextYear,
                    FlagActive = "1",
                    FlagAllDL = p.AllDl,
                    ListDealer = p.AllDl == "1" ? "Tất cả" : "DL001,DL002",
                    Remark = p.Remark,
                    LUDTime = nowUtc,
                    LUBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "admin@htv.vn"
                });
                foreach (var ct in new[] { "S", "G", "P" })
                {
                    db.MstPromotionProgramDtls.Add(new MstPromotionProgramDtlEntity
                    {
                        PrProgramCode = p.Code,
                        CardType = ct,
                        NetworkID = "3253935000",
                        OrgID = "3253935000",
                        Qty = ct == "P" ? 4 : (ct == "G" ? 2 : 1),
                        Unit = "Lượt",
                        FlagActive = "1",
                        LogLUDTimeUTC = nowUtc,
                        LogLUBy = "admin@htv.vn"
                    });
                }
            }
            db.MstPromotionProgramSpecs.AddRange(
                new MstPromotionProgramSpecEntity { PrProgramCode = "PRM-TIRE-2026", DLCode = "DL001", NetworkID = "3253935000", OrgID = "3253935001", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" },
                new MstPromotionProgramSpecEntity { PrProgramCode = "PRM-TIRE-2026", DLCode = "DL002", NetworkID = "3253935000", OrgID = "3253935002", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "admin@htv.vn" }
            );
            await db.SaveChangesAsync();
        }

        // 4. Bổ sung 8 Voucher Hội viên (Crd_MemberVoucher) -> tổng 11 Voucher
        if (!await db.CrdMemberVouchers.AnyAsync(v => v.VoucherNo == "VC-XM-2026-0009"))
        {
            var extraVouchers = new (string MemberNo, string VoucherNo, double Total, double Remain, double Limit, int QtyLimit, int QtyRemain)[]
            {
                ("HV000009", "VC-XM-2026-0009", 3000, 2500, 1000, 5, 4),
                ("HV000010", "VC-XM-2026-0010", 2500, 2500, 800, 4, 4),
                ("HV000011", "VC-XM-2026-0011", 2000, 1400, 600, 4, 3),
                ("HV000012", "VC-XM-2026-0012", 1800, 1800, 600, 3, 3),
                ("HV000013", "VC-XM-2026-0013", 1200, 900, 400, 3, 2),
                ("HV000014", "VC-XM-2026-0014", 1000, 1000, 500, 2, 2),
                ("HV000015", "VC-XM-2026-0015", 800, 500, 400, 2, 1),
                ("HV000016", "VC-XM-2026-0016", 600, 600, 300, 2, 2),
            };
            foreach (var v in extraVouchers)
            {
                db.CrdMemberVouchers.Add(new CrdMemberVoucherEntity
                {
                    MemberNo = v.MemberNo,
                    VoucherNo = v.VoucherNo,
                    NetworkID = "3253935000",
                    PointVCTotal = v.Total,
                    PointActualVCTotal = v.Total,
                    PointVCRemain = v.Remain,
                    PointActualVCRemain = v.Remain,
                    PointVCLimit = v.Limit,
                    PointExpireDate = expireNextYear,
                    QtyUseVCLimit = v.QtyLimit,
                    QtyUseVCRemain = v.QtyRemain,
                    FlagActive = "1",
                    CreateDTimeUTC = nowUtc,
                    CreateBy = "admin@htv.vn",
                    LUDTimeUTC = nowUtc,
                    LUBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "admin@htv.vn"
                });
            }
            await db.SaveChangesAsync();
        }

        // 5. Bổ sung 8 Quyết toán RO (Crd_DealSerRO + Dtl) & 16 Giao dịch điểm -> tổng 9 RO, 24+ Giao dịch điểm
        if (!await db.CrdDealSerRos.AnyAsync(r => r.DealSerRONo == "RO-2026-0002"))
        {
            var roSeeds = new (string RoNo, string Dealer, string Org, string MemberNo, string Rank, double Amount, double Points, double Discount, string Remark)[]
            {
                ("RO-2026-0002", "DL001", "3253935001", "HV000009", "P", 24000000, 12000, 2400000, "Bảo dưỡng cấp lớn 80.000km Palisade"),
                ("RO-2026-0003", "DL001", "3253935001", "HV000010", "P", 18500000, 9250, 1850000, "Thay bộ lốp & cân chỉnh thước lái SantaFe"),
                ("RO-2026-0004", "DL002", "3253935002", "HV000011", "G", 12000000, 3600, 960000, "Bảo dưỡng định kỳ 40.000km Tucson Turbo"),
                ("RO-2026-0005", "DL002", "3253935002", "HV000012", "G", 9800000, 2940, 784000, "Kiểm tra hệ thống lạnh & phanh Custin"),
                ("RO-2026-0006", "DL002", "3253935002", "HV000013", "S", 6400000, 1280, 320000, "Thay dầu hộp số & lọc gió Creta"),
                ("RO-2026-0007", "DL001", "3253935001", "HV000014", "S", 4500000, 900, 225000, "Bảo dưỡng 20.000km Accent"),
                ("RO-2026-0008", "DL001", "3253935001", "HV000015", "N", 3200000, 320, 96000, "Thay dầu động cơ & kiểm tra gầm Elantra"),
                ("RO-2026-0009", "DL002", "3253935002", "HV000016", "N", 2800000, 280, 84000, "Bảo dưỡng 10.000km Stargazer X"),
            };

            foreach (var ro in roSeeds)
            {
                db.CrdDealSerRos.Add(new CrdDealSerRoEntity
                {
                    DealSerRONo = ro.RoNo,
                    NetworkID = "3253935000",
                    OrgID = ro.Org,
                    DLCode = ro.Dealer,
                    MemberNo = ro.MemberNo,
                    CardNo = $"{ro.MemberNo}-01",
                    DealPointType = LoyaltyConst.DealPointType.Consumption,
                    CardType = ro.Rank,
                    CardTypeExpect = ro.Rank,
                    PolicyCode = "PMPS-2026",
                    ParamCode = "UNITPOINTTOMONEY",
                    TotalAmountRO = ro.Amount,
                    AmountRO = ro.Amount,
                    AmountUse = 0,
                    AmountEnd = ro.Points,
                    AmountTotal = ro.Points,
                    PointTotal = ro.Points,
                    PointAvail = ro.Points,
                    PointEnd = ro.Points,
                    PointRankTotal = ro.Points,
                    PolicyPointUnit = ro.Rank == "P" ? 5 : (ro.Rank == "G" ? 3 : 2),
                    PolicyAmountUnit = 1000,
                    ParamPointUnit = 1,
                    ParamAmountUnit = 1,
                    TotalDiscount = ro.Discount,
                    TotalAmountForDC = ro.Amount,
                    EffDateEnd = expireNextYear,
                    DealSerROStatus = LoyaltyConst.CardStatus.Approve,
                    FlagOnlyPoint = "0",
                    FlagNoServiceTurn = "0",
                    Remark = ro.Remark,
                    CreateDTimeUTC = nowUtc,
                    CreateBy = "admin@htv.vn",
                    LUDTimeUTC = nowUtc,
                    LUBy = "admin@htv.vn",
                    ApprDTimeUTC = nowUtc,
                    ApprBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "admin@htv.vn"
                });

                db.CrdDealSerRoDtls.Add(new CrdDealSerRoDtlEntity
                {
                    DealSerRONo = ro.RoNo,
                    ExpenseType = "ROREPAIR",
                    NetworkID = "3253935000",
                    OrgID = ro.Org,
                    PolicyExpenseTypeNo = "PET-2026",
                    Amount = ro.Amount,
                    FlagPoint = "1",
                    AmountRate = 1.0,
                    FlagDiscount = "1",
                    DiscountRate = 100.0,
                    AmountForDC = ro.Amount,
                    FunctionName = "Crd_DealSerRO_Add",
                    FunctionActionType = "ADD",
                    RefType = "CRD_DEALSERRO",
                    DealSerROStatusDtl = LoyaltyConst.CardStatus.Approve,
                    CreateDTimeUTC = nowUtc,
                    CreateBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "admin@htv.vn"
                });
            }
            await db.SaveChangesAsync();
        }

        if (!await db.CrdCardTransactions.AnyAsync(t => t.RefNo == "RO-2026-0002"))
        {
            var txSeeds = new (string RefNo, string Dealer, string Org, string MemberNo, string Rank, string DealType, double Pt, double Amt, string Remark)[]
            {
                ("RO-2026-0002", "DL001", "3253935001", "HV000009", "P", LoyaltyConst.DealPointType.PointIncrease, 12000, 24000000, "Tích điểm RO-2026-0002 Palisade"),
                ("RO-2026-0003", "DL001", "3253935001", "HV000010", "P", LoyaltyConst.DealPointType.PointIncrease, 9250, 18500000, "Tích điểm RO-2026-0003 SantaFe"),
                ("USE-2026-0002", "DL001", "3253935001", "HV000009", "P", LoyaltyConst.DealPointType.PointUse, -2400, -2400000, "Tiêu điểm thanh toán phụ kiện chính hãng"),
                ("RO-2026-0004", "DL002", "3253935002", "HV000011", "G", LoyaltyConst.DealPointType.PointIncrease, 3600, 12000000, "Tích điểm RO-2026-0004 Tucson"),
                ("USE-2026-0003", "DL002", "3253935002", "HV000011", "G", LoyaltyConst.DealPointType.PointUse, -1200, -1200000, "Tiêu điểm bảo dưỡng kỳ 40.000km"),
                ("RO-2026-0005", "DL002", "3253935002", "HV000012", "G", LoyaltyConst.DealPointType.PointIncrease, 2940, 9800000, "Tích điểm RO-2026-0005 Custin"),
                ("RO-2026-0006", "DL002", "3253935002", "HV000013", "S", LoyaltyConst.DealPointType.PointIncrease, 1280, 6400000, "Tích điểm RO-2026-0006 Creta"),
                ("USE-2026-0004", "DL002", "3253935002", "HV000010", "P", LoyaltyConst.DealPointType.PointUse, -1500, -1500000, "Đổi điểm dịch vụ chăm sóc xe"),
                ("RO-2026-0007", "DL001", "3253935001", "HV000014", "S", LoyaltyConst.DealPointType.PointIncrease, 900, 4500000, "Tích điểm RO-2026-0007 Accent"),
                ("RO-2026-0008", "DL001", "3253935001", "HV000015", "N", LoyaltyConst.DealPointType.PointIncrease, 320, 3200000, "Tích điểm RO-2026-0008 Elantra"),
                ("RO-2026-0009", "DL002", "3253935002", "HV000016", "N", LoyaltyConst.DealPointType.PointIncrease, 280, 2800000, "Tích điểm RO-2026-0009 Stargazer"),
                ("INTRO-2026-0001", "DL001", "3253935001", "HV000009", "P", LoyaltyConst.DealPointType.Introduction, 1500, 1500000, "Thưởng giới thiệu khách mua SantaFe"),
                ("INTRO-2026-0002", "DL002", "3253935002", "HV000011", "G", LoyaltyConst.DealPointType.Introduction, 1000, 1000000, "Thưởng giới thiệu khách mua Creta"),
                ("SN-2026-0009", "DL001", "3253935001", "HV000009", "P", LoyaltyConst.DealPointType.BirthDay, 2000, 2000000, "Tặng điểm sinh nhật hạng Bạch kim"),
                ("USE-2026-0005", "DL001", "3253935001", "HV000012", "G", LoyaltyConst.DealPointType.PointUse, -850, -850000, "Tiêu điểm thay lọc gió điều hòa"),
                ("PRM-2026-0002", "DL001", "3253935001", "HV000009", "P", LoyaltyConst.DealPointType.PrProgram, 500, 500000, "Ưu đãi bảo dưỡng phanh 4 bánh"),
                ("RO-2026-0010", "DL001", "3253935001", "HV000009", "P", LoyaltyConst.DealPointType.PointIncrease, 2000, 4000000, "Tích điểm thay bộ phanh & bảo dưỡng Palisade"),
            };
            foreach (var tx in txSeeds)
            {
                db.CrdCardTransactions.Add(new CrdCardTransactionEntity
                {
                    RefNo = tx.RefNo,
                    ProjectCode = "LOYALTY",
                    NetworkID = "3253935000",
                    OrgID = tx.Org,
                    DLCode = tx.Dealer,
                    MemberNo = tx.MemberNo,
                    CardNo = $"{tx.MemberNo}-01",
                    CardSourceCode = LoyaltyConst.CardSourceCode.New,
                    CardTypeUse = tx.Rank,
                    CardTypeInit = tx.Rank,
                    DealPointType = tx.DealType,
                    EffDateStart = effStart,
                    EffDateEnd = expireNextYear,
                    PointChTotal = tx.Pt,
                    AmountChTotal = tx.Amt,
                    QtyVisitChTotal = tx.DealType == LoyaltyConst.DealPointType.PointIncrease ? 1 : 0,
                    PointRef = Math.Abs(tx.Pt),
                    AmountRef = Math.Abs(tx.Amt),
                    PointChRankTotal = tx.Pt > 0 ? tx.Pt : 0,
                    PolicyPointUnit = 1,
                    PolicyAmountUnit = 1000,
                    PolicyCode = "PMPS-2026",
                    ParamPointUnit = 1,
                    ParamAmountUnit = 1000,
                    ParamCode = "UNITPOINTTOMONEY",
                    FlagViewUI = "1",
                    FlagPoint = "1",
                    FlagAmount = "1",
                    FunctionName = "SeedEnterpriseRichDataAsync",
                    FunctionActionType = tx.Pt >= 0 ? "ADD" : "USE",
                    FunctionRemark = tx.Remark,
                    CreateDTimeUTC = nowUtc,
                    CreateBy = "admin@htv.vn",
                    LUDTimeUTC = nowUtc,
                    LUBy = "admin@htv.vn",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "admin@htv.vn"
                });
            }
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave15MissingMastersAsync(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        if (!await db.MstGovTaxIDs.AnyAsync())
        {
            db.MstGovTaxIDs.AddRange(
                new MstGovTaxIDEntity { GovTaxID = "10100", NetworkID = "3253935000", GovTaxIDParent = "10000", GovTaxIDBUCode = "10000.10100", GovTaxIDBUPattern = "10000.10100%", ProvinceCode = "01", DistrictCode = "005", GovTaxIDLevel = 2, GovTaxName = "Cục Thuế TP. Hà Nội", Level = "Cục Thuế", Address = "187 Giảng Võ, Đống Đa, Hà Nội", ContactEmail = "hanoi.tax@gdt.gov.vn", ContactPhone = "02438512436", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGovTaxIDEntity { GovTaxID = "10105", NetworkID = "3253935000", GovTaxIDParent = "10100", GovTaxIDBUCode = "10000.10100.10105", GovTaxIDBUPattern = "10000.10100.10105%", ProvinceCode = "01", DistrictCode = "005", GovTaxIDLevel = 3, GovTaxName = "Chi cục Thuế Quận Cầu Giấy", Level = "Chi cục Thuế", Address = "68 Nguyễn Phong Sắc, Cầu Giấy, Hà Nội", ContactEmail = "caugiay.tax@gdt.gov.vn", ContactPhone = "02437541099", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGovTaxIDEntity { GovTaxID = "70100", NetworkID = "3253935000", GovTaxIDParent = "10000", GovTaxIDBUCode = "10000.70100", GovTaxIDBUPattern = "10000.70100%", ProvinceCode = "79", DistrictCode = "760", GovTaxIDLevel = 2, GovTaxName = "Cục Thuế TP. Hồ Chí Minh", Level = "Cục Thuế", Address = "63 Vũ Tông Phan, TP. Thủ Đức, TP.HCM", ContactEmail = "tphcm.tax@gdt.gov.vn", ContactPhone = "02837702288", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGovTaxIDEntity { GovTaxID = "50100", NetworkID = "3253935000", GovTaxIDParent = "10000", GovTaxIDBUCode = "10000.50100", GovTaxIDBUPattern = "10000.50100%", ProvinceCode = "48", DistrictCode = "492", GovTaxIDLevel = 2, GovTaxName = "Cục Thuế TP. Đà Nẵng", Level = "Cục Thuế", Address = "190 Phan Đăng Lưu, Hải Châu, Đà Nẵng", ContactEmail = "danang.tax@gdt.gov.vn", ContactPhone = "02363822146", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstGovTaxIDEntity { GovTaxID = "30100", NetworkID = "3253935000", GovTaxIDParent = "10000", GovTaxIDBUCode = "10000.30100", GovTaxIDBUPattern = "10000.30100%", ProvinceCode = "31", DistrictCode = "303", GovTaxIDLevel = 2, GovTaxName = "Cục Thuế TP. Hải Phòng", Level = "Cục Thuế", Address = "6 Đà Nẵng, Ngô Quyền, Hải Phòng", ContactEmail = "haiphong.tax@gdt.gov.vn", ContactPhone = "02253827564", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstInventoryBlocks.AnyAsync())
        {
            db.MstInventoryBlocks.AddRange(
                new MstInventoryBlockEntity { InvBlockCode = "BLK-A1-01", ShelfCode = "SHELF-GIFT-A", NetworkID = "3253935000", InvBlockDesc = "Kho Quà tặng VIP & Phôi thẻ Bạch kim (Hà Nội)", Length = 120, Width = 80, Height = 60, FlagActive = "1", Remark = "Nhiệt độ tiêu chuẩn, kiểm đếm FIFO", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstInventoryBlockEntity { InvBlockCode = "BLK-B2-01", ShelfCode = "SHELF-VOUCHER-B", NetworkID = "3253935000", InvBlockDesc = "Kệ Ấn phẩm & Voucher vật lý Đại lý 3S", Length = 100, Width = 60, Height = 50, FlagActive = "1", Remark = "Khu vực đóng gói phát hành toàn quốc", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstInventoryBlockEntity { InvBlockCode = "BLK-C3-01", ShelfCode = "SHELF-CARE-C", NetworkID = "3253935000", InvBlockDesc = "Kho Bộ chăm sóc xe & Phụ kiện Đổi điểm", Length = 150, Width = 100, Height = 90, FlagActive = "1", Remark = "Phục vụ đổi quà tại quầy 3S", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstInventoryBlockEntity { InvBlockCode = "BLK-S1-01", ShelfCode = "SHELF-SOUTH-S", NetworkID = "3253935000", InvBlockDesc = "Kho Quà tặng Chi nhánh Miền Nam (TP.HCM)", Length = 140, Width = 90, Height = 75, FlagActive = "1", Remark = "Phân phối các đại lý miền Nam", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstNNTTypes.AnyAsync())
        {
            db.MstNNTTypes.AddRange(
                new MstNNTTypeEntity { NNTType = "TCT", NNTTypeName = "Tổng công ty / Tập đoàn (Root)", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstNNTTypeEntity { NNTType = "NPP", NNTTypeName = "Nhà phân phối / Liên doanh chính hãng", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstNNTTypeEntity { NNTType = "DL3S", NNTTypeName = "Đại lý Ủy quyền 3S (Bán hàng - Dịch vụ - Phụ tùng)", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstNNTTypeEntity { NNTType = "DL1S", NNTTypeName = "Showroom 1S / Điểm tiếp nhận dịch vụ", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstNNTTypeEntity { NNTType = "DN", NNTTypeName = "Doanh nghiệp Khách hàng B2B / Fleet", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysModules.AnyAsync())
        {
            db.SysModules.AddRange(
                new SysModulesEntity { ModuleCode = "LYL_MEMBER", NetworkID = "3253935000", SolutionCode = "LOYALTY", ModuleName = "Quản trị Hội viên & Thẻ (Crd_Member/Card)", Description = "Đăng ký, duyệt đa cấp, phát hành và gia hạn thẻ thành viên I/N/S/G/P", QtyInvoice = 50000, ValCapacity = 10240, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysModulesEntity { ModuleCode = "LYL_RO_FIFO", NetworkID = "3253935000", SolutionCode = "LOYALTY", ModuleName = "Quyết toán RO & FIFO Điểm (Crd_DealSerRO)", Description = "Tích điểm/tiêu điểm tại xưởng 3S, khấu trừ FIFO và Maker-Checker RO Void", QtyInvoice = 100000, ValCapacity = 20480, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysModulesEntity { ModuleCode = "LYL_PROMO", NetworkID = "3253935000", SolutionCode = "LOYALTY", ModuleName = "Khuyến mãi & Voucher Xe mới (Prm_*)", Description = "Phát hành E-Voucher, quà tặng sinh nhật, ưu đãi bảo dưỡng theo hạng thẻ", QtyInvoice = 30000, ValCapacity = 5120, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysModulesEntity { ModuleCode = "LYL_BI_CLEAR", NetworkID = "3253935000", SolutionCode = "LOYALTY", ModuleName = "Đối soát Bù trừ Đại lý & BI Nghĩa vụ điểm", Description = "Báo cáo phân bổ điểm, dự phòng nợ kế toán và bù trừ A-G toàn mạng lưới", QtyInvoice = 20000, ValCapacity = 8192, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysModulesEntity { ModuleCode = "LYL_RBAC", NetworkID = "3253935000", SolutionCode = "LOYALTY", ModuleName = "Quản trị Hệ thống & Phân quyền (Sys_*)", Description = "Quản lý người dùng, nhóm quyền, đối tượng chức năng và đồng bộ MasterServer", QtyInvoice = 10000, ValCapacity = 2048, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }
    }

    /// <summary>
    /// DB Postgres cloud đã tồn tại (EnsureCreated bỏ qua): tạo bảng Orgs + thêm cột OrgId nếu thiếu,
    /// backfill dữ liệu cũ về Org mặc định. Idempotent (IF NOT EXISTS). Dùng ADO.NET DbCommand thuần.
    /// </summary>
    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open) await conn.OpenAsync();
        var sql = new[]
        {
            "CREATE TABLE IF NOT EXISTS miniloyalty.\"Orgs\" (\"Id\" uuid PRIMARY KEY, \"Name\" text NOT NULL DEFAULT '', \"ApiKey\" text NOT NULL DEFAULT '', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Orgs_ApiKey\" ON miniloyalty.\"Orgs\" (\"ApiKey\")",
            $"ALTER TABLE miniloyalty.\"Members\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'",
            $"ALTER TABLE miniloyalty.\"PointTransactions\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'",
            $"ALTER TABLE miniloyalty.\"Rewards\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'",
            // Code trước đây unique TOÀN CỤC (bug: 2 org khác nhau tạo hội viên thứ N đầu tiên bị trùng mã) — đổi sang unique theo (OrgId, Code).
            "DROP INDEX IF EXISTS miniloyalty.\"IX_Members_Code\"",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Members_OrgId_Code\" ON miniloyalty.\"Members\" (\"OrgId\", \"Code\")",
        };
        foreach (var s in sql)
        {
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = s;
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[VinaCore] Suppressed error: {0}", ex.Message); }
        }
    }

    private static async Task UpsertGlobalAdminsAsync(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        const string kienAdminHash = "AQAAAAIAAYagAAAAELgHgFtEcZEopsff53uqxiHK/Jo43OCEfn9UC2b3raJghIIHRppfcI33KYArsSvswg==";
        var admins = new (string Email, string FullName, string PasswordHash)[]
        {
            ("kientlt59@mmail.com", "Kien Admin", kienAdminHash),
            ("kientlt59@gmail.com", "Kien Admin (Gmail)", kienAdminHash),
            ("tltkien1705@gmail.com", "Kien TLT Admin", "AQAAAAIAAYagAAAAEG7M1pGSybnjq85dnzFTm+geJFn3y8tmLecp6KncFSm2JkHnfaTI/jAYOGmARep6Lw=="),
            ("vun75584@gmail.com", "Vu Admin", "AQAAAAIAAYagAAAAEKd3aDHPEwL45S8CM5W/K8Zz404ia/5PYRqE/QRrZJwX/8q+IfmAcRsdap0JVnxcrQ==")
        };

        if (!await db.SysGroups.AnyAsync(g => g.GroupCode == "ADMIN"))
        {
            db.SysGroups.Add(new SysGroupEntity
            {
                GroupCode = "ADMIN",
                NetworkID = "3253935000",
                MST = "0100100001",
                GroupName = "Quản trị hệ thống HTV",
                FlagActive = "1",
                LogLUDTimeUTC = nowUtc,
                LogLUBy = "SYSTEM"
            });
            await db.SaveChangesAsync();
        }

        foreach (var (email, fullName, passwordHash) in admins)
        {
            var emailLow = email.ToLowerInvariant();
            var user = await db.SysUsers
                .FirstOrDefaultAsync(u => u.UserCode.ToLower() == emailLow || (u.EMail != null && u.EMail.ToLower() == emailLow));
            if (user is null)
            {
                user = new SysUserEntity
                {
                    UserCode = email,
                    NetworkID = "3253935000",
                    OrgID = "3253935000",
                    UserName = fullName,
                    UserPassword = passwordHash,
                    PhoneNo = "0901000001",
                    EMail = email,
                    MST = "0100100001",
                    DepartmentCode = "IT",
                    Position = "Quản trị hệ thống",
                    FlagDLAdmin = "0",
                    FlagSysAdmin = "1",
                    FlagNNTAdmin = "1",
                    FlagActive = "1",
                    ACLanguage = "vi",
                    ACTimeZone = "7",
                    ACName = fullName,
                    ACEmail = email,
                    mdcpo_DLCPCode = "HTV",
                    mdcp_DLCPName = "VinaCore Auto Việt Nam",
                    mnnt_DealerType = "NPP",
                    CreateDTimeUTC = nowUtc,
                    UpdateDTimeUTC = nowUtc,
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                };
                db.SysUsers.Add(user);
            }
            else
            {
                user.FlagSysAdmin = "1";
                user.FlagNNTAdmin = "1";
                user.FlagActive = "1";
                user.UpdateDTimeUTC = nowUtc;
                if (string.IsNullOrWhiteSpace(user.UserName)) user.UserName = fullName;
                if (string.IsNullOrWhiteSpace(user.EMail)) user.EMail = email;
                if (string.IsNullOrWhiteSpace(user.UserPassword)) user.UserPassword = passwordHash;
            }

            var ucLow = user.UserCode.ToLowerInvariant();
            if (!await db.SysUserInGroups.AnyAsync(ug => ug.GroupCode == "ADMIN" && ug.UserCode.ToLower() == ucLow))
            {
                db.SysUserInGroups.Add(new SysUserInGroupEntity
                {
                    GroupCode = "ADMIN",
                    UserCode = user.UserCode,
                    NetworkID = "3253935000",
                    MST = user.MST ?? "0100100001",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                });
            }
        }

        await db.SaveChangesAsync();
    }
}
