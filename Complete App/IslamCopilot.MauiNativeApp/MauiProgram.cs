using Microsoft.Extensions.Logging;
using IslamCopilot.ClientShared;
using IslamCopilot.ClientShared.Extensions;
using IslamCopilot.Framework;
using IslamCopilot.NativeMauiApp.Services;
using IslamCopilot.MauiNativeApp.Views;
using IslamCopilot.MauiNativeApp.ViewModels;
using CommunityToolkit.Maui;

namespace IslamCopilot.MauiNativeApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Register ViewModels
        builder.Services.AddTransient<MainViewModel>();

        // Register Views
        builder.Services.AddTransient<MainPage>();

        // Add Client Services
        builder.Services.AddClientSideFeatureServices();
        builder.Services.AddSingleton<ILocalStorageService, LocalStorageService>();

        // Dialog Service
        builder.Services.AddSingleton<IslamCopilot.Framework.Services.DialogService>();
        builder.Services.AddHttpClient<BaseHttpClient, HttpTokenClient>("ServerAPI", client =>
        {
#if DEBUG
            // Local dev WebAPI (Aspire AppHost runs it on this port).
            client.BaseAddress = new Uri("https://localhost:7202");
#else
            // TODO(shipping): replace with the real production HTTPS endpoint before release.
            client.BaseAddress = new Uri("https://api.islamcopilot.app/");
#endif
        });

#if DEBUG
        builder.Services.AddLogging(logging =>
        {
            logging.AddDebug();
        });
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}