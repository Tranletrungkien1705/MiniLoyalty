using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using Xunit;

namespace MiniLoyalty.Tests;

public class Wave9PortTests
{
    private static async Task<(AppDbContext Db, SqliteConnection Conn)> NewDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new AppDbContext(options, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, conn);
    }

    private static (int Status, JsonElement Body) ReadResult(IActionResult result)
    {
        if (result is ObjectResult obj)
        {
            var json = JsonSerializer.Serialize(obj.Value);
            return (obj.StatusCode ?? 200, JsonDocument.Parse(json).RootElement);
        }
        if (result is StatusCodeResult sc)
            return (sc.StatusCode, JsonDocument.Parse("{}").RootElement);
        throw new InvalidOperationException($"Unsupported IActionResult: {result.GetType().Name}");
    }

    // 1. MstBirthPolicyController
    [Fact]
    public async Task Wave9_MstBirthPolicy_Guards_Save_Update_AntiWipe_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstBirthPolicyController(db);
            var futureStart = DateTime.UtcNow.AddDays(30).ToString("yyyy-MM-dd");

            // Negative: FlagPoint == FlagVoucher ('1' & '1') -> InvalidFlagPointVoucher
            var badXor = ReadResult(await ctrl.Save(new MstBirthPolicySaveReq
            {
                Mst_BirthPolicy = new MstBirthPolicyInputReq
                {
                    BirthPolicyNo = "BP-BAD-XOR",
                    BirthPolicyName = "Bad XOR",
                    EffDateStart = futureStart,
                    FlagPoint = "1",
                    FlagVoucher = "1"
                },
                Lst_Mst_BirthPolicyDtl = [new MstBirthPolicyDtlInputReq { CardType = "G", Point = 100 }]
            }));
            Assert.Equal(400, badXor.Status);
            Assert.Equal(LoyaltyErrors.Mst_BirthPolicy_SaveX_InvalidFlagPointVoucher, badXor.Body.GetProperty("ErrorCode").GetString());

            // Negative: VoucherValue > 0 without VoucherExpireDays > 0 -> InvalidValue
            var badVal = ReadResult(await ctrl.Save(new MstBirthPolicySaveReq
            {
                Mst_BirthPolicy = new MstBirthPolicyInputReq
                {
                    BirthPolicyNo = "BP-BAD-VAL",
                    BirthPolicyName = "Bad Val",
                    EffDateStart = futureStart,
                    FlagPoint = "0",
                    FlagVoucher = "1"
                },
                Lst_Mst_BirthPolicyDtl = [new MstBirthPolicyDtlInputReq { CardType = "G", VoucherValue = 500000, VoucherExpireDays = 0 }]
            }));
            Assert.Equal(400, badVal.Status);
            Assert.Equal(LoyaltyErrors.Mst_BirthPolicy_SaveX_InvalidValue, badVal.Body.GetProperty("ErrorCode").GetString());

            // Negative: missing Dtl table -> Input_Mst_BirthPolicyDtlTblNotFound
            var badDtl = ReadResult(await ctrl.Save(new MstBirthPolicySaveReq
            {
                Mst_BirthPolicy = new MstBirthPolicyInputReq
                {
                    BirthPolicyNo = "BP-BAD-DTL",
                    BirthPolicyName = "No Dtl",
                    EffDateStart = futureStart,
                    FlagPoint = "1",
                    FlagVoucher = "0"
                },
                Lst_Mst_BirthPolicyDtl = null
            }));
            Assert.Equal(400, badDtl.Status);
            Assert.Equal(LoyaltyErrors.Mst_BirthPolicy_SaveX_Input_Mst_BirthPolicyDtlTblNotFound, badDtl.Body.GetProperty("ErrorCode").GetString());

            // Positive Save (future policy)
            var save = ReadResult(await ctrl.Save(new MstBirthPolicySaveReq
            {
                Mst_BirthPolicy = new MstBirthPolicyInputReq
                {
                    BirthPolicyNo = "BP-W9-2099",
                    ParamPrType = "BIRTHDAY",
                    BirthPolicyName = "Chính sách Sinh nhật W9",
                    EffDateStart = futureStart,
                    FlagPoint = "1",
                    FlagVoucher = "0",
                    Remark = "Ghi chú gốc W9"
                },
                Lst_Mst_BirthPolicyDtl =
                [
                    new MstBirthPolicyDtlInputReq { CardType = "G", Point = 1500, VoucherValue = 0, VoucherExpireDays = 0, Remark = "Dtl G" }
                ]
            }));
            Assert.Equal(200, save.Status);

            // Partial Update anti-wipe: đổi sang FlagVoucher=1, không gửi Remark -> Remark gốc vẫn giữ
            var upd = ReadResult(await ctrl.Update(new MstBirthPolicySaveReq
            {
                Mst_BirthPolicy = new MstBirthPolicyInputReq
                {
                    BirthPolicyNo = "BP-W9-2099",
                    FlagActive = "1",
                    FlagPoint = "0",
                    FlagVoucher = "1"
                },
                Lst_Mst_BirthPolicyDtl =
                [
                    new MstBirthPolicyDtlInputReq { CardType = "G", Point = 0, VoucherValue = 300000, VoucherExpireDays = 60 }
                ]
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstBirthPolicies.AsNoTracking().FirstAsync(x => x.BirthPolicyNo == "BP-W9-2099");
            Assert.Equal("Ghi chú gốc W9", reloaded.Remark);
            Assert.Equal("0", reloaded.FlagPoint);
            Assert.Equal("1", reloaded.FlagVoucher);

            // Get exact BirthPolicyNo -> trả cả Header + Dtl + FlagShow
            var get = ReadResult(await ctrl.Get(new MstBirthPolicySearchReq { BirthPolicyNo = "BP-W9-2099" }));
            Assert.Equal(200, get.Status);
            Assert.Equal(1, get.Body.GetProperty("Lst_Mst_BirthPolicy").GetArrayLength());
            Assert.Equal(1, get.Body.GetProperty("Lst_Mst_BirthPolicyDtl").GetArrayLength());

            // Delete future policy
            var del = ReadResult(await ctrl.Save(new MstBirthPolicySaveReq
            {
                FlagIsDelete = "1",
                Mst_BirthPolicy = new MstBirthPolicyInputReq { BirthPolicyNo = "BP-W9-2099" }
            }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MstBirthPolicies.AnyAsync(x => x.BirthPolicyNo == "BP-W9-2099"));
        }
    }

    // 2. MstCarBrandController
    [Fact]
    public async Task Wave9_MstCarBrand_Create_DuplicateGuard_PartialUpdate_Get_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstCarBrandController(db);

            // Negative empty BrandCode
            var badEmpty = ReadResult(await ctrl.Create(new MstCarBrandWriteReq { BrandCode = "", BrandName = "NoCode" }));
            Assert.Equal(400, badEmpty.Status);
            Assert.Equal(LoyaltyErrors.Mst_CarBrand_Create_InvalidBrandCode, badEmpty.Body.GetProperty("ErrorCode").GetString());

            // Negative duplicate VINACORE
            var dup = ReadResult(await ctrl.Create(new MstCarBrandWriteReq { BrandCode = "VINACORE", BrandName = "Dup" }));
            Assert.Equal(400, dup.Status);
            Assert.Equal(LoyaltyErrors.Mst_CarBrand_CheckDB_BrandExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Positive Create
            var create = ReadResult(await ctrl.Create(new MstCarBrandWriteReq
            {
                Mst_CarBrand = new MstCarBrandItemReq { BrandCode = "KIA", BrandName = "Kia Motors", Remark = "Hãng KIA" }
            }));
            Assert.Equal(200, create.Status);

            // Partial Update với Ft_Cols_Upd chỉ sửa BrandName -> Remark giữ nguyên
            var upd = ReadResult(await ctrl.Update(new MstCarBrandWriteReq
            {
                Ft_Cols_Upd = "Mst_CarBrand.BrandName",
                Mst_CarBrand = new MstCarBrandItemReq { BrandCode = "KIA", BrandName = "Kia Việt Nam", Remark = "AttemptWipe" }
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstCarBrands.AsNoTracking().FirstAsync(x => x.BrandCode == "KIA");
            Assert.Equal("Kia Việt Nam", reloaded.BrandName);
            Assert.Equal("Hãng KIA", reloaded.Remark);

            // Get exact
            var get = ReadResult(await ctrl.Get(new MstCarBrandSearchReq { BrandCode = "KIA" }));
            Assert.Equal(200, get.Status);
            Assert.Equal(1, get.Body.GetProperty("Lst_Mst_CarBrand").GetArrayLength());

            // Delete
            var del = ReadResult(await ctrl.Delete(new MstCarBrandWriteReq { BrandCode = "KIA" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MstCarBrands.AnyAsync(x => x.BrandCode == "KIA"));
        }
    }

    // 3. MstCarModelController
    [Fact]
    public async Task Wave9_MstCarModel_Create_BrandGuard_PartialUpdate_Get_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstCarModelController(db);

            // Negative missing BrandCode
            var badBrand = ReadResult(await ctrl.Create(new MstCarModelWriteReq { ModelCode = "UNKNOWN", BrandCode = "NO_SUCH_BRAND", ModelName = "X" }));
            Assert.Equal(400, badBrand.Status);
            Assert.Equal(LoyaltyErrors.Mst_CarBrand_CheckDB_BrandNotFound, badBrand.Body.GetProperty("ErrorCode").GetString());

            // Positive Create
            var create = ReadResult(await ctrl.Create(new MstCarModelWriteReq
            {
                Mst_CarModel = new MstCarModelItemReq { ModelCode = "PALISADE", BrandCode = "VINACORE", ModelName = "VinaCore Flagship", Remark = "SUV cỡ lớn" }
            }));
            Assert.Equal(200, create.Status);

            // Partial Update chỉ đổi ModelName -> Remark giữ nguyên
            var upd = ReadResult(await ctrl.Update(new MstCarModelWriteReq
            {
                Mst_CarModel = new MstCarModelItemReq { ModelCode = "PALISADE", ModelName = "Palisade Calligraphy" }
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstCarModels.AsNoTracking().FirstAsync(x => x.ModelCode == "PALISADE");
            Assert.Equal("Palisade Calligraphy", reloaded.ModelName);
            Assert.Equal("SUV cỡ lớn", reloaded.Remark);

            // Get enrich mcb_BrandName
            var get = ReadResult(await ctrl.Get(new MstCarModelSearchReq { ModelCode = "PALISADE" }));
            Assert.Equal(200, get.Status);
            Assert.Equal("VinaCore", get.Body.GetProperty("Lst_Mst_CarModel")[0].GetProperty("mcb_BrandName").GetString());

            // Delete
            var del = ReadResult(await ctrl.Delete(new MstCarModelWriteReq { ModelCode = "PALISADE" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MstCarModels.AnyAsync(x => x.ModelCode == "PALISADE"));
        }
    }

    // 4. MstCertificateGroupController
    [Fact]
    public async Task Wave9_MstCertificateGroup_Get_Save_PartialAntiWipe()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstCertificateGroupController(db);

            // Negative missing code on Save
            var bad = ReadResult(await ctrl.Save(new MstCertificateGroupSaveReq { CertificateGroupCode = "" }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.Mst_CertificateGroup_CheckDB_CertificateGroupCodeNotFound, bad.Body.GetProperty("ErrorCode").GetString());

            // Save new
            var save = ReadResult(await ctrl.Save(new MstCertificateGroupSaveReq
            {
                CertificateGroupCode = "BHYT",
                NetworkID = "3253935099",
                CertificateGroupName = "Thẻ BHYT",
                FlagActive = "1"
            }));
            Assert.Equal(200, save.Status);

            // Partial Update chỉ sửa FlagActive="0" -> giữ CertificateGroupName & NetworkID
            var upd = ReadResult(await ctrl.Save(new MstCertificateGroupSaveReq
            {
                CertificateGroupCode = "BHYT",
                FlagActive = "0"
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstCertificateGroups.AsNoTracking().FirstAsync(x => x.CertificateGroupCode == "BHYT");
            Assert.Equal("Thẻ BHYT", reloaded.CertificateGroupName);
            Assert.Equal("3253935099", reloaded.NetworkID);
            Assert.Equal("0", reloaded.FlagActive);

            // Get exact
            var get = ReadResult(await ctrl.Get(new MstCertificateGroupSearchReq { CertificateGroupCode = "CCCD" }));
            Assert.Equal(200, get.Status);
            Assert.Equal(1, get.Body.GetProperty("Lst_Mst_CertificateGroup").GetArrayLength());
        }
    }

    // 5. MstColumnConfigController
    [Fact]
    public async Task Wave9_MstColumnConfig_MultiOrg_Get_Update_PartialAntiWipe()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstColumnConfigController(db);

            // Negative unknown key -> Mst_ColumnConfig_CheckDB_ColumnConfigNotFound (Master.1.cs:6198,6725)
            var bad = ReadResult(await ctrl.Update(new MstColumnConfigUpdateReq
            {
                OrgID = "3253935000",
                TableName = "NoSuchTable",
                ColumnName = "NoCol",
                ColumnFormat = "X"
            }));
            Assert.Equal(400, bad.Status);
            Assert.Equal(LoyaltyErrors.Mst_ColumnConfig_CheckDB_ColumnConfigNotFound, bad.Body.GetProperty("ErrorCode").GetString());

            // Multi-org update chỉ ảnh hưởng OrgID=3253935001, KHÔNG ảnh hưởng OrgID=3253935000 cùng TableName+ColumnName
            var upd = ReadResult(await ctrl.Update(new MstColumnConfigUpdateReq
            {
                OrgID = "3253935001",
                Ft_Cols_Upd = "Mst_ColumnConfig.ColumnFormat",
                Mst_ColumnConfig = new MstColumnConfigItemReq
                {
                    OrgID = "3253935001",
                    TableName = "Crd_Member",
                    ColumnName = "MemberName",
                    ColumnFormat = "LOWER_TRIM",
                    ColumnDesc = "AttemptWipeDesc"
                }
            }));
            Assert.Equal(200, upd.Status);

            var org1 = await db.MstColumnConfigs.AsNoTracking().FirstAsync(x => x.OrgID == "3253935001" && x.TableName == "Crd_Member" && x.ColumnName == "MemberName");
            var org0 = await db.MstColumnConfigs.AsNoTracking().FirstAsync(x => x.OrgID == "3253935000" && x.TableName == "Crd_Member" && x.ColumnName == "MemberName");
            Assert.Equal("LOWER_TRIM", org1.ColumnFormat);
            Assert.Equal("Họ tên hội viên chi nhánh DL001", org1.ColumnDesc); // Anti-wipe Ft_Cols_Upd
            Assert.Equal("UPPER_TRIM", org0.ColumnFormat); // Multi-org isolation
        }
    }

    // 6. MstCountryController
    [Fact]
    public async Task Wave9_MstCountry_Create_Guards_Update_PartialAntiWipe_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstCountryController(db);

            // Negative duplicate VN
            var dup = ReadResult(await ctrl.Create(new MstCountryWriteReq { CountryCode = "VN", CountryName = "Dup" }));
            Assert.Equal(400, dup.Status);
            Assert.Equal(LoyaltyErrors.Mst_Country_CheckDB_CountryExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Negative empty CountryName
            var badName = ReadResult(await ctrl.Create(new MstCountryWriteReq { CountryCode = "SG", CountryName = "" }));
            Assert.Equal(400, badName.Status);
            Assert.Equal(LoyaltyErrors.Mst_Country_Create_InvalidCountryName, badName.Body.GetProperty("ErrorCode").GetString());

            // Create
            var create = ReadResult(await ctrl.Create(new MstCountryWriteReq { CountryCode = "SG", CountryName = "Singapore" }));
            Assert.Equal(200, create.Status);

            // Partial Update chỉ FlagActive="0" -> giữ CountryName
            var upd = ReadResult(await ctrl.Update(new MstCountryWriteReq
            {
                Ft_Cols_Upd = "Mst_Country.FlagActive",
                Mst_Country = new MstCountryItemReq { CountryCode = "SG", FlagActive = "0" }
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstCountries.AsNoTracking().FirstAsync(x => x.CountryCode == "SG");
            Assert.Equal("Singapore", reloaded.CountryName);
            Assert.Equal("0", reloaded.FlagActive);

            // Delete
            var del = ReadResult(await ctrl.Delete(new MstCountryWriteReq { CountryCode = "SG" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MstCountries.AnyAsync(x => x.CountryCode == "SG"));
        }
    }

    // 7. MstCustomerInAreaController
    [Fact]
    public async Task Wave9_MstCustomerInArea_Save_MultiOrg_AntiWipe_Get()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstCustomerInAreaController(db);

            // Negative null/empty
            var badNull = ReadResult(await ctrl.Save(null));
            Assert.Equal(400, badNull.Status);
            Assert.Equal(LoyaltyErrors.Mst_CustomerInArea_SaveX_Input_BrandTblNotFound, badNull.Body.GetProperty("ErrorCode").GetString());

            var badEmpty = ReadResult(await ctrl.Save(new MstCustomerInAreaSaveReq { Lst_Mst_CustomerInArea = [] }));
            Assert.Equal(400, badEmpty.Status);
            Assert.Equal(LoyaltyErrors.Mst_CustomerInArea_SaveX_Input_BrandTblInvalid, badEmpty.Body.GetProperty("ErrorCode").GetString());

            // Save cho CTMSYS001 (3253935001) -> KHÔNG được wipe CTMSYS003 hay Org 3253935002!
            var save = ReadResult(await ctrl.Save(new MstCustomerInAreaSaveReq
            {
                Lst_Mst_CustomerInArea =
                [
                    new MstCustomerInAreaRowReq { OrgID = "3253935001", CustomerCodeSys = "CTMSYS001", AreaCode = "CENTRAL" }
                ]
            }));
            Assert.Equal(200, save.Status);

            Assert.True(await db.MstCustomerInAreas.AnyAsync(x => x.OrgID == "3253935001" && x.CustomerCodeSys == "CTMSYS001" && x.AreaCode == "CENTRAL"));
            Assert.True(await db.MstCustomerInAreas.AnyAsync(x => x.OrgID == "3253935002" && x.CustomerCodeSys == "CTMSYS003"));

            // Get with multi-org ToDictionary enrichment (2 org cùng AreaCode "NORTH")
            var get = ReadResult(await ctrl.Get(new MstCustomerInAreaGetReq { OrgID = "3253935001", CustomerCodeSys = "CTMSYS001" }));
            Assert.Equal(200, get.Status);
            Assert.Equal(1, get.Body.GetProperty("Lst_Mst_CustomerInArea").GetArrayLength());
        }
    }

    // 8. MstCustomerInCustomerGroupController
    [Fact]
    public async Task Wave9_MstCustomerInCustomerGroup_Save_MultiOrg_AntiWipe_Get()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstCustomerInCustomerGroupController(db);

            // Negative guards
            var badNull = ReadResult(await ctrl.Save(null));
            Assert.Equal(400, badNull.Status);
            Assert.Equal(LoyaltyErrors.Mst_CustomerInCustomerGroup_SaveX_Input_BrandTblNotFound, badNull.Body.GetProperty("ErrorCode").GetString());

            // Save cho (3253935001, GRP_VIP) -> giữ nguyên (3253935001, GRP_RETAIL) và (3253935002, GRP_RETAIL)!
            var save = ReadResult(await ctrl.Save(new MstCustomerInCustomerGroupSaveReq
            {
                Lst_Mst_CustomerInCustomerGroup =
                [
                    new MstCustomerInCustomerGroupItemReq { OrgID = "3253935001", CustomerGrpCode = "GRP_VIP", CustomerCodeSys = "CTMSYS001" },
                    new MstCustomerInCustomerGroupItemReq { OrgID = "3253935001", CustomerGrpCode = "GRP_VIP", CustomerCodeSys = "CTMSYS002" }
                ]
            }));
            Assert.Equal(200, save.Status);
            Assert.True(await db.MstCustomerInCustomerGroups.AnyAsync(x => x.OrgID == "3253935001" && x.CustomerGrpCode == "GRP_VIP" && x.CustomerCodeSys == "CTMSYS002"));
            Assert.True(await db.MstCustomerInCustomerGroups.AnyAsync(x => x.OrgID == "3253935002" && x.CustomerGrpCode == "GRP_RETAIL" && x.CustomerCodeSys == "CTMSYS004"));

            // Get enrich mc_CustomerName & mcg_CustomerGrpName
            var get = ReadResult(await ctrl.Get(new MstCustomerInCustomerGroupGetReq { OrgID = "3253935001", CustomerGrpCode = "GRP_VIP" }));
            Assert.Equal(200, get.Status);
            Assert.Equal(2, get.Body.GetProperty("Lst_Mst_CustomerInCustomerGroup").GetArrayLength());
            Assert.False(string.IsNullOrEmpty(get.Body.GetProperty("Lst_Mst_CustomerInCustomerGroup")[0].GetProperty("mcg_CustomerGrpName").GetString()));
        }
    }

    // 9. Wave 8 Audit Fix Queue Regression Tests (AUDIT_FIX_QUEUE_MiniLoyalty_W8.md)
    [Fact]
    public async Task Wave8AuditFix_MapUserInNotifyType_AllowUncheckAll_WithNonEmptyList_MustNotWipe_And_ScopedEmpty_MustReturn400()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MapUserInNotifyTypeController(db);

            // Case 1: Lưu user đang lọc với AllowUncheckAll=true + Lst_Map_UserInNotifyType.Count > 0 -> KHÔNG được wipe!
            var save = ReadResult(await ctrl.Save(new MapUserInNotifyTypeSaveReq
            {
                TargetUserCode = "admin@htv.vn",
                AllowUncheckAll = true,
                Scoped = true,
                Lst_Map_UserInNotifyType =
                [
                    new MapUserInNotifyTypeItemReq { UserCode = "admin@htv.vn", NotifyType = "MemberApproved", FlagNotify = "1" },
                    new MapUserInNotifyTypeItemReq { UserCode = "admin@htv.vn", NotifyType = "BirthdayVoucher", FlagNotify = "1" }
                ]
            }));
            Assert.Equal(200, save.Status);
            Assert.Equal("SAVE", save.Body.GetProperty("Action").GetString());

            var row1 = await db.MapUserInNotifyTypes.AsNoTracking().FirstAsync(x => x.UserCode == "admin@htv.vn" && x.NotifyType == "MemberApproved");
            var row2 = await db.MapUserInNotifyTypes.AsNoTracking().FirstAsync(x => x.UserCode == "admin@htv.vn" && x.NotifyType == "BirthdayVoucher");
            Assert.Equal("1", row1.FlagNotify);
            Assert.Equal("1", row2.FlagNotify);

            // Case 2: scoped=true với danh sách rỗng -> trả 400
            var badScopedEmpty = ReadResult(await ctrl.Save(new MapUserInNotifyTypeSaveReq
            {
                TargetUserCode = "admin@htv.vn",
                AllowUncheckAll = true,
                Scoped = true,
                Lst_Map_UserInNotifyType = []
            }));
            Assert.Equal(400, badScopedEmpty.Status);
            Assert.Equal(LoyaltyErrors.Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid, badScopedEmpty.Body.GetProperty("ErrorCode").GetString());

            // Case 3: CreateManageNotify với AutoSeed = false -> KHÔNG auto-seed Map_UserInNotifyType
            var noSeed = ReadResult(await ctrl.CreateManageNotify(new MstManageNotifyCreateReq
            {
                UserCode = "noseed_w9@htv.vn",
                UserName = "No AutoSeed User",
                AutoSeed = false
            }));
            Assert.Equal(200, noSeed.Status);
            Assert.Equal(0, noSeed.Body.GetProperty("CreatedNotifyMaps").GetInt32());
            Assert.False(await db.MapUserInNotifyTypes.AnyAsync(x => x.UserCode == "noseed_w9@htv.vn"));
        }
    }

    [Fact]
    public async Task Wave8AuditFix_InvFTempPrint_MstTempPrintType_7Cols_And_MstAgent_FtColsUpd()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            // Mst_TempPrintType 7 cột với TempPrintName + NetworkID + Remark
            var tpCtrl = new InvFTempPrintController(db);
            var types = ReadResult(await tpCtrl.GetTypes());
            Assert.Equal(200, types.Status);
            var first = types.Body.GetProperty("Lst_Mst_TempPrintType")[0];
            Assert.True(first.TryGetProperty("TempPrintName", out _));
            Assert.True(first.TryGetProperty("NetworkID", out _));
            Assert.True(first.TryGetProperty("Remark", out _));

            // MstAgent Ft_Cols_Upd chỉ sửa AgentName -> giữ ProvinceCode & DistrictCode
            var agCtrl = new MstAgentController(db);
            var upd = ReadResult(await agCtrl.Update(new MstAgentReq
            {
                Ft_Cols_Upd = "Mst_Agent.AgentName",
                Mst_Agent = new MstAgentReq { AgentCode = "AG001", AgentName = "Agent Mới W9", ProvinceCode = "79", DistrictCode = "760" }
            }));
            Assert.Equal(200, upd.Status);
            var ag = await db.MstAgents.AsNoTracking().FirstAsync(x => x.AgentCode == "AG001");
            Assert.Equal("Agent Mới W9", ag.AgentName);
            Assert.Equal("01", ag.ProvinceCode);
            Assert.Equal("009", ag.DistrictCode);
        }
    }
}
