// ─────────────────────────────────────────────────────────────────────────────
// RE-INGESTION RUNNER — wipes the embedding table and re-embeds the full corpus
// against the NVIDIA path. Mirrors ChatBot.Engine/Program.cs wiring exactly.
//
// Usage:  dotnet run --project docs/review/probes/ingest-run [--source Ayah,Hadith,Surah,HadithBook]
// Default: run everything.
// ─────────────────────────────────────────────────────────────────────────────

using System.Diagnostics;
using System.Text;
using IslamCopilot.Core.ChatClients;
using IslamCopilot.Core.Configuration;
using IslamCopilot.Core.Data;
using IslamCopilot.Core.Ingestion;
using IslamCopilot.Core.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

Console.OutputEncoding = Encoding.UTF8;

// ── Find repo root from the runner binary location ───────────────────────────
var repoRoot = FindRepoRoot();

// ── CLI args ─────────────────────────────────────────────────────────────────
var cliArgs = Environment.GetCommandLineArgs().Skip(1).ToArray();
bool skipDelete = cliArgs.Contains("--skip-delete");
bool noQuestions = cliArgs.Contains("--no-questions");
string? sourceArg = cliArgs.SkipWhile(a => a != "--source").Skip(1).FirstOrDefault();

// ── Config (mirror of ChatBot.Engine/Program.cs) ──────────────────────────────
var config = new ConfigurationBuilder()
    .AddJsonFile(Path.Combine(repoRoot, "ChatBot.Engine", "appsettings.json"), optional: false, reloadOnChange: false)
    .AddUserSecrets("d18feb61-566c-4b85-8494-c5218085f8b9")
    .AddEnvironmentVariables()
    .Build();

var nvidiaKey = config["NvidiaAI:ApiKey"];
Console.WriteLine($"[key-check] NvidiaAI:ApiKey resolved = {!string.IsNullOrWhiteSpace(nvidiaKey)} (length={nvidiaKey?.Length ?? 0})");
if (string.IsNullOrWhiteSpace(nvidiaKey))
{
    Console.WriteLine("FATAL: NvidiaAI:ApiKey not resolved. Aborting.");
    return 1;
}

var nvidiaAiConfig = config.GetSection("NvidiaAI").Get<AIConfig>()!;

var islamicDbConnectionString = config.GetValue<string>("ConnectionStrings:IslamicDb")!;

// ── Determine source types ───────────────────────────────────────────────────
EmbeddingSourceType[] sourceTypes;
if (!string.IsNullOrWhiteSpace(sourceArg))
{
    sourceTypes = sourceArg.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(s => Enum.Parse<EmbeddingSourceType>(s, ignoreCase: true))
        .ToArray();
}
else
{
    // Ponytail: default = ayahs + hadiths (the heavy hitters). Aliases/chapters are fast, add when needed.
    sourceTypes = [EmbeddingSourceType.Ayah, EmbeddingSourceType.Hadith,
                   EmbeddingSourceType.Surah, EmbeddingSourceType.HadithBook, EmbeddingSourceType.HadithChapter];
}

Console.WriteLine($"[source] running for: {string.Join(", ", sourceTypes)}");

// ── DB factory ───────────────────────────────────────────────────────────────
IDbContextFactory<IslamicDbContext> dbFactory = new IslamicDbContextFactory(islamicDbConnectionString);

// ── Current embedding count ──────────────────────────────────────────────────
{
    await using var db = await dbFactory.CreateDbContextAsync();
    var before = await db.Embeddings.CountAsync();
    Console.WriteLine($"[db] current embedding count: {before}");
}

// ── Step 1: DELETE ───────────────────────────────────────────────────────────
if (!skipDelete)
{
    var sw = Stopwatch.StartNew();
    int deleted = 0;
    // Retry the delete a few times — it cleared the count read above, so the
    // connection is live; the transient stream drop is a network hiccup.
    for (int attempt = 1; attempt <= 5; attempt++)
    {
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            // SQL DELETE without EF change tracker overhead — fastest for clearing the table.
            deleted = await db.Embeddings.ExecuteDeleteAsync();
            sw.Stop();
            break;
        }
        catch (Exception ex) when (attempt < 5)
        {
            Console.WriteLine($"[delete] attempt {attempt} failed ({ex.GetType().Name}: {ex.Message}), retrying...");
            await Task.Delay(TimeSpan.FromSeconds(3 * attempt));
        }
    }
    Console.WriteLine($"[delete] removed {deleted} rows in {sw.Elapsed}");
}
else
{
    Console.WriteLine("[delete] SKIPPED (--skip-delete flag)");
}

// ── Step 2: INGEST ───────────────────────────────────────────────────────────
var totalSw = Stopwatch.StartNew();
var embeddingGenerator = new EmbeddingGenerator(nvidiaAiConfig);
QuestionGenerator? questionGenerator = noQuestions ? null : new QuestionGenerator(nvidiaAiConfig);
if (noQuestions) Console.WriteLine("[questions] DISABLED (--no-questions flag)");
var ingestionService = new IngestionService(dbFactory, embeddingGenerator, questionGenerator);

await ingestionService.RunAsync(sourceTypes, CancellationToken.None);
totalSw.Stop();

// ── Step 3: Chain-reference cleanup ──────────────────────────────────────────
await ingestionService.CleanupChainReferenceEmbeddingsAsync(CancellationToken.None);

// ── Final count ──────────────────────────────────────────────────────────────
await using var db2 = await dbFactory.CreateDbContextAsync();
var finalTotal = await db2.Embeddings.CountAsync();

// Note: nv-embed-v1 truncates texts > 512 tokens internally, so each source may produce
// 1-3 chunks (ChunkSize=300 tokens, but VerboseLogging logs every chunk per source and
// Chunker may split, plus 4 question anchors per source). Expected: ~52K sources * (2 chunks + 4 questions)
// = ~312K. Actual chunk count is determined by TextChunker output for each source/alias text.
var byType = await db2.Embeddings
    .GroupBy(e => e.Sourcetype)
    .Select(g => new { Type = g.Key, Count = g.Count() })
    .ToListAsync();

Console.WriteLine();
Console.WriteLine($"=== RE-INGESTION COMPLETE ({totalSw.Elapsed}) ===");
Console.WriteLine($"Final embedding count: {finalTotal}");
foreach (var t in byType.OrderBy(t => t.Type))
    Console.WriteLine($"  {t.Type}: {t.Count}");

return 0;

// ─────────────────────────────────────────────────────────────────────────────
// Helpers
// ─────────────────────────────────────────────────────────────────────────────

static string FindRepoRoot()
{
    var dir = AppContext.BaseDirectory;
    while (dir is not null)
    {
        if (File.Exists(Path.Combine(dir, "ChatBot.Engine", "appsettings.json")))
            return dir;
        dir = Path.GetDirectoryName(dir);
    }
    throw new DirectoryNotFoundException("Could not locate repo root from " + AppContext.BaseDirectory);
}

sealed class IslamicDbContextFactory(string connectionString) : IDbContextFactory<IslamicDbContext>
{
    public IslamicDbContext CreateDbContext() => new(connectionString);
    public Task<IslamicDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new IslamicDbContext(connectionString));
}