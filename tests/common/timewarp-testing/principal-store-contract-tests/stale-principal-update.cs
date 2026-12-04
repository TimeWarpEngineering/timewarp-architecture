#region Purpose
// Shared IPrincipalStore contract case group StalePrincipalUpdate; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

#region Design
// ShouldSkip: an interactive host without Postgres overrides this and soft-skips. CI must throw inside instead.
#endregion

namespace PrincipalStoreContract_;

public abstract class StalePrincipalUpdate
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  protected virtual bool ShouldSkip() => false;

  public async Task Conflicting_update_throws_with_expected_and_actual_versions()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Principal? aPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    Principal? bPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    aPrincipal.ShouldNotBeNull();
    bPrincipal.ShouldNotBeNull();

    aPrincipal.SetDisplayName("first");
    await principalStore.UpdatePrincipalAsync(aPrincipal);

    bPrincipal.SetDisplayName("second");

    ConcurrencyConflictException concurrencyConflictException =
      await Should.ThrowAsync<ConcurrencyConflictException>(() => principalStore.UpdatePrincipalAsync(bPrincipal));

    concurrencyConflictException.EntityType.ShouldBe(typeof(Principal));
    concurrencyConflictException.ExpectedVersion.ShouldBe(0);
    concurrencyConflictException.ActualVersion.ShouldBe(1);
  }

  public async Task Retry_after_reGet_succeeds()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Principal? aPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    Principal? bPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    aPrincipal.ShouldNotBeNull();
    bPrincipal.ShouldNotBeNull();

    aPrincipal.SetDisplayName("first");
    await principalStore.UpdatePrincipalAsync(aPrincipal);

    bPrincipal.SetDisplayName("second");
    await Should.ThrowAsync<ConcurrencyConflictException>(() => principalStore.UpdatePrincipalAsync(bPrincipal));

    Principal? freshPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    freshPrincipal.ShouldNotBeNull();
    freshPrincipal.SetDisplayName("second-retry");
    await principalStore.UpdatePrincipalAsync(freshPrincipal);

    Principal? finalPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    finalPrincipal.ShouldNotBeNull();
    finalPrincipal.DisplayName.ShouldBe("second-retry");
    finalPrincipal.Version.ShouldBe(2);
  }
}
