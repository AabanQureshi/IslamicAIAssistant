using IslamCopilot.Core.Builder;
using IslamCopilot.Core.ChatClients;
using IslamCopilot.Core.Configuration;
using IslamCopilot.Core.Data;
using IslamCopilot.Core.Planner;
using IslamCopilot.Core.Planner.Strategies;
using IslamCopilot.Core.Retrieval;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace IslamCopilot.Core;

public static class AiEngineRegistration
{
    public static IServiceCollection AddAiEngine(this IServiceCollection services, AIConfig chatConfig, AIConfig embeddingConfig, string connectionString)
    {
        // PostgreSQL data source with pgvector support
        services.AddSingleton(provider =>
        {
            var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
            dataSourceBuilder.UseVector();
            return dataSourceBuilder.Build();
        });

        // IslamicDbContext (Quran/Hadith content)
        services.AddDbContext<IslamicDbContext>((provider, options) =>
        {
            var dataSource = provider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });

        // AI Clients
        services.AddSingleton(provider => new QueryUnderstandingEngine(chatConfig));
        services.AddSingleton(provider => new EmbeddingGenerator(embeddingConfig));
        services.AddSingleton(provider => new ChatClient(chatConfig));
        services.AddSingleton(provider => new RerankingService(chatConfig));

        // Services
        services.AddScoped<Repository>();
        services.AddScoped<ContextBuilder>();
        services.AddScoped<RetirevalService>();
        services.AddScoped<AliasCache>();
        services.AddScoped<ResourceEstimator>();
        services.AddScoped<StrategySelector>();

        // Strategies (keyed singletons — also referenced by the dictionary below)
        services.AddKeyedSingleton<IProcessingStrategy>(ProcessingStrategy.Direct,
            (provider, _) => new DirectStrategy(provider.GetRequiredService<ContextBuilder>()));
        services.AddKeyedSingleton<IProcessingStrategy>(ProcessingStrategy.Ranked,
            (provider, _) => new RankedStrategy(provider.GetRequiredService<ContextBuilder>()));
        services.AddKeyedSingleton<IProcessingStrategy>(ProcessingStrategy.Categorized,
            (_, _) => new CategorizedStrategy());
        services.AddKeyedSingleton<IProcessingStrategy>(ProcessingStrategy.Structured,
            (_, _) => new StructuredStrategy());

        // Strategy dictionary — needed by Planner constructor
        services.AddSingleton<IReadOnlyDictionary<ProcessingStrategy, IProcessingStrategy>>(sp =>
            new Dictionary<ProcessingStrategy, IProcessingStrategy>
            {
                [ProcessingStrategy.Direct]      = sp.GetRequiredKeyedService<IProcessingStrategy>(ProcessingStrategy.Direct),
                [ProcessingStrategy.Ranked]      = sp.GetRequiredKeyedService<IProcessingStrategy>(ProcessingStrategy.Ranked),
                [ProcessingStrategy.Categorized] = sp.GetRequiredKeyedService<IProcessingStrategy>(ProcessingStrategy.Categorized),
                [ProcessingStrategy.Structured]  = sp.GetRequiredKeyedService<IProcessingStrategy>(ProcessingStrategy.Structured),
            });

        // Planner
        services.AddScoped<Planner.Planner>();

        return services;
    }
}