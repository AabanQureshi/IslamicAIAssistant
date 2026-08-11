using IslamCopilot.AI.Configuration;
using IslamCopilot.AI.Extensions;
using IslamCopilot.AI.Models.Enums;
using Microsoft.Extensions.AI;
using ExtAIChatClient = Microsoft.Extensions.AI.IChatClient;

namespace IslamCopilot.AI.ChatClients;

public sealed class ChatClient : AIClient, IChatClient
{
    private readonly ExtAIChatClient? chatClient;

    public ChatClient(AIConfig configuration) : base(configuration)
    {
        chatClient = IsConfigured
            ? openAIClient!.GetChatClient(configuration.ChatModel).AsIChatClient()
            : null;
    }

    /// <summary>Streamed when the AI provider is not configured, so /app/chat shows a clear
    /// state instead of crashing (the old ctor threw on empty key at DI resolution).</summary>
    public const string NotConfiguredMessage =
        "AI chat isn't configured on this server yet. Contact the administrator to enable it.";

    /// <summary>
    /// Message streamed when retrieval found nothing for a content-grounded operation,
    /// so the model can never fabricate verses/hadiths on an empty context.
    /// </summary>
    public const string NoMatchRefusal =
        "I could not find any relevant content in the Quran, Hadith, or Tafsir sources for this question. Please try rephrasing it.";

    /// <summary>Same refusal, localized to the QUE-detected query language.</summary>
    private static string BuildNoMatchRefusal(QueryLanguage lang) => lang switch
    {
        QueryLanguage.Urdu => "میں نے قرآن، حدیث یا تفسیر کے ذرائع میں اس سوال کے لیے کوئی متعلقہ مواد نہیں پایا۔ براہ کرم اسے دوبارہ لکھ کر کوشش کریں۔",
        QueryLanguage.Arabic => "لم أتمكن من العثور على أي محتوى ذي صلة في مصادر القرآن أو الحديث أو التفسير لهذا السؤال. يرجى المحاولة بإعادة صياغته.",
        QueryLanguage.RomanUrdu => "Mujhe Quran, Hadith ya Tafsir ke zara'e mein is sawal ke liye koi mutalqa mojood nahi mila. Barah-e-karam ise dobara likh kar koshish karein.",
        _ => NoMatchRefusal
    };

    /// <summary>
    /// Explicit output-language instruction derived from the QUE-detected language.
    /// Without this the model guesses from the multilingual context (Arabic-script Urdu)
    /// even when the user wrote in Roman Urdu.
    /// </summary>
    private static string BuildLanguageInstruction(QueryLanguage lang) => lang switch
    {
        QueryLanguage.RomanUrdu => "\n\nCRITICAL: The user wrote in ROMAN URDU. Write your entire answer in Roman Urdu (latin script like \"Roza ke bare mein\"), NOT in Arabic script. Do not use Arabic letters.",
        QueryLanguage.Urdu => "\n\nCRITICAL: The user wrote in URDU. Write your entire answer in Urdu (Nastaʿlīq/Arabic script).",
        QueryLanguage.Arabic => "\n\nCRITICAL: The user wrote in ARABIC. Write your entire answer in Arabic.",
        QueryLanguage.English => "\n\nCRITICAL: The user wrote in ENGLISH. Write your entire answer in English.",
        _ => string.Empty
    };

    private static bool RequiresContent(QueryOperation op)
        => op is not (QueryOperation.Greeting or QueryOperation.None or QueryOperation.MetadataLookup);

    public async IAsyncEnumerable<string> GenerateStreamingResponseAsync(
        string context,
        QueryOperation queryOperation,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken,
        bool hasRetrievedContent = true,
        QueryLanguage queryLanguage = QueryLanguage.Unknown,
        IReadOnlyList<(string Role, string Content)>? history = null)
    {
        // AI unconfigured: surface a friendly state instead of crashing on a null client.
        if (chatClient is null)
        {
            yield return NotConfiguredMessage;
            yield break;
        }

        // No-match guard: refuse rather than risk a fabricated answer.
        if (!hasRetrievedContent && RequiresContent(queryOperation))
        {
            yield return BuildNoMatchRefusal(queryLanguage);
            yield break;
        }

        var systemPrompt = PromptCatalog.GetPrompt(queryOperation) + BuildLanguageInstruction(queryLanguage);

        // Prior turns (oldest→newest) give the model memory of the conversation; trim to
        // the last 4 so long threads stay within the context window. Each prior assistant
        // answer can run to ~2000 tokens, so 8 turns is ~16k tokens of mostly-redundant
        // output; 4 keeps recent referents ("explain the second one") without eating the
        // window that the current turn's retrieval needs.
        var historyTurns = (history ?? [])
            .TakeLast(4)
            .Select(t => new ChatMessage(t.Role == "assistant" ? ChatRole.Assistant : ChatRole.User, t.Content));

        var messages = new List<ChatMessage> { new(ChatRole.System, systemPrompt) };
        messages.AddRange(historyTurns);
        messages.Add(new(ChatRole.User, context));

        await foreach (var update in chatClient.GetStreamingResponseAsync(
            messages,
            options: HelperMethods.GetChatOptions(queryOperation),
            cancellationToken: cancellationToken))
        {
            if (update.Text is null) continue;
            yield return update.Text;
        }
    }
}
