#region Purpose
// Pin named lock keys and exercise contention across scopes and Postgres transactions.
#endregion

namespace AdvisoryLocks_;

internal class AdvisoryLock_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AdvisoryLock_Given_>();

  public static Task Template_names_have_distinct_keys()
  {
    string[] names = [AdvisoryLockNames.DirectorySync];
    typeof(AdvisoryLockNames).GetFields(BindingFlags.Public | BindingFlags.Static)
      .Select(fieldInfo => (string)fieldInfo.GetRawConstantValue()!).ShouldBe(names, ignoreOrder: true);
    names.Select(AdvisoryLockKeys.For).Distinct().Count().ShouldBe(names.Length);
    AdvisoryLockKeys.For(AdvisoryLockNames.DirectorySync).ShouldBe(7831286459201L);
    AdvisoryLockKeys.For("café").ShouldBe(-8858723660289998967L);
    return Task.CompletedTask;
  }

  public static async Task Local_contention_ends_with_the_owning_scope()
  {
    using AdvisoryLockRegistry advisoryLockRegistry = new();
    using InMemoryAdvisoryLock contenderInMemoryAdvisoryLock = new(advisoryLockRegistry);
    using (InMemoryAdvisoryLock ownerInMemoryAdvisoryLock = new(advisoryLockRegistry))
    {
      (await ownerInMemoryAdvisoryLock.TryEnter("first")).ShouldBeTrue();
      (await ownerInMemoryAdvisoryLock.TryEnter("first")).ShouldBeTrue();
      (await contenderInMemoryAdvisoryLock.TryEnter("first")).ShouldBeFalse();
      (await contenderInMemoryAdvisoryLock.TryEnter("second")).ShouldBeTrue();
    }

    (await contenderInMemoryAdvisoryLock.TryEnter("first")).ShouldBeTrue();
  }

  public static async Task Directory_sync_contends_with_the_legacy_integer_until_commit()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await using PostgresDbContext ownerPostgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql(connection).Options);
    await using PostgresDbContext contenderPostgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql(connection).Options);
    IAdvisoryLock advisoryLock = contenderPostgresDbContext;
    await Should.ThrowAsync<InvalidOperationException>(() => advisoryLock.TryEnter(AdvisoryLockNames.DirectorySync));
    await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction = await ownerPostgresDbContext.Database.BeginTransactionAsync();
    (await ownerPostgresDbContext.Database.SqlQuery<bool>($"SELECT pg_try_advisory_xact_lock(7831286459201) AS \"Value\"")
      .SingleAsync()).ShouldBeTrue();
    (await ownerPostgresDbContext.TryEnter(AdvisoryLockNames.DirectorySync)).ShouldBeTrue();
    await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction competingDbContextTransaction = await contenderPostgresDbContext.Database.BeginTransactionAsync();
    (await advisoryLock.TryEnter(AdvisoryLockNames.DirectorySync)).ShouldBeFalse();
    (await advisoryLock.TryEnter("other")).ShouldBeTrue();
    await Should.ThrowAsync<TimeWarp.Architecture.Features.Identity.Application.DirectoryBusyException>(() =>
      contenderPostgresDbContext.RunDirectoryAsync("tenant", _ => Task.FromResult<string?>(null), CancellationToken.None));
    await dbContextTransaction.CommitAsync();
    (await advisoryLock.TryEnter(AdvisoryLockNames.DirectorySync)).ShouldBeTrue();
    await competingDbContextTransaction.RollbackAsync();
    await ownerPostgresDbContext.RunDirectoryAsync("tenant", _ => Task.FromResult<string?>("saved"), CancellationToken.None);
    (await ownerPostgresDbContext.ReadDirectoryAsync("tenant", CancellationToken.None)).ShouldBe("saved");
  }
}
