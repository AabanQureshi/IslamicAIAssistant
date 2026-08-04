# IslamCopilot Review Report

Cross-solution review of the RAG chatbot over Quran/Hadith/Tafsir (engine `Smart Islamic Chat Bot.slnx` + app `Complete App/IslamCopilot.sln`). Merges the output of 10 parallel specialist review agents into a single prioritized findings report.

**Date:** 2026-08-02

**Methodology:** Ten specialist review agents ran in parallel against source: dotnet build/debug engineer (actual `dotnet build` runs), Islamic-content domain expert, RAG pipeline auditor, MSBuild reviewer, architect/docs auditor, UI/UX reviewer, cross-cutting code reviewer, security auditor, QA/test-gap analyst, and performance analyzer. Findings were merged from `docs/review/findings.json`. Severity counts: **138 findings — 2 blocker, 32 high, 62 medium, 32 low, 10 info**.

---

## Executive summary

The codebase is structurally sound — both solutions have valid project lists, the app solution compiles cleanly (0 errors, 88 warnings, all MAUI-only analyzer noise), the no-DI engine wiring is complete, and no duplicate-type conflicts exist. The core problem is a wide gap between **intent and execution** across the RAG pipeline and the app: expensive vector searches, an uncalibrated similarity threshold, a rerank cap that destroys strategy volume, dead diversity code, and silent fallback paths that quietly return wrong or incomplete answers. On top of that sit one hard build failure, live production credentials committed in source and git history, and a UI that is part-stock-template and part-unwired.

Top themes:

1. **One build blocker + one runtime blocker.** The engine solution does not compile (`AddEnvironmentVariables` package missing), and every semantic query is a full sequential vector scan because no pgvector index exists.
2. **Secrets are committed.** A live NVIDIA API key (value redacted) sits in two `appsettings.Development.json` files and in git history; a DB password is hardcoded in `IslamicDbContext.OnConfiguring` and appsettings.
3. **The RAG pipeline silently degrades.** QUE advertises operations the enum cannot parse, a hard `Take(150)` truncates whole-surah answers, the rerank cap of 25 hollows out Categorized/Structured strategies, MMR diversity is dead code, and the fixed 0.5 cosine threshold is uncalibrated and shared across estimate/alias/retrieval.
4. **Correctness is not guarded by tests.** The engine solution has zero tests; the app tests cover only the duplicated AI fork and several are self-referential or DB-dependent.
5. **Three divergent copies of the engine core** exist (root `IslamCopilot.Core`, an orphaned `Complete App/IslamCopilot.Core`, and the live `IslamCopilot.AI` fork), so fixes applied to one do not propagate.

**Single most important finding:** the engine build blocker at `ChatBot.Engine/Program.cs:16` — `dotnet build` of the primary solution fails outright, so the engine harness, QUE, Planner, and pipeline cannot run or be verified until one package reference is added.

---

## Blockers

### B1 — Engine solution build fails: `AddEnvironmentVariables` missing package
`dotnet build 'Smart Islamic Chat Bot.slnx'` FAILED with 1 error / 12 warnings. Program.cs(16) CS1061: `'IConfigurationBuilder' has no 'AddEnvironmentVariables'`.
- **File:** `ChatBot.Engine/Program.cs:16`
- **Detail:** `ChatBot.Engine.csproj` has no `PackageReference` for `Microsoft.Extensions.Configuration.EnvironmentVariables` — it has zero PackageReferences, only the ProjectReference to `IslamCopilot.Core`, and Core's `Microsoft.Extensions.Configuration.*` references do not include the EnvironmentVariables assembly. The "read NvidiaAI ApiKey from env var" commit (a692c26) added the call without the package.
- **Fix:** Add `<PackageReference Include="Microsoft.Extensions.Configuration.EnvironmentVariables" Version="10.0.10" />` to `ChatBot.Engine.csproj` (or add it to `IslamCopilot.Core` and let it flow transitively).

### B2 — No pgvector index: every cosine query is a full sequential scan
SemanticSearchAsync, CountWithinThresholdAsync, and FindAliasesAsync all filter on `x.Vector.CosineDistance(vector) <= threshold`, but neither `IslamicDbContext` nor the app's `IslamCopilotDbContext` defines an HNSW/IVFFlat index on the vector column — only a btree `ix_embedding_source`. With 40K+ hadiths split into chunks (~100K rows), every search AND every estimate probe scans every vector; latency grows linearly.
- **File:** `IslamCopilot.Core/Retrieval/RetirevalService.cs:50`
- **Detail:** VERIFIED — `OnModelCreating` defines only `ix_embedding_source`, no vector index.
- **Fix:** `CREATE INDEX ON embedding USING hnsw (vector vector_cosine_ops)`; mirror in both `OnModelCreating` methods so EF migrations keep it.

---

## Master findings table

Sorted by severity (blocker -> high -> medium -> low -> info), then by lens (build, content, rag, msbuild, arch, uiux, code, sec, qa, perf).

