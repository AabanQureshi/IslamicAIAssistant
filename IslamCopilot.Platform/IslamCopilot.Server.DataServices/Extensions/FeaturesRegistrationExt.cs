using Microsoft.Extensions.DependencyInjection;

namespace IslamCopilot.Server.DataServices.Extensions
{
    public static class FeaturesRegistrationExt
    {
        public static void AddServerSideFeatureServices(this IServiceCollection services)
        {
            // Products
            services.AddScoped<ServiceContracts.Features.Products.IProductListingDataService, Features.Products.ProductListingServerDataService>();
            services.AddScoped<ServiceContracts.Features.Products.IProductFormDataService, Features.Products.ProductFormServerDataService>();

            // Knowledge
            services.AddScoped<ServiceContracts.Features.Knowledge.IQuranService, Features.Knowledge.QuranServerDataService>();
            services.AddScoped<ServiceContracts.Features.Knowledge.IHadithService, Features.Knowledge.HadithServerDataService>();

            // Chat
            services.AddScoped<ServiceContracts.Features.Chat.IChatService, Features.Chat.ChatServerDataService>();

            // Learning
            services.AddScoped<ServiceContracts.Features.Learning.IBookmarkService, Features.Learning.BookmarkServerDataService>();
            services.AddScoped<ServiceContracts.Features.Learning.IReadingProgressService, Features.Learning.ReadingProgressServerDataService>();
            services.AddScoped<ServiceContracts.Features.Learning.IFavoriteService, Features.Learning.FavoriteServerDataService>();

            // Engagement
            services.AddScoped<ServiceContracts.Features.Engagement.IFeedbackService, Features.Engagement.FeedbackServerDataService>();

            // Subscription
            services.AddScoped<ServiceContracts.Features.Subscription.ISubscriptionService, Features.Subscription.SubscriptionServerDataService>();
            services.AddScoped<ServiceContracts.Features.Subscription.ICreditService, Features.Subscription.CreditServerDataService>();

            //##ServerDataService##
        }
    }
}
