# IslamCopilot Remediation Plan

Derived from `REVIEW-REPORT.md` (merged from 10 review agents). **Date:** 2026-08-02. **Count summary:** 138 findings — 2 blocker, 32 high, 62 medium, 32 low, 10 info.

Workstreams grouped **P0 / P1 / P2** by impact. Effort: S = <0.5 day, M = 0.5–2 days, L = 2–5 days.

---

## P0 — Must fix (security + build; blocks the solution)

### P0-1. Restore the engine build (build blocker B1)
- **Goal:** `dotnet build "Smart Islamic Chat Bot.slnx"` passes with 0 errors.
- **Tasks:** Add `<PackageReference Include="Microsoft.Extensions.Configuration.EnvironmentVariables" Version="10.0.10" />` to `ChatBot.Engine.csproj` (or add it to `IslamCopilot.Core` and let it flow transitively).
- **Files:** `ChatBot.Engine/ChatBot.Engine.csproj`
- **Effort:** S
- **Verify:** `dotnet build "Smart Islamic Chat Bot.slnx"` -> 0 errors.

### P0-2. Remove the live NVIDIA API key from Complete App dev configs and rotate it (security high)
- **Goal:** no NVIDIA API key (value redacted) in tracked files or build output; the engine env-var pattern is the only source.
- **Tasks:**
  1. Delete the key from `Complete App/IslamCopilot.WebAPI/appsettings.Development.json:17` and `Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal/appsettings.Development.json:7`.
  2. Read `NvidiaAI:ApiKey` from env vars / user-secrets only, same as `ChatBot.Engine` (a692c26 pattern).
  3. Rotate the key at the NVIDIA provider — it is exposed in source, build output, and git history.
  4. Scrub git history (git filter-repo / BFG) or record the residual exposure as an accepted risk.
- **Files:** `Complete App/IslamCopilot.WebAPI/appsettings.Development.json`, `Complete App/IslamCopilot.WebPortal/IslamCopilot.WebPortal/appsettings.Development.json`, WebAPI/WebPortal Program.cs
- **Effort:** M
- **Verify:** `git grep -i nvapi` returns nothing; app starts with only env-var key.

### P0-3. Remove the JWT dev-key fallback (security medium)
- **Goal:** no environment can sign tokens with a well-known constant.
- **Tasks:** Remove the `'dev-only-insecure-key-for-local-development-do-not-use-in-prod'` fallback in `Complete App/IslamCopilot.WebAPI/Program.cs:164`; require `Jwt:Key` from configuration/user-secrets in every environment and fail startup when missing.
- **Files:** `Complete App/IslamCopilot.WebAPI/Program.cs`
- **Effort:** S
- **Verify:** app refuses to start without `Jwt:Key`.

### P0-4. Add the pgvector HNSW index (runtime blocker B2)
- **Goal:** semantic queries and estimate probes are sublinear, not full sequential scans.
- **Tasks:** `CREATE INDEX ON embedding USING hnsw (vector vector_cosine_ops)` (per-sourcetype partial index ideal); mirror in both `OnModelCreating` methods (`IslamCopilot.Core/Data/IslamicDbContext.cs:75` and app `IslamCopilotDbContext`) so EF migrations keep it; cache the query embedding across Estimate+Execute via a PipelineContext.
- **Files:** migrations, `IslamCopilot.Core/Data/IslamicDbContext.cs`, `Complete App/IslamCopilot.AI` DbContext, `Planner/Planner.cs`, `ResourceEstimator.cs`
- **Effort:** M
- **Verify:** `EXPLAIN` shows an index scan; latency measured pre/post on the ~100K-row corpus.

### P0-5. Stop leaking raw exception messages (security medium)
- **Goal:** clients never receive `exception.Message`.
- **Tasks:** In `Complete App/IslamCopilot.Common/IslamCopilot.Server.Data/Services/ErrorHandlerMiddleware.cs:43`, log the full exception server-side and return a generic error body (no connection strings / internal state on the wire).
- **Files:** `ErrorHandlerMiddleware.cs`
- **Effort:** S
- **Verify:** trigger an unhandled exception; response body is generic, server log has detail.

