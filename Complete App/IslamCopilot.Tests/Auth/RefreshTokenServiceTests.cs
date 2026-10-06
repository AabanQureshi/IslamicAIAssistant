using IslamCopilot.Server.Data.Data;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.Server.DataServices.Features.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace IslamCopilot.Tests.Auth;

/// <summary>
/// Integration tests for the local PostgreSQL IslamicChatBot database.
/// Uses a unique test user per run so parallel executions don't collide.
/// </summary>
[Trait("Category", "Integration")]
public class RefreshTokenServiceTests : IAsyncLifetime
{
    private const string ConnectionString =
        "Host=localhost;Port=5432;Database=IslamicChatBot;Username=bidengine;Password=yourpassword";

    private static readonly string TestUserId = $"test-{Guid.NewGuid():N}";

    private SimpleDbContextFactory _factory = null!;
    private RefreshTokenService _sut = null!;

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<IslamCopilotDbContext>()
            .UseNpgsql(ConnectionString, x => x.UseVector())
            .Options;

        _factory = new SimpleDbContextFactory(options);

        // Verify connectivity
        try
        {
            await using var db = await _factory.CreateDbContextAsync();
            _ = await db.Database.CanConnectAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Cannot connect to PostgreSQL at {ConnectionString}. " +
                $"Ensure the database is running and accessible. Inner: {ex.Message}", ex);
        }

        _sut = new RefreshTokenService(_factory, new LoggerFactory().CreateLogger<RefreshTokenService>());
    }

    public async Task DisposeAsync()
    {
        // Clean up test rows
        await using var db = await _factory.CreateDbContextAsync();
        await db.RefreshTokens.Where(t => t.UserId == TestUser).ExecuteDeleteAsync();
    }

    private static string TestUser => TestUserId;

    [Fact]
    public async Task IssueAsync_ReturnsNonEmptyToken()
    {
        var token = await _sut.IssueAsync(TestUser, CancellationToken.None);
        Assert.NotEmpty(token);
    }

    [Fact]
    public async Task RotateAsync_ReturnsNewToken_AndRevokesOld()
    {
        var old = await _sut.IssueAsync(TestUser, CancellationToken.None);
        var oldHash = Hash(old);

        var next = await _sut.RotateAsync(old, TestUser, CancellationToken.None);
        Assert.NotNull(next);
        Assert.NotEqual(old, next);

        // Old hash row is now revoked
        await using var db = await _factory.CreateDbContextAsync();
        var oldRow = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == oldHash);
        Assert.NotNull(oldRow);
        Assert.NotNull(oldRow.RevokedAtUtc);
    }

    [Fact]
    public async Task RotateAsync_ReusingOldToken_ReturnsNull_AndRevokesEntireFamily()
    {
        // First login → first token
        var first = await _sut.IssueAsync(TestUser, CancellationToken.None);

        // Rotate → second token
        var second = await _sut.RotateAsync(first, TestUser, CancellationToken.None);
        Assert.NotNull(second);

        // Reuse the OLD (first) token → theft detection
        var result = await _sut.RotateAsync(first, TestUser, CancellationToken.None);
        Assert.Null(result);

        // Entire family is revoked
        await using var db = await _factory.CreateDbContextAsync();
        var familyRows = await db.RefreshTokens
            .Where(t => t.UserId == TestUser)
            .ToListAsync();

        Assert.All(familyRows, r => Assert.NotNull(r.RevokedAtUtc));
    }

    [Fact]
    public async Task RotateAsync_ExpiredToken_ReturnsNull()
    {
        var expiredRaw = Guid.NewGuid().ToString("N");
        var expiredHash = Hash(expiredRaw);
        var familyId = Guid.NewGuid().ToString("N");

        await using (var db = await _factory.CreateDbContextAsync())
        {
            db.RefreshTokens.Add(new RefreshToken
            {
                UserId = TestUser,
                TokenHash = expiredHash,
                FamilyId = familyId,
                ExpiresAtUtc = DateTime.UtcNow.AddDays(-1) // expired yesterday
            });
            await db.SaveChangesAsync();
        }

        var result = await _sut.RotateAsync(expiredRaw, TestUser, CancellationToken.None);
        Assert.Null(result);
    }

    private static string Hash(string rawToken)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
}

// ponytail: inline DbContextFactory instead of PooledDbContextFactory to avoid using-directive dance
internal sealed class SimpleDbContextFactory : IDbContextFactory<IslamCopilotDbContext>
{
    private readonly DbContextOptions<IslamCopilotDbContext> _options;
    public SimpleDbContextFactory(DbContextOptions<IslamCopilotDbContext> options) => _options = options;
    public IslamCopilotDbContext CreateDbContext() => new(_options);
    public Task<IslamCopilotDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());
}
