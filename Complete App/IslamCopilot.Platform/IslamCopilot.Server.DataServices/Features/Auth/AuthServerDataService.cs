using IslamCopilot.Server.Data;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.Server.DataServices.Features.AI.Chat;
using IslamCopilot.Server.DataServices.Features.Auth.OAuth;
using IslamCopilot.Server.DataServices.Services;
using IslamCopilot.Server.DataServices.Services.Email;
using IslamCopilot.ServiceContracts.Features.Auth;
using IslamCopilot.ServiceContracts.Features.Promotions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using SubscriptionEntity = IslamCopilot.Server.Data.EF.Subscription;

namespace IslamCopilot.Server.DataServices.Features.Auth;

public class AuthServerDataService : IAuthDataService
{
    private const string TwoFactorTicketPurpose = "2fa-ticket";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly RefreshTokenService _refreshTokens;
    private readonly OAuthProviderRegistry _oauth;
    private readonly IEmailSender _email;
    private readonly EmailTemplateService _emailTemplates;
    private readonly IEmailService _emailService;
    private readonly IOptions<ResendOptions> _resendOptions;
    private readonly IPromotionService _promotions;
    private readonly AuditService _audit;
    private readonly ILogger<AuthServerDataService> _logger;
    private readonly IConfiguration _config;

