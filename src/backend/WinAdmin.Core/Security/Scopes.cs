namespace WinAdmin.Core.Security;

/// <summary>
/// Granular access rights (scopes) assigned to API keys.
/// *.read reads information, *.manage performs management actions.
/// </summary>
public static class Scopes
{
    public const string SystemRead = "system.read";
    public const string DisksRead = "disks.read";
    public const string ServicesRead = "services.read";
    public const string ServicesManage = "services.manage";
    public const string ProcessesRead = "processes.read";
    public const string ProcessesManage = "processes.manage";
    public const string PrintersRead = "printers.read";
    public const string PrintersManage = "printers.manage";
    public const string PowerManage = "power.manage";
    public const string EventLogsRead = "eventlogs.read";
    public const string SoftwareRead = "software.read";
    public const string SoftwareManage = "software.manage";

    /// <summary>Manage API keys, panel users, and audit (does not grant operational scopes).</summary>
    public const string Admin = "admin";

    /// <summary>Full list of known scopes (for validation and UI).</summary>
    public static readonly IReadOnlyList<string> All = new[]
    {
        SystemRead, DisksRead,
        ServicesRead, ServicesManage,
        ProcessesRead, ProcessesManage,
        PrintersRead, PrintersManage,
        PowerManage, EventLogsRead, SoftwareRead, SoftwareManage, Admin,
    };

    public static bool IsValid(string scope) => All.Contains(scope);
}
