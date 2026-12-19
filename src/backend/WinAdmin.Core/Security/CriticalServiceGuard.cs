using WinAdmin.Core.Models;

namespace WinAdmin.Core.Security;

/// <summary>Blocks stop/restart of security, logging, and WinAdmin services. Start remains allowed.</summary>
public static class CriticalServiceGuard
{
    private static readonly HashSet<string> DeniedStopRestart = new(StringComparer.OrdinalIgnoreCase)
    {
        "WinDefend",
        "Sense",
        "WdNisSvc",
        "WdNisDrv",
        "mpssvc",
        "BFE",
        "EventLog",
        "WinAdmin",
        "SecurityHealthService",
        "wscsvc",
        "SepMasterService",
        "CylanceSvc",
        "CSFalconService",
        "SentinelAgent",
        "WinRM",
        "TermService",
        "Schedule",
        "VaultSvc",
        "SamSs",
        "CryptSvc",
        "RpcSs",
        "DcomLaunch",
    };

    public static bool IsStopOrRestartBlocked(string? serviceName, ServiceAction action)
    {
        if (action is not (ServiceAction.Stop or ServiceAction.Restart))
            return false;
        if (string.IsNullOrWhiteSpace(serviceName))
            return false;
        return DeniedStopRestart.Contains(serviceName.Trim());
    }
}
