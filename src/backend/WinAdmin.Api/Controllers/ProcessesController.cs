using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Controllers;

/// <summary>Processes and running applications.</summary>
public sealed class ProcessesController : WinAdminControllerBase
{
    private readonly IProcessService _processes;
    private readonly IAuditService _audit;

    public ProcessesController(IProcessService processes, IAuditService audit)
    {
        _processes = processes;
        _audit = audit;
    }

    /// <summary>List processes (PID, name, memory, window).</summary>
    [HttpGet]
    [Authorize(Policy = "scope:" + Scopes.ProcessesRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ProcessInfo>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<ProcessInfo>> Get() => Ok(_processes.GetProcesses());

    /// <summary>Terminate a process by PID.</summary>
    [HttpDelete("{pid:int}")]
    [Authorize(Policy = "scope:" + Scopes.ProcessesManage)]
    [ProducesResponseType(typeof(OperationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationResult), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Kill(int pid)
    {
        var result = _processes.Kill(pid);
        return await AuditedAsync(_audit, "process.kill", pid.ToString(), result);
    }
}
