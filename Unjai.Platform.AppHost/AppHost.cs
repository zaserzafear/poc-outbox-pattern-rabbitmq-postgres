var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.Unjai_Api>("unjai-api");

builder.AddProject<Projects.Unjai_Mvc>("unjai-mvc");

builder.AddProject<Projects.Unjai_WorkerService_Outbox>("unjai-workerservice-outbox");

await builder.Build().RunAsync();
