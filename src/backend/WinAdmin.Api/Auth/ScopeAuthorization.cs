using Microsoft.AspNetCore.Authorization;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Auth;

/// <summary>Requirement for a specific scope.</summary>
public sealed class ScopeRequirement : IAuthorizationRequirement
{
    public string Scope { get; }
    public ScopeRequirement(string scope) => Scope = scope;
}

/// <summary>Requires the exact scope claim. The admin scope no longer bypasses others.</summary>
public sealed class ScopeAuthorizationHandler : AuthorizationHandler<ScopeRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ScopeRequirement requirement)
    {
        if (context.User.HasClaim(ApiKeyDefaults.ScopeClaimType, requirement.Scope))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}

public static class ScopePolicy
{
    /// <summary>Policy name for a scope, for example "scope:power.manage".</summary>
    public static string Name(string scope) => $"scope:{scope}";
}
