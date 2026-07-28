using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a user's subscription to a plan.
    /// </summary>
    public class UserSubscription
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required]
        public string UserId { get; set; } = null!;

        [Required]
        public string PlanId { get; set; } = null!;

        public Plan? Plan { get; set; }

        public SubscriptionStatus Status { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;

        public DateTime? EndsAt { get; set; }

        public bool AutoRenew { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string CreatedBy { get; set; } = null!;

        public string? UpdatedBy { get; set; }

        public bool IsDeleted { get; set; }

        public UserSubscription()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
