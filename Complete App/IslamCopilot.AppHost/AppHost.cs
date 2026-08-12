var builder = DistributedApplication.CreateBuilder(args);

// Pin stable ports so the launch URLs are deterministic. Without WithHttpsEndpoint,
// Aspire allocates an ephemeral HTTPS port (e.g. a random 58xxx), which looked like a
// mystery "independent instance" — it was the AppHost's own WebPortal on a random port.
builder.AddProject<Projects.IslamCopilot_WebPortal>("IslamCopilot-webportal")
    .WithHttpEndpoint(port: 5054)
    .WithHttpsEndpoint(port: 7064);

builder.AddProject<Projects.IslamCopilot_WebAPI>("IslamCopilot-webapi")
    .WithHttpEndpoint(port: 5287)
    .WithHttpsEndpoint(port: 7202);

builder.Build().Run();
