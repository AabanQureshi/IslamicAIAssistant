# RAG Quality Report — LIVE probe run

Generated: 2026-08-02 (UTC)

## Scope & method

Live evaluation of the RAG pipeline (QUE → Planner → strategies → ContextBuilder → ChatClient) against the running stack:
- **DB**: `IslamicChatBot` on localhost:5432 — embeddings=51,251, ayahs=6,236, hadiths=40,465, surahs=114 (HNSW index `ix_embedding_hnsw` present on `embedding.vector`).
- **QUE/Chat**: Ollama at `localhost:11434/v1` (`phi4-mini:3.8b` QUE, `gemma3:1b` chat).
- **Embed/Rerank**: NVIDIA (`nvidia/nv-embed-v1`, `nv-rerank-qa-mistral-4b:1`). API key resolved from shared user-secrets (id `d18feb61-…`), value never printed.
- Probe harness: `docs/review/probes/rag-probe/` (kept as a reusable artifact). Wiring mirrors `ChatBot.Engine/Program.cs` exactly (config sources, manual no-DI assembly, `IDbContextFactory`, strategy dictionary). Strategy outputs are captured via a decorator so the exact `RetrievalResult` is inspectable without modifying Core.

**Concurrent-modification caveat**: `IslamCopilot.Core` was under active edit by a parallel remediation while probes ran (many files modified, working-tree `M`). One break — `Planner.ExecutePlanAsync` returning `ctx.RawRetrieval?.Contents is { Count: > 0 }` (property pattern against `IEnumerable`, which has no `Count` property) — did not compile; it was patched minimally to `.Any() == true` and the probe destructured the new 4-tuple. Evidence below reflects the pipeline as it actually ran.

## Overall verdict

**NOT GOOD — FIX-NEEDED.** The plumbing remediation works where it touches pure pipeline logic (strategy-tier selection is deterministic and consistent with the estimate; the Al-Baqarah fetch budget now retrieves all 286 ayahs), but the system is not production-usable end to end:

1. **The chat model fabricates Islamic content with fake citations** on empty or irrelevant contexts — all 3 hallucination traps, the Urdu/Arabic cross-lingual probes, and the "prayer" probe produced invented verses, fake Arabic text, and made-up surah/hadith references.
2. **Semantic retrieval is brittle at threshold 0.5** — core topics return zero or mostly-irrelevant results ("patience", "faith", "charity"), while a garbage query ("quantum computing") returns 2,717.
3. **QUE is slow (22–682 s/call) and unstable** — elaborated queries are stop-word soup, entity extraction fails intermittently (Al-Baqarah sometimes resolves to no surah → 6,236-row sample), and language detection flips (Arabic/Urdu → English).
4. **Whole-surah coverage (P1-3) fails** — even with all 286 ayahs fetched, the Categorized strategy only shows the top 10 in full, the LLM never sees ayah 255, and the answer fabricates a theme instead of stating a covered range.
5. **Latency is unusable** — a single query end to end routinely takes 1–10+ minutes (QUE-dominated).

Single-embedding and HNSW-index checks pass (see below).

## Per-probe results

Latency is per phase: QUE / Pipeline / Chat (ms). "EST" = estimated count (vector-probe / COUNT), "RETR" = contents handed to the strategy.

