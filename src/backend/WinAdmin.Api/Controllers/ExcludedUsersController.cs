using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Controllers;

/// <summary>
/// Settings: a blocklist of accounts hidden from event logs
/// (requires the admin scope).
/// </summary>
[Authorize(Policy = "scope:" + Scopes.Admin)]
[Route("api/v1/settings/excluded-users")]
public sealed class ExcludedUsersController : WinAdminControllerBase
{
    private readonly IExcludedUserService _excluded;

    public ExcludedUsersController(IExcludedUserService excluded) => _excluded = excluded;

    /// <summary>List excluded accounts.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ExcludedUserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExcludedUserDto>>> List(CancellationToken ct)
        => Ok(await _excluded.ListAsync(ct));

    /// <summary>Add an account to the blocklist.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ExcludedUserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Add([FromBody] AddExcludedUserRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.UserName))
            return BadRequest(new { message = "Provide an account name." });

        try
        {
            var dto = await _excluded.AddAsync(request.UserName, ct);
            return CreatedAtAction(nameof(List), new { }, dto);
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE") || ex.Message.Contains("unique"))
        {
            return Conflict(new { message = $"'{request.UserName.Trim()}' is already in the exclusion list." });
        }
    }

    /// <summary>Remove an account from the blocklist.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remove(string id, CancellationToken ct)
        => await _excluded.RemoveAsync(id, ct) ? NoContent() : NotFound();
}
