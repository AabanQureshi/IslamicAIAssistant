using IslamCopilot.Common.Enums;

namespace IslamCopilot.ServiceContracts.Features.UserContent;

public class BookmarkModel
{
    public string Id { get; set; } = string.Empty;
    public ContentType ContentType { get; set; }
    public string SourceId { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BookmarkRequest
{
    public ContentType ContentType { get; set; }
    public string SourceId { get; set; } = string.Empty;
    public string? Reference { get; set; }
}

public class FavoriteModel
{
    public string Id { get; set; } = string.Empty;
    public ContentType ContentType { get; set; }
    public string SourceId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class FavoriteRequest
{
    public ContentType ContentType { get; set; }
    public string SourceId { get; set; } = string.Empty;
}

public class ReadingProgressModel
{
    public string Id { get; set; } = string.Empty;
    public int? SurahNumber { get; set; }
    public int? AyahNumber { get; set; }
    public int? JuzNumber { get; set; }
    public int? HadithBookId { get; set; }
    public int? HadithChapterId { get; set; }
    public string? HadithNumber { get; set; }
    public int? Position { get; set; }
    public bool IsCompleted { get; set; }
    public int StreakDays { get; set; }
    public DateTime? LastCompletedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class ReadingProgressRequest
{
    public int? SurahNumber { get; set; }
    public int? AyahNumber { get; set; }
    public int? JuzNumber { get; set; }
    public int? HadithBookId { get; set; }
    public int? HadithChapterId { get; set; }
    public string? HadithNumber { get; set; }
    public int? Position { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? LastCompletedAt { get; set; }
}

public class FeedbackRequest
{
    public FeedbackType FeedbackType { get; set; }
    public string? ReferenceId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
}
