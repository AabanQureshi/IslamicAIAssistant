using IslamCopilot.AI.Builder;
using IslamCopilot.AI.ChatClients;
using IslamCopilot.AI.Configuration;
using IslamCopilot.AI.Ingestion;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.AI.Planner;
using IslamCopilot.AI.Planner.Strategies;
using IslamCopilot.AI.Retrieval;
using IslamCopilot.Server.Data.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
Console.OutputEncoding = System.Text.Encoding.UTF8;

var config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json")
            .AddUserSecrets("d18feb61-566c-4b85-8494-c5218085f8b9") // NvidiaAI:ApiKey lives here
            .AddEnvironmentVariables() // NvidiaAI__ApiKey supplies the key at runtime
            .Build();

// Production provider — NVIDIA only (the app's default path).
var aiConfig = config.GetSection("NvidiaAI").Get<AIConfig>()!;

using var loggerFactory = LoggerFactory.Create(b => b.AddConsole());

#region DB INSTANTIATION AND CONFIGURATION
var islamicDbConnectionString = config.GetValue<string>("ConnectionStrings:IslamicDb")!;
IDbContextFactory<IslamCopilotDbContext> dbFactory = new IslamCopilotDbContextFactory(islamicDbConnectionString);
#endregion

#region CONFIGURATION OF SERVICES (manual wiring — mirrors AddIslamCopilotAi)
IEmbeddingGenerator embeddingGenerator = new EmbeddingGenerator(aiConfig);
IRepository repository = new Repository(dbFactory);
IRetrievalService retrievalService = new RetrievalService(dbFactory, embeddingGenerator);
IRerankingService rerankingService = new RerankingService(aiConfig, loggerFactory.CreateLogger<RerankingService>());
AliasCache aliasCache = new();
IContextBuilder contextBuilder = new ContextBuilder();
ResourceEstimator estimator = new(repository, retrievalService, aliasCache);
StrategySelector strategySelector = new();

var strategies = new Dictionary<ProcessingStrategy, IProcessingStrategy>
{
    [ProcessingStrategy.Direct] = new DirectStrategy(contextBuilder),
    [ProcessingStrategy.Ranked] = new RankedStrategy(contextBuilder),
    [ProcessingStrategy.Categorized] = new CategorizedStrategy(),
    [ProcessingStrategy.Structured] = new StructuredStrategy(),
};

IPlanner planner = new Planner(
    repository, contextBuilder, retrievalService, rerankingService,
    estimator, strategySelector, strategies, aliasCache,
    loggerFactory.CreateLogger<Planner>());

IQueryUnderstandingEngine queryUnderstandingEngine = new QueryUnderstandingEngine(aiConfig, loggerFactory.CreateLogger<QueryUnderstandingEngine>());
IChatClient chatClient = new ChatClient(aiConfig);
IIngestionService ingestionService = new IngestionService(dbFactory, embeddingGenerator, loggerFactory.CreateLogger<IngestionService>());
#endregion

#region INGESTION EMBEDDINGS — all source types
// Idempotent (skip-if-existing). Run with --ingest (or INGEST=1) to rebuild/seed the corpus.
bool runIngestion = args.Contains("--ingest") || Environment.GetEnvironmentVariable("INGEST") == "1";
if (runIngestion)
{
    List<EmbeddingSourceType> embeddingSourceTypes =
    [
        EmbeddingSourceType.Ayah,
        EmbeddingSourceType.Surah,
        EmbeddingSourceType.Hadith,
        EmbeddingSourceType.Tafsir,
        EmbeddingSourceType.HadithBook,
        EmbeddingSourceType.HadithChapter,
        EmbeddingSourceType.Scholar,
    ];
    await ingestionService.RunAsync(embeddingSourceTypes, CancellationToken.None).ConfigureAwait(false);
}
#endregion

#region SAMPLE QUERIES

List<string> sampleQueries =
[
    //"Explain Surah Al-Fatiha.",
    //"Explain Surah Al-Baqarah verse 255.",
    "Roza ke bare mein authentic hadith batao. sahih muslim sa",
    //"What does the Quran say about patience?",
    //"What does Islam teach about honesty?",
    //"Show me verses about charity.",
    //"What do the Quran and Hadith say about parents?",
    //"Find verses about prayer.",
    //"Explain Ayatul Kursi and tell me which Juz it belongs to.",
    //"Show hadith narrated by Abu Hurairah.",
    //"Show all hadiths from Sahih al-Bukhari.",
    //"How many verses are in Surah Al-Baqarah?",
];
#endregion
await main();

async Task main()
{
    foreach (var query in sampleQueries)
    {
        Console.WriteLine();
        Console.WriteLine($"User Query: {query}");
        Console.WriteLine();

        // ── Phase 0: QUE ──
        Console.WriteLine("QueryUnderstandingEngine is Interpreting the User Query...");
        Console.WriteLine();
        var result = await queryUnderstandingEngine.UnderstandQueryAsync(query, CancellationToken.None);
        Console.WriteLine($"Result: Intent={result.Intent}, Operation={result.Operation}, Elaborated={result.Retrieval.ElaboratedQuery}");
        Console.WriteLine();

        // ── Pipeline ──
        var plan = await planner.ExecutePlanAsync(result, CancellationToken.None);

        if (plan.StatusMessage is not null)
        {
            Console.Write(plan.StatusMessage);
            Console.WriteLine(" done.");
        }
        else
        {
            Console.WriteLine("Planner executed the workflow.");
        }

        Console.WriteLine("Pipeline telemetry: " + plan.Telemetry);
        Console.WriteLine();
        Console.WriteLine("Giving Context To Chat Client........");
        Console.WriteLine();

        // Stream the answer; hasRetrievedContent feeds the no-match refusal guard.
        await foreach (var delta in chatClient.GenerateStreamingResponseAsync(
            plan.Context, result.Operation, CancellationToken.None, plan.Retrieval.Contents.Any(), result.Language))
        {
            Console.Write(delta);
        }
        Console.WriteLine();
        Console.WriteLine();
        Console.WriteLine();
        Console.WriteLine();
    }
}

/// <summary>
/// Minimal no-DI factory creating a short-lived IslamCopilotDbContext per operation.
/// Mirrors the production wiring: UseNpgsql + the pgvector extension.
/// </summary>
sealed class IslamCopilotDbContextFactory(string connectionString) : IDbContextFactory<IslamCopilotDbContext>
{
    public IslamCopilotDbContext CreateDbContext()
        => new(new DbContextOptionsBuilder<IslamCopilotDbContext>()
            .UseNpgsql(connectionString, x => x.UseVector())
            .Options);

    public Task<IslamCopilotDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());
}
