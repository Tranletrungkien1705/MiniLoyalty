using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Controllers;
using MiniLoyalty.Data;
using MiniLoyalty.Models;
using Xunit;

namespace MiniLoyalty.Tests;

public class Wave10PortTests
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

    // 1. MstRankPolicyController
    [Fact]
    public async Task Wave10_MstRankPolicy_Guards_ScopedSave_PartialUpdate_Get()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstRankPolicyController(db);

            // Negative: null table -> Mst_RankPolicy_Save_Input_Mst_RankPolicyTblNotFound
            var badTbl = ReadResult(await ctrl.Save(new MstRankPolicySaveReq { Lst_Mst_RankPolicy = null }));
            Assert.Equal(400, badTbl.Status);
            Assert.Equal(LoyaltyErrors.Mst_RankPolicy_Save_Input_Mst_RankPolicyTblNotFound, badTbl.Body.GetProperty("ErrorCode").GetString());

            // Negative: unknown CardType
            var badCt = ReadResult(await ctrl.Save(new MstRankPolicySaveReq
            {
                Scoped = true,
                Lst_Mst_RankPolicy = [new MstRankPolicyItemReq { CardType = "NO_SUCH", PointUpBegin = 100, PointKeepBegin = 50 }]
            }));
            Assert.Equal(400, badCt.Status);
            Assert.Equal(LoyaltyErrors.Mst_CardType_CheckDB_CardTypeNotFound, badCt.Body.GetProperty("ErrorCode").GetString());

            // Negative: PointUpBegin < PointKeepBegin -> InvalidValue
            var badVal = ReadResult(await ctrl.Save(new MstRankPolicySaveReq
            {
                Scoped = true,
                Lst_Mst_RankPolicy = [new MstRankPolicyItemReq { CardType = "G", PointUpBegin = 100, PointKeepBegin = 200 }]
            }));
            Assert.Equal(400, badVal.Status);
            Assert.Equal(LoyaltyErrors.Mst_RankPolicy_Save_InvalidValue, badVal.Body.GetProperty("ErrorCode").GetString());

            // Scoped Save updates only "G" without wiping "I", "N", "S", "P"
            var beforeCount = await db.MstRankPolicies.CountAsync();
            var save = ReadResult(await ctrl.Save(new MstRankPolicySaveReq
            {
                Scoped = true,
                Lst_Mst_RankPolicy = [new MstRankPolicyItemReq { CardType = "G", PointUpBegin = 5000, PointKeepBegin = 2500, Remark = "UpdatedGold" }]
            }));
            Assert.Equal(200, save.Status);
            Assert.Equal(beforeCount, await db.MstRankPolicies.CountAsync());

            // Partial Update with Ft_Cols_Upd preserves Remark="UpdatedGold"
            var upd = ReadResult(await ctrl.Update(new MstRankPolicyUpdateReq
            {
                Ft_Cols_Upd = "Mst_RankPolicy.QtyMonth",
                Mst_RankPolicy = new MstRankPolicyItemReq { CardType = "G", QtyMonth = 18, Remark = "AttemptWipe" }
            }));
            Assert.Equal(200, upd.Status);
            var gold = await db.MstRankPolicies.AsNoTracking().FirstAsync(x => x.CardType == "G");
            Assert.Equal(18, gold.QtyMonth);
            Assert.Equal("UpdatedGold", gold.Remark);

            // NotFound update
            var nf = ReadResult(await ctrl.Update(new MstRankPolicyUpdateReq { CardType = "ZZ" }));
            Assert.Equal(404, nf.Status);
        }
    }

    // 2. MstPromotionProgramController
    [Fact]
    public async Task Wave10_MstPromotionProgram_Guards_Save_PartialUpdate_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstPromotionProgramController(db);

            // Negative: empty PrProgramName -> InvalidPrProgramName
            var badName = ReadResult(await ctrl.Save(new MstPromotionProgramSaveReq
            {
                Mst_PromotionProgram = new MstPromotionProgramItemReq { PrProgramCode = "PRM-BAD", PrProgramName = "" },
                Lst_Mst_PromotionProgramDtl = [],
                Lst_Mst_PromotionProgramSpec = []
            }));
            Assert.Equal(400, badName.Status);
            Assert.Equal(LoyaltyErrors.Mst_PromotionProgram_SaveX_InvalidPrProgramName, badName.Body.GetProperty("ErrorCode").GetString());

            // Negative: null Dtl -> Input_Mst_PromotionProgramDtlTblNotFound
            var badDtl = ReadResult(await ctrl.Save(new MstPromotionProgramSaveReq
            {
                Mst_PromotionProgram = new MstPromotionProgramItemReq { PrProgramCode = "PRM-BAD", PrProgramName = "Valid" },
                Lst_Mst_PromotionProgramDtl = null,
                Lst_Mst_PromotionProgramSpec = []
            }));
            Assert.Equal(400, badDtl.Status);
            Assert.Equal(LoyaltyErrors.Mst_PromotionProgram_SaveX_Input_Mst_PromotionProgramDtlTblNotFound, badDtl.Body.GetProperty("ErrorCode").GetString());

            // Negative: null Spec -> Input_Mst_PromotionProgramSpecTblNotFound
            var badSpec = ReadResult(await ctrl.Save(new MstPromotionProgramSaveReq
            {
                Mst_PromotionProgram = new MstPromotionProgramItemReq { PrProgramCode = "PRM-BAD", PrProgramName = "Valid" },
                Lst_Mst_PromotionProgramDtl = [],
                Lst_Mst_PromotionProgramSpec = null
            }));
            Assert.Equal(400, badSpec.Status);
            Assert.Equal(LoyaltyErrors.Mst_PromotionProgram_Save_Input_Mst_PromotionProgramSpecTblNotFound, badSpec.Body.GetProperty("ErrorCode").GetString());

            // Positive Save future program (EffDateStart > today)
            var futureStart = DateTime.UtcNow.AddDays(15).ToString("yyyy-MM-dd");
            var saveFuture = ReadResult(await ctrl.Save(new MstPromotionProgramSaveReq
            {
                Mst_PromotionProgram = new MstPromotionProgramItemReq
                {
                    PrProgramCode = "PRM-FUTURE",
                    PrProgramName = "Future Promo",
                    EffDateStart = futureStart,
                    EffDateEnd = "2100-01-01",
                    FlagAllDL = "0",
                    Remark = "KeepRemark"
                },
                Lst_Mst_PromotionProgramDtl = [new MstPromotionProgramDtlReq { CardType = "G", Qty = 3, Unit = "Lần" }],
                Lst_Mst_PromotionProgramSpec = [new MstPromotionProgramSpecReq { DLCode = "DL001" }]
            }));
            Assert.Equal(200, saveFuture.Status);

            // Negative Delete when EffDateStart > today -> InvalidEffDateStart
            var delFuture = ReadResult(await ctrl.Delete(new MstPromotionProgramDeleteReq { PrProgramCode = "PRM-FUTURE" }));
            Assert.Equal(400, delFuture.Status);
            Assert.Equal(LoyaltyErrors.Mst_PromotionProgram_SaveX_InvalidEffDateStart, delFuture.Body.GetProperty("ErrorCode").GetString());

            // Partial Update preserves Remark & Dtl/Spec
            var upd = ReadResult(await ctrl.Update(new MstPromotionProgramSaveReq
            {
                Mst_PromotionProgram = new MstPromotionProgramItemReq
                {
                    PrProgramCode = "PRM-FUTURE",
                    EffDateStart = DateTime.UtcNow.AddDays(-5).ToString("yyyy-MM-dd"),
                    PrProgramName = "Active Promo"
                }
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstPromotionPrograms.AsNoTracking().FirstAsync(x => x.PrProgramCode == "PRM-FUTURE");
            Assert.Equal("KeepRemark", reloaded.Remark);
            Assert.Equal("Active Promo", reloaded.PrProgramName);
            Assert.Single(await db.MstPromotionProgramDtls.Where(d => d.PrProgramCode == "PRM-FUTURE").ToListAsync());

            // Delete now succeeds since EffDateStart <= today
            var delOk = ReadResult(await ctrl.Delete(new MstPromotionProgramDeleteReq { PrProgramCode = "PRM-FUTURE" }));
            Assert.Equal(200, delOk.Status);
            Assert.False(await db.MstPromotionPrograms.AnyAsync(x => x.PrProgramCode == "PRM-FUTURE"));
        }
    }

    // 3. MstParamPromotionController
    [Fact]
    public async Task Wave10_MstParamPromotion_Guards_ScopedSave_PartialUpdate_Get()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstParamPromotionController(db);

            // Negative null list
            var badTbl = ReadResult(await ctrl.Save(new MstParamPromotionSaveReq { Lst_Mst_ParamPromotion = null }));
            Assert.Equal(400, badTbl.Status);
            Assert.Equal(LoyaltyErrors.Mst_ParamPromotion_SaveX_Input_Mst_ParamPromotionTblNotFound, badTbl.Body.GetProperty("ErrorCode").GetString());

            // Negative unknown PrProgramCode
            var badPrg = ReadResult(await ctrl.Save(new MstParamPromotionSaveReq
            {
                Scoped = true,
                Lst_Mst_ParamPromotion = [new MstParamPromotionItemReq { PrProgramCode = "NO_PRM", ParamPrType = "SERVICE" }]
            }));
            Assert.Equal(400, badPrg.Status);
            Assert.Equal(LoyaltyErrors.Mst_PromotionProgram_CheckDB_PrProgramCodeNotFound, badPrg.Body.GetProperty("ErrorCode").GetString());

            // Negative unknown ParamPrType
            var badType = ReadResult(await ctrl.Save(new MstParamPromotionSaveReq
            {
                Scoped = true,
                Lst_Mst_ParamPromotion = [new MstParamPromotionItemReq { PrProgramCode = "PRM-WASH-2026", ParamPrType = "NO_TYPE" }]
            }));
            Assert.Equal(400, badType.Status);
            Assert.Equal(LoyaltyErrors.Mst_ParamPromotionType_CheckDB_ParamPrTypeNotFound, badType.Body.GetProperty("ErrorCode").GetString());

            // Scoped Save preserves existing SERVICE row and adds BIRTHDAY row
            var save = ReadResult(await ctrl.Save(new MstParamPromotionSaveReq
            {
                Scoped = true,
                Lst_Mst_ParamPromotion =
                [
                    new MstParamPromotionItemReq
                    {
                        PrProgramCode = "PRM-WASH-2026",
                        ParamPrType = "BIRTHDAY",
                        QtyDateBefore = 10,
                        QtyDateAfter = 20,
                        Remark = "KeepParamRemark"
                    }
                ]
            }));
            Assert.Equal(200, save.Status);
            Assert.Equal(2, await db.MstParamPromotions.CountAsync(x => x.PrProgramCode == "PRM-WASH-2026"));

            // Partial Update QtyDateAfter keeps Remark
            var upd = ReadResult(await ctrl.Update(new MstParamPromotionUpdateReq
            {
                Ft_Cols_Upd = "Mst_ParamPromotion.QtyDateAfter",
                Mst_ParamPromotion = new MstParamPromotionItemReq
                {
                    PrProgramCode = "PRM-WASH-2026",
                    ParamPrType = "BIRTHDAY",
                    QtyDateAfter = 30,
                    Remark = "AttemptWipe"
                }
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstParamPromotions.AsNoTracking().FirstAsync(x => x.PrProgramCode == "PRM-WASH-2026" && x.ParamPrType == "BIRTHDAY");
            Assert.Equal(30, reloaded.QtyDateAfter);
            Assert.Equal("KeepParamRemark", reloaded.Remark);
        }
    }

    // 4. MstPolicyMoneyToPointServiceController
    [Fact]
    public async Task Wave10_MstPolicyMoneyToPointService_Guards_Save_PartialUpdate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstPolicyMoneyToPointServiceController(db);

            // Negative null Dtl
            var badDtl = ReadResult(await ctrl.Save(new MstPolicyMoneySaveReq
            {
                Mst_PolicyMoneyToPointService = new MstPolicyMoneyHeaderReq { PolicyCode = "PMPS-BAD" },
                Lst_Mst_PolicyMoneyToPointServiceDtl = null
            }));
            Assert.Equal(400, badDtl.Status);
            Assert.Equal(LoyaltyErrors.Mst_PolicyMoneyToPointService_Save_Input_Mst_PolicyMoneyToPointServiceTblNotFound, badDtl.Body.GetProperty("ErrorCode").GetString());

            // Negative DiscountRate > 100
            var badDisc = ReadResult(await ctrl.Save(new MstPolicyMoneySaveReq
            {
                Mst_PolicyMoneyToPointService = new MstPolicyMoneyHeaderReq { PolicyCode = "PMPS-BAD" },
                Lst_Mst_PolicyMoneyToPointServiceDtl = [new MstPolicyMoneyDtlReq { CardType = "G", DiscountRate = 120 }]
            }));
            Assert.Equal(400, badDisc.Status);
            Assert.Equal(LoyaltyErrors.Mst_PolicyMoneyToPointService_Save_InvalidValue, badDisc.Body.GetProperty("ErrorCode").GetString());

            // Positive Save new active policy -> deactivates PMPS-2026
            var save = ReadResult(await ctrl.Save(new MstPolicyMoneySaveReq
            {
                Mst_PolicyMoneyToPointService = new MstPolicyMoneyHeaderReq
                {
                    PolicyCode = "PMPS-2027",
                    EffDateStart = "2027-01-01",
                    Remark = "KeepPolicyRemark",
                    FlagActive = "1"
                },
                Lst_Mst_PolicyMoneyToPointServiceDtl =
                [
                    new MstPolicyMoneyDtlReq { CardType = "G", ConvertValue = 1000, ConvertPoint = 4, ValueRankCardType = 500000, DiscountRate = 10 }
                ]
            }));
            Assert.Equal(200, save.Status);
            var oldPol = await db.MstPolicyMoneyToPointServices.AsNoTracking().FirstAsync(x => x.PolicyCode == "PMPS-2026");
            Assert.Equal("0", oldPol.FlagActive);

            // Partial Update preserves Remark
            var upd = ReadResult(await ctrl.Update(new MstPolicyMoneyUpdateReq
            {
                Ft_Cols_Upd = "Mst_PolicyMoneyToPointService.EffDateEnd",
                Mst_PolicyMoneyToPointService = new MstPolicyMoneyHeaderReq
                {
                    PolicyCode = "PMPS-2027",
                    EffDateEnd = "2028-12-31",
                    Remark = "AttemptWipe"
                }
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstPolicyMoneyToPointServices.AsNoTracking().FirstAsync(x => x.PolicyCode == "PMPS-2027");
            Assert.Equal("2028-12-31", reloaded.EffDateEnd);
            Assert.Equal("KeepPolicyRemark", reloaded.Remark);
        }
    }

    // 5. MstPolicyExpenseTypeController
    [Fact]
    public async Task Wave10_MstPolicyExpenseType_Guards_ScopedSave_PartialUpdate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstPolicyExpenseTypeController(db);

            // Negative unknown ExpenseType
            var badExp = ReadResult(await ctrl.Save(new MstPolicyExpenseTypeSaveReq
            {
                Scoped = true,
                Lst_Mst_PolicyExpenseType = [new MstPolicyExpenseTypeItemReq { PolicyExpenseTypeNo = "PET-2026", ExpenseType = "NO_EXP" }]
            }));
            Assert.Equal(400, badExp.Status);
            Assert.Equal(LoyaltyErrors.Mst_ExpenseType_CheckDB_ExpenseTypeNotFound, badExp.Body.GetProperty("ErrorCode").GetString());

            // Negative FlagDiscount='0' with DiscountRate > 0
            var badCross = ReadResult(await ctrl.Save(new MstPolicyExpenseTypeSaveReq
            {
                Scoped = true,
                Lst_Mst_PolicyExpenseType = [new MstPolicyExpenseTypeItemReq { PolicyExpenseTypeNo = "PET-2026", ExpenseType = "INSURANCE", FlagDiscount = "0", DiscountRate = 15 }]
            }));
            Assert.Equal(400, badCross.Status);
            Assert.Equal(LoyaltyErrors.Mst_PolicyExpenseType_Save_InvalidValue, badCross.Body.GetProperty("ErrorCode").GetString());

            // Scoped Save updates INSURANCE without wiping ROREPAIR/WARRANTY
            var beforeCount = await db.MstPolicyExpenseTypes.CountAsync();
            var save = ReadResult(await ctrl.Save(new MstPolicyExpenseTypeSaveReq
            {
                Scoped = true,
                Lst_Mst_PolicyExpenseType = [new MstPolicyExpenseTypeItemReq { PolicyExpenseTypeNo = "PET-2026", ExpenseType = "INSURANCE", AmountRate = 0.75, FlagDiscount = "0", DiscountRate = 0, Remark = "KeepPetRemark" }]
            }));
            Assert.Equal(200, save.Status);
            Assert.Equal(beforeCount, await db.MstPolicyExpenseTypes.CountAsync());

            // Partial Update preserves Remark
            var upd = ReadResult(await ctrl.Update(new MstPolicyExpenseTypeUpdateReq
            {
                Ft_Cols_Upd = "Mst_PolicyExpenseType.AmountRate",
                Mst_PolicyExpenseType = new MstPolicyExpenseTypeItemReq
                {
                    PolicyExpenseTypeNo = "PET-2026",
                    ExpenseType = "INSURANCE",
                    AmountRate = 0.8,
                    Remark = "AttemptWipe"
                }
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstPolicyExpenseTypes.AsNoTracking().FirstAsync(x => x.PolicyExpenseTypeNo == "PET-2026" && x.ExpenseType == "INSURANCE");
            Assert.Equal(0.8, reloaded.AmountRate);
            Assert.Equal("KeepPetRemark", reloaded.Remark);
        }
    }

    // 6. MstExpenseTypeController
    [Fact]
    public async Task Wave10_MstExpenseType_Crud_DuplicateGuard_PartialUpdate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstExpenseTypeController(db);

            // Negative duplicate ROREPAIR
            var dup = ReadResult(await ctrl.Create(new MstExpenseTypeWriteReq { ExpenseType = "ROREPAIR", ExpenseTypeName = "Dup" }));
            Assert.Equal(400, dup.Status);
            Assert.Equal(LoyaltyErrors.Mst_ExpenseType_CheckDB_ExpenseTypeExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Create
            var create = ReadResult(await ctrl.Create(new MstExpenseTypeWriteReq { ExpenseType = "ACCESSORY", ExpenseTypeName = "Phụ kiện chính hãng", Remark = "KeepEtRemark" }));
            Assert.Equal(200, create.Status);

            // Partial Update preserves Remark
            var upd = ReadResult(await ctrl.Update(new MstExpenseTypeWriteReq
            {
                Ft_Cols_Upd = "Mst_ExpenseType.ExpenseTypeName",
                Mst_ExpenseType = new MstExpenseTypeItemReq { ExpenseType = "ACCESSORY", ExpenseTypeName = "Phụ kiện & Đồ chơi", Remark = "AttemptWipe" }
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstExpenseTypes.AsNoTracking().FirstAsync(x => x.ExpenseType == "ACCESSORY");
            Assert.Equal("Phụ kiện & Đồ chơi", reloaded.ExpenseTypeName);
            Assert.Equal("KeepEtRemark", reloaded.Remark);

            // Delete
            var del = ReadResult(await ctrl.Delete(new MstExpenseTypeWriteReq { ExpenseType = "ACCESSORY" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MstExpenseTypes.AnyAsync(x => x.ExpenseType == "ACCESSORY"));
        }
    }

    // 7. MstParamSysController
    [Fact]
    public async Task Wave10_MstParamSys_Get_Save_PartialUpdate()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstParamSysController(db);

            // Negative NotFound update
            var nf = ReadResult(await ctrl.Update(new MstParamSysWriteReq { ParamCode = "NO_SUCH_PARAM", ParamValue = "1" }));
            Assert.Equal(404, nf.Status);
            Assert.Equal(LoyaltyErrors.Mst_ParamSys_Get, nf.Body.GetProperty("ErrorCode").GetString());

            // Save new param
            var save = ReadResult(await ctrl.Save(new MstParamSysWriteReq { ParamCode = "MAX_EXPIRE_MONTHS", ParamValue = "12", FlagActive = "1" }));
            Assert.Equal(200, save.Status);

            // Partial Update ParamValue keeps FlagActive="1"
            var upd = ReadResult(await ctrl.Update(new MstParamSysWriteReq
            {
                Ft_Cols_Upd = "Mst_ParamSys.ParamValue",
                Mst_ParamSys = new MstParamSysItemReq { ParamCode = "MAX_EXPIRE_MONTHS", ParamValue = "24", FlagActive = "0" }
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstParamSyss.AsNoTracking().FirstAsync(x => x.ParamCode == "MAX_EXPIRE_MONTHS");
            Assert.Equal("24", reloaded.ParamValue);
            Assert.Equal("1", reloaded.FlagActive);
        }
    }

    // 8. MstProvinceController
    [Fact]
    public async Task Wave10_MstProvince_Guards_Create_PartialUpdate_Delete()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var ctrl = new MstProvinceController(db);

            // Negative empty ProvinceCode
            var badCode = ReadResult(await ctrl.Create(new MstProvinceWriteReq { ProvinceCode = "", ProvinceName = "X" }));
            Assert.Equal(400, badCode.Status);
            Assert.Equal(LoyaltyErrors.Mst_Province_Create_InvalidProvinceCode, badCode.Body.GetProperty("ErrorCode").GetString());

            // Negative duplicate "01" -> 409 Conflict
            var dup = ReadResult(await ctrl.Create(new MstProvinceWriteReq { ProvinceCode = "01", ProvinceName = "Dup" }));
            Assert.Equal(409, dup.Status);
            Assert.Equal(LoyaltyErrors.Mst_Province_CheckDB_ProvinceExist, dup.Body.GetProperty("ErrorCode").GetString());

            // Create
            var create = ReadResult(await ctrl.Create(new MstProvinceWriteReq { ProvinceCode = "31", ProvinceName = "Thành phố Hải Phòng" }));
            Assert.Equal(200, create.Status);

            // Negative update empty ProvinceName
            var badUpd = ReadResult(await ctrl.Update(new MstProvinceWriteReq { Ft_Cols_Upd = "Mst_Province.ProvinceName", ProvinceCode = "31", ProvinceName = "" }));
            Assert.Equal(400, badUpd.Status);
            Assert.Equal(LoyaltyErrors.Mst_Province_Update_InvalidProvinceName, badUpd.Body.GetProperty("ErrorCode").GetString());

            // Partial Update FlagActive="0" keeps ProvinceName
            var upd = ReadResult(await ctrl.Update(new MstProvinceWriteReq
            {
                Ft_Cols_Upd = "Mst_Province.FlagActive",
                Mst_Province = new MstProvinceItemReq { ProvinceCode = "31", ProvinceName = "AttemptWipe", FlagActive = "0" }
            }));
            Assert.Equal(200, upd.Status);
            var reloaded = await db.MstProvinces.AsNoTracking().FirstAsync(x => x.ProvinceCode == "31");
            Assert.Equal("Thành phố Hải Phòng", reloaded.ProvinceName);
            Assert.Equal("0", reloaded.FlagActive);

            // Delete
            var del = ReadResult(await ctrl.Delete(new MstProvinceWriteReq { ProvinceCode = "31" }));
            Assert.Equal(200, del.Status);
            Assert.False(await db.MstProvinces.AnyAsync(x => x.ProvinceCode == "31"));
        }
    }

    // 9. Wave 9 Audit Fix Queue Regression Tests (AUDIT_FIX_QUEUE_MiniLoyalty_W9.md)
    [Fact]
    public async Task Wave9_AuditFixQueue_NetworkId_And_ColumnConfig_AntiWipe()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            // MstCarBrand: Update without NetworkID in Ft_Cols_Upd must preserve existing NetworkID
            var cbCtrl = new MstCarBrandController(db);
            var cbBefore = (await db.MstCarBrands.AsNoTracking().FirstAsync(x => x.BrandCode == "VINACORE")).NetworkID;
            var cbUpd = ReadResult(await cbCtrl.Update(new MstCarBrandWriteReq
            {
                Ft_Cols_Upd = "Mst_CarBrand.Remark",
                Mst_CarBrand = new MstCarBrandItemReq { BrandCode = "VINACORE", NetworkID = "HIJACK", Remark = "W10 Check" }
            }));
            Assert.Equal(200, cbUpd.Status);
            Assert.Equal(cbBefore, (await db.MstCarBrands.AsNoTracking().FirstAsync(x => x.BrandCode == "VINACORE")).NetworkID);

            // MstCarModel: Update without NetworkID in Ft_Cols_Upd must preserve existing NetworkID
            var cmCtrl = new MstCarModelController(db);
            var cmBefore = (await db.MstCarModels.AsNoTracking().FirstAsync(x => x.ModelCode == "ACCENT")).NetworkID;
            var cmUpd = ReadResult(await cmCtrl.Update(new MstCarModelWriteReq
            {
                Ft_Cols_Upd = "Mst_CarModel.Remark",
                Mst_CarModel = new MstCarModelItemReq { ModelCode = "ACCENT", NetworkID = "HIJACK", Remark = "W10 Check" }
            }));
            Assert.Equal(200, cmUpd.Status);
            Assert.Equal(cmBefore, (await db.MstCarModels.AsNoTracking().FirstAsync(x => x.ModelCode == "ACCENT")).NetworkID);

            // MstCountry: Update without NetworkID in Ft_Cols_Upd must preserve existing NetworkID
            var ctCtrl = new MstCountryController(db);
            var ctBefore = (await db.MstCountries.AsNoTracking().FirstAsync(x => x.CountryCode == "VN")).NetworkID;
            var ctUpd = ReadResult(await ctCtrl.Update(new MstCountryWriteReq
            {
                Ft_Cols_Upd = "Mst_Country.FlagActive",
                Mst_Country = new MstCountryItemReq { CountryCode = "VN", NetworkID = "HIJACK", FlagActive = "1" }
            }));
            Assert.Equal(200, ctUpd.Status);
            Assert.Equal(ctBefore, (await db.MstCountries.AsNoTracking().FirstAsync(x => x.CountryCode == "VN")).NetworkID);

            // MstColumnConfig: Update without ColumnConfigGrpCode/NetworkID in Ft_Cols_Upd preserves both, and NotFound returns Mst_ColumnConfig_CheckDB_ColumnConfigNotFound
            var ccCtrl = new MstColumnConfigController(db);
            var ccBefore = await db.MstColumnConfigs.AsNoTracking().FirstAsync(x => x.OrgID == "3253935000" && x.TableName == "Crd_Member" && x.ColumnName == "MemberName");
            var ccUpd = ReadResult(await ccCtrl.Update(new MstColumnConfigUpdateReq
            {
                OrgID = "3253935000",
                Ft_Cols_Upd = "Mst_ColumnConfig.ColumnFormat",
                Mst_ColumnConfig = new MstColumnConfigItemReq
                {
                    OrgID = "3253935000",
                    TableName = "Crd_Member",
                    ColumnName = "MemberName",
                    ColumnFormat = "LOWER",
                    ColumnConfigGrpCode = "HIJACK_GRP",
                    NetworkID = "HIJACK_NET"
                }
            }));
            Assert.Equal(200, ccUpd.Status);
            var ccAfter = await db.MstColumnConfigs.AsNoTracking().FirstAsync(x => x.OrgID == "3253935000" && x.TableName == "Crd_Member" && x.ColumnName == "MemberName");
            Assert.Equal(ccBefore.ColumnConfigGrpCode, ccAfter.ColumnConfigGrpCode);
            Assert.Equal(ccBefore.NetworkID, ccAfter.NetworkID);

            var ccNf = ReadResult(await ccCtrl.Update(new MstColumnConfigUpdateReq
            {
                OrgID = "3253935000",
                TableName = "NoTbl",
                ColumnName = "NoCol"
            }));
            Assert.Equal(400, ccNf.Status);
            Assert.Equal(LoyaltyErrors.Mst_ColumnConfig_CheckDB_ColumnConfigNotFound, ccNf.Body.GetProperty("ErrorCode").GetString());
        }
    }
}
