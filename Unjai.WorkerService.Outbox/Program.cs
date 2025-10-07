using Npgsql;
using Unjai.Infrastructure;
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

builder.Services.AddMessagingExtension();

builder.Services.AddSingleton<DatabaseInitializer>();
builder.Services.AddScoped<OutboxProcessor>();
builder.Services.AddHostedService<OutboxBackgroundService>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    bool runInitializer = config.GetValue<bool>("OutboxMessage:Initializer");

    if (runInitializer)
    {
        var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
        await initializer.Execute();
    }
}

await host.RunAsync();
