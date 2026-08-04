using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// Per-user onboarding/preferences: language, interests, knowledge level.
/// One row per user; <see cref="HasCompletedOnboarding"/> drives the onboarding modal.
/// </summary>
public class UserPreferences : AuditEntityBase
{
    [Key, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>JSON array of language codes, e.g. ["en","ar"].</summary>
    [MaxLength(500)]
    public string LanguagesJson { get; set; } = "[]";

    /// <summary>JSON array of interest titles.</summary>
    [MaxLength(500)]
    public string InterestsJson { get; set; } = "[]";

    public KnowledgeLevel KnowledgeLevel { get; set; }

    public bool HasCompletedOnboarding { get; set; }
}
