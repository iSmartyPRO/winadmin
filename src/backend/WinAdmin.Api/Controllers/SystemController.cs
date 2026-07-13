using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WinAdmin.Api.Auth;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Controllers;

/// <summary>Machine technical information and live metrics.</summary>
public sealed class SystemController : WinAdminControllerBase
{
    private readonly ISystemInfoService _system;

    public SystemController(ISystemInfoService system) => _system = system;

    /// <summary>Summary information: OS, CPU, RAM, BIOS, network, uptime.</summary>
    [HttpGet]
    [Authorize(Policy = "scope:" + Scopes.SystemRead)]
    [ProducesResponseType(typeof(SystemInfo), StatusCodes.Status200OK)]
    public ActionResult<SystemInfo> Get() => Ok(_system.GetSystemInfo());

    /// <summary>Instant metrics: CPU load, memory, network.</summary>
    [HttpGet("metrics")]
    [Authorize(Policy = "scope:" + Scopes.SystemRead)]
    [ProducesResponseType(typeof(SystemMetrics), StatusCodes.Status200OK)]
    public ActionResult<SystemMetrics> Metrics() => Ok(_system.GetMetrics());
}
