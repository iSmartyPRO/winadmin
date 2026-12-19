using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Controllers;

/// <summary>Power management: restart, shutdown, cancel.</summary>
[Authorize(Policy = "scope:" + Scopes.PowerManage)]
public sealed class PowerController : WinAdminControllerBase
{
    private readonly IPowerService _power;
    private readonly IAuditService _audit;

    public PowerController(IPowerService power, IAuditService audit)
    {
        _power = power;
        _audit = audit;
    }

    /// <summary>Schedule a restart. Requires header X-WinAdmin-Confirm: yes</summary>
    [HttpPost("reboot")]
    [ProducesResponseType(typeof(OperationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Reboot([FromBody] PowerRequest? request)
    {
        if (!DangerousOperationConfirm.IsConfirmed(Request.Headers[DangerousOperationConfirm.HeaderName]))
            return BadRequest(new { message = $"Header {DangerousOperationConfirm.HeaderName}: {DangerousOperationConfirm.ExpectedValue} is required." });

        var result = _power.Reboot(request ?? new PowerRequest());
        return await AuditedAsync(_audit, "power.reboot", Environment.MachineName, result);
    }

    /// <summary>Schedule a shutdown. Requires header X-WinAdmin-Confirm: yes</summary>
    [HttpPost("shutdown")]
    [ProducesResponseType(typeof(OperationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Shutdown([FromBody] PowerRequest? request)
    {
        if (!DangerousOperationConfirm.IsConfirmed(Request.Headers[DangerousOperationConfirm.HeaderName]))
            return BadRequest(new { message = $"Header {DangerousOperationConfirm.HeaderName}: {DangerousOperationConfirm.ExpectedValue} is required." });

        var result = _power.Shutdown(request ?? new PowerRequest());
        return await AuditedAsync(_audit, "power.shutdown", Environment.MachineName, result);
    }

    /// <summary>Cancel the scheduled power action.</summary>
    [HttpPost("cancel")]
    [ProducesResponseType(typeof(OperationResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel()
    {
        var result = _power.CancelPending();
        return await AuditedAsync(_audit, "power.cancel", Environment.MachineName, result);
    }
}
