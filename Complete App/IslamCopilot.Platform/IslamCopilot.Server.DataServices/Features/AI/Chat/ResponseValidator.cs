using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Models.Enums;

namespace IslamCopilot.Server.DataServices.Features.AI.Chat;

/// <summary>
/// Post-generation evidence check. For retrieval-backed operations, the answer is
/// only accepted if there was retrieved evidence and at least one citation was
/// produced — otherwise the response is flagged as unverified.
/// </summary>
public static class ResponseValidator
{
    public static bool IsVerified(QueryOperation operation, IReadOnlyList<IKnowledgeContent> contents)
    {
        // Greetings and metadata don't require citations.
        if (operation is QueryOperation.Greeting or QueryOperation.None or QueryOperation.MetadataLookup)
            return true;

        // Everything else must trace to retrieved evidence that produced a user-facing
        // citation (an Ayah or Hadith). Raw embedding chunks that render no citation do NOT
        // count — the contents here are the strategy-rendered subset, so this checks the
        // evidence the model actually saw.
        return CitationEngine.Build(contents).Count > 0;
    }

    /// <summary>
    /// Marks the answer text as unverified when evidence is missing.
    /// The caller still streams the text but must surface the flag to the client.
    /// </summary>
    public static string BuildUnverifiedSuffix()
        => "\n\n[Note: the answer could not be fully verified against retrieved sources.]";
}
