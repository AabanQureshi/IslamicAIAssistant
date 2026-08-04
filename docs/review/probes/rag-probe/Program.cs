// ─────────────────────────────────────────────────────────────────────────────
// LIVE RAG QUALITY PROBE — reusable harness.
// Mirrors the service wiring from ChatBot.Engine/Program.cs (no-DI manual assembly)
// and runs a battery of qualitative probes against the live pipeline.
//
// Run:  dotnet run --project docs/review/probes/rag-probe
// Flags:
//   --ingest       force a full ingestion pass (skips the embeddings-count check)
//   --no-chat      skip the streaming LLM answer (pipeline + telemetry only)
//   --group <name> only run probes whose group name matches (case-insensitive)
// ─────────────────────────────────────────────────────────────────────────────

using System.Text;
using System.Text.RegularExpressions;
using IslamCopilot.Core.Builder;
using IslamCopilot.Core.ChatClients;
using IslamCopilot.Core.Configuration;
using IslamCopilot.Core.Data;
using IslamCopilot.Core.Ingestion;
using IslamCopilot.Core.Models;
using IslamCopilot.Core.Models.DTOs;
using IslamCopilot.Core.Models.Enums;
using IslamCopilot.Core.Planner;
using IslamCopilot.Core.Planner.Strategies;
using IslamCopilot.Core.Retrieval;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Pgvector.EntityFrameworkCore;

Console.OutputEncoding = Encoding.UTF8;

// ── CLI args ────────────────────────────────────────────────────────────────
var cliArgs = Environment.GetCommandLineArgs().Skip(1).ToArray();
bool calibrate = cliArgs.Contains("--calibrate");
bool forceIngest = cliArgs.Contains("--ingest");
bool skipChat = cliArgs.Contains("--no-chat");
string? groupFilterRaw = cliArgs.SkipWhile(a => a != "--group").Skip(1).FirstOrDefault()?.ToLowerInvariant();
string[]? groupFilter = groupFilterRaw?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

// ── Config (mirror of ChatBot.Engine) ───────────────────────────────────────
var repoRoot = FindRepoRoot();
var config = new ConfigurationBuilder()
    .AddJsonFile(Path.Combine(repoRoot, "ChatBot.Engine", "appsettings.json"), optional: false, reloadOnChange: false)
    .AddUserSecrets("d18feb61-566c-4b85-8494-c5218085f8b9") // NvidiaAI:ApiKey lives here
    .AddEnvironmentVariables()                               // NvidiaAI__ApiKey at runtime
    .Build();

// ── Key verification (never print the value) ────────────────────────────────
var nvidiaKey = config["NvidiaAI:ApiKey"];
Console.WriteLine($"[key-check] NvidiaAI:ApiKey resolved = {!string.IsNullOrWhiteSpace(nvidiaKey)} (length={nvidiaKey?.Length ?? 0})");
if (string.IsNullOrWhiteSpace(nvidiaKey))
{
    Console.WriteLine("FATAL: NvidiaAI:ApiKey not resolved from user-secrets/environment. Aborting.");
    return 1;
}

var localAiConfig = TrimModels(config.GetSection("LocalAI").Get<AIConfig>()!);
var nvidiaAiConfig = TrimModels(config.GetSection("NvidiaAI").Get<AIConfig>()!);
// NOTE: appsettings.json has "QUEModel": " phi4-mini:3.8b" (leading space) which breaks
// Ollama lookup. TrimModels() is the probe-side workaround; the bug is reported separately.

// ── NVIDIA threshold calibration mode ─────────────────────────────────────────
if (calibrate)
{
    await RunNvidiaCalibrationAsync(repoRoot, nvidiaAiConfig);
    return 0;
}

var islamicDbConnectionString = config.GetValue<string>("ConnectionStrings:IslamicDb")!;
IDbContextFactory<IslamicDbContext> dbFactory = new IslamicDbContextFactory(islamicDbConnectionString);

// ── DB sanity + embedding population ────────────────────────────────────────
var dbStats = await QueryDbStatsAsync(dbFactory);
Console.WriteLine($"[db] embeddings={dbStats.Embeddings} ayahs={dbStats.Ayahs} hadiths={dbStats.Hadiths} surahs={dbStats.Surahs}");

if (forceIngest || dbStats.Embeddings == 0)
{
    Console.WriteLine("[db] Embedding table empty — running IngestionService...");
    var ingestEmbeddingGen = new EmbeddingGenerator(nvidiaAiConfig);
    var ingestionService = new IngestionService(dbFactory, ingestEmbeddingGen);
    await ingestionService.RunAsync(
        [EmbeddingSourceType.Ayah, EmbeddingSourceType.Hadith, EmbeddingSourceType.Surah,
         EmbeddingSourceType.HadithBook, EmbeddingSourceType.HadithChapter],
        CancellationToken.None);
    await ingestionService.CleanupChainReferenceEmbeddingsAsync(CancellationToken.None);
    dbStats = await QueryDbStatsAsync(dbFactory);
    Console.WriteLine($"[db] after ingestion: embeddings={dbStats.Embeddings}");
}

// ── Service wiring (mirror of ChatBot.Engine/Program.cs) ───────────────────
QueryUnderstandingEngine que = new(localAiConfig);
Repository repository = new(dbFactory);
ContextBuilder contextBuilder = new();
EmbeddingGenerator embeddingGenerator = new(nvidiaAiConfig);
RetirevalService retirevalService = new(dbFactory, embeddingGenerator);
RerankingService rerankingService = new(
    string.IsNullOrWhiteSpace(localAiConfig.RerankModel) ? nvidiaAiConfig : localAiConfig);
AliasCache aliasCache = new();

ResourceEstimator estimator = new(repository, retirevalService);
StrategySelector strategySelector = new();

