#region Purpose
// EF IProtectedSecretStore: protects with the host Data Protection provider and stores ciphertext.
#endregion

#region Design
// Registered only from PostgresDbModule, which is also the only place that calls
// PersistKeysToDbContext. The purpose argument is the Data Protection purpose, stored on the row
// and checked again before unprotect. A purpose mismatch or a CryptographicException returns null
// and logs the failure type, not the payload. Set returns Inserted or Replaced. Two first writes
// that both Add hit the name primary key; the loser detaches the added row and replaces the
// winner. Last write wins. Task 399 passes a different name and purpose through the same methods.
#endregion

namespace TimeWarp.Architecture.Secrets;

public sealed class EfProtectedSecretStore : IProtectedSecretStore
{
  private static readonly Action<ILogger, string, Exception?> LogUnprotectFailed =
    LoggerMessage.Define<string>
    (
      LogLevel.Warning,
      new EventId(1, nameof(LogUnprotectFailed)),
      "Protected secret could not be unprotected ({Reason})"
    );

  private readonly PostgresDbContext PostgresDbContext;
  private readonly IDataProtectionProvider ProtectorDataProtectionProvider;
  private readonly ILogger<EfProtectedSecretStore> Logger;

  public EfProtectedSecretStore(
    PostgresDbContext postgresDbContext,
    IDataProtectionProvider protectorDataProtectionProvider,
    ILogger<EfProtectedSecretStore> logger)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
    ProtectorDataProtectionProvider = protectorDataProtectionProvider ?? throw new ArgumentNullException(nameof(protectorDataProtectionProvider));
    Logger = logger ?? throw new ArgumentNullException(nameof(logger));
  }

  public bool StorageAvailable => true;

  public async Task<ProtectedSecretRecord?> FindAsync(string name, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    cancellationToken.ThrowIfCancellationRequested();
    ProtectedSecret? rowProtectedSecret = await PostgresDbContext.ProtectedSecretsDbSet.AsNoTracking()
      .FirstOrDefaultAsync(protectedSecret => protectedSecret.Name == name, cancellationToken)
      .ConfigureAwait(false);
    return rowProtectedSecret is null ? null : ToRecord(rowProtectedSecret);
  }

  public async Task<ProtectedSecretWrite> SetAsync(
    string name,
    string purpose,
    string plaintext,
    string suffix,
    PrincipalId setByPrincipalId,
    DateTimeOffset setAt,
    CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    if (name.Length != 54 || !Guid.TryParseExact(name.AsSpan(5, 36), "D", out Guid owner)
      || name != UserChatTargetNames.NameFor(PrincipalId.From(owner)))
    {
      return await SetUnderLockAsync(name, purpose, plaintext, suffix, setByPrincipalId, setAt, cancellationToken).ConfigureAwait(false);
    }

    return await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, PrincipalId.From(owner),
      () => SetUnderLockAsync(name, purpose, plaintext, suffix, setByPrincipalId, setAt, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  private async Task<ProtectedSecretWrite> SetUnderLockAsync(
    string name,
    string purpose,
    string plaintext,
    string suffix,
    PrincipalId setByPrincipalId,
    DateTimeOffset setAt,
    CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ArgumentException.ThrowIfNullOrWhiteSpace(purpose);
    ArgumentException.ThrowIfNullOrWhiteSpace(plaintext);
    cancellationToken.ThrowIfCancellationRequested();

    string ciphertext = ProtectorDataProtectionProvider.CreateProtector(purpose).Protect(plaintext);
    ArgumentException.ThrowIfNullOrWhiteSpace(suffix);
    ProtectedSecret? rowProtectedSecret = await PostgresDbContext.ProtectedSecretsDbSet
      .FirstOrDefaultAsync(protectedSecret => protectedSecret.Name == name, cancellationToken)
      .ConfigureAwait(false);
    if (rowProtectedSecret is not null)
    {
      rowProtectedSecret.Replace(purpose, ciphertext, suffix, setAt, setByPrincipalId);
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
      return ProtectedSecretWrite.Replaced;
    }

    PostgresDbContext.ProtectedSecretsDbSet.Add(ProtectedSecret.Create(name, purpose, ciphertext, suffix, setAt, setByPrincipalId));
    try
    {
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
      return ProtectedSecretWrite.Inserted;
    }
    catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
    {
      DetachAdded();
      ProtectedSecret? winnerProtectedSecret = await PostgresDbContext.ProtectedSecretsDbSet
        .FirstOrDefaultAsync(protectedSecret => protectedSecret.Name == name, cancellationToken)
        .ConfigureAwait(false);
      if (winnerProtectedSecret is null)
      {
        throw;
      }

      winnerProtectedSecret.Replace(purpose, ciphertext, suffix, setAt, setByPrincipalId);
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
      return ProtectedSecretWrite.Replaced;
    }
  }

  public async Task<string?> UnprotectAsync(string name, string purpose, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ArgumentException.ThrowIfNullOrWhiteSpace(purpose);
    cancellationToken.ThrowIfCancellationRequested();
    ProtectedSecret? rowProtectedSecret = await PostgresDbContext.ProtectedSecretsDbSet.AsNoTracking()
      .FirstOrDefaultAsync(protectedSecret => protectedSecret.Name == name, cancellationToken)
      .ConfigureAwait(false);
    if (rowProtectedSecret is null || !string.Equals(rowProtectedSecret.Purpose, purpose, StringComparison.Ordinal))
    {
      return null;
    }

    try
    {
      return ProtectorDataProtectionProvider.CreateProtector(purpose).Unprotect(rowProtectedSecret.Ciphertext);
    }
    catch (CryptographicException cryptographicException)
    {
      LogUnprotectFailed(Logger, cryptographicException.GetType().Name, null);
      return null;
    }
  }

  public async Task<bool> ClearAsync(string name, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    cancellationToken.ThrowIfCancellationRequested();
    ProtectedSecret? rowProtectedSecret = await PostgresDbContext.ProtectedSecretsDbSet
      .FirstOrDefaultAsync(protectedSecret => protectedSecret.Name == name, cancellationToken)
      .ConfigureAwait(false);
    if (rowProtectedSecret is null)
    {
      return false;
    }

    PostgresDbContext.ProtectedSecretsDbSet.Remove(rowProtectedSecret);
    await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    return true;
  }

  private void DetachAdded()
  {
    foreach (EntityEntry<ProtectedSecret> entityEntry in PostgresDbContext.ChangeTracker.Entries<ProtectedSecret>().ToList())
    {
      if (entityEntry.State == EntityState.Added)
      {
        entityEntry.State = EntityState.Detached;
      }
    }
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

  private static ProtectedSecretRecord ToRecord(ProtectedSecret rowProtectedSecret) =>
    new(rowProtectedSecret.Name, rowProtectedSecret.Purpose, rowProtectedSecret.Suffix, rowProtectedSecret.SetAt, rowProtectedSecret.SetByPrincipalId);
}
