using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;

namespace WinAdmin.Api.Controllers;

/// <summary>Base controller: route prefix, actor, and audit logging.</summary>
[ApiController]
[Authorize]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public abstract class WinAdminControllerBase : ControllerBase
{
    protected string Actor => User.Identity?.Name ?? "unknown";
    protected string? SourceIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>Records a management action in the audit log and returns the result as an HTTP response.</summary>
    protected async Task<IActionResult> AuditedAsync(IAuditService audit, string action, string? target, OperationResult result)
    {
        await audit.WriteAsync(new AuditEntryDto
        {
            Actor = Actor,
            Action = action,
            Target = target,
            Success = result.Success,
            Details = result.Message,
            SourceIp = SourceIp,
        });
        return result.Success ? Ok(result) : StatusCode(StatusCodes.Status409Conflict, result);
    }
}
