namespace IslamCopilot.Common.Enums
{
    /// <summary>
    /// Byte-backed enum representing the reason for a credit transaction.
    /// </summary>
    public enum CreditReason : byte
    {
        Plan = 0,
        Referral = 1,
        Campaign = 2,
        AiUsage = 3
    }
}