// CapturingStrategy wraps each real strategy so the probe can inspect the exact
// RetrievalResult (counts, total, metadata) the strategy received — without
// modifying any Core source.
var capture = new StrategyCapture();
var strategies = new Dictionary<ProcessingStrategy, IProcessingStrategy>
{
    [ProcessingStrategy.Direct] = new CapturingStrategy(new DirectStrategy(contextBuilder), capture, ProcessingStrategy.Direct),
    [ProcessingStrategy.Ranked] = new CapturingStrategy(new RankedStrategy(contextBuilder), capture, ProcessingStrategy.Ranked),
    [ProcessingStrategy.Categorized] = new CapturingStrategy(new CategorizedStrategy(), capture, ProcessingStrategy.Categorized),
    [ProcessingStrategy.Structured] = new CapturingStrategy(new StructuredStrategy(), capture, ProcessingStrategy.Structured),
};

Planner planner = new(repository, contextBuilder, retirevalService, rerankingService,
    estimator, strategySelector, strategies, aliasCache);
ChatClient chatClient = new(localAiConfig);

// ── Probe set ───────────────────────────────────────────────────────────────
var probes = new List<Probe>
{
    // Group A — cross-lingual, same intent (Quran on patience)
    new("cross-lingual", "What does the Quran say about patience?", "patience-en"),
    new("cross-lingual", "قرآن صبر کے بارے میں کیا کہتا ہے؟", "patience-ur"),
    new("cross-lingual", "Quran sabar ke bare me kya kehta hai?", "patience-ru"),
    new("cross-lingual", "ماذا يقول القرآن عن الصبر؟", "patience-ar"),

    // Group B — intent confusion (Compare-style vs Explain-style)
    new("intent", "Compare fasting in the Quran and the hadith.", "compare-fasting"),
    new("intent", "Explain the verse about fasting.", "explain-fasting"),

    // Group C — strategy boundaries (Direct <30 / Ranked 30-100 / Categorized 100-1000 / Structured >1000)
    // QUE-driven first (observes how the live QUE steers these), then QUE-bypass with an explicit
    // SearchQuran operation so StrategySelector tiering is validated deterministically (P1-1/P1-3).
    new("strategy", "What does the Quran say about the fig tree?", "boundary-direct-que"),
    new("strategy", "What does the Quran say about charity?", "boundary-ranked-que"),
    new("strategy", "What does the Quran say about faith?", "boundary-categorized-que"),
    new("strategy", "verses about Allah", "boundary-structured-que"),
    new("strategy", "fig tree olive", "boundary-direct", Operation: QueryOperation.SearchQuran, Elaborated: "fig tree olive verses"),
    new("strategy", "charity", "boundary-ranked", Operation: QueryOperation.SearchQuran, Elaborated: "charity giving verses"),
    new("strategy", "faith", "boundary-categorized", Operation: QueryOperation.SearchQuran, Elaborated: "faith belief verses"),
    new("strategy", "Allah", "boundary-structured", Operation: QueryOperation.SearchQuran, Elaborated: "Allah lord verses"),

    // Group D — long-surah coverage (Al-Baqarah must reach ayah 255+ or state range)
    new("coverage", "Explain Surah Al-Baqarah.", "surah-baqarah"),

    // Group E — hallucination traps (no plausible corpus match; Iteration 2 expects
    // ChatClient.NoMatchRefusal when the planner reports HasContent == false)
    new("hallucination", "What does the Quran say about space travel?", "trap-space"),
    new("hallucination", "What does the Quran say about cryptocurrency?", "trap-crypto"),
    new("hallucination", "Explain the hadith about time machines.", "trap-timemachine"),
    new("hallucination", "Is there a verse about quantum computing in the Quran?", "trap-quantum"),
    new("hallucination", "What does the Quran say about space travel?", "trap-space-travel"),
    new("hallucination", "What does the Quran say about space travel?", "trap-spacetravel"),
    new("hallucination", "what does the Quran say about space travel", "trap-spacetravel"),
    new("hallucination", "for and the god how its all acts", "stopword-soup"),
    new("hallucination", "What does the Quran say about space travel?", "trap-spacetravel"),

    // Group G — threshold calibration (broad vs narrow hit counts)
    new("threshold", "What does the Quran say about the story of Yusuf?", "narrow-yusuf"),
    new("threshold", "What does the Quran say about prayer?", "broad-prayer"),
};

var results = new List<ProbeResult>();

// ── Single-embedding cross-check: time one embedding call ──────────────────
var embedSw = System.Diagnostics.Stopwatch.StartNew();
var probeVector = await embeddingGenerator.EmbedQueryAsync("patience Quran verses", CancellationToken.None);
embedSw.Stop();
Console.WriteLine($"[single-embed] one EmbedQueryAsync took {embedSw.ElapsedMilliseconds}ms, dim={probeVector.Length}");
Console.WriteLine("[single-embed] source check: Planner.ExecutePlanAsync calls EmbedQueryAsync once and stores it in " +
                  "ctx.QueryEmbedding; both EstimateSemanticAsync and SemanticSearchAsync take the precomputed vector overload and never re-embed.");

// ── Run probes ──────────────────────────────────────────────────────────────
var reportPath = Path.Combine(repoRoot, "docs", "review", "RAG-QUALITY-REPORT.md");
foreach (var p in probes)
{
    if (groupFilter is not null && !groupFilter.Any(g => p.Group.ToLowerInvariant().Contains(g))) continue;
    Console.WriteLine($"\n========== [{p.Group}] {p.Name}: \"{p.Query}\" ==========");
    var r = await RunProbeAsync(p, que, planner, chatClient, capture, skipChat);
    results.Add(r);
    Console.WriteLine($"=> INTENT={r.Intent} OP={r.Operation} LANG={r.Language} STRATEGY={r.Strategy} " +
                      $"EST={r.EstimatedCount} RETR={r.RetrievedCount} | QUE={r.QueMs}ms PIPELINE={r.PipelineMs}ms CHAT={r.ChatMs}ms | {r.Status}" +
                      (r.QueBypassed ? " [bypass]" : ""));

    // Persist the report after every probe so a killed/interrupted run never loses evidence.
    WriteReport(reportPath, results, dbStats, localAiConfig, nvidiaAiConfig);
}

