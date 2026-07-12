namespace WinAdmin.Core.Models;

/// <summary>Running process or application.</summary>
public sealed record ProcessInfo
{
    public int Pid { get; init; }
    public required string Name { get; init; }
    public string? MainWindowTitle { get; init; }
    public long WorkingSetBytes { get; init; }
    public int ThreadCount { get; init; }
    public DateTimeOffset? StartTime { get; init; }

    /// <summary>true if the process has a visible main window (application).</summary>
    public bool HasWindow { get; init; }
}
