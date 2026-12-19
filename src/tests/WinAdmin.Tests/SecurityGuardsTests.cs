using System.Net;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;
using WinAdmin.Infrastructure.Software;

namespace WinAdmin.Tests;

public sealed class SecurityGuardsTests
{
    [Theory]
    [InlineData("lsass", 100, 1, true)]
    [InlineData("WinAdmin", 100, 1, true)]
    [InlineData("csrss.exe", 100, 1, true)]
    [InlineData("notepad", 100, 1, false)]
    [InlineData("notepad", 42, 42, true)]
    public void CriticalProcessGuard_Protects(string name, int pid, int selfPid, bool expected)
        => Assert.Equal(expected, CriticalProcessGuard.IsProtected(name, pid, selfPid));

    [Theory]
    [InlineData("WinDefend", ServiceAction.Stop, true)]
    [InlineData("WinDefend", ServiceAction.Start, false)]
    [InlineData("EventLog", ServiceAction.Restart, true)]
    [InlineData("SamSs", ServiceAction.Stop, true)]
    [InlineData("Spooler", ServiceAction.Stop, false)]
    public void CriticalServiceGuard_BlocksStopRestart(string name, ServiceAction action, bool expected)
        => Assert.Equal(expected, CriticalServiceGuard.IsStopOrRestartBlocked(name, action));

    [Theory]
    [InlineData(14, false)]
    [InlineData(15, true)]
    [InlineData(600, true)]
    [InlineData(601, false)]
    [InlineData(0, false)]
    public void PowerRequestLimits_Delay(int delay, bool ok)
        => Assert.Equal(ok, PowerRequestLimits.ValidateDelay(delay) is null);

    [Fact]
    public void PasswordPolicy_RequiresComplexity()
    {
        Assert.Throws<PasswordTooWeakException>(() => PasswordPolicy.Validate("short"));
        Assert.Throws<PasswordTooWeakException>(() => PasswordPolicy.Validate("long-enough-12"));
        Assert.Throws<PasswordTooWeakException>(() => PasswordPolicy.Validate("alllowercase1"));
        PasswordPolicy.Validate("LongEnough1x");
    }

    [Fact]
    public void EnsureAllowedUninstall_AllowsMsiexecAndWusaOnly()
    {
        SoftwareAppHelpers.EnsureAllowedUninstall("msiexec.exe", "/x {AAA} /qn");
        SoftwareAppHelpers.EnsureAllowedUninstall(@"C:\Windows\System32\msiexec.exe", "/x {AAA}");
        SoftwareAppHelpers.EnsureAllowedUninstall("wusa.exe", "/uninstall /kb:123 /quiet");
    }

    [Fact]
    public void EnsureAllowedUninstall_RejectsArbitraryExe()
    {
        Assert.Throws<SoftwareActionNotAllowedException>(() =>
            SoftwareAppHelpers.EnsureAllowedUninstall(@"C:\Program Files\App\uninstall.exe", "/S"));
        Assert.Throws<SoftwareActionNotAllowedException>(() =>
            SoftwareAppHelpers.EnsureAllowedUninstall("cmd.exe", "/c whoami"));
    }

    [Fact]
    public void IsAllowedUninstallCommand_DetectsMsiexec()
    {
        Assert.True(SoftwareAppHelpers.IsAllowedUninstallCommand("msiexec.exe /x {GUID} /qn"));
        Assert.False(SoftwareAppHelpers.IsAllowedUninstallCommand(@"C:\Apps\setup.exe /S"));
    }

    [Theory]
    [InlineData(null, "10.0.0.1", true)]
    [InlineData("", "10.0.0.1", true)]
    [InlineData("10.0.0.1", "10.0.0.1", true)]
    [InlineData("10.0.0.1", "10.0.0.2", false)]
    [InlineData("10.0.0.0/24", "10.0.0.50", true)]
    [InlineData("10.0.0.0/24", "10.0.1.50", false)]
    public void IpAllowlist_Matches(string? list, string ip, bool expected)
        => Assert.Equal(expected, IpAllowlist.IsAllowed(list, IPAddress.Parse(ip)));

    [Fact]
    public void EnsureAllowedUninstall_RejectsMsiexecOutsideSystem32()
    {
        Assert.Throws<SoftwareActionNotAllowedException>(() =>
            SoftwareAppHelpers.EnsureAllowedUninstall(@"C:\Temp\msiexec.exe", "/x {AAA}"));
    }

    [Fact]
    public void DangerousOperationConfirm_RequiresYes()
    {
        Assert.True(DangerousOperationConfirm.IsConfirmed("yes"));
        Assert.True(DangerousOperationConfirm.IsConfirmed("YES"));
        Assert.False(DangerousOperationConfirm.IsConfirmed("true"));
        Assert.False(DangerousOperationConfirm.IsConfirmed(null));
    }
}