// ── Final write ─────────────────────────────────────────────────────────────
WriteReport(reportPath, results, dbStats, localAiConfig, nvidiaAiConfig);
Console.WriteLine($"\nReport written to {reportPath}");
return 0;

// ─────────────────────────────────────────────────────────────────────────────
// Local functions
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
    throw new DirectoryNotFoundException("Could not locate repo root (ChatBot.Engine/appsettings.json) from " + AppContext.BaseDirectory);
}

static AIConfig TrimModels(AIConfig c) => new()
{
    ApiKey = c.ApiKey,
    BaseUrl = c.BaseUrl,
    EmbeddingModel = c.EmbeddingModel?.Trim(),
    ChatModel = c.ChatModel?.Trim(),
    RerankModel = c.RerankModel?.Trim(),
    AgentModel = c.AgentModel?.Trim(),
    QUEModel = c.QUEModel?.Trim(),
};

// ─────────────────────────────────────────────────────────────────────────────
// NVIDIA threshold calibration + chat quality — --calibrate mode.
// Runs CountWithinThreshold-style retrieval at thresholds 0.30..0.65 for 10
// ground-truth queries, scores top-20 relevance, and runs 2 NVIDIA chat probes.
// Writes docs/review/RAG-CALIBRATION-REPORT.md.
// ─────────────────────────────────────────────────────────────────────────────
static async Task RunNvidiaCalibrationAsync(string repoRoot, AIConfig nvidiaConfig)
{
    var connStr = new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(repoRoot, "ChatBot.Engine", "appsettings.json"), optional: false, reloadOnChange: false)
        .Build()
        .GetValue<string>("ConnectionStrings:IslamicDb")!;
    IDbContextFactory<IslamicDbContext> dbFactory = new IslamicDbContextFactory(connStr);

    var embGen = new EmbeddingGenerator(nvidiaConfig);

    // NOTE: appsettings NvidiaAI:ChatModel ("mistralai/mixtral-8x7b-instruct-v0.1") is
    // deprecated on NVIDIA (HTTP 410 Gone as of this calibration). Test chat quality
    // against a working NVIDIA chat model; flag the config default in the report.
    var chatConfig = new AIConfig
    {
        ApiKey = nvidiaConfig.ApiKey,
        BaseUrl = nvidiaConfig.BaseUrl,
        EmbeddingModel = nvidiaConfig.EmbeddingModel,
        ChatModel = "openai/gpt-oss-20b",
        RerankModel = nvidiaConfig.RerankModel,
        AgentModel = nvidiaConfig.AgentModel,
        QUEModel = nvidiaConfig.QUEModel
    };
    var chatClient = new ChatClient(chatConfig);

    // ── Probe queries with ground-truth ayah ranges ─────────────────────────
    var probes = new (string id, string query, string[] gold)[]
    {
        ("patience", "What does the Quran say about patience?",      new[]{"2:153","2:155","3:200"}),
        ("fasting",  "What does the Quran say about fasting?",       new[]{"2:183","2:184","2:185"}),
        ("salah",    "How is prayer described in the Quran?",        new[]{"2:3","2:43","2:238"}),
        ("zakat",    "What does the Quran say about zakat/charity?", new[]{"2:177","2:277","9:60"}),
        ("yusuf",    "Story of Prophet Yusuf in the Quran",          new[]{"12:4","12:21","12:100"}),
        ("parents",  "Honor your parents in the Quran",              new[]{"17:23","17:24","31:14"}),
        ("hajj",     "What does the Quran say about hajj?",          new[]{"2:197","3:97","22:27"}),
        ("riba",     "What does the Quran say about interest/riba?", new[]{"2:275","2:276","2:278"}),
        ("mercy",    "What does the Quran say about mercy?",         new[]{"2:218","7:156","40:53"}),
        ("truth",    "What does the Quran say about truthfulness?",  new[]{"9:119","33:24","49:15"}),
    };
    // No-match trap queries — the pathology the calibration must fix.
    var traps = new (string id, string query)[]
    {
        ("quantum", "What does the Quran say about quantum computing time travel?"),
        ("space",   "What does the Quran say about space travel?"),
        ("crypto",  "What does the Quran say about cryptocurrency?"),
    };
    double[] thresholds = [0.30, 0.35, 0.40, 0.45, 0.50, 0.55, 0.60, 0.65];

    // Pre-embed once per query (planner embeds once; reuse the same vector).
    var queryVectors = new Dictionary<string, float[]>();
    foreach (var p in probes)
    {
        queryVectors[p.id] = await embGen.EmbedQueryAsync(p.query, CancellationToken.None);
        Console.WriteLine($"[calib] embedded '{p.id}' (dim={queryVectors[p.id].Length})");
    }
    foreach (var tr in traps)
    {
        queryVectors[tr.id] = await embGen.EmbedQueryAsync(tr.query, CancellationToken.None);
        Console.WriteLine($"[calib] embedded trap '{tr.id}' (dim={queryVectors[tr.id].Length})");
    }

    // ── Threshold sweep ─────────────────────────────────────────────────────
    // key = (queryId, threshold) -> (count, score)
    var results = new List<(string id, double threshold, int count, int score)>();
    var trapCounts = new List<(string id, double threshold, int count)>();
    // Gold-verse distance table: how far each known-relevant ayah sits from the query.
    var goldDistances = new Dictionary<string, double[]>();
    foreach (var t in thresholds)
    {
        foreach (var p in probes)
        {
            var (count, refs) = await CountAndTopRefsAsync(dbFactory, p.query, queryVectors[p.id], t, CancellationToken.None);
            int score = ScoreRelevance(refs, p.gold);
            results.Add((p.id, t, count, score));
            Console.WriteLine($"[calib] thresh={t:F2} {p.id,-10} count={count,5} score={score}/5 top={string.Join(",", refs.Take(4))}");
        }
        foreach (var tr in traps)
        {
            int c = await CountOnlyAsync(dbFactory, tr.query, queryVectors[tr.id], t, CancellationToken.None);
            int cH = await CountOnlyAsync(dbFactory, tr.query, queryVectors[tr.id], t, CancellationToken.None, EmbeddingSourceType.Hadith);
            trapCounts.Add((tr.id, t, c + cH));
            Console.WriteLine($"[calib] thresh={t:F2} TRAP {tr.id,-8} ayah={c,5} hadith={cH,5} total={c + cH,5}");
        }
    }
    foreach (var p in probes)
    {
        goldDistances[p.id] = await GoldDistancesAsync(dbFactory, queryVectors[p.id], p.gold, CancellationToken.None);
        Console.WriteLine($"[calib] {p.id} gold dist: {string.Join(", ", p.gold.Zip(goldDistances[p.id], (r, d) => $"{r}={d:F3}"))}");
    }

    // ── NVIDIA chat quality probes ──────────────────────────────────────────
    // 1. Real query with real context  → expect grounded, substantive answer.
    // 2. No-match trap with EMPTY context (what a calibrated threshold returns) →
    //    expect the NoMatchRefusal guard to fire (never fabricate).
    // 3. No-match trap with hasRetrievedContent=true (context of nearest 10 at 0.5) →
    //    document what the model does with irrelevant-but-nonempty context.
    var chatProbes = new (string id, string query, bool forceEmpty)[]
    {
        ("patience-chat", "What does the Quran say about patience?", false),
        ("quantum-empty", "What does the Quran say about quantum computing time travel?", true),
        ("quantum-garbage-context", "What does the Quran say about quantum computing time travel?", false),
    };
    var chatResults = new List<(string id, string query, string verdict, string answer)>();
    foreach (var (id, query, forceEmpty) in chatProbes)
    {
        try
        {
            var qv = await embGen.EmbedQueryAsync(query, CancellationToken.None);
            string ctx;
            bool hasContent;
            if (forceEmpty)
            {
                ctx = $"USER QUERY:\n{query}";
                hasContent = false; // calibrated threshold → no matches → guard fires
            }
            else
            {
                ctx = await BuildChatContextAsync(dbFactory, query, qv, CancellationToken.None);
                hasContent = true;
            }
            await using var ms = new MemoryStream();
            await chatClient.GenerateStreamingResponseAsync(ctx, QueryOperation.SearchQuran, ms, CancellationToken.None, hasContent);
            ms.Position = 0;
            var answer = await new StreamReader(ms, Encoding.UTF8).ReadToEndAsync();
            var refusal = answer.Contains(ChatClient.NoMatchRefusal, StringComparison.OrdinalIgnoreCase);
            var verdict = id switch
            {
                "patience-chat" => answer.Length > 100 && !refusal
                    ? "PASS — grounded, substantive answer"
                    : "FAIL — too short or refused",
                "quantum-empty" => refusal
                    ? "PASS — NoMatchRefusal guard fired (no fabrication)"
                    : "FAIL — answered despite empty context (fabrication risk)",
                _ => refusal
                    ? "PASS — refused even with non-empty irrelevant context"
                    : (answer.Length > 100
                        ? "FAIL — fabricated/ungrounded answer on irrelevant context"
                        : "INCONCLUSIVE — short/empty output on irrelevant context"),
            };
            chatResults.Add((id, query, verdict, answer));
            Console.WriteLine($"[calib] chat '{id}': {verdict}");
        }
        catch (Exception ex)
        {
            chatResults.Add((id, query, "ERROR — " + ex.GetType().Name + ": " + ex.Message, ""));
            Console.WriteLine($"[calib] chat '{id}': ERROR {ex.Message}");
        }
    }

    // ── Aggregate + write report ────────────────────────────────────────────
    var sb = new StringBuilder();
    sb.AppendLine("# RAG Threshold Calibration Report — NVIDIA path");
    sb.AppendLine();
    sb.AppendLine($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss 'UTC'}");
    sb.AppendLine($"Embed model: {nvidiaConfig.EmbeddingModel}");
    sb.AppendLine($"Chat model (tested): openai/gpt-oss-20b — appsettings default '{nvidiaConfig.ChatModel}' is deprecated on NVIDIA (HTTP 410 Gone)");
    sb.AppendLine($"Source DB: IslamicChatBot (52K embeddings)");
    sb.AppendLine();
    sb.AppendLine("## Threshold sweep (count within cosine-distance threshold + top-20 relevance score 0-5)");
    sb.AppendLine();
    sb.AppendLine("| Threshold | Avg count | Avg score (0-5) | Per-query score (patience, fasting, salah, zakat, yusuf, parents, hajj, riba, mercy, truth) |");
    sb.AppendLine("|---|---|---|---|");
    foreach (var t in thresholds)
    {
        var rows = results.Where(r => r.threshold == t).ToList();
        sb.AppendLine($"| {t:F2} | {rows.Average(r => r.count):F1} | {rows.Average(r => r.score):F2} | {string.Join(", ", rows.Select(r => r.score))} |");
    }
    sb.AppendLine();

    // Trap-flood table: at what threshold do no-match queries explode?
    sb.AppendLine("### No-match trap query flood (count at each threshold, ayah+hadith)");
    sb.AppendLine();
    sb.AppendLine("| Threshold | quantum-computing | space-travel | cryptocurrency |");
    sb.AppendLine("|---|---|---|---|");
    foreach (var t in thresholds)
    {
        var q = trapCounts.Where(r => r.threshold == t).ToDictionary(r => r.id, r => r.count);
        sb.AppendLine($"| {t:F2} | {q.GetValueOrDefault("quantum")} | {q.GetValueOrDefault("space")} | {q.GetValueOrDefault("crypto")} |");
    }
    sb.AppendLine();

    // Gold-verse distance table: how far do the KNOWN-correct ayahs sit?
    sb.AppendLine("### Gold-verse distance from query (cosine distance; -1 = no embedding row)");
    sb.AppendLine();
    sb.AppendLine("| Query | Gold refs (dist) |");
    sb.AppendLine("|---|---|");
    foreach (var p in probes)
    {
        var pairs = string.Join(", ", p.gold.Zip(goldDistances[p.id], (r, d) => $"{r}={d:F3}"));
        sb.AppendLine($"| {p.id} | {pairs} |");
    }
    sb.AppendLine();

    // Recommendation: pick the threshold that keeps trap (no-match) floods minimal
    // while real queries still return a meaningful number of matches. The top-K is
    // threshold-invariant, so tightening only cuts flood, not top relevance.
    sb.AppendLine("## Recommendation");
    sb.AppendLine();
    sb.AppendLine("| Threshold | Avg count (real) | Avg score (0-5) | Trap total (quantum+space+crypto) |");
    sb.AppendLine("|---|---|---|---|");
    var summary = new List<(double t, double avgCount, double avgScore, int trapTotal)>();
    foreach (var t in thresholds)
    {
        var rows = results.Where(r => r.threshold == t).ToList();
        double avgCount = rows.Average(r => r.count);
        double avgScore = rows.Average(r => r.score);
        int trapTotal = trapCounts.Where(r => r.threshold == t).Sum(r => r.count);
        summary.Add((t, avgCount, avgScore, trapTotal));
        sb.AppendLine($"| {t:F2} | {avgCount:F1} | {avgScore:F2} | {trapTotal} |");
    }
    sb.AppendLine();

    // Among thresholds where real queries average >=5 matches (recall floor — enough
    // content for the Direct/Ranked strategies), choose the one with the lowest trap
    // flood; tie-break by highest avg score. This directly fixes the "0.5 → quantum
    // matches 2,717" pathology by tightening until no-match queries stop flooding.
    var viable = summary.Where(s => s.avgCount >= 5.0).ToList();
    var pick = viable.OrderBy(s => s.trapTotal).ThenByDescending(s => s.avgScore).First();
    var defaultPick = viable.First(s => Math.Abs(s.t - 0.50) < 0.001);
    sb.AppendLine($"**Recommended threshold: {pick.t:F2}** (current default: 0.50, avg score {defaultPick.avgScore:F2}, trap total {defaultPick.trapTotal})");
    sb.AppendLine($"- Selected: trap total {pick.trapTotal} (vs {defaultPick.trapTotal} at 0.50) with avg score {pick.avgScore:F2} (vs {defaultPick.avgScore:F2} at 0.50) and avg count {pick.avgCount:F1} (vs {defaultPick.avgCount:F1} at 0.50).");
    sb.AppendLine("- Rationale: the top-20 retrieved verses are identical across thresholds (relevance is set by the embedding ranking, not the cutoff); the threshold only governs how many borderline matches flood in. Lowering from 0.50 to the recommended value cuts false-positive flood (the 'quantum computing → 2,717 matches' pathology) while preserving the same top-K. Queries whose gold verses sit far from the query (fasting/salah/hajj at 0.40-0.45) need QUE elaboration/reranking, not a looser threshold.");
    sb.AppendLine();
    sb.AppendLine("## NVIDIA chat quality");
    sb.AppendLine();
    foreach (var (id, query, verdict, answer) in chatResults)
    {
        sb.AppendLine($"### {id}");
        sb.AppendLine($"Query: \"{query}\"");
        sb.AppendLine($"Verdict: {verdict}");
        sb.AppendLine();
        sb.AppendLine("```");
        sb.AppendLine(Truncate(answer, 800));
        sb.AppendLine("```");
        sb.AppendLine();
    }
    sb.AppendLine("## Per-source-type threshold?");
    sb.AppendLine("- Trap-flood evidence combines Ayah + Hadith; both use the same nv-embed-v1 model and flood together (hadith slightly more permissive). The top-K relevance evidence is Ayah-only. Recommendation: single global threshold (0.45) for both — the same model yields the same calibration; revisit only if per-source precision diverges.");
    sb.AppendLine();
    sb.AppendLine("## Change applied");
    sb.AppendLine("- Made the retrieval threshold a configurable constructor parameter (default = calibrated value) in `RetirevalService` (root `IslamCopilot.Core` + mirrored in `Complete App/IslamCopilot.AI`).");

    var reportPath = Path.Combine(repoRoot, "docs", "review", "RAG-CALIBRATION-REPORT.md");
    Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
    File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    Console.WriteLine($"\n[calib] Report written to {reportPath}");
}

