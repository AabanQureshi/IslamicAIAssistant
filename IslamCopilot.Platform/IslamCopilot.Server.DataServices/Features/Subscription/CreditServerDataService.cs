using Microsoft.EntityFrameworkCore;
using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data;
using IslamCopilot.ServiceContracts.Features.Subscription;

namespace IslamCopilot.Server.DataServices.Features.Subscription
{
    internal class CreditServerDataService : ICreditService
    {
        private readonly AppDbContext context;

        public CreditServerDataService(AppDbContext context)
        {
            this.context = context;
        }

        public async Task<CreditBalance?> GetBalanceAsync(string userId)
        {
            return await context.CreditBalances
                .FirstOrDefaultAsync(c => c.UserId == userId);
        }

        public async Task<int> ConsumeCreditsAsync(string userId, int amount, string reason)
        {
            if (amount <= 0)
                throw new ArgumentException("Amount must be positive.", nameof(amount));

            var balance = await context.CreditBalances
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (balance == null)
                throw new InvalidOperationException($"No credit balance found for user '{userId}'.");

            if (balance.Balance < amount)
                throw new InvalidOperationException("Insufficient credits.");

            balance.Balance -= amount;
            balance.TotalUsed += amount;
            balance.UpdatedAt = DateTime.UtcNow;

            if (!Enum.TryParse<CreditReason>(reason, true, out var reasonEnum))
                reasonEnum = CreditReason.AiUsage;

            var transaction = new CreditTransaction
            {
                UserId = userId,
                Amount = -amount,
                Reason = reasonEnum,
                CreatedBy = userId
            };

            context.CreditTransactions.Add(transaction);
            await context.SaveChangesAsync();
            return balance.Balance;
        }

        public async Task<int> AddCreditsAsync(string userId, int amount, string reason)
        {
            if (amount <= 0)
                throw new ArgumentException("Amount must be positive.", nameof(amount));

            var balance = await context.CreditBalances
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (balance == null)
            {
                balance = new CreditBalance
                {
                    UserId = userId
                };
                context.CreditBalances.Add(balance);
            }

            balance.Balance += amount;
            balance.TotalGranted += amount;
            balance.UpdatedAt = DateTime.UtcNow;

            if (!Enum.TryParse<CreditReason>(reason, true, out var reasonEnum))
                reasonEnum = CreditReason.Plan;

            var transaction = new CreditTransaction
            {
                UserId = userId,
                Amount = amount,
                Reason = reasonEnum,
                CreatedBy = userId
            };

            context.CreditTransactions.Add(transaction);
            await context.SaveChangesAsync();
            return balance.Balance;
        }
    }
}
