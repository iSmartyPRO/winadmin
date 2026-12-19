using WinAdmin.Core.Models;

namespace WinAdmin.Core.Abstractions;

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct = default);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<bool> UpdateScopesAsync(string id, IEnumerable<string> scopes, CancellationToken ct = default);
    Task<bool> ChangePasswordAsync(string id, string newPassword, CancellationToken ct = default);
    Task<bool> SetActiveAsync(string id, bool isActive, CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);

    /// <summary>Validates login, password, optional TOTP, and lockout.</summary>
    Task<LoginResult> AuthenticateAsync(string login, string password, string? totpCode, CancellationToken ct = default);

    Task<MfaSetupResponse> BeginTotpSetupAsync(string userId, CancellationToken ct = default);
    Task<bool> EnableTotpAsync(string userId, string code, CancellationToken ct = default);
    Task<bool> DisableTotpAsync(string userId, CancellationToken ct = default);

    Task<bool> AnyAsync(CancellationToken ct = default);
}
