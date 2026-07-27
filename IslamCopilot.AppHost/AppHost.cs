var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.IslamCopilot_WebPortal>("IslamCopilot-webportal");

builder.AddProject<Projects.IslamCopilot_WebAPI>("IslamCopilot-webapi");

builder.Build().Run();
