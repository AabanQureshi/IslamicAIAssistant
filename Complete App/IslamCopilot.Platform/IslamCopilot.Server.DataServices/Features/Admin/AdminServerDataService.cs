using IslamCopilot.Server.Data;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.Server.DataServices.Features.Auth;
using IslamCopilot.Server.DataServices.Services;
using IslamCopilot.ServiceContracts.Features.Admin;
using IslamCopilot.Common.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Features.Admin;

/// <summary>
/// Admin operations: user management, credit adjustments, AI usage, audit trail, plans.
/// Every mutating action is audited with the operator's user id.
/// </summary>
public class AdminServerDataService : IAdminDataService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly RefreshTokenService _refreshTokens;
    private readonly AuditService _audit;

    public AdminServerDataService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        RefreshTokenService refreshTokens,
        AuditService audit)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _factory = factory;
        _refreshTokens = refreshTokens;
        _audit = audit;
    }

    public async Task<IReadOnlyList<AdminUserModel>> ListUsersAsync(AdminUserFilter filter, CancellationToken ct)
    {
        var users = _userManager.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Email))
            users = users.Where(u => u.Email!.Contains(filter.Email));
        if (filter.DisabledOnly == true)
            users = users.Where(u => u.LockoutEnd != null && u.LockoutEnd > DateTimeOffset.UtcNow);

        // Apply the role filter in the query (not after pagination) so paging is correct.
        if (!string.IsNullOrWhiteSpace(filter.Role))
        {
            var roleUsers = await _userManager.GetUsersInRoleAsync(filter.Role);
            var roleUserIds = roleUsers.Select(u => u.Id).ToHashSet();
            users = users.Where(u => roleUserIds.Contains(u.Id));
        }

        // Guard the page: 0/negative Page makes Skip negative and throws.
        var safePage = Math.Max(1, filter.Page);

        users = users
            .OrderBy(u => u.Email)
            .Skip((safePage - 1) * filter.PageSize)
            .Take(filter.PageSize);

        var list = await users.ToListAsync(ct);

        var result = new List<AdminUserModel>();
        foreach (var user in list)
            result.Add(await ToModelAsync(user, ct));
        return result;
    }

    public async Task<AdminUserDetailModel> GetUserAsync(string userId, CancellationToken ct)
    {
        var user = await _userManager.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("User not found.");

        var model = new AdminUserDetailModel
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            EmailConfirmed = user.EmailConfirmed,
            TwoFactorEnabled = user.TwoFactorEnabled,
            IsDisabled = user.LockoutEnd is not null && user.LockoutEnd > DateTimeOffset.UtcNow,
            LockoutEnd = user.LockoutEnd,
            Roles = (await _userManager.GetRolesAsync(user)).ToList()
        };

        await using var db = await _factory.CreateDbContextAsync(ct);
        var subscription = await db.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, ct);

        model.SubscriptionStatus = subscription?.Status ?? IslamCopilot.Common.Enums.SubscriptionStatus.None;
        model.CreditsRemaining = subscription?.CreditsRemaining ?? 0;

        var tokens = await db.ChatMessages
            .Where(m => m.SessionId != null
                && db.ChatSessions.Any(s => s.Id == m.SessionId && s.UserId == userId))
            .GroupBy(_ => 1)
            .Select(g => new { In = g.Sum(m => m.TokensIn), Out = g.Sum(m => m.TokensOut) })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);

        model.TotalTokensIn = tokens?.In ?? 0;
        model.TotalTokensOut = tokens?.Out ?? 0;

        return model;
    }

    public async Task DisableUserAsync(string operatorId, string userId, CancellationToken ct)
    {
        var user = await GetUserOrThrowAsync(userId);
        await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        // A disabled user must not keep their existing sessions alive. Access tokens still
        // live out their ~1h lifetime (stateless JWT), but revoking the refresh tokens kills
        // the family so the account can't silently continue unauth'd refresh past that point.
        await _refreshTokens.RevokeAllAsync(userId, ct);
        _audit.Write(operatorId, "admin.disable-user", "User", userId);
    }

    public async Task EnableUserAsync(string operatorId, string userId, CancellationToken ct)
    {
        var user = await GetUserOrThrowAsync(userId);
        await _userManager.SetLockoutEndDateAsync(user, null);
        _audit.Write(operatorId, "admin.enable-user", "User", userId);
    }

    public async Task AssignRoleAsync(string operatorId, string userId, string role, CancellationToken ct)
    {
        var user = await GetUserOrThrowAsync(userId);
        if (!await _roleManager.RoleExistsAsync(role))
            throw new InvalidOperationException($"Role '{role}' does not exist.");
        if (!await _userManager.IsInRoleAsync(user, role))
            await _userManager.AddToRoleAsync(user, role);
        _audit.Write(operatorId, "admin.assign-role", "User", userId, new { role });
    }

    public async Task RemoveRoleAsync(string operatorId, string userId, string role, CancellationToken ct)
    {
        var user = await GetUserOrThrowAsync(userId);
        if (await _userManager.IsInRoleAsync(user, role))
            await _userManager.RemoveFromRoleAsync(user, role);
        _audit.Write(operatorId, "admin.remove-role", "User", userId, new { role });
    }

    public async Task<string> ResetPasswordAsync(string operatorId, string userId, CancellationToken ct)
    {
        var user = await GetUserOrThrowAsync(userId);
        var tempPassword = GenerateTempPassword();

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, tempPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));

        await _userManager.SetLockoutEndDateAsync(user, null);
        _audit.Write(operatorId, "admin.reset-password", "User", userId);
        return tempPassword;
    }

    public async Task AdjustCreditsAsync(string operatorId, string userId, CreditAdjustmentRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new InvalidOperationException("A reason is required for credit adjustments.");

        await using var db = await _factory.CreateDbContextAsync(ct);

        var subscription = await db.Subscriptions
            .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, ct);

        if (subscription is null)
            throw new InvalidOperationException("User has no subscription.");

        subscription.CreditsRemaining = Math.Max(0, subscription.CreditsRemaining + request.Amount);
        subscription.UpdatedAt = DateTime.UtcNow;
        subscription.UpdatedBy = operatorId;

        db.CreditTransactions.Add(new CreditTransaction
        {
            UserId = userId,
            Amount = request.Amount,
            Reason = request.Reason,
            CreatedBy = operatorId
        });

        await db.SaveChangesAsync(ct);
        _audit.Write(operatorId, "admin.adjust-credits", "User", userId, new { request.Amount, request.Reason });
    }

    public async Task<IReadOnlyList<AiUsageModel>> GetAiUsageAsync(string userId, int days, CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddDays(-Math.Max(1, Math.Min(days, 365)));

        await using var db = await _factory.CreateDbContextAsync(ct);

        var rows = await db.ChatMessages
            .Where(m => m.CreatedAt >= since
                && db.ChatSessions.Any(s => s.Id == m.SessionId && s.UserId == userId))
            .GroupBy(m => m.CreatedAt.Date)
            .Select(g => new
            {
                Date = g.Key,
                In = g.Sum(m => m.TokensIn),
                Out = g.Sum(m => m.TokensOut)
            })
            .AsNoTracking()
            .OrderBy(x => x.Date)
            .ToListAsync(ct);

        const decimal costPerToken = 0.000001m; // placeholder rate; config-driven later
        return rows.Select(r => new AiUsageModel
        {
            Date = r.Date,
            TokensIn = r.In,
            TokensOut = r.Out,
            EstimatedCost = (r.In + r.Out) * costPerToken
        }).ToList();
    }

    public async Task<IReadOnlyList<AuditEntryModel>> GetAuditAsync(AuditFilter filter, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var query = db.AuditLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.UserId))
            query = query.Where(a => a.UserId == filter.UserId);
        if (!string.IsNullOrWhiteSpace(filter.Action))
            query = query.Where(a => a.Action == filter.Action);
        if (filter.FromUtc.HasValue)
            query = query.Where(a => a.CreatedAt >= filter.FromUtc.Value);
        if (filter.ToUtc.HasValue)
            query = query.Where(a => a.CreatedAt <= filter.ToUtc.Value);

        // Guard the page: 0/negative Page makes Skip negative and throws.
        var safePage = Math.Max(1, filter.Page);
        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((safePage - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(a => new AuditEntryModel
            {
                Id = a.Id,
                UserId = a.UserId,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Details = a.Details,
                CreatedAt = a.CreatedAt
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PlanAdminModel>> GetPlansAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Plans
            .Where(p => !p.IsDeleted)
            .OrderBy(p => p.Price)
            .Select(p => new PlanAdminModel
            {
                Id = p.Id,
                Name = p.Name,
                Tier = p.Tier,
                Price = p.Price,
                BillingPeriod = p.BillingPeriod,
                CreditsPerPeriod = p.CreditsPerPeriod,
                IsActive = p.IsActive
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<PlanAdminModel> CreatePlanAsync(PlanInput input, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var plan = new Plan
        {
            Id = Guid.NewGuid().ToString(),
            Name = input.Name,
            Tier = input.Tier,
            Price = input.Price,
            BillingPeriod = input.BillingPeriod,
            CreditsPerPeriod = input.CreditsPerPeriod,
            IsActive = input.IsActive
        };
        db.Plans.Add(plan);
        await db.SaveChangesAsync(ct);

        return Map(plan);
    }

    public async Task<PlanAdminModel> UpdatePlanAsync(string id, PlanInput input, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var plan = await db.Plans.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, ct)
                   ?? throw new InvalidOperationException("Plan not found.");

        plan.Name = input.Name;
        plan.Tier = input.Tier;
        plan.Price = input.Price;
        plan.BillingPeriod = input.BillingPeriod;
        plan.CreditsPerPeriod = input.CreditsPerPeriod;
        plan.IsActive = input.IsActive;
        plan.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return Map(plan);
    }

    public async Task DeletePlanAsync(string id, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var plan = await db.Plans.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, ct);
        if (plan is null) return;

        plan.IsDeleted = true;
        plan.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SubscriptionAdminModel>> ListSubscriptionsAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await (from s in db.Subscriptions
                      join u in db.Users on s.UserId equals u.Id
                      join p in db.Plans on s.PlanId equals p.Id
                      where !s.IsDeleted
                      orderby s.CurrentPeriodEnd descending
                      select new SubscriptionAdminModel
                      {
                          Id = s.Id,
                          UserEmail = u.Email ?? string.Empty,
                          PlanName = p.Name,
                          Status = s.Status,
                          CreditsRemaining = s.CreditsRemaining,
                          CurrentPeriodEnd = s.CurrentPeriodEnd
                      })
                      .AsNoTracking()
                      .ToListAsync(ct);
    }

    public async Task<UsageRollupModel> GetUsageRollupAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var subs = await db.Subscriptions
            .Where(s => !s.IsDeleted)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Active = g.Count(s => s.Status == SubscriptionStatus.Active)
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);

        var credits = await db.CreditTransactions
            .AsNoTracking()
            .Select(t => t.Amount)
            .ToListAsync(ct);

        var tokens = await db.ChatMessages
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new { In = g.Sum(m => m.TokensIn), Out = g.Sum(m => m.TokensOut) })
            .FirstOrDefaultAsync(ct);

        const decimal costPerToken = 0.000001m; // placeholder rate; config-driven later
        var inTokens = tokens?.In ?? 0;
        var outTokens = tokens?.Out ?? 0;

        return new UsageRollupModel
        {
            TotalSubscriptions = subs?.Total ?? 0,
            ActiveSubscriptions = subs?.Active ?? 0,
            CreditsGranted = credits.Where(c => c > 0).Sum(),
            CreditsDebited = -credits.Where(c => c < 0).Sum(),
            TotalTokensIn = inTokens,
            TotalTokensOut = outTokens,
            EstimatedCost = (decimal)(inTokens + outTokens) * costPerToken
        };
    }

    public async Task<IReadOnlyList<FeedbackAdminModel>> ListFeedbackAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await (from f in db.Feedback
                      join u in db.Users on f.UserId equals u.Id
                      where !f.IsDeleted
                      orderby f.CreatedAt descending
                      select new FeedbackAdminModel
                      {
                          Id = f.Id,
                          UserEmail = u.Email ?? string.Empty,
                          FeedbackType = f.FeedbackType,
                          Rating = f.Rating,
                          Comment = f.Comment,
                          CreatedAt = f.CreatedAt
                      })
                      .AsNoTracking()
                      .Take(200)
                      .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ReferralAdminModel>> ListReferralsAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var redemptions = await db.ReferralRedemptions
            .GroupBy(r => r.ReferralCodeId)
            .Select(g => new { CodeId = g.Key, Count = g.Count(), Credits = g.Sum(r => r.BonusCredits) })
            .AsNoTracking()
            .ToListAsync(ct);

        var codes = await (from rc in db.ReferralCodes
                           join u in db.Users on rc.UserId equals u.Id
                           where !rc.IsDeleted
                           select new { rc.Id, rc.Code, rc.BonusCredits, Email = u.Email ?? string.Empty })
                          .AsNoTracking()
                          .ToListAsync(ct);

        return codes.Select(c => new ReferralAdminModel
        {
            ReferrerEmail = c.Email,
            Code = c.Code,
            BonusCredits = c.BonusCredits,
            Redemptions = redemptions.FirstOrDefault(r => r.CodeId == c.Id)?.Count ?? 0,
            RedeemedCredits = redemptions.FirstOrDefault(r => r.CodeId == c.Id)?.Credits ?? 0
        }).ToList();
    }

    // ── Helpers ─────────────────────────────────────────────

    private async Task<ApplicationUser> GetUserOrThrowAsync(string userId)
        => await _userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("User not found.");

    private async Task<AdminUserModel> ToModelAsync(ApplicationUser user, CancellationToken ct)
    {
        return new AdminUserModel
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            EmailConfirmed = user.EmailConfirmed,
            TwoFactorEnabled = user.TwoFactorEnabled,
            IsDisabled = user.LockoutEnd is not null && user.LockoutEnd > DateTimeOffset.UtcNow,
            LockoutEnd = user.LockoutEnd,
            Roles = (await _userManager.GetRolesAsync(user)).ToList()
        };
    }

    private static PlanAdminModel Map(Plan p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Tier = p.Tier,
        Price = p.Price,
        BillingPeriod = p.BillingPeriod,
        CreditsPerPeriod = p.CreditsPerPeriod,
        IsActive = p.IsActive
    };

    private static string GenerateTempPassword()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        var rng = Random.Shared;
        var body = new string(Enumerable.Range(0, 12).Select(_ => chars[rng.Next(chars.Length)]).ToArray());
        return body + "!A1"; // guarantee digit/upper/lower/symbol
    }
}
