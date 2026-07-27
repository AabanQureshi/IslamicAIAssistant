using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using IslamCopilot.ClientShared;
using IslamCopilot.ClientShared.Extensions;
using IslamCopilot.Framework;
using IslamCopilot.WebPortal.Client;


var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthenticationStateDeserialization();
builder.Services.AddClientSideFeatureServices();

// UI Framework Services






builder.Services.AddSingleton<ILocalStorageService, LocalStorageService>();
builder.Services.AddTransient<CookieHandler>();

// Dialog Service
builder.Services.AddSingleton<IslamCopilot.Framework.Services.DialogService>();

// Toast Service
builder.Services.AddSingleton<IslamCopilot.Framework.Services.ToastService>();

builder.Services.AddHttpClient<BaseHttpClient, HttpCookieClient>("ServerAPI", client =>
{
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
}).AddHttpMessageHandler<CookieHandler>();

await builder.Build().RunAsync();
