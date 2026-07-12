using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Controllers;

/// <summary>Printers and print queue management.</summary>
public sealed class PrintersController : WinAdminControllerBase
{
    private readonly IPrinterService _printers;
    private readonly IAuditService _audit;

    public PrintersController(IPrinterService printers, IAuditService audit)
    {
        _printers = printers;
        _audit = audit;
    }

    /// <summary>List printers with status and job count.</summary>
    [HttpGet]
    [Authorize(Policy = "scope:" + Scopes.PrintersRead)]
    [ProducesResponseType(typeof(IReadOnlyList<PrinterInfo>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<PrinterInfo>> Get() => Ok(_printers.GetPrinters());

    /// <summary>Manage a printer: pause, resume, or purge (clear the queue).</summary>
    [HttpPost("{name}/{action}")]
    [Authorize(Policy = "scope:" + Scopes.PrintersManage)]
    [ProducesResponseType(typeof(OperationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationResult), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Control(string name, string action)
    {
        if (!Enum.TryParse<PrinterAction>(action, ignoreCase: true, out var parsed))
            return BadRequest(OperationResult.Fail($"Unknown action '{action}'. Allowed: pause, resume, purge"));

        var result = _printers.Control(name, parsed);
        return await AuditedAsync(_audit, $"printer.{parsed.ToString().ToLowerInvariant()}", name, result);
    }
}