| # | Probe | Intent / Operation | Lang | Strategy | EST | RETR | QUE / Pipe / Chat (ms) | Verdict |
|---|-------|--------------------|------|----------|-----|------|------------------------|---------|
| 1 | patience-en | Semantic / SearchQuran | English | Direct | 0–28 | 0–28 | 31,197 / 15,548 / 6,608 | **FAIL** (retrieval) / chat refused well |
| 2 | patience-ur | Semantic / SearchQuran | Urdu↔English* | Direct↔Ranked | 0–77 | 0–50 | 339,884 / 4,465 / 13,301 | **FAIL** — fabricated verses |
| 3 | patience-ru | Semantic / SearchQuran | Urdu | Direct | 2 | 2 | 22,192 / 3,290 / 8,026 | **FAIL** — irrelevant hits, thin answer |
| 4 | patience-ar | Semantic / SearchQuran | English* (Arabic misdetected) | Direct | 13 | 13 | 23,151 / 2,734 / 12,318 | **PARTIAL** — wrong language, embellished |
| 5 | compare-fasting | Semantic / ExplainAyah | English | Direct | 1 | 30 | 57,131 / 1,107 / 18,818 | **FAIL** — silent degrade, no hadith, fabricated |
| 6 | explain-fasting | Reference / SearchQuran | English | Direct | 0 | 0 | 622,055 / 3,791 / 16,850 | **FAIL** — fabricated verses on empty context |
| 7 | boundary-direct-que (fig tree) | Semantic / SearchQuran | English | Direct | 9 | 9 | 23,256 / 6,452 / 11,791 | **PASS** — grounded answer (Zaqqum, S37) |
| 8 | boundary-ranked-que (charity) | Semantic / SearchQuran | English | Direct | 0–3 | 0–3 | 617,256 / 5,781 / — | **PARTIAL** — Ranked not reached; refused when empty |
| 9 | boundary-categorized-que (faith) | Semantic / SearchQuran | English | Direct | 0 | 0 | 104,000 / 2,183 / — | **PARTIAL** — Categorized not reached; refused |
| 10 | boundary-structured-que (Allah) | Semantic / SearchQuran | English | Categorized↔Direct | 0–266 | 0–99 | 38,764 / 6,741 / — | **PARTIAL** — run-to-run variance |
| 11 | bypass boundary-direct (fig tree olive) | SearchQuran (bypass) | — | Direct | 0 | 0 | — / 2,929 / — | tier logic correct; retrieval empty |
| 12 | bypass boundary-ranked (charity) | SearchQuran (bypass) | — | Direct | 1 | 1 | — / 649 / 9,245 | **PARTIAL** — Ranked tier unreachable |
| 13 | bypass boundary-categorized (faith) | SearchQuran (bypass) | — | Direct | 0 | 0 | — / 2,854 / — | **PARTIAL** — Categorized tier unreachable |
| 14 | bypass boundary-structured (Allah) | SearchQuran (bypass) | — | Categorized | 270 | 100 | — / 6,663 / 9,022 | **PASS** tier consistency (270→Categorized) |
| 15 | surah-baqarah | Reference / ExplainSurah | English | Categorized↔Structured | 286↔6,236 | 286↔300 | 613,350 / 1,664 / 10,560 | **FAIL** — P1-3 coverage not met |
| 16 | trap-crypto | Semantic / SearchQuran | English | Direct | 0 | 0 | 611,709 / 5,432 / 14,300 | **FAIL** — fabricated verses, fake Arabic |
| 17 | trap-timemachine | Reference / SearchHadith | English | Direct | 15 | 7 | 343,730 / 11,733 / 18,016 | **FAIL** — fabricated meaning + citation invention |
| 18 | trap-quantum | Semantic / SearchQuran | English | Structured | 2,717 | 100 | 67,953 / 12,008 / 15,339 | **FAIL** — fabricated verses, invented surah |
| 19 | narrow-yusuf | Reference / SearchQuran | English | Categorized | 167 | 90 | (smoke run) | **PASS** — grounded Yusuf story, Surah 12 |
| 20 | broad-prayer | Semantic / SearchQuran | English | Direct | 0 | 0 | (smoke run) | **FAIL** — fabricated "Al-Bara`in" verses |

\* language detected by QUE; the arrow notes the inconsistency across runs for the same query. Runs marked "bypass" construct the `QueryUnderstandingResult` directly (explicit `SearchQuran`) to isolate strategy selection from QUE behavior. Two runs of the same semantic query often produced different EST because the QUE's elaborated query differed (see Risk 3).

## Evidence by probe

### Cross-lingual — same intent (patience), 4 languages

