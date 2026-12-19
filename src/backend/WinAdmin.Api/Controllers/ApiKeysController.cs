using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Controllers;

/// <summary>API key management (requires the admin scope).</summary>
[Authorize(Policy = "scope:" + Scopes.Admin)]
[Route("api/v1/apikeys")]
public sealed class ApiKeysController : WinAdminControllerBase
{
    private readonly IApiKeyService _keys;
    private readonly IAuditService _audit;

    public ApiKeysController(IApiKeyService keys, IAuditService audit)
    {
        _keys = keys;
        _audit = audit;
    }

    /// <summary>List keys (without secrets).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ApiKeyDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiKeyDto>>> List(CancellationToken ct)
        => Ok(await _keys.ListAsync(ct));

    /// <summary>Available scopes for assignment.</summary>
    [HttpGet("scopes")]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<string>> AvailableScopes() => Ok(Scopes.All);

    /// <summary>Create a key. The secret is returned once.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreatedApiKey), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateApiKeyRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(OperationResult.Fail("Provide a key name"));

        try
        {
            var created = await _keys.CreateAsync(request, ct);
            await _audit.WriteAsync(new AuditEntryDto
            {
                Actor = Actor, Action = "apikey.create", Target = created.Key.Id,
                Success = true, Details = $"scopes: {string.Join(',', created.Key.Scopes)}", SourceIp = SourceIp,
            }, ct);
            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(OperationResult.Fail(ex.Message));
        }
    }

    /// <summary>Revoke a key.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(OperationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Revoke(string id, CancellationToken ct)
    {
        bool ok = await _keys.RevokeAsync(id, ct);
        await _audit.WriteAsync(new AuditEntryDto
        {
            Actor = Actor, Action = "apikey.revoke", Target = id, Success = ok, SourceIp = SourceIp,
        }, ct);
        return ok ? Ok(OperationResult.Ok("Key revoked")) : NotFound();
    }
}
