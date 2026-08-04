using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.EntityFrameworkCore;
using IslamCopilot.AI.Configuration;
using IslamCopilot.Server.Data;
using IslamCopilot.Server.DataServices.Extensions;
using IslamCopilot.WebPortal.Components;
using IslamCopilot.WebPortal.Components.Account;
using IslamCopilot.Server.Data.Data;


var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization();

// UI Framework Services






builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
builder.Services.AddAuthorization();

var authenticationBuilder = builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    });
authenticationBuilder.AddIdentityCookies();

// Google external login — registered only when configured, so the portal boots without it.
if (!string.IsNullOrWhiteSpace(builder.Configuration["Authentication:Google:ClientId"]))
{
    authenticationBuilder.AddGoogle(options =>
    {
        options.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
        options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
    });
}

var connectionString = builder.Configuration.GetConnectionString("IslamicDb") ?? throw new InvalidOperationException("Connection string 'IslamicDb' not found.");
// Scoped context (Identity needs it) + scoped factory, so the factory can consume the
// scoped DbContextOptions instead of a singleton factory failing to resolve them.
builder.Services.AddDbContext<IslamCopilotDbContext>(options =>
    options.UseNpgsql(connectionString, x => x.UseVector()));
builder.Services.AddDbContextFactory<IslamCopilotDbContext>(options =>
    options.UseNpgsql(connectionString, x => x.UseVector()), ServiceLifetime.Scoped);
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Redis distributed cache (shared with the API) — powers the knowledge catalog cache.
var redisConnection = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("Connection string 'Redis' not found (see README for local setup).");
builder.Services.AddStackExchangeRedisCache(o => o.Configuration = redisConnection);

builder.Services.AddIdentityCore<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<IslamCopilotDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

// Email: templated transport (logging stub until a real provider is wired) — same as WebAPI.
builder.Services.AddSingleton<IslamCopilot.Server.DataServices.Services.Email.IEmailSender,
    IslamCopilot.Server.DataServices.Services.Email.LoggingEmailSender>();
builder.Services.AddSingleton<IslamCopilot.Server.DataServices.Services.Email.EmailTemplateService>();
builder.Services.AddSingleton<IEmailSender<ApplicationUser>,
    IslamCopilot.Server.DataServices.Services.Email.IdentityEmailSenderAdapter>();
builder.Services.AddIslamCopilotAi(builder.Configuration);
builder.Services.AddServerSideFeatureServices();

// OAuth provider registry (Google registered only when configured — same as WebAPI).
if (!string.IsNullOrWhiteSpace(builder.Configuration["Authentication:Google:ClientId"]))
{
    builder.Services.AddSingleton<IslamCopilot.Server.DataServices.Features.Auth.OAuth.IOAuthProvider,
        IslamCopilot.Server.DataServices.Features.Auth.OAuth.GoogleOAuthProvider>();
}
builder.Services.AddSingleton<IslamCopilot.Server.DataServices.Features.Auth.OAuth.OAuthProviderRegistry>();

// Dialog Service
builder.Services.AddSingleton<IslamCopilot.Framework.Services.DialogService>();

// Toast Service
builder.Services.AddSingleton<IslamCopilot.Framework.Services.ToastService>();

// Add services to the container.
var controllersAssembly = new AssemblyPart((typeof(FeaturesRegistrationExt)).Assembly);
builder.Services.AddControllers().PartManager.ApplicationParts.Add(controllersAssembly);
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
    var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<IslamCopilotDbContext>>();
    await using var dbContext = await dbFactory.CreateDbContextAsync();
    await dbContext.Database.MigrateAsync();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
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

// Add additional endpoints required by the Identity /Account Razor components.
//app.MapAdditionalIdentityEndpoints();
app.MapControllers();
app.Run();
