namespace WinAdmin.Core.Security;

/// <summary>Bounds for scheduled reboot/shutdown delay.</summary>
public static class PowerRequestLimits
{
    public const int MinDelaySeconds = 15;
    public const int MaxDelaySeconds = 600;

    /// <summary>Returns null when valid; otherwise an error message.</summary>
    public static string? ValidateDelay(int delaySeconds)
    {
        if (delaySeconds < MinDelaySeconds || delaySeconds > MaxDelaySeconds)
            return $"DelaySeconds must be between {MinDelaySeconds} and {MaxDelaySeconds}.";
        return null;
    }
}