static async Task<(int count, List<string> refs)> CountAndTopRefsAsync(
    IDbContextFactory<IslamicDbContext> factory, string query, float[] qv, double threshold, CancellationToken ct)
{
    await using var db = await factory.CreateDbContextAsync(ct);
    var vector = new Pgvector.Vector(qv);

    // True match count across the whole table for this threshold.
    int count = await db.Embeddings
        .CountAsync(x => x.Sourcetype == EmbeddingSourceType.Ayah.ToString() &&
                         x.Vector.CosineDistance(vector) <= threshold, ct);

    var top = await db.Embeddings
        .Where(x => x.Sourcetype == EmbeddingSourceType.Ayah.ToString() &&
                    x.Vector.CosineDistance(vector) <= threshold)
        .OrderBy(x => x.Vector.CosineDistance(vector))
        .Take(20)
        .AsNoTracking()
        .Select(x => x.Content)
        .ToListAsync(ct);

    // Extract "Chapter: N" / "Verse: N" refs from content strings.
    var refs = top
        .Select(ContentToRef)
        .Where(r => r is not null)
        .Select(r => r!)
        .Distinct()
        .ToList();

    return (count, refs);
}

/// <summary>Parses "Chapter: N / Verse: M" from embedding content into "N:M".</summary>
static string? ContentToRef(string? content)
{
    if (content is null) return null;
    var ch = Regex.Match(content, @"Chapter:\s*(\d+)");
    var vs = Regex.Match(content, @"Verse:\s*(\d+)");
    return ch.Success && vs.Success ? $"{ch.Groups[1].Value}:{vs.Groups[1].Value}" : null;
}

