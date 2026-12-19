using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Extensions.Logging;

namespace WinAdmin.Infrastructure.Security;

/// <summary>Hardens ACLs on the SQLite database path (Administrators + SYSTEM only).</summary>
[SupportedOSPlatform("windows")]
public static class SqliteAclHardener
{
    public static void RestrictToAdminsAndSystem(string dbPath, ILogger logger)
    {
        try
        {
            if (!OperatingSystem.IsWindows() || string.IsNullOrWhiteSpace(dbPath))
                return;

            var full = Path.GetFullPath(dbPath);
            var dir = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            if (!File.Exists(full))
            {
                // Touch empty file so ACL can be applied before EF creates the DB.
                File.WriteAllBytes(full, []);
            }

            var fileInfo = new FileInfo(full);
            var security = fileInfo.GetAccessControl();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);

            var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
            security.PurgeAccessRules(admins);
            security.PurgeAccessRules(system);

            var rights = FileSystemRights.FullControl;
            security.AddAccessRule(new FileSystemAccessRule(admins, rights, AccessControlType.Allow));
            security.AddAccessRule(new FileSystemAccessRule(system, rights, AccessControlType.Allow));
            fileInfo.SetAccessControl(security);
            logger.LogInformation("Applied restrictive ACL to database file {Path}", full);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not harden ACL on database file {Path}", dbPath);
        }
    }
}
