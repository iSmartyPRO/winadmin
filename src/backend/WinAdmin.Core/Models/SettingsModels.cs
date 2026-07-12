namespace WinAdmin.Core.Models;

/// <summary>Blocklisted account hidden from event logs.</summary>
public sealed record ExcludedUserDto
{
    public required string Id { get; init; }
    public required string UserName { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

/// <summary>Request to add an account to the blocklist.</summary>
public sealed record AddExcludedUserRequest
{
    public string UserName { get; init; } = "";
}
