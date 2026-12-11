#region Purpose
// EF Core IAgentHumanLinkStore: durable AgentHumanLink persistence behind the postgres flag.
#endregion

#region Design
// Mirrors EfProfileStore dual-mode — host-owned, application stays free of PostgresDbContext.
// Find is AsNoTracking; Update loads a tracked row and replays Approve/Deny/Revoke on it.
// Add maps filtered-unique index violations 23505 to InvalidOperationException so a racing
// RequestAgentHumanLink can return 409 AlreadyLinked instead of 500.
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
      .FirstOrDefaultAsync(link => link.Id == agentHumanLinkId, cancellationToken)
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
        link =>
          link.AgentPrincipalId == agentPrincipalId
          && link.HumanPrincipalId == humanPrincipalId
          && (link.AgentHumanLinkStatus == AgentHumanLinkStatus.Pending || link.AgentHumanLinkStatus == AgentHumanLinkStatus.Approved),
        cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task AddAsync(AgentHumanLink agentHumanLink, CancellationToken cancellationToken = default)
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
    cancellationToken.ThrowIfCancellationRequested();

    AgentHumanLink? storedAgentHumanLink = await PostgresDbContext.AgentHumanLinksDbSet
      .FirstOrDefaultAsync(row => row.Id == agentHumanLink.Id, cancellationToken)
      .ConfigureAwait(false);
    if (storedAgentHumanLink is null)
    {
      throw new InvalidOperationException($"AgentHumanLink '{agentHumanLink.Id}' does not exist.");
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

    await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<AgentHumanLink>> ListByPrincipalAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    List<AgentHumanLink> matches = await PostgresDbContext.AgentHumanLinksDbSet.AsNoTracking()
      .Where(link => link.AgentPrincipalId == principalId || link.HumanPrincipalId == principalId)
      .OrderByDescending(link => link.CreatedAt)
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
