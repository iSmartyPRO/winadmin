namespace WinAdmin.Core.Models;

/// <summary>Printer and queue status.</summary>
public sealed record PrinterInfo
{
    public required string Name { get; init; }
    public string? PortName { get; init; }
    public string? DriverName { get; init; }
    public string? Location { get; init; }
    public bool IsDefault { get; init; }
    public bool IsShared { get; init; }
    public bool WorkOffline { get; init; }

    /// <summary>Idle, Printing, Paused, Error, …</summary>
    public string Status { get; init; } = "Unknown";

    /// <summary>Number of queued jobs.</summary>
    public int QueuedJobs { get; init; }
}

/// <summary>Printer action.</summary>
public enum PrinterAction
{
    Pause,
    Resume,
    Purge,
}
