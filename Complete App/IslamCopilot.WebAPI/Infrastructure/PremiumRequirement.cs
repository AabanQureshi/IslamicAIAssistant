using Microsoft.AspNetCore.Authorization;

namespace IslamCopilot.WebAPI.Infrastructure;

/// <summary>
/// Grants access to premium (credit-consuming) endpoints: the user must have an
/// active subscription with credits remaining.
/// </summary>
public class PremiumRequirement : IAuthorizationRequirement
{
}
