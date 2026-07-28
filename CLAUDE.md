# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**IslamCopilot** — a multi-platform Islamic education app with AI-powered Quran and Hadith Q&A, reader tools, and gamified learning. It combines a RAG pipeline for Islamic knowledge retrieval with a full consumer product layer: subscriptions, engagement, personalization, and trust & safety.

**Monetization:** Free + Premium subscription. Credits consumed by processed context (not request count). Referral bonuses, dynamic promotions.

## Solution Structure

```
IslamCopilot.sln  (.NET 10)
├── ChatBot.Engine/                   # Console app — RAG pipeline runner
├── IslamCopilot.Core/                # Core library: AI clients, entities, retrieval, planner, builder
├── IslamCopilot.WebAPI/              # ASP.NET Core Web API (Controllers, OpenAPI)
├── IslamCopilot.SliceFactory/        # Vertical-slice code scaffolding tool (CLI + Blazor Server)
├── IslamCopilot.AppHost/             # .NET Aspire AppHost
├── IslamCopilot.ServiceDefaults/     # Aspire defaults (OpenTelemetry, resilience)
├── IslamCopilot.WebPortal/           # Blazor Server web portal + Identity (SQL Server)
│   ├── IslamCopilot.WebPortal/       # Server project + Razor components
│   └── IslamCopilot.WebPortal.Client/# WASM client
├── IslamCopilot.HybridApp/           # .NET MAUI Blazor Hybrid (Android, iOS, Windows, Mac)
├── IslamCopilot.Common/              # Shared enums across all layers
│   └── IslamCopilot.Server.Data/     # AppDbContext (SQL Server), migrations
├── IslamCopilot.Platform/            # Service layer
│   ├── IslamCopilot.ServiceContracts/# Interfaces + DTOs
│   ├── IslamCopilot.Server.DataServices/
│   ├── IslamCopilot.Razor/           # Shared Razor components
│   └── IslamCopilot.Client.Shared/
└── IslamCopilot.Base/
    └── IslamCopilot.Framework/       # Base classes (FormBase, ListingBase, ObservableBase)
```

## Domain Architecture

The product spans **10 domains** documented in `docs/03-Domains/`:

| Domain | Purpose |
|--------|---------|
| **Knowledge** | Quran (Surahs, Ayahs, Translations, Tafsir), Hadith (Books, Chapters, Narrators), Metadata (Juz, Hizb, Manzil, Ruku, Topics), Embeddings |
| **AI** | Chat, search, query understanding, planning, retrieval, validation, response generation, citation, cost optimization |
| **Identity** | Authentication (Microsoft Identity), email verification, 2FA, password reset, session management, authorization |
| **Engagement** | Achievements, rewards (milestones/campaigns/promotions), streaks, reading progress, gamification |
| **Learning** | Bookmarks (Quran, Hadith, AI conversations), favorites, notes (V2), collections (V2), reading progress, chat history |
| **Payments** | Subscription purchase, renewals, billing history, payment verification, refunds |
| **Personalization** | Preferences, language, theme, last reading position, favorite collections |
| **Notifications** | Daily reminders, reading reminders, achievements, subscription alerts, announcements |
| **Subscription & Credits** | Free/Premium billing; credits consumed by context volume, not request count |
| **Referral** | Referral codes → bonus credits for inviter + invitee |
| **Trust & Safety** | Explainable AI, source-backed responses, privacy-first, no fabricated rulings, user feedback loop |

## AI Pipeline (Full Lifecycle)

Documented in `docs/10-AI/`:

```
User Query
  → Query Understanding Engine (structured JSON: intent, entities, filters, ops, strategy)
    → Intent Classification (Reference | Metadata | Semantic | Hybrid | Conversation)
      → Planner (intent + entity extraction → execution plan)
        → Router (optimal path: Reference/Metadata/Semantic/Hybrid)
          → Strategy Selector (Direct | Ranked | Categorized | Structured)
            → Retrieval Engine (structured data + vector search + metadata indexes)
              → Validation Pipeline (evidence supports every claim)
                → Context Ranking (rank retrieved evidence)
                  → Context Compression (reduce tokens, preserve evidence)
                    → Citation Engine (attach Surah/Ayah/Hadith refs)
                      → Response Generation (grounded output from validated context)
```

