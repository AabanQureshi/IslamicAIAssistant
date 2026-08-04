namespace IslamCopilot.ServiceContracts.Features.Admin.Ingestion;

public class IngestionRequest
{
    /// <summary>Comma-separated source types: Ayah, Hadith, Surah, HadithBook, HadithChapter. Empty = all.</summary>
    public string? SourceTypes { get; set; }

    public bool CleanupChainReferences { get; set; }
}

public class IngestionResult
{
    public bool Started { get; set; }
    public string Message { get; set; } = string.Empty;
}
