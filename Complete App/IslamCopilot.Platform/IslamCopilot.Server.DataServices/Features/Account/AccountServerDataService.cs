using IslamCopilot.Server.Data;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.Server.DataServices.Features.Auth;
using IslamCopilot.Server.DataServices.Services;
using IslamCopilot.ServiceContracts.Features.Account;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using System.Text.Json;
using IslamCopilot.Server.DataServices.Services.Email;

namespace IslamCopilot.Server.DataServices.Features.Account;

/// <summary>
/// Self-service account management: profile, email/password change, usage, deletion.
/// </summary>
public class AccountServerDataService : IAccountDataService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly RefreshTokenService _refreshTokens;
    private readonly AuditService _audit;
    private readonly IEmailService _emailService;
    private readonly IOptions<ResendOptions> _resendOptions;
    private readonly IConfiguration _config;

    public AccountServerDataService(
        UserManager<ApplicationUser> userManager,
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        RefreshTokenService refreshTokens,
        AuditService audit,
        IEmailService emailService,
        IOptions<ResendOptions> resendOptions,
        IConfiguration config)
    {
        _userManager = userManager;
        _factory = factory;
        _refreshTokens = refreshTokens;
        _audit = audit;
        _emailService = emailService;
        _resendOptions = resendOptions;
        _config = config;
    }

    public async Task<AccountProfileModel> GetProfileAsync(string userId, CancellationToken ct)
    {
        var user = await GetUserOrThrowAsync(userId);

        await using var db = await _factory.CreateDbContextAsync(ct);
        var subscription = await db.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, ct);

        var since30d = DateTime.UtcNow.AddDays(-30);
        var tokens30d = await db.ChatMessages
            .Where(m => m.CreatedAt >= since30d
                && db.ChatSessions.Any(s => s.Id == m.SessionId && s.UserId == userId))
            .SumAsync(m => m.TokensIn + m.TokensOut, ct);

        return new AccountProfileModel
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            EmailConfirmed = user.EmailConfirmed,
            TwoFactorEnabled = user.TwoFactorEnabled,
            SubscriptionStatus = subscription?.Status ?? IslamCopilot.Common.Enums.SubscriptionStatus.None,
            CreditsRemaining = subscription?.CreditsRemaining ?? 0,
            TokensUsed30d = tokens30d
        };
    }

    public async Task ChangeEmailAsync(string userId, string newEmail, CancellationToken ct)
    {
        var user = await GetUserOrThrowAsync(userId);

        var token = await _userManager.GenerateChangeEmailTokenAsync(user, newEmail);
        var result = await _userManager.ChangeEmailAsync(user, newEmail, token);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));

        await _userManager.SetUserNameAsync(user, newEmail);
        // The new address has NOT been verified. Clearing confirmation is what blocks login
        // (LoginAsync refuses unconfirmed accounts), so we must re-confirm it before the
        // user can sign back in — otherwise the change permanently locks them out.
        await _userManager.SetEmailAsync(user, newEmail);
        await ReconfirmNewEmailAsync(user, ct);
        _audit.Write(userId, "account.change-email", "User", userId);
    }

    public async Task DeleteAccountAsync(string userId, string password, CancellationToken ct)
    {
        var user = await GetUserOrThrowAsync(userId);

        if (!await _userManager.CheckPasswordAsync(user, password))
            throw new InvalidOperationException("Invalid password.");

        await _refreshTokens.RevokeAllAsync(userId, ct);
        await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);

        await using var db = await _factory.CreateDbContextAsync(ct);
        await db.Subscriptions
            .Where(s => s.UserId == userId && !s.IsDeleted)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDeleted, true), ct);

        _audit.Write(userId, "account.delete", "User", userId);
    }

    public async Task<UsageSummaryModel> GetUsageSummaryAsync(string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var subscription = await db.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, ct);

        var tokens = await db.ChatMessages
            .Where(m => db.ChatSessions.Any(s => s.Id == m.SessionId && s.UserId == userId))
            .GroupBy(_ => 1)
            .Select(g => new { In = g.Sum(m => m.TokensIn), Out = g.Sum(m => m.TokensOut) })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);

        var ledger = await db.CreditTransactions
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Take(50)
            .Select(t => new LedgerEntryModel
            {
                Id = t.Id,
                Amount = t.Amount,
                ContextTokens = t.ContextTokens,
                Reason = t.Reason,
                CreatedAt = t.CreatedAt
            })
            .AsNoTracking()
            .ToListAsync(ct);

        return new UsageSummaryModel
        {
            CreditsRemaining = subscription?.CreditsRemaining ?? 0,
            TotalTokensIn = tokens?.In ?? 0,
            TotalTokensOut = tokens?.Out ?? 0,
            Ledger = ledger
        };
    }

    public async Task ChangePasswordAsync(string userId, string currentPassword, string newPassword, CancellationToken ct)
    {
        var user = await GetUserOrThrowAsync(userId);

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));

        await _refreshTokens.RevokeAllAsync(userId, ct);
        _audit.Write(userId, "account.change-password", "User", userId);
    }

    public async Task<UserPreferencesModel> GetPreferencesAsync(string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var prefs = await db.UserPreferences
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

        return prefs is null
            ? new UserPreferencesModel { UserId = userId }
            : new UserPreferencesModel
            {
                UserId = prefs.UserId,
                Languages = Deserialize(prefs.LanguagesJson),
                Interests = Deserialize(prefs.InterestsJson),
                KnowledgeLevel = prefs.KnowledgeLevel,
                HasCompletedOnboarding = prefs.HasCompletedOnboarding
            };
    }

    public async Task<UserPreferencesModel> UpdatePreferencesAsync(string userId, UserPreferencesInput input, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var prefs = await db.UserPreferences
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

        if (prefs is null)
        {
            prefs = new UserPreferences { UserId = userId };
            db.UserPreferences.Add(prefs);
        }

        prefs.LanguagesJson = JsonSerializer.Serialize(input.Languages);
        prefs.InterestsJson = JsonSerializer.Serialize(input.Interests);
        prefs.KnowledgeLevel = input.KnowledgeLevel;
        prefs.HasCompletedOnboarding = input.HasCompletedOnboarding;
        prefs.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        return new UserPreferencesModel
        {
            UserId = prefs.UserId,
            Languages = input.Languages,
            Interests = input.Interests,
            KnowledgeLevel = prefs.KnowledgeLevel,
            HasCompletedOnboarding = prefs.HasCompletedOnboarding
        };
    }

    private static List<string> Deserialize(string json)
    {
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? []; }
        catch { return []; }
    }

    /// <summary>
    /// Sends a fresh verification link to the new address so the email change can be
    /// confirmed. Without it, SetEmailAsync leaves the account unconfirmed and login (which
    /// gates on EmailConfirmed) is permanently blocked — the exact lockout the old code caused.
    /// The link reuses the same /api/auth/confirm endpoint the registration flow uses.
    /// </summary>
    private async Task ReconfirmNewEmailAsync(ApplicationUser user, CancellationToken ct)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var baseUrl = _config["App:BaseUrl"] ?? "http://localhost:5000";
        var link = $"{baseUrl.TrimEnd('/')}/api/auth/confirm?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(token)}";

        await _emailService.SendEmailVerificationAsync(
            user.Email ?? string.Empty,
            EmailPrefix(user),
            link,
            _resendOptions.Value.ExpiryMinutes,
            ct);
    }

    private static string EmailPrefix(ApplicationUser user)
        => user.Email?.Split('@')[0] ?? "there";

    private async Task<ApplicationUser> GetUserOrThrowAsync(string userId)
        => await _userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("User not found.");
}