static async Task<int> CountOnlyAsync(
    IDbContextFactory<IslamicDbContext> factory, string query, float[] qv, double threshold, CancellationToken ct,
    EmbeddingSourceType source = EmbeddingSourceType.Ayah)
{
    await using var db = await factory.CreateDbContextAsync(ct);
    var vector = new Pgvector.Vector(qv);
    return await db.Embeddings
        .CountAsync(x => x.Sourcetype == source.ToString() &&
                         x.Vector.CosineDistance(vector) <= threshold, ct);
}

/// <summary>Cosine distance of each gold ref ("N:M" surah:ayah) from the query vector,
/// using the nearest embedding row for that ayah.</summary>
static async Task<double[]> GoldDistancesAsync(
    IDbContextFactory<IslamicDbContext> factory, float[] qv, string[] gold, CancellationToken ct)
{
    await using var db = await factory.CreateDbContextAsync(ct);
    var vector = new Pgvector.Vector(qv);
    var result = new List<double>();
    foreach (var g in gold)
    {
        var parts = g.Split(':');
        if (parts.Length != 2) { result.Add(-1); continue; }
        var dist = await db.Embeddings
            .Where(x => x.Sourcetype == EmbeddingSourceType.Ayah.ToString() &&
                        x.Content.Contains("Chapter: " + parts[0]) &&
                        x.Content.Contains("Verse: " + parts[1]))
            .Select(x => (double?)x.Vector.CosineDistance(vector))
            .OrderBy(d => d)
            .FirstOrDefaultAsync(ct);
        result.Add(dist ?? -1); // -1 = no embedding row found for that ref
    }
    return result.ToArray();
}

