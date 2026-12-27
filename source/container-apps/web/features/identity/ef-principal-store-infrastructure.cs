#region Purpose
// EF Core IPrincipalStore: durable Principal + Credential persistence behind the postgres flag.
#endregion

#region Design
// Host-owned (this assembly), not TimeWarp.Identity — the library stays EF-free and only ships
// the port + in-memory impl (task 104-032). Semantics MUST match InMemoryPrincipalStore exactly:
//   - Snapshot-on-get (every Get*/Find*/List* returns entity.Snapshot(version))
//   - Add* persists Version as-is
//   - Update* CAS: mismatch → ConcurrencyConflictException (store untouched); match → persist
//     Snapshot(EntityVersion.Next(stored)); caller's instance is not advanced
//   - AddCredential: Handle uniqueness; first credential Provisional→Keyed with conditional
//     principal Version bump only when the tier actually changes
//   - Type/Handle/PrincipalId immutable on UpdateCredential (re-parent only via
//     MergePrincipalAsync's own snapshot/replace path)
//   - MergePrincipalAsync: one SaveChanges for re-parented credentials, and both principals under ordered locks
//   - List ordered by CreatedAt ascending
// Version authority is store-CAS, not AggregateDbContext: Principal/Credential are deliberately
// NOT IAggregateRoot, so SaveChanges will not auto-increment Version or run DomainInvariantsGuard.
// Mapping pairs .IsConcurrencyToken() as a second belt for true concurrent writers; a
// DbUpdateConcurrencyException is translated to ConcurrencyConflictException so callers see one
// conflict type regardless of backend.
// Scoped lifetime: depends on scoped PostgresDbContext. InMemoryIdentityStoresModule still registers
// singleton InMemoryPrincipalStore; PostgresDbModule replaces with this type when a connection
// string is present (skip-mode keeps in-memory).
// Reads use AsNoTracking so the change tracker never aliases a returned Snapshot. Writes load
// a tracked row for the CAS compare, then detach + attach the next Snapshot with
// OriginalValue(Version) = stored Version so the concurrency token WHERE clause is correct.
// TranslateConcurrency: True concurrent writer won the race after our pre-check. Actual version is
// unknown without a reload; report expected+1 as a best-effort actual so callers still catch
// ConcurrencyConflictException rather than a provider exception.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Infrastructure;

