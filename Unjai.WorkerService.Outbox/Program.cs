using Unjai.WorkerService.Outbox;

var builder = Host.CreateApplicationBuilder(args);

builder.ConfigureOpenTelemetry();

builder.Services.AddHostedService<OutboxBackgroundService>();

var host = builder.Build();
await host.RunAsync();