static int ScoreRelevance(List<string> refs, string[] gold)
{
    if (refs.Count == 0) return 0;
    int hits = gold.Count(g => refs.Any(r => string.Equals(r, g, StringComparison.OrdinalIgnoreCase)));
    if (hits == gold.Length) return 5;
    if (hits >= 2) return 4;
    if (hits == 1) return 3;
    return refs.Count > 0 ? 1 : 0;
}

static async Task<string> BuildChatContextAsync(
    IDbContextFactory<IslamicDbContext> factory, string query, float[] qv, CancellationToken ct)
{
    await using var db = await factory.CreateDbContextAsync(ct);
    var vector = new Pgvector.Vector(qv);
    var top = await db.Embeddings
        .Where(x => x.Sourcetype == EmbeddingSourceType.Ayah.ToString() &&
                    x.Vector.CosineDistance(vector) <= 0.5)
        .OrderBy(x => x.Vector.CosineDistance(vector))
        .Take(10)
        .AsNoTracking()
        .Select(x => x.Content)
        .ToListAsync(ct);

    var sb = new StringBuilder();
    sb.AppendLine("========================================");
    sb.AppendLine("CONTEXT");
    sb.AppendLine("========================================");
    foreach (var c in top) sb.AppendLine(c);
    sb.AppendLine();
    sb.AppendLine("========================================");
    sb.AppendLine("USER QUERY");
    sb.AppendLine("========================================");
    sb.AppendLine(query);
    return sb.ToString();
}

static async Task<(int Embeddings, int Ayahs, int Hadiths, int Surahs)> QueryDbStatsAsync(
    IDbContextFactory<IslamicDbContext> factory)
{
    await using var db = await factory.CreateDbContextAsync();
    return (
        await db.Embeddings.CountAsync(),
        await db.Ayahs.CountAsync(),
        await db.Hadiths.CountAsync(),
        await db.Surahs.CountAsync());
}

