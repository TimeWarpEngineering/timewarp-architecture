#region Purpose
// Shared IPrincipalStore contract case group SnapshotSemantics; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

#region Design
// ShouldSkip: an interactive host without Postgres overrides this and soft-skips. CI must throw inside instead.
#endregion

namespace PrincipalStoreContract_;

public abstract class SnapshotSemantics
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  protected virtual bool ShouldSkip() => false;

  public async Task Get_twice_returns_distinct_but_equal_instances()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Principal? aPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    Principal? bPrincipal = await principalStore.GetPrincipalAsync(principal.Id);

    aPrincipal.ShouldNotBeNull();
    bPrincipal.ShouldNotBeNull();
    ReferenceEquals(aPrincipal, bPrincipal).ShouldBeFalse();
    aPrincipal.ShouldBe(bPrincipal);
  }

  public async Task Mutating_a_snapshot_is_invisible_until_update()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Principal? snapshotPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    snapshotPrincipal.ShouldNotBeNull();
    snapshotPrincipal.SetDisplayName("mutated");

    Principal? reloadedPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    reloadedPrincipal.ShouldNotBeNull();
    reloadedPrincipal.DisplayName.ShouldBeNull();
  }

  public async Task Credential_byte_arrays_are_independent_across_snapshots()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Credential credential = Credential.Create(principal.Id, CredentialType.Passkey, [1, 2, 3], [4, 5, 6]);
    await principalStore.AddCredentialAsync(credential);

    Credential? aCredential = await principalStore.GetCredentialAsync(credential.Id);
    Credential? bCredential = await principalStore.GetCredentialAsync(credential.Id);
    aCredential.ShouldNotBeNull();
    bCredential.ShouldNotBeNull();

    byte[] handleFromA = aCredential.Handle;
    handleFromA[0] = 99;

    bCredential.Handle[0].ShouldBe((byte)1);
  }

  public async Task Version_is_zero_after_create_and_one_after_update()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    principal.Version.ShouldBe(0);
    await principalStore.AddPrincipalAsync(principal);

    Principal? loadedPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    loadedPrincipal.ShouldNotBeNull();
    loadedPrincipal.Version.ShouldBe(0);

    loadedPrincipal.SetDisplayName("x");
    await principalStore.UpdatePrincipalAsync(loadedPrincipal);

    Principal? reloadedPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    reloadedPrincipal.ShouldNotBeNull();
    reloadedPrincipal.Version.ShouldBe(1);
  }
}
