using WinAdmin.Core.Models;

namespace WinAdmin.Core.Abstractions;

public interface IApiKeyService
{
    Task<IReadOnlyList<ApiKeyDto>> ListAsync(CancellationToken ct = default);
    Task<CreatedApiKey> CreateAsync(CreateApiKeyRequest request, CancellationToken ct = default);
    Task<bool> RevokeAsync(string id, CancellationToken ct = default);

    /// <summary>Validates a raw key and returns the identity, or null.</summary>
    Task<ApiKeyPrincipal?> ValidateAsync(string rawKey, CancellationToken ct = default);

    /// <summary>Creates the bootstrap admin key on first run if no keys exist.
    /// Returns the raw key if it was created.</summary>
    Task<string?> EnsureBootstrapAsync(string? presetKey, CancellationToken ct = default);
}

public interface IAuditService
{
    Task WriteAsync(AuditEntryDto entry, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEntryDto>> QueryAsync(int limit = 200, string? actor = null, CancellationToken ct = default);
}