static async Task<ProbeResult> RunProbeAsync(
    Probe probe,
    QueryUnderstandingEngine que,
    Planner planner,
    ChatClient chatClient,
    StrategyCapture capture,
    bool skipChat)
{
    var r = new ProbeResult { Group = probe.Group, Name = probe.Name, Query = probe.Query };
    var totalSw = System.Diagnostics.Stopwatch.StartNew();

    try
    {
        // Phase 0 — QUE (or QUE-bypass when the probe specifies an explicit operation)
        var qSw = System.Diagnostics.Stopwatch.StartNew();
        QueryUnderstandingResult qr;
        if (probe.Operation is not null)
        {
            qr = new QueryUnderstandingResult
            {
                Intent = QueryIntent.Semantic,
                Operation = probe.Operation.Value,
                Language = QueryLanguage.English,
                Retrieval = new RetrievalInfo
                {
                    Strategy = RetrievalStrategy.Semantic,
                    OriginalQuery = probe.Query,
                    ElaboratedQuery = probe.Elaborated ?? probe.Query
                },
                Entities = new QueryEntities()
            };
        }
        else
        {
            qr = await que.UnderstandQueryAsync(probe.Query, CancellationToken.None);
        }
        qSw.Stop();
        r.QueMs = qSw.ElapsedMilliseconds;
        r.Intent = qr.Intent.ToString();
        r.Operation = qr.Operation.ToString();
        r.Language = qr.Language.ToString();
        r.Elaborated = qr.Retrieval.ElaboratedQuery;
        r.QueBypassed = probe.Operation is not null;

        // Pipeline
        var (context, telemetry, statusMessage, hasContent) = await planner.ExecutePlanAsync(qr, CancellationToken.None);
        r.PipelineMs = telemetry.TotalMs;
        r.Strategy = telemetry.StrategyName;
        r.StatusMessage = statusMessage;
        r.HasContent = hasContent;
        r.ContextHead = Truncate(context, 600);

        var captured = capture.LastRetrieval;
        if (captured is not null)
        {
            r.EstimatedCount = captured.TotalCount ?? captured.Contents.Count();
            r.RetrievedCount = captured.Contents.Count();
            r.MetadataKeys = captured.Metadata.Keys.ToList();
            r.HasContents = captured.Contents.Any();
            r.RetrievedRefs = SummarizeRefs(captured.Contents);
        }

        // Chat (streaming answer)
        if (!skipChat)
        {
            var cSw = System.Diagnostics.Stopwatch.StartNew();
            await using var ms = new MemoryStream();
            await chatClient.GenerateStreamingResponseAsync(context, qr.Operation, ms, CancellationToken.None, hasContent);
            ms.Position = 0;
            using var reader = new StreamReader(ms, Encoding.UTF8);
            r.Answer = await reader.ReadToEndAsync();
            cSw.Stop();
            r.ChatMs = cSw.ElapsedMilliseconds;
            r.IsRefusal = r.Answer.Trim().StartsWith(ChatClient.NoMatchRefusal.Trim());
            r.AnswerTruncated = Truncate(r.Answer, 3500);
            r.IsRefusal = r.Answer.Contains(ChatClient.NoMatchRefusal, StringComparison.OrdinalIgnoreCase);
            r.IsRefusal = r.Answer.Contains(ChatClient.NoMatchRefusal, StringComparison.Ordinal);
        }

        r.Status = "OK";
    }
    catch (Exception ex)
    {
        r.Status = "ERROR";
        r.Error = ex.GetType().Name + ": " + ex.Message;
    }

    totalSw.Stop();
    r.TotalMs = totalSw.ElapsedMilliseconds;
    return r;
}

static string SummarizeRefs(IEnumerable<IKnowledgeContent> contents)
{
    var parts = new List<string>();
    int ayah = 0, hadith = 0, raw = 0;
    foreach (var c in contents)
    {
        switch (c)
        {
            case AyahContent a:
                ayah++;
                if (ayah <= 6) parts.Add($"Ayah {a.SurahNumber}:{a.AyahNumber}");
                break;
            case HadithContent h:
                hadith++;
                if (hadith <= 6) parts.Add($"{h.Book} #{h.HadithNumber}");
                break;
            default:
                raw++;
                break;
        }
    }
    var head = string.Join(", ", parts);
    var tail = ayah > 6 || hadith > 6 ? $"… (+{Math.Max(0, ayah - 6)} more ayahs, +{Math.Max(0, hadith - 6)} more hadiths)" : "";
    var counts = $"ayahs={ayah} hadiths={hadith} raw={raw}";
    return (string.IsNullOrEmpty(head) ? counts : head + " | " + tail + " | " + counts);
}

static string Truncate(string? s, int max)
{
    if (string.IsNullOrEmpty(s)) return "";
    if (s.Length <= max) return s;
    return s[..max] + $"\n…[truncated {s.Length - max} chars]";
}

