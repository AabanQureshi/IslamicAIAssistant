using IslamCopilot.Core.Configuration;
using IslamCopilot.Core.Models;
using IslamCopilot.Core.Models.Enums;
using Microsoft.Extensions.AI;
using System.Diagnostics;
using System.Text.Json;

namespace IslamCopilot.Core.ChatClients
{
    public sealed class QueryUnderstandingEngine : AIClient
    {
        private readonly IChatClient chatClient;
        private readonly Stopwatch sw = new();
        public QueryUnderstandingEngine(AIConfig configuration) : base(configuration)
        {
            chatClient = openAIClient
                        .GetChatClient(configuration.QUEModel)
                        .AsIChatClient();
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
            - Examples of BAD queries (DO NOT DO THIS): "Musa verses Quran mentions prophet Musa stories Musa in Quran Musa Ayahs related to Musa Quranic verses about Musa ..."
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
                new (ChatRole.System, SystemPrompt),
                new (ChatRole.User, userQuery)
            };
            sw.Reset();
            sw.Start();

            QueryUnderstandingResult? result = null;
            string? rawText = null;

            try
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

                sw.Stop();
                rawText = response.Text;
                result = response.Result;
            }
            catch (JsonException ex)
            {
                sw.Stop();
                Console.Error.WriteLine($"QUE JSON parse error: {ex.Message}");
                Console.Error.WriteLine($"Raw response (first 500 chars): {rawText?[..Math.Min(rawText.Length, 500)]}");
            }

            if (result is null)
            {
                Console.Error.WriteLine("QUE returned null — falling back to default semantic interpretation.");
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

            // Post-processing: enforce elaboratedQuery length
            if (result.Retrieval.ElaboratedQuery?.Length > 100)
            {
                result.Retrieval.ElaboratedQuery = TruncateQuery(result.Retrieval.ElaboratedQuery);
            }

            Console.WriteLine($"QUE took {sw.Elapsed.TotalSeconds} seconds");
            return result;
        }

        /// <summary>
        /// If the model outputs a keyword-stuffed elaboratedQuery,
        /// extract the most meaningful unique terms and rebuild a short query.
        /// </summary>
        private static string TruncateQuery(string raw)
        {
            // Split on spaces/punctuation, deduplicate, keep up to 8 shortest meaningful terms
            var terms = raw.Split([' ', ',', ';', '.', '-', '_'], StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim().ToLowerInvariant())
                .Where(t => t.Length > 2)  // skip "in", "of", "to", etc.
                .Distinct()
                .OrderBy(t => t.Length)    // shortest first = most core terms
                .Take(8);

            return string.Join(" ", terms);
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
}