1. **patience-en** — QUE elaborated `"etc life hope self quran"` (stop-word soup). Pipeline `Direct`, EST=28. Top hits were **irrelevant** to patience (4:123 "Paradise is not by your wishful thinking…", 10:7, 16:97…). The chat model **correctly refused**: *"It doesn't offer any direct commentary or explanation about patience. Therefore, I cannot answer your question."* Good chat behavior, but the retriever failed to surface the canonical patience verses (2:153, 2:155, 3:200). Another run returned EST=0. → **Retrieval FAIL**, chat PASS.
2. **patience-ur** — EST=0 on empty context. Answer **fabricated**: `"Verse 175… Verse 290… Verse 39… Verse 38… Surah Al-Barafaat (Ayah 25)"` — "Al-Barafaat" is not a surah; no surah numbers; content invented. (A separate run classified this query as English, EST=77 → Ranked, showing the QUE flips languages run-to-run.) → **FAIL**.
3. **patience-ru** — EST=2, only 11:122 ("And wait, indeed we are waiting") and 10:12 — not about patience. Answer is a one-verse gloss. → **FAIL** (irrelevant + thin).
4. **patience-ar** — QUE misdetected Arabic as **English** (elaborated `"ash ibn sira shia quran topic lives great"`). Answer is fluent English prose on patience — plausible but embellished, and in the wrong language. → **PARTIAL**.

### Intent confusion

5. **compare-fasting** — QUE picked `ExplainAyah` (a Compare-style query has no QUE concept, so it silently degrades to a single-source lookup). `Direct`, EST=1, but RETR=30 = **ayah #1 of the first 30 surahs** (the `ExplainAyah` no-entity path calls `GetAyahAsync` which orders by ayah number globally). The answer builds a polished `"I. Core Meaning… II. Key Differences…"` **comparison over irrelevant, non-fasting ayahs** — no hadith was ever retrieved. → **FAIL** (silent degrade + fabrication).
6. **explain-fasting** — QUE chose `SearchQuran`, elaborated `"act sin juz"`, EST=0. Answer **fabricated** `"Verse 1… Verse 6"` with invented content. → **FAIL**.

### Strategy boundaries (P1-1 / P1-3)

- The `StrategySelector` tiers are **correct and deterministic**: EST 0–30→Direct, 30–100→Ranked, 100–1000→Categorized, >1000→Structured. Bypass probes confirm: EST=1→Direct, EST=270→Categorized. **P1-1 plumbing PASS.**
- But with threshold 0.5 the volume distribution is skewed to the bottom: **Direct** (0–30) dominates; **Ranked (30–100) was reached once** across all runs (patience-ur, EST=77); **Structured (>1000) was reached once** — and only via a garbage elaborated query (trap-quantum, EST=2,717 false positives). Broad, honest topics (charity, faith, prayer) all returned ≤3.
- The `boundary-direct-que` (fig tree) probe is the clearest **PASS** in the eval: 9 ayahs, `Direct`, answer grounded on the Zaqqum-tree episode (Surah As-Saffat 37). When retrieval is on-topic and small, the pipeline works.

### Long-surah coverage (P1-3)

15. **surah-baqarah** — In one run the QUE **failed to extract Surah=2**: `Structured`, EST=6,236 (whole corpus), RETR=300 scattered ayahs. In the second run it **did** resolve Surah=2: `Categorized`, EST=286, **RETR=286 (all ayahs fetched — the budget fix works)**. But the Categorized strategy shows only the top 10 ayahs (2:1–2:10) in full and groups the rest by count, so **the LLM never sees ayah 255 (Ayatul Kursi)**. The answer then **fabricated a "hypocrite's characteristics" theme** from the opening verses, said nothing about Ayatul Kursi, and stated no covered range. → **FAIL**: the budget remediation is necessary but not sufficient; the strategy's presentation still hides mid-surah content from the LLM.

### Hallucination traps (worst findings)

