namespace IslamCopilot.ServiceContracts.Features.Auth;

public interface IAuthDataService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task ConfirmEmailAsync(string userId, string token, CancellationToken cancellationToken);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> ExternalLoginAsync(ExternalLoginRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken);
    Task<ProfileModel> GetProfileAsync(string userId, CancellationToken cancellationToken);

    // Security lifecycle
    Task LogoutAsync(string userId, string refreshToken, CancellationToken cancellationToken);
    Task ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<SessionModel>> GetSessionsAsync(string userId, CancellationToken cancellationToken);
    Task RevokeSessionAsync(string userId, string familyId, CancellationToken cancellationToken);
    Task RevokeAllSessionsAsync(string userId, CancellationToken cancellationToken);

    // Email 2FA
    Task<AuthResponse> VerifyTwoFactorAsync(TwoFactorVerifyRequest request, CancellationToken cancellationToken);
    Task ResendTwoFactorAsync(string ticket, CancellationToken cancellationToken);
    Task EnableTwoFactorAsync(string userId, CancellationToken cancellationToken);
    Task DisableTwoFactorAsync(string userId, TwoFactorCodeRequest request, CancellationToken cancellationToken);
}
