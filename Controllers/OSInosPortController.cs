using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Controllers;

/// <summary>
/// port 1:1 OSInosController.cs — OS_Inos_Package, OS_Inos_Org, OS_Inos_OrgLicense,
/// OS_Inos_OrgSolution, OS_Inos_Order, OS_Inos_User, OS_Inos_DiscountCode.
/// </summary>
[Authorize]
public class OSInosController(AppDbContext db) : ControllerBase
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

    // =========================================================================
    // 1. WA_OS_Inos_Package_Get & WA_RptSv_OS_Inos_Package_Get
    // =========================================================================
    [HttpGet("/api/os-inos/packages"), HttpPost("/api/os-inos/packages"),
     HttpPost("/OSInos/WA_OS_Inos_Package_Get"), HttpPost("/OSInos/WA_RptSv_OS_Inos_Package_Get")]
    public async Task<IActionResult> WA_OS_Inos_Package_Get([FromQuery] string? q = null)
    {
        var pq = db.OsInosPackages.AsNoTracking().Where(p => p.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            pq = pq.Where(p => EF.Functions.Like(p.Name.ToLower(), pat, "\\")
                || (p.Description != null && EF.Functions.Like(p.Description.ToLower(), pat, "\\")));
        }
        var list = await pq.OrderBy(p => p.Id).AsNoTracking().ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 OSInosController.cs::WA_OS_Inos_Package_Get — OS_Inos_Package",
            Data = new { Lst_OS_Inos_Package = list }
        });
    }

    // =========================================================================
    // 2. WA_OS_Inos_Org_GetMyOrgList
    // =========================================================================
    [HttpGet("/api/os-inos/orgs"), HttpPost("/api/os-inos/orgs/list"), HttpPost("/OSInos/WA_OS_Inos_Org_GetMyOrgList")]
    public async Task<IActionResult> WA_OS_Inos_Org_GetMyOrgList([FromQuery] string? q = null, [FromQuery] long? id = null)
    {
        var oq = db.OsInosOrgs.AsNoTracking().Where(o => o.FlagActive == "1");
        if (id.HasValue && id.Value > 0)
            oq = oq.Where(o => o.Id == id.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            oq = oq.Where(o => EF.Functions.Like(o.Name.ToLower(), pat, "\\")
                || (o.Email != null && EF.Functions.Like(o.Email.ToLower(), pat, "\\"))
                || (o.PhoneNo != null && EF.Functions.Like(o.PhoneNo.ToLower(), pat, "\\")));
        }
        var list = await oq.OrderBy(o => o.Id).AsNoTracking().ToListAsync();
        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 OSInosController.cs::WA_OS_Inos_Org_GetMyOrgList — OS_Inos_Org",
            Data = new { Lst_OS_Inos_Org = list }
        });
    }

    // =========================================================================
    // 3. WA_OS_Inos_Org_Create (OSInosController.cs:390)
    // =========================================================================
    [HttpPost("/api/os-inos/orgs"), HttpPost("/OSInos/WA_OS_Inos_Org_Create")]
    public async Task<IActionResult> WA_OS_Inos_Org_Create([FromBody] OsInosOrgCreateReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.OS_Inos_Org_Create, Message = "Tên tổ chức (Name) không được để trống." });

        var now = NowUtc();
        var actor = Actor(req.Actor);
        var org = new OsInosOrgEntity
        {
            ParentId = req.ParentId ?? 0,
            Name = req.Name.Trim(),
            BizType = string.IsNullOrWhiteSpace(req.BizType) ? "1" : req.BizType.Trim(),
            BizField = string.IsNullOrWhiteSpace(req.BizField) ? "10" : req.BizField.Trim(),
            OrgSize = string.IsNullOrWhiteSpace(req.OrgSize) ? "Medium" : req.OrgSize.Trim(),
            ContactName = req.ContactName?.Trim(),
            Email = req.Email?.Trim(),
            PhoneNo = req.PhoneNo?.Trim(),
            Description = req.Description?.Trim(),
            Enable = req.Enable ?? true,
            CurrentUserRole = "Admin",
            FlagActive = "1",
            FlagNetworkExist = "1",
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.OsInosOrgs.Add(org);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 OSInosController.cs::WA_OS_Inos_Org_Create — OS_Inos_Org",
            Data = new
            {
                Lst_OS_Inos_Org = new[] { org },
                Lst_iNOS_Mst_BizType = new[] { new { BizType = org.BizType, BizTypeName = req.BizTypeName ?? "Doanh nghiệp" } },
                Lst_iNOS_Mst_BizField = new[] { new { BizFieldCode = org.BizField, BizFieldName = req.BizFieldName ?? "Ô tô & Dịch vụ" } }
            }
        });
    }

    [HttpPut("/api/os-inos/orgs/{id:long}"), HttpPut("/OSInos/UpdateOrg")]
    public async Task<IActionResult> UpdateOrg(long id, [FromBody] OsInosOrgCreateReq? req)
    {
        var org = await db.OsInosOrgs.FirstOrDefaultAsync(o => o.Id == id);
        if (org == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.OS_Inos_Org_Create, Message = $"Không tìm thấy tổ chức Id={id}." });

        if (!string.IsNullOrWhiteSpace(req?.Name)) org.Name = req.Name.Trim();
        if (!string.IsNullOrWhiteSpace(req?.BizType)) org.BizType = req.BizType.Trim();
        if (!string.IsNullOrWhiteSpace(req?.BizField)) org.BizField = req.BizField.Trim();
        if (!string.IsNullOrWhiteSpace(req?.OrgSize)) org.OrgSize = req.OrgSize.Trim();
        if (req?.ContactName != null) org.ContactName = req.ContactName.Trim();
        if (req?.Email != null) org.Email = req.Email.Trim();
        if (req?.PhoneNo != null) org.PhoneNo = req.PhoneNo.Trim();
        if (req?.Description != null) org.Description = req.Description.Trim();
        if (req?.Enable.HasValue == true) org.Enable = req.Enable.Value;
        org.LogLUDTimeUTC = NowUtc();
        org.LogLUBy = Actor(req?.Actor);

        await db.SaveChangesAsync();
        return Ok(new { Success = true, Data = new { OS_Inos_Org = org } });
    }

    // =========================================================================
    // 4. WA_OS_Inos_OrgLicense_GetAndSave (OSInosController.cs:242)
    // =========================================================================
    [HttpGet("/api/os-inos/org-licenses"), HttpPost("/api/os-inos/org-licenses"),
     HttpPost("/OSInos/WA_OS_Inos_OrgLicense_GetAndSave")]
    public async Task<IActionResult> WA_OS_Inos_OrgLicense_GetAndSave([FromBody] OsInosOrgLicenseReq? body = null, [FromQuery] string? orgId = null)
    {
        var targetOrgId = (body?.OrgID ?? orgId ?? "").Trim();
        if (body != null && body.PackageId.HasValue && body.PackageId.Value > 0 && !string.IsNullOrWhiteSpace(targetOrgId))
        {
            var pkg = await db.OsInosPackages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == body.PackageId.Value);
            if (pkg == null)
                return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.OS_Inos_OrgLicense_GetAndSave, Message = $"Không tìm thấy gói PackageId={body.PackageId}." });

            var existing = await db.OsInosOrgLicenses.FirstOrDefaultAsync(l => l.OrgID == targetOrgId && l.PackageId == body.PackageId.Value);
            var now = NowUtc();
            var actor = Actor(body.Actor);
            if (existing == null)
            {
                db.OsInosOrgLicenses.Add(new OsInosOrgLicenseEntity
                {
                    OrgID = targetOrgId,
                    PackageId = body.PackageId.Value,
                    StartDate = string.IsNullOrWhiteSpace(body.StartDate) ? TodayStr() : body.StartDate.Trim(),
                    EndDate = string.IsNullOrWhiteSpace(body.EndDate) ? DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd") : body.EndDate.Trim(),
                    LicStatus = string.IsNullOrWhiteSpace(body.LicStatus) ? "Active" : body.LicStatus.Trim(),
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                });
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(body.EndDate)) existing.EndDate = body.EndDate.Trim();
                if (!string.IsNullOrWhiteSpace(body.LicStatus)) existing.LicStatus = body.LicStatus.Trim();
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
            }
            await db.SaveChangesAsync();
        }

        var lq = db.OsInosOrgLicenses.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(targetOrgId))
            lq = lq.Where(l => l.OrgID == targetOrgId);
        var licenses = await lq.OrderByDescending(l => l.Id).ToListAsync();
        var pkgIds = licenses.Select(l => l.PackageId).Distinct().ToList();
        var pkgs = await db.OsInosPackages.AsNoTracking().Where(p => pkgIds.Contains(p.Id)).ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 OSInosController.cs::WA_OS_Inos_OrgLicense_GetAndSave — OS_Inos_OrgLicense",
            Data = new { Lst_OS_Inos_OrgLicense = licenses, Lst_OS_Inos_Package = pkgs }
        });
    }

    // =========================================================================
    // 5. WA_OS_Inos_OrgSolution_GetAndSave (OSInosController.cs:316)
    // =========================================================================
    [HttpGet("/api/os-inos/org-solutions"), HttpPost("/api/os-inos/org-solutions"),
     HttpPost("/OSInos/WA_OS_Inos_OrgSolution_GetAndSave")]
    public async Task<IActionResult> WA_OS_Inos_OrgSolution_GetAndSave([FromBody] OsInosOrgSolutionReq? body = null, [FromQuery] string? orgId = null)
    {
        var targetOrgId = (body?.OrgID ?? orgId ?? "").Trim();
        if (body != null && (!string.IsNullOrWhiteSpace(body.Name) || body.PackageId.HasValue) && !string.IsNullOrWhiteSpace(targetOrgId))
        {
            var now = NowUtc();
            var actor = Actor(body.Actor);
            OsInosPackageEntity? pkg = null;
            if (body.PackageId.HasValue && body.PackageId.Value > 0)
            {
                pkg = await db.OsInosPackages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == body.PackageId.Value);
                if (pkg == null)
                    return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.OS_Inos_OrgSolution_GetAndSave, Message = $"Không tìm thấy gói PackageId={body.PackageId}." });
            }

            var name = !string.IsNullOrWhiteSpace(body.Name) ? body.Name.Trim() : (pkg?.Name ?? "Solution");
            var existing = body.PackageId.HasValue
                ? await db.OsInosOrgSolutions.FirstOrDefaultAsync(s => s.OrgID == targetOrgId && s.PackageId == body.PackageId.Value)
                : await db.OsInosOrgSolutions.FirstOrDefaultAsync(s => s.OrgID == targetOrgId && s.Name == name);

            if (existing == null)
            {
                db.OsInosOrgSolutions.Add(new OsInosOrgSolutionEntity
                {
                    OrgID = targetOrgId,
                    LicId = body.LicId,
                    PackageId = body.PackageId ?? pkg?.Id,
                    Domain = body.Domain?.Trim(),
                    Name = name,
                    Price = body.Price ?? pkg?.Price ?? 0,
                    ImageUrl = body.ImageUrl?.Trim() ?? pkg?.ImageUrl,
                    IntroUrl = body.IntroUrl?.Trim() ?? pkg?.IntroUrl,
                    Description = body.Description?.Trim() ?? pkg?.Description,
                    Detail = body.Detail?.Trim() ?? pkg?.Detail,
                    FlagActive = string.IsNullOrWhiteSpace(body.FlagActive) ? "1" : body.FlagActive.Trim(),
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                });
            }
            else
            {
                if (body.LicId.HasValue) existing.LicId = body.LicId.Value;
                if (body.PackageId.HasValue) existing.PackageId = body.PackageId.Value;
                if (body.Domain != null) existing.Domain = body.Domain.Trim();
                if (!string.IsNullOrWhiteSpace(body.Name)) existing.Name = body.Name.Trim();
                if (body.Price.HasValue) existing.Price = body.Price.Value;
                if (body.Description != null) existing.Description = body.Description.Trim();
                if (body.Detail != null) existing.Detail = body.Detail.Trim();
                if (!string.IsNullOrWhiteSpace(body.FlagActive)) existing.FlagActive = body.FlagActive.Trim();
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
            }
            await db.SaveChangesAsync();
        }

        var sq = db.OsInosOrgSolutions.AsNoTracking().Where(s => s.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(targetOrgId))
            sq = sq.Where(s => s.OrgID == targetOrgId);
        var solutions = await sq.OrderBy(s => s.Id).ToListAsync();
        var modules = await db.OsInosPackages.AsNoTracking().Where(p => p.FlagActive == "1")
            .Select(p => new { p.Id, p.Name, p.Price, p.ImageUrl, p.IntroUrl, p.Description, p.Detail })
            .ToListAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 OSInosController.cs::WA_OS_Inos_OrgSolution_GetAndSave — OS_Inos_OrgSolution",
            Data = new { Lst_OS_Inos_OrgSolution = solutions, Lst_OS_Inos_Modules = modules }
        });
    }

    // =========================================================================
    // 6. Email Verification & User Create (OSInosController.cs:464, 538, 612)
    // =========================================================================
    [HttpPost("/api/os-inos/send-verification"), HttpPost("/OSInos/WA_OS_Inos_SendEmailVerificationEmail")]
    public async Task<IActionResult> WA_OS_Inos_SendEmailVerificationEmail([FromBody] OsInosVerifyEmailReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Email))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Inos_AccountService_SendEmailVerificationEmail, Message = "Email không được để trống." });

        var email = req.Email.Trim().ToLowerInvariant();
        var code = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var now = NowUtc();

        var user = await db.OsInosUsers.FirstOrDefaultAsync(u => u.Email.ToLower() == email);
        if (user == null)
        {
            user = new OsInosUserEntity
            {
                Name = email.Split('@')[0],
                Email = email,
                VerificationCode = code,
                EmailVerified = false,
                LogLUDTimeUTC = now,
                LogLUBy = email
            };
            db.OsInosUsers.Add(user);
        }
        else
        {
            user.VerificationCode = code;
            user.LogLUDTimeUTC = now;
        }
        await db.SaveChangesAsync();

        // Trả mã trong phản hồi thì ai cũng xác minh được email của người khác.
        return Ok(new { Success = true, Email = email, Message = $"Đã tạo mã xác thực cho {email}. Chưa nối dịch vụ gửi thư nên mã chưa được gửi đi." });
    }

    [HttpPost("/api/os-inos/verify-email"), HttpPost("/OSInos/WA_OS_Inos_VerifyEmail")]
    public async Task<IActionResult> WA_OS_Inos_VerifyEmail([FromBody] OsInosVerifyEmailReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Code))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Inos_AccountService_VerifyEmail, Message = "Thiếu Email hoặc Code." });

        var email = req.Email.Trim().ToLowerInvariant();
        var user = await db.OsInosUsers.FirstOrDefaultAsync(u => u.Email.ToLower() == email);
        if (user == null || !string.Equals(user.VerificationCode, req.Code.Trim(), StringComparison.Ordinal))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Inos_AccountService_VerifyEmail, Message = "Mã xác thực không hợp lệ." });

        user.EmailVerified = true;
        user.LogLUDTimeUTC = NowUtc();
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Email = user.Email, EmailVerified = true });
    }

    [HttpGet("/api/os-inos/users")]
    public async Task<IActionResult> GetUsers()
        => Ok(new { Success = true, Data = new { Lst_OS_Inos_User = await db.OsInosUsers.AsNoTracking().OrderBy(u => u.Id).ToListAsync() } });

    [HttpPost("/api/os-inos/users"), HttpPost("/OSInos/WA_OS_Inos_User_Create")]
    public async Task<IActionResult> WA_OS_Inos_User_Create([FromBody] OsInosUserCreateReq? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.OS_Inos_User_Create, Message = "Cần Name và Email." });

        var email = req.Email.Trim().ToLowerInvariant();
        var now = NowUtc();
        var user = await db.OsInosUsers.FirstOrDefaultAsync(u => u.Email.ToLower() == email);
        // Có gửi mã thì mã phải đúng; không gửi mã thì tài khoản vẫn tạo được nhưng email còn chờ xác minh.
        var code = req.VerificationCode?.Trim();
        if (!string.IsNullOrEmpty(code) && !string.Equals(user?.VerificationCode, code, StringComparison.Ordinal))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.OS_Inos_User_Create, Message = "Mã xác thực không hợp lệ." });
        if (user != null)
        {
            if (!string.IsNullOrWhiteSpace(user.VerificationCode) && user.EmailVerified)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.OS_Inos_User_Create, Message = $"Email {email} đã tồn tại." });
            user.Name = req.Name.Trim();
            user.Language = string.IsNullOrWhiteSpace(req.Language) ? user.Language : req.Language.Trim();
            user.TimeZone = string.IsNullOrWhiteSpace(req.TimeZone) ? user.TimeZone : req.TimeZone.Trim();
            user.EmailVerified |= !string.IsNullOrEmpty(code);
            user.LogLUDTimeUTC = now;
            user.LogLUBy = Actor(req.Actor);
        }
        else
        {
            user = new OsInosUserEntity
            {
                Name = req.Name.Trim(),
                Email = email,
                Language = string.IsNullOrWhiteSpace(req.Language) ? "vi" : req.Language.Trim(),
                TimeZone = string.IsNullOrWhiteSpace(req.TimeZone) ? "7" : req.TimeZone.Trim(),
                EmailVerified = false,
                LogLUDTimeUTC = now,
                LogLUBy = Actor(req.Actor)
            };
            db.OsInosUsers.Add(user);
        }
        await db.SaveChangesAsync();

        return Ok(new { Success = true, Data = new { Lst_OS_Inos_User = new[] { user } } });
    }

    // =========================================================================
    // 7. OrderService: GetDiscountCode, CreateOrder, CheckOrderStatus (OSInosController.cs:686-1056)
    // =========================================================================
    [HttpGet("/api/os-inos/discount-code"), HttpPost("/api/os-inos/discount-code"),
     HttpPost("/OSInos/WA_OS_Inos_OrderService_GetDiscountCode"), HttpPost("/OSInos/WA_RptSv_OS_Inos_OrderService_GetDiscountCode")]
    public async Task<IActionResult> WA_OS_Inos_OrderService_GetDiscountCode([FromQuery] string? code = null, [FromBody] OsInosDiscountReq? body = null)
    {
        var rawCode = (code ?? body?.DiscountCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(rawCode))
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_GetDiscountCode, Message = "Thiếu mã giảm giá." });

        var dc = await db.OsInosDiscountCodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code.ToUpper() == rawCode.ToUpper());
        if (dc == null || !dc.Enabled || dc.RemainQty <= 0)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_GetDiscountCode, Message = $"Mã giảm giá '{rawCode}' không tồn tại hoặc đã hết lượt." });

        var today = TodayStr();
        if ((!string.IsNullOrWhiteSpace(dc.EffectDateFrom) && string.Compare(today, dc.EffectDateFrom, StringComparison.Ordinal) < 0)
            || (!string.IsNullOrWhiteSpace(dc.EffectDateTo) && string.Compare(today, dc.EffectDateTo, StringComparison.Ordinal) > 0))
        {
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_GetDiscountCode, Message = $"Mã giảm giá '{rawCode}' đã hết hạn." });
        }

        return Ok(new { Success = true, Inos_DiscountCode = dc });
    }

    [HttpGet("/api/os-inos/orders")]
    public async Task<IActionResult> GetOrders([FromQuery] long? orgId = null)
    {
        var oq = db.OsInosOrders.AsNoTracking();
        if (orgId.HasValue && orgId.Value > 0) oq = oq.Where(o => o.OrgId == orgId.Value);
        var list = await oq.OrderByDescending(o => o.Id).ToListAsync();
        return Ok(new { Success = true, Data = new { Lst_OS_Inos_Order = list } });
    }

    [HttpPost("/api/os-inos/orders"), HttpPost("/OSInos/WA_OS_Inos_OrderService_CreateOrder"), HttpPost("/OSInos/WA_RptSv_OS_Inos_OrderService_CreateOrder")]
    public async Task<IActionResult> WA_OS_Inos_OrderService_CreateOrder([FromBody] OsInosCreateOrderReq? req)
    {
        if (req == null || req.OrgId <= 0 || req.PackageId <= 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_CreateOrder, Message = "Cần OrgId và PackageId hợp lệ." });

        var org = await db.OsInosOrgs.AsNoTracking().FirstOrDefaultAsync(o => o.Id == req.OrgId);
        if (org == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_CreateOrder, Message = $"Không tìm thấy tổ chức OrgId={req.OrgId}." });

        var pkg = await db.OsInosPackages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == req.PackageId && p.FlagActive == "1");
        if (pkg == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_CreateOrder, Message = $"Không tìm thấy gói PackageId={req.PackageId}." });

        double discountAmt = 0;
        OsInosDiscountCodeEntity? dc = null;
        if (!string.IsNullOrWhiteSpace(req.DiscountCode))
        {
            if (!pkg.IsDiscountable)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_GetDiscountCode, Message = $"Gói '{pkg.Name}' không áp dụng mã giảm giá." });

            var code = req.DiscountCode.Trim();
            dc = await db.OsInosDiscountCodes.FirstOrDefaultAsync(x => x.Code.ToUpper() == code.ToUpper());
            if (dc == null || !dc.Enabled || dc.RemainQty <= 0)
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_GetDiscountCode, Message = $"Mã giảm giá '{code}' không hợp lệ." });

            var today = TodayStr();
            if ((!string.IsNullOrWhiteSpace(dc.EffectDateFrom) && string.Compare(today, dc.EffectDateFrom, StringComparison.Ordinal) < 0)
                || (!string.IsNullOrWhiteSpace(dc.EffectDateTo) && string.Compare(today, dc.EffectDateTo, StringComparison.Ordinal) > 0))
            {
                return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_GetDiscountCode, Message = $"Mã giảm giá '{code}' đã hết hạn hoặc chưa tới kỳ hiệu lực." });
            }

            discountAmt = string.Equals(dc.DiscountType, "Percent", StringComparison.OrdinalIgnoreCase)
                ? Math.Round(pkg.Price * (dc.DiscountAmount / 100.0), 0)
                : dc.DiscountAmount;
            discountAmt = Math.Min(pkg.Price, Math.Max(0, discountAmt));
            dc.RemainQty -= 1;
        }

        var now = NowUtc();
        var actor = Actor(req.Actor);
        var order = new OsInosOrderEntity
        {
            OrgId = req.OrgId,
            PackageId = pkg.Id,
            DiscountCode = dc?.Code,
            TotalCost = Math.Max(0, pkg.Price - discountAmt),
            DiscountAmount = discountAmt,
            PaymentCode = $"PAY-{DateTime.UtcNow:yyyyMMddHHmmss}",
            PaymentStatusDesc = "Chờ thanh toán",
            Status = "Pending",
            CreateDTime = now,
            CreateUserId = actor,
            Remark = req.Remark,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.OsInosOrders.Add(order);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 OSInosController.cs::WA_OS_Inos_OrderService_CreateOrder — OS_Inos_Order",
            Inos_LicOrder = order
        });
    }

    [HttpGet("/api/os-inos/orders/{id:long}/status"), HttpPost("/api/os-inos/orders/check-status"),
     HttpPost("/OSInos/WA_OS_Inos_OrderService_CheckOrderStatus"), HttpPost("/OSInos/WA_RptSv_OS_Inos_OrderService_CheckOrderStatus")]
    public async Task<IActionResult> WA_OS_Inos_OrderService_CheckOrderStatus([FromRoute] long? id = null, [FromBody] OsInosCheckOrderReq? body = null, [FromQuery] long? orderId = null)
    {
        var targetId = id ?? body?.Id ?? orderId ?? 0;
        if (targetId <= 0)
            return BadRequest(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_CheckOrderStatus, Message = "Thiếu Order Id." });

        var order = await db.OsInosOrders.FirstOrDefaultAsync(o => o.Id == targetId);
        if (order == null)
            return NotFound(new { Success = false, ErrorCode = LoyaltyErrors.Inos_OrderService_CheckOrderStatus, Message = $"Không tìm thấy đơn hàng Id={targetId}." });

        if (!string.IsNullOrWhiteSpace(body?.ApproveStatus) && string.Equals(body.ApproveStatus, "Approved", StringComparison.OrdinalIgnoreCase) && order.Status != "Approved")
        {
            var now = NowUtc();
            order.Status = "Approved";
            order.PaymentStatusDesc = "Đã thanh toán";
            order.ApproveDTime = now;
            order.LogLUDTimeUTC = now;
            await db.SaveChangesAsync();
        }

        return Ok(new
        {
            Success = true,
            Provenance = "port 1:1 OSInosController.cs::WA_OS_Inos_OrderService_CheckOrderStatus — OS_Inos_Order",
            Inos_LicOrder = order
        });
    }
}

