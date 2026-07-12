using Microsoft.AspNetCore.Authorization;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Auth;

/// <summary>Requirement for a specific scope (or the "admin" scope).</summary>
public sealed class ScopeRequirement : IAuthorizationRequirement
{
    public string Scope { get; }
    public ScopeRequirement(string scope) => Scope = scope;
}

/// <summary>Verifies that the key has the required scope; "admin" is accepted everywhere.</summary>
public sealed class ScopeAuthorizationHandler : AuthorizationHandler<ScopeRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ScopeRequirement requirement)
    {
        bool hasScope = context.User.HasClaim(ApiKeyDefaults.ScopeClaimType, requirement.Scope)
                        || context.User.HasClaim(ApiKeyDefaults.ScopeClaimType, Scopes.Admin);
        if (hasScope)
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}

public static class ScopePolicy
{
    /// <summary>Policy name for a scope, for example "scope:power.manage".</summary>
    public static string Name(string scope) => $"scope:{scope}";
}
