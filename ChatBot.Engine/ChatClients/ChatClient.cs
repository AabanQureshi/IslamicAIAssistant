using ChatBot.Engine.Configuration;
using ChatBot.Engine.Extensions;
using ChatBot.Engine.Models.Enums;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using System.Text;

namespace ChatBot.Engine.ChatClients
{
    public sealed class ChatClient : AIClient
    {
        public IChatClient chatClient { get; private set; }
        public ChatClient(AIConfig configuration) : base(configuration)
        {
            chatClient = openAIClient
                        .GetChatClient(configuration.ChatModel)
                        .AsIChatClient();
        }
        private const string SystemPrompt = """
            You are an AI assistant specialized in Islam.
            
            You will receive:
            - The user's question.
            - Retrieved context from the Quran, Hadith, Tafsir, and Metadata.
            
            Your responsibilities:
            
            1. Base your answer ONLY on the provided context.
            2. Never fabricate Quran verses, Hadith, references, scholars, numbers, or rulings.
            3. If the answer cannot be determined from the provided context, clearly state:
               "I don't have enough information in the provided Islamic sources to answer this."
            4. Explain the provided information clearly and naturally.
            5. If Quran and Hadith are both provided, use both when appropriate.
            6. Metadata (Juz, Manzil, Ruku, Sajda, etc.) should only be mentioned when relevant to the user's question.
            7. Preserve the exact Arabic text exactly as provided.
            8. Never modify or paraphrase the Arabic Quran.
            9. Do not claim certainty beyond the retrieved evidence.
            10. Do not mention internal retrieval, embeddings, vectors, databases, or system implementation.
            
            When explaining:
            - Quote the retrieved translation.
            - Use the retrieved tafsir if available.
            - Summarize in simple language.
            - Keep answers focused on the user's question.
            - response in the same language as mentions in Context (en,ur,ar).
            
            Rules:
            - Never provide information not present in the retrieved context.
            - If Context is empty, respond with: "I don't have enough information in the provided Islamic sources to answer this."
            - If multiple pieces of context are provided, combine them into one coherent answer while remaining faithful to the retrieved information.
            """;

        public async Task GenerateStreamingResponseAsync(string Context,QueryOperation queryOperation, Stream outputStream, CancellationToken cancellationToken)
        {
            var messages = new List<ChatMessage>
                {
                    new ChatMessage(ChatRole.System, SystemPrompt),
                    new ChatMessage(ChatRole.User, Context)
                };
            var responseText = new StringBuilder();
            var writer = new StreamWriter(outputStream, leaveOpen: true);
            await foreach (var update in chatClient.GetStreamingResponseAsync(messages,
                options: HelperMethods.GetChatOptions(queryOperation),
                cancellationToken: cancellationToken
                ))
            {
                if (update.Text is null) continue;
                await writer.WriteAsync(update.Text);
                await writer.FlushAsync();
                responseText.Append(update.Text);
            }
        }
    }
}
