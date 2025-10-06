using Azure.Messaging.ServiceBus;
using Npgsql;
using Unjai.WorkerService.Outbox;

var builder = Host.CreateApplicationBuilder(args);
var configuration = builder.Configuration;

builder.ConfigureOpenTelemetry();

var connectionString = configuration.GetConnectionString("UnjaiDb")
            ?? throw new InvalidOperationException("Missing connection string: UnjaiDb");
builder.Services.AddSingleton(_ =>
{
    return new NpgsqlDataSourceBuilder(connectionString).Build();
});

var azureServiceBusConnectionString = configuration
    .GetSection("ServiceBusSettings")
    .GetValue<string>("ConnectionString")
    ?? throw new InvalidOperationException("ServiceBusSettings 'ConnectionString' is missing.");
builder.Services.AddSingleton<ServiceBusClient>(provider => new ServiceBusClient(azureServiceBusConnectionString));

builder.Services.AddSingleton<DatabaseInitializer>();
builder.Services.AddScoped<OutboxProcessor>();
builder.Services.AddHostedService<OutboxBackgroundService>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.Execute();
}

await host.RunAsync();
