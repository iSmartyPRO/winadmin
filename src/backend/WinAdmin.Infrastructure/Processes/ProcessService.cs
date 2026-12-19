using System.Diagnostics;
using System.Runtime.Versioning;
using Microsoft.Extensions.Logging;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Infrastructure.Processes;

/// <summary>Lists processes and terminates them by PID.</summary>
[SupportedOSPlatform("windows")]
public sealed class ProcessService : IProcessService
{
    private readonly ILogger<ProcessService> _logger;

    public ProcessService(ILogger<ProcessService> logger) => _logger = logger;

    public IReadOnlyList<ProcessInfo> GetProcesses()
    {
        var result = new List<ProcessInfo>();
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                string? windowTitle = null;
                bool hasWindow = false;
                try
                {
                    hasWindow = p.MainWindowHandle != IntPtr.Zero;
                    if (hasWindow)
                        windowTitle = p.MainWindowTitle;
                }
                catch { /* some processes do not expose window access */ }

                DateTimeOffset? start = null;
                try { start = p.StartTime; } catch { /* access is denied for system processes */ }

                result.Add(new ProcessInfo
                {
                    Pid = p.Id,
                    Name = p.ProcessName,
                    MainWindowTitle = string.IsNullOrWhiteSpace(windowTitle) ? null : windowTitle,
                    WorkingSetBytes = p.WorkingSet64,
                    ThreadCount = p.Threads.Count,
                    StartTime = start,
                    HasWindow = hasWindow,
                });
            }
            catch (Exception ex)
            {
                _logger.LogTrace(ex, "Skipped process {Pid}", p.Id);
            }
            finally
            {
                p.Dispose();
            }
        }
        return result.OrderByDescending(p => p.WorkingSetBytes).ToList();
    }

    public OperationResult Kill(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            string name = p.ProcessName;
            if (CriticalProcessGuard.IsProtected(name, pid, Environment.ProcessId))
                return OperationResult.Fail($"Process '{name}' (PID {pid}) is protected and cannot be terminated");

            p.Kill(entireProcessTree: true);
            return OperationResult.Ok($"Process {name} (PID {pid}) terminated");
        }
        catch (ArgumentException)
        {
            return OperationResult.Fail($"Process with PID {pid} was not found");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to terminate process {Pid}", pid);
            return OperationResult.Fail($"Failed to terminate process {pid}: {ex.Message}");
        }
    }
}
