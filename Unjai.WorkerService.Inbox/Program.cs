using Npgsql;
using Unjai.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);
var configuration = builder.Configuration;

builder.ConfigureOpenTelemetry();

var connectionString = configuration.GetConnectionString("UnjaiDb")
            ?? throw new InvalidOperationException("Missing connection string: UnjaiDb");
builder.Services.AddSingleton(_ =>
{
    return new NpgsqlDataSourceBuilder(connectionString).Build();
});

builder.Services.AddHostedService<Unjai.WorkerService.Inbox.Users.v1.UserLoggedInBackgroundService>();

builder.Services.AddMessagingExtension();

var host = builder.Build();
await host.RunAsync();
