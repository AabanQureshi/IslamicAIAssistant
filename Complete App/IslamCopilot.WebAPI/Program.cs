using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using System.Text;
using System.Threading.RateLimiting;
using IslamCopilot.AI.Configuration;
using IslamCopilot.Server.Data;
using IslamCopilot.Server.Data.Data;
using IslamCopilot.Server.DataServices.Extensions;
using IslamCopilot.Server.DataServices.Infrastructure;
using IslamCopilot.Server.DataServices.Services;
using IslamCopilot.Server.DataServices.Services.Email;
using IslamCopilot.WebAPI.Health;
using IslamCopilot.WebAPI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Resend;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// ── Redis: distributed cache + rate-limit counters ──
// Start local Redis for dev: docker run -d -p 6379:6379 redis
var redisConnection = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("Connection string 'Redis' not found (see README for local setup).");
// AbortOnConnectFail=false: an unreachable Redis must not kill the whole API at boot
// (the old eager Connect() default throws RedisConnectionException). The app starts and
// cache/rate-limit ops degrade (logged errors) until Redis comes back.
var redisOptions = ConfigurationOptions.Parse(redisConnection);
redisOptions.AbortOnConnectFail = false;
var redis = ConnectionMultiplexer.Connect(redisOptions);
builder.Services.AddSingleton<IConnectionMultiplexer>(redis);
builder.Services.AddStackExchangeRedisCache(o => o.Configuration = redisConnection);

// ── CORS: config-driven allowlist ──
// The "client-origins" policy is ALWAYS registered so app.UseCors("client-origins")
// below never 500s. When no origins are configured, fall back to the local portal
// origin so the app boots and serves Blazor/MAUI clients even before the allowlist
// is set (release should pin this to the real portal origin).
builder.Services.AddCors(options =>
{
    var configured = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    var origins = configured.Length > 0
        ? configured
        : ["http://localhost:5000", "https://localhost:5001", "http://localhost:5116"];
    options.AddPolicy("client-origins", policy => policy
        .WithOrigins(origins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// ── Response compression for text/json/SSE ──
builder.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.MimeTypes = ["text/plain", "text/html", "text/css", "application/json", "text/event-stream"];
});

// ── Request body size cap (~1MB) ──
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1_048_576);

// ── Distributed rate limiting: Redis sliding-window tiers ──
static string PartitionKey(HttpContext http) =>
    http.User.Identity?.IsAuthenticated == true
        ? "u:" + (http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anon")
        : "ip:" + (http.Connection.RemoteIpAddress?.ToString() ?? "anon");

RateLimitPartition<string> RedisLimiter(string key, int permitLimit)
    => RateLimitPartition.Get(key, _ =>
        new RedisSlidingWindowRateLimiter(redis, key, TimeSpan.FromMinutes(1), permitLimit));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            error = "Too many requests. Please slow down.",
            retryAfterSeconds = 60
        }, ct);
    };

    options.AddPolicy("auth", http => RedisLimiter(PartitionKey(http), 5));
    options.AddPolicy("ai", http => RedisLimiter(PartitionKey(http), 15));
    options.AddPolicy("admin", http => RedisLimiter(PartitionKey(http), 240));

    // Unannotated controllers fall back to this default tier.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
        RedisLimiter(PartitionKey(http), 120));
});

// ── Health checks: DB + Redis + AI providers ──
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database")
    .AddCheck("redis", () =>
        redis.IsConnected
            ? Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy()
            : Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy("Redis not connected"))
    .AddCheck("ai-config", () =>
    {
        var cfg = builder.Configuration;
        return string.IsNullOrWhiteSpace(cfg["NvidiaAI:BaseUrl"])
            ? Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Degraded("AI provider not configured")
            : Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy();
    });


var connectionString = builder.Configuration.GetConnectionString("IslamicDb") ?? throw new InvalidOperationException("Connection string 'IslamicDb' not found.");
// ivfflat over ~84k vectors uses lists=100 but the pgvector default probes=1 — that scans
// only 1 of 100 lists and silently drops relevant neighbors. Raise probes at connection
// open (Npgsql Options) so every semantic search sees a wider candidate slice. ~lists/10
// is the standard recall/scan-cost tradeoff; raise toward 100 for near-brute-force recall.
var corpusConnectionString = connectionString + ";Options=-civfflat.probes=10";
// Scoped context (Identity needs it) + scoped factory, so the factory can consume the
// scoped DbContextOptions instead of a singleton factory failing to resolve them.
builder.Services.AddDbContext<IslamCopilotDbContext>(options =>
    options.UseNpgsql(corpusConnectionString, x => x.UseVector()));
