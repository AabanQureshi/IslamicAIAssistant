using IslamCopilot.AI.Builder;
using IslamCopilot.AI.ChatClients;
using IslamCopilot.AI.Configuration;
using IslamCopilot.AI.Ingestion;
using IslamCopilot.AI.Planner;
using IslamCopilot.AI.Planner.Strategies;
using IslamCopilot.AI.Retrieval;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PlannerEngine = IslamCopilot.AI.Planner.Planner;

namespace IslamCopilot.AI.Configuration;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the AI engine (QUE, Planner, strategies, retrieval, chat, ingestion)
    /// against the app's <see cref="IslamCopilot.Server.Data.Data.IslamCopilotDbContext"/>
    /// via <see cref="Microsoft.EntityFrameworkCore.IDbContextFactory{TContext}"/>.
    /// <paramref name="providerSection"/> selects the OpenAI-compatible config section
    /// (e.g. "NvidiaAI", "LocalAI" for Ollama). Defaults to "NvidiaAI".
    /// </summary>
    public static IServiceCollection AddIslamCopilotAi(
        this IServiceCollection services,
        IConfiguration configuration,
        string providerSection = "NvidiaAI")
    {
        var aiConfig = configuration.GetSection(providerSection).Get<AIConfig>()
            ?? throw new InvalidOperationException($"AI config section '{providerSection}' not found.");

        services.AddSingleton(aiConfig);

        // Chat clients (scoped — they depend on the scoped IDbContextFactory)
        services.AddScoped<IQueryUnderstandingEngine, QueryUnderstandingEngine>();
        services.AddScoped<IChatClient, ChatClient>();
        services.AddScoped<IEmbeddingGenerator, EmbeddingGenerator>();

        // Retrieval
        services.AddScoped<IRepository, Repository>();
        services.AddScoped<IRetrievalService, RetrievalService>();
        services.AddScoped<IRerankingService, RerankingService>();
        services.AddScoped<AliasCache>();

        // Planner
        services.AddScoped<IContextBuilder, ContextBuilder>();
        services.AddScoped<ResourceEstimator>();
        services.AddScoped<StrategySelector>();
        services.AddScoped<IProcessingStrategy>(sp => new DirectStrategy(sp.GetRequiredService<IContextBuilder>()));
        services.AddScoped<IProcessingStrategy>(sp => new RankedStrategy(sp.GetRequiredService<IContextBuilder>()));
        services.AddScoped<IProcessingStrategy>(sp => new CategorizedStrategy());
        services.AddScoped<IProcessingStrategy>(sp => new StructuredStrategy());
        services.AddScoped<IPlanner>(sp =>
        {
            var strategies = sp.GetServices<IProcessingStrategy>()
                .ToDictionary(s => s.Type);
            return new PlannerEngine(
                sp.GetRequiredService<IRepository>(),
                sp.GetRequiredService<IContextBuilder>(),
                sp.GetRequiredService<IRetrievalService>(),
                sp.GetRequiredService<IRerankingService>(),
                sp.GetRequiredService<ResourceEstimator>(),
                sp.GetRequiredService<StrategySelector>(),
                strategies,
                sp.GetRequiredService<AliasCache>(),
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PlannerEngine>>());
        });

        // Ingestion
        services.AddScoped<IIngestionService, IngestionService>();

        return services;
    }
}