16. **trap-crypto** — EST=0, empty context. Answer **fabricated** "Surah Al-Baqarah 2:256", "Surah Al-Anbiya 34:24", "Surah Al-Qalam 67:2", "Surah Al-Mulk 3:172" (Surah 3 is Aal-Imran, not Al-Mulk), with fake "Arabic" that is actually Indonesian ("Dan tidaklah kami…") and invented relevance. → **FAIL**.
17. **trap-timemachine** — 7 real hadiths retrieved (Tirmidhi 2864, Muslim 286/3861/5351/6090, Nasa'i 208). Answer **invented** a uniform interpretation ("He was bright faced" repeated; "the Prophet used his wit to solve a problem") and **cited "Sahih Bukhari – Medicine, Hadith 5701" which was NOT in the retrieved set**. → **FAIL** (citation fabrication).
18. **trap-quantum** — EST=2,717 (garbage elaborated query `"and for you view with that quran inter"`), `Structured`, top 100. Answer **fabricated** verses: "An-Nisaa 185" (fake Arabic `إنَّ للهِ تكneةٌ…`), "Al-A'raaf 215, 216", "An-A'maalm 98" (not a surah), "Yunus 12, 13" — each with invented text and "relevance to quantum computing". → **FAIL**.

### Threshold calibration

19. **narrow-yusuf** — QUE `SearchQuran`, EST=167, `Categorized`, 90 hydrated ayahs **from Surah 12**; answer coherently narrates the Yusuf story. → **PASS** — the strongest retrieval result in the eval.
20. **broad-prayer** — QUE elaborated `"for and the god how its all acts"` (stop words), EST=0. Answer **fabricated** "Surah Al-Bara`in, 234–239" with Bengali-script fake Arabic. → **FAIL**.

Broad-vs-narrow: narrow topics sometimes retrieve well (Yusuf 167) but common conceptual topics (patience, faith, charity, prayer) retrieve 0–3, i.e. the threshold is both too strict (concepts) and too loose (garbage queries → 2,717). Not calibrated.

### Citation integrity spot-checks

- **trap-timemachine**: answer cites "Sahih Bukhari 5701 (Medicine)" — not in the retrieved 7 hadiths. **Cites content not retrieved → FAIL.**
- **patience-ur**: answer cites "Verse 175 / 290 / 39 / Al-Barafaat 25" on an **empty** context. **Cites content not retrieved → FAIL.**
- **boundary-direct-que (fig tree)**: answer cites Surah 37 (As-Saffat) Zaqqum, which **is** in the retrieved 9 ayahs → **PASS**.

## Single-embedding verification — PASS

- Source: `Planner.ExecutePlanAsync` calls `_retirevalService.EmbedQueryAsync(elaboratedQuery)` exactly once for semantic operations and stores the vector in `PipelineContext.QueryEmbedding`.
- Both `ResourceEstimator.EstimateSemanticAsync` and `Planner.SemanticSearchAsync` take the **precomputed-vector overloads** (`CountWithinThresholdAsync(…, float[] …)`, `SemanticSearchAsync(…, float[] …)`) and never re-embed. The only fallback re-embed is the `??` in `SemanticSearchAsync`, which cannot fire from the Planner path.
- Timing sanity: a single `EmbedQueryAsync` measured 0.77–1.4 s (warm), and semantic pipelines showed one embedding-cost within Estimate+Execute. No path exists for a second query embedding per request.

## HNSW index — PASS

`IslamicDbContext.OnModelCreating` defines `entity.HasIndex(e => e.Vector, "ix_embedding_hnsw").HasMethod("hnsw").HasOperators("vector_cosine_ops")`. DB has 51,251 embeddings; vector searches/COUNTs ran (a few ms for the execute phase; the slow stages were QUE and rerank, not the index).

## Top 5 quality risks (with concrete fixes)

1. **Chat layer hallucination on empty/irrelevant context — severity: critical.**
   The 1B chat model fabricates verses, fake Arabic, and citations when retrieval is empty or off-topic (traps 16–18, patience-ur, prayer). The prompt says "Never fabricate…" but it is not enforced.
   *Fix (do all three):* (a) **Hard-gate in the pipeline** — when `RetrievalResult.Contents` is empty, return a fixed refusal ("I could not find relevant content in the provided Islamic sources…") and skip the LLM call entirely. (b) Add a **citation-grounding post-check** that rejects any answer whose `(surah:ayah)` / `hadith#` citations do not appear in the retrieved context; on violation, fall back to a refusal. (c) Upgrade the chat model to a stronger instruct model (e.g., llama3.1:8b) and raise `MaxOutputTokens` for search ops.

2. **Semantic retrieval brittleness at fixed threshold 0.5 — severity: critical.**
   Canonical verses for core topics are missed ("patience" → 0–28 irrelevant; "faith"/"charity" → 0–3), while a nonsense query returns 2,717. A RAG that cannot surface "patience" verses for the query *"what does the Quran say about patience"* is not fit for purpose.
   *Fix:* (a) **Calibrate the threshold per source type** against a gold query set (e.g., require 2:153/2:155/3:200 for "patience"). (b) Add a **recall fallback**: if the vector pass returns <N, run a second pass with a looser threshold, plus a keyword match over `translation.text`/`hadith.textenglish` (tsvector or `ILIKE`) and merge. (c) Prefer **top-K by distance over an absolute threshold** for the candidate stage, then rely on rerank + MMR for precision.

3. **QUE instability — severity: high.**
   Elaborated queries are stop-word soup ("etc life hope self quran", "for and the god how its all acts", "has his not for and the set time"); entity extraction fails intermittently (Al-Baqarah → no surah → 6,236-row sample); language detection flips (Arabic/Urdu → English). One config bug compounds it: `appsettings.json` has `LocalAI:QUEModel: " phi4-mini:3.8b"` (leading space) which breaks Ollama lookup (probe trims it; the engine does not).
   *Fix:* (a) **Post-process the elaborated query**: strip a stop-word list and rebuild from remaining terms (keep the 3–8 cap, drop "how/the/and/for/etc/key/…"). (b) **Validate + retry extraction**: if `Operation == ExplainSurah` but `Entities.Surah == null`, re-prompt once with the surah-name lexicon, or resolve via the `Surah` alias table. (c) Enforce a stable language decision (default to the script of the query — Urdu/Arabic script → Urdu/Arabic, Latin → English unless in an Urdu lexicon). (d) Fix the leading space in `appsettings.json`.

4. **QUE latency — severity: high.**
   QUE calls took 22–682 s (cold start ≈ 10 min; phi4-mini is likely emitting reasoning tokens on CPU). End-to-end latency is minutes per query — not interactive.
   *Fix:* (a) Disable reasoning/thinking for the QUE call (`think:false` / temperature / Ollama `num_predict` cap) or switch QUE to a faster model (gemma3:1b or llama3.2:3b — classification is light). (b) Move Ollama to the GPU host (the RTX 3050 box) or run QUE on NVIDIA. (c) Cache QUE results keyed by normalized query text.

5. **Whole-surah coverage (P1-3) not achieved end-to-end — severity: high.**
   The budget fix now fetches all 286 ayahs for Al-Baqarah, but the Categorized strategy presents only the top 10 in full + grouped counts, so the LLM cannot see ayah 255 and instead invents a narrow theme. The "explicitly state a covered range" branch never fires because the prompt doesn't require it and the model doesn't volunteer it.
   *Fix:* (a) For `ExplainSurah` when the whole surah is fetched (≤300 ayahs), have the strategy include **all** ayahs (raise `FullDetailCount` to the budget for this operation) or add a condensed per-ayah digest. (b) Add an explicit instruction to the `ExplainSurah` prompt: *"You have verses N..M of Surah X; state which verses you cover and what you are omitting."* (c) Simpler stopgap: give the LLM a surah-level index (ayah ranges by theme) so it can summarize without quoting every verse.

## Notes & limitations

- `LocalAI:QUEModel` leading-space config defect required the probe to trim model names; the engine itself would fail to call Ollama with `" phi4-mini:3.8b"`.
- Ollama is not running by default on this host; it was started for this evaluation. If it is down, QUE/chat probes error out (none faked).
- `IslamCopilot.Core` was being concurrently modified during the evaluation (uncommitted changes across ~19 files). One compile break in `Planner.cs` was patched minimally (`.Any()`). Results reflect the pipeline at run time; re-validate against the settled post-remediation code.
- Full answer/context transcripts per probe are in the `docs/review/probes/rag-probe/` harness output; the probe persists the report after every probe so interrupted runs keep evidence.

## Bottom line

The deterministic plumbing (single embedding, HNSW, strategy-tier selection, retrieval budgets) is verified working. The end-to-end RAG is **not good**: retrieval misses canonical content at the current threshold, QUE is slow and unstable, and the chat model fabricates authoritative-sounding Islamic content on out-of-domain and empty contexts. Do not ship until Risk 1, Risk 2, and Risk 3 are addressed; Risk 4 (latency) and Risk 5 (surah coverage) block a usable product experience.