public class OsInosOrgCreateReq
{
    public long? ParentId { get; set; }
    public string? Name { get; set; }
    public string? BizType { get; set; }
    public string? BizTypeName { get; set; }
    public string? BizField { get; set; }
    public string? BizFieldName { get; set; }
    public string? OrgSize { get; set; }
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNo { get; set; }
    public string? Description { get; set; }
    public bool? Enable { get; set; }
    public string? Actor { get; set; }
}
public class OsInosOrgLicenseReq
{
    public string? OrgID { get; set; }
    public long? PackageId { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public string? LicStatus { get; set; }
    public string? Actor { get; set; }
}
public class OsInosOrgSolutionReq
{
    public string? OrgID { get; set; }
    public long? LicId { get; set; }
    public long? PackageId { get; set; }
    public string? Domain { get; set; }
    public string? Name { get; set; }
    public double? Price { get; set; }
    public string? ImageUrl { get; set; }
    public string? IntroUrl { get; set; }
    public string? Description { get; set; }
    public string? Detail { get; set; }
    public string? FlagActive { get; set; }
    public string? Actor { get; set; }
}
public class OsInosVerifyEmailReq
{
    public string? Email { get; set; }
    public string? Code { get; set; }
}
public class OsInosUserCreateReq
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Language { get; set; }
    public string? TimeZone { get; set; }
    public string? VerificationCode { get; set; }
    public string? Actor { get; set; }
}
public class OsInosDiscountReq { public string? DiscountCode { get; set; } }
public class OsInosCreateOrderReq
{
    public long OrgId { get; set; }
    public long PackageId { get; set; }
    public string? DiscountCode { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}
public class OsInosCheckOrderReq
{
    public long Id { get; set; }
    public string? ApproveStatus { get; set; }
}
