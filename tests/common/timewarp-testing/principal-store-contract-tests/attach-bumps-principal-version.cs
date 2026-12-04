#region Purpose
// Shared IPrincipalStore contract case group AttachBumpsPrincipalVersion; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

#region Design
// ShouldSkip: an interactive host without Postgres overrides this and soft-skips. CI must throw inside instead.
#endregion

namespace PrincipalStoreContract_;

public abstract class AttachBumpsPrincipalVersion
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  protected virtual bool ShouldSkip() => false;

  public async Task Pre_attach_snapshot_update_conflicts_after_first_credential()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Principal? preAttachPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    preAttachPrincipal.ShouldNotBeNull();

    Credential credential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [2]);
    await principalStore.AddCredentialAsync(credential);

    preAttachPrincipal.SetDisplayName("stale");
    await Should.ThrowAsync<ConcurrencyConflictException>(() => principalStore.UpdatePrincipalAsync(preAttachPrincipal));
  }

  public async Task Second_credential_add_does_not_bump_version_again()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    await principalStore.AddCredentialAsync(Credential.Create(principal.Id, CredentialType.Passkey, [1], [2]));
    Principal? afterFirstPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    afterFirstPrincipal.ShouldNotBeNull();
    afterFirstPrincipal.Version.ShouldBe(1);
    afterFirstPrincipal.TrustTier.ShouldBe(TrustTier.Keyed);

    await principalStore.AddCredentialAsync(Credential.Create(principal.Id, CredentialType.AgentKey, [3], [4]));
    Principal? afterSecondPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    afterSecondPrincipal.ShouldNotBeNull();
    afterSecondPrincipal.Version.ShouldBe(1);
  }
}