| Severity | Lens | Title | File:line | Fix |
|---|---|---|---|---|
| blocker | build | Engine solution build fails: AddEnvironmentVariables missing package | ChatBot.Engine/Program.cs:16 | Add PackageReference Microsoft.Extensions.Configuration.EnvironmentVariables to ChatBot.Engine.csproj (or transitively via Core) |
| blocker | perf | No pgvector index: every cosine query is a full sequential scan | IslamCopilot.Core/Retrieval/RetirevalService.cs:50 | CREATE INDEX hnsw (vector vector_cosine_ops); mirror in both OnModelCreating methods |
| high | build | Repository.GetAliasesAsync can return null where non-null string is declared | IslamCopilot.Core/Data/Repository.cs:363 | Change return type to Task<string?> and null-guard the call site |
| high | content | Chain-reference cleanup deletes legitimate hadith embeddings | IslamCopilot.Core/Ingestion/IngestionService.cs:518 | Guard on short length + real-content signal; reuse Planner.IsChainReferenceOnly predicate instead of bare substring match |
| high | content | Narrator/scholar queries return wrong hadiths | IslamCopilot.Core/Planner/Planner.cs:271 | Add Scholar ingestion + filter narrator fields, or reject narrator-only queries |
| high | rag | QUE operation vocabulary out of sync with QueryOperation enum; Compare*/Unknown silently degrade to generic search | IslamCopilot.Core/ChatClients/QueryUnderstandingEngine.cs:71-74 | Add Compare* ops to enum+PromptCatalog+Planner, or restrict prompt; make JSON fallback use None not SearchQuran |
| high | rag | MMR diversity filter is dead code: never fires | IslamCopilot.Core/Planner/Strategies/RankedStrategy.cs:32-38 | Apply MMR over hydrated items or move into SemanticSearchAsync pre-hydration; size rerank to strategy budget |
| high | rag | ExplainSurah silently truncates large surahs to 150 ayahs and can overflow context | IslamCopilot.Core/Data/Repository.cs:12,125-170 | Token-aware cap; chunk across turns or emit partial-coverage warning |
| high | rag | No vector ANN index: full-table cosine scans on every semantic query | IslamCopilot.Core/Data/IslamicDbContext.cs:75 | HNSW/IVFFlat index on vector; cache query embedding across Estimate+Execute |
| high | rag | No input-token budget or truncation anywhere in context assembly | IslamCopilot.Core/Builder/ContextBuilder.cs:20-46 | Assemble with token budget; truncate per-item tafsir; append 'remaining results truncated' marker |
| high | rag | Categorized/Structured summaries computed from rerank-trimmed subset, not the estimated population | IslamCopilot.Core/Planner/Strategies/CategorizedStrategy.cs:39-48 | Pass ResourceEstimate for totals; compute Structured top categories via DB GROUP BY |
| high | rag | Rerank ordering likely a silent no-op (logit vs logits) and discards half of results unconditionally | IslamCopilot.Core/Retrieval/RerankerService.cs:70-76,111-118 | Deserialize logits; assert scores vary; per-strategy budget instead of keep-half |
| high | msbuild | Complete App IslamCopilot.Core copy is orphaned; app RAG is a fork (IslamCopilot.AI) | Complete App/IslamCopilot.Core/IslamCopilot.Core.csproj | Delete the dead copy or wire IslamCopilot.AI to it; consolidate to one pipeline |
| high | msbuild | Debug build hangs on tailwind --watch | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal/IslamCopilot.WebPortal.csproj | Remove watch target from MSBuild; run watch manually; dev (non-minified) pass for Debug |
| high | uiux | Chat autoscroll scrolls window, not the message container | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Pages/Chat/ChatPage.razor:143 | Scroll the captured container ref / scrollIntoView on each token |
| high | uiux | Mobile nav is dead: hamburger unwired, sidebar can't open | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Layout/MainLayout.razor:4 | Hold open state in MainLayout; pass Open + OnToggleMenu; scrim + Escape-to-close |
| high | uiux | ChatComposer unconditional keydown preventDefault blocks typing | Complete App/IslamCopilot.Platform/IslamCopilot.Razor/Components/Features/ChatComposer.razor:7 | Conditional preventDefault only for Enter without Shift |
| high | uiux | MAUI app is the unmodified stock template | Complete App/IslamCopilot.MauiNativeApp/Views/MainPage.xaml:12 | Build the real mobile surface or remove mobile from ship scope |
| high | code | Rerank truncates results to <=25 before strategy assembly, destroying strategy volume | IslamCopilot.Core/Retrieval/RerankerService.cs:70 | Cap/select per chosen strategy; or compute counts from estimator |
| high | code | QUE system prompt advertises operations not in the QueryOperation enum | IslamCopilot.Core/ChatClients/QueryUnderstandingEngine.cs:72 | Add enum members + Planner wiring, or remove from prompt |
| high | code | MaxCount=150 hard cap silently truncates long surah explanations | IslamCopilot.Core/Data/Repository.cs:166 | Let selected strategy control volume; page ayahs for Categorized/Structured |
| high | code | Semantic search materializes ALL within-threshold vectors and POSTs them to rerank uncapped | IslamCopilot.Core/Retrieval/RetirevalService.cs:60 | Cap top-K (100-200); derive counts from CountWithinThresholdAsync |
| high | sec | Live NVIDIA API key hardcoded in Complete App appsettings.Development.json | Complete App/IslamCopilot.WebAPI/appsettings.Development.json:17 | Delete key (value redacted) from both appsettings.Development.json; read from env/user-secrets; rotate key |
| high | qa | Root engine solution has no test project: entire RAG pipeline untested | Smart Islamic Chat Bot.slnx:1 | Add IslamCopilot.Core.Tests xUnit project to the slnx |
| high | qa | MmrFilter diversity ordering is effectively unasserted | Complete App/IslamCopilot.Tests/Planner/MmrFilterTests.cs:26 | Add case with count > maxResults where diversity pick is observable; assert boundary |
| high | qa | Ingestion keyset pagination has zero tests; infinite-loop/truncation mutations survive | IslamCopilot.Core/Ingestion/IngestionService.cs:83 | Integration test seeding 120 rows; assert 120 embeddings; re-run 0; exact-multiple case |
| high | qa | Chain-reference hadith filter (IsChainReferenceOnly) untested | IslamCopilot.Core/Planner/Planner.cs:369 | Extract to internal static; assert short-kept-out/long-kept-in/normal-kept |
| high | qa | Semantic retrieval threshold 0.5 and rerank trigger (>20) untested | IslamCopilot.Core/Retrieval/RetirevalService.cs:14 | Boundary tests at 0.49/0.50/0.51; rerank at 21 vs 20 |
| high | qa | CreditCalculator.DebitAsync idempotency untested; double-debit bug would pass | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Features/AI/Chat/CreditCalculator.cs:51 | Integration test: debit twice same ReferenceId, assert one row + one decrement |
| high | perf | Semantic query runs the full vector scan twice and embeds the query twice | IslamCopilot.Core/Planner/ResourceEstimator.cs:107 | Fetch top-N once; memoize query embedding per request |
| high | perf | Alias ingestion does one AnyAsync DB round trip per alias (N+1) | IslamCopilot.Core/Ingestion/IngestionService.cs:256 | Batch-fetch existing tuples in one query; filter in memory |
| high | perf | Chain-reference cleanup materializes all IDs then runs ~40 separate DELETEs | IslamCopilot.Core/Ingestion/IngestionService.cs:551 | One ExecuteDelete whose predicate is a subquery |
| high | perf | Fire-and-forget Task.Run keeps a scoped ingestion service alive past the request scope | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Features/Admin/Ingestion/IngestionServerDataService.cs:28 | IHostedService/BackgroundService with IServiceScopeFactory; serialize triggers |
| high | perf | ListingServerDataService always calls sync ToList; async branch is dead code | Complete App/IslamCopilot.Common/IslamCopilot.Server.Data/Services/ListingServerDataService.cs:37 | Use ToListAsync + AsNoTracking; pass CancellationToken |
| medium | build | Repository hydration projections assign possible-null into non-nullable DTO props | IslamCopilot.Core/Data/Repository.cs:30 | Null-coalesce projected values or make DTO props nullable + guard |
| medium | content | Fixed 0.5 cosine threshold filters valid multilingual matches | IslamCopilot.Core/Retrieval/RetirevalService.cs:14 | Per-language/per-source threshold; no-threshold top-k fallback |
| medium | content | Ranked strategy MMR diversity pass is unreachable dead code | IslamCopilot.Core/Planner/Strategies/RankedStrategy.cs:34 | Apply MMR on hydrated typed items with real rerank logit |
| medium | content | Hadith reference filters are non-unique without a book qualifier | IslamCopilot.Core/Data/Repository.cs:186 | Require book qualifier; deterministic ordering; disambiguation prompt |
| medium | content | ExplainSurah is truncated for long surahs | IslamCopilot.Core/Data/Repository.cs:166 | Raise/paginate fetch; cap response by summary+metadata; state ayah range |
| medium | content | Tafsir scholar attribution is lost | IslamCopilot.Core/Data/Repository.cs:76 | Carry Scholar (and Translator) through AyahContent into context |
| medium | content | No surah/ayah bounds validation | IslamCopilot.Core/Data/Repository.cs:133 | Validate against Surah.TotalAyahs; structured not-found; empty-context guard |
| medium | rag | elaboratedQuery truncation keeps the 8 shortest terms; stopword-biased | IslamCopilot.Core/ChatClients/QueryUnderstandingEngine.cs:168-179 | Strip stopwords, keep longest/distinctive terms; align prompt (50) with code |
| medium | rag | Cross-lingual gap: English-only corpus but QUE never told to emit English keywords | IslamCopilot.Core/Ingestion/IngestionService.cs:75-99 | Mandate English for elaboratedQuery in QUE prompt |
| medium | rag | No-match path ineffective: context is never actually empty | IslamCopilot.Core/ChatClients/PromptCatalog.cs:184 | Emit 'NO RESULTS FOUND IN PROVIDED SOURCES' marker or short-circuit |
| medium | rag | One hardcoded cosine threshold (0.5) drives count-estimate, alias resolution, retrieval | IslamCopilot.Core/Retrieval/RetirevalService.cs:14,31,50,87 | Calibrate on dev set; top-K + post-filter; looser threshold for estimate |
| medium | rag | Chain-reference filtering is language-naive; cleanup pass can delete legitimate hadiths | IslamCopilot.Core/Planner/Planner.cs:369-406 | Check English source text with >120 guard regardless of query language; prune patterns |
| medium | rag | ExplainAyah prompt lacks the grounding clause; no post-hoc citation verification | IslamCopilot.Core/ChatClients/PromptCatalog.cs:40-50 | Add ONLY-context clause; verify citations against retrieved sources |
| medium | rag | Hydration fallback silently produces citation-less chunks | IslamCopilot.Core/Planner/Planner.cs:358-361 | Drop chunk on hydration miss or attach source id |
| medium | rag | QUE entities.chapter is untyped in schema but int? in code; retrieval.strategy hint never read | IslamCopilot.Core/ChatClients/QueryUnderstandingEngine.cs:89-95 | Type the schema field; optionally consult Retrieval.Strategy in Planner |
| medium | rag | Ingestion: N+1 alias existence checks; SourceId dedup; trailing batch uncounted | IslamCopilot.Core/Ingestion/IngestionService.cs:256-263 | Batch checks; dedup by (SourceId, ContentHash); count final flush |
| medium | msbuild | npm install on every build; lockfile uncommitted | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal/IslamCopilot.WebPortal.csproj | Commit package-lock.json; npm ci; skip when node_modules present; warn not fail |
| medium | msbuild | Aspire wiring incomplete; stray AppHost packages | Complete App/IslamCopilot.AppHost/AppHost.cs | Add infra resources + WithReference or document external infra; remove stray packages |
| medium | msbuild | 4 csproj.user files committed to git | Complete App/IslamCopilot.MauiNativeApp/IslamCopilot.MauiNativeApp.csproj.user | git rm --cached; gitignore *.user |
| medium | msbuild | Ancient Microsoft.AspNetCore.Http.Abstractions 2.3.11 | Complete App/IslamCopilot.Base/IslamCopilot.Framework/IslamCopilot.Framework.csproj | Delete PackageReference; rely on Razor SDK framework reference |
| medium | uiux | Gold #C9A84C Arabic text on white ~2.3:1 contrast | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Pages/Quran/QuranReader.razor:34 | Darken gold for light surfaces (e.g. #8A6A1F) or use text-indigo |
| medium | uiux | CitationChip gold-on-gold ~1.9:1 contrast | Complete App/IslamCopilot.Platform/IslamCopilot.Razor/Components/Features/CitationChip.razor:2 | Dark text on light accent pill; add border |
| medium | uiux | Errors swallowed; empty vs error states conflated app-wide | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Pages/Quran/QuranIndex.razor:46 | Track error flag; role=alert banner with Retry |
| medium | uiux | No skip-to-content link | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Layout/MainLayout.razor:7 | First-tabstop skip link to #main-content |
| medium | uiux | Hidden off-canvas sidebar links remain keyboard-tabbable | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Layout/Sidebar.razor:1 | Toggle inert + aria-hidden with Open |
| medium | uiux | Dark-mode toggle does nothing (zero dark: classes compiled) | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Pages/Account/Settings.razor:23 | Implement dark: variants or remove toggle |
| medium | uiux | ChatComposer textarea has no accessible name | Complete App/IslamCopilot.Platform/IslamCopilot.Razor/Components/Features/ChatComposer.razor:2 | Add aria-label |
| medium | uiux | Feedback star-rating selection never announced | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Pages/Feedback.razor:19 | role=radiogroup + aria-checked, or aria-pressed |
| medium | uiux | text-charcoal-light ~3.4:1 on white for small body text | Complete App/IslamCopilot.Platform/IslamCopilot.Razor/Components/Features/PlanCard.razor:24 | Use text-charcoal-mid for text |
| medium | uiux | Landing subscribe form is a dead no-op with unlabeled input | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Pages/Landing.razor:233 | Implement handler or remove form; add label |
| medium | uiux | Sidebar color tokens undefined, absent from compiled CSS | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Layout/Sidebar.razor:13 | Define sidebar-text/sidebar-label tokens in tailwind.config.js |
| medium | uiux | Dashboard Continue Reading shows hardcoded fabricated data | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Pages/Dashboard.razor:104 | Fetch real last-read ayah or drop widget |
| medium | code | MMR diversity pass is dead code in every copy of the pipeline | IslamCopilot.Core/Planner/Strategies/RankedStrategy.cs:32 | Run MMR on hydrated DTO list before rerank cap; or remove dead code |
| medium | code | Semantic queries embed the same elaborated query twice (estimate + execute) | IslamCopilot.Core/Planner/ResourceEstimator.cs:107 | Embed once; pass vector / cache by string |
| medium | code | Alias-resolution failure nulls out the user's book/topic/scholar filter | IslamCopilot.Core/Planner/Planner.cs:292 | Return original value on miss instead of null |
| medium | code | MetadataLookup without boundary filter dumps every Quran metadata row | IslamCopilot.Core/Data/Repository.cs:341 | Short-circuit to GetAyahMetadataAsync; guard to one boundary type |
| medium | code | Credit debit is not idempotent and has a lost-update race on CreditsRemaining | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Features/AI/Chat/CreditCalculator.cs:60 | Stable referenceId (userId+sessionId+message hash); atomic UPDATE with CreditsRemaining >= @c |
| medium | code | Project-rule violation: EF navigation properties used for joins | IslamCopilot.Core/Data/Repository.cs:28 | Rewrite with explicit join clauses onto flat entities |
| medium | code | Root IslamCopilot.Core injects DbContext directly, violating IDbContextFactory rule | IslamCopilot.Core/Data/Repository.cs:13 | Route engine data access through IDbContextFactory<IslamicDbContext> |
| medium | code | IslamCopilot.Core exists in three divergent copies; app copy is dead | Complete App/IslamCopilot.Core/IslamCopilot.Core.csproj:9 | Delete the dead copy; keep single canonical pipeline |
| medium | code | RerankingService hardcodes the NVIDIA rerank endpoint; breaks LocalAI swap | IslamCopilot.Core/Retrieval/RerankerService.cs:10 | Read endpoint from AIConfig.BaseUrl; inject IHttpClientFactory; skip when LocalAI |
| medium | code | ChatSessionService context-cache and sequence updates race under concurrent turns | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Features/AI/Chat/ChatSessionService.cs:93 | Per-session SemaphoreSlim or single-row UPDATE; DB-side append |
| medium | sec | Rotate committed NVIDIA API key: still in git history | Complete App/IslamCopilot.WebAPI/appsettings.Development.json:17 | Rotate at provider (value redacted); scrub history (git filter-repo/BFG) or accept risk |
| medium | sec | 2FA codes and password-reset tokens written to application logs in plaintext | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Services/Email/LoggingEmailSender.cs:20 | Wire real email provider; never log bodies |
| medium | sec | Email-confirmation requirement is not enforced at registration or login | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Features/Auth/AuthServerDataService.cs:56 | Gate token issuance on EmailConfirmed; real confirmation flow |
| medium | sec | Raw exception message returned to clients by ErrorHandlerMiddleware | Complete App/IslamCopilot.Common/IslamCopilot.Server.Data/Services/ErrorHandlerMiddleware.cs:43 | Log full exception server-side; return generic body |
| medium | sec | JWT signing key falls back to a well-known constant in Development | Complete App/IslamCopilot.WebAPI/Program.cs:164 | Require Jwt:Key from config/user-secrets in every env; fail startup if missing |
| medium | sec | Hardcoded PostgreSQL connection string with credentials in IslamicDbContext.OnConfiguring | Complete App/IslamCopilot.Core/Data/IslamicDbContext.cs:37 | Remove OnConfiguring override; config-only connection string |
| medium | qa | TextChunker has the trickiest pure logic and zero tests | IslamCopilot.Core/Utilities/TextChunker.cs:5 | Chunker tests: 1-chunk pass-through, 2-chunk no-punctuation, no backward overlap |
| medium | qa | Categorized/Structured strategies untested; token-safety and truncation off-by-one | Complete App/IslamCopilot.AI/Planner/Strategies/StructuredStrategy.cs:18 | Assert Structured totals-no-detail; Categorized 'Showing the 10' + grouping |
| medium | qa | Planner.ExecutePlanAsync wiring untested | IslamCopilot.Core/Planner/Planner.cs:47 | Planner tests with fakes: strategy name, context, status message, rerank at 21 vs 20 |
| medium | qa | ResourceEstimator per-operation branches untested | IslamCopilot.Core/Planner/ResourceEstimator.cs:24 | Assert Greeting 0, MetadataLookup 1, fallback 5, Search proxies count |
| medium | qa | IdentityOptions password test asserts a re-implementation, not the registered policy | Complete App/IslamCopilot.Tests/Auth/IdentityOptionsTests.cs:51 | Exercise the real PasswordValidator / registered IdentityOptions |
| medium | qa | GoogleOAuthProvider audience enforcement untested | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Features/Auth/OAuth/GoogleOAuthProvider.cs:22 | Test ValidateIdTokenAsync: wrong audience rejected, correct ClientId accepted |
| medium | qa | QUE elaboratedQuery cap (8 terms / 100 chars) untested | IslamCopilot.Core/ChatClients/QueryUnderstandingEngine.cs:154 | Test re-truncation to <=100 chars / <=8 terms |
| medium | qa | ModelRouter and CitationEngine (pure tier/citation logic) untested | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Features/AI/Chat/ModelRouter.cs:11 | Assert cheap/premium/standard mapping; citation formats |
| medium | perf | SemanticSearchAsync materializes the whole candidate set then dedups client-side | IslamCopilot.Core/Retrieval/RetirevalService.cs:63 | Push per-SourceId dedup into SQL; Take ceiling before materializing |
| medium | perf | Rerank receives an unbounded candidate list | IslamCopilot.Core/Planner/Planner.cs:310 | Cap candidates (50-100) before RerankAsync |
| medium | perf | MmrFilter recomputes word sets O(selected x remaining) per apply | IslamCopilot.Core/Retrieval/MmrFilter.cs:40 | Precompute word sets into an array |
| medium | perf | Engine manual wiring shares one long-lived DbContext across query + ingestion | ChatBot.Engine/Program.cs:37 | Register IDbContextFactory; short-lived context per operation |
| medium | perf | Ingestion embeds chunks strictly sequentially; one HTTP round trip at a time | IslamCopilot.Core/Ingestion/IngestionService.cs:437 | Parallel.ForEachAsync with bounded concurrency; preserve flush semantics |
| medium | perf | RerankingService owns a raw HttpClient with a 300s timeout | IslamCopilot.Core/Retrieval/RerankerService.cs:12 | Inject named HttpClient via IHttpClientFactory |
| low | build | Engine Program.cs binds both AI configs from the same NvidiaAI section | ChatBot.Engine/Program.cs:18 | Collapse to single AIConfig or honor LocalAI; document both consts |
| low | build | Planner.cs(105) CS8600 nullability noise on HadithNumber interpolation | IslamCopilot.Core/Planner/Planner.cs:105 | Tighten QueryEntities.HadithNumber typing or null-coalesce |
| low | content | QUE prompt advertises operations missing from the enum | IslamCopilot.Core/ChatClients/QueryUnderstandingEngine.cs:73 | Add Compare* to enum+Planner or remove from prompt |
| low | content | Resource estimate is computed on unresolved aliases | IslamCopilot.Core/Planner/Planner.cs:61 | Resolve aliases before estimate (or recompute after) |
| low | content | Hadith ingestion excludes books with null/0 Hadithscount | IslamCopilot.Core/Ingestion/IngestionService.cs:158 | Drop the Hadithscount>0 predicate |
| low | content | Re-ingestion dedup never backfills partially-chunked sources | IslamCopilot.Core/Ingestion/IngestionService.cs:116 | Dedup per-chunk (SourceId+Content) |
| low | content | Surah titles lack Urdu/Roman-Urdu column | IslamCopilot.Core/Models/Entities/Surah.cs:9 | Add nameurdu column; seed; include in alias embeddings |
| low | msbuild | Redundant direct StackExchange.Redis 2.8.16 | Complete App/IslamCopilot.WebAPI/IslamCopilot.WebAPI.csproj | Drop direct pin; let it flow transitively |
| low | msbuild | Unsubstituted {{projectNameLower}} placeholder in package.json | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal/package.json | Hardcode the real package name |
| low | msbuild | node_modules not ignored | .gitignore | Add node_modules/ |
| low | msbuild | Npgsql EF version drift (10.0.2 vs 10.0.3) | Complete App/IslamCopilot.Common/IslamCopilot.Server.Data/IslamCopilot.Server.Data.csproj | Unify to same version |
| low | msbuild | Legacy Microsoft.Maui.Controls.Compatibility reference | Complete App/IslamCopilot.MauiNativeApp/IslamCopilot.MauiNativeApp.csproj | Remove unless a Compatibility control is used |
| low | arch | CLAUDE.md claims no test projects, but IslamCopilot.Tests exists | CLAUDE.md:9 | Update CLAUDE.md; add run command; empty .github/workflows = no CI pipelines |
| low | arch | App DB is PostgreSQL, not SQL Server; AppDbContext/Product gone | CLAUDE.md:33 | Rewrite 'Two databases' section to a single Postgres schema |
| low | arch | 'Two databases' is now one schema; cross-context coupling undocumented | CLAUDE.md:30 | Document consolidation as ADR; state migration ownership |
| low | arch | Core duplication is worse than documented: three engine variants | CLAUDE.md:62 | Delete dead copy or wire up; document IslamCopilot.AI as app engine |
| low | arch | Products CRUD feature deleted; scaffolding docs describe a removed feature | CLAUDE.md:58 | Describe SliceFactory generically; remove stale Products prefix branch |
| low | arch | ADR omits key implementation decisions | docs/02-Architecture/Architecture Decisions.md:1 | Extend ADR with implementation-level decisions + tradeoffs |
| low | uiux | Nav toggle renders a home icon, not a menu glyph | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Layout/TopBar.razor:6 | Add 'menu' icon and use for nav toggle |
| low | uiux | Literal x glyph used as 'not included' icon | Complete App/IslamCopilot.Platform/IslamCopilot.Razor/Components/Features/PlanCard.razor:23 | Replace with SVG AppIcon |
| low | uiux | Raw ex.Message surfaced to the chat user | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Pages/Chat/ChatPage.razor:121 | Log exception; friendly provider-agnostic message |
| low | uiux | Leftover scaffolding and unused assets | Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal.Client/Layout/NavMenu.razor:1 | Delete unused pages and unlinked CSS assets |
| low | code | Assistant message persisted before the unverified suffix is appended | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Features/AI/Chat/AiChatServerDataService.cs:78 | Compute and append suffix before persisting |
| low | code | Ingestion progress/statistics undercount the final partial batch | IslamCopilot.Core/Ingestion/IngestionService.cs:453 | Report actual count from final flush |
| low | code | Root ChatClient builds an unused responseText buffer; never disposes StreamWriter | IslamCopilot.Core/ChatClients/ChatClient.cs:36 | Remove buffer; using/dispose the writer |
| low | code | GetAyahMetadataAsync dereferences qe.Surah/qe.Ayah without null guards | IslamCopilot.Core/Data/Repository.cs:294 | Bail out unless both set; skip in ExplainAyah path |
| low | code | QUE enforced truncation threshold (100) disagrees with prompt penalty (50) | IslamCopilot.Core/ChatClients/QueryUnderstandingEngine.cs:155 | Align code threshold with prompt; trim to 3-8 terms consistently |
| low | code | AiChatController has no error handling around the SSE stream | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Controllers/AI/AiChatController.cs:35 | Emit SSE error/done on failure; pass RequestAborted |
| low | qa | RefreshTokenServiceTests require a live PostgreSQL and fail hard when absent | Complete App/IslamCopilot.Tests/Auth/RefreshTokenServiceTests.cs:18 | Gate DB-dependent tests behind Skip.If marker |
| low | perf | GetHadithsAsync loads an entire book with no pagination | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Features/Knowledge/KnowledgeServerDataService.cs:203 | Skip/Take pagination; project selected language columns |
| low | perf | Chat turn persistence does ~6 sequential DB round trips | Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Features/AI/Chat/AiChatServerDataService.cs:74 | Reuse one DbContext; combine context-cache appends |
| low | perf | Reference operations run the same filtered query twice (exact COUNT then fetch) | IslamCopilot.Core/Planner/ResourceEstimator.cs:78 | Skip estimate COUNT for reference lookups; derive from fetched set |
| info | build | App solution build succeeds (0 errors / 88 warnings) | Complete App/IslamCopilot.sln:0 | None required; migrate CS0618 calls when MAUI UI next touched |
| info | build | No-DI engine wiring: all service dependencies satisfied | ChatBot.Engine/Program.cs:41 | None; blocker is the missing package, not DI |
| info | build | Two IslamCopilot.Core copies: no source drift, no duplicate-type conflict | Complete App/IslamCopilot.Core:0 | Optional: align package versions / share Directory.Packages.props |
| info | build | Both solutions' project lists match disk | Smart Islamic Chat Bot:0 | None |
| info | arch | Committed NVIDIA API key claim stale; DB password still committed | CLAUDE.md:28 | Update doc; remove committed DB password |
| info | arch | Script/ data-source folder missing from repo | CLAUDE.md:47 | Remove/correct the Script/ reference |
| info | arch | pgvector threshold 0.5 and rerank >20 are undocumented magic numbers | IslamCopilot.Core/Retrieval/RetirevalService.cs:14 | Document rationale in RAG docs; make configurable |
| info | arch | No-DI engine wiring undocumented; contradicts docs principle | docs/02-Architecture/System Architecture.md:7 | Add ADR entry for manual-wiring choice |
| info | arch | docs/ tree unreferenced by CLAUDE.md | CLAUDE.md:11 | Add Docs section pointing at docs/ and the ADR |
| info | arch | DB password committed in two places; Secrets Management doc incomplete | IslamCopilot.Core/Data/IslamicDbContext.cs:37 | Move connection string to configuration; document credential handling |