### P0-6. Stop logging 2FA/reset tokens in plaintext (security medium)
- **Goal:** message bodies never reach the log stream.
- **Tasks:** In `Complete App/IslamCopilot.Platform/IslamCopilot.Server.DataServices/Services/Email/LoggingEmailSender.cs:20`, remove the HTML body from the log statement (log addresses/status only) and wire a real email provider.
- **Files:** `LoggingEmailSender.cs`, email provider registration
- **Effort:** M
- **Verify:** register with 2FA enabled; no token/code appears in the log output.

### P0-7. Enforce email confirmation (security medium)
- **Goal:** unconfirmed accounts cannot get a working session or the free-credit subscription.
- **Tasks:** In `AuthServerDataService.cs:56`, gate access/refresh token issuance on `user.EmailConfirmed`; implement a real confirmation email flow; reject login for unconfirmed accounts.
- **Files:** `AuthServerDataService.cs`, email sender, login/register endpoints
- **Effort:** M
- **Verify:** registering with a fake address yields no usable session until confirmed.

### P0-8. Remove committed DB credentials (security medium + build #warning)
- **Goal:** no DB password in source or appsettings; configuration is the only source of the connection string.
- **Tasks:** Delete the hardcoded connection string (`Password=yourpassword`) from `IslamicDbContext.OnConfiguring` (root Core + `Complete App/IslamCopilot.Core`, both `IslamicDbContext.cs:37`) and from both `appsettings.Development.json` files; supply the string via configuration; remove the EF #warning by removing the override.
- **Files:** `IslamCopilot.Core/Data/IslamicDbContext.cs`, `Complete App/IslamCopilot.Core/Data/IslamicDbContext.cs`, both appsettings.Development.json
- **Effort:** S
- **Verify:** `git grep -i yourpassword` returns nothing; engine/app connect via config.

---

## P1 — Should fix (correctness + RAG quality)

### P1-1. Fix the rerank cap destroying strategy volume (code high + rag H7 + perf)
- **Goal:** each strategy receives its selected result volume; rerank reorders for real.
- **Tasks:** Verify the live NVIDIA response field is `logits` not `logit` (`RerankerService.cs:70-76,111-118`) and add a unit assertion that scores vary; replace `min(count/2, 25)` with a per-strategy budget (Direct keeps up to 30, Ranked ~30-50 after MMR); cap the candidate list (50-100) in `SemanticSearchAsync` / `Planner.cs:310` before the rerank POST; pass ResourceEstimate totals into Categorized/Structured so the summary count matches the status line (`CategorizedStrategy.cs:39-48`, GROUP BY for Structured).
- **Files:** `RerankerService.cs`, `RetirevalService.cs`, `Planner.cs`, `CategorizedStrategy.cs`, `StructuredStrategy.cs`
- **Effort:** L
- **Verify:** a 200-hit query reports 'Total matches: ~200' with grouped output; rerank order changes when scores vary.

### P1-2. Fix the QUE prompt/enum mismatch (code high + rag H1 + content low)
- **Goal:** the model never emits an unparseable operation, and a parse failure degrades to None, not a wrong generic search.
- **Tasks:** Either add `Unknown`/`CompareAyahs`/`CompareSurahs`/`CompareHadiths` to `QueryOperation` + `PromptCatalog` + `Planner.ExecuteOperationAsync`, or remove them from the QUE prompt (`QueryUnderstandingEngine.cs:71-74,136-151`); make the JSON fallback use `None`, not `SearchQuran`; also type the `chapter` schema field explicitly (currently untyped vs `int?` in code, `QueryUnderstandingEngine.cs:89-95`) and optionally consult `Retrieval.Strategy` for Hybrid.
- **Files:** `QueryUnderstandingEngine.cs`, `Models/Enums/QueryOperation.cs`, `ChatClients/PromptCatalog.cs`, `Planner.cs`
- **Effort:** M
- **Verify:** unit test enum round-trip; a Compare query either compares or returns a clear not-supported message.

