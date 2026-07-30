namespace IslamCopilot.Core.Models.Entities;

public class UserPreference
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = null!;
    public string PreferredLanguage { get; set; } = "en";
    public string? PreferredTafsir { get; set; }
    public string? PreferredHadithCollection { get; set; }
    public bool ShowArabic { get; set; } = true;
    public bool ShowTranslation { get; set; } = true;
    public bool ShowTafsir { get; set; }
    public bool EnableReranking { get; set; } = true;
    public int MaxResults { get; set; } = 5;
    public string? Theme { get; set; } = "system";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}