---

## Per-lens findings

### dotnet-build-debug-engineer
Lens scope: real `dotnet build` of both solutions, compile-warning triage, and no-DI wiring verification.

**Blocker**
- **B1 — Engine solution build fails: AddEnvironmentVariables missing package** — `ChatBot.Engine/Program.cs:16`. `dotnet build 'Smart Islamic Chat Bot.slnx'` failed with 1 error / 12 warnings. Fix: add `Microsoft.Extensions.Configuration.EnvironmentVariables` (or flow transitively via Core).

**High**
- **GetAliasesAsync can return null where non-null string is declared** — `IslamCopilot.Core/Data/Repository.cs:363`. Nullable DB column projected into `Task<string>` return. Fix: return `Task<string?>`, null-guard call site.

**Medium**
- **Hydration projections assign possible-null into non-nullable DTO props** — `IslamCopilot.Core/Data/Repository.cs:30`. CS8601 cluster (lines 30,33,35,69,152,196,199,201). Fix: null-coalesce or make props nullable + guard in ContextBuilder.

**Low**
- **Program.cs binds both AI configs from the same NvidiaAI section** — `ChatBot.Engine/Program.cs:18`. `localAiConfig` does not read LocalAI; dead toggle. Fix: collapse to one binding or honor LocalAI.
- **Planner.cs(105) CS8600 nullability noise** — `IslamCopilot.Core/Planner/Planner.cs:105`. Benign; tighten `HadithNumber` typing.

