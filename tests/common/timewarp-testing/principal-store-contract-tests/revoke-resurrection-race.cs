#region Purpose
// Shared IPrincipalStore contract case group RevokeResurrectionRace; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

#region Design
// ShouldSkip: an interactive host without Postgres overrides this and soft-skips. CI must throw inside instead.
#endregion

namespace PrincipalStoreContract_;

public abstract class RevokeResurrectionRace
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  protected virtual bool ShouldSkip() => false;

  public async Task Stale_update_after_revoke_throws_and_store_stays_revoked()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Credential credential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [2], "laptop");
    await principalStore.AddCredentialAsync(credential);

    Credential? aCredential = await principalStore.GetCredentialAsync(credential.Id);
    Credential? bCredential = await principalStore.GetCredentialAsync(credential.Id);
    aCredential.ShouldNotBeNull();
    bCredential.ShouldNotBeNull();

    aCredential.Revoke();
    await principalStore.UpdateCredentialAsync(aCredential);

    await Should.ThrowAsync<ConcurrencyConflictException>(() => principalStore.UpdateCredentialAsync(bCredential));

    Credential? reloadedCredential = await principalStore.GetCredentialAsync(credential.Id);
    reloadedCredential.ShouldNotBeNull();
    reloadedCredential.IsRevoked.ShouldBeTrue();
  }
}
