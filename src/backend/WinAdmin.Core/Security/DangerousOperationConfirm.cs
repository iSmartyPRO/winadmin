namespace WinAdmin.Core.Security;

/// <summary>Dangerous operations require explicit confirmation header.</summary>
public static class DangerousOperationConfirm
{
    public const string HeaderName = "X-WinAdmin-Confirm";
    public const string ExpectedValue = "yes";

    public static bool IsConfirmed(string? headerValue)
        => string.Equals(headerValue?.Trim(), ExpectedValue, StringComparison.OrdinalIgnoreCase);
}