**Info**
- App solution build succeeds (0 errors / 88 warnings, all MAUI-only analyzer noise).
- No-DI engine wiring: every dependency satisfied; no unwired service.
- Two Core copies: byte-identical source, only package versions differ (EF 10.0.9 vs 10.0.10, M.E.AI 10.7.0 vs 10.8.3, Npgsql 10.0.2 vs 10.0.3).
- Both solutions' project lists match disk; no stale entries.

### islamic-content-expert
Lens scope: correctness of Quran/Hadith/Tafsir retrieval semantics and citation integrity.

**High**
- **Chain-reference cleanup deletes legitimate hadith embeddings** — `IslamCopilot.Core/Ingestion/IngestionService.cs:518`. CONFIRMED. Bare substring `Contains` matches normal isnads (every Sunan Ibn Majah hadith opens "It was narrated from X"); whole books wiped from the vector index. Fix: length guard + real-content signal, reuse `IsChainReferenceOnly` predicate.
- **Narrator/scholar queries return wrong hadiths** — `IslamCopilot.Core/Planner/Planner.cs:271`. CONFIRMED. No Scholar embeddings ingested; filter uses `Book.Writername`, not narrator fields. "Hadiths narrated by Abu Hurairah" returns unrelated hadiths. Fix: add Scholar ingestion and narrator-field filters, or reject narrator-only queries.

