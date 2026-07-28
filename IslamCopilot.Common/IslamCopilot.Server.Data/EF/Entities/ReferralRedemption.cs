using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a redemption of a referral code by a user.
    /// </summary>
    public class ReferralRedemption
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required]
        public string ReferralCodeId { get; set; } = null!;

        public ReferralCode? ReferralCode { get; set; }

        [Required]
        public string UserId { get; set; } = null!;

        public DateTime RedeemedAt { get; set; } = DateTime.UtcNow;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string CreatedBy { get; set; } = null!;

        public ReferralRedemption()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
