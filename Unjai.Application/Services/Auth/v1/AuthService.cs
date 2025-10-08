using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Unjai.Contracts.Auth.v1;
using Unjai.Domain.Entities.Users;
using Unjai.Domain.Entities.Users.DomainEvents.v1;
using Unjai.Domain.Interfaces.Repositories;

namespace Unjai.Application.Services.Auth.v1;

public sealed class AuthService
{
    private readonly IUsersRepository usersRepository;
    private readonly IUnitOfWork unitOfWork;
    private readonly JwtSetting jwtSetting;

    public AuthService(IUsersRepository usersRepository,
        IUnitOfWork unitOfWork,
        IOptions<JwtSetting> jwtOptions)
    {
        this.usersRepository = usersRepository;
        this.unitOfWork = unitOfWork;
        jwtSetting = jwtOptions.Value;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest loginRequest, CancellationToken cancellationToken = default)
    {
        var user = await usersRepository.LoginAsync(loginRequest.Username, loginRequest.Password, cancellationToken);
        if (user == null)
        {
            return null;
        }

        unitOfWork.AddOutboxMessage(new UserLoggedInEvent(user.Id, user.Email, DateTime.UtcNow));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = GenerateJwt(user);
        var refreshToken = Convert.ToBase64String(Guid.NewGuid().ToByteArray());

        var refreshTokenExpired = DateTime.UtcNow.AddDays(7);

        return new LoginResponse(user.Id, user.Email, user.DisplayName, accessToken, refreshToken, refreshTokenExpired);
    }

    private string GenerateJwt(User user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()!),
            new Claim(JwtRegisteredClaimNames.Email, user.Email!),
            new Claim(jwtSetting.DisplayNameClaimType, user.DisplayName!),
            new Claim(jwtSetting.RoleClaimType, "user"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSetting.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtSetting.Issuer,
            audience: jwtSetting.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(jwtSetting.ExpireMinutes),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
