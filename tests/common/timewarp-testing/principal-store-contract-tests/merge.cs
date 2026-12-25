#region Purpose
// Shared IPrincipalStore contract case group Merge; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

#region Design
// ShouldSkip: an interactive host without Postgres overrides this and soft-skips. CI must throw inside instead.
#endregion

namespace PrincipalStoreContract_;

public abstract class Merge
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  protected virtual bool ShouldSkip() => false;

  public async Task Moves_active_credentials_and_retires_source()
  {
    if (ShouldSkip()) return;
    IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    sourcePrincipal.SetDisplayName("Source");
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    targetPrincipal.SetDisplayName("Target");
    await principalStore.AddPrincipalAsync(sourcePrincipal);
    await principalStore.AddPrincipalAsync(targetPrincipal);

    Credential passkeyCredential = Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [1], [2], "pk");
    Credential entraCredential = Credential.Create(sourcePrincipal.Id, CredentialType.EntraAccount, [3], [4], "m365");
    Credential revokedCredential = Credential.Create(sourcePrincipal.Id, CredentialType.AgentKey, [5], [6], "old");
    await principalStore.AddCredentialAsync(passkeyCredential);
    await principalStore.AddCredentialAsync(entraCredential);
    await principalStore.AddCredentialAsync(revokedCredential);
    Credential? loadedRevokedCredential = await principalStore.GetCredentialAsync(revokedCredential.Id);
    loadedRevokedCredential.ShouldNotBeNull();
    loadedRevokedCredential.Revoke();
    await principalStore.UpdateCredentialAsync(loadedRevokedCredential);

    await principalStore.MergePrincipalAsync(sourcePrincipal.Id, targetPrincipal.Id);

    Credential? movedPasskeyCredential = await principalStore.GetCredentialAsync(passkeyCredential.Id);
    movedPasskeyCredential.ShouldNotBeNull();
    movedPasskeyCredential.PrincipalId.ShouldBe(targetPrincipal.Id);
    movedPasskeyCredential.IsRevoked.ShouldBeFalse();

    Credential? movedEntraCredential = await principalStore.GetCredentialAsync(entraCredential.Id);
    movedEntraCredential.ShouldNotBeNull();
    movedEntraCredential.PrincipalId.ShouldBe(targetPrincipal.Id);

    Credential? stayedRevokedCredential = await principalStore.GetCredentialAsync(revokedCredential.Id);
    stayedRevokedCredential.ShouldNotBeNull();
    stayedRevokedCredential.PrincipalId.ShouldBe(sourcePrincipal.Id);
    stayedRevokedCredential.IsRevoked.ShouldBeTrue();

    Principal? retiredPrincipal = await principalStore.GetPrincipalAsync(sourcePrincipal.Id);
    retiredPrincipal.ShouldNotBeNull();
    retiredPrincipal.IsActive.ShouldBeFalse();
    retiredPrincipal.MergedIntoPrincipalId.ShouldBe(targetPrincipal.Id);
    retiredPrincipal.Version.ShouldBeGreaterThan(0);

    Principal? survivingPrincipal = await principalStore.GetPrincipalAsync(targetPrincipal.Id);
    survivingPrincipal.ShouldNotBeNull();
    survivingPrincipal.IsActive.ShouldBeTrue();
    survivingPrincipal.DisplayName.ShouldBe("Target");
    (await principalStore.ListCredentialsAsync(targetPrincipal.Id)).Count.ShouldBe(2);
  }

  public async Task Target_trust_is_max_and_empty_display_name_is_copied()
  {
    if (ShouldSkip()) return;
    IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    sourcePrincipal.SetDisplayName("Ada");
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(sourcePrincipal);
    await principalStore.AddPrincipalAsync(targetPrincipal);
    await principalStore.AddCredentialAsync(Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [1], [2]));
    Principal? loadedSourcePrincipal = await principalStore.GetPrincipalAsync(sourcePrincipal.Id);
    loadedSourcePrincipal.ShouldNotBeNull();
    loadedSourcePrincipal.Promote(TrustTier.Established);
    await principalStore.UpdatePrincipalAsync(loadedSourcePrincipal);

    await principalStore.MergePrincipalAsync(sourcePrincipal.Id, targetPrincipal.Id);

    Principal? survivingPrincipal = await principalStore.GetPrincipalAsync(targetPrincipal.Id);
    survivingPrincipal.ShouldNotBeNull();
    survivingPrincipal.TrustTier.ShouldBe(TrustTier.Established);
    survivingPrincipal.DisplayName.ShouldBe("Ada");
  }

  public async Task Second_merge_of_same_source_fails()
  {
    if (ShouldSkip()) return;
    IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    Principal firstPrincipal = Principal.Create(PrincipalKind.Human);
    Principal secondPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(sourcePrincipal);
    await principalStore.AddPrincipalAsync(firstPrincipal);
    await principalStore.AddPrincipalAsync(secondPrincipal);
    await principalStore.AddCredentialAsync(Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [1], [2]));

    await principalStore.MergePrincipalAsync(sourcePrincipal.Id, firstPrincipal.Id);
    await Should.ThrowAsync<InvalidOperationException>(() => principalStore.MergePrincipalAsync(sourcePrincipal.Id, secondPrincipal.Id));
  }

  public async Task Stale_source_update_after_merge_conflicts()
  {
    if (ShouldSkip()) return;
    IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(sourcePrincipal);
    await principalStore.AddPrincipalAsync(targetPrincipal);
    await principalStore.AddCredentialAsync(Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [1], [2]));

    Principal? stalePrincipal = await principalStore.GetPrincipalAsync(sourcePrincipal.Id);
    stalePrincipal.ShouldNotBeNull();
    await principalStore.MergePrincipalAsync(sourcePrincipal.Id, targetPrincipal.Id);

    stalePrincipal.SetDisplayName("stale");
    await Should.ThrowAsync<ConcurrencyConflictException>(() => principalStore.UpdatePrincipalAsync(stalePrincipal));
  }

  public async Task Retired_account_refuses_a_late_credential()
  {
    if (ShouldSkip()) return;
    IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(sourcePrincipal);
    await principalStore.AddPrincipalAsync(targetPrincipal);
    await principalStore.AddCredentialAsync(Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [1], [2]));
    Credential lateCredential = Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [3], [4]);

    await principalStore.MergePrincipalAsync(sourcePrincipal.Id, targetPrincipal.Id);

    await Should.ThrowAsync<InvalidOperationException>(() => principalStore.AddCredentialAsync(lateCredential));
    (await principalStore.GetCredentialAsync(lateCredential.Id)).ShouldBeNull();
  }

  public async Task Same_id_is_rejected()
  {
    if (ShouldSkip()) return;
    IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);
    await Should.ThrowAsync<ArgumentException>(() => principalStore.MergePrincipalAsync(principal.Id, principal.Id));
  }
}