builder.Services.AddDbContextFactory<IslamCopilotDbContext>(options =>
    options.UseNpgsql(corpusConnectionString, x => x.UseVector()), ServiceLifetime.Scoped);

builder.Services.AddIslamCopilotAi(builder.Configuration);
builder.Services.AddServerSideFeatureServices();

// ── Email: real SMTP transport; creds via the "Smtp" section (env/user-secrets) ──
builder.Services.AddSingleton(builder.Configuration
    .GetSection("Smtp")
    .Get<IslamCopilot.Server.DataServices.Services.Email.SmtpOptions>()
    ?? new IslamCopilot.Server.DataServices.Services.Email.SmtpOptions());
builder.Services.AddSingleton<IslamCopilot.Server.DataServices.Services.Email.IEmailSender,
    IslamCopilot.Server.DataServices.Services.Email.SmtpEmailSender>();
builder.Services.AddSingleton<IslamCopilot.Server.DataServices.Services.Email.EmailTemplateService>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Identity.IEmailSender<ApplicationUser>,
    IslamCopilot.Server.DataServices.Services.Email.IdentityEmailSenderAdapter>();

// ── Resend transactional email: hosted dashboard templates, no HTML in C# ──
// The API key comes from the Resend__ApiKey env var (never committed); template IDs live
// in the "Resend" config section. Fails at startup when the key is set but required
// settings are missing, so a half-configured deploy cannot silently drop mail.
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

// OAuth providers are registered only when configured, so the API boots without them.
if (!string.IsNullOrWhiteSpace(builder.Configuration["Authentication:Google:ClientId"]))
{
    builder.Services.AddSingleton<IslamCopilot.Server.DataServices.Features.Auth.OAuth.IOAuthProvider,
        IslamCopilot.Server.DataServices.Features.Auth.OAuth.GoogleOAuthProvider>();
}
builder.Services.AddSingleton<IslamCopilot.Server.DataServices.Features.Auth.OAuth.OAuthProviderRegistry>();

// ── Identity + JWT ──
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<IslamCopilotDbContext>()
    .AddDefaultTokenProviders()
    .AddTokenProvider<IslamCopilot.Server.DataServices.Features.Auth.EmailTwoFactorTokenProvider>("Email2FA");

// Options for the 2FA token provider (10-min lifespan via DataProtectorTokenProvider).
builder.Services.AddDataProtection();
builder.Services.Configure<IslamCopilot.Server.DataServices.Features.Auth.EmailTwoFactorTokenProviderOptions>(_ => { });

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        var jwtKey = builder.Configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey))
        {
            // No signing key configured (dev / AppHost without user-secrets). Never throw
            // here — this delegate runs on every request, and a throw makes the WHOLE API
            // 500, including anonymous /health + /alive. Instead fail closed: the scheme
            // stays registered (so protected endpoints still 401), but no token can
            // authenticate until a real key is configured.
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = false,
                ValidateIssuerSigningKey = false
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    context.Fail("Jwt:Key not configured — bearer authentication disabled.");
                    return Task.CompletedTask;
                }
            };
        }
        else
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "IslamCopilot",
                ValidAudience = builder.Configuration["Jwt:Audience"] ?? "IslamCopilot",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
            };
        }
    });
builder.Services.AddScoped<IAuthorizationHandler, PremiumRequirementHandler>();
builder.Services.AddScoped<IAuthorizationHandler, ModulePermissionHandler>();
builder.Services.AddHostedService<StartupSeeder>();
builder.Services.AddHostedService<PromoCampaignWorker>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
    options.AddPolicy("Premium", policy => policy.Requirements.Add(new PremiumRequirement()));
    // One policy per module permission (content, seo, users, ...), DB-backed by RolePermission.
    foreach (var permission in IslamCopilot.ServiceContracts.Features.Rbac.PermissionCatalog.All)
        options.AddPolicy(permission, policy => policy.Requirements.Add(new ModulePermissionRequirement(permission)));
});

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddControllers()
    .PartManager.ApplicationParts.Add(new AssemblyPart(typeof(IslamCopilot.Server.DataServices.Extensions.FeaturesRegistrationExt).Assembly));

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseMiddleware<ErrorHandlerMiddleware>();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseResponseCompression();
app.UseCors("client-origins");
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseAuthentication();
app.UseMiddleware<AuditMiddleware>();
app.UseRateLimiter();
app.UseAuthorization();

// ServiceDefaults.MapDefaultEndpoints() already maps /health (all checks incl. DB/Redis/AI)
// and /alive (liveness) in Development. Mapping /health again here made the route ambiguous
// and /health always 500'd with an AmbiguousMatchException.
app.MapControllers();

app.Run();
