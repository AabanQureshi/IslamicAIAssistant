using IslamCopilot.Server.DataServices.Features.Account;
using IslamCopilot.Server.DataServices.Features.Admin;
using IslamCopilot.Server.DataServices.Features.Admin.Ingestion;
using IslamCopilot.Server.DataServices.Features.AI.Chat;
using IslamCopilot.Server.DataServices.Features.AI.Search;
using IslamCopilot.Server.DataServices.Features.Auth;
using IslamCopilot.Server.DataServices.Features.Knowledge;
using IslamCopilot.Server.DataServices.Features.Promotions;
using IslamCopilot.Server.DataServices.Features.PublicStats;
using IslamCopilot.Server.DataServices.Features.Referral;
using IslamCopilot.Server.DataServices.Features.Subscription;
using IslamCopilot.Server.DataServices.Features.UserContent;
using IslamCopilot.Server.DataServices.Services;
using Microsoft.Extensions.DependencyInjection;

namespace IslamCopilot.Server.DataServices.Extensions
{
    public static class FeaturesRegistrationExt
    {
        public static void AddServerSideFeatureServices(this IServiceCollection services)
        {
            // Audit
            services.AddScoped<AuditService>();

            // AI Chat
            services.AddScoped<ChatSessionService>();
            services.AddScoped<CreditCalculator>();
            services.AddScoped<ServiceContracts.Features.AI.Chat.IAiChatDataService, AiChatServerDataService>();

            // AI Search
            services.AddScoped<ServiceContracts.Features.AI.Search.IAiSearchDataService, AiSearchServerDataService>();

            // Auth
            services.AddScoped<RefreshTokenService>();
            services.AddScoped<ServiceContracts.Features.Auth.IAuthDataService, AuthServerDataService>();

            // Knowledge
            services.AddScoped<ServiceContracts.Features.Knowledge.IKnowledgeDataService, KnowledgeServerDataService>();

            // User content (bookmarks/favorites/progress/feedback)
            services.AddScoped<ServiceContracts.Features.UserContent.IUserContentDataService, UserContentServerDataService>();

            // Subscription / credits
            services.AddScoped<ServiceContracts.Features.Subscription.ISubscriptionDataService, SubscriptionServerDataService>();

            // Referral
            services.AddScoped<ServiceContracts.Features.Referral.IReferralDataService, ReferralServerDataService>();

            // Admin ingestion
            services.AddScoped<ServiceContracts.Features.Admin.Ingestion.IIngestionDataService, IngestionServerDataService>();

            // Admin user management
            services.AddScoped<ServiceContracts.Features.Admin.IAdminDataService, AdminServerDataService>();

            // Self-service account
            services.AddScoped<ServiceContracts.Features.Account.IAccountDataService, AccountServerDataService>();

            // Promotions
            services.AddScoped<ServiceContracts.Features.Promotions.IPromotionService, PromotionService>();
            services.AddScoped<ServiceContracts.Features.Promotions.IAdminPromotionService, PromotionAdminServerDataService>();

            // Public landing stats
            services.AddScoped<ServiceContracts.Features.PublicStats.IPublicStatsService, PublicStatsServerDataService>();

            //##ServerDataService##
        }
    }
}
