namespace WinAdmin.Core.Models;

/// <summary>Windows event log entry formatted for display.</summary>
public sealed record EventLogEntryDto
{
    public long Id { get; init; }
    public DateTime TimeCreated { get; init; }
    public required string LogName { get; init; }
    public string? ProviderName { get; init; }
    public int EventId { get; init; }
    public string? Level { get; init; }
    public string? LevelDisplayName { get; init; }
    public string? User { get; init; }
    public string? Message { get; init; }
    public string? MachineName { get; init; }

    /// <summary>
    /// Logon source IP address (IpAddress field in EventData for events such as 4624/4625).
    /// null for events without a network source or local logon ("-").
    /// </summary>
    public string? IpAddress { get; init; }
}

/// <summary>Event log query parameters.</summary>
public sealed record EventLogQueryRequest
{
    public required string LogName { get; init; }
    public DateTime StartTime { get; init; }
    public DateTime EndTime { get; init; }
    public int MaxRecords { get; init; } = 200;
    public IReadOnlyList<int>? EventIds { get; init; }
    public IReadOnlyList<string>? Levels { get; init; }
    public string? Keyword { get; init; }
    public string? User { get; init; }
    public bool ExcludeSystemAccounts { get; init; }

    /// <summary>
    /// Logon types (LogonType) to exclude from results. For example, service (5) and network (3)
    /// logons under the SYSTEM account create constant background noise in the Security log.
    /// Records without a LogonType field (such as 4672 or account changes) are not affected.
    /// </summary>
    public IReadOnlyList<int>? ExcludeLogonTypes { get; init; }

    /// <summary>
    /// Account names from the global settings blocklist that are fully hidden from log results
    /// (for example service or technical accounts that do not need monitoring). Comparison is
    /// case-insensitive and checks both the full name and the part after "DOMAIN\".
    /// </summary>
    public IReadOnlyList<string>? ExcludeUserNames { get; init; }
}

/// <summary>Log query result: entries plus a flag indicating truncation by limit or scan.</summary>
public sealed record EventLogQueryResult
{
    public required IReadOnlyList<EventLogEntryDto> Entries { get; init; }
    public bool Truncated { get; init; }
    public int ScannedCount { get; init; }
}

/// <summary>No rights to read the log (usually Security without administrator rights).</summary>
public sealed class EventLogAccessDeniedException : Exception
{
    public EventLogAccessDeniedException(string message) : base(message) { }
}

/// <summary>The requested log does not exist on this machine.</summary>
public sealed class EventLogMissingException : Exception
{
    public EventLogMissingException(string message) : base(message) { }
}
