using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data.EF;

public class Feedback : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public FeedbackType FeedbackType { get; set; }

    /// <summary>Session/message id the feedback refers to, when AI-related.</summary>
    [MaxLength(100)]
    public string? ReferenceId { get; set; }

    public int Rating { get; set; } // 1..5

    [MaxLength(4000)]
    public string? Comment { get; set; }
}
