using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a referral code owned by a user.
    /// </summary>
    public class ReferralCode
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required, StringLength(50)]
        public string Code { get; set; } = null!;

        [Required]
        public string OwnerId { get; set; } = null!;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string CreatedBy { get; set; } = null!;

        public ReferralCode()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
