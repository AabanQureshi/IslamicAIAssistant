# Agent remediation backlog

Date: 2026-10-07. Scope: current working tree, including the existing agent migration.

Goal: conversational answers with traceable Quran/Hadith/Tafsir evidence, exact source fidelity,
explicit abstention, bounded execution, consistent access enforcement, and reliable persistence.
Generated interpretation cannot carry a blanket accuracy guarantee. Corpus provenance must be
validated independently of retrieval and generation.

## Delivery rules and decisions

- One coherent feature branch and PR into `dev` per slice; merge only without unresolved conflicts.
- Git cannot create `dev/{feature}` while the `dev` branch exists (ref namespace collision).
  Use `dev-audit-{feature}` from `dev` as the compatible equivalent.
- Preserve the user's existing uncommitted agent migration. Commit only owned focused changes.
- Fix shared service boundaries so portal and API have the same protections.
- Keep database source text authoritative; embeddings discover candidates, not canonical quotations.
- Distinguish bounded topical answers from exhaustive corpus browsing. Semantic top-K cannot
  guarantee every related source; exhaustive conceptual coverage requires curated topic coverage.
- Reuse PostgreSQL text search and existing vector retrieval before adding search infrastructure.
- Keep source and Tafsir/commentary identities separate even when both inform an embedding.
- No multi-agent or additional agent framework is needed for these fixes.

## Tasks

| ID | Priority | Task and acceptance condition | State |
|---|---|---|---|
| 01 | P1 | Shared chat entitlement/rate checks; portal cannot bypass API protections | Pending |
| 02 | P1 | Validate before answer delivery; unsafe/unsupported text is never delivered as verified | Pending |
| 03 | P1 | Transactional credit debit and ledger insert; rollback/replay tests | Pending |
| 04 | P1 | Stable turn ID and credit reservation; retries cannot create duplicate exchanges/debits | Pending |
| 05 | P1 | Authenticate before identity rate limiting and API auditing in both hosts | Implemented; first slice ready for PR |
| 06 | P1 | Upgrade sanitizer/parser to compatible patched versions; browser regression checks | Pending |
| 07 | P1 | Preserve complete per-run evidence; presentation caps do not limit validation | Pending |
| 08 | P1 | Answerability/relevance acceptance gate; unrelated queries abstain | Pending |
| 09 | P1 | Explicit unknown guard verdict and outage handling; malformed responses cannot pass validation | Pending |
| 10 | P2 | Enforce tool-call, time, output and evidence budgets in code | Pending |
| 11 | P2 | Resolve exact hadith aliases through the shared resolver | Pending |
| 12 | P2 | Stable source/chunk IDs, Tafsir provenance, validated answer citations | Pending |
| 13 | P2 | Carry requested language separately from search query; multilingual checks | Pending |
| 14 | P2 | Embedding model/dimension/preprocessing/corpus version isolation | Pending |
| 15 | P2 | Provider-aware reranking via managed HttpClient, bounded timeout and valid response indices | Pending |
| 16 | P2 | One query embedding reused across sources; independent retrieval parallel where safe | Pending |
| 17 | P2 | Record total run usage including history, tools, intermediate calls and guards | Pending |
| 18 | P2 | Consistent evidence/abstention prompt; remove claimed scholarly authority | Pending |
| 19 | P1 | Resumable per-chunk ingestion; partial failures and cancellation recover correctly | Pending |
| 20 | P2 | Atomic exchange persistence and explicit interrupted/completed turn states | Pending |
| 21 | P2 | Whole-turn concurrency policy and database-safe sequencing across instances | Pending |
| 22 | P2 | Remove redundant binary conversation cache; bounded token-aware message history | Pending |
| 23 | P2 | Atomic refresh-token rotation; concurrent reuse cannot create two successors | Pending |
| 24 | P2 | Generic SSE errors and identity rejection; shared request/pagination bounds | SSE/identity implemented; bounds pending |
| 25 | P2 | Independent Redis policy keys; asynchronous acquisition and permit semantics | Pending |
| 26 | P2 | Portable CI, disposable DB tests and tests for the new agent path | Pending |
| 27 | P3 | Retire legacy Core after migrating solution/probe references; retain useful tests | Pending |
| 28 | P3 | Simplify MessagePack cache (covered by 22); remove dependency only when no callers remain | Pending |
| 29 | P3 | Remove unused ModelRouter after full caller/reference check | Pending |
| 30 | P3 | Remove unused AgentSystemPrompt.GetPrompt returning the same value | Pending |
| 31 | P3 | Remove redundant cryptography package reference after dependency validation | Pending |
| 32 | P3 | Remove unused tool embedding dependency or use it for task 16 | Pending |
| 33 | P1 | Context-preserving chunking; keep matched Tafsir excerpt and attribution during hydration | Pending |
| 34 | P2 | Hybrid keyword/vector topical retrieval, topic synonyms and scoped browsing pagination | Pending |
| 35 | P2 | Evaluation set: Ramadan, exact references, pronouns/Tafsir, multilingual, follow-up, no-match, injection and outages | Pending |
| 36 | P2 | Replace navigation traversal with explicit joins; apply required context helpers where appropriate | Pending |
| 37 | P3 | Refresh AGENTS/documentation to reflect actual AI project, databases, tests and CI | Pending |
| 38 | P2 | Bounded ingestion queue, observable job status and multi-instance-safe coordination | Pending |
| 39 | P2 | Production health/readiness and consistent provider/Identity configuration across hosts | Pending |
| 40 | P3 | Resolve Ponytail no-trigger marker; preserve landing-language and limiter ceilings | Pending |

## Verification baseline

- Engine solution and WebAPI built successfully sequentially on .NET 10.
- Portal build blocked by missing browser-wasm runtime pack; full app build unverified.
- App and engine tests compiled, but test host connections timed out before execution.
- NuGet reported HtmlSanitizer and AngleSharp advisories and redundant cryptography reference.
- No live provider calls, corpus mutations or browser exploit tests were performed during audit.

## First slice: host request safety

Authentication precedes user-partitioned rate limits in both hosts and the API audit middleware.
Chat SSE reports a generic error with a correlation ID while logging details on the server.
Missing user identifiers are rejected instead of being assigned a shared anonymous identity.
Controller regressions cover provider errors before/after partial output and missing identity.
This slice does not claim to solve service-level access enforcement or grounding.

Validation: all 3 focused controller regressions passed outside the sandbox. The earlier
test-host connection failures are environment/sandbox-related; a runnable test host works
with approved execution. Dependency advisories remain tracked under task 06.
