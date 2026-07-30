using IslamCopilot.Core;
using IslamCopilot.Core.Data;
using IslamCopilot.Core.Models.Entities;
using IslamCopilot.Framework.Services;
using IslamCopilot.Razor.Services;
using IslamCopilot.Server.DataServices.Extensions;
using IslamCopilot.ServiceDefaults;
using IslamCopilot.WebPortal.Components;
using IslamCopilot.WebPortal.Components.Account;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var connectionString = builder.Configuration.GetConnectionString("IslamicDb")
    ?? "Host=localhost;Port=5432;Database=IslamicChatBot;Username=bidengine;Password=yourpassword";

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();
builder.Services.AddServerSideFeatureServices();

// UI Framework Services
builder.Services.AddSingleton<DialogService>();
builder.Services.AddSingleton<ToastService>();

// Shared Razor Library Services (required for InteractiveServer rendering)
builder.Services.AddSingleton<PlatformDetector>();
builder.Services.AddScoped<QuranService>();
builder.Services.AddScoped<HadithService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<LocalUserDataService>();
builder.Services.AddScoped<IslamCopilot.Framework.Interfaces.ILocalStorageService, IslamCopilot.WebPortal.Services.MemoryLocalStorageService>();
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("https://localhost:7202") });
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllers();

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseMiddleware<ErrorHandlerMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.UseMigrationsEndPoint();
    var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies([
        typeof(IslamCopilot.WebPortal.Client._Imports).Assembly,
        typeof(IslamCopilot.Razor._Imports).Assembly]);

app.MapControllers();
app.Run();
