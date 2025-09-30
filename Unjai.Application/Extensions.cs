using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Unjai.Application;

public static class Extensions
{
    public static void AddApplicationExtension(this IServiceCollection services)
    {
        services.AddScoped<Services.Auth.v1.AuthService>();
    }

    public static void AddJwtAuthentication(this IServiceCollection services, Action<JwtSetting> configure)
    {
        var setting = new JwtSetting();
        configure(setting); // apply configuration action

        services.Configure(configure); // register for IOptions<JwtSetting>

        // Add Authentication and configure JwtBearer
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                RoleClaimType = setting.RoleClaimType,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(setting.Secret)),
                ValidateIssuer = true,
                ValidIssuer = setting.Issuer,
                ValidateAudience = true,
                ValidAudience = setting.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(setting.ClockSkew),
            };

            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    if (context.Request.Cookies.ContainsKey("AccessToken"))
                    {
                        context.Token = context.Request.Cookies["AccessToken"];
                    }

                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization();
    }
}

public class JwtSetting
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Secret { get; set; } = string.Empty;
    public double ExpireMinutes { get; set; }
    public double ClockSkew { get; set; }
    public string RoleClaimType { get; } = "role";
    public string DisplayNameClaimType { get; } = "displayName";
    public string AccessTokenCookieName { get; } = "AccessToken";
    public string RefreshTokenCookieName { get; } = "RefreshToken";
}
