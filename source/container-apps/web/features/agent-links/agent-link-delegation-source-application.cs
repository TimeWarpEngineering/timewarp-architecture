#region Purpose
// IAgentDelegationSource over the agent-human link store: an approved link with an unexpired
// grant is a live delegation.
#endregion

#region Design
// Task 409. The grant lives on AgentHumanLink; this adapter maps it to the platform
// AgentDelegation so identity and authorization never reference this slice. Liveness is
// AgentHumanLink.IsDelegationActive at TimeProvider's now (tests move the clock to prove expiry).
// FindActiveAsync uses FindOpenAsync (at most one Pending or Approved link per pair).
// RecordUseAsync writes only when the last stamp is older than UseStampInterval, so most bearer
// requests do not write.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

public sealed class AgentLinkDelegationSource : IAgentDelegationSource
{
  public static readonly TimeSpan UseStampInterval = TimeSpan.FromMinutes(5);

  private readonly IAgentHumanLinkStore AgentHumanLinkStore;
  private readonly TimeProvider TimeProvider;

  public AgentLinkDelegationSource(IAgentHumanLinkStore agentHumanLinkStore, TimeProvider timeProvider)
  {
    AgentHumanLinkStore = agentHumanLinkStore ?? throw new ArgumentNullException(nameof(agentHumanLinkStore));
    TimeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
  }

  public async Task<AgentDelegation?> FindActiveAsync(
    PrincipalId actorPrincipalId,
    PrincipalId subjectPrincipalId,
    CancellationToken cancellationToken = default)
  {
    AgentHumanLink? agentHumanLink = await AgentHumanLinkStore
      .FindOpenAsync(actorPrincipalId, subjectPrincipalId, cancellationToken)
      .ConfigureAwait(false);
    return ToActiveDelegation(agentHumanLink);
  }

  public async Task<AgentDelegation?> GetActiveAsync(DelegationId delegationId, CancellationToken cancellationToken = default)
  {
    if (delegationId.IsEmpty)
    {
      return null;
    }

    AgentHumanLink? agentHumanLink = await AgentHumanLinkStore
      .FindAsync(AgentHumanLinkId.From(delegationId.Value), cancellationToken)
      .ConfigureAwait(false);
    return ToActiveDelegation(agentHumanLink);
  }

  public async Task RecordUseAsync(AgentDelegation agentDelegation, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(agentDelegation);
    DateTimeOffset now = TimeProvider.GetUtcNow();
    if (agentDelegation.LastUsedAt is { } lastUsedAt && now - lastUsedAt < UseStampInterval)
    {
      return;
    }

    await AgentHumanLinkStore
      .RecordDelegatedUseAsync(AgentHumanLinkId.From(agentDelegation.DelegationId.Value), now, cancellationToken)
      .ConfigureAwait(false);
  }

  private AgentDelegation? ToActiveDelegation(AgentHumanLink? agentHumanLink)
  {
    if (agentHumanLink?.IsDelegationActive(TimeProvider.GetUtcNow()) != true)
    {
      return null;
    }

    return new AgentDelegation(
      DelegationId.From(agentHumanLink.Id.Value),
      agentHumanLink.AgentPrincipalId,
      agentHumanLink.HumanPrincipalId,
      agentHumanLink.GrantsAllPermissions,
      agentHumanLink.GrantedPermissionIds,
      agentHumanLink.GrantExpiresAt,
      agentHumanLink.LastDelegatedUseAt);
  }
}
