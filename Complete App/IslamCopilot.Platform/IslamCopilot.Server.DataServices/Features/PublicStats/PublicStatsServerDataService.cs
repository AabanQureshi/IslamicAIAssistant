using IslamCopilot.ServiceContracts.Features.PublicStats;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace IslamCopilot.Server.DataServices.Features.PublicStats;

/// <summary>
/// Anonymous landing-page stats. Counts come from the knowledge base; citation
/// accuracy is a curated marketing value from config (not computable from data).
/// </summary>
public class PublicStatsServerDataService : IPublicStatsService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly IConfiguration _config;

    public PublicStatsServerDataService(
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        IConfiguration config)
    {
        _factory = factory;
        _config = config;
    }

    public async Task<PublicStatsModel> GetAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var surahCount = await db.Surahs.CountAsync(ct);
        var hadithCount = await db.Hadiths.CountAsync(ct);
        var tafsirCount = await db.Tafsirs.Select(t => t.Scholar).Distinct().CountAsync(ct);

        var accuracy = _config.GetValue<decimal?>("Stats:CitationAccuracy") ?? 99.9m;

        return new PublicStatsModel(surahCount, hadithCount, tafsirCount, accuracy);
    }
}
