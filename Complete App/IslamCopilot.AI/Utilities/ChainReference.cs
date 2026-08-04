namespace IslamCopilot.AI.Utilities;

/// <summary>
/// Detection of hadith entries whose English text is just a chain-reference
/// ("A similar hadith has been narrated by…") rather than real content.
/// Shared by the retrieval hydration filter and the ingestion cleanup so the
/// pattern list and the length guard stay in one place.
/// </summary>
public static class ChainReference
{
    public static readonly string[] Patterns =
    [
        "similar hadith",
        "another hadith",
        "same chain of transmitters",
        "similar chain of transmitters",
        "another chain of transmitters",
        "in this isnad",
        "in the meaning of",
        "through another chain",
        "through the same chain",
        "with the same chain",
        "with a similar chain",
        "with this chain",
        "similar to no",
        "similar to no.",
        "mursal report",
        "mursal, report",
        "a similar, mursal",
        "quoted the same",
        "in connection with",
        "report was narrated"
    ];

    /// <summary>
    /// True if the English translation is (or is effectively) only a chain reference.
    /// Empty translations count as chain-only; translations longer than 120 chars are
    /// kept even when they contain chain-reference words.
    /// </summary>
    public static bool IsOnly(string? translation)
    {
        var t = translation?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(t))
            return true;

        if (t.Length > 120)
            return false;

        var lower = t.ToLowerInvariant();
        return Patterns.Any(p => lower.Contains(p));
    }
}
