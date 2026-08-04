namespace IslamCopilot.ServiceContracts.Features.Promotions;

public interface IPromotionService
{
    /// <summary>
    /// Applies all currently-active campaigns eligible for this user
    /// (idempotent per campaign+user via the redemption ledger).
    /// </summary>
    Task ApplyToUserAsync(string userId, bool isNewUser, CancellationToken ct);
}
