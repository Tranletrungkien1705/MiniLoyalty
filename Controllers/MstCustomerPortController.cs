using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 MstCustomerController.cs — Mst_Customer (WA_Mst_Customer_Get, WA_Mst_Customer_GetForOrder,
/// WA_Mst_Customer_Save gồm Upsert partial-update + Delete cascade sang UserOwner_Customer,
/// Mst_CustomerInCustomerGroup, Mst_CustomerInArea, Customer_InCustomer).
/// </summary>
[Authorize]
public class MstCustomerController(AppDbContext db) : ControllerBase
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
    private string Actor(string? user) // người thao tác lấy từ phiên, không tin tên gửi lên
    {
        var v = User?.FindFirst("email")?.Value ?? User?.FindFirst("sub")?.Value ?? User?.Identity?.Name;
        return !string.IsNullOrWhiteSpace(v) ? v.Trim() : string.IsNullOrWhiteSpace(user) ? "admin@htv.vn" : user.Trim();
    }
    private static string Csv(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";

    private static object ProjectCustomer(
        MstCustomerEntity x,
        Dictionary<string, string>? orgNames = null,
        Dictionary<string, string>? grpNames = null) => new
    {
        // Đủ 100% 60 cột DB của Mst_Customer + các cột join chuẩn Master.1.cs:8450-8485
        x.OrgID, x.CustomerCodeSys, x.NetworkID, x.CustomerCode,
        x.CustomerType, x.CustomerGrpCode, x.CustomerSourceCode,
        x.CustomerName, x.CustomerNameEN, x.CustomerGender,
        x.CustomerPhoneNo, x.CustomerMobilePhone,
        x.ProvinceCode, x.DistrictCode, x.WardCode, x.AreaCode,
        x.CustomerAvatarName, x.CustomerAvatarSpec, x.FlagCustomerAvatarPath, x.CustomerAvatarPath,
        x.CustomerAddress, x.CustomerEmail, x.CustomerDateOfBirth,
        x.GovIDType, x.GovIDCardNo, x.GovIDCardDate, x.GovIDCardPlace,
        x.TaxCode, x.BankCode, x.BankName, x.BankAccountNo,
        x.RepresentName, x.RepresentPosition, x.UserCodeOwner,
        x.ContactName, x.ContactPhone, x.ContactEmail, x.Fax, x.Facebook,
        x.InvoiceCustomerName, x.InvoiceCustomerAddress, x.InvoiceOrgName, x.InvoiceEmailSend,
        x.MST, x.ListOfCustDynamicFieldValue,
        x.FlagDealer, x.FlagSupplier, x.FlagEndUser, x.FlagShipper, x.FlagBank, x.FlagInsurrance,
        x.CreateDTimeUTC, x.CreateBy, x.LUDTimeUTC, x.LUBy,
        x.FlagActive, x.Remark, x.Coordinates,
        x.LogLUDTimeUTC, x.LogLUBy,
        Org_NNTFullName = orgNames != null && orgNames.TryGetValue(x.OrgID, out var on) ? on : null,
        Network_NNTFullName = orgNames != null && orgNames.TryGetValue(x.NetworkID, out var nn) ? nn : null,
        mcg_CustomerGrpName = grpNames != null && grpNames.TryGetValue($"{x.OrgID}|{x.CustomerCodeSys}", out var gn)
            ? gn
            : (!string.IsNullOrWhiteSpace(x.CustomerGrpCode) ? x.CustomerGrpCode : null)
    };

    private async Task<IQueryable<MstCustomerEntity>> ApplyCustomerFilterAsync(MstCustomerSearchReq req, bool activeOnly = false)
    {
        var q = db.MstCustomers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.OrgID))
        {
            var oid = req.OrgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerCodeSys))
        {
            var ccs = req.CustomerCodeSys.Trim();
            q = q.Where(x => x.CustomerCodeSys == ccs);
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerCode))
        {
            var cc = req.CustomerCode.Trim();
            q = q.Where(x => x.CustomerCode == cc);
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerType))
        {
            var ct = req.CustomerType.Trim();
            q = q.Where(x => x.CustomerType == ct);
        }
        if (!string.IsNullOrWhiteSpace(req.ProvinceCode))
        {
            var pc = req.ProvinceCode.Trim();
            q = q.Where(x => x.ProvinceCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(req.AreaCode))
        {
            var ac = req.AreaCode.Trim();
            q = q.Where(x => x.AreaCode == ac);
        }
        if (!string.IsNullOrWhiteSpace(req.CustomerGrpCode))
        {
            var gc = req.CustomerGrpCode.Trim();
            var sysInGrp = await db.MstCustomerInCustomerGroups.AsNoTracking()
                .Where(g => g.CustomerGrpCode == gc)
                .Select(g => g.CustomerCodeSys)
                .ToListAsync();
            q = q.Where(x => x.CustomerGrpCode == gc || sysInGrp.Contains(x.CustomerCodeSys));
        }

        if (activeOnly)
        {
            q = q.Where(x => x.FlagActive == "1");
        }
        else if (!string.IsNullOrWhiteSpace(req.FlagActive))
        {
            var flags = req.FlagActive.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (flags.Count > 0)
                q = q.Where(x => flags.Contains(x.FlagActive));
        }

        var kw = !string.IsNullOrWhiteSpace(req.KeyWord) ? req.KeyWord : req.CustomerName;
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var pat = LikePat(kw);
            var patRaw = $"%{kw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            q = q.Where(x =>
                EF.Functions.Like(x.CustomerName.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CustomerName, patRaw, "\\") ||
                EF.Functions.Like(x.CustomerCode.ToLower(), pat, "\\") ||
                EF.Functions.Like(x.CustomerCodeSys.ToLower(), pat, "\\") ||
                (x.CustomerPhoneNo != null && EF.Functions.Like(x.CustomerPhoneNo, patRaw, "\\")) ||
                (x.CustomerMobilePhone != null && EF.Functions.Like(x.CustomerMobilePhone, patRaw, "\\")) ||
                (x.CustomerEmail != null && EF.Functions.Like(x.CustomerEmail.ToLower(), pat, "\\")) ||
                (x.TaxCode != null && EF.Functions.Like(x.TaxCode, patRaw, "\\")));
        }

        if (!string.IsNullOrWhiteSpace(req.CustomerPhone))
        {
            var patPhone = LikePat(req.CustomerPhone);
            q = q.Where(x =>
                (x.CustomerPhoneNo != null && EF.Functions.Like(x.CustomerPhoneNo.ToLower(), patPhone, "\\")) ||
                (x.CustomerMobilePhone != null && EF.Functions.Like(x.CustomerMobilePhone.ToLower(), patPhone, "\\")));
        }

        return q;
    }

    private async Task<(Dictionary<string, string> OrgNames, Dictionary<string, string> GrpNames)> LoadJoinLookupsAsync(List<MstCustomerEntity> rows)
    {
        var orgNames = await db.MstNnts.AsNoTracking()
            .Where(n => n.OrgID != null && n.OrgID != "")
            .GroupBy(n => n.OrgID)
            .Select(g => new { OrgID = g.Key, Name = g.First().NNTFullName })
            .ToDictionaryAsync(x => x.OrgID, x => x.Name);

        var sysCodes = rows.Select(r => r.CustomerCodeSys).Distinct().ToList();
        var grpLinks = await db.MstCustomerInCustomerGroups.AsNoTracking()
            .Where(l => sysCodes.Contains(l.CustomerCodeSys))
            .ToListAsync();
        var allGroups = await db.MstCustomerGroups.AsNoTracking()
            .ToDictionaryAsync(g => $"{g.OrgID}|{g.CustomerGrpCode}", g => g.CustomerGrpName);

        var grpNames = new Dictionary<string, string>();
        foreach (var g in grpLinks.GroupBy(l => $"{l.OrgID}|{l.CustomerCodeSys}"))
        {
            var names = g.Select(l => allGroups.TryGetValue($"{l.OrgID}|{l.CustomerGrpCode}", out var n) ? n : l.CustomerGrpCode)
                .Distinct();
            grpNames[g.Key] = string.Join(",", names);
        }
        return (orgNames, grpNames);
    }

    // =========================================================================
    // 1. WA_Mst_Customer_Get (MstCustomerController.cs:92 → Master.1.cs:8723)
    // =========================================================================
    [HttpPost("/api/mst-customer/get"), HttpGet("/api/mst-customer/get"),
     HttpPost("/MstCustomer/WA_Mst_Customer_Get"),
     HttpGet("/Mst_Customer/Search"), HttpPost("/Mst_Customer/Search")]
    public async Task<IActionResult> Get([FromBody] MstCustomerSearchReq? body = null, [FromQuery] MstCustomerSearchReq? query = null)
    {
        var req = body ?? query ?? new MstCustomerSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = await ApplyCustomerFilterAsync(req, activeOnly: false);
        var myCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.OrgID).ThenBy(x => x.CustomerCodeSys)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var pageCount = myCount == 0 ? 0 : (int)Math.Ceiling((double)myCount / pageSize);

        var (orgNames, grpNames) = await LoadJoinLookupsAsync(rows);
        var sysCodes = rows.Select(r => r.CustomerCodeSys).ToList();

        var owners = await db.UserOwnerCustomers.AsNoTracking().Where(x => sysCodes.Contains(x.CustomerCodeSys)).ToListAsync();
        var custGroups = await db.MstCustomerInCustomerGroups.AsNoTracking().Where(x => sysCodes.Contains(x.CustomerCodeSys)).ToListAsync();
        var custAreas = await db.MstCustomerInAreas.AsNoTracking().Where(x => sysCodes.Contains(x.CustomerCodeSys)).ToListAsync();
        var custLinks = await db.CustomerInCustomers.AsNoTracking().Where(x => sysCodes.Contains(x.CustomerCodeSysPerson)).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCustomerController.cs::WA_Mst_Customer_Get — Mst_Customer",
            MySummaryTable = new { MyCount = myCount },
            PageIndex = pageIndex,
            PageSize = pageSize,
            ItemCount = myCount,
            PageCount = pageCount,
            Lst_Mst_Customer = rows.Select(r => ProjectCustomer(r, orgNames, grpNames)).ToList(),
            Lst_UserOwner_Customer = owners,
            Lst_Mst_CustomerInCustomerGroup = custGroups,
            Lst_Mst_CustomerInArea = custAreas,
            Lst_Customer_InCustomer = custLinks
        });
    }

    // =========================================================================
    // 2. WA_Mst_Customer_GetForOrder (MstCustomerController.cs:164 → Master.1.cs:9282)
    // =========================================================================
    [HttpPost("/api/mst-customer/get-for-order"), HttpGet("/api/mst-customer/get-for-order"),
     HttpPost("/MstCustomer/WA_Mst_Customer_GetForOrder")]
    public async Task<IActionResult> GetForOrder([FromBody] MstCustomerSearchReq? body = null, [FromQuery] MstCustomerSearchReq? query = null)
    {
        var req = body ?? query ?? new MstCustomerSearchReq();
        var pageIndex = Math.Max(0, req.Ft_PageIndex);
        var pageSize = req.Ft_PageSize <= 0 ? 20 : Math.Min(req.Ft_PageSize, 200);

        var q = await ApplyCustomerFilterAsync(req, activeOnly: true);
        var myCount = await q.CountAsync();
        var rows = await q.OrderBy(x => x.OrgID).ThenBy(x => x.CustomerCodeSys)
            .Skip(pageIndex * pageSize).Take(pageSize).AsNoTracking().ToListAsync();

        var (orgNames, grpNames) = await LoadJoinLookupsAsync(rows);
        var sysCodes = rows.Select(r => r.CustomerCodeSys).ToList();
        var owners = await db.UserOwnerCustomers.AsNoTracking().Where(x => sysCodes.Contains(x.CustomerCodeSys)).ToListAsync();
        var custGroups = await db.MstCustomerInCustomerGroups.AsNoTracking().Where(x => sysCodes.Contains(x.CustomerCodeSys)).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCustomerController.cs::WA_Mst_Customer_GetForOrder — Mst_Customer",
            MySummaryTable = new { MyCount = myCount },
            Lst_Mst_Customer = rows.Select(r => ProjectCustomer(r, orgNames, grpNames)).ToList(),
            Lst_UserOwner_Customer = owners,
            Lst_Mst_CustomerInCustomerGroup = custGroups
        });
    }

    [HttpGet("/api/mst-customer/by-code"), HttpGet("/api/mst-customer/{customerCodeSys}")]
    public async Task<IActionResult> GetByCode([FromQuery] string? customerCodeSys = null, [FromRoute(Name = "customerCodeSys")] string? routeCode = null, [FromQuery] string? orgID = null)
    {
        var code = (routeCode ?? customerCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Customer_Create_InvalidCtmCode, Message = "Thiếu CustomerCodeSys." });

        var q = db.MstCustomers.AsNoTracking().Where(x => x.CustomerCodeSys == code);
        if (!string.IsNullOrWhiteSpace(orgID))
        {
            var oid = orgID.Trim();
            q = q.Where(x => x.OrgID == oid);
        }
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Customer_CheckDB_CustomerNotFound, Message = $"Không tìm thấy khách hàng: {code}" });

        var (orgNames, grpNames) = await LoadJoinLookupsAsync([entity]);
        var groups = await db.MstCustomerInCustomerGroups.AsNoTracking().Where(x => x.OrgID == entity.OrgID && x.CustomerCodeSys == entity.CustomerCodeSys).ToListAsync();
        var owners = await db.UserOwnerCustomers.AsNoTracking().Where(x => x.OrgID == entity.OrgID && x.CustomerCodeSys == entity.CustomerCodeSys).ToListAsync();

        return Ok(new
        {
            Success = true,
            Data = ProjectCustomer(entity, orgNames, grpNames),
            Lst_Mst_CustomerInCustomerGroup = groups,
            Lst_UserOwner_Customer = owners
        });
    }

    // =========================================================================
    // 3. WA_Mst_Customer_Save (MstCustomerController.cs:19 → Master.1.cs:10265)
    //    Hỗ trợ cả Upsert (partial update chống wipe cột) và FlagIsDelete = "1"
    // =========================================================================
    [HttpPost("/api/mst-customer/save"), HttpPost("/MstCustomer/WA_Mst_Customer_Save")]
    public async Task<IActionResult> Save([FromBody] MstCustomerSaveReq? req)
    {
        if (req == null)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Customer_Save_Input_Mst_CustomerTblNotFound, Message = "Thiếu payload Mst_Customer." });

        var items = req.Lst_Mst_Customer != null && req.Lst_Mst_Customer.Count > 0
            ? req.Lst_Mst_Customer
            : (req.Mst_Customer != null ? [req.Mst_Customer] : [req.ToItem()]);

        var isDelete = string.Equals(req.FlagIsDelete?.Trim(), "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "Y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(req.FlagIsDelete?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

        var actor = Actor(req.WAUserCode ?? req.Actor);
        var now = NowUtc();
        var saved = new List<MstCustomerEntity>();
        var deleted = new List<string>();

        foreach (var item in items)
        {
            var orgId = string.IsNullOrWhiteSpace(item.OrgID) ? "3253935001" : item.OrgID.Trim();
            var sysCode = (item.CustomerCodeSys ?? "").Trim();
            var custCode = (item.CustomerCode ?? "").Trim();

            if (string.IsNullOrWhiteSpace(sysCode) && string.IsNullOrWhiteSpace(custCode))
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Customer_Create_InvalidCtmCode, Message = "Mã khách hàng (CustomerCodeSys / CustomerCode) không được trống." });

            if (string.IsNullOrWhiteSpace(sysCode)) sysCode = custCode;
            if (string.IsNullOrWhiteSpace(custCode)) custCode = sysCode;

            var existing = await db.MstCustomers.FirstOrDefaultAsync(x => x.OrgID == orgId && x.CustomerCodeSys == sysCode);

            if (isDelete)
            {
                if (existing == null)
                    return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Customer_CheckDB_CustomerNotFound, Message = $"Không tìm thấy khách hàng: {sysCode}" });

                await CascadeDeleteCustomerChildrenAsync(orgId, sysCode);
                db.MstCustomers.Remove(existing);
                deleted.Add(sysCode);
                continue;
            }

            if (existing == null)
            {
                if (string.IsNullOrWhiteSpace(item.CustomerName))
                    return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Customer_Create_InvalidCtmName, Message = "Tên khách hàng (CustomerName) không được trống." });

                existing = new MstCustomerEntity
                {
                    OrgID = orgId,
                    CustomerCodeSys = sysCode,
                    NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? "3253935000" : item.NetworkID.Trim(),
                    CustomerCode = custCode,
                    CustomerType = item.CustomerType?.Trim() ?? "CANHAN",
                    CustomerGrpCode = item.CustomerGrpCode?.Trim(),
                    CustomerSourceCode = item.CustomerSourceCode?.Trim(),
                    CustomerName = item.CustomerName.Trim(),
                    CustomerNameEN = item.CustomerNameEN?.Trim(),
                    CustomerGender = item.CustomerGender?.Trim(),
                    CustomerPhoneNo = item.CustomerPhoneNo?.Trim(),
                    CustomerMobilePhone = item.CustomerMobilePhone?.Trim(),
                    ProvinceCode = item.ProvinceCode?.Trim(),
                    DistrictCode = item.DistrictCode?.Trim(),
                    WardCode = item.WardCode?.Trim(),
                    AreaCode = item.AreaCode?.Trim(),
                    CustomerAvatarName = item.CustomerAvatarName?.Trim(),
                    CustomerAvatarSpec = item.CustomerAvatarSpec?.Trim(),
                    FlagCustomerAvatarPath = item.FlagCustomerAvatarPath?.Trim(),
                    CustomerAvatarPath = item.CustomerAvatarPath?.Trim(),
                    CustomerAddress = item.CustomerAddress?.Trim(),
                    CustomerEmail = item.CustomerEmail?.Trim(),
                    CustomerDateOfBirth = item.CustomerDateOfBirth?.Trim(),
                    GovIDType = item.GovIDType?.Trim(),
                    GovIDCardNo = item.GovIDCardNo?.Trim(),
                    GovIDCardDate = item.GovIDCardDate?.Trim(),
                    GovIDCardPlace = item.GovIDCardPlace?.Trim(),
                    TaxCode = item.TaxCode?.Trim(),
                    BankCode = item.BankCode?.Trim(),
                    BankName = item.BankName?.Trim(),
                    BankAccountNo = item.BankAccountNo?.Trim(),
                    RepresentName = item.RepresentName?.Trim(),
                    RepresentPosition = item.RepresentPosition?.Trim(),
                    UserCodeOwner = item.UserCodeOwner?.Trim(),
                    ContactName = item.ContactName?.Trim(),
                    ContactPhone = item.ContactPhone?.Trim(),
                    ContactEmail = item.ContactEmail?.Trim(),
                    Fax = item.Fax?.Trim(),
                    Facebook = item.Facebook?.Trim(),
                    InvoiceCustomerName = item.InvoiceCustomerName?.Trim(),
                    InvoiceCustomerAddress = item.InvoiceCustomerAddress?.Trim(),
                    InvoiceOrgName = item.InvoiceOrgName?.Trim(),
                    InvoiceEmailSend = item.InvoiceEmailSend?.Trim(),
                    MST = item.MST?.Trim(),
                    ListOfCustDynamicFieldValue = item.ListOfCustDynamicFieldValue,
                    FlagDealer = NormFlag(item.FlagDealer, "0"),
                    FlagSupplier = NormFlag(item.FlagSupplier, "0"),
                    FlagEndUser = NormFlag(item.FlagEndUser, "1"),
                    FlagShipper = NormFlag(item.FlagShipper, "0"),
                    FlagBank = NormFlag(item.FlagBank, "0"),
                    FlagInsurrance = NormFlag(item.FlagInsurrance, "0"),
                    CreateDTimeUTC = now,
                    CreateBy = actor,
                    LUDTimeUTC = now,
                    LUBy = actor,
                    FlagActive = NormFlag(item.FlagActive, "1"),
                    Remark = item.Remark?.Trim(),
                    Coordinates = item.Coordinates?.Trim(),
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.MstCustomers.Add(existing);
            }
            else
            {
                // Partial Update chống wipe cột: chỉ cập nhật các trường khác null
                if (item.NetworkID != null) existing.NetworkID = item.NetworkID.Trim();
                if (item.CustomerCode != null) existing.CustomerCode = item.CustomerCode.Trim();
                if (item.CustomerType != null) existing.CustomerType = item.CustomerType.Trim();
                if (item.CustomerGrpCode != null) existing.CustomerGrpCode = item.CustomerGrpCode.Trim();
                if (item.CustomerSourceCode != null) existing.CustomerSourceCode = item.CustomerSourceCode.Trim();
                if (item.CustomerName != null)
                {
                    if (string.IsNullOrWhiteSpace(item.CustomerName))
                        return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Customer_Create_InvalidCtmName, Message = "Tên khách hàng (CustomerName) không được trống." });
                    existing.CustomerName = item.CustomerName.Trim();
                }
                if (item.CustomerNameEN != null) existing.CustomerNameEN = item.CustomerNameEN.Trim();
                if (item.CustomerGender != null) existing.CustomerGender = item.CustomerGender.Trim();
                if (item.CustomerPhoneNo != null) existing.CustomerPhoneNo = item.CustomerPhoneNo.Trim();
                if (item.CustomerMobilePhone != null) existing.CustomerMobilePhone = item.CustomerMobilePhone.Trim();
                if (item.ProvinceCode != null) existing.ProvinceCode = item.ProvinceCode.Trim();
                if (item.DistrictCode != null) existing.DistrictCode = item.DistrictCode.Trim();
                if (item.WardCode != null) existing.WardCode = item.WardCode.Trim();
                if (item.AreaCode != null) existing.AreaCode = item.AreaCode.Trim();
                if (item.CustomerAvatarName != null) existing.CustomerAvatarName = item.CustomerAvatarName.Trim();
                if (item.CustomerAvatarSpec != null) existing.CustomerAvatarSpec = item.CustomerAvatarSpec.Trim();
                if (item.FlagCustomerAvatarPath != null) existing.FlagCustomerAvatarPath = item.FlagCustomerAvatarPath.Trim();
                if (item.CustomerAvatarPath != null) existing.CustomerAvatarPath = item.CustomerAvatarPath.Trim();
                if (item.CustomerAddress != null) existing.CustomerAddress = item.CustomerAddress.Trim();
                if (item.CustomerEmail != null) existing.CustomerEmail = item.CustomerEmail.Trim();
                if (item.CustomerDateOfBirth != null) existing.CustomerDateOfBirth = item.CustomerDateOfBirth.Trim();
                if (item.GovIDType != null) existing.GovIDType = item.GovIDType.Trim();
                if (item.GovIDCardNo != null) existing.GovIDCardNo = item.GovIDCardNo.Trim();
                if (item.GovIDCardDate != null) existing.GovIDCardDate = item.GovIDCardDate.Trim();
                if (item.GovIDCardPlace != null) existing.GovIDCardPlace = item.GovIDCardPlace.Trim();
                if (item.TaxCode != null) existing.TaxCode = item.TaxCode.Trim();
                if (item.BankCode != null) existing.BankCode = item.BankCode.Trim();
                if (item.BankName != null) existing.BankName = item.BankName.Trim();
                if (item.BankAccountNo != null) existing.BankAccountNo = item.BankAccountNo.Trim();
                if (item.RepresentName != null) existing.RepresentName = item.RepresentName.Trim();
                if (item.RepresentPosition != null) existing.RepresentPosition = item.RepresentPosition.Trim();
                if (item.UserCodeOwner != null) existing.UserCodeOwner = item.UserCodeOwner.Trim();
                if (item.ContactName != null) existing.ContactName = item.ContactName.Trim();
                if (item.ContactPhone != null) existing.ContactPhone = item.ContactPhone.Trim();
                if (item.ContactEmail != null) existing.ContactEmail = item.ContactEmail.Trim();
                if (item.Fax != null) existing.Fax = item.Fax.Trim();
                if (item.Facebook != null) existing.Facebook = item.Facebook.Trim();
                if (item.InvoiceCustomerName != null) existing.InvoiceCustomerName = item.InvoiceCustomerName.Trim();
                if (item.InvoiceCustomerAddress != null) existing.InvoiceCustomerAddress = item.InvoiceCustomerAddress.Trim();
                if (item.InvoiceOrgName != null) existing.InvoiceOrgName = item.InvoiceOrgName.Trim();
                if (item.InvoiceEmailSend != null) existing.InvoiceEmailSend = item.InvoiceEmailSend.Trim();
                if (item.MST != null) existing.MST = item.MST.Trim();
                if (item.ListOfCustDynamicFieldValue != null) existing.ListOfCustDynamicFieldValue = item.ListOfCustDynamicFieldValue;
                if (item.FlagDealer != null) existing.FlagDealer = NormFlag(item.FlagDealer, existing.FlagDealer);
                if (item.FlagSupplier != null) existing.FlagSupplier = NormFlag(item.FlagSupplier, existing.FlagSupplier);
                if (item.FlagEndUser != null) existing.FlagEndUser = NormFlag(item.FlagEndUser, existing.FlagEndUser);
                if (item.FlagShipper != null) existing.FlagShipper = NormFlag(item.FlagShipper, existing.FlagShipper);
                if (item.FlagBank != null) existing.FlagBank = NormFlag(item.FlagBank, existing.FlagBank);
                if (item.FlagInsurrance != null) existing.FlagInsurrance = NormFlag(item.FlagInsurrance, existing.FlagInsurrance);
                if (item.FlagActive != null) existing.FlagActive = NormFlag(item.FlagActive, existing.FlagActive);
                if (item.Remark != null) existing.Remark = item.Remark.Trim();
                if (item.Coordinates != null) existing.Coordinates = item.Coordinates.Trim();

                existing.LUDTimeUTC = now;
                existing.LUBy = actor;
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
            }

            // Đồng bộ bảng con nếu có truyền danh sách
            if (req.Lst_Mst_CustomerInCustomerGroup != null)
            {
                var oldGrps = await db.MstCustomerInCustomerGroups.Where(x => x.OrgID == orgId && x.CustomerCodeSys == sysCode).ToListAsync();
                db.MstCustomerInCustomerGroups.RemoveRange(oldGrps);
                foreach (var g in req.Lst_Mst_CustomerInCustomerGroup.Where(g => !string.IsNullOrWhiteSpace(g.CustomerGrpCode)))
                {
                    db.MstCustomerInCustomerGroups.Add(new MstCustomerInCustomerGroupEntity
                    {
                        CustomerGrpCode = g.CustomerGrpCode!.Trim(),
                        CustomerCodeSys = sysCode,
                        OrgID = orgId,
                        NetworkID = existing.NetworkID,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }
            }
            else if (!string.IsNullOrWhiteSpace(item.CustomerGrpCode))
            {
                var gc = item.CustomerGrpCode.Trim();
                if (!await db.MstCustomerInCustomerGroups.AnyAsync(x => x.OrgID == orgId && x.CustomerCodeSys == sysCode && x.CustomerGrpCode == gc))
                {
                    db.MstCustomerInCustomerGroups.Add(new MstCustomerInCustomerGroupEntity
                    {
                        CustomerGrpCode = gc,
                        CustomerCodeSys = sysCode,
                        OrgID = orgId,
                        NetworkID = existing.NetworkID,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }
            }

            if (req.Lst_UserOwner_Customer != null)
            {
                var oldOwn = await db.UserOwnerCustomers.Where(x => x.OrgID == orgId && x.CustomerCodeSys == sysCode).ToListAsync();
                db.UserOwnerCustomers.RemoveRange(oldOwn);
                foreach (var u in req.Lst_UserOwner_Customer.Where(u => !string.IsNullOrWhiteSpace(u.UserCode)))
                {
                    db.UserOwnerCustomers.Add(new UserOwnerCustomerEntity
                    {
                        UserCode = u.UserCode!.Trim(),
                        OrgID = orgId,
                        CustomerCodeSys = sysCode,
                        NetworkID = existing.NetworkID,
                        FlagActive = NormFlag(u.FlagActive, "1"),
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }
            }

            if (req.Lst_Mst_CustomerInArea != null)
            {
                var oldArea = await db.MstCustomerInAreas.Where(x => x.OrgID == orgId && x.CustomerCodeSys == sysCode).ToListAsync();
                db.MstCustomerInAreas.RemoveRange(oldArea);
                foreach (var a in req.Lst_Mst_CustomerInArea.Where(a => !string.IsNullOrWhiteSpace(a.AreaCode)))
                {
                    db.MstCustomerInAreas.Add(new MstCustomerInAreaEntity
                    {
                        AreaCode = a.AreaCode!.Trim(),
                        CustomerCodeSys = sysCode,
                        OrgID = orgId,
                        NetworkID = existing.NetworkID,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }
            }

            if (req.Lst_Customer_InCustomer != null)
            {
                var oldLinks = await db.CustomerInCustomers.Where(x => x.OrgID == orgId && x.CustomerCodeSysPerson == sysCode).ToListAsync();
                db.CustomerInCustomers.RemoveRange(oldLinks);
                foreach (var c in req.Lst_Customer_InCustomer.Where(c => !string.IsNullOrWhiteSpace(c.CustomerCodeSysOrg)))
                {
                    db.CustomerInCustomers.Add(new CustomerInCustomerEntity
                    {
                        OrgID = orgId,
                        CustomerCodeSysPerson = sysCode,
                        CustomerCodeSysOrg = c.CustomerCodeSysOrg!.Trim(),
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }
            }

            saved.Add(existing);
        }

        await db.SaveChangesAsync();
        if (isDelete)
            return Ok(new { Success = true, Deleted = deleted });

        var (orgNames, grpNames) = await LoadJoinLookupsAsync(saved);
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 MstCustomerController.cs::WA_Mst_Customer_Save — Mst_Customer",
            Data = saved.Count == 1 ? ProjectCustomer(saved[0], orgNames, grpNames) : null,
            Lst_Mst_Customer = saved.Select(r => ProjectCustomer(r, orgNames, grpNames)).ToList()
        });
    }

    [HttpPost("/api/mst-customer/delete"), HttpDelete("/api/mst-customer/delete"), HttpDelete("/api/mst-customer/{customerCodeSys}")]
    public async Task<IActionResult> Delete([FromBody] MstCustomerDeleteReq? body = null, [FromRoute(Name = "customerCodeSys")] string? routeCode = null, [FromQuery] string? customerCodeSys = null, [FromQuery] string? orgID = null)
    {
        var code = (routeCode ?? customerCodeSys ?? body?.CustomerCodeSys ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Customer_Create_InvalidCtmCode, Message = "Thiếu CustomerCodeSys." });

        var oid = (body?.OrgID ?? orgID ?? "").Trim();
        var q = db.MstCustomers.Where(x => x.CustomerCodeSys == code);
        if (!string.IsNullOrWhiteSpace(oid)) q = q.Where(x => x.OrgID == oid);
        var entity = await q.FirstOrDefaultAsync();
        if (entity == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Mst_Customer_CheckDB_CustomerNotFound, Message = $"Không tìm thấy khách hàng: {code}" });

        await CascadeDeleteCustomerChildrenAsync(entity.OrgID, entity.CustomerCodeSys);
        db.MstCustomers.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { Success = true, DeletedCustomerCodeSys = entity.CustomerCodeSys });
    }

    [HttpGet("/api/mst-customer/export")]
    public async Task<IActionResult> Export([FromQuery] MstCustomerSearchReq query)
    {
        var q = await ApplyCustomerFilterAsync(query, activeOnly: false);
        var rows = await q.OrderBy(x => x.OrgID).ThenBy(x => x.CustomerCodeSys).Take(5000).AsNoTracking().ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("OrgID,CustomerCodeSys,CustomerCode,CustomerName,CustomerType,CustomerGrpCode,CustomerMobilePhone,CustomerEmail,ProvinceCode,TaxCode,FlagActive,CreateDTimeUTC");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(r.OrgID), Csv(r.CustomerCodeSys), Csv(r.CustomerCode), Csv(r.CustomerName),
                Csv(r.CustomerType), Csv(r.CustomerGrpCode), Csv(r.CustomerMobilePhone ?? r.CustomerPhoneNo),
                Csv(r.CustomerEmail), Csv(r.ProvinceCode), Csv(r.TaxCode), Csv(r.FlagActive), Csv(r.CreateDTimeUTC)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "Mst_Customer.csv");
    }

    private async Task CascadeDeleteCustomerChildrenAsync(string orgId, string sysCode)
    {
        db.UserOwnerCustomers.RemoveRange(await db.UserOwnerCustomers.Where(x => x.OrgID == orgId && x.CustomerCodeSys == sysCode).ToListAsync());
        db.MstCustomerInCustomerGroups.RemoveRange(await db.MstCustomerInCustomerGroups.Where(x => x.OrgID == orgId && x.CustomerCodeSys == sysCode).ToListAsync());
        db.MstCustomerInAreas.RemoveRange(await db.MstCustomerInAreas.Where(x => x.OrgID == orgId && x.CustomerCodeSys == sysCode).ToListAsync());
        db.CustomerInCustomers.RemoveRange(await db.CustomerInCustomers.Where(x => x.OrgID == orgId && x.CustomerCodeSysPerson == sysCode).ToListAsync());
    }

    private static string NormFlag(string? v, string fallback)
    {
        if (string.IsNullOrWhiteSpace(v)) return fallback;
        var s = v.Trim().ToLowerInvariant();
        return (s == "1" || s == "true" || s == "y" || s == "yes") ? "1" : "0";
    }
}

public class MstCustomerSearchReq
{
    public string? OrgID { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerType { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? AreaCode { get; set; }
    public string? KeyWord { get; set; }
    public string? FlagActive { get; set; }
    public int Ft_PageIndex { get; set; } = 0;
    public int Ft_PageSize { get; set; } = 20;
}

public class MstCustomerItemReq
{
    public string? OrgID { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? NetworkID { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerType { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? CustomerSourceCode { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerNameEN { get; set; }
    public string? CustomerGender { get; set; }
    public string? CustomerPhoneNo { get; set; }
    public string? CustomerMobilePhone { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? WardCode { get; set; }
    public string? AreaCode { get; set; }
    public string? CustomerAvatarName { get; set; }
    public string? CustomerAvatarSpec { get; set; }
    public string? FlagCustomerAvatarPath { get; set; }
    public string? CustomerAvatarPath { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerDateOfBirth { get; set; }
    public string? GovIDType { get; set; }
    public string? GovIDCardNo { get; set; }
    public string? GovIDCardDate { get; set; }
    public string? GovIDCardPlace { get; set; }
    public string? TaxCode { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNo { get; set; }
    public string? RepresentName { get; set; }
    public string? RepresentPosition { get; set; }
    public string? UserCodeOwner { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Fax { get; set; }
    public string? Facebook { get; set; }
    public string? InvoiceCustomerName { get; set; }
    public string? InvoiceCustomerAddress { get; set; }
    public string? InvoiceOrgName { get; set; }
    public string? InvoiceEmailSend { get; set; }
    public string? MST { get; set; }
    public string? ListOfCustDynamicFieldValue { get; set; }
    public string? FlagDealer { get; set; }
    public string? FlagSupplier { get; set; }
    public string? FlagEndUser { get; set; }
    public string? FlagShipper { get; set; }
    public string? FlagBank { get; set; }
    public string? FlagInsurrance { get; set; }
    public string? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? Coordinates { get; set; }
}

public class MstCustomerSaveReq : MstCustomerItemReq
{
    public string? WAUserCode { get; set; }
    public string? Actor { get; set; }
    public string? FlagIsDelete { get; set; }
    public MstCustomerItemReq? Mst_Customer { get; set; }
    public List<MstCustomerItemReq>? Lst_Mst_Customer { get; set; }
    public List<MstCustomerInGrpItemReq>? Lst_Mst_CustomerInCustomerGroup { get; set; }
    public List<UserOwnerCustomerItemReq>? Lst_UserOwner_Customer { get; set; }
    public List<MstCustomerInAreaItemReq>? Lst_Mst_CustomerInArea { get; set; }
    public List<CustomerInCustomerItemReq>? Lst_Customer_InCustomer { get; set; }

    public MstCustomerItemReq ToItem() => this;
}

public class MstCustomerInGrpItemReq { public string? CustomerGrpCode { get; set; } }
public class UserOwnerCustomerItemReq { public string? UserCode { get; set; } public string? FlagActive { get; set; } }
public class MstCustomerInAreaItemReq { public string? AreaCode { get; set; } }
public class CustomerInCustomerItemReq { public string? CustomerCodeSysOrg { get; set; } }
public class MstCustomerDeleteReq { public string? OrgID { get; set; } public string? CustomerCodeSys { get; set; } }
