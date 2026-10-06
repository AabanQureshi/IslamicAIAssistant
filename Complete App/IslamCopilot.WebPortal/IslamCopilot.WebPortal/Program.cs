using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using IslamCopilot.AI.Configuration;
using IslamCopilot.Server.Data;
using IslamCopilot.Server.DataServices.Extensions;
using IslamCopilot.Server.DataServices.Infrastructure;
using IslamCopilot.Server.DataServices.Services.Email;
using IslamCopilot.WebPortal.Components;
using IslamCopilot.WebPortal.Components.Account;
using IslamCopilot.WebPortal.Infrastructure;
using IslamCopilot.Server.Data.Data;
using Resend;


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
builder.Services.AddHttpContextAccessor();
// Authorization policies for the hosted DataServices controllers (mirrors WebAPI\Program.cs).
builder.Services.AddScoped<IAuthorizationHandler, PremiumRequirementHandler>();
builder.Services.AddScoped<IAuthorizationHandler, ModulePermissionHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
    options.AddPolicy("Premium", policy => policy.Requirements.Add(new PremiumRequirement()));
    // One policy per module permission (content, seo, users, ...), DB-backed by RolePermission.
    foreach (var permission in IslamCopilot.ServiceContracts.Features.Rbac.PermissionCatalog.All)
        options.AddPolicy(permission, policy => policy.Requirements.Add(new ModulePermissionRequirement(permission)));
});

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
// ivfflat lists=100 over ~84k vectors with default probes=1 drops relevant neighbors.
// Raise probes at connection open so semantic search scans a wider candidate slice.
var corpusConnectionString = connectionString + ";Options=-civfflat.probes=10";
// Scoped context (Identity needs it) + scoped factory, so the factory can consume the
// scoped DbContextOptions instead of a singleton factory failing to resolve them.
builder.Services.AddDbContext<IslamCopilotDbContext>(options =>
    options.UseNpgsql(corpusConnectionString, x => x.UseVector()));
builder.Services.AddDbContextFactory<IslamCopilotDbContext>(options =>
    options.UseNpgsql(corpusConnectionString, x => x.UseVector()), ServiceLifetime.Scoped);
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

// Resend transactional email: hosted dashboard templates, no HTML in C#. Same shape as
// WebAPI — key from Resend__ApiKey env var, template IDs from the "Resend" config section,
// startup validation when the key is set but required settings are missing.
builder.Services.AddSingleton<IResend>(_ =>
    ResendClient.Create(builder.Configuration["Resend:ApiKey"] ?? string.Empty));
builder.Services.AddOptions<ResendOptions>()
    .Bind(builder.Configuration.GetSection("Resend"))
    .Validate(o => string.IsNullOrWhiteSpace(o.ApiKey) ||
        (!string.IsNullOrWhiteSpace(o.FromEmail) &&
         !string.IsNullOrWhiteSpace(o.Templates.EmailVerification) &&
         !string.IsNullOrWhiteSpace(o.Templates.PasswordReset) &&
         !string.IsNullOrWhiteSpace(o.Templates.Welcome)),
        "Resend email is enabled (Resend:ApiKey set) but FromEmail or a template ID is missing.")
    .ValidateOnStart();
builder.Services.AddSingleton<IEmailService, ResendEmailService>();
// Select the AI provider section (NvidiaAI / LocalAI) via config so a blank
// NvidiaAI key in local dev doesn't leave the whole chat "disabled".
var aiProvider = builder.Configuration["AiProvider"] ?? "NvidiaAI";
builder.Services.AddIslamCopilotAi(builder.Configuration, aiProvider);
builder.Services.AddServerSideFeatureServices();
// Seeds admin role + dev admin account + plans against the shared SQL Server Identity DB,
// so the admin portal is reachable whether the portal runs standalone or via AppHost.
builder.Services.AddHostedService<StartupSeeder>();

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
builder.Services.AddScoped<IslamCopilot.Framework.Services.ToastService>();

// Add services to the container.
var controllersAssembly = new AssemblyPart((typeof(FeaturesRegistrationExt)).Assembly);
builder.Services.AddControllers().PartManager.ApplicationParts.Add(controllersAssembly);

