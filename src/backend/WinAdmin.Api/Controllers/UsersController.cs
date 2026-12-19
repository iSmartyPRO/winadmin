using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Controllers;

/// <summary>User management (requires the admin scope).</summary>
[Authorize(Policy = "scope:" + Scopes.Admin)]
[Route("api/v1/users")]
public sealed class UsersController : WinAdminControllerBase
{
    private readonly IUserService _users;
    private readonly IAuditService _audit;

    public UsersController(IUserService users, IAuditService audit)
    {
        _users = users;
        _audit = audit;
    }

    /// <summary>List users.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> List(CancellationToken ct)
        => Ok(await _users.ListAsync(ct));

    /// <summary>Create a user.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        try
        {
            var dto = await _users.CreateAsync(request, ct);
            await _audit.WriteAsync(new AuditEntryDto
            {
                Actor = Actor,
                Action = "user.create",
                Target = dto.Login,
                Success = true,
                Details = $"scopes: {string.Join(',', dto.Scopes)}",
                SourceIp = SourceIp,
            }, ct);
            return CreatedAtAction(nameof(List), new { }, dto);
        }
        catch (PasswordTooWeakException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE") || ex.Message.Contains("unique"))
        {
            return Conflict(new { message = $"User '{request.Login}' already exists" });
        }
    }

    /// <summary>Update scopes.</summary>
    [HttpPut("{id}/scopes")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateScopes(string id, [FromBody] UpdateScopesRequest request, CancellationToken ct)
    {
        bool ok = await _users.UpdateScopesAsync(id, request.Scopes, ct);
        await _audit.WriteAsync(new AuditEntryDto
        {
            Actor = Actor,
            Action = "user.scopes",
            Target = id,
            Success = ok,
            Details = $"scopes: {string.Join(',', request.Scopes)}",
            SourceIp = SourceIp,
        }, ct);
        return ok ? NoContent() : NotFound();
    }

    /// <summary>Change the password.</summary>
    [HttpPut("{id}/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangePassword(string id, [FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        try
        {
            bool ok = await _users.ChangePasswordAsync(id, request.NewPassword, ct);
            await _audit.WriteAsync(new AuditEntryDto
            {
                Actor = Actor,
                Action = "user.password",
                Target = id,
                Success = ok,
                SourceIp = SourceIp,
            }, ct);
            return ok ? NoContent() : NotFound();
        }
        catch (PasswordTooWeakException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Activate or deactivate.</summary>
    [HttpPut("{id}/active")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetActive(string id, [FromBody] SetActiveRequest request, CancellationToken ct)
    {
        bool ok = await _users.SetActiveAsync(id, request.IsActive, ct);
        await _audit.WriteAsync(new AuditEntryDto
        {
            Actor = Actor,
            Action = request.IsActive ? "user.activate" : "user.deactivate",
            Target = id,
            Success = ok,
            SourceIp = SourceIp,
        }, ct);
        return ok ? NoContent() : NotFound();
    }

    /// <summary>Delete a user.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        bool ok = await _users.DeleteAsync(id, ct);
        await _audit.WriteAsync(new AuditEntryDto
        {
            Actor = Actor,
            Action = "user.delete",
            Target = id,
            Success = ok,
            SourceIp = SourceIp,
        }, ct);
        return ok ? NoContent() : NotFound();
    }

    /// <summary>Begin TOTP setup (returns shared key). Confirm with enable endpoint.</summary>
    [HttpPost("{id}/mfa/setup")]
    [ProducesResponseType(typeof(MfaSetupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BeginMfaSetup(string id, CancellationToken ct)
    {
        try
        {
            var setup = await _users.BeginTotpSetupAsync(id, ct);
            await _audit.WriteAsync(new AuditEntryDto
            {
                Actor = Actor, Action = "user.mfa.setup", Target = id, Success = true, SourceIp = SourceIp,
            }, ct);
            return Ok(setup);
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
    }

    /// <summary>Enable TOTP after verifying a code from the authenticator app.</summary>
    [HttpPost("{id}/mfa/enable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> EnableMfa(string id, [FromBody] MfaEnableRequest request, CancellationToken ct)
    {
        bool ok = await _users.EnableTotpAsync(id, request.Code, ct);
        await _audit.WriteAsync(new AuditEntryDto
        {
            Actor = Actor, Action = "user.mfa.enable", Target = id, Success = ok, SourceIp = SourceIp,
        }, ct);
        return ok ? NoContent() : BadRequest(new { message = "Invalid TOTP code or setup not started" });
    }

    /// <summary>Disable TOTP for a user.</summary>
    [HttpPost("{id}/mfa/disable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DisableMfa(string id, CancellationToken ct)
    {
        bool ok = await _users.DisableTotpAsync(id, ct);
        await _audit.WriteAsync(new AuditEntryDto
        {
            Actor = Actor, Action = "user.mfa.disable", Target = id, Success = ok, SourceIp = SourceIp,
        }, ct);
        return ok ? NoContent() : NotFound();
    }
}