**Medium**
- **Fixed 0.5 cosine threshold filters valid multilingual matches** — `RetirevalService.cs:14`. PLAUSIBLE. Cross-language queries fall beyond 0.5; can empty retrieval or mis-select Direct.
- **Ranked strategy MMR diversity pass is unreachable dead code** — `RankedStrategy.cs:34`. CONFIRMED. Hydration replaces `EmbeddingRetrievalContent` before assembly; MMR skipped, near-duplicates flood context.
- **Hadith reference filters are non-unique without a book qualifier** — `Repository.cs:186`. CONFIRMED. "Explain Hadith 1" returns arbitrary cross-book rows. Fix: require book qualifier, deterministic ordering.
- **ExplainSurah is truncated for long surahs** — `Repository.cs:166`. CONFIRMED. Take(150) + CategorizedStrategy top-10 → Al-Baqarah answered from 10 verses.
- **Tafsir scholar attribution is lost** — `Repository.cs:76`. CONFIRMED. Scholar dropped at projection; LLM presents one opinion as the tafsir.
- **No surah/ayah bounds validation** — `Repository.cs:133`. CONFIRMED. Out-of-range refs produce empty context; ExplainAyah/Surah prompts lack the empty-context guard, so the LLM can invent content.

**Low**
- QUE prompt advertises operations missing from the enum (`QueryUnderstandingEngine.cs:73`).
- Resource estimate computed on unresolved aliases (`Planner.cs:61`) — alias-based refs select Direct.
- Hadith ingestion excludes books with null/0 Hadithscount (`IngestionService.cs:158`).
- Re-ingestion dedup never backfills partially-chunked sources (`IngestionService.cs:116`).
- Surah titles lack Urdu/Roman-Urdu column (`Surah.cs:9`).

### rag-pipeline-audit
Lens scope: end-to-end audit of the QUE -> Planner -> retrieval -> strategy -> context-assembly pipeline.

