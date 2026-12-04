#region Purpose
// Shared IPrincipalStore contract case group CallerInstanceNotAdvanced; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

#region Design
// ShouldSkip: an interactive host without Postgres overrides this and soft-skips. CI must throw inside instead.
#endregion

namespace PrincipalStoreContract_;

public abstract class CallerInstanceNotAdvanced
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  protected virtual bool ShouldSkip() => false;

  public async Task Version_unchanged_on_callers_instance_after_successful_update()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    principal.SetDisplayName("first");
    await principalStore.UpdatePrincipalAsync(principal);

    principal.Version.ShouldBe(0);
  }

  public async Task Second_update_with_same_instance_throws()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    principal.SetDisplayName("first");
    await principalStore.UpdatePrincipalAsync(principal);

    principal.SetDisplayName("second");
    await Should.ThrowAsync<ConcurrencyConflictException>(() => principalStore.UpdatePrincipalAsync(principal));
  }
}
