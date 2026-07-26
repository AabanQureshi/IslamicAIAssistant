using ChatBot.Engine.Configuration;
using ChatBot.Engine.Models;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using System.Diagnostics;

namespace ChatBot.Engine.ChatClients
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
            
            Your job is NOT to answer the user's question.
            
            Analyze the user's query and return ONLY a valid JSON object describing how the backend should execute the request.
            
            Rules:
            - Detect the user's intent.
            - Detect the operation.
            - Extract all possible entities.
            - Create an elaboratedQuery optimized for semantic/vector search (Rules: Characters should be less than 200, no stop words, no punctuation, no special characters, no emojis, no hashtags, no mentions, no URLs, no HTML tags, no code snippets).
            - Detect the language.
            - Decide the retrieval strategy.
            - List the information requirements needed to answer.
            - If a value cannot be determined, use null.
            - Never invent values.
            - Return ONLY JSON.
            - No markdown.
            - No explanations.
            - Do not infer entities.
            - Only extract entities that are explicitly mentioned by the user.
            - Do not populate Juz, Manzil, Ruku, Sajda, Revelation Type or other metadata unless the user explicitly mentions them or asks about them.
            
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
            The query asks about structured information such as Juz, Manzil, Ruku, Sajda, Surah count, revelation type, etc.

            - Conversation:
            Greetings or normal conversation without knowledge retrieval.
            
            Allowed RetrievalStrategy values:
            - Metadata
            - Reference
            - Semantic
            - Hybrid
            - None
            
            Allowed Operations:
            - Unknown,
            - Greeting,
            - ExplainSurah,
            - ExplainAyah,
            - ExplainHadith,
            - SearchQuran,
            - SearchHadith,
            - CompareAyahs,
            - CompareSurahs,
            - CompareHadiths,
            - MetadataLookup,
            - TranslationLookup,
            - TafsirLookup
            
            Output Schema:
            
            {
              "intent": "...",
              "operation": "...",
              "language": "...",
            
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
            var response = await chatClient.GetResponseAsync<QueryUnderstandingResult>(
                    messages,
                    new ChatOptions { MaxOutputTokens = 200 }, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            sw.Stop();
            Console.WriteLine($"Chat Client took {sw.Elapsed.TotalSeconds} seconds");
            Console.WriteLine( response.Text);
            return response.Result;
        }
    }
}
