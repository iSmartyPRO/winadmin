namespace WinAdmin.Core.Security;

/// <summary>Account lockout after repeated failed logins.</summary>
public static class LoginLockout
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
}
