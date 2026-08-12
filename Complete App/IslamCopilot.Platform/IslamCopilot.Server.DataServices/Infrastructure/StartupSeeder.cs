using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.ServiceContracts.Features.Rbac;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IslamCopilot.Server.DataServices.Infrastructure;

/// <summary>
/// Idempotent startup seeding: admin role + admin user (dev) and default subscription plans.
/// Runs in the background at startup so it never blocks first request.
/// Lives in the shared data-services project so BOTH hosts (WebAPI and WebPortal) seed the
/// same SQL Server Identity DB — one admin account covers the AppHost and the standalone portal.
/// </summary>
public class StartupSeeder : IHostedService
{
    /// <summary>Seeded dev admin when <c>Admin:Email</c> is not configured. Add more admins
    /// from the Users page (register an account, then assign it the Admin role).</summary>
    internal const string DevAdminEmail = "admin@islamcopilot.dev";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;
    private readonly ILogger<StartupSeeder> _logger;

    public StartupSeeder(IServiceScopeFactory scopeFactory, IConfiguration config, IHostEnvironment env, ILogger<StartupSeeder> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _env = env;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _ = Task.Run(() => SeedAsync(cancellationToken), cancellationToken);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task SeedAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext>>()
                .CreateDbContext();

            await SeedPlansAsync(db, ct);
            await db.DisposeAsync();

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await EnsureRoleAsync(roleManager, "Admin", ct);
            await EnsureRolesAndPermissionsAsync(ct);
            await EnsureAdminUserAsync(userManager, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Startup seeding failed (non-fatal)");
        }
    }

    private static async Task EnsureRoleAsync(RoleManager<IdentityRole> roleManager, string role, CancellationToken ct)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    /// <summary>
    /// Seeds default module-permission grants (role -> PermissionCatalog.All for Admin,
    /// sensible subsets for SEO/Content/Support) only when a role currently has none,
    /// so an admin's later per-role edits are never overwritten on restart.
    /// </summary>
    private async Task EnsureRolesAndPermissionsAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        await using var db = await scope.ServiceProvider
            .GetRequiredService<IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext>>()
            .CreateDbContextAsync(ct);

        var defaults = new Dictionary<string, string[]>
        {
            ["Admin"] = PermissionCatalog.All,
            ["SEO"] = [PermissionCatalog.Dashboard, PermissionCatalog.Seo],
            ["Content"] = [PermissionCatalog.Dashboard, PermissionCatalog.Content, PermissionCatalog.Seo],
            ["Support"] = [PermissionCatalog.Dashboard, PermissionCatalog.Users, PermissionCatalog.Audit, PermissionCatalog.Feedback]
        };

        var toAdd = new List<RolePermission>();
        foreach (var (role, perms) in defaults)
        {
            await EnsureRoleAsync(roleManager, role, ct);
            bool alreadyGranted = await db.RolePermissions
                .AnyAsync(r => r.RoleName == role && !r.IsDeleted, ct);
            if (alreadyGranted)
                continue;
            toAdd.AddRange(perms.Select(p => new RolePermission { RoleName = role, Permission = p }));
        }

        if (toAdd.Count > 0)
        {
            db.RolePermissions.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task EnsureAdminUserAsync(UserManager<ApplicationUser> userManager, CancellationToken ct)
    {
        var email = _config["Admin:Email"];
        if (string.IsNullOrWhiteSpace(email))
        {
            // No admin configured: in Development fall back to the seeded dev admin so the
            // portal is always reachable locally. Production still requires Admin:Email.
            if (!_env.IsDevelopment())
                return;
            email = DevAdminEmail;
        }

        if (await userManager.FindByEmailAsync(email) is not null)
            return;

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        var password = _config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            if (_env.IsDevelopment())
                password = "AdminPass123!";
            else
                throw new InvalidOperationException("Admin:Password must be configured in non-development environments.");
        }

        var create = await userManager.CreateAsync(admin, password);
        if (!create.Succeeded)
        {
            _logger.LogError("Failed to seed admin user: {Errors}",
                string.Join("; ", create.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(admin, "Admin");
        _logger.LogInformation("Seeded admin user {Email}", email);
    }

    private static async Task SeedPlansAsync(
        IslamCopilot.Server.Data.Data.IslamCopilotDbContext db,
        CancellationToken ct)
    {
        if (await db.Plans.AnyAsync(p => p.Tier == "free" && p.IsActive && !p.IsDeleted, ct))
            return;

        db.Plans.AddRange(
            new Plan
            {
                Id = "free",
                Name = "Free",
                Tier = "free",
                Price = 0m,
                BillingPeriod = BillingPeriod.Monthly,
                CreditsPerPeriod = 100,
                IsActive = true
            },
            new Plan
            {
                Id = "premium",
                Name = "Premium",
                Tier = "premium",
                Price = 9.99m,
                BillingPeriod = BillingPeriod.Monthly,
                CreditsPerPeriod = 1000,
                IsActive = true
            });

        await db.SaveChangesAsync(ct);
    }
}
