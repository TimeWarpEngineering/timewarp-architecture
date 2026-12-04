#region Purpose
// Shared IPrincipalStore contract case group CallerAheadConflict; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

#region Design
// ShouldSkip: an interactive host without Postgres overrides this and soft-skips. CI must throw inside instead.
#endregion

namespace PrincipalStoreContract_;

public abstract class CallerAheadConflict
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  protected virtual bool ShouldSkip() => false;

  public async Task Ahead_of_store_throws_with_expected_greater_than_actual()
  {

    if (ShouldSkip()) return; IPrincipalStore storeAPrincipalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await storeAPrincipalStore.AddPrincipalAsync(principal);

    Principal? loadedPrincipal = await storeAPrincipalStore.GetPrincipalAsync(principal.Id);
    loadedPrincipal.ShouldNotBeNull();
    loadedPrincipal.SetDisplayName("updated");
    await storeAPrincipalStore.UpdatePrincipalAsync(loadedPrincipal);

    Principal? aheadPrincipal = await storeAPrincipalStore.GetPrincipalAsync(principal.Id);
    aheadPrincipal.ShouldNotBeNull();
    aheadPrincipal.Version.ShouldBe(1);

    IPrincipalStore storeBPrincipalStore = PrincipalStoreFactory.CreateStore();
    await storeBPrincipalStore.AddPrincipalAsync(principal);

    ConcurrencyConflictException concurrencyConflictException =
      await Should.ThrowAsync<ConcurrencyConflictException>(() => storeBPrincipalStore.UpdatePrincipalAsync(aheadPrincipal));

    concurrencyConflictException.ExpectedVersion.ShouldBe(1);
    concurrencyConflictException.ActualVersion.ShouldBe(0);
    concurrencyConflictException.ExpectedVersion.ShouldBeGreaterThan(concurrencyConflictException.ActualVersion);
  }
}
