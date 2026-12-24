using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Models;

namespace MiniLoyalty.Data;

public class AppDbContext : DbContext
{
    private readonly Guid _orgId;

    // ITenantContext được inject (scoped). Chốt OrgId ngay lúc dựng context (sau khi middleware đã set).
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options)
        => _orgId = tenant.OrgId;

    public DbSet<Org> Orgs => Set<Org>();
    public DbSet<RankTier> RankTiers => Set<RankTier>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<PointTransaction> PointTransactions => Set<PointTransaction>();
    public DbSet<Reward> Rewards => Set<Reward>();

    // Port 1:1 2022.7.Loyalty (Wave 1 + Wave 2)
    public DbSet<CrdMemberEntity> CrdMembers => Set<CrdMemberEntity>();
    public DbSet<CrdCardEntity> CrdCards => Set<CrdCardEntity>();
    public DbSet<CrdCardTransactionEntity> CrdCardTransactions => Set<CrdCardTransactionEntity>();
    public DbSet<MapQueryDealerMemberEntity> MapQueryDealerMembers => Set<MapQueryDealerMemberEntity>();
    public DbSet<MstNntEntity> MstNnts => Set<MstNntEntity>();
    public DbSet<MstRankPolicyEntity> MstRankPolicies => Set<MstRankPolicyEntity>();
    public DbSet<CrdCardRankEntity> CrdCardRanks => Set<CrdCardRankEntity>();
    public DbSet<CrdCardBeforeEntity> CrdCardBefores => Set<CrdCardBeforeEntity>();
    public DbSet<CrdCardAfterEntity> CrdCardAfters => Set<CrdCardAfterEntity>();
    public DbSet<CrdCardDealerUseExceptionEntity> CrdCardDealerUseExceptions => Set<CrdCardDealerUseExceptionEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 3)
    public DbSet<CrdMemberVoucherEntity> CrdMemberVouchers => Set<CrdMemberVoucherEntity>();
    public DbSet<CrdMemberVoucherTransactionEntity> CrdMemberVoucherTransactions => Set<CrdMemberVoucherTransactionEntity>();
    public DbSet<RptPeMemberVoucherDeCreaseInstEntity> RptPeMemberVoucherDeCreaseInsts => Set<RptPeMemberVoucherDeCreaseInstEntity>();
    public DbSet<MstPromotionProgramEntity> MstPromotionPrograms => Set<MstPromotionProgramEntity>();
    public DbSet<MstPromotionProgramDtlEntity> MstPromotionProgramDtls => Set<MstPromotionProgramDtlEntity>();
    public DbSet<MstPromotionProgramSpecEntity> MstPromotionProgramSpecs => Set<MstPromotionProgramSpecEntity>();
    public DbSet<CrdDealUsePromotionEntity> CrdDealUsePromotions => Set<CrdDealUsePromotionEntity>();
    public DbSet<CrdDealUsePromotionDtlEntity> CrdDealUsePromotionDtls => Set<CrdDealUsePromotionDtlEntity>();
    public DbSet<OsInosPackageEntity> OsInosPackages => Set<OsInosPackageEntity>();
    public DbSet<OsInosOrgEntity> OsInosOrgs => Set<OsInosOrgEntity>();
    public DbSet<OsInosOrgLicenseEntity> OsInosOrgLicenses => Set<OsInosOrgLicenseEntity>();
    public DbSet<OsInosOrgSolutionEntity> OsInosOrgSolutions => Set<OsInosOrgSolutionEntity>();
    public DbSet<OsInosOrderEntity> OsInosOrders => Set<OsInosOrderEntity>();
    public DbSet<OsInosUserEntity> OsInosUsers => Set<OsInosUserEntity>();
    public DbSet<OsInosDiscountCodeEntity> OsInosDiscountCodes => Set<OsInosDiscountCodeEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 4)
    public DbSet<RptPeriodSummaryEntity> RptPeriodSummaries => Set<RptPeriodSummaryEntity>();
    public DbSet<RptPeriodSummaryDtlEntity> RptPeriodSummaryDtls => Set<RptPeriodSummaryDtlEntity>();
    public DbSet<RptPeriodSummaryDtl01Entity> RptPeriodSummaryDtl01s => Set<RptPeriodSummaryDtl01Entity>();
    public DbSet<RptPeriodSummaryTransactionEntity> RptPeriodSummaryTransactions => Set<RptPeriodSummaryTransactionEntity>();
    public DbSet<RptPeriodSummaryTransactionExceptionallyEntity> RptPeriodSummaryTransactionExceptionallys => Set<RptPeriodSummaryTransactionExceptionallyEntity>();
    public DbSet<RptPeCrdTransationDeCreaseInstPeriodDtlEntity> RptPeCrdTransationDeCreaseInstPeriodDtls => Set<RptPeCrdTransationDeCreaseInstPeriodDtlEntity>();
    public DbSet<SysUserEntity> SysUsers => Set<SysUserEntity>();
    public DbSet<SysUserInGroupEntity> SysUserInGroups => Set<SysUserInGroupEntity>();
    public DbSet<CrdMemberColumnChangeEntity> CrdMemberColumnChanges => Set<CrdMemberColumnChangeEntity>();
    public DbSet<CrdMemberChangeInfoEntity> CrdMemberChangeInfos => Set<CrdMemberChangeInfoEntity>();
    public DbSet<CrdMemberChangeInfoDtlEntity> CrdMemberChangeInfoDtls => Set<CrdMemberChangeInfoDtlEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 5)
    public DbSet<MstCustomerEntity> MstCustomers => Set<MstCustomerEntity>();
    public DbSet<UserOwnerCustomerEntity> UserOwnerCustomers => Set<UserOwnerCustomerEntity>();
    public DbSet<MstCustomerInCustomerGroupEntity> MstCustomerInCustomerGroups => Set<MstCustomerInCustomerGroupEntity>();
    public DbSet<MstCustomerInAreaEntity> MstCustomerInAreas => Set<MstCustomerInAreaEntity>();
    public DbSet<CustomerInCustomerEntity> CustomerInCustomers => Set<CustomerInCustomerEntity>();
    public DbSet<MstCustomerGroupEntity> MstCustomerGroups => Set<MstCustomerGroupEntity>();
    public DbSet<MstCustomerGroupImagesEntity> MstCustomerGroupImages => Set<MstCustomerGroupImagesEntity>();
    public DbSet<MstCardTypeEntity> MstCardTypes => Set<MstCardTypeEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 6)
    public DbSet<MstDealerCpEntity> MstDealerCps => Set<MstDealerCpEntity>();
    public DbSet<MapDealerCpOrgEntity> MapDealerCpOrgs => Set<MapDealerCpOrgEntity>();
    public DbSet<ReqMemberRegisterEntity> ReqMemberRegisters => Set<ReqMemberRegisterEntity>();
    public DbSet<ReqMemberRegisterIdAttachFileEntity> ReqMemberRegisterIdAttachFiles => Set<ReqMemberRegisterIdAttachFileEntity>();
    public DbSet<ReqMemberRegisterVehicleAttachFileEntity> ReqMemberRegisterVehicleAttachFiles => Set<ReqMemberRegisterVehicleAttachFileEntity>();
    public DbSet<ReqMemberRegisterAttachFileEntity> ReqMemberRegisterAttachFiles => Set<ReqMemberRegisterAttachFileEntity>();
    public DbSet<PrmVoucherNewCarEntity> PrmVoucherNewCars => Set<PrmVoucherNewCarEntity>();
    public DbSet<PrmVoucherNewCarDtlEntity> PrmVoucherNewCarDtls => Set<PrmVoucherNewCarDtlEntity>();
    public DbSet<PrmVoucherNewCarSpecEntity> PrmVoucherNewCarSpecs => Set<PrmVoucherNewCarSpecEntity>();
    public DbSet<PrmCarRecommendEntity> PrmCarRecommends => Set<PrmCarRecommendEntity>();
    public DbSet<PrmCarRecommendDtlEntity> PrmCarRecommendDtls => Set<PrmCarRecommendDtlEntity>();
    public DbSet<PrmCarRecommendSpecEntity> PrmCarRecommendSpecs => Set<PrmCarRecommendSpecEntity>();
    public DbSet<PrmCarNewEntity> PrmCarNews => Set<PrmCarNewEntity>();
    public DbSet<PrmCarNewDtlEntity> PrmCarNewDtls => Set<PrmCarNewDtlEntity>();
    public DbSet<PrmCarNewSpecEntity> PrmCarNewSpecs => Set<PrmCarNewSpecEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 7)
    public DbSet<CrdDealSerRoEntity> CrdDealSerRos => Set<CrdDealSerRoEntity>();
    public DbSet<CrdDealSerRoDtlEntity> CrdDealSerRoDtls => Set<CrdDealSerRoDtlEntity>();
    public DbSet<CrdDealSerRoVoucherEntity> CrdDealSerRoVouchers => Set<CrdDealSerRoVoucherEntity>();
    public DbSet<CrdMemberDiscountTransactionEntity> CrdMemberDiscountTransactions => Set<CrdMemberDiscountTransactionEntity>();
    public DbSet<MstParamSysEntity> MstParamSyss => Set<MstParamSysEntity>();
    public DbSet<MstExpenseTypeEntity> MstExpenseTypes => Set<MstExpenseTypeEntity>();
    public DbSet<MstPolicyExpenseTypeEntity> MstPolicyExpenseTypes => Set<MstPolicyExpenseTypeEntity>();
    public DbSet<MstPolicyMoneyToPointServiceEntity> MstPolicyMoneyToPointServices => Set<MstPolicyMoneyToPointServiceEntity>();
    public DbSet<MstPolicyMoneyToPointServiceDtlEntity> MstPolicyMoneyToPointServiceDtls => Set<MstPolicyMoneyToPointServiceDtlEntity>();
    public DbSet<MstBirthPolicyEntity> MstBirthPolicies => Set<MstBirthPolicyEntity>();
    public DbSet<MstBirthPolicyDtlEntity> MstBirthPolicyDtls => Set<MstBirthPolicyDtlEntity>();
    public DbSet<RptPeCrdTransationDeCreaseInstEntity> RptPeCrdTransationDeCreaseInsts => Set<RptPeCrdTransationDeCreaseInstEntity>();
    public DbSet<RptPeCrdTransationInCreaseHistEntity> RptPeCrdTransationInCreaseHists => Set<RptPeCrdTransationInCreaseHistEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 8)
    public DbSet<CustomerDynamicFieldEntity> CustomerDynamicFields => Set<CustomerDynamicFieldEntity>();
    public DbSet<MstTempPrintTypeEntity> MstTempPrintTypes => Set<MstTempPrintTypeEntity>();
    public DbSet<InvFTempPrintEntity> InvFTempPrints => Set<InvFTempPrintEntity>();
    public DbSet<MapDealerDiscountEntity> MapDealerDiscounts => Set<MapDealerDiscountEntity>();
    public DbSet<MstNotifyTypeEntity> MstNotifyTypes => Set<MstNotifyTypeEntity>();
    public DbSet<MstManageNotifyEntity> MstManageNotifies => Set<MstManageNotifyEntity>();
    public DbSet<MapUserInNotifyTypeEntity> MapUserInNotifyTypes => Set<MapUserInNotifyTypeEntity>();
    public DbSet<MstProvinceEntity> MstProvinces => Set<MstProvinceEntity>();
    public DbSet<MstDistrictEntity> MstDistricts => Set<MstDistrictEntity>();
    public DbSet<MstAgentEntity> MstAgents => Set<MstAgentEntity>();
    public DbSet<MstAreaEntity> MstAreas => Set<MstAreaEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 9)
    public DbSet<MstCarBrandEntity> MstCarBrands => Set<MstCarBrandEntity>();
    public DbSet<MstCarModelEntity> MstCarModels => Set<MstCarModelEntity>();
    public DbSet<MstCertificateGroupEntity> MstCertificateGroups => Set<MstCertificateGroupEntity>();
    public DbSet<MstColumnConfigEntity> MstColumnConfigs => Set<MstColumnConfigEntity>();
    public DbSet<MstCountryEntity> MstCountries => Set<MstCountryEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 10)
    public DbSet<MstParamPromotionEntity> MstParamPromotions => Set<MstParamPromotionEntity>();
    public DbSet<MstParamPromotionTypeEntity> MstParamPromotionTypes => Set<MstParamPromotionTypeEntity>();
    public DbSet<MstGovIDTypeEntity> MstGovIDTypes => Set<MstGovIDTypeEntity>();
    public DbSet<MstPurchaseTypeEntity> MstPurchaseTypes => Set<MstPurchaseTypeEntity>();
    public DbSet<RptMasterDataEntity> RptMasterDatas => Set<RptMasterDataEntity>();
    public DbSet<RptMasterDataSpecEntity> RptMasterDataSpecs => Set<RptMasterDataSpecEntity>();
    public DbSet<SysGroupEntity> SysGroups => Set<SysGroupEntity>();
    public DbSet<SysObjectEntity> SysObjects => Set<SysObjectEntity>();
    public DbSet<SysAccessEntity> SysAccesses => Set<SysAccessEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 12)
    public DbSet<MstWardEntity> MstWards => Set<MstWardEntity>();
    public DbSet<MstOrgEntity> MstOrgs => Set<MstOrgEntity>();
    public DbSet<MstDepartmentEntity> MstDepartments => Set<MstDepartmentEntity>();
    public DbSet<MstPositionEntity> MstPositions => Set<MstPositionEntity>();
    public DbSet<MstGenderEntity> MstGenders => Set<MstGenderEntity>();
    public DbSet<MstGradeEntity> MstGrades => Set<MstGradeEntity>();
    public DbSet<MstLeaveTypeEntity> MstLeaveTypes => Set<MstLeaveTypeEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 13)
    public DbSet<MstDisciplineEntity> MstDisciplines => Set<MstDisciplineEntity>();
    public DbSet<MstEthnicCategoryEntity> MstEthnicCategories => Set<MstEthnicCategoryEntity>();
    public DbSet<MstFamilyStatusEntity> MstFamilyStatuses => Set<MstFamilyStatusEntity>();
    public DbSet<MstLeaveDayEntity> MstLeaveDays => Set<MstLeaveDayEntity>();
    public DbSet<MstMajorGroupEntity> MstMajorGroups => Set<MstMajorGroupEntity>();
    public DbSet<MstMajorEntity> MstMajors => Set<MstMajorEntity>();
    public DbSet<MstPersonalBackgroundEntity> MstPersonalBackgrounds => Set<MstPersonalBackgroundEntity>();
    public DbSet<MstQualificationEntity> MstQualifications => Set<MstQualificationEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 14)
    public DbSet<MstQualificationFormEntity> MstQualificationForms => Set<MstQualificationFormEntity>();
    public DbSet<MstReligionCategoryEntity> MstReligionCategories => Set<MstReligionCategoryEntity>();
    public DbSet<MstResignReasonEntity> MstResignReasons => Set<MstResignReasonEntity>();
    public DbSet<MstSkillGroupEntity> MstSkillGroups => Set<MstSkillGroupEntity>();
    public DbSet<CrdAdjustmentRequestEntity> CrdAdjustmentRequests => Set<CrdAdjustmentRequestEntity>();

    // Port 1:1 2022.7.Loyalty (Wave 15)
    public DbSet<MstGovTaxIDEntity> MstGovTaxIDs => Set<MstGovTaxIDEntity>();
    public DbSet<MstInventoryBlockEntity> MstInventoryBlocks => Set<MstInventoryBlockEntity>();
    public DbSet<MstNNTTypeEntity> MstNNTTypes => Set<MstNNTTypeEntity>();
    public DbSet<SysModulesEntity> SysModules => Set<SysModulesEntity>();

    // CRM BIZ-DEPTH (Dedup/Merge/Enrich, Round-Robin Routing/No-Show, SavedViews)
    public DbSet<MergeAuditRecord> MergeAuditRecords => Set<MergeAuditRecord>();
    public DbSet<CustomerEnrichmentLog> CustomerEnrichmentLogs => Set<CustomerEnrichmentLog>();
    public DbSet<RoutingForm> RoutingForms => Set<RoutingForm>();
    public DbSet<AssignmentPolicy> AssignmentPolicies => Set<AssignmentPolicy>();
    public DbSet<AssignmentAdvisor> AssignmentAdvisors => Set<AssignmentAdvisor>();
    public DbSet<AssignmentQueueItem> AssignmentQueueItems => Set<AssignmentQueueItem>();
    public DbSet<ReengagementSequence> ReengagementSequences => Set<ReengagementSequence>();
    public DbSet<SavedView> SavedViews => Set<SavedView>();
    public DbSet<RecordMedia> RecordMedia => Set<RecordMedia>();
    public DbSet<ContactInquiry> ContactInquiries => Set<ContactInquiry>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<RecordMedia>().HasIndex(x => new { x.OrgId, x.Kind, x.RecordKey }).IsUnique();
        if (Database.IsNpgsql()) b.HasDefaultSchema("miniloyalty");
        b.Entity<Org>().HasIndex(x => x.ApiKey).IsUnique();
        b.Entity<RankTier>().Property(x => x.DiscountPercent).HasPrecision(5, 2);
        b.Entity<Member>(e =>
        {
            e.Property(x => x.Points).IsConcurrencyToken();   // hai quầy cùng cộng điểm: quầy sau được báo tải lại, không ghi đè
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();   // unique theo tenant (không phải toàn cục) - tránh trùng mã giữa các org
            e.HasOne(x => x.RankTier).WithMany().HasForeignKey(x => x.RankTierId);
            e.HasQueryFilter(x => x.OrgId == _orgId);           // cô lập theo tenant
        });
        b.Entity<PointTransaction>(e =>
        {
            e.HasOne(x => x.Member).WithMany(x => x.Transactions).HasForeignKey(x => x.MemberId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<Reward>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<ContactInquiry>().HasQueryFilter(x => x.OrgId == _orgId);

        // --- Port 1:1 2022.7.Loyalty ---
        b.Entity<CrdMemberEntity>(e =>
        {
            e.ToTable("Crd_Member");
            e.HasKey(x => x.MemberNo);
            e.HasIndex(x => x.PhoneNo);
            e.HasIndex(x => x.CarNo);
            e.HasIndex(x => x.VIN);
            e.HasIndex(x => new { x.MemberStatus, x.RegisStatus });
            e.HasIndex(x => x.DLCodeRegis);
        });
        b.Entity<CrdCardEntity>(e =>
        {
            e.ToTable("Crd_Card");
            e.HasKey(x => x.CardNo);
            e.HasIndex(x => new { x.MemberNo, x.CreateDTimeUTC });
        });
        b.Entity<CrdCardTransactionEntity>(e =>
        {
            e.ToTable("Crd_CardTransaction");
            e.HasKey(x => x.AutoId);
            e.HasIndex(x => new { x.MemberNo, x.DealPointType });
            e.HasIndex(x => x.CardNo);
        });
        b.Entity<MapQueryDealerMemberEntity>(e =>
        {
            e.ToTable("Map_QueryDealer_Member");
            e.HasKey(x => new { x.DLCPCode, x.MemberNo });
        });
        b.Entity<MstNntEntity>(e =>
        {
            e.ToTable("Mst_NNT");
            e.HasKey(x => x.MST);
            e.HasIndex(x => x.MSTParent);
            e.HasIndex(x => x.DLCode);
            e.HasIndex(x => x.RegisterStatus);
        });
        b.Entity<MstRankPolicyEntity>(e =>
        {
            e.ToTable("Mst_RankPolicy");
            e.HasKey(x => x.CardType);
            e.HasIndex(x => x.Value);
        });
        b.Entity<CrdCardRankEntity>(e =>
        {
            e.ToTable("Crd_CardRank");
            e.HasKey(x => x.CardRankNo);
            e.HasIndex(x => x.CreateDTimeUTC);
            e.HasIndex(x => x.CardSourceCode);
        });
        b.Entity<CrdCardBeforeEntity>(e =>
        {
            e.ToTable("Crd_CardBefore");
            e.HasKey(x => new { x.CardRankNo, x.CardNo });
            e.HasIndex(x => x.MemberNo);
        });
        b.Entity<CrdCardAfterEntity>(e =>
        {
            e.ToTable("Crd_CardAfter");
            e.HasKey(x => new { x.CardRankNo, x.CardNo });
            e.HasIndex(x => x.MemberNo);
        });
        b.Entity<CrdCardDealerUseExceptionEntity>(e =>
        {
            e.ToTable("Crd_CardDealerUseException");
            e.HasKey(x => new { x.CardNo, x.DealerCode });
        });

        // --- Wave 3 ---
        b.Entity<CrdMemberVoucherEntity>(e =>
        {
            e.ToTable("Crd_MemberVoucher");
            e.HasKey(x => new { x.MemberNo, x.VoucherNo });
            e.HasIndex(x => x.FlagActive);
        });
        b.Entity<CrdMemberVoucherTransactionEntity>(e =>
        {
            e.ToTable("Crd_MemberVoucherTransaction");
            e.HasKey(x => x.AutoId);
            e.HasIndex(x => new { x.MemberNo, x.DealPointType });
            e.HasIndex(x => x.RefNo);
            e.HasIndex(x => x.CreateDate);
        });
        b.Entity<RptPeMemberVoucherDeCreaseInstEntity>(e =>
        {
            e.ToTable("RptPE_MemberVoucherDeCreaseInst");
            e.HasKey(x => new { x.RptPEPDCInstNo, x.MemberNo, x.CardNo, x.RefNoIC, x.RefNoDC });
            e.HasIndex(x => x.RefNoDC);
            e.HasIndex(x => x.VoucherNo);
        });
        b.Entity<MstPromotionProgramEntity>(e =>
        {
            e.ToTable("Mst_PromotionProgram");
            e.HasKey(x => x.PrProgramCode);
        });
        b.Entity<MstPromotionProgramDtlEntity>(e =>
        {
            e.ToTable("Mst_PromotionProgramDtl");
            e.HasKey(x => new { x.PrProgramCode, x.CardType });
        });
        b.Entity<MstPromotionProgramSpecEntity>(e =>
        {
            e.ToTable("Mst_PromotionProgramSpec");
            e.HasKey(x => new { x.PrProgramCode, x.DLCode });
        });
        b.Entity<CrdDealUsePromotionEntity>(e =>
        {
            e.ToTable("Crd_DealUsePromotion");
            e.HasKey(x => x.DealUsePrmNo);
            e.HasIndex(x => x.CardNo);
            e.HasIndex(x => x.UsePrmDTime);
        });
        b.Entity<CrdDealUsePromotionDtlEntity>(e =>
        {
            e.ToTable("Crd_DealUsePromotionDtl");
            e.HasKey(x => new { x.DealUsePrmNo, x.PrProgramCode });
        });
        b.Entity<OsInosPackageEntity>(e => { e.ToTable("OS_Inos_Package"); e.HasKey(x => x.Id); });
        b.Entity<OsInosOrgEntity>(e => { e.ToTable("OS_Inos_Org"); e.HasKey(x => x.Id); });
        b.Entity<OsInosOrgLicenseEntity>(e => { e.ToTable("OS_Inos_OrgLicense"); e.HasKey(x => x.Id); e.HasIndex(x => x.OrgID); });
        b.Entity<OsInosOrgSolutionEntity>(e => { e.ToTable("OS_Inos_OrgSolution"); e.HasKey(x => x.Id); });
        b.Entity<OsInosOrderEntity>(e => { e.ToTable("OS_Inos_Order"); e.HasKey(x => x.Id); e.HasIndex(x => x.OrgId); });
        b.Entity<OsInosUserEntity>(e => { e.ToTable("OS_Inos_User"); e.HasKey(x => x.Id); e.HasIndex(x => x.Email).IsUnique(); });
        b.Entity<OsInosDiscountCodeEntity>(e => { e.ToTable("OS_Inos_DiscountCode"); e.HasKey(x => x.Code); });

        // --- Wave 4 ---
        b.Entity<RptPeriodSummaryEntity>(e =>
        {
            e.ToTable("Rpt_PeriodSummary");
            e.HasKey(x => new { x.PeriodMonth, x.DLCPCode });
        });
        b.Entity<RptPeriodSummaryDtlEntity>(e =>
        {
            e.ToTable("Rpt_PeriodSummaryDtl");
            e.HasKey(x => new { x.PeriodMonth, x.DLCPCode, x.PeriodMonthDay });
        });
        b.Entity<RptPeriodSummaryDtl01Entity>(e =>
        {
            e.ToTable("Rpt_PeriodSummaryDtl_01");
            e.HasKey(x => new { x.PeriodMonth, x.DLCPCode, x.PeriodMonthDay });
        });
        b.Entity<RptPeriodSummaryTransactionEntity>(e =>
        {
            e.ToTable("Rpt_PeriodSummary_Transaction");
            e.HasKey(x => new { x.PeriodMonth, x.AutoID });
            e.HasIndex(x => x.DLCode);
            e.HasIndex(x => x.MemberNo);
        });
        b.Entity<RptPeriodSummaryTransactionExceptionallyEntity>(e =>
        {
            e.ToTable("Rpt_PeriodSummary_TransactionExceptionally");
            e.HasKey(x => new { x.PeriodMonth, x.AutoID });
            e.HasIndex(x => x.DLCodeExceptionally);
        });
        b.Entity<RptPeCrdTransationDeCreaseInstPeriodDtlEntity>(e =>
        {
            e.ToTable("RptPE_CrdTransationDeCreaseInstPeriodDtl");
            e.HasKey(x => new { x.PeriodMonth, x.RptPEPDCInstNo });
            e.HasIndex(x => x.DLCodeTranDC);
            e.HasIndex(x => x.CreateDateUTCDC);
        });
        b.Entity<SysUserEntity>(e =>
        {
            e.ToTable("Sys_User");
            e.HasKey(x => x.UserCode);
            e.HasIndex(x => x.OrgID);
            e.HasIndex(x => x.MST);
            e.HasIndex(x => x.FlagActive);
        });
        b.Entity<SysUserInGroupEntity>(e =>
        {
            e.ToTable("Sys_UserInGroup");
            e.HasKey(x => new { x.GroupCode, x.UserCode });
        });
        b.Entity<CrdMemberColumnChangeEntity>(e =>
        {
            e.ToTable("Crd_MemberColumnChange");
            e.HasKey(x => x.ColumnCode);
        });
        b.Entity<CrdMemberChangeInfoEntity>(e =>
        {
            e.ToTable("Crd_MemberChangeInfo");
            e.HasKey(x => x.RequestNo);
            e.HasIndex(x => x.MemberNo);
            e.HasIndex(x => x.DLCodeRequest);
            e.HasIndex(x => x.RequestStatus);
            e.HasIndex(x => x.CreateDTimeUTC);
        });
        b.Entity<CrdMemberChangeInfoDtlEntity>(e =>
        {
            e.ToTable("Crd_MemberChangeInfoDtl");
            e.HasKey(x => new { x.RequestNo, x.ColumnCode });
        });

        // --- Wave 5 ---
        b.Entity<MstCustomerEntity>(e =>
        {
            e.ToTable("Mst_Customer");
            e.HasKey(x => new { x.OrgID, x.CustomerCodeSys });
            e.HasIndex(x => x.CustomerCode);
            e.HasIndex(x => x.CustomerPhoneNo);
            e.HasIndex(x => x.CustomerMobilePhone);
            e.HasIndex(x => x.CustomerEmail);
            e.HasIndex(x => x.FlagActive);
        });
        b.Entity<UserOwnerCustomerEntity>(e =>
        {
            e.ToTable("UserOwner_Customer");
            e.HasKey(x => new { x.UserCode, x.OrgID, x.CustomerCodeSys });
        });
        b.Entity<MstCustomerInCustomerGroupEntity>(e =>
        {
            e.ToTable("Mst_CustomerInCustomerGroup");
            e.HasKey(x => new { x.CustomerGrpCode, x.CustomerCodeSys, x.OrgID });
        });
        b.Entity<MstCustomerInAreaEntity>(e =>
        {
            e.ToTable("Mst_CustomerInArea");
            e.HasKey(x => new { x.AreaCode, x.CustomerCodeSys, x.OrgID });
        });
        b.Entity<CustomerInCustomerEntity>(e =>
        {
            e.ToTable("Customer_InCustomer");
            e.HasKey(x => new { x.OrgID, x.CustomerCodeSysPerson, x.CustomerCodeSysOrg });
        });
        b.Entity<MstCustomerGroupEntity>(e =>
        {
            e.ToTable("Mst_CustomerGroup");
            e.HasKey(x => new { x.OrgID, x.CustomerGrpCode });
            e.HasIndex(x => x.CustomerGrpCodeParent);
            e.HasIndex(x => x.FlagActive);
        });
        b.Entity<MstCustomerGroupImagesEntity>(e =>
        {
            e.ToTable("Mst_CustomerGroupImages");
            e.HasKey(x => x.AutoID);
            e.HasIndex(x => new { x.OrgID, x.CustomerGrpCode });
        });
        b.Entity<MstCardTypeEntity>(e =>
        {
            e.ToTable("Mst_CardType");
            e.HasKey(x => x.CardType);
            e.HasIndex(x => x.Value);
            e.HasIndex(x => x.FlagActive);
        });

        // --- Wave 6 ---
        b.Entity<MstDealerCpEntity>(e =>
        {
            e.ToTable("Mst_DealerCP");
            e.HasKey(x => x.DLCPCode);
            e.HasIndex(x => x.DLCPCodeParent);
            e.HasIndex(x => x.FlagActive);
        });
        b.Entity<MapDealerCpOrgEntity>(e =>
        {
            e.ToTable("Map_DealerCP_Org");
            e.HasKey(x => new { x.DLCPCode, x.OrgID });
            e.HasIndex(x => x.OrgID);
        });
        b.Entity<ReqMemberRegisterEntity>(e =>
        {
            e.ToTable("Req_MemberRegister");
            e.HasKey(x => x.ReqMemberRegisterCodeSys);
            e.HasIndex(x => x.ReqMemberRegisterCode);
            e.HasIndex(x => x.ReqMemberRegisterCodeOS);
            e.HasIndex(x => x.DLCodeRegis);
            e.HasIndex(x => x.VIN);
            e.HasIndex(x => x.CarNo);
            e.HasIndex(x => x.ReqMemberRegisterStatus);
        });
        b.Entity<ReqMemberRegisterIdAttachFileEntity>(e =>
        {
            e.ToTable("Req_MemberRegisterIDAttachFile");
            e.HasKey(x => new { x.ReqMemberRegisterCodeSys, x.Idx });
        });
        b.Entity<ReqMemberRegisterVehicleAttachFileEntity>(e =>
        {
            e.ToTable("Req_MemberRegisterVehicleAttachFile");
            e.HasKey(x => new { x.ReqMemberRegisterCodeSys, x.Idx });
        });
        b.Entity<ReqMemberRegisterAttachFileEntity>(e =>
        {
            e.ToTable("Req_MemberRegisterAttachFile");
            e.HasKey(x => new { x.ReqMemberRegisterCodeSys, x.Idx });
        });
        b.Entity<PrmVoucherNewCarEntity>(e =>
        {
            e.ToTable("Prm_VoucherNewCar");
            e.HasKey(x => x.PrmVoucherCode);
            e.HasIndex(x => x.PrmVoucherStatus);
            e.HasIndex(x => new { x.EffDateStart, x.EffDateEnd });
        });
        b.Entity<PrmVoucherNewCarDtlEntity>(e =>
        {
            e.ToTable("Prm_VoucherNewCarDtl");
            e.HasKey(x => new { x.PrmVoucherCode, x.Idx });
        });
        b.Entity<PrmVoucherNewCarSpecEntity>(e =>
        {
            e.ToTable("Prm_VoucherNewCarSpec");
            e.HasKey(x => new { x.PrmVoucherCode, x.Idx, x.ModelCode });
        });
        b.Entity<PrmCarRecommendEntity>(e =>
        {
            e.ToTable("Prm_CarRecommend");
            e.HasKey(x => x.PRMCRCodeSys);
            e.HasIndex(x => x.DLCPCode);
            e.HasIndex(x => x.PRMCRStatus);
            e.HasIndex(x => new { x.EffDateStart, x.EffDateEnd });
        });
        b.Entity<PrmCarRecommendDtlEntity>(e =>
        {
            e.ToTable("Prm_CarRecommendDtl");
            e.HasKey(x => new { x.PRMCRCodeSys, x.Idx });
        });
        b.Entity<PrmCarRecommendSpecEntity>(e =>
        {
            e.ToTable("Prm_CarRecommendSpec");
            e.HasKey(x => new { x.PRMCRCodeSys, x.Idx, x.ModelCode });
        });
        b.Entity<PrmCarNewEntity>(e =>
        {
            e.ToTable("Prm_CarNew");
            e.HasKey(x => x.PRMCNCodeSys);
            e.HasIndex(x => x.DLCPCode);
            e.HasIndex(x => x.PRMCNStatus);
            e.HasIndex(x => new { x.EffDateStart, x.EffDateEnd });
        });
        b.Entity<PrmCarNewDtlEntity>(e =>
        {
            e.ToTable("Prm_CarNewDtl");
            e.HasKey(x => new { x.PRMCNCodeSys, x.Idx });
        });
        b.Entity<PrmCarNewSpecEntity>(e =>
        {
            e.ToTable("Prm_CarNewSpec");
            e.HasKey(x => new { x.PRMCNCodeSys, x.Idx, x.ModelCode });
        });

        // --- Wave 7 ---
        b.Entity<CrdDealSerRoEntity>(e =>
        {
            e.ToTable("Crd_DealSerRO");
            e.HasKey(x => x.DealSerRONo);
            e.HasIndex(x => x.MemberNo);
            e.HasIndex(x => x.CardNo);
            e.HasIndex(x => x.DLCode);
        });
        b.Entity<CrdDealSerRoDtlEntity>(e =>
        {
            e.ToTable("Crd_DealSerRODtl");
            e.HasKey(x => new { x.DealSerRONo, x.ExpenseType });
        });
        b.Entity<CrdDealSerRoVoucherEntity>(e =>
        {
            e.ToTable("Crd_DealSerROVoucher");
            e.HasKey(x => new { x.DealSerRONo, x.VoucherNo });
        });
        b.Entity<CrdMemberDiscountTransactionEntity>(e =>
        {
            e.ToTable("Crd_MemberDiscountTransaction");
            e.HasKey(x => x.AutoId);
            e.HasIndex(x => new { x.MemberNo, x.DealPointType });
            e.HasIndex(x => x.CreateDate);
            e.HasIndex(x => x.RefNo);
        });
        b.Entity<MstParamSysEntity>(e =>
        {
            e.ToTable("Mst_ParamSys");
            e.HasKey(x => x.ParamCode);
        });
        b.Entity<MstExpenseTypeEntity>(e =>
        {
            e.ToTable("Mst_ExpenseType");
            e.HasKey(x => x.ExpenseType);
        });
        b.Entity<MstPolicyExpenseTypeEntity>(e =>
        {
            e.ToTable("Mst_PolicyExpenseType");
            e.HasKey(x => new { x.PolicyExpenseTypeNo, x.ExpenseType });
            e.HasIndex(x => x.ExpenseType);
        });
        b.Entity<MstPolicyMoneyToPointServiceEntity>(e =>
        {
            e.ToTable("Mst_PolicyMoneyToPointService");
            e.HasKey(x => x.PolicyCode);
        });
        b.Entity<MstPolicyMoneyToPointServiceDtlEntity>(e =>
        {
            e.ToTable("Mst_PolicyMoneyToPointServiceDtl");
            e.HasKey(x => new { x.PolicyCode, x.CardType });
        });
        b.Entity<MstBirthPolicyEntity>(e =>
        {
            e.ToTable("Mst_BirthPolicy");
            e.HasKey(x => x.BirthPolicyNo);
        });
        b.Entity<MstBirthPolicyDtlEntity>(e =>
        {
            e.ToTable("Mst_BirthPolicyDtl");
            e.HasKey(x => new { x.BirthPolicyNo, x.CardType });
        });
        b.Entity<RptPeCrdTransationDeCreaseInstEntity>(e =>
        {
            e.ToTable("RptPE_CrdTransationDeCreaseInst");
            e.HasKey(x => new { x.RptPEPDCInstNo, x.MemberNo, x.CardNo, x.RefNoIC, x.RefNoDC });
            e.HasIndex(x => x.RefNoIC);
            e.HasIndex(x => x.RefNoDC);
        });
        b.Entity<RptPeCrdTransationInCreaseHistEntity>(e =>
        {
            e.ToTable("RptPE_CrdTransationInCreaseHist");
            e.HasKey(x => new { x.RptPEPDCInstNo, x.MemberNo, x.CardNo, x.RefNo });
            e.HasIndex(x => x.RefNo);
        });

        // --- Wave 8 ---
        b.Entity<CustomerDynamicFieldEntity>(e =>
        {
            e.ToTable("Customer_DynamicField");
            e.HasKey(x => x.OrgID);
        });
        b.Entity<MstTempPrintTypeEntity>(e =>
        {
            e.ToTable("Mst_TempPrintType");
            e.HasKey(x => x.TempPrintType);
        });
        b.Entity<InvFTempPrintEntity>(e =>
        {
            e.ToTable("InvF_TempPrint");
            e.HasKey(x => x.IF_TempPrintNo);
            e.HasIndex(x => new { x.OrgID, x.TempPrintType });
        });
        b.Entity<MapDealerDiscountEntity>(e =>
        {
            e.ToTable("Map_DealerDiscount");
            e.HasKey(x => new { x.DLCode, x.DiscountCode });
        });
        b.Entity<MstNotifyTypeEntity>(e =>
        {
            e.ToTable("Mst_NotifyType");
            e.HasKey(x => x.NotifyType);
        });
        b.Entity<MstManageNotifyEntity>(e =>
        {
            e.ToTable("Mst_ManageNotify");
            e.HasKey(x => x.UserCode);
        });
        b.Entity<MapUserInNotifyTypeEntity>(e =>
        {
            e.ToTable("Map_UserInNotifyType");
            e.HasKey(x => new { x.UserCode, x.NotifyType });
        });
        b.Entity<MstProvinceEntity>(e =>
        {
            e.ToTable("Mst_Province");
            e.HasKey(x => x.ProvinceCode);
        });
        b.Entity<MstDistrictEntity>(e =>
        {
            e.ToTable("Mst_District");
            e.HasKey(x => new { x.ProvinceCode, x.DistrictCode });
        });
        b.Entity<MstAgentEntity>(e =>
        {
            e.ToTable("Mst_Agent");
            e.HasKey(x => x.AgentCode);
            e.HasIndex(x => new { x.ProvinceCode, x.DistrictCode });
        });
        b.Entity<MstAreaEntity>(e =>
        {
            e.ToTable("Mst_Area");
            e.HasKey(x => new { x.OrgID, x.AreaCode });
            e.HasIndex(x => new { x.OrgID, x.AreaCodeParent });
        });

        // --- Wave 9 ---
        b.Entity<MstCarBrandEntity>(e =>
        {
            e.ToTable("Mst_CarBrand");
            e.HasKey(x => x.BrandCode);
        });
        b.Entity<MstCarModelEntity>(e =>
        {
            e.ToTable("Mst_CarModel");
            e.HasKey(x => x.ModelCode);
            e.HasIndex(x => x.BrandCode);
        });
        b.Entity<MstCertificateGroupEntity>(e =>
        {
            e.ToTable("Mst_CertificateGroup");
            e.HasKey(x => x.CertificateGroupCode);
        });
        b.Entity<MstColumnConfigEntity>(e =>
        {
            e.ToTable("Mst_ColumnConfig");
            e.HasKey(x => x.AutoId);
            e.HasIndex(x => new { x.OrgID, x.TableName, x.ColumnName }).IsUnique();
        });
        b.Entity<MstCountryEntity>(e =>
        {
            e.ToTable("Mst_Country");
            e.HasKey(x => x.CountryCode);
        });

        // --- Wave 10 ---
        b.Entity<MstParamPromotionEntity>(e =>
        {
            e.ToTable("Mst_ParamPromotion");
            e.HasKey(x => new { x.PrProgramCode, x.ParamPrType });
            e.HasIndex(x => x.ParamPrType);
        });
        b.Entity<MstParamPromotionTypeEntity>(e =>
        {
            e.ToTable("Mst_ParamPromotionType");
            e.HasKey(x => x.ParamPrType);
        });

        // --- Wave 11 ---
        b.Entity<MstGovIDTypeEntity>(e =>
        {
            e.ToTable("Mst_GovIDType");
            e.HasKey(x => x.GovIDType);
        });
        b.Entity<MstPurchaseTypeEntity>(e =>
        {
            e.ToTable("Mst_PurchaseType");
            e.HasKey(x => x.PurchaseType);
        });
        b.Entity<RptMasterDataEntity>(e =>
        {
            e.ToTable("Rpt_MasterData");
            e.HasKey(x => x.PeriodMonth);
        });
        b.Entity<RptMasterDataSpecEntity>(e =>
        {
            e.ToTable("Rpt_MasterDataSpec");
            e.HasKey(x => new { x.PeriodMonth, x.DLCPCode });
            e.HasIndex(x => x.DLCPCode);
        });
        b.Entity<SysGroupEntity>(e =>
        {
            e.ToTable("Sys_Group");
            e.HasKey(x => x.GroupCode);
        });
        b.Entity<SysObjectEntity>(e =>
        {
            e.ToTable("Sys_Object");
            e.HasKey(x => x.ObjectCode);
            e.HasIndex(x => x.ObjectType);
        });
        b.Entity<SysAccessEntity>(e =>
        {
            e.ToTable("Sys_Access");
            e.HasKey(x => new { x.GroupCode, x.ObjectCode });
            e.HasIndex(x => x.ObjectCode);
        });

        // --- Wave 12 ---
        b.Entity<MstWardEntity>(e =>
        {
            e.ToTable("Mst_Ward");
            e.HasKey(x => x.WardCode);
            e.HasIndex(x => new { x.ProvinceCode, x.DistrictCode });
        });
        b.Entity<MstOrgEntity>(e =>
        {
            e.ToTable("Mst_Org");
            e.HasKey(x => x.OrgID);
            e.HasIndex(x => x.OrgParent);
        });
        b.Entity<MstDepartmentEntity>(e =>
        {
            e.ToTable("Mst_Department");
            e.HasKey(x => x.DepartmentCode);
            e.HasIndex(x => x.OrgID);
        });
        b.Entity<MstPositionEntity>(e =>
        {
            e.ToTable("Mst_Position");
            e.HasKey(x => new { x.OrgID, x.PositionCode });
        });
        b.Entity<MstGenderEntity>(e =>
        {
            e.ToTable("Mst_Gender");
            e.HasKey(x => x.GenderCode);
        });
        b.Entity<MstGradeEntity>(e =>
        {
            e.ToTable("Mst_Grade");
            e.HasKey(x => x.GradeCode);
        });
        b.Entity<MstLeaveTypeEntity>(e =>
        {
            e.ToTable("Mst_LeaveType");
            e.HasKey(x => x.LeaveTypeCode);
        });

        // --- Wave 13 ---
        b.Entity<MstDisciplineEntity>(e =>
        {
            e.ToTable("Mst_Discipline");
            e.HasKey(x => x.DisciplineCode);
        });
        b.Entity<MstEthnicCategoryEntity>(e =>
        {
            e.ToTable("Mst_EthnicCategory");
            e.HasKey(x => x.EthnicCode);
        });
        b.Entity<MstFamilyStatusEntity>(e =>
        {
            e.ToTable("Mst_FamilyStatus");
            e.HasKey(x => x.FamilyStatusCode);
        });
        b.Entity<MstLeaveDayEntity>(e =>
        {
            e.ToTable("Mst_LeaveDay");
            e.HasKey(x => x.LeaveDayCodeSys);
        });
        b.Entity<MstMajorGroupEntity>(e =>
        {
            e.ToTable("Mst_MajorGroup");
            e.HasKey(x => x.MajorGroupCode);
        });
        b.Entity<MstMajorEntity>(e =>
        {
            e.ToTable("Mst_Major");
            e.HasKey(x => x.MajorCode);
            e.HasIndex(x => x.MajorGroupCode);
        });
        b.Entity<MstPersonalBackgroundEntity>(e =>
        {
            e.ToTable("Mst_PersonalBackground");
            e.HasKey(x => x.PersonalBGCode);
        });
        b.Entity<MstQualificationEntity>(e =>
        {
            e.ToTable("Mst_Qualification");
            e.HasKey(x => x.QualificationCode);
        });

        // --- Wave 14 ---
        b.Entity<MstQualificationFormEntity>(e =>
        {
            e.ToTable("Mst_QualificationForm");
            e.HasKey(x => x.QualificationFormCode);
        });
        b.Entity<MstReligionCategoryEntity>(e =>
        {
            e.ToTable("Mst_ReligionCategory");
            e.HasKey(x => x.ReligionCode);
        });
        b.Entity<MstResignReasonEntity>(e =>
        {
            e.ToTable("Mst_ResignReason");
            e.HasKey(x => new { x.OrgID, x.ReasonID });
        });
        b.Entity<MstSkillGroupEntity>(e =>
        {
            e.ToTable("Mst_SkillGroup");
            e.HasKey(x => x.SkillGroupCode);
        });
        b.Entity<CrdAdjustmentRequestEntity>(e =>
        {
            e.ToTable("Crd_AdjustmentRequest");
            e.HasKey(x => x.AdjId);
            e.HasIndex(x => x.RefNo);
            e.HasIndex(x => x.Status);
        });

        // --- Wave 15 ---
        b.Entity<MstGovTaxIDEntity>(e =>
        {
            e.ToTable("Mst_GovTaxID");
            e.HasKey(x => x.GovTaxID);
            e.HasIndex(x => x.ProvinceCode);
        });
        b.Entity<MstInventoryBlockEntity>(e =>
        {
            e.ToTable("Mst_InventoryBlock");
            e.HasKey(x => x.InvBlockCode);
            e.HasIndex(x => x.ShelfCode);
        });
        b.Entity<MstNNTTypeEntity>(e =>
        {
            e.ToTable("Mst_NNTType");
            e.HasKey(x => x.NNTType);
        });
        b.Entity<SysModulesEntity>(e =>
        {
            e.ToTable("Sys_Modules");
            e.HasKey(x => x.ModuleCode);
            e.HasIndex(x => x.SolutionCode);
        });

        // --- CRM BIZ-DEPTH ---
        b.Entity<MergeAuditRecord>(e =>
        {
            e.ToTable("Crm_MergeAuditRecord");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.WinnerId);
            e.HasIndex(x => x.LoserId);
        });
        b.Entity<CustomerEnrichmentLog>(e =>
        {
            e.ToTable("Crm_CustomerEnrichmentLog");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.CustomerId);
        });
        b.Entity<RoutingForm>(e =>
        {
            e.ToTable("Crm_RoutingForm");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Code);
        });
        b.Entity<AssignmentPolicy>(e =>
        {
            e.ToTable("Crm_AssignmentPolicy");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Code);
        });
        b.Entity<AssignmentAdvisor>(e =>
        {
            e.ToTable("Crm_AssignmentAdvisor");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.PolicyId, x.IsAvailable });
        });
        b.Entity<AssignmentQueueItem>(e =>
        {
            e.ToTable("Crm_AssignmentQueue");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.TicketCode);
            e.HasIndex(x => x.MemberNo);
        });
        b.Entity<ReengagementSequence>(e =>
        {
            e.ToTable("Crm_ReengagementSequence");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.Kind, x.Status });
            e.HasIndex(x => x.MemberNo);
        });
        b.Entity<SavedView>(e =>
        {
            e.ToTable("Crm_SavedView");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.AppCode, x.ScreenKey });
        });
    }

    // Tự đóng dấu OrgId cho mọi bản ghi mới thuộc tenant hiện tại (khỏi sửa từng service).
    public override int SaveChanges()
    {
        StampOrg();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        StampOrg();
        return base.SaveChangesAsync(ct);
    }

    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added) e.Entity.OrgId = _orgId;   // không nhận mã tổ chức từ thân yêu cầu
            else if (e.State == EntityState.Modified && e.Property(x => x.OrgId).IsModified) e.Entity.OrgId = e.Property(x => x.OrgId).OriginalValue;
    }
}
