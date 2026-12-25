#region Purpose
// EF Core IAgentHumanLinkStore: durable AgentHumanLink persistence behind the postgres flag.
#endregion

#region Design
// Mirrors EfProfileStore dual-mode — host-owned, application stays free of PostgresDbContext.
// Find is AsNoTracking; Update loads a tracked row and replays Approve/Deny/Revoke on it.
// Add maps filtered-unique index violations 23505 to InvalidOperationException so a racing
// RequestAgentHumanLink can return 409 AlreadyLinked instead of 500.
// Grant replay (task 409): on an approved row Update copies the caller's grant with SetGrant or
// ClearGrant. The handler already validated the expiry against the clock, so the replay passes
// DateTimeOffset.MinValue as "now" and a request that crosses the expiry instant still saves.
// RecordDelegatedUseAsync loads, stamps, and saves; a concurrency conflict with a grant edit is
// dropped because the stamp is advisory.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Infrastructure;

public sealed class EfAgentHumanLinkStore : IAgentHumanLinkStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfAgentHumanLinkStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task<AgentHumanLink?> FindAsync(AgentHumanLinkId agentHumanLinkId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.AgentHumanLinksDbSet.AsNoTracking()
      .FirstOrDefaultAsync(agentHumanLink => agentHumanLink.Id == agentHumanLinkId, cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<AgentHumanLink?> FindOpenAsync(
    PrincipalId agentPrincipalId,
    PrincipalId humanPrincipalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.AgentHumanLinksDbSet.AsNoTracking()
      .FirstOrDefaultAsync(
        agentHumanLink =>
          agentHumanLink.AgentPrincipalId == agentPrincipalId
          && agentHumanLink.HumanPrincipalId == humanPrincipalId
          && (agentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Pending || agentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Approved),
        cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task AddAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(agentHumanLink);
    await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, agentHumanLink.HumanPrincipalId,
      () => AddUnderLockAsync(agentHumanLink, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  private async Task AddUnderLockAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(agentHumanLink);
    cancellationToken.ThrowIfCancellationRequested();
    PostgresDbContext.AgentHumanLinksDbSet.Add(agentHumanLink);
    try
    {
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
    {
      PostgresDbContext.Entry(agentHumanLink).State = EntityState.Detached;
      throw new InvalidOperationException(
        $"An open AgentHumanLink already exists for agent '{agentHumanLink.AgentPrincipalId}' and human '{agentHumanLink.HumanPrincipalId}'.",
        dbUpdateException);
    }
  }

  public async Task UpdateAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(agentHumanLink);
    await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, agentHumanLink.HumanPrincipalId,
      () => UpdateUnderLockAsync(agentHumanLink, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  private async Task UpdateUnderLockAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(agentHumanLink);
    cancellationToken.ThrowIfCancellationRequested();

    AgentHumanLink? storedAgentHumanLink = await PostgresDbContext.AgentHumanLinksDbSet
      .FirstOrDefaultAsync(rowAgentHumanLink => rowAgentHumanLink.Id == agentHumanLink.Id, cancellationToken)
      .ConfigureAwait(false);
    if (storedAgentHumanLink is null)
    {
      throw new InvalidOperationException($"AgentHumanLink '{agentHumanLink.Id}' does not exist.");
    }

    if (storedAgentHumanLink.HumanPrincipalId != agentHumanLink.HumanPrincipalId)
    {
      storedAgentHumanLink.TransferTo(agentHumanLink.HumanPrincipalId);
    }

    if (storedAgentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Pending && agentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Approved)
    {
      storedAgentHumanLink.Approve();
    }
    else if (storedAgentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Pending && agentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Denied)
    {
      storedAgentHumanLink.Deny();
    }
    else if (storedAgentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Approved && agentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Revoked)
    {
      storedAgentHumanLink.Revoke();
    }

    if (storedAgentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Approved)
    {
      if (!agentHumanLink.HasGrant)
      {
        storedAgentHumanLink.ClearGrant();
      }
      else
      {
        storedAgentHumanLink.SetGrant(
          agentHumanLink.GrantsAllPermissions,
          [.. agentHumanLink.GrantedPermissionIds],
          agentHumanLink.GrantExpiresAt,
          DateTimeOffset.MinValue);
      }
    }

    if (agentHumanLink.LastDelegatedUseAt is { } lastDelegatedUseAt)
    {
      storedAgentHumanLink.RecordDelegatedUse(lastDelegatedUseAt);
    }

    await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task RecordDelegatedUseAsync(
    AgentHumanLinkId agentHumanLinkId,
    DateTimeOffset at,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    AgentHumanLink? storedAgentHumanLink = await PostgresDbContext.AgentHumanLinksDbSet
      .FirstOrDefaultAsync(agentHumanLink => agentHumanLink.Id == agentHumanLinkId, cancellationToken)
      .ConfigureAwait(false);
    if (storedAgentHumanLink is null)
    {
      return;
    }

    storedAgentHumanLink.RecordDelegatedUse(at);
    try
    {
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateConcurrencyException)
    {
      PostgresDbContext.Entry(storedAgentHumanLink).State = EntityState.Detached;
    }
  }

  public async Task<IReadOnlyList<AgentHumanLink>> ListByPrincipalAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    List<AgentHumanLink> matches = await PostgresDbContext.AgentHumanLinksDbSet.AsNoTracking()
      .Where(agentHumanLink => agentHumanLink.AgentPrincipalId == principalId || agentHumanLink.HumanPrincipalId == principalId)
      .OrderByDescending(agentHumanLink => agentHumanLink.CreatedAt)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
    return matches;
  }

  private static bool IsUniqueViolation(DbUpdateException dbUpdateException)
  {
    Exception? currentException = dbUpdateException;
    while (currentException is not null)
    {
      string text = currentException.GetType().FullName + " " + currentException.Message;
      if (text.Contains("23505", StringComparison.Ordinal)
          || text.Contains("unique", StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }

      currentException = currentException.InnerException;
    }

    return false;
  }
}
