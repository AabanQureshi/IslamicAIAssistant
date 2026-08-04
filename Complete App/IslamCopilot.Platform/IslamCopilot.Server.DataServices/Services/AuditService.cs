using IslamCopilot.Server.Data.EF;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace IslamCopilot.Server.DataServices.Services;

/// <summary>
/// Writes auditable events (auth, AI decisions, admin actions) to the AuditLog table.
/// Fire-and-forget so audit never blocks the request path.
/// </summary>
public class AuditService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;

    public AuditService(IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    public void Write(string userId, string action, string entityType, string? entityId = null, object? details = null)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await using var db = await _factory.CreateDbContextAsync();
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
