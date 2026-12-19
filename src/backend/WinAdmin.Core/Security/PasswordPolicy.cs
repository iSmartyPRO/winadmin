namespace WinAdmin.Core.Security;

/// <summary>Server-side password strength rules for panel users.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 12;

    public static void Validate(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinLength)
            throw new PasswordTooWeakException($"Password must be at least {MinLength} characters.");

        bool hasUpper = false, hasLower = false, hasDigit = false;
        foreach (var c in password)
        {
            if (char.IsUpper(c)) hasUpper = true;
            else if (char.IsLower(c)) hasLower = true;
            else if (char.IsDigit(c)) hasDigit = true;
        }

        if (!hasUpper || !hasLower || !hasDigit)
            throw new PasswordTooWeakException(
                "Password must include upper-case, lower-case, and digit characters.");
    }
}

public sealed class PasswordTooWeakException : Exception
{
    public PasswordTooWeakException(string message) : base(message) { }
}
