using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a credit transaction (grant or consumption) for a user.
    /// </summary>
    public class CreditTransaction
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required]
        public string UserId { get; set; } = null!;

        public int Amount { get; set; }

        public CreditReason Reason { get; set; }

        [StringLength(450)]
        public string? Reference { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string CreatedBy { get; set; } = null!;

        public CreditTransaction()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
