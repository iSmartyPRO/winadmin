namespace WinAdmin.Core.Models;

/// <summary>API key representation for the UI (without the secret).</summary>
public sealed record ApiKeyDto
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public IReadOnlyList<string> Scopes { get; init; } = [];
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public DateTimeOffset? LastUsedAt { get; init; }
    public bool IsRevoked { get; init; }

    /// <summary>Last 4 key characters, for identification in lists.</summary>
    public string? Hint { get; init; }

    /// <summary>Optional CIDR/IP allowlist (empty = any).</summary>
    public IReadOnlyList<string> AllowedCidrs { get; init; } = [];
}

/// <summary>Newly created key; the raw secret is shown once.</summary>
public sealed record CreatedApiKey
{
    public required ApiKeyDto Key { get; init; }
    public required string PlaintextKey { get; init; }
}

/// <summary>Key validation result: identity for authorization.</summary>
public sealed record ApiKeyPrincipal
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public IReadOnlyList<string> Scopes { get; init; } = [];
    public string? AllowedCidrs { get; init; }
}

/// <summary>Request to create a key.</summary>
public sealed record CreateApiKeyRequest
{
    public required string Name { get; init; }
    public List<string> Scopes { get; init; } = [];
    public DateTimeOffset? ExpiresAt { get; init; }
    public List<string>? AllowedCidrs { get; init; }
}

/// <summary>Audit log entry.</summary>
public sealed record AuditEntryDto
{
    public long Id { get; init; }
    public DateTimeOffset Timestamp { get; init; }
    public required string Actor { get; init; }
    public required string Action { get; init; }
    public string? Target { get; init; }
    public bool Success { get; init; }
    public string? Details { get; init; }
    public string? SourceIp { get; init; }
}
