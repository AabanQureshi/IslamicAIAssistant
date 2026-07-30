using IslamCopilot.Client.Shared.Extensions;
using IslamCopilot.Client.Shared.Helpers;
using IslamCopilot.Framework.Interfaces;
using IslamCopilot.HybridApp.Services;
using IslamCopilot.Razor.Services;
using Microsoft.Extensions.Logging;

namespace IslamCopilot.HybridApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();
            builder.Services.AddBlazorWebViewDeveloperTools();

            // Standard HttpClient for direct service use
            builder.Services.AddScoped(sp =>
            {
                var client = new HttpClient();
#if DEBUG
                client.BaseAddress = new Uri("https://localhost:7202");
#else
                client.BaseAddress = new Uri("https://localhost:7202");
#endif
                return client;
            });

            // Platform detection (Mobile - has IHttpClientFactory via AddHttpClient)
            builder.Services.AddSingleton<PlatformDetector>(sp => new PlatformDetector(sp));

            // Shared services
            builder.Services.AddScoped<QuranService>();
            builder.Services.AddScoped<HadithService>();
            builder.Services.AddScoped<ChatService>();
            builder.Services.AddScoped<LocalUserDataService>();

            builder.Services.AddScoped<TokenHandler>();
            builder.Services.AddClientSideFeatureServices();
            builder.Services.AddSingleton<ILocalStorageService, LocalStorageService>();

            // UI Framework Services
            builder.Services.AddSingleton<IslamCopilot.Framework.Services.DialogService>();

            builder.Services.AddHttpClient<BaseHttpClient, HttpTokenClient>("ServerAPI", client =>
            {
#if DEBUG
                client.BaseAddress = new Uri("https://localhost:7202");
#else
                client.BaseAddress = new Uri("https://localhost:7202");
#endif
            });

#if DEBUG
            builder.Services.AddLogging(logging =>
            {
                logging.AddDebug();
            });
#endif

            return builder.Build();
        }
    }
}
