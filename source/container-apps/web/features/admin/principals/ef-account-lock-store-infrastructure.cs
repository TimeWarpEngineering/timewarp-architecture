#region Purpose
// Commit the account flag and its history in one transaction under the administrator guard.
#endregion

#region Design
// Acquire an exclusive target row first, in the same order as role writes and merges.
// A shared row lock would deadlock when two requests upgrade it to update the same account.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals.Infrastructure;

public sealed class AccountLockEntryConfiguration : IEntityTypeConfiguration<AccountLockEntry>
{
  public void Configure(EntityTypeBuilder<AccountLockEntry> builder)
  {
    builder.ToTable("account_locks", "identity");
    builder.HasKey(accountLockEntry => accountLockEntry.Id);
    builder.Property(accountLockEntry => accountLockEntry.PrincipalId).HasConversion(principalId => principalId.Value, value => PrincipalId.From(value));
    builder.Property(accountLockEntry => accountLockEntry.ActorPrincipalId)
      .HasConversion<Guid?>(principalId => principalId.HasValue ? principalId.Value.Value : null, value => value.HasValue ? PrincipalId.From(value.Value) : null);
    builder.Property(accountLockEntry => accountLockEntry.SubjectPrincipalId)
      .HasConversion<Guid?>(principalId => principalId.HasValue ? principalId.Value.Value : null, value => value.HasValue ? PrincipalId.From(value.Value) : null);
    builder.HasIndex(accountLockEntry => new { accountLockEntry.PrincipalId, accountLockEntry.Id });
  }
}

public sealed class EfAccountLockStore(PostgresDbContext postgresDbContext) : IAccountLockStore
{
  public Task RunAsync(PrincipalId principalId, Func<Task<AccountLockEntry?>> change, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(change);
    return PostgresSave.ExecuteAsync(postgresDbContext, async () =>
    {
      postgresDbContext.ChangeTracker.Clear();
      await postgresDbContext.Database.ExecuteSqlAsync(
        $"SELECT \"Id\" FROM identity.principals WHERE \"Id\" = {principalId.Value} FOR UPDATE", cancellationToken).ConfigureAwait(false);
      await PrincipalWriteGuard.LockRoleWritesAsync(postgresDbContext, cancellationToken).ConfigureAwait(false);
      if (await change().ConfigureAwait(false) is { } accountLockEntry)
      {
        postgresDbContext.Set<AccountLockEntry>().Add(accountLockEntry);
        await postgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
      }
    }, cancellationToken);
  }

  public Task<List<AccountLockEntry>> HistoryAsync(PrincipalId principalId, CancellationToken cancellationToken) =>
    postgresDbContext.Set<AccountLockEntry>().AsNoTracking().Where(accountLockEntry => accountLockEntry.PrincipalId == principalId)
      .OrderByDescending(accountLockEntry => accountLockEntry.Id).ToListAsync(cancellationToken);
}
