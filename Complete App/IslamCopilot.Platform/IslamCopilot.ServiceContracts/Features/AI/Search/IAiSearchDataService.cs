namespace IslamCopilot.ServiceContracts.Features.AI.Search;

public interface IAiSearchDataService
{
    /// <summary>
    /// Structured search (reference/metadata/semantic/hybrid) returning typed results,
    /// not a free-form AI answer.
    /// </summary>
    Task<AiSearchResponse> SearchAsync(AiSearchRequest request, CancellationToken cancellationToken);
}
