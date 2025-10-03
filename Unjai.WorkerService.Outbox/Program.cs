using Unjai.WorkerService.Outbox;

var builder = Host.CreateApplicationBuilder(args);
var configuration = builder.Configuration;

builder.ConfigureOpenTelemetry();

builder.Services.AddScoped<OutboxProcessor>();
builder.Services.AddHostedService<OutboxBackgroundService>();

var host = builder.Build();
await host.RunAsync();