    public AuthServerDataService(
        UserManager<ApplicationUser> userManager,
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        RefreshTokenService refreshTokens,
        OAuthProviderRegistry oauth,
        IEmailSender email,
        EmailTemplateService emailTemplates,
        IEmailService emailService,
        IOptions<ResendOptions> resendOptions,
        IPromotionService promotions,
        AuditService audit,
        ILogger<AuthServerDataService> logger,
        IConfiguration config)
    {
        _userManager = userManager;
        _factory = factory;
        _refreshTokens = refreshTokens;
        _oauth = oauth;
        _email = email;
        _emailTemplates = emailTemplates;
        _emailService = emailService;
        _resendOptions = resendOptions;
        _promotions = promotions;
        _audit = audit;
        _logger = logger;
        _config = config;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser { UserName = request.Email, Email = request.Email };
        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));

        await SeedSubscriptionAsync(user.Id, cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.ReferralCode))
            await ApplyReferralAsync(user.Id, request.ReferralCode!, cancellationToken);

        // New-user promo campaigns (credit grants, etc.).
        await _promotions.ApplyToUserAsync(user.Id, isNewUser: true, cancellationToken);

        // Local registrations must confirm their email before a session is issued,
        // so registering with someone else's address yields no usable session.
        return user.EmailConfirmed
            ? await BuildResponseAsync(user, cancellationToken)
            : await RequireEmailConfirmationAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            // No account to lock — never record an access failure for a missing user.
            _audit.Write(request.Email, "auth.login-failed", "User", null);
            throw new InvalidOperationException("Invalid email or password.");
        }

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            // Bad credentials count toward Identity lockout (MaxFailedAccessAttempts).
            await _userManager.AccessFailedAsync(user);
            _audit.Write(user.Id, "auth.login-failed", "User", user.Id);
            throw new InvalidOperationException("Invalid email or password.");
        }

        // Enforce lockout/disable manually — CheckPasswordAsync does NOT check it.
        if (await _userManager.IsLockedOutAsync(user))
        {
            _audit.Write(user.Id, "auth.login-locked", "User", user.Id);
            throw new InvalidOperationException("Account is locked. Contact support.");
        }

        // Unconfirmed accounts must verify their email before signing in.
        if (!user.EmailConfirmed)
        {
            _audit.Write(user.Id, "auth.login-unconfirmed", "User", user.Id);
            throw new InvalidOperationException("Email is not confirmed. Check your inbox for the confirmation link.");
        }

        // Successful password login resets the lockout counter.
        await _userManager.ResetAccessFailedCountAsync(user);
        _audit.Write(user.Id, "auth.login", "User", user.Id);
        return await BuildResponseAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> ExternalLoginAsync(ExternalLoginRequest request, CancellationToken cancellationToken)
    {
        var provider = _oauth.Get(request.Provider);
        var info = await provider.ValidateIdTokenAsync(request.IdToken, cancellationToken);

        var user = await _userManager.FindByLoginAsync(info.Provider, info.ProviderKey);

        if (user is null)
        {
            // No account linked to this provider identity — match by email, else create.
            user = string.IsNullOrWhiteSpace(info.Email)
                ? null
                : await _userManager.FindByEmailAsync(info.Email);

            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = info.Email,
                    Email = info.Email,
                    EmailConfirmed = true // provider already verified the address
                };
                var create = await _userManager.CreateAsync(user);
                if (!create.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", create.Errors.Select(e => e.Description)));

                await SeedSubscriptionAsync(user.Id, cancellationToken);

                if (!string.IsNullOrWhiteSpace(request.ReferralCode))
                    await ApplyReferralAsync(user.Id, request.ReferralCode!, cancellationToken);

                await _promotions.ApplyToUserAsync(user.Id, isNewUser: true, cancellationToken);

                // First-time sign-in via OAuth — welcome once. Non-blocking: a delivery
                // failure must not reject an already-verified provider login.
                try
                {
                    var appUrl = (_config["App:BaseUrl"] ?? "http://localhost:5000").TrimEnd('/');
                    await _emailService.SendWelcomeAsync(user.Email ?? string.Empty, EmailPrefix(user), appUrl, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send welcome email to {Email}.", user.Email);
                }
            }

            var link = await _userManager.AddLoginAsync(user, new UserLoginInfo(info.Provider, info.ProviderKey, info.Provider));
            if (!link.Succeeded)
                throw new InvalidOperationException("Could not link external login to account.");

            // A merge into a local account that was never email-confirmed must not slip past
            // the confirmation gate and reuse its session. The OAuth provider has already
            // verified the address, so confirming it here is safe — it mirrors how a brand-new
            // OAuth account is created EmailConfirmed=true.
            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                await _userManager.UpdateAsync(user);
            }
        }

        // Disabled/deleted accounts must not sign in via OAuth either.
        if (await _userManager.IsLockedOutAsync(user))
            throw new InvalidOperationException("Account is locked. Contact support.");

        // Email 2FA (Phase 5) will gate here when the account has it enabled.
        return await BuildResponseAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        var user = await GetUserFromRefreshAsync(request.RefreshToken, cancellationToken);
        var newRefresh = await _refreshTokens.RotateAsync(request.RefreshToken, user.Id, cancellationToken);
        if (newRefresh is null)
            throw new InvalidOperationException("Invalid or revoked refresh token.");

        return new AuthResponse
        {
            AccessToken = await GenerateAccessTokenAsync(user),
            RefreshToken = newRefresh,
            UserId = user.Id,
            Email = user.Email ?? string.Empty
        };
    }

    public async Task<AuthResponse> VerifyTwoFactorAsync(TwoFactorVerifyRequest request, CancellationToken cancellationToken)
    {
        var principal = ReadTwoFactorTicket(request.Ticket);
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? throw new InvalidOperationException("Invalid or expired 2FA ticket.");

        var user = await _userManager.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("User not found.");

        var valid = await _userManager.VerifyTwoFactorTokenAsync(user, TwoFactorProvider, request.Code);
        if (!valid)
            throw new InvalidOperationException("Invalid verification code.");

        var refreshToken = await _refreshTokens.IssueAsync(user.Id, cancellationToken);
        return new AuthResponse
        {
            AccessToken = await GenerateAccessTokenAsync(user),
            RefreshToken = refreshToken,
            UserId = user.Id,
            Email = user.Email ?? string.Empty
        };
    }

    public async Task ResendTwoFactorAsync(string ticket, CancellationToken cancellationToken)
    {
        var principal = ReadTwoFactorTicket(ticket);
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? throw new InvalidOperationException("Invalid or expired 2FA ticket.");

        var user = await _userManager.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("User not found.");

        await SendTwoFactorCodeAsync(user, cancellationToken);
    }

    public async Task EnableTwoFactorAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("User not found.");

        await _userManager.SetTwoFactorEnabledAsync(user, true);
        // Invalidate existing sessions so re-login requires the new 2FA.
        await _refreshTokens.RevokeAllAsync(userId, cancellationToken);
        _audit.Write(userId, "auth.2fa-enabled", "User", userId);
    }

    public async Task DisableTwoFactorAsync(string userId, TwoFactorCodeRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("User not found.");

        var valid = await _userManager.VerifyTwoFactorTokenAsync(user, TwoFactorProvider, request.Code);
        if (!valid)
            throw new InvalidOperationException("Invalid verification code.");

        await _userManager.SetTwoFactorEnabledAsync(user, false);
        await _refreshTokens.RevokeAllAsync(userId, cancellationToken);
        _audit.Write(userId, "auth.2fa-disabled", "User", userId);
    }

    public async Task LogoutAsync(string userId, string refreshToken, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var hash = Hash(refreshToken);
            var token = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
            if (token is not null && token.UserId == userId)
                await _refreshTokens.RevokeSessionAsync(userId, token.FamilyId, cancellationToken);
        }
    }

    public async Task ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("User not found.");

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));

        // Password change invalidates every existing session.
        await _refreshTokens.RevokeAllAsync(userId, cancellationToken);
    }

    public async Task<IReadOnlyList<SessionModel>> GetSessionsAsync(string userId, CancellationToken cancellationToken)
    {
        var sessions = await _refreshTokens.GetActiveSessionsAsync(userId, cancellationToken);
        return sessions.Select(s => new SessionModel
        {
            FamilyId = s.FamilyId,
            ExpiresAtUtc = s.ExpiresAtUtc,
            CreatedAtUtc = s.CreatedAtUtc
        }).ToList();
    }

    public Task RevokeSessionAsync(string userId, string familyId, CancellationToken cancellationToken)
        => _refreshTokens.RevokeSessionAsync(userId, familyId, cancellationToken);

    public Task RevokeAllSessionsAsync(string userId, CancellationToken cancellationToken)
        => _refreshTokens.RevokeAllAsync(userId, cancellationToken);

    public async Task<ProfileModel> GetProfileAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("User not found.");

        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        var subscription = await db.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.UserId == userId &&
                s.Status == IslamCopilot.Common.Enums.SubscriptionStatus.Active &&
                !s.IsDeleted, cancellationToken);

        return new ProfileModel
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            EmailConfirmed = user.EmailConfirmed,
            TwoFactorEnabled = user.TwoFactorEnabled,
            CreditsRemaining = subscription?.CreditsRemaining ?? 0
        };
    }

    // ── Helpers ─────────────────────────────────────────────

    private async Task<AuthResponse> BuildResponseAsync(ApplicationUser user, CancellationToken ct)
    {
        if (user.TwoFactorEnabled)
        {
            // Email 2FA required — send a code and return a short-lived ticket
            // that the client presents (with the code) to finish sign-in.
            var ticket = await GenerateTwoFactorTicketAsync(user.Id);
            await SendTwoFactorCodeAsync(user, ct);
            return new AuthResponse
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                TwoFactorRequired = true,
                TwoFactorTicket = ticket
            };
        }

        var refreshToken = await _refreshTokens.IssueAsync(user.Id, ct);
        return new AuthResponse
        {
            AccessToken = await GenerateAccessTokenAsync(user),
            RefreshToken = refreshToken,
            UserId = user.Id,
            Email = user.Email ?? string.Empty
        };
    }

    private async Task<string> GenerateTwoFactorTicketAsync(string userId)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT signing key 'Jwt:Key' not configured.")));

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "IslamCopilot",
            audience: _config["Jwt:Audience"] ?? "IslamCopilot",
            claims:
            [
                new(ClaimTypes.NameIdentifier, userId),
                new(ClaimTypes.AuthenticationMethod, TwoFactorTicketPurpose)
            ],
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private ClaimsPrincipal ReadTwoFactorTicket(string ticket)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT signing key 'Jwt:Key' not configured.")));

        var principal = new JwtSecurityTokenHandler().ValidateToken(ticket, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = _config["Jwt:Issuer"] ?? "IslamCopilot",
            ValidAudience = _config["Jwt:Audience"] ?? "IslamCopilot",
            IssuerSigningKey = key
        }, out _);

        // Only a ticket minted for the 2FA step is acceptable — not an arbitrary access token.
        if (principal.FindFirstValue(ClaimTypes.AuthenticationMethod) != TwoFactorTicketPurpose)
            throw new InvalidOperationException("Invalid 2FA ticket.");

        return principal;
    }

    private async Task SendTwoFactorCodeAsync(ApplicationUser user, CancellationToken ct)
    {
        // Uses the configured TwoFactorTokenProvider ("Email2FA", 10-min lifespan).
        var code = await _userManager.GenerateTwoFactorTokenAsync(user, TwoFactorProvider);
        var (subject, html) = _emailTemplates.BuildTwoFactor(code);
        await _email.SendAsync(user.Email ?? string.Empty, subject, html, ct);
    }

    public async Task ConfirmEmailAsync(string userId, string token, CancellationToken ct)
    {
        var user = await _userManager.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("User not found.");

        var result = await _userManager.ConfirmEmailAsync(user, token);
        if (!result.Succeeded)
            throw new InvalidOperationException("Invalid or expired email confirmation link.");

        _audit.Write(user.Id, "auth.email-confirmed", "User", user.Id);

        // First confirmation — welcome email, sent once. The Identity confirmation token is
        // single-use, so a retried request fails before reaching this line. Non-blocking:
        // a delivery failure must not make a valid confirmation look failed.
        try
        {
            var appUrl = (_config["App:BaseUrl"] ?? "http://localhost:5000").TrimEnd('/');
            await _emailService.SendWelcomeAsync(user.Email ?? string.Empty, EmailPrefix(user), appUrl, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send welcome email to {Email}.", user.Email);
        }
    }

    private async Task<AuthResponse> RequireEmailConfirmationAsync(ApplicationUser user, CancellationToken ct)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var baseUrl = _config["App:BaseUrl"] ?? "http://localhost:5000";
        var link = $"{baseUrl.TrimEnd('/')}/api/auth/confirm?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(token)}";

        // Verification email is critical-path — a delivery failure surfaces (does not block
        // differently than the previous SMTP path, which also threw).
        await _emailService.SendEmailVerificationAsync(
            user.Email ?? string.Empty,
            EmailPrefix(user),
            link,
            _resendOptions.Value.ExpiryMinutes,
            ct);

        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            EmailConfirmationRequired = true
        };
    }

    /// <summary>ApplicationUser has no display-name column; greet by the email prefix.</summary>
    private static string EmailPrefix(ApplicationUser user)
        => user.Email?.Split('@')[0] ?? "there";

    private static string TwoFactorProvider => "Email2FA";

    private async Task<ApplicationUser> GetUserFromRefreshAsync(string refreshToken, CancellationToken ct)
    {
        var hash = Hash(refreshToken);
        await using var db = await _factory.CreateDbContextAsync(ct);

        var token = await db.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (token is null || token.RevokedAtUtc is not null || token.ExpiresAtUtc < DateTime.UtcNow)
            throw new InvalidOperationException("Invalid or expired refresh token.");

        var user = await _userManager.FindByIdAsync(token.UserId);
        return user ?? throw new InvalidOperationException("User not found.");
    }

    private async Task<string> GenerateAccessTokenAsync(ApplicationUser user)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var roles = await _userManager.GetRolesAsync(user);
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT signing key 'Jwt:Key' not configured.")));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "IslamCopilot",
            audience: _config["Jwt:Audience"] ?? "IslamCopilot",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string Hash(string rawToken)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();

    private async Task SeedSubscriptionAsync(string userId, CancellationToken ct)
    {
        var initialBalance = _config.GetSection(AiCreditsOptions.SectionName)
            .Get<AiCreditsOptions>()?.InitialBalance ?? 100;

        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Subscriptions.Add(new SubscriptionEntity
        {
            UserId = userId,
            PlanId = "free",
            Status = IslamCopilot.Common.Enums.SubscriptionStatus.Active,
            CreditsRemaining = initialBalance,
            CreatedBy = userId
        });
        await db.SaveChangesAsync(ct);
    }

    private async Task ApplyReferralAsync(string newUserId, string code, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var referral = await db.ReferralCodes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Code == code && !r.IsDeleted, ct);
        if (referral is null)
            return; // invalid code — ignore silently rather than block registration

        // Self-referral: a user must not farm bonus credits by redeeming their own code.
        if (referral.UserId == newUserId)
            return;

        var alreadyRedeemed = await db.ReferralRedemptions
            .AnyAsync(r => r.RedeemedByUserId == newUserId, ct);
        if (alreadyRedeemed)
            return;

        // Credit both spendable balances. ReferenceId keys off the redemption
        // (unique on code+user) so the whole apply is idempotent.
        var referenceId = $"referral:{referral.Id}:{newUserId}";

        await ApplySubscriptionCreditAsync(db, newUserId, referral.BonusCredits,
            "Referral bonus", $"{referenceId}:bonus", newUserId, ct);
        await ApplySubscriptionCreditAsync(db, referral.UserId, referral.BonusCredits,
            "Referral reward", $"{referenceId}:reward", newUserId, ct);

        db.ReferralRedemptions.Add(new ReferralRedemption
        {
            ReferralCodeId = referral.Id,
            RedeemedByUserId = newUserId,
            BonusCredits = referral.BonusCredits,
            CreatedBy = newUserId
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Lost a concurrent redemption race (unique index on code+user) —
            // the other request already applied it; skip without crediting twice.
            db.ChangeTracker.Clear();
        }
    }

    private async Task ApplySubscriptionCreditAsync(
        IslamCopilot.Server.Data.Data.IslamCopilotDbContext db,
        string userId,
        int credits,
        string reason,
        string referenceId,
        string createdBy,
        CancellationToken ct)
    {
        var subscription = await db.Subscriptions
            .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, ct);
        if (subscription is null)
        {
            subscription = new SubscriptionEntity
            {
                UserId = userId,
                PlanId = "free",
                Status = IslamCopilot.Common.Enums.SubscriptionStatus.Active,
                CreditsRemaining = 0,
                CreatedBy = createdBy
            };
            db.Subscriptions.Add(subscription);
        }

        subscription.CreditsRemaining = Math.Max(0, subscription.CreditsRemaining + credits);
        subscription.UpdatedAt = DateTime.UtcNow;

        db.CreditTransactions.Add(new CreditTransaction
        {
            UserId = userId,
            Amount = credits,
            Reason = reason,
            ReferenceId = referenceId,
            CreatedBy = createdBy
        });
    }
}
