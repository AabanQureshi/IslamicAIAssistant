namespace IslamCopilot.Server.DataServices.Services.Email;

/// <summary>
/// Resend transactional-email settings. Bound from the "Resend" configuration section
/// (env vars: Resend__ApiKey, Resend__FromEmail, Resend__FromName, Resend__Templates__*).
/// The API key must never be committed — it is supplied via the environment at runtime.
/// </summary>
public class ResendOptions
{
    /// <summary>Resend API key. Only ever read from configuration/env, never logged.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Sender address on the verified Resend domain.</summary>
    public string FromEmail { get; set; } = string.Empty;

    /// <summary>Display name attached to the From address.</summary>
    public string FromName { get; set; } = "IslamCopilot Team";

    /// <summary>Default link expiry (minutes) passed to templates as the expiry_minutes variable.</summary>
    public int ExpiryMinutes { get; set; } = 60;

    public ResendTemplateOptions Templates { get; set; } = new();

    /// <summary>True only when every setting required to actually send is present.</summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiKey)
        && !string.IsNullOrWhiteSpace(FromEmail)
        && !string.IsNullOrWhiteSpace(Templates.EmailVerification)
        && !string.IsNullOrWhiteSpace(Templates.PasswordReset)
        && !string.IsNullOrWhiteSpace(Templates.Welcome);

    /// <summary>Names of the missing settings — for the not-configured log warning.</summary>
    public string[] MissingSettings =>
        new[]
        {
            (nameof(ApiKey), string.IsNullOrWhiteSpace(ApiKey)),
            (nameof(FromEmail), string.IsNullOrWhiteSpace(FromEmail)),
            ($"{nameof(Templates)}.{nameof(Templates.EmailVerification)}", string.IsNullOrWhiteSpace(Templates.EmailVerification)),
            ($"{nameof(Templates)}.{nameof(Templates.PasswordReset)}", string.IsNullOrWhiteSpace(Templates.PasswordReset)),
            ($"{nameof(Templates)}.{nameof(Templates.Welcome)}", string.IsNullOrWhiteSpace(Templates.Welcome))
        }.Where(x => x.Item2).Select(x => x.Item1).ToArray();
}

/// <summary>
/// IDs of the hosted Resend dashboard templates. Template variable names are fixed by the
/// templates themselves (user_name / verification_url / reset_url / app_url / expiry_minutes).
/// </summary>
public class ResendTemplateOptions
{
    public string EmailVerification { get; set; } = string.Empty;
    public string PasswordReset { get; set; } = string.Empty;
    public string Welcome { get; set; } = string.Empty;
}