**High**
- **H1 — QUE operation vocabulary out of sync with QueryOperation enum** — `QueryUnderstandingEngine.cs:71-74`. Compare*/Unknown in prompt but not enum; JsonStringEnumConverter throws, falls back to generic SearchQuran. Fix: add ops or restrict prompt; fallback to None.
- **H2 — MMR diversity filter is dead code** — `RankedStrategy.cs:32-38`. Hydration + rerank trim to <=25 make the OfType branch empty. Fix: MMR over hydrated items.
- **H3 — ExplainSurah silently truncates large surahs to 150 ayahs and can overflow context** — `Repository.cs:12,125-170`. Ayatul Kursi (255) silently dropped; 150 items exceed mixtral 32K. Fix: token-aware cap + partial-coverage warning.
- **H4 — No vector ANN index** — `IslamicDbContext.cs:75`. Only btree ix_embedding_source; every search + estimate probe scans ~100K rows. Fix: HNSW index, per-sourcetype partial.
- **H5 — No input-token budget or truncation anywhere in context assembly** — `ContextBuilder.cs:20-46`. Full tafsir always included; can exceed model window. Fix: token budget + per-item truncation + marker.
- **H6 — Categorized/Structured summaries computed from rerank-trimmed subset** — `CategorizedStrategy.cs:39-48`. Status says '200 matching' but strategy reports ~25. Fix: use ResourceEstimate; GROUP BY for Structured.
- **H7 — Rerank ordering likely a silent no-op (logit vs logits)** — `RerankerService.cs:70-76,111-118`. API returns "logits"; code maps "logit", so score may be 0 for all. Plus keep-half rule drops results even in Direct range. Fix: verify field; per-strategy budget.

**Medium**
- M1 — elaboratedQuery truncation keeps the 8 shortest terms (stopword-biased); prompt says 50, code truncates at 100 (`QueryUnderstandingEngine.cs:168-179`).
- M2 — English-only corpus but QUE never told to emit English keywords; Urdu/Arabic keywords embed poorly (`IngestionService.cs:75-99`).
- M3 — No-match path ineffective; ContextBuilder always emits CONTEXT headers so the empty guard never fires (`PromptCatalog.cs:184`).
- M4 — One hardcoded 0.5 threshold drives estimate, alias resolution, and retrieval with no calibration/fallback (`RetirevalService.cs:14,31,50,87`).
- M5 — Chain-reference filtering is language-naive (checks query-language translation); cleanup pass can delete legitimate hadiths (`Planner.cs:369-406`, `IngestionService.cs:516-521`).
- M6 — ExplainAyah prompt lacks the grounding clause and citation verification (`PromptCatalog.cs:40-50`).
- M7 — Hydration fallback produces citation-less chunks (`Planner.cs:358-361`).
- M8 — QUE entities.chapter is untyped in schema but int? in code; Retrieval.Strategy hint never read (`QueryUnderstandingEngine.cs:89-95`).
- M9 — Ingestion N+1 alias checks; SourceId-level dedup can't pick up re-chunking; final partial batch uncounted (`IngestionService.cs:256-263,323-331,174-184,139-140`).

### msbuild-reviewer
Lens scope: project files, targets, and MSBuild behavior across both solutions.

**High**
- **App Core copy orphaned; app RAG is a fork (IslamCopilot.AI)** — `Complete App/IslamCopilot.Core/IslamCopilot.Core.csproj`. No project references it; the app uses `IslamCopilot.AI`. Fix: delete or wire up.
- **Debug build hangs on tailwind --watch** — `WebPortal.csproj`. `WatchTailwindCSS` runs `--watch` which never exits, blocking MSBuild Exec forever. Fix: remove watch from the build; dev non-minified pass for Debug.

**Medium**
- **npm install on every build; package-lock.json uncommitted** — `WebPortal.csproj`. Non-deterministic resolution; fresh clone offline fails. Fix: commit lockfile, `npm ci`, skip when node_modules present, warn not fail.
- **Aspire wiring incomplete** — `AppHost.cs`. No Postgres/SqlServer/Redis resources modeled; stray MessagePack 2.5.301 and Microsoft.OpenApi 3.9.0 package refs. Fix: add infra resources or document external; remove stray refs.
- **4 csproj.user files committed to git** — `MauiNativeApp.csproj.user`. Machine-specific config churns. Fix: `git rm --cached`, gitignore `*.user`.
- **Ancient Microsoft.AspNetCore.Http.Abstractions 2.3.11** — `Framework.csproj`. Razor SDK already supplies it. Fix: delete the ref.

**Low**
- Redundant direct StackExchange.Redis 2.8.16 (`WebAPI.csproj`).
- Unsubstituted `{{projectNameLower}}` placeholder (`package.json`).
- node_modules not ignored (`.gitignore`).
- Npgsql EF version drift 10.0.2 vs 10.0.3 (`Server.Data.csproj`).
- Legacy Maui Compatibility reference (`MauiNativeApp.csproj`).

### architect
Lens scope: docs/CLAUDE.md drift, ADR coverage, and architecture decision documentation.

**Low**
- CLAUDE.md claims no test projects, but `IslamCopilot.Tests` exists (untracked xunit suite); `.github/workflows/` exists but is empty (`CLAUDE.md:9`).
- App DB is PostgreSQL, not SQL Server; AppDbContext/Product/ProductType/ProductStatus deleted (`CLAUDE.md:33`).
- 'Two databases' is now one Postgres schema — cross-context coupling undocumented; migration ownership unclear (`CLAUDE.md:30`).
- Core duplication is worse than documented: three engine variants, `Complete App/IslamCopilot.Core` unreferenced (`CLAUDE.md:62`).
- Products CRUD feature deleted repo-wide, but scaffolding docs describe it; stale 'Products' branch in `PlacementGuidanceService.cs` (`CLAUDE.md:58`).
- ADR omits key implementation decisions (app-DB consolidation, cosine 0.5, rerank >20, MMR, no-DI wiring, SliceFactory, Core duplication) (`docs/02-Architecture/Architecture Decisions.md:1`).

**Info**
- Committed NVIDIA key claim stale (key was removed in a692c26, now env-var); DB password still committed (`CLAUDE.md:28`).
- Script/ data-source folder missing from repo (`CLAUDE.md:47`).
- pgvector 0.5 and rerank >20 undocumented magic numbers (`RetirevalService.cs:14`).
- No-DI engine wiring undocumented; contradicts System Architecture.md DI principle (`docs/02-Architecture/System Architecture.md:7`).
- docs/ tree (16 folders) unreferenced by CLAUDE.md (`CLAUDE.md:11`).
- DB password committed in two places; Secrets Management doc covers JWT keys only (`IslamicDbContext.cs:37`).

### ui-ux-reviewer
Lens scope: WebPortal + MAUI UI/UX and accessibility. **All findings are PASS: STATIC (LIVE UNVERIFIED)** — this lens did not run a live browser pass.

**High**
- **Chat autoscroll scrolls window, not the message container** — `ChatPage.razor:143`. `window.scrollTo(0,999999)` while messages live in an inner `max-height:60vh; overflow-y:auto` container; captured `scrollContainer` ref never used. Streamed tokens render off-screen.
- **Mobile nav is dead** — `MainLayout.razor:4`. `<Sidebar/>`/`<TopBar/>` rendered with no parameters; `TopBar.OnToggleMenu` never set, `Sidebar.Open` stays false.
- **ChatComposer unconditional keydown preventDefault blocks typing** — `ChatComposer.razor:7`. Every key default prevented; `@bind="Text"` never updates for normal typing.
- **MAUI app is the unmodified stock template** — `MainPage.xaml:12`. dotnet_bot.png, VanillaSlice scaffold, Home/About/Settings shell; no Quran/Hadith/Chat surface.

**Medium**
- Gold #C9A84C on white ~2.3:1 (`QuranReader.razor:34`, plus SurahCard/HadithCard/Dashboard/Landing).
- CitationChip gold-on-gold ~1.9:1 (`CitationChip.razor:2`).
- Errors swallowed; empty vs error states conflated app-wide (`QuranIndex.razor:46`).
- No skip-to-content link (`MainLayout.razor:7`).
- Hidden off-canvas sidebar links remain keyboard-tabbable (`Sidebar.razor:1`).
- Dark-mode toggle does nothing; zero dark: classes compiled (`Settings.razor:23`).
- ChatComposer textarea has no accessible name (`ChatComposer.razor:2`).
- Feedback star-rating selection never announced (`Feedback.razor:19`).
- text-charcoal-light ~3.4:1 for small body text (`PlanCard.razor:24`, `SettingRow.razor:8`).
- Landing subscribe form is a dead no-op with unlabeled input (`Landing.razor:233`).
- Sidebar color tokens undefined, absent from compiled CSS (`Sidebar.razor:13`).
- Dashboard Continue Reading shows hardcoded fabricated data (`Dashboard.razor:104`).

