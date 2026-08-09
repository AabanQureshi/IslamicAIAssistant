using IslamCopilot.AI.Configuration;
using IslamCopilot.AI.Models;
using IslamCopilot.AI.Models.Enums;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.Text.Json;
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
          Greetings or normal conversation without knowledge retrieval.

        Allowed RetrievalStrategy values:
        - Metadata | Reference | Semantic | Hybrid | None

        Allowed Operations:
        - Unknown | Greeting | ExplainSurah | ExplainAyah | ExplainHadith
        - SearchQuran | SearchHadith | CompareAyahs | CompareSurahs | CompareHadiths
        - MetadataLookup | TranslationLookup | TafsirLookup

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

        try
        {
            // AI unconfigured: skip the QUE call and fall through to the default
            // semantic interpretation below, rather than crashing on a null client.
            if (chatClient is not null)
            {
                var response = await chatClient.GetResponseAsync<QueryUnderstandingResult>(
                    messages,
                    new ChatOptions
                    {
                        MaxOutputTokens = 500,
                        ResponseFormat = ChatResponseFormat.Json
                    },
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

                rawText = response.Text;
                result = response.Result;
            }
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "QUE JSON parse error. Raw response (first 500 chars): {Raw}", rawText?[..Math.Min(rawText.Length, 500)]);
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
        "here", "into", "over", "under", "again", "further", "once", "also"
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
        // Split on spaces/punctuation, deduplicate, keep up to 8 shortest meaningful terms
        // (shortest first = most core terms), then hard-cap the joined result at 50 chars.
        var terms = raw.Split([' ', ',', ';', '.', '-', '_'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length > 2)  // skip "in", "of", "to", etc.
            .Distinct()
            .OrderBy(t => t.Length)    // shortest first = most core terms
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
        var terms = query.Split([' ', ',', ';', '.', '?', '!'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length > 2)
            .Distinct()
            .Take(8);

        return string.Join(" ", terms);
    }
}