Key rules:
- **Never bypass the Planner** — it orchestrates every query
- **Never skip validation** — all evidence must support generated answers
- **Model selection is dynamic** — simple queries → cheap models, complex reasoning → premium
- **Credits are consumed by processed context, not request count**
- **System prompts are versioned and deterministic**

### RAG Pipeline (ChatBot.Engine + IslamCopilot.Core)

The current codebase implements: `QueryUnderstandingEngine → Planner → RetrievalService → RerankingService → ContextBuilder → ChatClient`

Core components in `IslamCopilot.Core/`:
- **ChatClients/** — `AIClient` (OpenAI-compatible), `ChatClient`, `EmbeddingGenerator`, `QueryUnderstandingEngine`
- **Ingestion/** — `IngestionService` embeds Quran/Hadith into pgvector
- **Retrieval/** — `RetirevalService` (semantic vector search), `RerankingService` (NVIDIA rerank), `MmrFilter` (diversity)
- **Planner/** — `Planner` orchestrates pipeline; `StrategySelector` picks `Direct`/`Ranked`/`Categorized`/`Structured`
- **Builder/** — `ContextBuilder` assembles content into LLM context
- **Data/** — `Repository` (raw Npgsql queries), `IslamicDbContext` (EF Core + pgvector)
- **Utilities/** — `TextChunker`, `AliasCache`, `PromptCatalog`

#### Retrieval Strategies

Routes: **Reference** (direct lookups), **Metadata** (filters: Juz, Hizb, Manzil, Ruku), **Semantic** (vector search), **Hybrid** (combined)

Processing strategies:
- **Direct** — simple question, single retrieval, single response
- **Ranked** — multi-evidence ranked by relevance
- **Categorized** — group evidence by topic before LLM
- **Structured** — multi-step retrieval for complex queries

## Architecture Constraints (from docs)

1. Respect layering and dependency boundaries.
2. Never bypass Planner — it orchestrates every query.
3. Never skip validation — all evidence must support answers.
4. Always use repositories — no direct DbContext in higher layers.
5. No business logic in UI layer.
6. Async-first, SOLID, Clean Architecture.
7. Only relevant context supplied to models.
8. Embeddings stored separately from source data — regenerate incrementally, never overwrite without version tracking.
9. Separate vector index for semantic retrieval — metadata filters supported, hybrid retrieval preferred.
10. Entity audit fields: `Id`, `CreatedAt`, `UpdatedAt`, `CreatedBy`, `UpdatedBy`, `IsDeleted`.

## Features (docs/06-Features/)

| Feature | Status |
|---------|--------|
| Quran Reader (Surahs, Ayahs, Translations, Transliterations, Tafsir) | V1 |
| Hadith Reader (Books, Chapters, Hadith with AI) | V1 |
| AI Chat (context-aware, credit-limited) | V1 |
| AI Search (Planner-driven) | V1 |
| Search (Reference/Metadata/Semantic/Hybrid) | V1 |
| Bookmarks (Quran, Hadith, AI conversations) | V1 |
| Favorites (separate from bookmarks) | V1 |
| Reading Progress (position, completed Surahs, streaks) | V1 |
| Authentication (Microsoft Identity, email, 2FA) | V1 |
| Offline (SQLite mobile, cached web) | V1 |
| Notifications (learning reminders, rewards, announcements) | V1 |
| Profile (account, subscription, stats, preferences) | V1 |
| Settings (language, theme, AI prefs, notifications, privacy) | V1 |
| Feedback (AI response + app quality) | V1 |
| Referral (bonus credits both sides) | V1 |
| Achievements (gamified milestones) | V1 |
| Rewards (milestones, campaigns, promos) | V1 |
| Widgets (home-screen verses, reminders, streaks) | V1 |
| Subscription Management (plans, billing, usage) | V1 |
| Notes (linked to Quran/Hadith) | V2 |
| Collections (user-defined grouped bookmarks) | V2 |

## Roadmap

- **V1 (MVP):** Core knowledge retrieval + AI chat + reader + auth + subscriptions
- **V2:** Notes, collections, enhanced personalization, improved AI
- **V3:** Advanced features, knowledge graph, community features
- **Long-term:** Cross-platform maturity, advanced personalization, AI learning paths

## Data Architecture

- **Online:** PostgreSQL — user data, AI history, billing, knowledge, metadata, embedding references
- **Offline:** SQLite (mobile) — Quran, Hadith, metadata, bookmarks, reading progress, cached AI responses
- **Sync:** Local-first mobile, background sync with conflict resolution and retry queue. Cache refresh + session sync for web
- **Vector:** pgvector — separate index per content type, metadata filters, hybrid retrieval preferred
- **Embeddings:** Stored separately from source data, incremental regeneration, version-tracked

## Development Standards

- **Workflow:** Plan → Implement → Test → Review → Document (per docs/05-AI)
- **Definition of Done:** Feature implemented, tested, documented and reviewed
- **Testing:** Unit, integration and orchestration tests required
- **DI:** Constructor injection, scoped services, interface-first, feature-based registration
- **Error Handling:** Global exception middleware, structured errors, user-friendly messages, detailed logging
- **Logging:** Structured, correlation IDs, AI pipeline tracing, security events
- **Monitoring:** API latency, AI latency, retrieval quality, token usage, credit consumption

## Common Commands

```bash
# Build entire solution
dotnet build IslamCopilot.sln

# Run the RAG console app
dotnet run --project ChatBot.Engine

# Run the WebAPI
dotnet run --project IslamCopilot.WebAPI

# Run SliceFactory (web UI mode)
dotnet run --project IslamCopilot.SliceFactory

# Run SliceFactory CLI
dotnet run --project IslamCopilot.SliceFactory -- create --name Product

# Run via Aspire (orchestrates WebAPI + WebPortal)
dotnet run --project IslamCopilot.AppHost

# EF Core migrations (Web Portal — SQL Server)
dotnet ef migrations add <Name> --project IslamCopilot.Common/IslamCopilot.Server.Data

# EF Core migrations (Islamic DB — PostgreSQL + pgvector)
dotnet ef migrations add <Name> --project IslamCopilot.Core --context IslamicDbContext
```

## Tech Stack

- **Framework:** .NET 10 (all projects)
- **Databases:** PostgreSQL + pgvector (RAG/embeddings), SQL Server (web portal), SQLite (offline mobile)
- **ORM:** Entity Framework Core 10
- **AI:** Microsoft.Extensions.AI + OpenAI-compatible API (NVIDIA NIM / Ollama)
- **UI:** Blazor Server (web portal), .NET MAUI Blazor Hybrid (mobile/desktop)
- **Styling:** Tailwind CSS
- **Orchestration:** .NET Aspire (AppHost)
- **Auth:** ASP.NET Identity (Microsoft Identity, email/2FA)
- **Background Jobs:** Hangfire or Worker Service
- **Payments:** Subscription purchase, renewals, billing

## Key Patterns

- **No navigation properties** on EF entities — explicit joins only
- **IDbContextFactory** for `IslamicDbContext`; direct `DbContext` in portal
- **Strategy pattern** for processing (`IProcessingStrategy` — Direct, Ranked, Categorized, Structured)
- **Assembly-scanned controller registration** via `FeaturesRegistrationExt`
- **Template-based code gen** in SliceFactory (`__ComponentPrefix__` placeholders)
- **Separate enums project** (`IslamCopilot.Common`) so enums are shareable across UI and data layers
- **Repository pattern** over EF Core (no business logic leaking through)

## Important Notes

- `ChatBot.Engine/appsettings.json` contains API keys — never commit real keys
- All 165+ docs files at `docs/` contain the full product spec — consult them before making architectural decisions
- The AI pipeline docs (`docs/10-AI/`) define the exact flow: Query → Classify → Plan → Route → Retrieve → Validate → Rank → Compress → Cite → Respond
- Run `/graphify update` after code changes to keep the knowledge graph in sync