#region Purpose
// Shared IPrincipalStore contract case group AddPersistsVersionAsIs; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

#region Design
// ShouldSkip: an interactive host without Postgres overrides this and soft-skips. CI must throw inside instead.
#endregion

namespace PrincipalStoreContract_;

public abstract class AddPersistsVersionAsIs
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  protected virtual bool ShouldSkip() => false;

  public async Task Add_of_nonzero_version_snapshot_persists_that_version()
  {

    if (ShouldSkip()) return; IPrincipalStore sourcePrincipalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await sourcePrincipalStore.AddPrincipalAsync(principal);

    Principal? loadedPrincipal = await sourcePrincipalStore.GetPrincipalAsync(principal.Id);
    loadedPrincipal.ShouldNotBeNull();
    loadedPrincipal.SetDisplayName("bumped");
    await sourcePrincipalStore.UpdatePrincipalAsync(loadedPrincipal);

    Principal? v1SnapshotPrincipal = await sourcePrincipalStore.GetPrincipalAsync(principal.Id);
    v1SnapshotPrincipal.ShouldNotBeNull();
    v1SnapshotPrincipal.Version.ShouldBe(1);

    IPrincipalStore freshPrincipalStore = PrincipalStoreFactory.CreateStore();
    await freshPrincipalStore.AddPrincipalAsync(v1SnapshotPrincipal);

    Principal? reloadedPrincipal = await freshPrincipalStore.GetPrincipalAsync(principal.Id);
    reloadedPrincipal.ShouldNotBeNull();
    reloadedPrincipal.Version.ShouldBe(1);
  }
}
