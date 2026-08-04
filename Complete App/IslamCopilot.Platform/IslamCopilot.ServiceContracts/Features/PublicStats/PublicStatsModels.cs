namespace IslamCopilot.ServiceContracts.Features.PublicStats;

public record PublicStatsModel(
    int SurahCount,
    int HadithCount,
    int TafsirCount,
    decimal CitationAccuracy);
