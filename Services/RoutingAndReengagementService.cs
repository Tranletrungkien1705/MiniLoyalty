using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniLoyalty.Data;
using MiniLoyalty.Models;

namespace MiniLoyalty.Services;

public interface IRoutingAndReengagementService
{
    Task<List<RoutingFormDto>> GetRoutingFormsAsync(CancellationToken ct = default);
    Task<RoutingFormDto> SaveRoutingFormAsync(SaveRoutingFormRequest req, string actor, CancellationToken ct = default);
    Task<bool> DeleteRoutingFormAsync(long id, CancellationToken ct = default);
    Task<EvaluateRoutingResult> EvaluateRoutingFormAsync(long id, EvaluateRoutingRequest req, string actor, CancellationToken ct = default);

    Task<List<AssignmentPolicyDto>> GetAssignmentPoliciesAsync(CancellationToken ct = default);
    Task<AssignmentPolicyDto> SaveAssignmentPolicyAsync(SaveAssignmentPolicyRequest req, CancellationToken ct = default);
    Task<RoundRobinAssignResult> AssignNextRoundRobinAsync(RoundRobinNextRequest req, string actor, CancellationToken ct = default);
    Task<List<AssignmentQueueItem>> GetAssignmentQueueAsync(string? status, CancellationToken ct = default);

    Task<ReengagementOverviewDto> GetReengagementQueueAsync(string? kind, string? status, CancellationToken ct = default);
    Task<ReengagementSequence> CreateBookingAsync(CreateBookingRequest req, string actor, CancellationToken ct = default);
    Task<NoShowRecoveryResult> MarkBookingNoShowAsync(long id, MarkNoShowRequest? req, string actor, CancellationToken ct = default);
    Task<ReengagementScanResult> ScanAndTriggerReengagementAsync(string actor, CancellationToken ct = default);
    Task<ReengagementSequence> AdvanceReengagementAsync(long id, AdvanceReengagementRequest? req, string actor, CancellationToken ct = default);
}

public sealed record RoutingRuleSpec(
    string RuleName,
    List<string>? CardTypes,
    double? MinPoints,
    List<string>? PurchaseTypes,
    List<string>? DealerCodes,
    string? IssueCategory,
    string QualificationTier,
    string Priority,
    long? TargetPolicyId);

public sealed record RoutingFormDto(
    long Id,
    string Code,
    string Name,
    string? Description,
    long DefaultPolicyId,
    List<RoutingRuleSpec> Rules,
    bool IsActive,
    string CreatedBy,
    string UpdatedAtUtc);

