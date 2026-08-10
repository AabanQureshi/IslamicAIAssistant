namespace IslamCopilot.Server.DataServices.Features.AI.Chat;

/// <summary>
/// Config-driven credit policy layer. Bound from the "AiCredits" appsettings section;
/// flipping these values changes credit behavior with no code change — this is the
/// "event" switch for unlimited usage / balance / metering rate.
/// </summary>
public sealed class AiCreditsOptions
{
    public const string SectionName = "AiCredits";

    /// <summary>Credits consumed per 1000 context tokens (1 credit = 1000 tokens by default).</summary>
    public int TokensPerCredit { get; set; } = 1000;

    /// <summary>Credits seeded onto a new free subscription.</summary>
    public int InitialBalance { get; set; } = 100;

    /// <summary>
    /// When true, credit consumption is unlimited: no debit is applied, the premium
    /// gate always passes, and the subscription page renders an "Unlimited" state.
    /// </summary>
    public bool Unlimited { get; set; }
}
