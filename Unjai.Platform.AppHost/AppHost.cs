using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.Unjai_Api>("unjai-api")
    .WithEnvironment("ConnectionStrings__UnjaiDb", builder.Configuration.GetConnectionString("UnjaiDb"));

builder.AddProject<Projects.Unjai_Mvc>("unjai-mvc")
    .WithEnvironment("ConnectionStrings__UnjaiDb", builder.Configuration.GetConnectionString("UnjaiDb"));

builder.AddProject<Projects.Unjai_WorkerService_Outbox>("unjai-workerservice-outbox")
    .WithEnvironment("ConnectionStrings__UnjaiDb", builder.Configuration.GetConnectionString("UnjaiDb"));

builder.AddProject<Projects.Unjai_WorkerService_Inbox>("unjai-workerservice-inbox")
    .WithEnvironment("ConnectionStrings__UnjaiDb", builder.Configuration.GetConnectionString("UnjaiDb"));

await builder.Build().RunAsync();