// In-memory rate limiting for the hosted DataServices controllers. The WebPortal has no
// Redis-backed limiter dependency, so this uses a per-instance sliding-window limiter with
// the same policy names the controllers reference ([EnableRateLimiting("ai"|"auth")]).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
    {
        var ep = context.HttpContext.GetEndpoint();
        var epMeta = ep?.Metadata?.Select(m => m.GetType().Name).ToArray();
        var tag = $"{DateTime.UtcNow:HH:mm:ss.fff} 429 path={context.HttpContext.Request.Path} endpoint={ep?.DisplayName ?? "<none>"} meta=[{string.Join(",", epMeta ?? [])}] user={(context.HttpContext.User.Identity?.IsAuthenticated == true ? "authed" : "anon")}";
        File.AppendAllText(Path.Combine(Path.GetTempPath(), "rl_probe.log"), tag + "\n");
        Console.Error.WriteLine($"[RATE] 429 path={context.HttpContext.Request.Path} endpoint={ep?.DisplayName ?? "<none>"}");
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            error = "Too many requests. Please slow down now.",
            retryAfterSeconds = 60
        }, ct);
    };

    static string PartitionKey(HttpContext http) =>
        http.User.Identity?.IsAuthenticated == true
            ? "u:" + (http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anon")
            : "ip:" + (http.Connection.RemoteIpAddress?.ToString() ?? "anon");

    RateLimitPartition<string> Limiter(string key, int permitLimit)
        => RateLimitPartition.Get(key, _ => new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            AutoReplenishment = true
        }));

    options.AddPolicy("auth", http => Limiter(PartitionKey(http), 5));
    options.AddPolicy("ai", http => Limiter(PartitionKey(http), 15));
    options.AddPolicy("admin", http => Limiter(PartitionKey(http), 240));

    // No GlobalLimiter: the WebPortal serves Blazor static assets (.wasm/.dll) and Razor
    // pages, which would exhaust a global permit budget on every fresh page load (and 429
    // the whole portal). Only [EnableRateLimiting("ai"|"auth"|"admin")] controllers are
    // limited — exactly what the hosted DataServices controllers need. The WebAPI keeps its
    // own GlobalLimiter because it serves only API endpoints.
});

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
    // An unreachable Postgres used to throw here and refuse portal boot. Gracefully log and
    // start anyway so the AppHost resource shows healthy (the API/corpus still need PG at
    // request time, but the UI itself should come up).
    if (await dbContext.Database.CanConnectAsync())
    {
        await dbContext.Database.MigrateAsync();
    }
    else
    {
        app.Logger.LogWarning("Postgres unreachable at startup — skipping auto-migration.");
    }
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseAntiforgery();

// The Blazor runtime cold-start streams ~300 .wasm/.dll assets from _framework/ in one
// HTTP/2 burst. With rate limiting in the pipeline that burst trips the reject path and
// bricks the WebAssembly half of the app (hundreds of 429s). Static assets must never be
// rate-limited — only the hosted DataServices controllers carry [EnableRateLimiting].
app.MapStaticAssets().DisableRateLimiting();

// Hosted DataServices controllers rely on the auth policies and rate limiter registered
// above; without these middleware calls their [Authorize]/[EnableRateLimiting] attributes
// are never enforced (mirrors the WebAPI pipeline order).
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies([
        typeof(IslamCopilot.WebPortal.Client._Imports).Assembly,
        typeof(IslamCopilot.Razor._Imports).Assembly]);

app.MapControllers();

// Logout endpoint for the Sidebar's form POST to /Account/Logout (root path, not /app).
// The full MapAdditionalIdentityEndpoints() requires the Microsoft.AspNetCore.Identity.UI
// package, which this project doesn't reference (account pages are custom Razor components).
// This minimal handler replicates what it maps for Logout: validate the anti-forgery token,
// sign out the cookie, redirect to the supplied return URL.
app.MapPost("/Account/Logout", async (
    SignInManager<ApplicationUser> signInManager,
    Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery,
    HttpContext http,
    [Microsoft.AspNetCore.Mvc.FromForm(Name = "ReturnUrl")] string? returnUrl) =>
{
    await antiforgery.ValidateRequestAsync(http);
    await signInManager.SignOutAsync();
    http.Response.Redirect(string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl);
    return Microsoft.AspNetCore.Http.Results.Empty;
}).RequireAuthorization();

app.Run();
