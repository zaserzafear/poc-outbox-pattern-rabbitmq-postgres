using Unjai.Application;
using Unjai.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

builder.Services.AddJwtAuthentication(config => configuration.GetRequiredSection("Jwt").Bind(config));

builder.Services.AddApplicationExtension();

var databaseConnectionString = configuration.GetConnectionString("UnjaiDb")
        ?? throw new InvalidOperationException("Connection string 'UnjaiDb' is missing.");
builder.Services.AddDatabaseExtension(databaseConnectionString);
builder.Services.AddRepositoriesExtension();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

await app.RunAsync();