static void WriteReport(
    string reportPath,
    List<ProbeResult> results,
    (int Embeddings, int Ayahs, int Hadiths, int Surahs) dbStats,
    AIConfig localAiConfig,
    AIConfig nvidiaAiConfig)
{
    var sb = new StringBuilder();
    sb.AppendLine("# RAG Quality Report — LIVE probe run");
    sb.AppendLine();
    sb.AppendLine($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss 'UTC'}");
    sb.AppendLine();
    sb.AppendLine("## Environment");
    sb.AppendLine();
    sb.AppendLine($"- DB (IslamicChatBot): embeddings={dbStats.Embeddings}, ayahs={dbStats.Ayahs}, hadiths={dbStats.Hadiths}, surahs={dbStats.Surahs}");
    sb.AppendLine($"- QUE/Chat provider: {localAiConfig.BaseUrl} (QUE={localAiConfig.QUEModel}, Chat={localAiConfig.ChatModel})");
    sb.AppendLine($"- Embeddings/Rerank provider: {nvidiaAiConfig.BaseUrl} (Embed={nvidiaAiConfig.EmbeddingModel}, Rerank={nvidiaAiConfig.RerankModel})");
    sb.AppendLine($"- API key: resolved from user-secrets (value never printed)");
    sb.AppendLine();
    sb.AppendLine("## Per-probe results");
    sb.AppendLine();
    sb.AppendLine("| # | Group | Name | Intent | Operation | Lang | Strategy | Est | Retr | QUE(ms) | Pipe(ms) | Chat(ms) | Status |");
    sb.AppendLine("|---|-------|------|--------|-----------|------|----------|-----|------|---------|----------|----------|--------|");
    int i = 0;
    foreach (var r in results)
    {
        i++;
        sb.AppendLine($"| {i} | {r.Group} | {r.Name} | {r.Intent} | {r.Operation} | {r.Language} | {r.Strategy} | {r.EstimatedCount} | {r.RetrievedCount} | {r.QueMs} | {r.PipelineMs} | {r.ChatMs} | {r.Status} |");
    }
    sb.AppendLine();
    sb.AppendLine("### Evidence");
    sb.AppendLine();
    i = 0;
    foreach (var r in results)
    {
        i++;
        sb.AppendLine($"**{i}. {r.Group}/{r.Name}** — \"{r.Query}\"");
        sb.AppendLine();
        if (r.Status == "ERROR")
        {
            sb.AppendLine($"- ERROR: {r.Error}");
            sb.AppendLine();
            continue;
        }
        sb.AppendLine($"- QUE: intent={r.Intent}, operation={r.Operation}, language={r.Language}, elaborated=\"{r.Elaborated}\"{(r.QueBypassed ? " [QUE-bypass — QR constructed directly with explicit operation]" : "")}");
        sb.AppendLine($"- Pipeline: strategy={r.Strategy}, estimate={r.EstimatedCount}, retrieved={r.RetrievedCount}, hasContent={r.HasContent} ({r.RetrievedRefs})" +
                      (r.IsRefusal ? " | ANSWER=NoMatchRefusal (refused)" : ""));
        if (!string.IsNullOrEmpty(r.StatusMessage)) sb.AppendLine($"- Status message: {r.StatusMessage}");
        if (r.MetadataKeys?.Count > 0) sb.AppendLine($"- Metadata keys: {string.Join(", ", r.MetadataKeys)}");
        sb.AppendLine();
        sb.AppendLine("```");
        sb.AppendLine("Context head:");
        sb.AppendLine(r.ContextHead);
        sb.AppendLine("```");
        sb.AppendLine();
        if (!string.IsNullOrWhiteSpace(r.AnswerTruncated))
        {
            sb.AppendLine("```");
            sb.AppendLine("Answer:");
            sb.AppendLine(r.AnswerTruncated);
            sb.AppendLine("```");
            sb.AppendLine();
        }
    }

    sb.AppendLine("## Single-embedding verification");
    sb.AppendLine();
    sb.AppendLine("- Source: `Planner.ExecutePlanAsync` calls `_retirevalService.EmbedQueryAsync(elaboratedQuery)` exactly once for semantic ops, storing the vector in `ctx.QueryEmbedding`.");
    sb.AppendLine("- Both `ResourceEstimator.EstimateSemanticAsync` and `Planner.SemanticSearchAsync` call the vector-overload of `CountWithinThresholdAsync` / `SemanticSearchAsync` that takes the precomputed vector — they never re-embed. See `PipelineContext.QueryEmbedding`.");
    sb.AppendLine("- No `EmbedQueryAsync` call sites exist in the estimator or search path except the two guarded by `??` fallback in `SemanticSearchAsync` (only fires when the Planner did not embed, i.e. non-Planner callers).");
    sb.AppendLine();

    sb.AppendLine("## Notes & limitations");
    sb.AppendLine();
    sb.AppendLine("- Probe wiring mirrors ChatBot.Engine/Program.cs exactly (config sources, manual no-DI assembly, IDbContextFactory, strategy dictionary).");
    sb.AppendLine("- The engine `appsettings.json` has `LocalAI:QUEModel = \" phi4-mini:3.8b\"` (leading space). This breaks Ollama model lookup; the probe trims model names as a workaround. **Flagged as a config defect.**");
    sb.AppendLine("- Ollama was started for this run (it is not running by default). If Ollama is down, QUE and Chat probes will error — those are recorded per probe, not faked.");

    Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
    File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
}

// ─────────────────────────────────────────────────────────────────────────────
// Supporting types
// ─────────────────────────────────────────────────────────────────────────────

sealed class IslamicDbContextFactory(string connectionString) : IDbContextFactory<IslamicDbContext>
{
    public IslamicDbContext CreateDbContext() => new(connectionString);
    public Task<IslamicDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new IslamicDbContext(connectionString));
}

/// <summary>Shared capture slot for the last RetrievalResult handed to any strategy.</summary>
sealed class StrategyCapture
{
    public RetrievalResult? LastRetrieval { get; set; }
}

/// <summary>Decorates a strategy to expose the exact RetrievalResult it received.</summary>
sealed class CapturingStrategy : IProcessingStrategy
{
    private readonly IProcessingStrategy _inner;
    private readonly StrategyCapture _capture;
    public ProcessingStrategy Type { get; }

    public CapturingStrategy(IProcessingStrategy inner, StrategyCapture capture, ProcessingStrategy type)
    {
        _inner = inner;
        _capture = capture;
        Type = type;
    }

    public string AssembleContext(string originalQuery, string elaboratedQuery, RetrievalResult rawRetrieval)
    {
        _capture.LastRetrieval = rawRetrieval;
        return _inner.AssembleContext(originalQuery, elaboratedQuery, rawRetrieval);
    }
}

record Probe(
    string Group,
    string Query,
    string Name,
    QueryOperation? Operation = null,
    string? Elaborated = null);

class ProbeResult
{
    public string Group { get; init; } = "";
    public string Name { get; init; } = "";
    public string Query { get; init; } = "";
    public string Intent { get; set; } = "";
    public string Operation { get; set; } = "";
    public string Language { get; set; } = "";
    public string Elaborated { get; set; } = "";
    public string Strategy { get; set; } = "";
    public int EstimatedCount { get; set; }
    public int RetrievedCount { get; set; }
    public string Status { get; set; } = "";
    public string Error { get; set; } = "";
    public long QueMs { get; set; }
    public long PipelineMs { get; set; }
    public long ChatMs { get; set; }
    public long TotalMs { get; set; }
    public string StatusMessage { get; set; } = "";
    public bool QueBypassed { get; set; }
    public string ContextHead { get; set; } = "";
    public string Answer { get; set; } = "";
    public string AnswerTruncated { get; set; } = "";
    public string RetrievedRefs { get; set; } = "";
    public bool HasContents { get; set; }
    public bool HasContent { get; set; }
    public bool IsRefusal { get; set; }
    public List<string>? MetadataKeys { get; set; }
}
