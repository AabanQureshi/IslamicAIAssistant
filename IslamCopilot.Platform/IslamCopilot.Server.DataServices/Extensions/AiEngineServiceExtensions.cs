using IslamCopilot.Core.Builder;
using IslamCopilot.Core.ChatClients;
using IslamCopilot.Core.Configuration;
using IslamCopilot.Core.Data;
using IslamCopilot.Core.Planner;
using IslamCopilot.Core.Planner.Strategies;
using IslamCopilot.Core.Retrieval;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace IslamCopilot.Server.DataServices.Extensions;

/// <summary>
/// Extension methods for registering the IslamCopilot AI engine services
/// (Planner, Repository, ChatClient, EmbeddingGenerator, etc.) into the DI container.
/// </summary>
public static class AiEngineServiceExtensions
{
    /// <summary>
    /// Registers all IslamCopilot.Core services into the DI container,
    /// including AIConfig, NpgsqlDataSource, IDbContextFactory&lt;IslamicDbContext&gt;,
    /// and the full RAG pipeline (Repository, Planner, ChatClient, etc.).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration (must contain "NvidiaAI" and "ConnectionStrings:IslamicDb" sections).</param>
    public static IServiceCollection AddAiEngineServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── 1. AIConfig (singleton — shared by all AI clients) ──
        var aiConfig = configuration.GetSection("NvidiaAI").Get<AIConfig>()
            ?? throw new InvalidOperationException(
                "NvidiaAI configuration section not found. " +
                "Ensure appsettings.json contains a 'NvidiaAI' section with ApiKey, BaseUrl, " +
                "EmbeddingModel, ChatModel, QUEModel, and RerankModel.");

        services.AddSingleton(aiConfig);

        // ── 2. NpgsqlDataSource with pgvector support (singleton) ──
        var connectionString = configuration.GetConnectionString("IslamicDb")
            ?? throw new InvalidOperationException(
                "Connection string 'IslamicDb' not found. " +
                "Add it to ConnectionStrings in appsettings.json.");

        services.AddSingleton<NpgsqlDataSource>(sp =>
        {
            var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
            dataSourceBuilder.UseVector();
            return dataSourceBuilder.Build();
        });

        // ── 3. IslamicDbContext with IDbContextFactory (factory pattern for Blazor Server safety) ──
        services.AddDbContextFactory<IslamicDbContext>((sp, options) =>
        {
            var dataSource = sp.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource, npgsql => npgsql.UseVector());
        });

        // Also register IslamicDbContext as scoped so that Repository and RetirevalService
        // (which take IslamicDbContext directly) can be resolved by the DI container.
        services.AddScoped<IslamicDbContext>(sp =>
            sp.GetRequiredService<IDbContextFactory<IslamicDbContext>>().CreateDbContext());

        // ── 4. Stateless singletons (depend on AIConfig or nothing) ──
        services.AddSingleton<ContextBuilder>();
        services.AddSingleton<AliasCache>();
        services.AddSingleton<StrategySelector>();

        // AI clients (take AIConfig in constructor)
        services.AddSingleton<ChatClient>();
        services.AddSingleton<EmbeddingGenerator>();
        services.AddSingleton<QueryUnderstandingEngine>();
        services.AddSingleton<RerankingService>();

        // ── 5. Scoped services (depend on IslamicDbContext) ──
        services.AddScoped<Repository>();
        services.AddScoped<RetirevalService>();
        services.AddScoped<ResourceEstimator>();

        // ── 6. Processing strategies (singleton dictionary — strategies are stateless) ──
        services.AddSingleton<IReadOnlyDictionary<ProcessingStrategy, IProcessingStrategy>>(sp =>
        {
            var contextBuilder = sp.GetRequiredService<ContextBuilder>();
            return new Dictionary<ProcessingStrategy, IProcessingStrategy>
            {
                [ProcessingStrategy.Direct] = new DirectStrategy(contextBuilder),
                [ProcessingStrategy.Ranked] = new RankedStrategy(contextBuilder),
                [ProcessingStrategy.Categorized] = new CategorizedStrategy(),
                [ProcessingStrategy.Structured] = new StructuredStrategy()
            };
        });

        // ── 7. Planner (scoped — depends on scoped Repository/RetirevalService/ResourceEstimator) ──
        services.AddScoped<Planner>();

        return services;
    }
}
