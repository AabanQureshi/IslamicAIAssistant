using IslamCopilot.Server.DataServices.Features.Account;
using IslamCopilot.Server.DataServices.Features.Admin;
using IslamCopilot.Server.DataServices.Features.Admin.Ingestion;
using IslamCopilot.Server.DataServices.Features.AI.Chat;
using IslamCopilot.Server.DataServices.Features.AI.Search;
using IslamCopilot.Server.DataServices.Features.Auth;
using IslamCopilot.Server.DataServices.Features.Cms;
using IslamCopilot.Server.DataServices.Features.Knowledge;
using IslamCopilot.Server.DataServices.Features.Promotions;
using IslamCopilot.Server.DataServices.Features.PublicStats;
using IslamCopilot.Server.DataServices.Features.Rbac;
using IslamCopilot.Server.DataServices.Features.Seo;
using IslamCopilot.Server.DataServices.Features.Referral;
using IslamCopilot.Server.DataServices.Features.Subscription;
using IslamCopilot.Server.DataServices.Features.UserContent;
using IslamCopilot.Server.DataServices.Services;
using Microsoft.Extensions.Configuration;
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

            // Credit policy layer — the "AiCredits" config section drives metering rate,
            // starting balance, and the unlimited-usage event. Registered centrally so both
            // the WebAPI and WebPortal host resolve the same options singleton.
            services.AddSingleton(sp =>
                sp.GetRequiredService<IConfiguration>()
                    .GetSection(AiCreditsOptions.SectionName).Get<AiCreditsOptions>()
                ?? new AiCreditsOptions());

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

            // Admin ingestion — the queue is the singleton hand-off between the scoped HTTP
            // endpoint and the hosted worker, which runs each job in its own DI scope.
            services.AddSingleton<IngestionJobQueue>();
            services.AddHostedService<IngestionBackgroundService>();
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

            // CMS pages (landing / terms / privacy content)
            services.AddScoped<ServiceContracts.Features.Cms.ICmsDataService, CmsServerDataService>();

            // SEO metadata (per-page, per-language)
            services.AddScoped<ServiceContracts.Features.Seo.ISeoDataService, SeoServerDataService>();

            // Dynamic RBAC (role -> permission grants, per-user effective permissions)
            services.AddScoped<ServiceContracts.Features.Rbac.IRbacDataService, RbacServerDataService>();

            //##ServerDataService##
        }
    }
}
