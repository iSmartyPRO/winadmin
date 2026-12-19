using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Core.Abstractions;

public interface IApiKeyService
{
    Task<IReadOnlyList<ApiKeyDto>> ListAsync(CancellationToken ct = default);
    Task<CreatedApiKey> CreateAsync(CreateApiKeyRequest request, CancellationToken ct = default);
    Task<bool> RevokeAsync(string id, CancellationToken ct = default);

    /// <summary>Validates a raw key and returns the identity, or null.</summary>
    Task<ApiKeyPrincipal?> ValidateAsync(string rawKey, CancellationToken ct = default);

    /// <summary>Creates the first admin API key only when a preset is configured and no keys exist.
    /// Never returns plaintext; use CLI or a one-time preset from secure configuration.</summary>
    Task<BootstrapStatus> EnsureBootstrapAsync(string? presetKey, CancellationToken ct = default);
}

public interface IAuditService
{
    Task WriteAsync(AuditEntryDto entry, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEntryDto>> QueryAsync(int limit = 200, string? actor = null, CancellationToken ct = default);
}
