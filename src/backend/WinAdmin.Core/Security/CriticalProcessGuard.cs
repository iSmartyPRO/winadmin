namespace WinAdmin.Core.Security;

/// <summary>Blocks termination of critical OS / security / self processes.</summary>
public static class CriticalProcessGuard
{
    private static readonly HashSet<string> DeniedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "System",
        "Registry",
        "smss",
        "csrss",
        "wininit",
        "winlogon",
        "services",
        "lsass",
        "svchost",
        "LsaIso",
        "Memory Compression",
        "Secure System",
        "WinAdmin",
        "MsMpEng",
        "NisSrv",
        "SecurityHealthService",
        "Sense",
        "SentinelAgent",
        "CylanceSvc",
        "CSFalconService",
        "MsSense",
        "SgrmBroker",
        "SearchIndexer",
        "dwm",
        "fontdrvhost",
        "conhost",
    };

    public static bool IsProtected(string? processName, int pid, int currentProcessId)
    {
        if (pid <= 0 || pid == currentProcessId)
            return true;
        if (string.IsNullOrWhiteSpace(processName))
            return false;
        var name = processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? processName[..^4]
            : processName;
        return DeniedNames.Contains(name);
    }
}