### P1-3. Stop truncating whole-surah answers at Take(150) (code high + rag H3 + content medium)
- **Goal:** long-surah explanations cover the full surah or state their coverage honestly, without overflowing context.
- **Tasks:** Remove/replace the hard `Take(MaxCount=150)` in `GetAyahAsync` (`Repository.cs:12,125-170,166`) so the selected strategy controls volume (page ayahs in chunks for Categorized/Structured); make the cap token-aware; when truncating, emit a partial-coverage warning ('showing ayahs 1-150 of 286') so the model does not claim full coverage.
- **Files:** `Repository.cs`, `Builder/ContextBuilder.cs`, `Planner/Strategies/CategorizedStrategy.cs`
- **Effort:** M
- **Verify:** live 'Explain Surah Al-Baqarah' includes ayah 255+ (Ayatul Kursi) or states the covered range.

### P1-4. Fix the dead MMR diversity pass (rag H2 + code medium + content medium)
- **Goal:** the diversity pass actually runs on the Ranked (30-100) path.
- **Tasks:** Apply MMR over the hydrated typed items (or pre-hydration in `SemanticSearchAsync`) using the real rerank logit as relevance, not the position proxy `1 - i/remaining.Count` (`RankedStrategy.cs:32-38`); fix ordering so it runs before the rerank cap discards candidates.
- **Files:** `RankedStrategy.cs`, `RetirevalService.cs`, `MmrFilter.cs`
- **Effort:** M
- **Verify:** unit test that a near-duplicate pair is not both selected when a distinct item exists.

### P1-5. Stop embedding the same query twice (code medium + perf high)
- **Goal:** one query embedding (and one scan) per request across Estimate + Execute.
- **Tasks:** Embed the elaborated query once in `ExecutePlanAsync` and pass the vector (or memoize by query string) into `ResourceEstimator` (`ResourceEstimator.cs:107`) and `SemanticSearchAsync`; for reference lookups, skip the estimate COUNT (the fetch is already bounded by MaxCount, `ResourceEstimator.cs:78`).
- **Files:** `Planner.cs`, `ResourceEstimator.cs`, `RetirevalService.cs`
- **Effort:** M
- **Verify:** count embedding HTTP calls per semantic request — must be exactly one.

### P1-6. Fix alias-resolution widening (code medium + content low)
- **Goal:** a failed alias resolution narrows, never widens, the result set.
- **Tasks:** When `ResolveAliasAsync` returns null, keep the user's original value as the filter instead of assigning null (`Planner.cs:292`); resolve aliases before the estimate phase so strategy selection reflects true volume (`Planner.cs:61`).
- **Files:** `Planner.cs`
- **Effort:** S
- **Verify:** 'Show hadiths from Sahih Bukhari' with an unresolvable alias returns no results, not all hadiths.

### P1-7. Make credit debit idempotent and race-free (code medium + qa high)
- **Goal:** a retried turn debits once; concurrent turns cannot clobber the balance.
- **Tasks:** Derive `referenceId` from a stable request key (userId + sessionId + message hash) instead of `DateTime.UtcNow.Ticks` (`CreditCalculator.cs:60`, `AiChatServerDataService.cs:98`); replace the read-modify-write with an atomic `UPDATE ... SET CreditsRemaining = CreditsRemaining - @c WHERE CreditsRemaining >= @c`; add the double-debit idempotency test.
- **Files:** `CreditCalculator.cs`, `AiChatServerDataService.cs`, tests
- **Effort:** M
- **Verify:** integration test: debit twice with the same ReferenceId -> one CreditTransaction row, one decrement.

### P1-8. Fix chat-context races (code medium)
- **Goal:** concurrent turns in one session cannot drop each other's context or collide on sequence numbers.
- **Tasks:** Serialize per-session writes in `ChatSessionService` (`ChatSessionService.cs:93`) with a per-session SemaphoreSlim or a single-row `UPDATE ... returning`; make the context-cache append a DB-side append rather than load-modify-save; persist the unverified suffix before the assistant message is stored so DB and streamed text agree (`AiChatServerDataService.cs:78`).
- **Files:** `ChatSessionService.cs`, `AiChatServerDataService.cs`
- **Effort:** M
- **Verify:** fire two turns at the same session concurrently; both messages and both context appends survive.

