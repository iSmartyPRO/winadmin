using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;

namespace WinAdmin.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private const string RefreshCookie = "wa_refresh";
    private readonly IUserService _users;
    private readonly ITokenService _tokens;
    private readonly IAuditService _audit;

    public AuthController(IUserService users, ITokenService tokens, IAuditService audit)
    {
        _users = users;
        _tokens = tokens;
        _audit = audit;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var sourceIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _users.AuthenticateAsync(request.Login, request.Password, request.TotpCode, ct);

        if (result.Failure != LoginFailureReason.None || result.Principal is null)
        {
            await _audit.WriteAsync(new AuditEntryDto
            {
                Actor = request.Login?.Trim() ?? "unknown",
                Action = "auth.login",
                Target = request.Login,
                Success = false,
                Details = result.Failure.ToString(),
                SourceIp = sourceIp,
            }, ct);

            return result.Failure switch
            {
                LoginFailureReason.MfaRequired => Unauthorized(new { message = result.Message, code = "mfa_required" }),
                LoginFailureReason.MfaInvalid => Unauthorized(new { message = result.Message, code = "mfa_invalid" }),
                LoginFailureReason.MfaEnrollmentRequired => Unauthorized(new { message = result.Message, code = "mfa_enrollment_required" }),
                LoginFailureReason.LockedOut => Unauthorized(new { message = result.Message, code = "locked_out" }),
                _ => Unauthorized(new { message = result.Message ?? "Invalid login or password" }),
            };
        }

        var principal = result.Principal;
        var accessToken = _tokens.GenerateAccessToken(principal);
        var refreshRaw = await _tokens.CreateRefreshTokenAsync(principal.Id, ct);
        SetRefreshCookie(refreshRaw);
        await _audit.WriteAsync(new AuditEntryDto
        {
            Actor = principal.Login,
            Action = "auth.login",
            Target = principal.Login,
            Success = true,
            SourceIp = sourceIp,
        }, ct);
        return Ok(new TokenResponse { AccessToken = accessToken, ExpiresIn = 3600 });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var raw = Request.Cookies[RefreshCookie];
        if (string.IsNullOrWhiteSpace(raw))
            return Unauthorized(new { message = "Refresh token is missing" });

        var principal = await _tokens.ValidateRefreshTokenAsync(raw, ct);
        if (principal is null)
        {
            ClearRefreshCookie();
            return Unauthorized(new { message = "Refresh token is invalid or expired" });
        }

        await _tokens.RevokeRefreshTokenAsync(raw, ct);
        var refreshRaw = await _tokens.CreateRefreshTokenAsync(principal.Id, ct);
        SetRefreshCookie(refreshRaw);
        var accessToken = _tokens.GenerateAccessToken(principal);
        return Ok(new TokenResponse { AccessToken = accessToken, ExpiresIn = 3600 });
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var raw = Request.Cookies[RefreshCookie];
        if (!string.IsNullOrWhiteSpace(raw))
            await _tokens.RevokeRefreshTokenAsync(raw, ct);
        ClearRefreshCookie();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult Me() => Ok(new
    {
        login = User.Identity?.Name,
        scopes = User.Claims.Where(c => c.Type == "scope").Select(c => c.Value).ToArray(),
    });

    private void SetRefreshCookie(string raw) =>
        Response.Cookies.Append(RefreshCookie, raw, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = !HttpContext.RequestServices
                .GetRequiredService<IWebHostEnvironment>().IsDevelopment(),
            MaxAge = TimeSpan.FromDays(30),
        });

    private void ClearRefreshCookie() =>
        Response.Cookies.Delete(RefreshCookie);
}
