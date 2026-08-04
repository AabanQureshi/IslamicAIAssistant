using Microsoft.Extensions.Configuration;

namespace IslamCopilot.Server.DataServices.Services.Email;

/// <summary>
/// Renders custom, branded HTML email templates from a shared layout.
/// Templates live here as string constants; a real templating engine (Razor etc.)
/// can replace this without touching callers.
/// </summary>
public class EmailTemplateService
{
    private readonly string _baseUrl;

    public EmailTemplateService(IConfiguration config)
    {
        _baseUrl = (config["App:BaseUrl"] ?? "https://localhost:7202").TrimEnd('/');
    }

    public (string Subject, string Html) BuildVerification(string link)
    {
        var content = $"""
            <p>Welcome to IslamCopilot.</p>
            <p>Please confirm your email address by clicking the button below.</p>
            <p><a href="{link}" style="background:#0f766e;color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none;">Confirm email</a></p>
            <p>If the button doesn't work, copy this link: <a href="{link}">{link}</a></p>
            """;
        return ("Confirm your IslamCopilot email", Render(content));
    }

    public (string Subject, string Html) BuildResetPassword(string link)
    {
        var content = $"""
            <p>We received a request to reset your IslamCopilot password.</p>
            <p><a href="{link}" style="background:#0f766e;color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none;">Reset password</a></p>
            <p>If you didn't request this, you can safely ignore this email.</p>
            """;
        return ("Reset your IslamCopilot password", Render(content));
    }

    public (string Subject, string Html) BuildTwoFactor(string code)
    {
        var content = $"""
            <p>Your IslamCopilot verification code is:</p>
            <p style="font-size:28px;font-weight:bold;letter-spacing:4px;">{code}</p>
            <p>This code expires in 10 minutes. If you didn't attempt to sign in, secure your account.</p>
            """;
        return ("Your IslamCopilot verification code", Render(content));
    }

    private string Render(string content)
        => $"""
            <!DOCTYPE html>
            <html>
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head>
            <body style="margin:0;padding:0;background:#f3f4f6;font-family:Segoe UI,Arial,sans-serif;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f3f4f6;padding:24px;">
                <tr><td align="center">
                  <table role="presentation" width="600" cellpadding="0" cellspacing="0" style="background:#fff;border-radius:8px;overflow:hidden;">
                    <tr><td style="background:#0f766e;padding:20px 24px;">
                      <span style="color:#fff;font-size:18px;font-weight:bold;">IslamCopilot</span>
                    </td></tr>
                    <tr><td style="padding:24px;color:#1f2937;font-size:14px;line-height:1.6;">
                      {content}
                    </td></tr>
                    <tr><td style="padding:16px 24px;border-top:1px solid #e5e7eb;color:#6b7280;font-size:12px;">
                      You are receiving this email because of activity on your IslamCopilot account. &middot; {_baseUrl}
                    </td></tr>
                  </table>
                </td></tr>
              </table>
            </body>
            </html>
            """;
}