public sealed class EfPrincipalStore : IPrincipalStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfPrincipalStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public Task<IReadOnlyDictionary<PrincipalId, PrincipalId>> ResolveSuccessorsAsync(
    IReadOnlyCollection<PrincipalId> ids, CancellationToken cancellationToken = default) =>
    PrincipalWriteGuard.ResolveSuccessorsAsync(PostgresDbContext, ids, cancellationToken);

  public async Task AddPrincipalAsync(Principal principal, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(principal);
    cancellationToken.ThrowIfCancellationRequested();

    Principal storedPrincipal = principal.Snapshot(principal.Version);
    bool exists = await PostgresDbContext.PrincipalsDbSet.AsNoTracking()
      .AnyAsync(currentPrincipal => currentPrincipal.Id == principal.Id, cancellationToken)
      .ConfigureAwait(false);
    if (exists)
    {
      throw new InvalidOperationException($"Principal '{principal.Id}' already exists.");
    }

    PostgresDbContext.PrincipalsDbSet.Add(storedPrincipal);
    try
    {
      await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
    {
      PostgresDbContext.Entry(storedPrincipal).State = EntityState.Detached;
      throw new InvalidOperationException($"Principal '{principal.Id}' already exists.", dbUpdateException);
    }
  }

  public async Task<Principal?> GetPrincipalAsync(PrincipalId principalId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    Principal? storedPrincipal = await PostgresDbContext.PrincipalsDbSet.AsNoTracking()
      .FirstOrDefaultAsync(principal => principal.Id == principalId, cancellationToken)
      .ConfigureAwait(false);
    return storedPrincipal?.Snapshot(storedPrincipal.Version);
  }

  public async Task<IReadOnlyList<Principal>> ListPrincipalsAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();

    List<Principal> rows = await PostgresDbContext.PrincipalsDbSet.AsNoTracking()
      .OrderBy(principal => principal.CreatedAt)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

    return rows.Select(principal => principal.Snapshot(principal.Version)).ToArray();
  }

  public async Task UpdatePrincipalAsync(Principal principal, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(principal);
    cancellationToken.ThrowIfCancellationRequested();

    Principal? storedPrincipal = await PostgresDbContext.PrincipalsDbSet
      .FirstOrDefaultAsync(currentPrincipal => currentPrincipal.Id == principal.Id, cancellationToken)
      .ConfigureAwait(false);
    if (storedPrincipal is null)
    {
      throw new InvalidOperationException($"Principal '{principal.Id}' does not exist.");
    }

    if (principal.Version != storedPrincipal.Version)
    {
      PostgresDbContext.Entry(storedPrincipal).State = EntityState.Detached;
      throw new ConcurrencyConflictException(
        typeof(Principal),
        principal.Id.ToString(),
        principal.Version,
        storedPrincipal.Version);
    }

    long storedVersion = storedPrincipal.Version;
    Principal nextPrincipal = principal.Snapshot(EntityVersion.Next(storedVersion));
    PostgresDbContext.Entry(storedPrincipal).State = EntityState.Detached;
    await PersistReplacementAsync(PostgresDbContext.PrincipalsDbSet, nextPrincipal, storedVersion, cancellationToken).ConfigureAwait(false);
  }

  public async Task AddCredentialAsync(Credential credential, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(credential);
    cancellationToken.ThrowIfCancellationRequested();

    try
    {
      await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, credential.PrincipalId,
        () => AddUnderLockAsync(credential, cancellationToken), cancellationToken).ConfigureAwait(false);
    }
    catch (MergedAccountException mergedAccountException)
    {
      throw new InvalidOperationException("The account has been merged.", mergedAccountException);
    }
  }

  private async Task AddUnderLockAsync(Credential credential, CancellationToken cancellationToken)
  {
    Principal? storedPrincipal = await PostgresDbContext.PrincipalsDbSet
      .FirstOrDefaultAsync(principal => principal.Id == credential.PrincipalId, cancellationToken)
      .ConfigureAwait(false);
    if (storedPrincipal is null)
    {
      throw new InvalidOperationException($"Principal '{credential.PrincipalId}' does not exist.");
    }

    byte[] handle = credential.Handle;
    bool handleTaken = await PostgresDbContext.CredentialsDbSet.AsNoTracking()
      .AnyAsync(
        currentCredential => currentCredential.CredentialType == credential.CredentialType && currentCredential.Handle == handle,
        cancellationToken)
      .ConfigureAwait(false);
    if (handleTaken)
    {
      PostgresDbContext.Entry(storedPrincipal).State = EntityState.Detached;
      throw new InvalidOperationException(
        $"A credential with type '{credential.CredentialType}' and the same handle already exists.");
    }

    bool idExists = await PostgresDbContext.CredentialsDbSet.AsNoTracking()
      .AnyAsync(currentCredential => currentCredential.Id == credential.Id, cancellationToken)
      .ConfigureAwait(false);
    if (idExists)
    {
      PostgresDbContext.Entry(storedPrincipal).State = EntityState.Detached;
      throw new InvalidOperationException($"Credential '{credential.Id}' already exists.");
    }

    Credential storedCredential = credential.Snapshot(credential.Version);
    PostgresDbContext.CredentialsDbSet.Add(storedCredential);

    Principal candidatePrincipal = storedPrincipal.Snapshot(EntityVersion.Next(storedPrincipal.Version));
    candidatePrincipal.RecordCredentialAttached();
    bool tierChanged = candidatePrincipal.TrustTier != storedPrincipal.TrustTier;
    long principalStoredVersion = storedPrincipal.Version;
    if (tierChanged)
    {
      PostgresDbContext.Entry(storedPrincipal).State = EntityState.Detached;
      AttachAsModified(PostgresDbContext.PrincipalsDbSet, candidatePrincipal, principalStoredVersion);
    }
    else
    {
      PostgresDbContext.Entry(storedPrincipal).State = EntityState.Detached;
    }

    try
    {
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateConcurrencyException dbUpdateConcurrencyException)
    {
      DetachIfTracked(storedCredential);
      DetachIfTracked(candidatePrincipal);
      throw TranslateConcurrency(dbUpdateConcurrencyException, typeof(Principal), credential.PrincipalId.ToString(), principalStoredVersion);
    }
    catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
    {
      DetachIfTracked(storedCredential);
      DetachIfTracked(candidatePrincipal);
      throw new InvalidOperationException(
        $"A credential with type '{credential.CredentialType}' and the same handle already exists.",
        dbUpdateException);
    }
  }

  public async Task<Credential?> GetCredentialAsync(CredentialId credentialId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    Credential? storedCredential = await PostgresDbContext.CredentialsDbSet.AsNoTracking()
      .FirstOrDefaultAsync(credential => credential.Id == credentialId, cancellationToken)
      .ConfigureAwait(false);
    return storedCredential?.Snapshot(storedCredential.Version);
  }

  public async Task<Credential?> FindCredentialByHandleAsync(
    CredentialType credentialType,
    byte[] handle,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(handle);
    cancellationToken.ThrowIfCancellationRequested();

    Credential? storedCredential = await PostgresDbContext.CredentialsDbSet.AsNoTracking()
      .FirstOrDefaultAsync(credential => credential.CredentialType == credentialType && credential.Handle == handle, cancellationToken)
      .ConfigureAwait(false);
    return storedCredential?.Snapshot(storedCredential.Version);
  }

  public async Task<IReadOnlyList<Credential>> ListCredentialsAsync(
    PrincipalId principalId,
    bool includeRevoked = false,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();

    IQueryable<Credential> query = PostgresDbContext.CredentialsDbSet.AsNoTracking()
      .Where(credential => credential.PrincipalId == principalId);
    if (!includeRevoked)
    {
      query = query.Where(credential => credential.RevokedAt == null);
    }

    List<Credential> rows = await query
      .OrderBy(credential => credential.CreatedAt)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

    return rows.Select(credential => credential.Snapshot(credential.Version)).ToArray();
  }

  public async Task UpdateCredentialAsync(Credential credential, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(credential);
    cancellationToken.ThrowIfCancellationRequested();

    Credential? existingCredential = await PostgresDbContext.CredentialsDbSet
      .FirstOrDefaultAsync(currentCredential => currentCredential.Id == credential.Id, cancellationToken)
      .ConfigureAwait(false);
    if (existingCredential is null)
    {
      throw new InvalidOperationException($"Credential '{credential.Id}' does not exist.");
    }

    if (credential.Version != existingCredential.Version)
    {
      long actual = existingCredential.Version;
      PostgresDbContext.Entry(existingCredential).State = EntityState.Detached;
      throw new ConcurrencyConflictException(
        typeof(Credential),
        credential.Id.ToString(),
        credential.Version,
        actual);
    }

    if (existingCredential.CredentialType != credential.CredentialType
        || !existingCredential.Handle.AsSpan().SequenceEqual(credential.Handle)
        || existingCredential.PrincipalId != credential.PrincipalId)
    {
      PostgresDbContext.Entry(existingCredential).State = EntityState.Detached;
      throw new InvalidOperationException(
        existingCredential.PrincipalId != credential.PrincipalId
          ? "PrincipalId is immutable on Update; re-parent only via MergePrincipalAsync."
          : "Credential Type and Handle are immutable; UpdateCredentialAsync cannot change them.");
    }

    long storedVersion = existingCredential.Version;
    Credential nextCredential = credential.Snapshot(EntityVersion.Next(storedVersion));
    PostgresDbContext.Entry(existingCredential).State = EntityState.Detached;
    await PersistReplacementAsync(PostgresDbContext.CredentialsDbSet, nextCredential, storedVersion, cancellationToken).ConfigureAwait(false);
  }

  public Task MergePrincipalAsync(
    PrincipalId sourcePrincipalId,
    PrincipalId targetPrincipalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    if (sourcePrincipalId.IsEmpty)
    {
      throw new ArgumentException("Source PrincipalId cannot be empty.", nameof(sourcePrincipalId));
    }

    if (targetPrincipalId.IsEmpty)
    {
      throw new ArgumentException("Target PrincipalId cannot be empty.", nameof(targetPrincipalId));
    }

    if (sourcePrincipalId == targetPrincipalId)
    {
      throw new ArgumentException("Source and target principals must differ.", nameof(targetPrincipalId));
    }

    return PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, sourcePrincipalId,
      () => MergeUnderLockAsync(sourcePrincipalId, targetPrincipalId, cancellationToken), cancellationToken, targetPrincipalId);
  }

  private async Task MergeUnderLockAsync(
    PrincipalId sourcePrincipalId,
    PrincipalId targetPrincipalId,
    CancellationToken cancellationToken)
  {
    Principal? storedSourcePrincipal = await PostgresDbContext.PrincipalsDbSet
      .FirstOrDefaultAsync(principal => principal.Id == sourcePrincipalId, cancellationToken)
      .ConfigureAwait(false);
    if (storedSourcePrincipal is null)
    {
      throw new InvalidOperationException($"Principal '{sourcePrincipalId}' does not exist.");
    }

    Principal? storedTargetPrincipal = await PostgresDbContext.PrincipalsDbSet
      .FirstOrDefaultAsync(principal => principal.Id == targetPrincipalId, cancellationToken)
      .ConfigureAwait(false);
    if (storedTargetPrincipal is null)
    {
      PostgresDbContext.Entry(storedSourcePrincipal).State = EntityState.Detached;
      throw new InvalidOperationException($"Principal '{targetPrincipalId}' does not exist.");
    }

    Principal sourcePrincipal = storedSourcePrincipal.Snapshot(storedSourcePrincipal.Version);
    Principal targetPrincipal = storedTargetPrincipal.Snapshot(storedTargetPrincipal.Version);
    if (!sourcePrincipal.IsActive || sourcePrincipal.PrincipalKind != PrincipalKind.Human || targetPrincipal.PrincipalKind != PrincipalKind.Human)
    {
      PostgresDbContext.Entry(storedSourcePrincipal).State = EntityState.Detached;
      PostgresDbContext.Entry(storedTargetPrincipal).State = EntityState.Detached;
      throw new InvalidOperationException("Only active human accounts can merge.");
    }

    if (!targetPrincipal.IsActive)
    {
      PostgresDbContext.Entry(storedSourcePrincipal).State = EntityState.Detached;
      PostgresDbContext.Entry(storedTargetPrincipal).State = EntityState.Detached;
      throw new InvalidOperationException($"Target principal '{targetPrincipalId}' is not active.");
    }

    List<Credential> storedCredentials = await PostgresDbContext.CredentialsDbSet
      .Where(credential => credential.PrincipalId == sourcePrincipalId && credential.RevokedAt == null)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

    List<(Credential Next, long OriginalVersion)> credentialReplacements = [];
    foreach (Credential storedCredential in storedCredentials)
    {
      Credential movingCredential = storedCredential.Snapshot(storedCredential.Version);
      movingCredential.ReparentTo(targetPrincipalId);
      credentialReplacements.Add((movingCredential.Snapshot(EntityVersion.Next(storedCredential.Version)), storedCredential.Version));
    }

    if (string.IsNullOrWhiteSpace(targetPrincipal.DisplayName) && !string.IsNullOrWhiteSpace(sourcePrincipal.DisplayName))
    {
      targetPrincipal.SetDisplayName(sourcePrincipal.DisplayName);
    }

    targetPrincipal.ApplyTrustAtLeast(sourcePrincipal.TrustTier);
    sourcePrincipal.MergeInto(targetPrincipalId);

    long sourceStoredVersion = storedSourcePrincipal.Version;
    long targetStoredVersion = storedTargetPrincipal.Version;
    Principal nextSourcePrincipal = sourcePrincipal.Snapshot(EntityVersion.Next(sourceStoredVersion));
    Principal nextTargetPrincipal = targetPrincipal.Snapshot(EntityVersion.Next(targetStoredVersion));

    PostgresDbContext.Entry(storedSourcePrincipal).State = EntityState.Detached;
    PostgresDbContext.Entry(storedTargetPrincipal).State = EntityState.Detached;
    foreach (Credential storedCredential in storedCredentials)
    {
      PostgresDbContext.Entry(storedCredential).State = EntityState.Detached;
    }

    AttachAsModified(PostgresDbContext.PrincipalsDbSet, nextSourcePrincipal, sourceStoredVersion);
    AttachAsModified(PostgresDbContext.PrincipalsDbSet, nextTargetPrincipal, targetStoredVersion);
    foreach ((Credential nextCredential, long originalVersion) in credentialReplacements)
    {
      AttachAsModified(PostgresDbContext.CredentialsDbSet, nextCredential, originalVersion);
    }

    try
    {
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateConcurrencyException dbUpdateConcurrencyException)
    {
      DetachIfTracked(nextSourcePrincipal);
      DetachIfTracked(nextTargetPrincipal);
      foreach ((Credential credential, long _) in credentialReplacements)
      {
        DetachIfTracked(credential);
      }

      throw TranslateConcurrency(dbUpdateConcurrencyException, typeof(Principal), sourcePrincipalId.ToString(), sourceStoredVersion);
    }
  }

  private async Task PersistReplacementAsync<TEntity>(
    DbSet<TEntity> dbSet,
    TEntity next,
    long originalVersion,
    CancellationToken cancellationToken)
    where TEntity : class
  {
    AttachAsModified(dbSet, next, originalVersion);
    try
    {
      await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateConcurrencyException dbUpdateConcurrencyException)
    {
      DetachIfTracked(next);
      string id = next switch
      {
        Principal principal => principal.Id.ToString(),
        Credential credential => credential.Id.ToString(),
        _ => "?"
      };
      Type entityType = next.GetType();
      throw TranslateConcurrency(dbUpdateConcurrencyException, entityType, id, originalVersion);
    }
  }

  private void AttachAsModified<TEntity>(DbSet<TEntity> dbSet, TEntity entity, long originalVersion)
    where TEntity : class
  {
    dbSet.Attach(entity);
    EntityEntry<TEntity> entityEntry = PostgresDbContext.Entry(entity);
    entityEntry.State = EntityState.Modified;
    entityEntry.Property("Version").OriginalValue = originalVersion;
  }

  private void DetachIfTracked(object entity)
  {
    EntityEntry entityEntry = PostgresDbContext.Entry(entity);
    if (entityEntry.State != EntityState.Detached)
    {
      entityEntry.State = EntityState.Detached;
    }
  }

  private static ConcurrencyConflictException TranslateConcurrency(
    DbUpdateConcurrencyException dbUpdateConcurrencyException,
    Type entityType,
    string entityId,
    long expectedVersion)
  {
    _ = dbUpdateConcurrencyException;
    return new ConcurrencyConflictException(
      entityType,
      entityId,
      expectedVersion,
      expectedVersion + 1);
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