public sealed class SaveRoutingFormRequest
{
    public long? Id { get; set; }
    public string? Code { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public long DefaultPolicyId { get; set; }
    public List<RoutingRuleSpec>? Rules { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class EvaluateRoutingRequest
{
    public string? MemberNo { get; set; }
    public string? MemberName { get; set; }
    public string? PhoneNo { get; set; }
    public string? CardTypeUse { get; set; }
    public double? PointAvail { get; set; }
    public string? PurchaseType { get; set; }
    public string? DealerCode { get; set; }
    public string? IssueCategory { get; set; }
    public bool AutoAssign { get; set; } = true;
}

public sealed record EvaluateRoutingResult(
    bool Success,
    long FormId,
    string FormName,
    string MatchedRuleName,
    string QualificationTier,
    string Priority,
    long TargetPolicyId,
    RoundRobinAssignResult? Assignment);

public sealed record AssignmentPolicyDto(
    long Id,
    string Code,
    string Name,
    string Strategy,
    string? Description,
    bool IsActive,
    List<AssignmentAdvisor> Advisors);

public sealed class SaveAssignmentPolicyRequest
{
    public long? Id { get; set; }
    public string? Code { get; set; }
    public string Name { get; set; } = "";
    public string Strategy { get; set; } = "WEIGHTED_ROUND_ROBIN";
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public List<AssignmentAdvisorInput>? Advisors { get; set; }
}

public sealed class AssignmentAdvisorInput
{
    public long? Id { get; set; }
    public string UserCode { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Department { get; set; } = "CSKH 3S";
    public string TierSpecialty { get; set; } = "P,G,S";
    public string DealerCode { get; set; } = "HTV";
    public int Weight { get; set; } = 1;
    public int MaxActiveLoad { get; set; } = 25;
    public bool IsAvailable { get; set; } = true;
}

public sealed class RoundRobinNextRequest
{
    public long? PolicyId { get; set; }
    public long? FormId { get; set; }
    public string? MemberNo { get; set; }
    public string? MemberName { get; set; }
    public string? PhoneNo { get; set; }
    public string? CardTypeUse { get; set; }
    public string? QualificationTier { get; set; }
    public string? Priority { get; set; }
    public string? Reason { get; set; }
    public string? ScheduledAtUtc { get; set; }
}

public sealed record RoundRobinAssignResult(
    bool Success,
    string Message,
    long PolicyId,
    string PolicyName,
    string AdvisorUserCode,
    string AdvisorName,
    int AdvisorWeight,
    int AdvisorAssignedCount,
    AssignmentQueueItem QueueItem);

public sealed class CreateBookingRequest
{
    public string MemberNo { get; set; } = "";
    public string? DealerCode { get; set; }
    public string? ReferenceCode { get; set; }
    public string? ScheduledAtUtc { get; set; }
    public string? Notes { get; set; }
}

public sealed class MarkNoShowRequest
{
    public string? Reason { get; set; }
    public double? BonusPointsOffered { get; set; }
    public string? RecoveryChannel { get; set; }
}

public sealed record NoShowRecoveryResult(
    bool Success,
    string Message,
    ReengagementSequence Sequence,
    RoundRobinAssignResult? AutoAssignment);

public sealed record ReengagementScanResult(
    bool Success,
    int CreatedExpiredVoucherCount,
    int CreatedIdleMemberCount,
    int EscalatedNoShowCount,
    string Message);

public sealed class AdvanceReengagementRequest
{
    public string? TargetStatus { get; set; }
    public string? Notes { get; set; }
    public bool AwardBonusPoints { get; set; }
}

public sealed record ReengagementOverviewDto(
    int TotalCount,
    int ScheduledCount,
    int NoShowRecoveryCount,
    int ExpiredVoucherCount,
    int IdleMemberCount,
    int RecoveredCount,
    List<ReengagementSequence> Items);

public class RoutingAndReengagementService(AppDbContext db) : IRoutingAndReengagementService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

    private static List<RoutingRuleSpec> ParseRules(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return JsonSerializer.Deserialize<List<RoutingRuleSpec>>(json, JsonOpts) ?? []; }
        catch (JsonException) { return []; }
    }

    public async Task<List<RoutingFormDto>> GetRoutingFormsAsync(CancellationToken ct = default)
    {
        var forms = await db.RoutingForms.AsNoTracking().OrderBy(f => f.Id).ToListAsync(ct);
        return forms.Select(f => new RoutingFormDto(
            f.Id, f.Code, f.Name, f.Description, f.DefaultPolicyId,
            ParseRules(f.RulesJson), f.IsActive, f.CreatedBy, f.UpdatedAtUtc)).ToList();
    }

    public async Task<RoutingFormDto> SaveRoutingFormAsync(SaveRoutingFormRequest req, string actor, CancellationToken ct = default)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Name))
            throw new ArgumentException("Tên biểu mẫu định tuyến không được để trống.");

        var now = NowUtc();
        RoutingForm entity;
        if (req.Id.HasValue && req.Id.Value > 0)
        {
            entity = await db.RoutingForms.FirstOrDefaultAsync(f => f.Id == req.Id.Value, ct)
                ?? throw new KeyNotFoundException($"Không tìm thấy biểu mẫu định tuyến #{req.Id}.");
        }
        else
        {
            entity = new RoutingForm
            {
                Code = string.IsNullOrWhiteSpace(req.Code) ? $"RF-{DateTime.UtcNow:yyyyMMddHHmmss}" : req.Code.Trim().ToUpperInvariant(),
                CreatedBy = actor,
                CreatedAtUtc = now
            };
            db.RoutingForms.Add(entity);
        }

        if (!string.IsNullOrWhiteSpace(req.Code)) entity.Code = req.Code.Trim().ToUpperInvariant();
        entity.Name = req.Name.Trim();
        entity.Description = req.Description?.Trim();
        entity.DefaultPolicyId = req.DefaultPolicyId > 0
            ? req.DefaultPolicyId
            : (await db.AssignmentPolicies.AsNoTracking().OrderBy(p => p.Id).Select(p => p.Id).FirstOrDefaultAsync(ct));
        entity.RulesJson = JsonSerializer.Serialize(req.Rules ?? []);
        entity.IsActive = req.IsActive;
        entity.UpdatedAtUtc = now;

