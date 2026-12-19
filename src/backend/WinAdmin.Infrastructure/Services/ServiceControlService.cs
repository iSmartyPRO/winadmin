using System.Management;
using System.Runtime.Versioning;
using System.ServiceProcess;
using Microsoft.Extensions.Logging;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Infrastructure.Services;

/// <summary>
/// Reads services through WMI (Win32_Service) and manages them through ServiceController.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class ServiceControlService : IServiceControlService
{
    private static readonly TimeSpan ActionTimeout = TimeSpan.FromSeconds(30);
    private readonly ILogger<ServiceControlService> _logger;

    public ServiceControlService(ILogger<ServiceControlService> logger) => _logger = logger;

    public IReadOnlyList<ServiceInfo> GetServices()
    {
        var result = new List<ServiceInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, DisplayName, State, StartMode, StartName, AcceptStop, AcceptPause FROM Win32_Service");

            foreach (ManagementObject svc in searcher.Get().Cast<ManagementObject>())
            {
                result.Add(new ServiceInfo
                {
                    Name = svc["Name"]?.ToString() ?? "",
                    DisplayName = svc["DisplayName"]?.ToString() ?? svc["Name"]?.ToString() ?? "",
                    Status = svc["State"]?.ToString() ?? "Unknown",
                    StartType = svc["StartMode"]?.ToString() ?? "Unknown",
                    CanStop = svc["AcceptStop"] as bool? ?? false,
                    CanPauseAndContinue = svc["AcceptPause"] as bool? ?? false,
                    Account = svc["StartName"]?.ToString(),
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list services");
        }
        return result.OrderBy(s => s.DisplayName).ToList();
    }

    public OperationResult Control(string serviceName, ServiceAction action)
    {
        if (CriticalServiceGuard.IsStopOrRestartBlocked(serviceName, action))
            return OperationResult.Fail($"Service '{serviceName}' is protected; stop/restart is not allowed");

        try
        {
            using var sc = new ServiceController(serviceName);
            switch (action)
            {
                case ServiceAction.Start:
                    if (sc.Status is ServiceControllerStatus.Running)
                        return OperationResult.Ok($"Service '{serviceName}' is already running");
                    sc.Start();
                    sc.WaitForStatus(ServiceControllerStatus.Running, ActionTimeout);
                    return OperationResult.Ok($"Service '{serviceName}' started");

                case ServiceAction.Stop:
                    if (sc.Status is ServiceControllerStatus.Stopped)
                        return OperationResult.Ok($"Service '{serviceName}' is already stopped");
                    if (!sc.CanStop)
                        return OperationResult.Fail($"Service '{serviceName}' does not accept stop");
                    sc.Stop();
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, ActionTimeout);
                    return OperationResult.Ok($"Service '{serviceName}' stopped");

                case ServiceAction.Restart:
                    if (sc.Status is not ServiceControllerStatus.Stopped)
                    {
                        sc.Stop();
                        sc.WaitForStatus(ServiceControllerStatus.Stopped, ActionTimeout);
                    }
                    sc.Start();
                    sc.WaitForStatus(ServiceControllerStatus.Running, ActionTimeout);
                    return OperationResult.Ok($"Service '{serviceName}' restarted");

                default:
                    return OperationResult.Fail("Unknown action");
            }
        }
        catch (System.ServiceProcess.TimeoutException)
        {
            return OperationResult.Fail($"Timed out waiting for service '{serviceName}' status to change");
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Service management failed for {Service}", serviceName);
            return OperationResult.Fail($"Failed to execute action: {ex.Message}");
        }
    }
}
