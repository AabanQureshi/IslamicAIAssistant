using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IslamCopilot.Server.Data.Data;

/// <summary>
/// Design-time factory for EF migrations. The connection string is a placeholder —
/// `migrations add` only builds the model and never connects.
/// </summary>
public class IslamCopilotDbContextFactory : IDesignTimeDbContextFactory<IslamCopilotDbContext>
{
    public IslamCopilotDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<IslamCopilotDbContext>()
            .UseNpgsql("Host=localhost;Database=IslamicChatBot;Username=postgres", x => x.UseVector())
            .Options;

        return new IslamCopilotDbContext(options);
    }
}
