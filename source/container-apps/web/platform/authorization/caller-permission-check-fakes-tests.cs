#region Purpose
// Shared fakes for runfiles that build a CallerPermissionCheck: a fixed caller (ordinary or
// delegated), a one-delegation source, and the factory that wires them.
#endregion

#region Design
// Task 409 review M1. Handlers that check a permission in code take CallerPermissionCheck, so a
// host-free test builds one from the evaluator and scope source it already fakes. A test that is
// not about delegation passes no delegation source and gets NoAgentDelegations (every delegated
// question is false). FixedCallerAccessor models a delegated caller by its subject, actor, and
// delegation id; FixedAgentDelegationSource returns one AgentDelegation for its id, so the test
// controls the grant the real DelegatedPermissionEvaluator narrows. HumanPermissionGrants answers
// for the human session schemes only (never agent-token), like role expansion.
#endregion

namespace TimeWarp.Architecture.Authorization;
using AuthenticationSchemeNames = TimeWarp.Architecture.Features.AuthenticationSchemeNames;
using CurrentCaller = TimeWarp.Architecture.Abstractions.CurrentCaller;
using DelegationId = TimeWarp.Identity.DelegationId;
using ICurrentPrincipalAccessor = TimeWarp.Architecture.Abstractions.ICurrentPrincipalAccessor;
using PrincipalId = TimeWarp.Identity.PrincipalId;

internal static class CallerPermissionCheckFactory
{
  internal static CallerPermissionCheck Create(
    ICurrentPrincipalAccessor currentPrincipalAccessor,
    IPermissionEvaluator permissionEvaluator,
    IAgentPermissionScopeSource agentPermissionScopeSource,
    IAgentDelegationSource? agentDelegationSource = null) =>
    new(
      currentPrincipalAccessor,
      permissionEvaluator,
      agentPermissionScopeSource,
      new DelegatedPermissionEvaluator(permissionEvaluator, agentDelegationSource ?? NoAgentDelegations.SharedNoAgentDelegations));

  internal static CallerPermissionCheck DenyingAll(ICurrentPrincipalAccessor currentPrincipalAccessor) =>
    Create(currentPrincipalAccessor, new HumanPermissionGrants(), NoHeldAgentScopes.SharedNoHeldAgentScopes);
}

internal sealed class NoHeldAgentScopes : IAgentPermissionScopeSource
{
  public static NoHeldAgentScopes SharedNoHeldAgentScopes { get; } = new();

  public IReadOnlyList<string>? GetHeldScopesFor(PrincipalId principalId) => null;
}

internal sealed class HumanPermissionGrants : IPermissionEvaluator
{
  private readonly Dictionary<Guid, List<string>> Grants = [];

  public HumanPermissionGrants Grant(PrincipalId principalId, params string[] permissionIds)
  {
    if (!Grants.TryGetValue(principalId.Value, out List<string>? granted))
    {
      granted = [];
      Grants[principalId.Value] = granted;
    }

    granted.AddRange(permissionIds);
    return this;
  }

  public async Task<bool> HasPermissionAsync(
    PrincipalId principalId,
    string? authenticationScheme,
    string permissionId,
    CancellationToken cancellationToken = default) =>
    (await GetPermissionsAsync(principalId, authenticationScheme, cancellationToken)).Contains(permissionId);

  public Task<IReadOnlyList<string>> GetPermissionsAsync(
    PrincipalId principalId,
    string? authenticationScheme,
    CancellationToken cancellationToken = default) =>
    Task.FromResult<IReadOnlyList<string>>(
      authenticationScheme is not AuthenticationSchemeNames.AgentToken
        && Grants.TryGetValue(principalId.Value, out List<string>? granted)
        ? granted
        : []);
}

internal sealed class NoAgentDelegations : IAgentDelegationSource
{
  public static NoAgentDelegations SharedNoAgentDelegations { get; } = new();

  public Task<AgentDelegation?> FindActiveAsync(
    PrincipalId actorPrincipalId,
    PrincipalId subjectPrincipalId,
    CancellationToken cancellationToken = default) => Task.FromResult<AgentDelegation?>(null);

  public Task<AgentDelegation?> GetActiveAsync(DelegationId delegationId, CancellationToken cancellationToken = default) =>
    Task.FromResult<AgentDelegation?>(null);

  public Task RecordUseAsync(AgentDelegation agentDelegation, CancellationToken cancellationToken = default) =>
    Task.CompletedTask;
}

internal sealed class FixedAgentDelegationSource : IAgentDelegationSource
{
  private readonly AgentDelegation AgentDelegation;

  public FixedAgentDelegationSource(AgentDelegation agentDelegation)
  {
    AgentDelegation = agentDelegation;
  }

  public static FixedAgentDelegationSource Granting(
    PrincipalId actorPrincipalId,
    PrincipalId subjectPrincipalId,
    params string[] grantedPermissionIds) =>
    new(new AgentDelegation(
      DelegationId.From(Guid.NewGuid()),
      actorPrincipalId,
      subjectPrincipalId,
      AllPermissions: false,
      grantedPermissionIds,
      ExpiresAt: null,
      LastUsedAt: null));

  public DelegationId DelegationId => AgentDelegation.DelegationId;

  public Task<AgentDelegation?> FindActiveAsync(
    PrincipalId actorPrincipalId,
    PrincipalId subjectPrincipalId,
    CancellationToken cancellationToken = default) =>
    Task.FromResult(
      AgentDelegation.ActorPrincipalId == actorPrincipalId && AgentDelegation.SubjectPrincipalId == subjectPrincipalId
        ? AgentDelegation
        : null);

  public Task<AgentDelegation?> GetActiveAsync(DelegationId delegationId, CancellationToken cancellationToken = default) =>
    Task.FromResult(AgentDelegation.DelegationId == delegationId ? AgentDelegation : null);

  public Task RecordUseAsync(AgentDelegation agentDelegation, CancellationToken cancellationToken = default) =>
    Task.CompletedTask;
}

internal sealed class FixedCallerAccessor : ICurrentPrincipalAccessor
{
  private readonly CurrentCaller? CurrentCaller;

  public FixedCallerAccessor(CurrentCaller? currentCaller)
  {
    CurrentCaller = currentCaller;
  }

  public static FixedCallerAccessor Delegated(PrincipalId subjectPrincipalId, PrincipalId actorPrincipalId, DelegationId delegationId) =>
    new(new CurrentCaller(subjectPrincipalId, actorPrincipalId, delegationId));

  public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
    Task.FromResult(CurrentCaller?.SubjectPrincipalId);

  public Task<CurrentCaller?> GetCurrentCallerAsync(CancellationToken cancellationToken) =>
    Task.FromResult(CurrentCaller);
}