### P1-9. Route the engine through IDbContextFactory (code medium + perf medium)
- **Goal:** no long-lived shared DbContext; short-lived contexts per operation.
- **Tasks:** Register `IDbContextFactory<IslamicDbContext>` and create a short-lived context per operation in `Repository`/`RetirevalService`/`IngestionService` (root `IslamCopilot.Core/Data/Repository.cs:13`), matching the `IslamCopilot.AI` copy; replace the single startup context in `ChatBot.Engine/Program.cs:37`.
- **Files:** `ChatBot.Engine/Program.cs`, root `IslamCopilot.Core` data services
- **Effort:** M
- **Verify:** engine pipeline runs with no shared-context state; ingestion `ChangeTracker.Clear()` cannot affect the query path.

### P1-10. Enforce the no-navigation-property / explicit-join rule in the engine (code medium)
- **Goal:** engine `Repository` uses explicit LINQ joins onto flat entities, not nav-property traversal.
- **Tasks:** Rewrite `Repository.cs:28` projections (h.Book.Bookname, h.Chapter.Titleenglish, a.Surah.Number, a.Translations, a.Tafsirs) with explicit `join` clauses (or remove the nav properties); apply the same to any `IslamCopilot.AI` copy that still traverses.
- **Files:** root `IslamCopilot.Core/Data/Repository.cs`, `Complete App/IslamCopilot.AI` Repository
- **Effort:** M
- **Verify:** grep shows no `.Include(` or nav-property access in data-layer queries.

### P1-11. Consolidate the three Core copies (msbuild high + code medium + arch low)
- **Goal:** one canonical engine pipeline; no dead or divergent duplicates.
- **Tasks:** Delete `Complete App/IslamCopilot.Core` (referenced by no project) or wire `IslamCopilot.AI` to reference a single shared Core; align package versions (EF 10.0.9/10.0.10, M.E.AI 10.7.0/10.8.3, Npgsql 10.0.2/10.0.3); update CLAUDE.md to describe `IslamCopilot.AI` as the app engine and root Core as the harness-only copy.
- **Files:** solution files, `Complete App/IslamCopilot.Core`, `Complete App/IslamCopilot.AI`, `CLAUDE.md`
- **Effort:** M
- **Verify:** both solutions build; no project is referenced by zero projects.

### P1-12. Fix ingestion N+1 and chain-reference cleanup (perf high + rag M9 + content high + qa)
- **Goal:** ingestion is one round trip per page (not per alias), deletion is SQL-side, and the cleanup never removes real matn.
- **Tasks:** Batch the alias existence checks into one query (`IngestionService.cs:256-263,323-331`); dedup by (SourceId, ContentHash) so re-chunking/backfill works; count the final partial batch (`IngestionService.cs:139-140`); replace the materialize-then-loop-DELETE cleanup (`IngestionService.cs:551`) with one `ExecuteDelete` whose predicate is a subquery; reuse the length-guarded `IsChainReferenceOnly` predicate (`Planner.cs:369-406`) and drop 'was narrated from' / 'has been narrated from' from the pattern list (`IngestionService.cs:518`).
- **Files:** `IngestionService.cs`, `Planner.cs`
- **Effort:** M
- **Verify:** re-run ingestion on a populated DB deletes nothing legitimate; per-page round trips drop by ~order of magnitude.

### P1-13. Run ingestion in a proper background scope (perf high)
- **Goal:** ingestion outlives the request scope safely and is serialized.
- **Tasks:** Move ingestion off `Task.Run` (`IngestionServerDataService.cs:28`) into an `IHostedService`/`BackgroundService` that creates its own scope via `IServiceScopeFactory`; serialize triggers with a semaphore.
- **Files:** `IngestionServerDataService.cs`, DI registration
- **Effort:** M
- **Verify:** trigger ingestion and immediately dispose the request; background work completes without ObjectDisposedException.

