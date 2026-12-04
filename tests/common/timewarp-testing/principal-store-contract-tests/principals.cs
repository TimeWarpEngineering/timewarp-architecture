#region Purpose
// Shared IPrincipalStore contract case group Principals; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

#region Design
// ShouldSkip: an interactive host without Postgres overrides this and soft-skips. CI must throw inside instead.
#endregion

namespace PrincipalStoreContract_;

public abstract class Principals
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  protected virtual bool ShouldSkip() => false;

  public async Task Add_and_get_round_trips()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);

    await principalStore.AddPrincipalAsync(principal);
    Principal? loadedPrincipal = await principalStore.GetPrincipalAsync(principal.Id);

    loadedPrincipal.ShouldNotBeNull();
    loadedPrincipal.Id.ShouldBe(principal.Id);
    loadedPrincipal.PrincipalKind.ShouldBe(PrincipalKind.Human);
    loadedPrincipal.TrustTier.ShouldBe(TrustTier.Provisional);
  }

  public async Task Duplicate_principal_id_fails()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    await Should.ThrowAsync<InvalidOperationException>(() => principalStore.AddPrincipalAsync(principal));
  }

  public async Task Update_persists_display_name_and_tier()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Agent);
    await principalStore.AddPrincipalAsync(principal);

    principal.SetDisplayName("bot");
    principal.Promote(TrustTier.Funded);
    await principalStore.UpdatePrincipalAsync(principal);

    Principal? loadedPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    loadedPrincipal.ShouldNotBeNull();
    loadedPrincipal.DisplayName.ShouldBe("bot");
    loadedPrincipal.TrustTier.ShouldBe(TrustTier.Funded);
    loadedPrincipal.Version.ShouldBe(1);
    principal.Version.ShouldBe(0);
  }

  public async Task Update_missing_principal_fails()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Service);
    await Should.ThrowAsync<InvalidOperationException>(() => principalStore.UpdatePrincipalAsync(principal));
  }

  public async Task List_principals_returns_snapshots_ordered_by_created_at()
  {
    if (ShouldSkip()) return;
    IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();

    Principal firstPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(firstPrincipal);
    await Task.Delay(TimeSpan.FromMilliseconds(5));
    Principal secondPrincipal = Principal.Create(PrincipalKind.Agent);
    await principalStore.AddPrincipalAsync(secondPrincipal);
    await Task.Delay(TimeSpan.FromMilliseconds(5));
    Principal thirdPrincipal = Principal.Create(PrincipalKind.Service);
    await principalStore.AddPrincipalAsync(thirdPrincipal);

    IReadOnlyList<Principal> list = await principalStore.ListPrincipalsAsync();

    list.Count.ShouldBe(3);
    list[0].Id.ShouldBe(firstPrincipal.Id);
    list[1].Id.ShouldBe(secondPrincipal.Id);
    list[2].Id.ShouldBe(thirdPrincipal.Id);
    ReferenceEquals(list[0], firstPrincipal).ShouldBeFalse();
  }

  public async Task List_principals_empty_store_returns_empty()
  {
    if (ShouldSkip()) return;
    IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();

    IReadOnlyList<Principal> list = await principalStore.ListPrincipalsAsync();

    list.Count.ShouldBe(0);
  }
}