        await db.SaveChangesAsync(ct);
        return new RoutingFormDto(
            entity.Id, entity.Code, entity.Name, entity.Description, entity.DefaultPolicyId,
            ParseRules(entity.RulesJson), entity.IsActive, entity.CreatedBy, entity.UpdatedAtUtc);
    }

    public async Task<bool> DeleteRoutingFormAsync(long id, CancellationToken ct = default)
    {
        var form = await db.RoutingForms.FirstOrDefaultAsync(f => f.Id == id, ct);
        if (form == null) return false;
        db.RoutingForms.Remove(form);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<EvaluateRoutingResult> EvaluateRoutingFormAsync(long id, EvaluateRoutingRequest req, string actor, CancellationToken ct = default)
    {
        var form = await db.RoutingForms.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct)
            ?? throw new KeyNotFoundException($"Không tìm thấy biểu mẫu định tuyến #{id}.");

        CrdMemberEntity? member = null;
        if (!string.IsNullOrWhiteSpace(req.MemberNo))
        {
            member = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo == req.MemberNo.Trim(), ct);
        }

        var cardType = (req.CardTypeUse ?? member?.CardTypeUse ?? "I").Trim().ToUpperInvariant();
        var points = req.PointAvail ?? member?.PointAvail ?? 0;
        var purchaseType = (req.PurchaseType ?? member?.PurchaseType ?? "").Trim().ToUpperInvariant();
        var dealerCode = (req.DealerCode ?? member?.DLCodeRegis ?? "").Trim().ToUpperInvariant();
        var issueCat = (req.IssueCategory ?? "").Trim().ToUpperInvariant();

        var rules = ParseRules(form.RulesJson);
        RoutingRuleSpec? matched = null;
        foreach (var rule in rules)
        {
            if (rule.CardTypes is { Count: > 0 } && !rule.CardTypes.Any(c => string.Equals(c.Trim(), cardType, StringComparison.OrdinalIgnoreCase)))
                continue;
            if (rule.MinPoints.HasValue && points < rule.MinPoints.Value)
                continue;
            if (rule.PurchaseTypes is { Count: > 0 } && !string.IsNullOrEmpty(purchaseType)
                && !rule.PurchaseTypes.Any(p => string.Equals(p.Trim(), purchaseType, StringComparison.OrdinalIgnoreCase)))
                continue;
            if (rule.DealerCodes is { Count: > 0 } && !string.IsNullOrEmpty(dealerCode)
                && !rule.DealerCodes.Any(d => string.Equals(d.Trim(), dealerCode, StringComparison.OrdinalIgnoreCase)))
                continue;
            if (!string.IsNullOrWhiteSpace(rule.IssueCategory) && !string.IsNullOrWhiteSpace(issueCat)
                && !string.Equals(rule.IssueCategory.Trim(), issueCat, StringComparison.OrdinalIgnoreCase))
                continue;

            matched = rule;
            break;
        }

        var qualTier = matched?.QualificationTier ?? (cardType is "P" or "G" ? "VIP_TIER" : "STANDARD");
        var priority = matched?.Priority ?? (cardType is "P" or "G" ? "HIGH" : "NORMAL");
        var targetPolicyId = matched?.TargetPolicyId is > 0 ? matched.TargetPolicyId.Value : form.DefaultPolicyId;
        var ruleName = matched?.RuleName ?? "Quy tắc mặc định";

        RoundRobinAssignResult? assignment = null;
        if (req.AutoAssign)
        {
            assignment = await AssignNextRoundRobinAsync(new RoundRobinNextRequest
            {
                PolicyId = targetPolicyId,
                FormId = form.Id,
                MemberNo = member?.MemberNo ?? req.MemberNo,
                MemberName = member?.MemberName ?? req.MemberName ?? "Khách hàng tiềm năng",
                PhoneNo = member?.PhoneNo ?? req.PhoneNo,
                CardTypeUse = cardType,
                QualificationTier = qualTier,
                Priority = priority,
                Reason = $"Định tuyến từ {form.Code}: {ruleName}"
            }, actor, ct);
        }

        return new EvaluateRoutingResult(
            Success: true,
            FormId: form.Id,
            FormName: form.Name,
            MatchedRuleName: ruleName,
            QualificationTier: qualTier,
            Priority: priority,
            TargetPolicyId: targetPolicyId,
            Assignment: assignment);
    }

    public async Task<List<AssignmentPolicyDto>> GetAssignmentPoliciesAsync(CancellationToken ct = default)
    {
        var policies = await db.AssignmentPolicies.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);
        var advisors = await db.AssignmentAdvisors.AsNoTracking().OrderByDescending(a => a.Weight).ThenBy(a => a.Id).ToListAsync(ct);
        var byPolicy = advisors.GroupBy(a => a.PolicyId).ToDictionary(g => g.Key, g => g.ToList());

        return policies.Select(p => new AssignmentPolicyDto(
            p.Id, p.Code, p.Name, p.Strategy, p.Description, p.IsActive,
            byPolicy.TryGetValue(p.Id, out var list) ? list : [])).ToList();
    }

    public async Task<AssignmentPolicyDto> SaveAssignmentPolicyAsync(SaveAssignmentPolicyRequest req, CancellationToken ct = default)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Name))
            throw new ArgumentException("Tên chính sách phân công không được để trống.");

        var now = NowUtc();
        AssignmentPolicy entity;
        if (req.Id.HasValue && req.Id.Value > 0)
        {
            entity = await db.AssignmentPolicies.FirstOrDefaultAsync(p => p.Id == req.Id.Value, ct)
                ?? throw new KeyNotFoundException($"Không tìm thấy chính sách #{req.Id}.");
        }
        else
        {
            entity = new AssignmentPolicy
            {
                Code = string.IsNullOrWhiteSpace(req.Code) ? $"POL-{DateTime.UtcNow:yyyyMMddHHmmss}" : req.Code.Trim().ToUpperInvariant(),
                CreatedAtUtc = now
            };
            db.AssignmentPolicies.Add(entity);
        }

        if (!string.IsNullOrWhiteSpace(req.Code)) entity.Code = req.Code.Trim().ToUpperInvariant();
        entity.Name = req.Name.Trim();
        entity.Strategy = string.IsNullOrWhiteSpace(req.Strategy) ? "WEIGHTED_ROUND_ROBIN" : req.Strategy.Trim().ToUpperInvariant();
        entity.Description = req.Description?.Trim();
        entity.IsActive = req.IsActive;
        entity.UpdatedAtUtc = now;

        await db.SaveChangesAsync(ct);

        if (req.Advisors != null)
        {
            var existing = await db.AssignmentAdvisors.Where(a => a.PolicyId == entity.Id).ToListAsync(ct);
            db.AssignmentAdvisors.RemoveRange(existing);
            foreach (var adv in req.Advisors.Where(x => !string.IsNullOrWhiteSpace(x.UserCode)))
            {
                db.AssignmentAdvisors.Add(new AssignmentAdvisor
                {
                    OrgID = entity.OrgID,
                    PolicyId = entity.Id,
                    UserCode = adv.UserCode.Trim(),
                    DisplayName = string.IsNullOrWhiteSpace(adv.DisplayName) ? adv.UserCode.Trim() : adv.DisplayName.Trim(),
                    Department = string.IsNullOrWhiteSpace(adv.Department) ? "CSKH 3S" : adv.Department.Trim(),
                    TierSpecialty = string.IsNullOrWhiteSpace(adv.TierSpecialty) ? "P,G,S,N,I" : adv.TierSpecialty.Trim().ToUpperInvariant(),
                    DealerCode = string.IsNullOrWhiteSpace(adv.DealerCode) ? "HTV" : adv.DealerCode.Trim().ToUpperInvariant(),
                    Weight = Math.Max(1, adv.Weight),
                    MaxActiveLoad = Math.Max(1, adv.MaxActiveLoad),
                    IsAvailable = adv.IsAvailable,
                    CurrentCount = 0,
                    CurrentWeight = 0
                });
            }
            await db.SaveChangesAsync(ct);
        }

        var advList = await db.AssignmentAdvisors.AsNoTracking()
            .Where(a => a.PolicyId == entity.Id)
            .OrderByDescending(a => a.Weight).ThenBy(a => a.Id)
            .ToListAsync(ct);

        return new AssignmentPolicyDto(entity.Id, entity.Code, entity.Name, entity.Strategy, entity.Description, entity.IsActive, advList);
    }

    public async Task<RoundRobinAssignResult> AssignNextRoundRobinAsync(RoundRobinNextRequest req, string actor, CancellationToken ct = default)
    {
        var now = NowUtc();
        AssignmentPolicy? policy = req.PolicyId is > 0
            ? await db.AssignmentPolicies.AsNoTracking().FirstOrDefaultAsync(p => p.Id == req.PolicyId.Value, ct)
            : await db.AssignmentPolicies.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Id).FirstOrDefaultAsync(ct);

        if (policy == null)
            throw new InvalidOperationException("Chưa có chính sách phân công Round-Robin hoạt động.");

        await using var tx = db.Database.IsRelational() && db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        try
        {
            var advisors = await db.AssignmentAdvisors
                .Where(a => a.PolicyId == policy.Id && a.IsAvailable && a.CurrentCount < a.MaxActiveLoad)
                .OrderBy(a => a.Id)
                .ToListAsync(ct);

            if (advisors.Count == 0)
            {
                // Fallback to any available advisor in policy regardless of MaxActiveLoad
                advisors = await db.AssignmentAdvisors
                    .Where(a => a.PolicyId == policy.Id && a.IsAvailable)
                    .OrderBy(a => a.Id)
                    .ToListAsync(ct);
            }

            if (advisors.Count == 0)
                throw new InvalidOperationException($"Chính sách '{policy.Name}' không có cố vấn nào đang sẵn sàng.");

            // Smooth Weighted Round-Robin (SWRR)
            var totalWeight = advisors.Sum(a => Math.Max(1, a.Weight));
            foreach (var a in advisors)
            {
                a.CurrentWeight += Math.Max(1, a.Weight);
            }

            var selected = advisors
                .OrderByDescending(a => a.CurrentWeight)
                .ThenBy(a => a.CurrentCount)
                .ThenBy(a => a.Id)
                .First();

            selected.CurrentWeight -= totalWeight;
            selected.CurrentCount += 1;
            selected.LastAssignedAtUtc = now;

            CrdMemberEntity? member = null;
            if (!string.IsNullOrWhiteSpace(req.MemberNo))
            {
                member = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo == req.MemberNo.Trim(), ct);
            }

            var qItem = new AssignmentQueueItem
            {
                OrgID = policy.OrgID,
                TicketCode = $"ASG-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}",
                PolicyId = policy.Id,
                FormId = req.FormId,
                MemberNo = member?.MemberNo ?? req.MemberNo ?? "",
                MemberName = member?.MemberName ?? req.MemberName ?? "Khách hàng",
                PhoneNo = member?.PhoneNo ?? req.PhoneNo,
                CardTypeUse = (req.CardTypeUse ?? member?.CardTypeUse ?? "I").ToUpperInvariant(),
                QualificationTier = string.IsNullOrWhiteSpace(req.QualificationTier) ? "STANDARD" : req.QualificationTier.Trim().ToUpperInvariant(),
                Priority = string.IsNullOrWhiteSpace(req.Priority) ? "NORMAL" : req.Priority.Trim().ToUpperInvariant(),
                AdvisorUserCode = selected.UserCode,
                AdvisorName = selected.DisplayName,
                Reason = string.IsNullOrWhiteSpace(req.Reason) ? $"Phân công tự động theo {policy.Name}" : req.Reason.Trim(),
                Status = "ASSIGNED",
                ScheduledAtUtc = req.ScheduledAtUtc ?? DateTime.UtcNow.AddHours(2).ToString("yyyy-MM-dd HH:mm:ss"),
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            db.AssignmentQueueItems.Add(qItem);

            // Sync owner to Mst_Customer if linked
            if (member != null && !string.IsNullOrWhiteSpace(member.CustomerCode))
            {
                var cust = await db.MstCustomers.FirstOrDefaultAsync(c => c.CustomerCode == member.CustomerCode, ct);
                if (cust != null)
                {
                    cust.UserCodeOwner = selected.UserCode;
                    cust.LUDTimeUTC = now;
                    cust.LUBy = actor;
                }
            }

            await db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);

            return new RoundRobinAssignResult(
                Success: true,
                Message: $"Đã phân công {selected.DisplayName} ({selected.UserCode}) cho hồ sơ {qItem.MemberName}.",
                PolicyId: policy.Id,
                PolicyName: policy.Name,
                AdvisorUserCode: selected.UserCode,
                AdvisorName: selected.DisplayName,
                AdvisorWeight: selected.Weight,
                AdvisorAssignedCount: selected.CurrentCount,
                QueueItem: qItem);
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<List<AssignmentQueueItem>> GetAssignmentQueueAsync(string? status, CancellationToken ct = default)
    {
        var q = db.AssignmentQueueItems.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            q = q.Where(x => x.Status == st);
        }
        return await q.OrderByDescending(x => x.Id).Take(100).ToListAsync(ct);
    }

    public async Task<ReengagementOverviewDto> GetReengagementQueueAsync(string? kind, string? status, CancellationToken ct = default)
    {
        var all = await db.ReengagementSequences.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync(ct);
        var filtered = all.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(kind))
            filtered = filtered.Where(x => string.Equals(x.Kind, kind.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status))
            filtered = filtered.Where(x => string.Equals(x.Status, status.Trim(), StringComparison.OrdinalIgnoreCase));

        return new ReengagementOverviewDto(
            TotalCount: all.Count,
            ScheduledCount: all.Count(x => x.Status == "SCHEDULED"),
            NoShowRecoveryCount: all.Count(x => x.Kind == "BOOKING_NOSHOW" && x.Status is "NOSHOW" or "RECOVERY_QUEUED" or "REENGAGED"),
            ExpiredVoucherCount: all.Count(x => x.Kind == "EXPIRED_VOUCHER"),
            IdleMemberCount: all.Count(x => x.Kind == "IDLE_MEMBER"),
            RecoveredCount: all.Count(x => x.Status == "RECOVERED"),
            Items: filtered.ToList());
    }

    public async Task<ReengagementSequence> CreateBookingAsync(CreateBookingRequest req, string actor, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.MemberNo))
            throw new ArgumentException("Cần chọn mã hội viên để đặt lịch.");

        var member = await db.CrdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNo == req.MemberNo.Trim(), ct)
            ?? throw new KeyNotFoundException($"Không tìm thấy hội viên '{req.MemberNo}'.");

        var now = NowUtc();
        var item = new ReengagementSequence
        {
            OrgID = member.OrgID,
            Code = $"BK-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
            Kind = "BOOKING_NOSHOW",
            MemberNo = member.MemberNo,
            MemberName = member.MemberName,
            PhoneNo = member.PhoneNo,
            CardTypeUse = member.CardTypeUse,
            ReferenceCode = string.IsNullOrWhiteSpace(req.ReferenceCode) ? $"APPT-{DateTime.UtcNow:HHmmss}" : req.ReferenceCode.Trim(),
            DealerCode = string.IsNullOrWhiteSpace(req.DealerCode) ? member.DLCodeRegis : req.DealerCode.Trim(),
            ScheduledAtUtc = req.ScheduledAtUtc ?? DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd HH:mm:ss"),
            Status = "SCHEDULED",
            RecoveryStep = 0,
            RecoveryChannel = "ZALO_OA",
            BonusPointsOffered = 0,
            Notes = string.IsNullOrWhiteSpace(req.Notes) ? "Lịch hẹn dịch vụ 3S" : req.Notes.Trim(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.ReengagementSequences.Add(item);
        await db.SaveChangesAsync(ct);
        return item;
    }

    public async Task<NoShowRecoveryResult> MarkBookingNoShowAsync(long id, MarkNoShowRequest? req, string actor, CancellationToken ct = default)
    {
        var item = await db.ReengagementSequences.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new KeyNotFoundException($"Không tìm thấy lịch hẹn / hồ sơ phục hồi #{id}.");

        var now = NowUtc();
        item.Kind = "BOOKING_NOSHOW";
        item.Status = "RECOVERY_QUEUED";
        item.RecoveryStep = Math.Max(1, item.RecoveryStep);
        item.RecoveryChannel = string.IsNullOrWhiteSpace(req?.RecoveryChannel) ? "ZALO_OA" : req!.RecoveryChannel!.Trim().ToUpperInvariant();
        item.BonusPointsOffered = req?.BonusPointsOffered is > 0 ? req.BonusPointsOffered.Value : (item.BonusPointsOffered > 0 ? item.BonusPointsOffered : 200);
        item.LastAttemptAtUtc = now;
        item.NextActionAtUtc = DateTime.UtcNow.AddHours(4).ToString("yyyy-MM-dd HH:mm:ss");
        item.UpdatedAtUtc = now;
        var reasonText = string.IsNullOrWhiteSpace(req?.Reason) ? "Khách vắng mặt theo lịch hẹn (No-Show)" : req!.Reason!.Trim();
        item.Notes = $"{reasonText} · Tự động kích hoạt chuỗi phục hồi bước {item.RecoveryStep} (tặng {item.BonusPointsOffered:N0} điểm tái hẹn).";

        RoundRobinAssignResult? autoAssign = null;
        if (string.IsNullOrWhiteSpace(item.AssignedAdvisor))
        {
            var hasPolicy = await db.AssignmentPolicies.AsNoTracking().AnyAsync(p => p.IsActive, ct);
            if (hasPolicy)
            {
                autoAssign = await AssignNextRoundRobinAsync(new RoundRobinNextRequest
                {
                    MemberNo = item.MemberNo,
                    MemberName = item.MemberName,
                    PhoneNo = item.PhoneNo,
                    CardTypeUse = item.CardTypeUse,
                    QualificationTier = "NOSHOW_RECOVERY",
                    Priority = "HIGH",
                    Reason = $"Phục hồi No-Show {item.Code} ({item.ReferenceCode})"
                }, actor, ct);
                item.AssignedAdvisor = autoAssign.AdvisorUserCode;
            }
        }

        await db.SaveChangesAsync(ct);

        return new NoShowRecoveryResult(
            Success: true,
            Message: $"Đã đánh dấu No-Show cho {item.MemberName} ({item.Code}) và đưa vào hàng đợi tự động phục hồi (bước {item.RecoveryStep}).",
            Sequence: item,
            AutoAssignment: autoAssign);
    }

    public async Task<ReengagementScanResult> ScanAndTriggerReengagementAsync(string actor, CancellationToken ct = default)
    {
        var now = NowUtc();
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var soon = DateTime.UtcNow.AddDays(14).ToString("yyyy-MM-dd");
        var idleCutoff = DateTime.UtcNow.AddDays(-60).ToString("yyyy-MM-dd");

        var existingRefs = (await db.ReengagementSequences.AsNoTracking()
                .Where(x => x.Status != "CLOSED" && x.Status != "RECOVERED")
                .Select(x => new { x.Kind, x.MemberNo, x.ReferenceCode })
                .ToListAsync(ct))
            .Select(x => $"{x.Kind}|{x.MemberNo}|{x.ReferenceCode}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var members = (await db.CrdMembers.AsNoTracking()
                .Where(m => m.MemberStatus == LoyaltyConst.MemberStatus.Approve)
                .ToListAsync(ct))
            .ToDictionary(m => m.MemberNo, StringComparer.OrdinalIgnoreCase);

        // 1. Scan expired / soon-to-expire vouchers
        int vcCreated = 0;
        var vouchers = await db.CrdMemberVouchers.AsNoTracking()
            .Where(v => (v.PointVCRemain ?? 0) > 0 && v.PointExpireDate != null)
            .ToListAsync(ct);

        foreach (var v in vouchers)
        {
            if (string.CompareOrdinal(v.PointExpireDate, soon) > 0) continue;
            var key = $"EXPIRED_VOUCHER|{v.MemberNo}|{v.VoucherNo}";
            if (existingRefs.Contains(key)) continue;
            members.TryGetValue(v.MemberNo, out var m);

            var isExpired = string.CompareOrdinal(v.PointExpireDate, today) < 0;
            db.ReengagementSequences.Add(new ReengagementSequence
            {
                OrgID = m?.OrgID ?? "3253935000",
                Code = $"RE-VC-{DateTime.UtcNow:MMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
                Kind = "EXPIRED_VOUCHER",
                MemberNo = v.MemberNo,
                MemberName = m?.MemberName ?? v.MemberNo,
                PhoneNo = m?.PhoneNo,
                CardTypeUse = m?.CardTypeUse ?? "I",
                ReferenceCode = v.VoucherNo,
                DealerCode = m?.DLCodeRegis ?? "DL001",
                ScheduledAtUtc = v.PointExpireDate,
                Status = "RECOVERY_QUEUED",
                RecoveryStep = 1,
                RecoveryChannel = isExpired ? "CALL_ADVISOR" : "ZALO_OA",
                BonusPointsOffered = 150,
                NextActionAtUtc = DateTime.UtcNow.AddHours(6).ToString("yyyy-MM-dd HH:mm:ss"),
                Notes = isExpired
                    ? $"Voucher {v.VoucherNo} ({v.PointVCRemain:N0}đ) đã hết hạn {v.PointExpireDate} — ưu đãi gia hạn & mời đặt lịch."
                    : $"Voucher {v.VoucherNo} ({v.PointVCRemain:N0}đ) sắp hết hạn {v.PointExpireDate} — nhắc sử dụng tại xưởng 3S.",
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
            existingRefs.Add(key);
            vcCreated++;
        }

        // 2. Scan idle members (low visit count or older registration without recent RO)
        int idleCreated = 0;
        var recentRoMembers = (await db.CrdDealSerRos.AsNoTracking()
                .Where(r => string.Compare(r.CreateDTimeUTC, idleCutoff) >= 0)
                .Select(r => r.MemberNo)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var m in members.Values.Where(m => !recentRoMembers.Contains(m.MemberNo) && (m.QtyVisitTotal ?? 0) <= 2))
        {
            var key = $"IDLE_MEMBER|{m.MemberNo}|{m.MemberNo}";
            if (existingRefs.Contains(key)) continue;

            db.ReengagementSequences.Add(new ReengagementSequence
            {
                OrgID = m.OrgID,
                Code = $"RE-ID-{DateTime.UtcNow:MMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
                Kind = "IDLE_MEMBER",
                MemberNo = m.MemberNo,
                MemberName = m.MemberName,
                PhoneNo = m.PhoneNo,
                CardTypeUse = m.CardTypeUse,
                ReferenceCode = m.MemberNo,
                DealerCode = m.DLCodeRegis,
                ScheduledAtUtc = m.MemberActiveDate ?? m.RegistrationDate,
                Status = "RECOVERY_QUEUED",
                RecoveryStep = 1,
                RecoveryChannel = "SMS",
                BonusPointsOffered = 100,
                NextActionAtUtc = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd HH:mm:ss"),
                Notes = $"Hội viên hạng {m.CardTypeUse} ít tương tác ({m.QtyVisitTotal ?? 0} lượt) — gửi ưu đãi kiểm tra xe miễn phí + 100 điểm.",
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
            existingRefs.Add(key);
            idleCreated++;
            if (idleCreated >= 5) break;
        }

        // 3. Escalate pending NOSHOW items into RECOVERY_QUEUED
        var rawNoShows = await db.ReengagementSequences
            .Where(x => x.Kind == "BOOKING_NOSHOW" && x.Status == "NOSHOW")
            .ToListAsync(ct);
        foreach (var ns in rawNoShows)
        {
            ns.Status = "RECOVERY_QUEUED";
            ns.RecoveryStep = Math.Max(1, ns.RecoveryStep);
            ns.UpdatedAtUtc = now;
        }

        await db.SaveChangesAsync(ct);
        return new ReengagementScanResult(
            Success: true,
            CreatedExpiredVoucherCount: vcCreated,
            CreatedIdleMemberCount: idleCreated,
            EscalatedNoShowCount: rawNoShows.Count,
            Message: $"Đã quét tự động: +{vcCreated} voucher hết hạn/sắp hết hạn, +{idleCreated} hội viên ít tương tác, {rawNoShows.Count} No-Show chuyển phục hồi.");
    }

    public async Task<ReengagementSequence> AdvanceReengagementAsync(long id, AdvanceReengagementRequest? req, string actor, CancellationToken ct = default)
    {
        var item = await db.ReengagementSequences.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new KeyNotFoundException($"Không tìm thấy mục tái tương tác #{id}.");

        var now = NowUtc();
        var nextStatus = req?.TargetStatus?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(nextStatus))
        {
            item.Status = nextStatus;
        }
        else if (item.RecoveryStep < 3)
        {
            item.RecoveryStep += 1;
            item.Status = "REENGAGED";
            item.RecoveryChannel = item.RecoveryStep switch
            {
                2 => "SMS",
                3 => "CALL_ADVISOR",
                _ => "ZALO_OA"
            };
        }
        else
        {
            item.Status = "RECOVERED";
        }

        if (req?.AwardBonusPoints == true && item.BonusPointsOffered > 0 && !string.IsNullOrWhiteSpace(item.MemberNo))
        {
            var member = await db.CrdMembers.FirstOrDefaultAsync(m => m.MemberNo == item.MemberNo, ct);
            if (member != null)
            {
                member.PointTotal = (member.PointTotal ?? 0) + item.BonusPointsOffered;
                member.PointAvail = (member.PointAvail ?? 0) + item.BonusPointsOffered;
                member.LUDTimeUTC = now;
                member.LUBy = actor;
                var card = await db.CrdCards.FirstOrDefaultAsync(c => c.MemberNo == member.MemberNo && c.CardStatus == LoyaltyConst.CardStatus.Approve, ct);
                if (card != null)
                {
                    card.PointTotal = (card.PointTotal ?? 0) + item.BonusPointsOffered;
                    card.PointAvail = (card.PointAvail ?? 0) + item.BonusPointsOffered;
                }
                db.CrdCardTransactions.Add(new CrdCardTransactionEntity
                {
                    RefNo = $"REENG-{item.Code}-{item.RecoveryStep}",
                    ProjectCode = "LOYALTY",
                    NetworkID = member.NetworkID,
                    OrgID = member.OrgID,
                    DLCode = member.DLCodeRegis,
                    MemberNo = member.MemberNo,
                    CardNo = card?.CardNo ?? $"{member.MemberNo}-01",
                    CardSourceCode = member.CardSourceCode ?? "NEW",
                    CardTypeUse = member.CardTypeUse,
                    CardTypeInit = member.CardTypeInit,
                    DealPointType = LoyaltyConst.DealPointType.PointIncrease,
                    EffDateStart = member.EffDateStart ?? DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    EffDateEnd = member.EffDateEnd ?? DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd"),
                    PointChTotal = item.BonusPointsOffered,
                    PointRef = item.BonusPointsOffered,
                    FlagViewUI = "1",
                    FlagPoint = "1",
                    FunctionName = "Reengagement_Bonus",
                    FunctionActionType = "RECOVERY",
                    FunctionRemark = $"Tặng điểm phục hồi ({item.Kind}): {item.Code}",
                    CreateDTimeUTC = now,
                    CreateBy = actor,
                    LUDTimeUTC = now,
                    LUBy = actor
                });
            }
        }

        item.LastAttemptAtUtc = now;
        item.NextActionAtUtc = item.Status is "RECOVERED" or "CLOSED" ? null : DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd HH:mm:ss");
        if (!string.IsNullOrWhiteSpace(req?.Notes))
            item.Notes = req.Notes.Trim();
        item.UpdatedAtUtc = now;

        await db.SaveChangesAsync(ct);
        return item;
    }
}
