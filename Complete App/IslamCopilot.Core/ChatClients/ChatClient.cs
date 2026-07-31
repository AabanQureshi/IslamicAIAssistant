using IslamCopilot.Core.Configuration;
using IslamCopilot.Core.Extensions;
using IslamCopilot.Core.Models.Enums;
using Microsoft.Extensions.AI;
using System.Text;

namespace IslamCopilot.Core.ChatClients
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
        public async Task GenerateStreamingResponseAsync(string Context, QueryOperation queryOperation, Stream outputStream, CancellationToken cancellationToken)
        {
            var systemPrompt = PromptCatalog.GetPrompt(queryOperation);

            var messages = new List<ChatMessage>
                {
                    new ChatMessage(ChatRole.System, systemPrompt),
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