**Low**
- Nav toggle renders a home icon (`TopBar.razor:6`).
- Literal x glyph as 'not included' icon (`PlanCard.razor:23`).
- Raw ex.Message surfaced to the chat user (`ChatPage.razor:121`).
- Leftover scaffolding and unused assets (NavMenu.razor, Auth.razor, 4 unlinked CSS files).

### code-reviewer
Lens scope: cross-cutting bug/logic review of both solutions.

> Cross-cutting bug/logic review of both solutions: rerank cap of 25 destroys Categorized/Structured strategy volume, QUE prompt advertises operations missing from the QueryOperation enum (silent fallback to generic search), hard Take(150) truncates full-surah explanations, MMR diversity pass is dead code in every copy, and there are three divergent IslamCopilot.Core copies (the Complete App/IslamCopilot.Core one is unreferenced).

**High**
- **Rerank truncates results to <=25 before strategy assembly** — `RerankerService.cs:70`. Categorized/Structured never receive their selected volume; 'Total matches: 25' vs status 'thousands'.
- **QUE prompt advertises operations not in the enum** — `QueryUnderstandingEngine.cs:72`. Compare*/Unknown cause JsonException, swallowed, silent fallback to SearchQuran.
- **MaxCount=150 hard cap truncates long surah explanations** — `Repository.cs:166`. Al-Baqarah explained from 150/286 ayahs; contradicts strategy boundaries.
- **Semantic search materializes ALL within-threshold vectors and POSTs them to rerank uncapped** — `RetirevalService.cs:60`. Thousands of chunks serialized into one NVIDIA POST (300s timeout) to count them.

**Medium**
- MMR diversity pass is dead code in every copy (`RankedStrategy.cs:32`).
- Semantic queries embed the same elaborated query twice (`ResourceEstimator.cs:107`).
- Alias-resolution failure nulls out the user's book/topic/scholar filter, broadening to all hadiths (`Planner.cs:292`).
- MetadataLookup without a boundary filter dumps ~600 metadata rows into context (`Repository.cs:341`).
- Credit debit is not idempotent and has a lost-update race on CreditsRemaining (`CreditCalculator.cs:60`).
- Project-rule violation: nav-property joins instead of explicit LINQ joins (`Repository.cs:28`).
- Root Core injects DbContext directly, violating IDbContextFactory rule (`Repository.cs:13`).
- Three divergent Core copies; app copy unreferenced dead duplicate (`IslamCopilot.Core.csproj:9`).
- RerankingService hardcodes the NVIDIA endpoint, breaking the LocalAI swap; undisposed HttpClient (`RerankerService.cs:10`).
- ChatSessionService context-cache and sequence updates race under concurrent turns (`ChatSessionService.cs:93`).

**Low**
- Assistant message persisted before unverified suffix appended, so DB and streamed text diverge (`AiChatServerDataService.cs:78`).
- Ingestion progress undercounts the final partial batch (`IngestionService.cs:453`).
- Root ChatClient builds an unused responseText buffer; StreamWriter never disposed (`ChatClient.cs:36`).
- GetAyahMetadataAsync dereferences qe.Surah/qe.Ayah without null guards (`Repository.cs:294`).
- QUE truncation threshold (100) disagrees with prompt penalty (50) (`QueryUnderstandingEngine.cs:155`).
- AiChatController has no SSE error handling; mid-stream exceptions hang the client (`AiChatController.cs:35`).

### security-auditor
Lens scope: secrets, auth, token handling, and error leakage (re-run with hardened guardrails).

> Security audit (re-run with hardened guardrails, safety classifier offline but findings spot-verified): a LIVE NVIDIA API key sits in both Complete App appsettings.Development.json files (the engine copy was cleaned but the app copies were not) and in git history; JWT signing falls back to a well-known constant in Development; 2FA/reset tokens are logged in plaintext by the logging email transport; email confirmation is not enforced at registration/login; ErrorHandlerMiddleware leaks raw exception messages; PG credentials are hardcoded in OnConfiguring.

**High**
- **Live NVIDIA API key hardcoded in Complete App appsettings.Development.json** — `Complete App/IslamCopilot.WebAPI/appsettings.Development.json:17` (and `WebPortal/appsettings.Development.json:7`). VERIFIED present in both; copied into bin/Debug outputs. Fix: delete, read from env/user-secrets, rotate. (Key value redacted.)

**Medium**
- **Rotate committed NVIDIA API key (still in git history)** — same files; anyone cloning history extracts a valid billing key. Fix: rotate + scrub history (git filter-repo/BFG).
- **2FA codes and password-reset tokens logged in plaintext** — `LoggingEmailSender.cs:20`. Logging transport writes full rendered HTML body; 10-minute 2FA codes readable by any log reader.
- **Email confirmation not enforced** — `AuthServerDataService.cs:56`. `RequireConfirmedAccount=true` but RegisterAsync issues tokens immediately; attacker registers arbitrary email and gets a working session + free 100-credit subscription.
- **Raw exception message returned to clients** — `ErrorHandlerMiddleware.cs:43`. HTTP 500 with exception.Message; EF exceptions can embed connection strings; runs before authorization.
- **JWT signing key falls back to a well-known constant in Development** — `WebAPI/Program.cs:164`. Public constant 'dev-only-insecure-key-for-local-development-do-not-use-in-prod' enables token forgery incl. Admin role.
- **Hardcoded PostgreSQL connection string with credentials** — `Complete App/IslamCopilot.Core/Data/IslamicDbContext.cs:37` (also root copy + appsettings.Development.json). Bakes DB credentials into source; overrides configured connection string.

### qa-engineer
Lens scope: test-coverage audit via pseudo-mutation.

> Test coverage audit via pseudo-mutation: the root engine solution has ZERO tests for the entire RAG pipeline (QUE, Planner, strategies, retrieval, ingestion, TextChunker, context building). Existing IslamCopilot.Tests cover only the duplicated app AI copy, and several of those are weak. Pseudo-mutation shows MMR ordering, ingestion keyset pagination, the 0.5 cosine threshold, credit-debit idempotency, and the Google OAuth audience check are all unasserted. A 10-item prioritized test plan was proposed.

**High**
- **Root engine solution has no test project** — `Smart Islamic Chat Bot.slnx:1`. Planner, ResourceEstimator, strategies, retrieval, ingestion, QUE, TextChunker 0% covered in the engine copy.
- **MmrFilter diversity ordering effectively unasserted** — `MmrFilterTests.cs:26`. All 3 items fit within maxResults 3, so mutations to the MMR score still pass.
- **Ingestion keyset pagination has zero tests** — `IngestionService.cs:83`. `>` to `>=` flips cause infinite loops; `<` to `<=` truncates; all survive.
- **Chain-reference filter (IsChainReferenceOnly) untested** — `Planner.cs:369`. Dropping a pattern or flipping the 120 guard re-admits junk rows.
- **Semantic threshold 0.5 and rerank trigger (>20) untested** — `RetirevalService.cs:14`. Sign flips go undetected.
- **CreditCalculator.DebitAsync idempotency untested** — `CreditCalculator.cs:51`. Removing the idempotency check doubles debits and no test fails.

