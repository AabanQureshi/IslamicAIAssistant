using IslamCopilot.Core;
using IslamCopilot.Core.Configuration;
using IslamCopilot.Core.Data;
using IslamCopilot.ServiceDefaults;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var connectionString = builder.Configuration.GetConnectionString("IslamicDb")
    ?? "Host=localhost;Port=5432;Database=IslamicChatBot;Username=bidengine;Password=yourpassword";

// AppDbContext — Identity + V1 user entities (Conversations, Messages, Preferences)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// AI Engine — registers IslamicDbContext, QUE, Planner, ChatClient, strategies
var nvidiaConfig = builder.Configuration
    .GetSection("NvidiaAI")
    .Get<AIConfig>() ?? new AIConfig();

builder.Services.AddAiEngine(nvidiaConfig, nvidiaConfig, connectionString);

builder.Services.AddOpenApi();
builder.Services.AddControllers()
    .PartManager.ApplicationParts.Add(new AssemblyPart(
        typeof(IslamCopilot.Server.DataServices.Extensions.FeaturesRegistrationExt).Assembly));

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseMiddleware<ErrorHandlerMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapControllers();
app.Run();