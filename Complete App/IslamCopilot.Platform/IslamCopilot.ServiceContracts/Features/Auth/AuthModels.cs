using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.ServiceContracts.Features.Auth;

public class RegisterRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;

    public string? ReferralCode { get; set; }
}

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class RefreshRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

public class ExternalLoginRequest
{
    /// <summary>Provider name, e.g. "Google".</summary>
    [Required]
    public string Provider { get; set; } = string.Empty;

    /// <summary>Provider-issued ID token, validated server-side.</summary>
    [Required]
    public string IdToken { get; set; } = string.Empty;

    public string? ReferralCode { get; set; }
}

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool TwoFactorRequired { get; set; }

    /// <summary>Short-lived signed ticket for the 2FA verification step (TwoFactorRequired only).</summary>
    public string? TwoFactorTicket { get; set; }

    /// <summary>True when registration succeeded but the email must be confirmed before a session is issued.</summary>
    public bool EmailConfirmationRequired { get; set; }
}

public class ConfirmEmailRequest
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;
}

public class ProfileModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool EmailConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public int CreditsRemaining { get; set; }
}

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 6)]
    public string NewPassword { get; set; } = string.Empty;
}

public class SessionModel
{
    public string FamilyId { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class TwoFactorVerifyRequest
{
    /// <summary>Short-lived ticket returned by login when 2FA is required.</summary>
    [Required]
    public string Ticket { get; set; } = string.Empty;

    [Required, StringLength(6, MinimumLength = 6)]
    public string Code { get; set; } = string.Empty;
}

public class TwoFactorCodeRequest
{
    [Required, StringLength(6, MinimumLength = 6)]
    public string Code { get; set; } = string.Empty;
}

public class ResendTwoFactorRequest
{
    [Required]
    public string Ticket { get; set; } = string.Empty;
}
