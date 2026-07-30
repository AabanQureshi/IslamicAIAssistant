using IslamCopilot.Client.Shared.Extensions;
using IslamCopilot.Client.Shared.Helpers;
using IslamCopilot.Framework.Interfaces;
using IslamCopilot.Razor.Services;
using IslamCopilot.WebPortal.Client.Helpers;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthenticationStateDeserialization();
builder.Services.AddClientSideFeatureServices();

// Standard HttpClient for direct service use
builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});

// Platform detection (Web - no IHttpClientFactory)
builder.Services.AddSingleton<PlatformDetector>();

// Shared services
builder.Services.AddScoped<QuranService>();
builder.Services.AddScoped<HadithService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<LocalUserDataService>();

builder.Services.AddSingleton<ILocalStorageService, LocalStorageService>();
builder.Services.AddTransient<CookieHandler>();

// UI Framework Services
builder.Services.AddSingleton<IslamCopilot.Framework.Services.DialogService>();
builder.Services.AddSingleton<IslamCopilot.Framework.Services.ToastService>();

builder.Services.AddHttpClient<BaseHttpClient, HttpCookieClient>("ServerAPI", client =>
{
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
}).AddHttpMessageHandler<CookieHandler>();

await builder.Build().RunAsync();
