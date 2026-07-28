using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a user's credit balance.
    /// </summary>
    public class CreditBalance
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required]
        public string UserId { get; set; } = null!;

        public int Balance { get; set; }

        public int TotalGranted { get; set; }

        public int TotalUsed { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(450)]
        public string CreatedBy { get; set; } = null!;

        public CreditBalance()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
