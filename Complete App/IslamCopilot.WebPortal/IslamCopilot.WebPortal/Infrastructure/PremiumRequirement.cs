using Microsoft.AspNetCore.Authorization;

namespace IslamCopilot.WebPortal.Infrastructure;

/// <summary>
/// Grants access to premium (credit-consuming) endpoints: the user must have an
/// active subscription with credits remaining. Mirrors the WebAPI requirement so
/// the DataServices controllers hosted by the WebPortal enforce the same policy.
/// </summary>
public class PremiumRequirement : IAuthorizationRequirement
{
}