### P1-14. Kill the sync ToList dead branch (perf high)
- **Goal:** listing pages run async with a real total and no second Count().
- **Tasks:** Delete the sync branch in `ListingServerDataService.cs:37` (`IAsyncEnumerable` check is always false); use `await query.ToListAsync(ct)` with `AsNoTracking`; pass the CancellationToken from the controller; fix the default `GetTotalRows() == -1` double query.
- **Files:** `ListingServerDataService.cs`, controllers
- **Effort:** S
- **Verify:** listing endpoint no longer blocks the request thread; no double count.

---

## P2 — Nice to have (hygiene / docs / polish)

- **P2-1. TextChunker and strategy tests** — TextChunker pass-through/overlap tests (`TextChunker.cs:5`); Categorized/Structured output tests (`StructuredStrategy.cs:18`); ResourceEstimator branch tests (`ResourceEstimator.cs:24`); Planner wiring tests with fakes (`Planner.cs:47`).
- **P2-2. Pagination on GetHadithsAsync** — Skip/Take + project only the requested language's columns (`KnowledgeServerDataService.cs:203`).
- **P2-3. Chat-turn round trips** — reuse one DbContext per turn and combine the context-cache appends into a single update (`AiChatServerDataService.cs:74`).
- **P2-4. SSE error handling** — wrap the `await foreach` in `AiChatController.cs:35` and emit an SSE 'error'/'done' frame on failure; pass `RequestAborted` to body writes.
- **P2-5. Unused responseText buffer** — remove it and dispose the StreamWriter in root `ChatClient.cs:36`.
- **P2-6. Ingestion final-batch count** — report the actual count from the final flush (`IngestionService.cs:453`).
- **P2-7. CLAUDE.md drift fixes** — test projects exist, app DB is Postgres, single-schema coupling, three Core variants, Products deleted, Script/ gone, docs tree unreferenced, ADR gaps (`CLAUDE.md`, `docs/02-Architecture/*`).
- **P2-8. WebPortal build/packaging hygiene** — remove tailwind `--watch` from MSBuild and the redundant npm install + uncommitted lockfile (`WebPortal.csproj`); untrack `*.csproj.user`; gitignore `node_modules/`; substitute the `{{projectNameLower}}` placeholder; drop the stale Http.Abstractions / Redis / Maui Compatibility refs; model infra in Aspire or document external (`AppHost.cs`).
- **P2-9. AI config wiring tidy** — collapse or honor the LocalAI toggle (`ChatBot.Engine/Program.cs:18`); stopword-aware `elaboratedQuery` truncation and align the 50/100 limit mismatch (`QueryUnderstandingEngine.cs:155,168-179`); mandate English keywords (`IngestionService.cs:75-99`).
- **P2-10. UI polish** — the ui-ux medium/low cluster (contrast fixes, skip link, inert sidebar, dark-mode variants, aria labels, dead subscribe form, sidebar tokens, dashboard real data, icon/glyph swaps, friendly error text). Confirm live before and after (see P1-15 / not-covered).

---

## Test-first recommendations (from the QA lens, condensed)

The engine solution has zero tests; `IslamCopilot.Tests` covers only the duplicated AI copy and several cases are weak or DB-dependent. Prioritized 10-item plan:

