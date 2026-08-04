namespace IslamCopilot.ServiceContracts.Features.AI.Search;

public class AiSearchRequest
{
    public string Query { get; set; } = string.Empty;

    /// <summary>quran | hadith | both (default both).</summary>
    public string Source { get; set; } = "both";

    /// <summary>en | ur | ar (default en).</summary>
    public string Language { get; set; } = "en";

    public int MaxResults { get; set; } = 20;
}

public class AiSearchResult
{
    public string Type { get; set; } = string.Empty; // Quran | Hadith
    public string Reference { get; set; } = string.Empty;
    public string? Arabic { get; set; }
    public string? Translation { get; set; }
    public string? Grade { get; set; }
    public double Score { get; set; }
}

public class AiSearchResponse
{
    public string ElaboratedQuery { get; set; } = string.Empty;
    public IReadOnlyList<AiSearchResult> Results { get; set; } = [];
    public string Strategy { get; set; } = string.Empty;
}
