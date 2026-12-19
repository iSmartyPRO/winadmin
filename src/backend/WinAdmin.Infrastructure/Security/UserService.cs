using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;
using WinAdmin.Infrastructure.Storage;

namespace WinAdmin.Infrastructure.Security;

public sealed class UserService : IUserService
{
    private readonly WinAdminDbContext _db;
    private readonly PasswordHasher<UserEntity> _hasher = new();
    private readonly SecurityOptions _security;

    public UserService(WinAdminDbContext db, SecurityOptions? security = null)
    {
        _db = db;
        _security = security ?? new SecurityOptions();
    }

    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct = default)
    {
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.Login).ToListAsync(ct);
        return users.Select(ToDto).ToList();
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        PasswordPolicy.Validate(request.Password);
        var scopes = NormalizeScopes(request.Scopes);
        var entity = new UserEntity
        {
            Login = request.Login.Trim(),
            Scopes = string.Join(',', scopes),
        };
        entity.PasswordHash = _hasher.HashPassword(entity, request.Password);
        _db.Users.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<bool> UpdateScopesAsync(string id, IEnumerable<string> scopes, CancellationToken ct = default)
    {
        var entity = await _db.Users.FindAsync([id], ct);
        if (entity is null) return false;
        entity.Scopes = string.Join(',', NormalizeScopes(scopes));
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ChangePasswordAsync(string id, string newPassword, CancellationToken ct = default)
    {
        PasswordPolicy.Validate(newPassword);
        var entity = await _db.Users.FindAsync([id], ct);
        if (entity is null) return false;
        entity.PasswordHash = _hasher.HashPassword(entity, newPassword);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> SetActiveAsync(string id, bool isActive, CancellationToken ct = default)
    {
        var entity = await _db.Users.FindAsync([id], ct);
        if (entity is null) return false;
        entity.IsActive = isActive;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var entity = await _db.Users.FindAsync([id], ct);
        if (entity is null) return false;
        _db.Users.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<LoginResult> AuthenticateAsync(string login, string password, string? totpCode, CancellationToken ct = default)
    {
        var entity = await _db.Users.FirstOrDefaultAsync(u => u.Login == login, ct);
        if (entity is null)
            return LoginResult.Fail(LoginFailureReason.InvalidCredentials, "Invalid login or password");

        if (!entity.IsActive)
            return LoginResult.Fail(LoginFailureReason.Inactive, "Account is disabled");

        if (entity.LockoutEnd is { } until && until > DateTimeOffset.UtcNow)
            return LoginResult.Fail(LoginFailureReason.LockedOut, $"Account locked until {until:u}");

        var result = _hasher.VerifyHashedPassword(entity, entity.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            entity.FailedLoginCount++;
            if (entity.FailedLoginCount >= LoginLockout.MaxFailedAttempts)
            {
                entity.LockoutEnd = DateTimeOffset.UtcNow.Add(LoginLockout.LockoutDuration);
                entity.FailedLoginCount = 0;
            }
            await _db.SaveChangesAsync(ct);
            return LoginResult.Fail(LoginFailureReason.InvalidCredentials, "Invalid login or password");
        }

        if (entity.TotpEnabled)
        {
            if (string.IsNullOrWhiteSpace(totpCode))
                return LoginResult.Fail(LoginFailureReason.MfaRequired, "TOTP code is required");

            byte[] secret;
            try { secret = Totp.FromBase32(entity.TotpSecret!); }
            catch
            {
                return LoginResult.Fail(LoginFailureReason.MfaInvalid, "MFA configuration is invalid");
            }

            if (!Totp.Verify(secret, totpCode.Trim()))
            {
                entity.FailedLoginCount++;
                if (entity.FailedLoginCount >= LoginLockout.MaxFailedAttempts)
                {
                    entity.LockoutEnd = DateTimeOffset.UtcNow.Add(LoginLockout.LockoutDuration);
                    entity.FailedLoginCount = 0;
                }
                await _db.SaveChangesAsync(ct);
                return LoginResult.Fail(LoginFailureReason.MfaInvalid, "Invalid TOTP code");
            }
        }
        else if (_security.RequireMfaForPrivilegedUsers && IsPrivileged(entity.Scopes))
        {
            return LoginResult.Fail(
                LoginFailureReason.MfaEnrollmentRequired,
                "MFA enrollment is required for privileged accounts before sign-in");
        }

        entity.FailedLoginCount = 0;
        entity.LockoutEnd = null;
        await _db.SaveChangesAsync(ct);
        return LoginResult.Ok(ToPrincipal(entity));
    }

    private static bool IsPrivileged(string scopesCsv)
    {
        var scopes = scopesCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return scopes.Any(s =>
            s.Equals(Scopes.Admin, StringComparison.OrdinalIgnoreCase)
            || s.EndsWith(".manage", StringComparison.OrdinalIgnoreCase));
    }

    public async Task<MfaSetupResponse> BeginTotpSetupAsync(string userId, CancellationToken ct = default)
    {
        var entity = await _db.Users.FindAsync([userId], ct)
            ?? throw new InvalidOperationException("User not found");
        var secret = Totp.GenerateSecret();
        var base32 = Totp.ToBase32(secret);
        entity.TotpSecret = base32;
        entity.TotpEnabled = false;
        await _db.SaveChangesAsync(ct);
        return new MfaSetupResponse
        {
            SharedKey = base32,
            AuthenticatorUri = Totp.BuildOtpAuthUri("WinAdmin", entity.Login, base32),
        };
    }

    public async Task<bool> EnableTotpAsync(string userId, string code, CancellationToken ct = default)
    {
        var entity = await _db.Users.FindAsync([userId], ct);
        if (entity is null || string.IsNullOrWhiteSpace(entity.TotpSecret))
            return false;
        var secret = Totp.FromBase32(entity.TotpSecret);
        if (!Totp.Verify(secret, code))
            return false;
        entity.TotpEnabled = true;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DisableTotpAsync(string userId, CancellationToken ct = default)
    {
        var entity = await _db.Users.FindAsync([userId], ct);
        if (entity is null) return false;
        entity.TotpEnabled = false;
        entity.TotpSecret = null;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public Task<bool> AnyAsync(CancellationToken ct = default)
        => _db.Users.AnyAsync(ct);

    private static List<string> NormalizeScopes(IEnumerable<string> scopes)
        => scopes.Select(s => s.Trim()).Where(Scopes.IsValid).Distinct().ToList();

    private static UserDto ToDto(UserEntity e) => new()
    {
        Id = e.Id,
        Login = e.Login,
        Scopes = e.Scopes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        CreatedAt = e.CreatedAt,
        IsActive = e.IsActive,
        TotpEnabled = e.TotpEnabled,
    };

    private static UserPrincipal ToPrincipal(UserEntity e) => new()
    {
        Id = e.Id,
        Login = e.Login,
        Scopes = e.Scopes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        TotpEnabled = e.TotpEnabled,
    };
}
