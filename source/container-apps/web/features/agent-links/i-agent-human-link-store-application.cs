#region Purpose
// Application port for AgentHumanLink persistence — handlers never take DbContext.
#endregion

#region Design
// Dual-mode like IProfileStore: in-memory singleton default, EfAgentHumanLinkStore scoped when
// PostgresDbModule sees a connection string. FindOpen is the uniqueness check for a live
// (Pending or Approved) pair so a denied or revoked link can be requested again.
// RecordDelegatedUseAsync (task 409) stamps LastDelegatedUseAt on its own, outside UpdateAsync,
// because the bearer path calls it while the human may be editing the grant. It is advisory: a
// missing link or a lost concurrency race is ignored, never thrown.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

public interface IAgentHumanLinkStore
{
  Task<AgentHumanLink?> FindAsync(AgentHumanLinkId agentHumanLinkId, CancellationToken cancellationToken = default);

  Task<AgentHumanLink?> FindOpenAsync(
    PrincipalId agentPrincipalId,
    PrincipalId humanPrincipalId,
    CancellationToken cancellationToken = default);

  Task AddAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken = default);

  Task UpdateAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken = default);

  Task RecordDelegatedUseAsync(
    AgentHumanLinkId agentHumanLinkId,
    DateTimeOffset at,
    CancellationToken cancellationToken = default);

  Task<IReadOnlyList<AgentHumanLink>> ListByPrincipalAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default);
}
