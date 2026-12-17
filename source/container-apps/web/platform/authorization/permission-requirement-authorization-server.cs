#region Purpose
// ASP.NET AuthorizationHandler for PermissionRequirement via IPermissionEvaluator.
#endregion

#region Design
// Task 182-002: always routes through IPermissionEvaluator — never inspects role claims or
// permission claim bags. PrincipalId comes from IdentitySessionDefaults.PrincipalIdClaimType
// (timewarp:principal_id); AuthenticationType is the scheme passed to the evaluator so
// agent-token expands scopes and human schemes expand roles. Never calls context.Fail —
// unmet requirement stays
// unresolved so another handler could still succeed (ASP.NET multi-handler composition).
// Filename avoids registered function segment "-handler-" (TWA0015 pairs it with -application);
// type remains PermissionRequirementHandler. Scoped DI: depends on scoped IPermissionEvaluator.
// Note: Web.Spa.Program.ConfigureServices is composed into web-server for prerender —
// SPA PolicyRegistration must not overwrite these PermissionRequirement policies with
// RequireClaim (see SPA policy-registration.cs Design).
// Task 409: the caller comes from RequestCallerResolver (not FindFirstValue across merged
// identities), so disagreeing identities meet no requirement. A delegated caller is decided by
// DelegatedPermissionEvaluator (subject's permissions ∩ grant − never-delegable, per request);
// every other caller goes to IPermissionEvaluator with its own scheme as before.
#endregion

namespace TimeWarp.Architecture.Authorization;

internal sealed class PermissionRequirementHandler : AuthorizationHandler<PermissionRequirement>
{
  private readonly IPermissionEvaluator PermissionEvaluator;
  private readonly DelegatedPermissionEvaluator DelegatedPermissionEvaluator;

  public PermissionRequirementHandler(
    IPermissionEvaluator permissionEvaluator,
    DelegatedPermissionEvaluator delegatedPermissionEvaluator)
  {
    PermissionEvaluator = permissionEvaluator
      ?? throw new ArgumentNullException(nameof(permissionEvaluator));
    DelegatedPermissionEvaluator = delegatedPermissionEvaluator
      ?? throw new ArgumentNullException(nameof(delegatedPermissionEvaluator));
  }

  protected override async Task HandleRequirementAsync(
    AuthorizationHandlerContext context,
    PermissionRequirement requirement)
  {
    ArgumentNullException.ThrowIfNull(context);
    ArgumentNullException.ThrowIfNull(requirement);

    ResolvedRequestCaller? resolvedRequestCaller = RequestCallerResolver.Resolve(context.User);
    if (resolvedRequestCaller is null)
    {
      return;
    }

    CurrentCaller currentCaller = resolvedRequestCaller.CurrentCaller;
    bool hasPermission = currentCaller.DelegationId is { } delegationId
      ? await DelegatedPermissionEvaluator
        .HasPermissionAsync(
          currentCaller.ActorPrincipalId,
          currentCaller.SubjectPrincipalId,
          delegationId,
          requirement.PermissionId)
        .ConfigureAwait(false)
      : await PermissionEvaluator
        .HasPermissionAsync(
          currentCaller.ActorPrincipalId,
          resolvedRequestCaller.AuthenticationScheme,
          requirement.PermissionId)
        .ConfigureAwait(false);

    if (hasPermission)
    {
      context.Succeed(requirement);
    }
  }
}
