var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddSqlServer("sql")
    .AddDatabase("arenadb");

var apiService = builder.AddProject<Projects.CreatureArena_ApiService>("apiservice")
    .WithReference(sql)
    .WaitFor(sql)
    .WithHttpHealthCheck("/health");

builder.AddProject<Projects.CreatureArena_Web>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(apiService)
    .WaitFor(apiService);

builder.Build().Run();
