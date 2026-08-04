namespace IslamCopilot.ServiceContracts.Features.Account;

public interface IAccountDataService
{
    Task<AccountProfileModel> GetProfileAsync(string userId, CancellationToken ct);
    Task ChangeEmailAsync(string userId, string newEmail, CancellationToken ct);
    Task DeleteAccountAsync(string userId, string password, CancellationToken ct);
    Task<UsageSummaryModel> GetUsageSummaryAsync(string userId, CancellationToken ct);
    Task ChangePasswordAsync(string userId, string currentPassword, string newPassword, CancellationToken ct);

    // Onboarding preferences
    Task<UserPreferencesModel> GetPreferencesAsync(string userId, CancellationToken ct);
    Task<UserPreferencesModel> UpdatePreferencesAsync(string userId, UserPreferencesInput input, CancellationToken ct);
}
