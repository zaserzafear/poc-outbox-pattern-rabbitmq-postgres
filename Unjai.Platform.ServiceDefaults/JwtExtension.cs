using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Unjai.Platform.ServiceDefaults;

public static class JwtExtension
{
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
                ClockSkew = TimeSpan.FromSeconds(setting.ClockSkew)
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
    public string RoleClaimType { get; } = "role"; // Default role claim type
}
