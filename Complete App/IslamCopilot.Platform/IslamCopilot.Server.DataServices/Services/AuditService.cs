using IslamCopilot.Server.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace IslamCopilot.Server.DataServices.Services;

/// <summary>
/// Writes auditable events (auth, AI decisions, admin actions) to the AuditLog table.
/// Fire-and-forget so audit never blocks the request path.
/// </summary>
public class AuditService
{
    // The DbContextFactory is scoped to the request; a fire-and-forget write that captured a
    // request-scoped factory would resolve a disposed context once the request ends and the
    // row would be silently dropped. Owning a fresh scope per write (via the singleton
    // IServiceScopeFactory) guarantees the write survives request disposal.
    private readonly IServiceScopeFactory _scopeFactory;

    public AuditService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public void Write(string userId, string action, string entityType, string? entityId = null, object? details = null)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext>>();
                await using var db = await factory.CreateDbContextAsync();
                db.AuditLogs.Add(new AuditLog
                {
                    UserId = userId,
                    Action = action,
                    EntityType = entityType,
                    EntityId = entityId,
                    Details = details is null ? null : JsonSerializer.Serialize(details),
                    CreatedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }
            catch
            {
                // Audit failures must never break the request path.
            }
        });
    }
}
