namespace WinAdmin.Core.Models;

public sealed record UserDto
{
    public required string Id { get; init; }
    public required string Login { get; init; }
    public IReadOnlyList<string> Scopes { get; init; } = [];
    public DateTimeOffset CreatedAt { get; init; }
    public bool IsActive { get; init; }
    public bool TotpEnabled { get; init; }
}

public sealed record CreateUserRequest
{
    public required string Login { get; init; }
    public required string Password { get; init; }
    public List<string> Scopes { get; init; } = [];
}

public sealed record UpdateScopesRequest
{
    public List<string> Scopes { get; init; } = [];
}

public sealed record ChangePasswordRequest
{
    public required string NewPassword { get; init; }
}

public sealed record SetActiveRequest
{
    public bool IsActive { get; init; }
}

public sealed record LoginRequest
{
    public required string Login { get; init; }
    public required string Password { get; init; }
    /// <summary>Required when the account has TOTP enabled.</summary>
    public string? TotpCode { get; init; }
}

public sealed record TokenResponse
{
    public required string AccessToken { get; init; }
    public int ExpiresIn { get; init; }
}

public sealed record MfaSetupResponse
{
    public required string SharedKey { get; init; }
    public required string AuthenticatorUri { get; init; }
}

public sealed record MfaEnableRequest
{
    public required string Code { get; init; }
}

public sealed record UserPrincipal
{
    public required string Id { get; init; }
    public required string Login { get; init; }
    public IReadOnlyList<string> Scopes { get; init; } = [];
    public bool TotpEnabled { get; init; }
}

public sealed class JwtOptions
{
    public string Secret { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 30;
    public string Issuer { get; set; } = "WinAdmin";
    public string Audience { get; set; } = "WinAdmin";
}

/// <summary>Security posture toggles from configuration.</summary>
public sealed class SecurityOptions
{
    /// <summary>When true, users with admin or any *.manage scope must have TOTP enabled to sign in.</summary>
    public bool RequireMfaForPrivilegedUsers { get; set; }
}

public sealed class LoginResult
{
    public UserPrincipal? Principal { get; init; }
    public LoginFailureReason Failure { get; init; }
    public string? Message { get; init; }

    public static LoginResult Ok(UserPrincipal p) => new() { Principal = p, Failure = LoginFailureReason.None };
    public static LoginResult Fail(LoginFailureReason reason, string message) => new() { Failure = reason, Message = message };
}

public enum LoginFailureReason
{
    None,
    InvalidCredentials,
    LockedOut,
    MfaRequired,
    MfaInvalid,
    Inactive,
    MfaEnrollmentRequired,
}
