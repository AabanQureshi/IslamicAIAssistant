# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

"Smart Islamic Chat Bot" — an AI assistant over Islamic texts (Quran, Hadith, Tafsir). A RAG pipeline: query understanding → vector retrieval (PostgreSQL + pgvector) → strategy-driven context assembly → streamed LLM answer. Content is multilingual (English, Urdu, Arabic, Roman Urdu).

**Everything targets net10.0** (this overrides the global .NET 8/9 default). There are **no test projects**, no README, and no CI config.

## Work procedure & git workflow (MANDATORY)

Every feature is developed as its own isolated branch and delivered as a mergeable PR. This keeps the application release-able feature-by-feature, with clean, reviewable history.

1. **Branch per feature.** Before implementing anything, create a local branch named `dev/{feature}` (e.g. `dev/chat-history`) off the current `dev` base. A feature is one coherent, mergeable unit of work — not a whole sprint.
2. **Only work in the user's working directory.** Edit files directly (`Complete App/` for the app, root for the AI engine). Never use a git worktree for feature work.
3. **Commit as you go.** Commit each focused change with a clear message. Keep related changes in the same commit; don't entangle unrelated edits.
4. **Push + PR + merge:**
   - Push the branch to the remote.
   - Open a PR into `dev`.
   - If there are **no conflicts**, merge it. If there **are conflicts**, resolve them on the branch, commit, and re-push until the PR merges cleanly — do not force-merge.

Consequences: `dev` never accumulates unreviewed rubble, every feature has a revertable boundary, and each merged branch is a preserved version of the application.

## Solutions & how to run

- `Smart Islamic Chat Bot.slnx` — the AI engine: `ChatBot.Engine` (console dev harness) + `IslamCopilot.Core` (RAG library).
- `Complete App/IslamCopilot.sln` — the app: WebAPI, Blazor WebPortal, .NET MAUI app, Aspire AppHost, SliceFactory codegen, plus its own copy of `IslamCopilot.Core`.

```bash
# Build
dotnet build "Smart Islamic Chat Bot.slnx"
dotnet build "Complete App/IslamCopilot.sln"

# Run the engine harness (QUE → Planner → ChatClient over sample queries in Program.cs)
dotnet run --project "Smart Islamic Chat Bot/ChatBot.Engine"

# Run the full app via Aspire (starts WebPortal + WebAPI)
dotnet run --project "Complete App/IslamCopilot.AppHost"
```

Prereqs: PostgreSQL with pgvector (database `IslamicChatBot`) and reachable LLM endpoints. **`ChatBot.Engine/appsettings.json` already contains a committed NVIDIA API key** — never add another secret to appsettings.

## Two databases, one app

- **IslamicChatBot** (PostgreSQL + pgvector) — Quran/Hadith/Tafsir content and embeddings; used only by `IslamCopilot.Core`. Configured via `ConnectionStrings:IslamicDb`. Note the `IslamicDbContext` also has a hardcoded connection string + `UseVector()` in `OnConfiguring`.
- **IslamCopilot** (SQL Server) — app CRUD (`AppDbContext`: `ApplicationUser`, `Product`); used by WebAPI/WebPortal. Migrations live in `IslamCopilot.Server.Data/Migrations`.

## AI pipeline (`IslamCopilot.Core`)

The full wiring is a manual, no-DI assembly in `ChatBot.Engine/Program.cs`:

1. **QueryUnderstandingEngine (QUE)** — LLM call that classifies intent/operation/language and extracts entities, returning schema-enforced JSON (`elaboratedQuery` is capped to 3–8 terms for cheap vector search).
2. **Planner.ExecutePlanAsync** — 4 phases:
   - *Estimate* (`ResourceEstimator`): lightweight COUNT / vector probe of expected result volume
   - *Select Strategy* (`StrategySelector`): Direct ≤30 / Ranked ≤100 / Categorized ≤1000 / Structured >1000 results
   - *Execute*: per-operation fetch through `Repository` (LINQ projections to DTOs, no entity leakage). Semantic search = pgvector cosine distance, threshold 0.5 (`RetirevalService`); >20 hits trigger rerank (`RerankingService`), and the Ranked strategy (30–100) applies the `MmrFilter` diversity pass; results are then *hydrated* — raw embedding chunks replaced with real Ayah/Hadith rows.
   - *Assemble* (`ContextBuilder` + the selected strategy): builds the LLM context block.
3. **ChatClient** — streams the final answer using a per-operation system prompt (`PromptCatalog`).

**Ingestion** (`Ingestion/IngestionService.cs`): keyset pagination (`Id > lastId`), batches of 100, `ChangeTracker.Clear()` after each flush (uncleared, 40K hadith vectors ≈ 640MB unreleased), plus a chain-reference hadith cleanup pass. Data source is the `Script/` folder (Quran SQL dumps, Tafsir JSON, ETL snippets).

## Providers

`ChatBot.Engine/appsettings.json` holds two OpenAI-compatible config sections (see `AIConfig`):

- `NvidiaAI` — default. BaseUrl `https://integrate.api.nvidia.com/v1`; nv-embed-v1 (embeddings), nv-rerank-qa-mistral-4b:1 (rerank), openai/gpt-oss-20b (QUE), mistralai/mixtral-8x7b-instruct (chat).
- `LocalAI` — Ollama at `localhost:11434/v1` for local runs. Swap the section name in `ChatBot.Engine/Program.cs` to switch.

## App scaffolding (`Complete App/`)

The Products CRUD feature is **generated**, not hand-written. **IslamCopilot.SliceFactory** (Blazor UI + CLI) scaffolds one slice across ServiceContracts, Server.DataServices controllers, Client.Shared, Razor components, and MAUI pages. `IslamCopilot.Framework` supplies the base Form/Listing types. Change a slice by regenerating, or hand-edit every platform copy consistently.

## Gotchas

- `IslamCopilot.Core` is duplicated (root and `Complete App/`) — mirror changes to both or they'll drift.
- Entities are **scaffolded** from the Postgres schema (snake_case tables, navigation properties, hardcoded connection string). The exact `Scaffold-DbContext` command is in a comment in `ChatBot.Engine/appsettings.json`.
- No DI container in the engine — services are constructed by hand in `Program.cs`; keep registrations in sync there.
