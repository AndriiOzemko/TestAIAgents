var builder = DistributedApplication.CreateBuilder(args);

var apiService = builder.AddProject<Projects.AI_AgentsTest_ApiService>("apiservice")
    .WithHttpHealthCheck("/api/finance/health");

builder.AddProject<Projects.AI_AgentsTest_Web>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithReference(apiService)
    .WaitFor(apiService);

builder.Build().Run();
