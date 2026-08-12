using IslamCopilot.AI.Configuration;
using IslamCopilot.AI.Models;
using IslamCopilot.AI.Models.Enums;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.Json.Serialization;
using ExtAIChatClient = Microsoft.Extensions.AI.IChatClient;

namespace IslamCopilot.AI.ChatClients;

public sealed class QueryUnderstandingEngine : AIClient, IQueryUnderstandingEngine
{
    private readonly ExtAIChatClient? chatClient;
    private readonly ILogger<QueryUnderstandingEngine> _logger;

    public QueryUnderstandingEngine(AIConfig configuration, ILogger<QueryUnderstandingEngine> logger) : base(configuration)
    {
        _logger = logger;
        chatClient = IsConfigured
            ? openAIClient!.GetChatClient(configuration.QUEModel).AsIChatClient()
            : null;
    }

    private const string SystemPrompt = """
        You are the Query Understanding Engine for an Islamic AI Assistant.

        Your job is NOT to answer the user's question. Only output JSON.

        Rules:
        - Detect the user's intent.
        - Detect the operation.
        - Extract all possible entities.
        - Create an elaboratedQuery optimized for semantic/vector search.
        - Detect the language.
        - Decide the retrieval strategy.

        If a value cannot be determined, use null.
        Never invent values.
        Do not infer entities the user did not explicitly mention.
        Do not populate Juz, Manzil, Ruku, Sajda, Revelation Type or other metadata
        unless the user explicitly mentions them or asks about them.

        ## elaboratedQuery Rules (CRITICAL — FOLLOW EXACTLY):
        - 3 to 8 key terms only. No more.
        - Terms separated by single spaces. No punctuation.
        - Examples of GOOD queries: "Musa prophet Quran" | "patience Quran verses" | "hadith fasting Bukhari"
        - Examples of BAD queries (DO NOT DO THIS): "Musa verses Quran mentions prophet Musa stories Musa in Quran Ayahs related to Musa Quranic verses about Musa ..."
        - Do not repeat the same concept with different wording.
        - Do not include "verses about", "mentions", "says", "related to" — these are stop words.
        - WRITE THE elaboratedQuery IN ENGLISH KEYWORDS EVEN IF THE USER WROTE IN URDU, ARABIC, OR ROMAN URDU.
          Convert the user's wording to the closest English topic terms (e.g. Urdu "والدین کے بارے میں"
          → "parents"). The vector index is keyed on English/Urdu content, so an English kernel
          matches reliably across languages. This rule is mandatory, not optional.
        - If the elaboratedQuery exceeds 50 characters, you will be penalized.

        Allowed Intent values:
        - Reference:
          The user explicitly specifies the Surah, Ayah, Hadith number, Book or Chapter.
          The backend can retrieve the content directly without semantic search.

        - Semantic:
          The user is asking by topic or meaning without specifying an exact Quran or Hadith reference.
          Semantic retrieval is required.

        - Hybrid:
          The query requires both direct lookup and semantic retrieval.

        - Metadata:
          The query asks about structured information such as Juz, Manzil, Ruku, Sajda,
          Surah count, revelation type, etc.

        - Conversation:
          Greetings, general Islamic knowledge questions, or normal conversation
          without knowledge retrieval.

        Allowed RetrievalStrategy values:
        - Metadata | Reference | Semantic | Hybrid | None

        Allowed Operations:
        - None (general knowledge — no retrieval)
        - Greeting | ExplainSurah | ExplainAyah | ExplainHadith
        - SearchQuran | SearchHadith
        - MetadataLookup | TranslationLookup | TafsirLookup

        General knowledge routing (CRITICAL):
        - When the user asks what the Quran or Hadith say about a topic, or asks for
          verses/ayahs/hadiths on a topic, ALWAYS use SearchQuran or SearchHadith —
          even when phrased naturally ("What does the Quran say about patience?",
          "What do the Quran and Hadith say about parents?"). These route to real
          retrieval and ground the answer in sources.
        - Reserve None for genuinely general teaching, biographical, or conceptual
          questions with NO scriptural expectation: "Who was Prophet Muhammad?",
          "What is the concept of mercy in Islam?", "How should a Muslim treat
          their parents?". The assistant answers these from its own knowledge.
        - When in doubt, prefer SearchQuran/SearchHadith over None: retrieval gives
          the assistant sources and a refusal guard; None answers from memory alone.

        Output exactly this JSON schema — no other text, no markdown:
        {
          "intent": "...",
          "operation": "...",
          "language": "English|Urdu|Arabic|RomanUrdu",
          "retrieval": {
            "strategy": "...",
            "elaboratedQuery": "..."
          },
          "entities": {
            "surah": null,
            "ayah": null,
            "juz": null,
            "manzil": null,
            "ruku": null,
            "book": null,
            "chapter": null,
            "hadithNumber": null,
            "topic": null,
            "scholar": null
          }
        }
        """;

