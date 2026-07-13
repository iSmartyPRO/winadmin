using WinAdmin.Core.Models;

namespace WinAdmin.Core.Abstractions;

public interface ITokenService
{
    /// <summary>Generates a JWT access token for the user.</summary>
    string GenerateAccessToken(UserPrincipal user);

    /// <summary>Creates a refresh token in the DB and returns the raw token for the cookie.</summary>
    Task<string> CreateRefreshTokenAsync(string userId, CancellationToken ct = default);

    /// <summary>Validates a raw refresh token. Returns UserPrincipal or null.</summary>
    Task<UserPrincipal?> ValidateRefreshTokenAsync(string rawToken, CancellationToken ct = default);

    /// <summary>Revokes a refresh token (logout).</summary>
    Task RevokeRefreshTokenAsync(string rawToken, CancellationToken ct = default);
}
