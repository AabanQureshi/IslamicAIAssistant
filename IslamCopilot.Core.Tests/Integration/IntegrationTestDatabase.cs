using IslamCopilot.Server.Data.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace IslamCopilot.AI.Tests.Integration;

/// <summary>
/// Creates and drops a throwaway PostgreSQL database for integration tests so the
/// real IslamicChatBot corpus is never touched. Every helper here is best-effort:
/// when the DB is unreachable via the ISLAMICDB_CONN env var, or the server lacks
/// pgvector/CREATEDB permission, <see cref="CreateAsync"/> returns null and the
/// caller skips. No real corpus data is ever read or written.
/// </summary>
internal sealed class IntegrationTestDatabase : IAsyncDisposable
{
    public string TempConnectionString { get; }
    public string DatabaseName { get; }

    private IntegrationTestDatabase(string conn, string databaseName)
    {
        DatabaseName = databaseName;
        TempConnectionString = ReplaceDatabase(conn, databaseName);
    }

    /// <summary>Environment variable gating DB-dependent integration tests.</summary>
    public static string? ConnEnv => Environment.GetEnvironmentVariable("ISLAMICDB_CONN");

    public static async Task<IntegrationTestDatabase?> CreateAsync(CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(ConnEnv))
            return null;

        var builder = new NpgsqlConnectionStringBuilder(ConnEnv);
        string adminDb = string.IsNullOrWhiteSpace(builder.Database) ? "postgres" : builder.Database;
        string dbName = "islamic_chatbot_test_" + Guid.NewGuid().ToString("N")[..8];

        IntegrationTestDatabase? db = null;
        try
        {
            await using (var conn = new NpgsqlConnection(ReplaceDatabase(ConnEnv, adminDb)))
            {
                await conn.OpenAsync(ct).ConfigureAwait(false);
                await using var cmd = new NpgsqlCommand($"CREATE DATABASE \"{dbName}\" ENCODING 'UTF8'", conn);
                await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }

            db = new IntegrationTestDatabase(ConnEnv, dbName);
            await db.EnsureSchemaAsync(ct).ConfigureAwait(false);
            return db;
        }
        catch
        {
            // Unreachable DB / no CREATEDB permission / pgvector missing -> environment unavailable.
            if (db is not null)
                await db.DisposeAsync().ConfigureAwait(false);
            return null;
        }
    }

    private async Task EnsureSchemaAsync(CancellationToken ct)
    {
        await using var db = CreateDbContext(TempConnectionString);
        await db.Database.EnsureCreatedAsync(ct).ConfigureAwait(false);
    }

    private static IslamCopilotDbContext CreateDbContext(string connectionString)
        => new(new DbContextOptionsBuilder<IslamCopilotDbContext>()
            .UseNpgsql(connectionString, x => x.UseVector())
            .Options);

    public IDbContextFactory<IslamCopilotDbContext> CreateFactory()
        => new TestFactory(TempConnectionString);

    public async ValueTask DisposeAsync()
    {
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(TempConnectionString);
            string adminDb = string.IsNullOrWhiteSpace(builder.Database) ? "postgres" : builder.Database;
            await using var conn = new NpgsqlConnection(ReplaceDatabase(TempConnectionString, adminDb));
            await conn.OpenAsync().ConfigureAwait(false);
            await using var cmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{DatabaseName}\"", conn);
            await cmd.ExecuteNonQueryAsync().ConfigureAwait(false);
        }
        catch
        {
            // Best-effort cleanup only; never fail the test over a lingering scratch DB.
        }
    }

    private static string ReplaceDatabase(string conn, string dbName)
    {
        var builder = new NpgsqlConnectionStringBuilder(conn) { Database = dbName };
        return builder.ConnectionString;
    }

    private sealed class TestFactory(string connectionString) : IDbContextFactory<IslamCopilotDbContext>
    {
        public IslamCopilotDbContext CreateDbContext() => IntegrationTestDatabase.CreateDbContext(connectionString);

        public Task<IslamCopilotDbContext> CreateDbContextAsync(CancellationToken ct = default)
            => Task.FromResult(IntegrationTestDatabase.CreateDbContext(connectionString));
    }
}