**Medium**
- TextChunker has zero tests (`TextChunker.cs:5`) — the exact logic that previously infinite-looped.
- Categorized/Structured strategies untested (`StructuredStrategy.cs:18`).
- Planner.ExecutePlanAsync wiring untested (`Planner.cs:47`).
- ResourceEstimator branches untested (`ResourceEstimator.cs:24`).
- IdentityOptions password test asserts a re-implementation, not the registered policy (`IdentityOptionsTests.cs:51`).
- GoogleOAuthProvider audience enforcement untested (`GoogleOAuthProvider.cs:22`).
- QUE elaboratedQuery cap untested (`QueryUnderstandingEngine.cs:154`).
- ModelRouter and CitationEngine untested (`ModelRouter.cs:11`).

**Low**
- RefreshTokenServiceTests require a live PostgreSQL and fail hard when absent (`RefreshTokenServiceTests.cs:18`).

### perf-analyzer
Lens scope: performance audit; every finding spot-checked against source.

> Performance audit: NO pgvector index exists (every cosine query is a full sequential scan over ~100K chunk rows — blocker); the estimate phase and execute phase each run the full scan and each embed the query (work duplicated); alias ingestion does one DB round trip per alias (N+1); chain-reference cleanup materializes all IDs then runs ~40 DELETEs; ingestion runs fire-and-forget on a scoped service; the async listing branch is dead code (sync ToList on the request thread); chunk embedding is strictly sequential. All findings were spot-checked against source.

**Blocker**
- **B2 — No pgvector index: every cosine query is a full sequential scan** — `RetirevalService.cs:50`. ~655MB per scan over 40K x 4096-dim hadiths.

**High**
- **Semantic query runs the full vector scan twice and embeds the query twice** — `ResourceEstimator.cs:107`. The 'lightweight probe' is as expensive as the real fetch.
- **Alias ingestion does one AnyAsync DB round trip per alias (N+1)** — `IngestionService.cs:256` (and 323): hundreds of sequential round trips.
- **Chain-reference cleanup materializes all IDs then runs ~40 separate DELETEs** — `IngestionService.cs:551`. List<int> of tens of thousands, giant IN clauses, looped ExecuteDelete; LIKE full scan.
- **Fire-and-forget Task.Run keeps a scoped ingestion service alive past the request scope** — `IngestionServerDataService.cs:28`. ObjectDisposedException risk; exceptions only logged; unbounded concurrent triggers.
- **ListingServerDataService always calls sync ToList** — `ListingServerDataService.cs:37`. Async branch dead; blocking query + second Count() on request thread; no AsNoTracking.

**Medium**
- SemanticSearchAsync materializes the whole candidate set then dedups client-side (`RetirevalService.cs:63`).
- Rerank receives an unbounded candidate list (`Planner.cs:310`).
- MmrFilter recomputes word sets O(selected x remaining) (`MmrFilter.cs:40`).
- Engine manual wiring shares one long-lived DbContext across query + ingestion (`Program.cs:37`).
- Ingestion embeds chunks strictly sequentially (`IngestionService.cs:437`).
- RerankingService owns a raw HttpClient with a 300s timeout (`RerankerService.cs:12`).

**Low**
- GetHadithsAsync loads an entire book with no pagination (`KnowledgeServerDataService.cs:203`) — Sahih al-Bukhari ~7,000 hadiths in one response.
- Chat turn persistence does ~6 sequential DB round trips (`AiChatServerDataService.cs:74`).
- Reference operations run the same filtered query twice (`ResourceEstimator.cs:78`).

---

## Cross-cutting themes

Findings that surfaced in multiple lenses (the same root defect seen from different angles):

1. **Missing pgvector index** — perf (blocker B2) + rag H4. Both call for the same HNSW `vector_cosine_ops` index; until added, every semantic query is a full sequential scan and the estimate probe doubles the cost.
2. **0.5 cosine threshold** — content (medium) + rag M4 + qa (untested) + arch (undocumented magic number) + perf (used in the scan path). Uncalibrated, shared across estimate/alias/retrieval, no top-K fallback, and no boundary tests.
3. **Rerank cap <=25** — code-review (high) + perf (unbounded input to rerank) + rag H7 (keep-half rule). The cap hollows out Categorized/Structured strategy volume while the input to rerank is uncapped.
4. **Hardcoded DB connection string / committed credentials** — security (medium) + build (CS1030 #warning) + arch (info). DB password in `OnConfiguring` + appsettings.Development.json; the NVIDIA API key (value redacted) in app dev configs + git history.
5. **Three Core copies / duplication** — code-review (medium) + msbuild (high, orphaned project) + arch (low, CLAUDE.md understates it). Root `IslamCopilot.Core`, dead `Complete App/IslamCopilot.Core`, live `IslamCopilot.AI`; fixes don't propagate.
6. **Credit-debit idempotency** — code-review (medium, lost-update race + non-stable referenceId) + qa (high, untested so double-debit passes).
7. **QUE prompt/enum mismatch** — content (low) + rag H1 (high) + code (high). Compare*/Unknown advertised but unparseable; silent fallback to generic SearchQuran.
8. **ExplainSurah truncation (Take 150)** — content (medium) + rag H3 (high) + code (high). Long surahs answered from a truncated prefix; context overflow risk.
9. **Dead MMR diversity** — content (medium) + rag H2 (high) + code (medium) + perf (MmrFilter cost). Hydration + rerank cap make the pass unreachable in every copy.
10. **Duplicate embedding / scan-twice** — code (medium) + perf (high). Estimate and execute each embed and each scan the full vector space.
11. **Ingestion N+1** — rag M9 + perf (high). Per-alias round trips; SourceId-level dedup can't re-chunk.
12. **Chain-reference cleanup deletes legitimate hadiths** — content (high, retrieval correctness) + rag M5 (language-naive filter) + qa (untested) + perf (materialize + ~40 DELETEs).
13. **DbContext lifetime** — code (medium, violates IDbContextFactory rule) + perf (medium, long-lived shared context).
14. **Chat turn / SSE plumbing** — code (low, SSE error handling) + perf (low, ~6 round trips) + code (low, unverified-suffix divergence).

---

## Not covered / needs live verification

The review was source-static except for real `dotnet build` runs. The following require a running app, DB, or LLM and were NOT verified live:

- **UI/UX lens was STATIC only.** Every ui-ux finding is marked `PASS: STATIC (LIVE UNVERIFIED)`. No live Playwright pass was run, so autoscroll behavior, mobile nav, ChatComposer typing, dark-mode rendering, sidebar tokens, and MAUI behavior all need runtime confirmation.
- **Live Playwright pass over WebPortal** — verify ChatPage autoscroll, MainLayout mobile nav, ChatComposer key handling, error/empty states, and dark-mode toggle end to end.
- **MAUI runtime** — confirm the app is still the stock template and decide mobile scope.
- **Live LLM calls** — verify the NVIDIA rerank response field is `logits` not `logit` (rag H7); confirm QUE operation outputs; measure real token consumption vs context window (rag H5); calibrate the 0.5 threshold against nv-embed-v1 score distributions across languages.
- **Actual pgvector latency numbers** — quantify scan-vs-HNSW latency on the ~100K-row corpus to size the index work (perf B2).
- **Live test environment** — `RefreshTokenServiceTests` need a running IslamicChatBot Postgres; the engine pipeline has no tests at all.
- **Post-rotation verification** — after the NVIDIA key is rotated, confirm history scrub / accept residual exposure.
- **Aspire run** — AppHost models no infra resources (Postgres/SQL Server/Redis), so `dotnet run --project AppHost` provisioning was not exercised.
- **Debug-build hang** — the tailwind `--watch` hang only manifests when actually starting a Debug build of WebPortal.

---

*Generated 2026-08-02 from merged findings of 10 parallel specialist review agents (`docs/review/findings.json`). Remediation plan: see `REMEDIATION-PLAN.md`.*