1. **Stand up the engine test project** — add `IslamCopilot.Core.Tests` (xUnit) to `Smart Islamic Chat Bot.slnx` so the engine copy is covered at all (`Smart Islamic Chat Bot.slnx:1`).
2. **Planner wiring tests** — fakes over the AI copy's interfaces: ExplainAyah returns Direct + ayah text + correct status message; a 21-result search invokes the reranker, 20 does not (`Planner.cs:47`).
3. **Strategy output tests** — Structured for 1500 contents: 'Total matches: ~1500', no per-item detail; Categorized for 25 ayahs: 'Showing the 10', grouped by surah (`StructuredStrategy.cs:18`).
4. **MmrFilter observable-diversity test** — 3 items, max 2, items 2-3 near-duplicates; assert the dissimilar item is picked second; assert the count == maxResults boundary passes through (`MmrFilterTests.cs:26`).
5. **TextChunker tests** — <=3200 chars -> 1 chunk; 3500-char no-punctuation -> 2 non-empty chunks covering the text; the backward-overlap case terminates (`TextChunker.cs:5`).
6. **Ingestion keyset pagination integration test** — seed 120 rows, assert 120 embeddings, re-run creates 0 new, include an exact-multiple-of-page-size case (`IngestionService.cs:83`).
7. **Chain-reference filter tests** — short translation containing 'similar hadith' is filtered; a 200-char translation with the phrase is kept; normal translation always kept (`Planner.cs:369`).
8. **Threshold/rerank boundary tests** — distance 0.49/0.50/0.51 inclusion/exclusion; rerank trigger at 21 vs 20 (`RetirevalService.cs:14`); QUE elaboratedQuery re-truncation to <=100 chars / <=8 terms (`QueryUnderstandingEngine.cs:154`).
9. **Credit-debit idempotency integration test** — same ReferenceId twice -> one transaction, one decrement (`CreditCalculator.cs:51`).
10. **Auth tests** — GoogleOAuth audience: wrong-audience token rejected, configured ClientId accepted (`GoogleOAuthProvider.cs:22`); delete the self-referential IdentityOptions inline validator and exercise the real `PasswordValidator` (`IdentityOptionsTests.cs:51`); gate `RefreshTokenServiceTests` behind a `Skip.If` marker so a missing local Postgres does not fail `dotnet test` (`RefreshTokenServiceTests.cs:18`).

Wire `dotnet test` into the empty `.github/workflows/` for both solutions so these regressions gate every PR. Capture one real NVIDIA rerank + embedding response as a fixture file so the logit/logits and 0.5-threshold questions become offline-testable.

---

## Suggested execution order

Front-loads P0; the build blocker and the live secrets are unblockers for everything else.

**Week 1 — Unblock the build and kill the secrets (P0)**
- P0-1 (engine build blocker), P0-3 (JWT fallback), P0-5 (error leakage), P0-8 (DB password). All S-effort; get every solution compiling clean and every committed secret out of the tree.
- P0-2 (NVIDIA key removal + rotation + history scrub) — start the rotation now; the scrub is async.

**Week 2 — Security P0 completes; index lands**
- P0-6 (2FA/reset token logging), P0-7 (email confirmation) — wire the real email provider.
- P0-4 (pgvector HNSW index + embedding cache) — measure pre/post latency on the ~100K-row corpus.
- Add test-plan items 1-2 (engine test project + Planner wiring) so later changes are guarded.

**Week 3 — RAG quality P1 (volume + vocabulary)**
- P1-1 (rerank cap / logits / strategy totals), P1-2 (QUE enum mismatch), P1-4 (dead MMR). Confirm the logits field live first.
- Add test-plan items 3-4 (strategy output, MmrFilter).

**Week 4 — RAG quality P1 (retrieval correctness)**
- P1-3 (Take(150) truncation), P1-5 (single embedding), P1-6 (alias widening), P1-12 (chain cleanup + N+1).
- Add test-plan items 5-8 (TextChunker, pagination, chain filter, threshold).

**Week 5 — App correctness P1**
- P1-7 (credit-debit idempotency + atomic update), P1-8 (chat-context races + unverified suffix), P1-13 (ingestion background scope), P1-14 (sync ToList).
- Add test-plan items 9-10 (credit idempotency, auth audience/validator; gate DB tests).

**Week 6 — Architecture P1 + start tests as gate**
- P1-9 (IDbContextFactory), P1-10 (explicit joins), P1-11 (consolidate the three Core copies). Wire `dotnet test` into CI for both solutions.

**Week 7+ — P2 + live verification**
- P2 items (hygiene, docs drift, UI polish).
- Run the live passes flagged in REVIEW-REPORT "Not covered": Playwright pass over the WebPortal (autoscroll, mobile nav, composer typing, dark mode, contrast), a MAUI runtime decision (P1-15/P2-10), live LLM calibration (threshold, token budget), and pgvector latency numbers.

P0 is the committed path; P1 items are grouped so each week leaves the pipeline in a runnable, better state; P2 and live verification ride along once the app runs.
