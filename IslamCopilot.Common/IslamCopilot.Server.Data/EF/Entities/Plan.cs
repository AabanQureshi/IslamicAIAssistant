using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a subscription plan with pricing and credit allowance.
    /// </summary>
    public class Plan
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required, StringLength(100)]
        public string Name { get; set; } = null!;

        public decimal Price { get; set; }

        [Required, StringLength(3)]
        public string Currency { get; set; } = null!;

        public BillingCycle BillingCycle { get; set; }

        public int CreditAllowance { get; set; }

        [Required]
        public string Features { get; set; } = null!;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string CreatedBy { get; set; } = null!;

        public Plan()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
