namespace Unjai.Contracts.Auth.v1;

public record LoginResponse(Guid Id,
    string Email,
    string DisplayName,
    string AccessToken,
    string RefreshToken,
    DateTime RefreshTokenExpired);
