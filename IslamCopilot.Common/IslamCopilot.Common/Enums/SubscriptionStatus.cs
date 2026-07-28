namespace IslamCopilot.Common.Enums
{
    /// <summary>
    /// Byte-backed enum representing the status of a user subscription.
    /// </summary>
    public enum SubscriptionStatus : byte
    {
        Active = 0,
        PastDue = 1,
        Cancelled = 2,
        Expired = 3
    }
}
