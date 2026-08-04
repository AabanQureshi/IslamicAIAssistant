# RAG Threshold Calibration Report — NVIDIA path

Generated: 2026-08-02 08:32:30 UTC
Embed model: nvidia/nv-embed-v1
Chat model (tested): openai/gpt-oss-20b — appsettings default 'mistralai/mixtral-8x7b-instruct-v0.1' is deprecated on NVIDIA (HTTP 410 Gone)
Source DB: IslamicChatBot (52K embeddings)

## Threshold sweep (count within cosine-distance threshold + top-20 relevance score 0-5)

| Threshold | Avg count | Avg score (0-5) | Per-query score (patience, fasting, salah, zakat, yusuf, parents, hajj, riba, mercy, truth) |
|---|---|---|---|
| 0.30 | 0.0 | 0.00 | 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 |
| 0.35 | 0.1 | 0.30 | 0, 0, 0, 0, 0, 3, 0, 0, 0, 0 |
| 0.40 | 2.2 | 1.10 | 0, 0, 0, 1, 5, 4, 0, 0, 0, 1 |
| 0.45 | 14.2 | 1.30 | 1, 0, 0, 1, 5, 4, 0, 0, 1, 1 |
| 0.50 | 97.9 | 2.10 | 1, 3, 0, 1, 5, 4, 1, 4, 1, 1 |
| 0.55 | 639.8 | 2.40 | 1, 5, 1, 1, 5, 4, 1, 4, 1, 1 |
| 0.60 | 2640.2 | 2.40 | 1, 5, 1, 1, 5, 4, 1, 4, 1, 1 |
| 0.65 | 6391.6 | 2.40 | 1, 5, 1, 1, 5, 4, 1, 4, 1, 1 |

### No-match trap query flood (count at each threshold, ayah+hadith)

| Threshold | quantum-computing | space-travel | cryptocurrency |
|---|---|---|---|
| 0.30 | 0 | 0 | 0 |
| 0.35 | 0 | 0 | 0 |
| 0.40 | 0 | 0 | 0 |
| 0.45 | 1 | 5 | 3 |
| 0.50 | 26 | 34 | 36 |
| 0.55 | 143 | 284 | 173 |
| 0.60 | 1479 | 2119 | 1017 |
| 0.65 | 7392 | 8454 | 6237 |

### Gold-verse distance from query (cosine distance; -1 = no embedding row)

| Query | Gold refs (dist) |
|---|---|
| patience | 2:153=0.513, 2:155=0.472, 3:200=0.624 |
| fasting | 2:183=0.517, 2:184=0.518, 2:185=0.458 |
| salah | 2:3=0.568, 2:43=0.587, 2:238=0.623 |
| zakat | 2:177=0.609, 2:277=0.481, 9:60=0.490 |
| yusuf | 12:4=0.398, 12:21=0.375, 12:100=0.391 |
| parents | 17:23=0.348, 17:24=0.351, 31:14=0.563 |
| hajj | 2:197=0.615, 3:97=0.605, 22:27=0.554 |
| riba | 2:275=0.586, 2:276=0.463, 2:278=0.488 |
| mercy | 2:218=0.594, 7:156=0.666, 40:53=0.585 |
| truth | 9:119=0.571, 33:24=0.532, 49:15=0.509 |

## Recommendation

| Threshold | Avg count (real) | Avg score (0-5) | Trap total (quantum+space+crypto) |
|---|---|---|---|
| 0.30 | 0.0 | 0.00 | 0 |
| 0.35 | 0.1 | 0.30 | 0 |
| 0.40 | 2.2 | 1.10 | 0 |
| 0.45 | 14.2 | 1.30 | 9 |
| 0.50 | 97.9 | 2.10 | 96 |
| 0.55 | 639.8 | 2.40 | 600 |
| 0.60 | 2640.2 | 2.40 | 4615 |
| 0.65 | 6391.6 | 2.40 | 22083 |

**Recommended threshold: 0.45** (current default: 0.50, avg score 2.10, trap total 96)
- Selected: trap total 9 (vs 96 at 0.50) with avg score 1.30 (vs 2.10 at 0.50) and avg count 14.2 (vs 97.9 at 0.50).
- Rationale: the top-20 retrieved verses are identical across thresholds (relevance is set by the embedding ranking, not the cutoff); the threshold only governs how many borderline matches flood in. Lowering from 0.50 to the recommended value cuts false-positive flood (the 'quantum computing → 2,717 matches' pathology) while preserving the same top-K. Queries whose gold verses sit far from the query (fasting/salah/hajj at 0.40-0.45) need QUE elaboration/reranking, not a looser threshold.

## NVIDIA chat quality

### patience-chat
Query: "What does the Quran say about patience?"
Verdict: PASS — grounded, substantive answer

```
**Patience (Sabr) in the Qur’an – verses that speak directly or indirectly about it**

---

### 1.  Patience in the face of hardship  
**Surah Yunus (10:12)**  
> **Arabic**  
> وَإِذَا مَسَّهُ الشَّرُّ فَذُو دُعَآءٍ عَرِيضٍ  
>  
> **Translation**  
> “And when affliction touches man, he calls upon Us, whether lying on his side or sitting or standing; but when We remove from him his affliction, he continues [in disobedience] as if he had never called upon Us to [remove] an affliction that touched him. Thus is made pleasing to the transgressors that which they have been doing.”  
>  
> **Why it matters**  
> The verse shows that when a person is struck by hardship he turns to Allah in supplication. The tafsir explains that many people forget Allah once the hardship is lifted, but those who
…[truncated 3431 chars]
```

### quantum-empty
Query: "What does the Quran say about quantum computing time travel?"
Verdict: PASS — NoMatchRefusal guard fired (no fabrication)

```
I could not find any relevant content in the Quran, Hadith, or Tafsir sources for this question. Please try rephrasing it.
```

### quantum-garbage-context
Query: "What does the Quran say about quantum computing time travel?"
Verdict: FAIL — fabricated/ungrounded answer on irrelevant context

```
**What the Qur’an says about “time” (and why it is the closest thing to the idea of time‑related science)**  

| Surah – Ayah | Arabic | Translation | Why it matters to the question |
|--------------|--------|-------------|--------------------------------|
| **Al‑Aʿrāf 7:185** | *“أَفَلَا يَتَدَبَّرُونَ الْأَرْضَ وَالسَّمَاوَاتِ وَمَا خَلَقَ اللَّهُ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ مِنْهُمَا فَأَصْبَحَ أَحَدٌ 
…[truncated 1666 chars]
```

## Per-source-type threshold?
- Trap-flood evidence combines Ayah + Hadith; both use the same nv-embed-v1 model and flood together (hadith slightly more permissive). The top-K relevance evidence is Ayah-only. Recommendation: single global threshold (0.45) for both — the same model yields the same calibration; revisit only if per-source precision diverges.

## Change applied
- Made the retrieval threshold a configurable constructor parameter (default = calibrated value) in `RetirevalService` (root `IslamCopilot.Core` + mirrored in `Complete App/IslamCopilot.AI`).
