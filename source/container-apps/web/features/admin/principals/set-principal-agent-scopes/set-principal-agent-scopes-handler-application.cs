#region Purpose
// Server-side handler for SetPrincipalAgentScopes: replace a principal's direct agent-scope grants.
#endregion

#region Design
// Task 466: 404 when the principal is missing. The response echoes the stored grants through
// AgentScopeOrder (AgentScopes.All order). Effective scopes (roles plus these grants plus
// identity:read) are read back through GetPrincipal, not this response.
// Task 634: DelegatedRightsGuard runs first. A delegated request whose target is the acting agent
// (or the human it acts for) is 403 delegated_self_escalation before anything is written: direct
// grants do not expire with the link and would widen the agent's own tokens.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals.Application;

using static TimeWarp.Architecture.Features.Admin.Principals.SetPrincipalAgentScopes;

public sealed partial class SetPrincipalAgentScopes
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IPrincipalStore PrincipalStore;
    private readonly IPrincipalAgentScopeStore PrincipalAgentScopeStore;
    private readonly DelegatedRightsGuard DelegatedRightsGuard;

    public Handler(
      IPrincipalStore principalStore,
      IPrincipalAgentScopeStore principalAgentScopeStore,
      DelegatedRightsGuard delegatedRightsGuard)
    {
      DelegatedRightsGuard = delegatedRightsGuard ?? throw new ArgumentNullException(nameof(delegatedRightsGuard));
      PrincipalStore = principalStore ?? throw new ArgumentNullException(nameof(principalStore));
      PrincipalAgentScopeStore = principalAgentScopeStore
        ?? throw new ArgumentNullException(nameof(principalAgentScopeStore));
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command command,
      CancellationToken cancellationToken)
    {
      PrincipalId principalId = command.PrincipalId;
      SharedProblemDetails? selfEscalationSharedProblemDetails = await DelegatedRightsGuard
        .CheckPrincipalAsync(principalId, cancellationToken)
        .ConfigureAwait(false);
      if (selfEscalationSharedProblemDetails is not null)
      {
        return selfEscalationSharedProblemDetails;
      }

      Principal? principal = await PrincipalStore
        .GetPrincipalAsync(principalId, cancellationToken)
        .ConfigureAwait(false);
      if (principal is null)
      {
        return PrincipalProblems.NotFound(principalId);
      }

      List<string> ordered = AgentScopeOrder.OrderKnown(command.Scopes ?? []);
      await PrincipalAgentScopeStore
        .SetScopesAsync(principalId, ordered, cancellationToken)
        .ConfigureAwait(false);

      IReadOnlyList<string> stored = await PrincipalAgentScopeStore
        .GetScopesAsync(principalId, cancellationToken)
        .ConfigureAwait(false);

      return new Response(AgentScopeOrder.OrderKnown(stored));
    }
  }
}
