namespace IslamCopilot.ServiceContracts.Features.Admin;

public interface IAdminDataService
{
    Task<IReadOnlyList<AdminUserModel>> ListUsersAsync(AdminUserFilter filter, CancellationToken ct);
    Task<AdminUserDetailModel> GetUserAsync(string userId, CancellationToken ct);
    Task DisableUserAsync(string operatorId, string userId, CancellationToken ct);
    Task EnableUserAsync(string operatorId, string userId, CancellationToken ct);
    Task AssignRoleAsync(string operatorId, string userId, string role, CancellationToken ct);
    Task RemoveRoleAsync(string operatorId, string userId, string role, CancellationToken ct);
    Task<string> ResetPasswordAsync(string operatorId, string userId, CancellationToken ct);
    Task AdjustCreditsAsync(string operatorId, string userId, CreditAdjustmentRequest request, CancellationToken ct);
    Task<IReadOnlyList<AiUsageModel>> GetAiUsageAsync(string userId, int days, CancellationToken ct);
    Task<IReadOnlyList<AuditEntryModel>> GetAuditAsync(AuditFilter filter, CancellationToken ct);
    Task<IReadOnlyList<PlanAdminModel>> GetPlansAsync(CancellationToken ct);
    Task<PlanAdminModel> CreatePlanAsync(PlanInput input, CancellationToken ct);
    Task<PlanAdminModel> UpdatePlanAsync(string id, PlanInput input, CancellationToken ct);
    Task DeletePlanAsync(string id, CancellationToken ct);

    Task<IReadOnlyList<SubscriptionAdminModel>> ListSubscriptionsAsync(CancellationToken ct);
    Task<UsageRollupModel> GetUsageRollupAsync(CancellationToken ct);
    Task<IReadOnlyList<FeedbackAdminModel>> ListFeedbackAsync(CancellationToken ct);
    Task<IReadOnlyList<ReferralAdminModel>> ListReferralsAsync(CancellationToken ct);
}
