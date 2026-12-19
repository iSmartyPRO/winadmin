namespace WinAdmin.Core.Models;

/// <summary>Restart or shutdown request.</summary>
public sealed record PowerRequest
{
    /// <summary>Delay before the action, in seconds (default 30; allowed range 15–600).</summary>
    public int DelaySeconds { get; init; } = 30;

    /// <summary>Comment shown to users (for audit).</summary>
    public string? Comment { get; init; }

    /// <summary>Force applications to close without waiting.</summary>
    public bool Force { get; init; }
}

/// <summary>Management action result.</summary>
public sealed record OperationResult
{
    public bool Success { get; init; }
    public required string Message { get; init; }

    public static OperationResult Ok(string message) => new() { Success = true, Message = message };
    public static OperationResult Fail(string message) => new() { Success = false, Message = message };
}
