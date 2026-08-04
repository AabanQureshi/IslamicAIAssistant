using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data.EF;

public class ChatSession : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;
}