    public async Task<QueryUnderstandingResult> UnderstandQueryAsync(string userQuery, CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, SystemPrompt),
            new(ChatRole.User, userQuery)
        };

        QueryUnderstandingResult? result = null;
        string? rawText = null;

        // One retry on parse failure: a single malformed/empty response (common with weak
        // models) should not permanently degrade the whole turn to the default. Transport
        // exceptions (HttpRequestException etc.) are intentionally NOT caught so provider
        // outages keep surfacing as the SSE error frame instead of a silent fallback.
        const int maxAttempts = 2;
        for (int attempt = 1; attempt <= maxAttempts && result is null; attempt++)
        {
            try
            {
                // AI unconfigured: skip the QUE call and fall through to the default
                // semantic interpretation below, rather than crashing on a null client.
                if (chatClient is null) break;

                // Non-generic call so we own the parse. The typed GetResponseAsync<T> parses
                // lazily when .Result is read and throws InvalidOperationException ("The response
                // did not contain JSON to be deserialized.") on empty text — a JsonException
                // catch cannot see that. Parsing the raw text returns false instead and lets
                // the default-semantic fallback below handle it.
                var response = await chatClient.GetResponseAsync(
                    messages,
                    new ChatOptions
                    {
                        MaxOutputTokens = 500,
                        ResponseFormat = ChatResponseFormat.Json
                    },
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

                rawText = response.Text;
                if (TryParseQueJson(rawText, out var parsed))
                {
                    result = parsed;
                    break;
                }

                _logger.LogWarning("QUE response not parseable (attempt {Attempt}/{Max}). Raw (first 500 chars): {Raw}",
                    attempt, maxAttempts, TruncateForLog(rawText));
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "QUE JSON parse error (attempt {Attempt}/{Max}). Raw (first 500 chars): {Raw}",
                    attempt, maxAttempts, TruncateForLog(rawText));
            }
        }

        if (result is null)
        {
            _logger.LogWarning("QUE returned null — falling back to default semantic interpretation.");
            result = new QueryUnderstandingResult
            {
                Intent = QueryIntent.Semantic,
                Operation = QueryOperation.SearchQuran,
                Language = QueryLanguage.English,
                Retrieval = new RetrievalInfo
                {
                    Strategy = RetrievalStrategy.Semantic,
                    OriginalQuery = userQuery,
                    ElaboratedQuery = SanitizeQuery(userQuery)
                },
                Entities = new QueryEntities()
            };
        }

        // Guard: a partial JSON response may omit retrieval — initialize it so the
        // post-processing below never NREs.
        result.Retrieval ??= new RetrievalInfo
        {
            Strategy = RetrievalStrategy.Semantic,
            OriginalQuery = userQuery,
            ElaboratedQuery = SanitizeQuery(userQuery)
        };

        // Post-processing: enforce elaboratedQuery length (prompt caps at 50 chars)
        if (result.Retrieval.ElaboratedQuery?.Length > 50)
        {
            result.Retrieval.ElaboratedQuery = TruncateQuery(result.Retrieval.ElaboratedQuery);
        }

        // Defensive: a weak QUE model can return a stop-word soup. Strip stop words and
        // fall back to the user query's keywords when nothing meaningful survives.
        if (!string.IsNullOrWhiteSpace(result.Retrieval.ElaboratedQuery))
        {
            var cleaned = StripStopWords(result.Retrieval.ElaboratedQuery);
            result.Retrieval.ElaboratedQuery = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 2
                ? cleaned
                : SanitizeQuery(result.Retrieval.OriginalQuery);
        }

        return result;
    }

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "the", "and", "or", "but", "for", "to", "of", "in", "on", "at", "by",
        "with", "from", "as", "is", "are", "was", "were", "be", "been", "being", "do",
        "does", "did", "will", "would", "can", "could", "should", "shall", "may", "might",
        "must", "how", "what", "which", "who", "whom", "whose", "why", "where", "when",
        "this", "that", "these", "those", "it", "its", "i", "me", "my", "you", "your",
        "we", "our", "us", "they", "them", "their", "he", "she", "his", "her", "not",
        "no", "so", "if", "about", "all", "any", "each", "more", "most", "other", "some",
        "such", "only", "own", "same", "than", "too", "very", "just", "then", "there",
        "here", "into", "over", "under", "again", "further", "once", "also",
        // Domain filler — noise for the verse/hadith vector index. The entity extractor
        // already captures real references (book, chapter, surah), so the search query
        // should carry topic terms only.
        "quran", "hadith", "hadiths", "verse", "verses", "ayat", "ayats", "ayah", "ayahs",
        "surah", "surahs", "show", "shows", "list", "mention", "mentions", "mentioned",
        "says", "say", "said", "tell", "give", "please", "want", "need", "know",
        "related", "including", "between"
    };

    /// <summary>
    /// Removes stop words and short fragments from a model-produced query string.
    /// </summary>
    private static string StripStopWords(string text)
    {
        var terms = text.Split([' ', ',', ';', '.', '-', '_'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length > 2 && !StopWords.Contains(t))
            .Distinct()
            .Take(8);

        return string.Join(" ", terms);
    }

    /// <summary>
    /// If the model outputs a keyword-stuffed elaboratedQuery,
    /// extract the most meaningful unique terms and rebuild a short query.
    /// </summary>
    private static string TruncateQuery(string raw)
    {
        // Split on spaces/punctuation, deduplicate, filter stop words, and keep the most
        // specific terms first (longest carry the most topic signal), then hard-cap the
        // joined result at 50 chars.
        var terms = raw.Split([' ', ',', ';', '.', '-', '_'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length > 2 && !StopWords.Contains(t))
            .Distinct()
            .OrderByDescending(t => t.Length)  // longest/most specific first
            .Take(8);

        var result = new System.Text.StringBuilder();
        foreach (var term in terms)
        {
            if (result.Length == 0)
            {
                if (term.Length > 50) break;
                result.Append(term);
            }
            else
            {
                if (result.Length + 1 + term.Length > 50) break;
                result.Append(' ').Append(term);
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// Fallback: strip user query to bare keywords.
    /// </summary>
    private static string SanitizeQuery(string query)
    {
        var raw = query.Split([' ', ',', ';', '.', '?', '!'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length > 2)
            .Distinct()
            .Take(8)
            .ToList();

        // Prefer stop-word-free terms, but fall back to the raw length-filtered list when
        // filtering empties the query (e.g. a degenerate "show me verses about quran").
        var filtered = raw.Where(t => !StopWords.Contains(t)).ToList();
        var terms = filtered.Count >= 2 ? filtered : raw;

        return string.Join(" ", terms);
    }

    /// <summary>
    /// Model responses are schema-prompted JSON but can arrive wrapped in ```json fences,
    /// preceded by prose, or truncated. Extract the first top-level JSON object from the raw
    /// text so the model's real intent/entities survive instead of falling back to defaults.
    /// </summary>
    private static bool TryParseQueJson(string? text, out QueryUnderstandingResult? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var candidate = text;
        var fenceStart = candidate.IndexOf("```", StringComparison.Ordinal);
        if (fenceStart >= 0)
        {
            var end = candidate.IndexOf("```", fenceStart + 3, StringComparison.Ordinal);
            candidate = end > fenceStart ? candidate[(fenceStart + 3)..end] : candidate[(fenceStart + 3)..];
            var nl = candidate.IndexOf('\n');
            if (nl > 0) candidate = candidate[(nl + 1)..];   // drop the ```json line
        }
        else
        {
            var first = candidate.IndexOf('{');
            var last = candidate.LastIndexOf('}');
            if (first >= 0 && last > first) candidate = candidate[first..(last + 1)];
        }

        if (string.IsNullOrWhiteSpace(candidate)) return false;

        try
        {
            result = JsonSerializer.Deserialize<QueryUnderstandingResult>(candidate, QueJsonOptions);
        }
        catch (JsonException)
        {
            return false;
        }
        return result is not null;
    }

    // JsonSerializerDefaults.Web (camelCase keys, case-insensitive) mirrors the serializer the
    // typed MEAI extension used, so the model's camelCase JSON binds to the PascalCase DTOs.
    private static readonly JsonSerializerOptions QueJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Safely truncate a possibly-null raw response for logging.</summary>
    private static string TruncateForLog(string? text)
        => text is null ? "(null)" : text.Length <= 500 ? text : text[..500];
}
