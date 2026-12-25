#region Purpose
// Thread-safe in-memory IAgentHumanLinkStore for zero-infra / skip-mode.
#endregion

#region Design
// ConcurrentDictionary keyed by AgentHumanLinkId; process-lifetime singleton matches
// InMemoryProfileStore. PostgresDbModule swaps to scoped EfAgentHumanLinkStore when connected.
// AddAsync takes Lock so at most one Pending/Approved row exists per agent+human pair
// (Denied and Revoked rows may repeat after Deny or Revoke plus Update).
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

public sealed class InMemoryAgentHumanLinkStore(MemoryMergeBoundary? memoryMergeBoundary = null) : IAgentHumanLinkStore
{
  private readonly ConcurrentDictionary<AgentHumanLinkId, AgentHumanLink> Links = new();
  private readonly Lock Lock = new();

  public Task<AgentHumanLink?> FindAsync(AgentHumanLinkId agentHumanLinkId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    Links.TryGetValue(agentHumanLinkId, out AgentHumanLink? agentHumanLink);
    return Task.FromResult(agentHumanLink);
  }

  public Task<AgentHumanLink?> FindOpenAsync(
    PrincipalId agentPrincipalId,
    PrincipalId humanPrincipalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    AgentHumanLink? openAgentHumanLink = Links.Values.FirstOrDefault(agentHumanLink =>
      agentHumanLink.AgentPrincipalId == agentPrincipalId
      && agentHumanLink.HumanPrincipalId == humanPrincipalId
      && agentHumanLink.AgentHumanLinkStatus is AgentHumanLinkStatus.Pending or AgentHumanLinkStatus.Approved);
    return Task.FromResult(openAgentHumanLink);
  }

  public Task AddAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(agentHumanLink);
    return memoryMergeBoundary is null
      ? AddUnderLockAsync(agentHumanLink, cancellationToken)
      : memoryMergeBoundary.WriteAsync(agentHumanLink.HumanPrincipalId, () => AddUnderLockAsync(agentHumanLink, cancellationToken), cancellationToken);
  }

  private Task AddUnderLockAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(agentHumanLink);
    cancellationToken.ThrowIfCancellationRequested();
    lock (Lock)
    {
      bool openExists = Links.Values.Any(existingAgentHumanLink =>
        existingAgentHumanLink.AgentPrincipalId == agentHumanLink.AgentPrincipalId
        && existingAgentHumanLink.HumanPrincipalId == agentHumanLink.HumanPrincipalId
        && existingAgentHumanLink.AgentHumanLinkStatus is AgentHumanLinkStatus.Pending or AgentHumanLinkStatus.Approved);
      if (openExists)
      {
        throw new InvalidOperationException(
          $"An open AgentHumanLink already exists for agent '{agentHumanLink.AgentPrincipalId}' and human '{agentHumanLink.HumanPrincipalId}'.");
      }

      if (!Links.TryAdd(agentHumanLink.Id, agentHumanLink))
      {
        throw new InvalidOperationException($"AgentHumanLink '{agentHumanLink.Id}' already exists.");
      }
    }

    return Task.CompletedTask;
  }

  public Task UpdateAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(agentHumanLink);
    return memoryMergeBoundary is null
      ? UpdateUnderLockAsync(agentHumanLink, cancellationToken)
      : memoryMergeBoundary.WriteAsync(agentHumanLink.HumanPrincipalId, () => UpdateUnderLockAsync(agentHumanLink, cancellationToken), cancellationToken);
  }

  private Task UpdateUnderLockAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(agentHumanLink);
    cancellationToken.ThrowIfCancellationRequested();
    lock (Lock)
    {
      if (!Links.ContainsKey(agentHumanLink.Id))
      {
        throw new InvalidOperationException($"AgentHumanLink '{agentHumanLink.Id}' does not exist.");
      }

      Links[agentHumanLink.Id] = agentHumanLink;
    }

    return Task.CompletedTask;
  }

  public Task RecordDelegatedUseAsync(
    AgentHumanLinkId agentHumanLinkId,
    DateTimeOffset at,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    lock (Lock)
    {
      if (Links.TryGetValue(agentHumanLinkId, out AgentHumanLink? agentHumanLink))
      {
        agentHumanLink.RecordDelegatedUse(at);
      }
    }

    return Task.CompletedTask;
  }

  public Task<IReadOnlyList<AgentHumanLink>> ListByPrincipalAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    IReadOnlyList<AgentHumanLink> matches =
    [
      .. Links.Values
        .Where(agentHumanLink => agentHumanLink.AgentPrincipalId == principalId || agentHumanLink.HumanPrincipalId == principalId)
        .OrderByDescending(agentHumanLink => agentHumanLink.CreatedAt)
    ];
    return Task.FromResult(matches);
  }
}
