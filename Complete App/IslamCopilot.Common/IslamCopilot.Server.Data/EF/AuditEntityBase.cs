namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// Shared audit columns for app-feature entities. Kept out of the model as its own
/// entity type — inherited properties are folded into each derived table.
/// </summary>
public abstract class AuditEntityBase
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
