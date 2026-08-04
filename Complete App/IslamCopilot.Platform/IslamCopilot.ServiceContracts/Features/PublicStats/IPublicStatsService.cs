namespace IslamCopilot.ServiceContracts.Features.PublicStats;

public interface IPublicStatsService
{
    Task<PublicStatsModel> GetAsync(CancellationToken ct);
}
