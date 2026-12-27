#region Purpose
// Shared IPrincipalStore contract case group TierDemotionRace; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

namespace PrincipalStoreContract_;

public abstract class TierDemotionRace
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  public async Task Stale_update_throws_and_store_stays_at_promoted_tier()
  {
    IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Principal? aPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    Principal? bPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    aPrincipal.ShouldNotBeNull();
    bPrincipal.ShouldNotBeNull();

    aPrincipal.Promote(TrustTier.Funded);
    await principalStore.UpdatePrincipalAsync(aPrincipal);

    bPrincipal.SetDisplayName("stale writer");
    await Should.ThrowAsync<ConcurrencyConflictException>(() => principalStore.UpdatePrincipalAsync(bPrincipal));

    Principal? reloadedPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    reloadedPrincipal.ShouldNotBeNull();
    reloadedPrincipal.TrustTier.ShouldBe(TrustTier.Funded);
  }
}
