using System.Reflection;
using Asp.Versioning;
using Unjai.Api;
using Unjai.Application;
using Unjai.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.AddServiceDefaults();

// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddJwtAuthentication(config => configuration.GetRequiredSection("Jwt").Bind(config));

builder.Services.AddApplicationExtension();

var databaseConnectionString = configuration.GetConnectionString("UnjaiDb")
        ?? throw new InvalidOperationException("Connection string 'UnjaiDb' is missing.");
builder.Services.AddDatabaseExtension(databaseConnectionString);
builder.Services.AddRepositoriesExtension();

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = ApiVersion.Default;
    options.ReportApiVersions = true;
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'V";
    options.SubstituteApiVersionInUrl = true;
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.ConfigureOptions<SwaggerOptionConfigure>();

builder.Services.AddEndpointsExtension();

var app = builder.Build();

app.MapDefaultEndpoints();

app.MapEndpoints(Assembly.GetExecutingAssembly(), app.Configuration);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        foreach (var apiVersionDescription in app.DescribeApiVersions())
        {
            options.SwaggerEndpoint(
                $"/swagger/{apiVersionDescription.GroupName}/swagger.json",
                apiVersionDescription.GroupName.ToUpperInvariant()
            );
        }
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();
