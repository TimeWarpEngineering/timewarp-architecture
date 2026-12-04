#region Purpose
// Shared IPrincipalStore contract case group Credentials; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

#region Design
// Multi_credential_per_principal_is_allowed: Snapshot-on-get: caller's original principal is never mutated by AddCredentialAsync.
// ShouldSkip: an interactive host without Postgres overrides this and soft-skips. CI must throw inside instead.
#endregion

namespace PrincipalStoreContract_;

public abstract class Credentials
{
  protected abstract IPrincipalStoreFactory PrincipalStoreFactory { get; }

  protected virtual bool ShouldSkip() => false;

  public async Task First_credential_promotes_provisional_to_keyed()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);
    principal.TrustTier.ShouldBe(TrustTier.Provisional);

    Credential credential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [2]);
    await principalStore.AddCredentialAsync(credential);

    Principal? loadedPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    loadedPrincipal.ShouldNotBeNull();
    loadedPrincipal.TrustTier.ShouldBe(TrustTier.Keyed);
  }

  public async Task First_credential_promotes_to_keyed_even_when_quarantined()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    principal.Quarantine();
    await principalStore.AddPrincipalAsync(principal);

    await principalStore.AddCredentialAsync(Credential.Create(principal.Id, CredentialType.Passkey, [1], [2]));

    Principal? loadedPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    loadedPrincipal.ShouldNotBeNull();
    loadedPrincipal.TrustTier.ShouldBe(TrustTier.Keyed);
    loadedPrincipal.IsQuarantined.ShouldBeTrue();
    loadedPrincipal.IsActive.ShouldBeFalse();
  }

  public async Task Multi_credential_per_principal_is_allowed()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Credential passkeyCredential = Credential.Create(principal.Id, CredentialType.Passkey, [1, 1], [2, 2], "passkey");
    Credential agentKeyCredential = Credential.Create(principal.Id, CredentialType.AgentKey, [3, 3], [4, 4], "agent");

    await principalStore.AddCredentialAsync(passkeyCredential);
    await principalStore.AddCredentialAsync(agentKeyCredential);

    IReadOnlyList<Credential> list = await principalStore.ListCredentialsAsync(principal.Id);
    list.Count.ShouldBe(2);

    Principal? loadedPrincipal = await principalStore.GetPrincipalAsync(principal.Id);
    loadedPrincipal.ShouldNotBeNull();
    loadedPrincipal.TrustTier.ShouldBe(TrustTier.Keyed);
  }

  public async Task Find_by_handle_returns_match()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Agent);
    await principalStore.AddPrincipalAsync(principal);

    byte[] handle = [10, 20, 30];
    Credential credential = Credential.Create(principal.Id, CredentialType.AgentKey, handle, [40]);
    await principalStore.AddCredentialAsync(credential);

    Credential? foundCredential = await principalStore.FindCredentialByHandleAsync(CredentialType.AgentKey, [10, 20, 30]);
    foundCredential.ShouldNotBeNull();
    foundCredential.Id.ShouldBe(credential.Id);
  }

  public async Task Find_by_handle_returns_revoked_credential()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    byte[] handle = [11, 22];
    Credential credential = Credential.Create(principal.Id, CredentialType.Passkey, handle, [1]);
    await principalStore.AddCredentialAsync(credential);
    credential.Revoke();
    await principalStore.UpdateCredentialAsync(credential);

    Credential? foundCredential = await principalStore.FindCredentialByHandleAsync(CredentialType.Passkey, handle);
    foundCredential.ShouldNotBeNull();
    foundCredential.IsRevoked.ShouldBeTrue();
  }

  public async Task Duplicate_type_and_handle_fails()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    byte[] handle = [7, 7];
    await principalStore.AddCredentialAsync(Credential.Create(principal.Id, CredentialType.Passkey, handle, [1]));

    Credential duplicateCredential = Credential.Create(principal.Id, CredentialType.Passkey, handle.ToArray(), [2]);
    await Should.ThrowAsync<InvalidOperationException>(() => principalStore.AddCredentialAsync(duplicateCredential));
  }

  public async Task Same_handle_different_type_is_allowed()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    byte[] handle = [8, 8];
    await principalStore.AddCredentialAsync(Credential.Create(principal.Id, CredentialType.Passkey, handle, [1]));
    await principalStore.AddCredentialAsync(Credential.Create(principal.Id, CredentialType.AgentKey, handle.ToArray(), [2]));

    (await principalStore.ListCredentialsAsync(principal.Id)).Count.ShouldBe(2);
  }

  public async Task Missing_principal_fails_credential_add()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Credential credential = Credential.Create(PrincipalId.New(), CredentialType.Passkey, [1], [2]);
    await Should.ThrowAsync<InvalidOperationException>(() => principalStore.AddCredentialAsync(credential));
  }

  public async Task List_excludes_revoked_by_default()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Credential activeCredential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [2]);
    Credential revokedCredential = Credential.Create(principal.Id, CredentialType.Passkey, [3], [4]);
    await principalStore.AddCredentialAsync(activeCredential);
    await principalStore.AddCredentialAsync(revokedCredential);
    revokedCredential.Revoke();
    await principalStore.UpdateCredentialAsync(revokedCredential);

    IReadOnlyList<Credential> activeOnly = await principalStore.ListCredentialsAsync(principal.Id);
    activeOnly.Count.ShouldBe(1);
    activeOnly[0].Id.ShouldBe(activeCredential.Id);

    IReadOnlyList<Credential> all = await principalStore.ListCredentialsAsync(principal.Id, includeRevoked: true);
    all.Count.ShouldBe(2);
  }

  public async Task Get_credential_by_id()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Service);
    await principalStore.AddPrincipalAsync(principal);

    Credential credential = Credential.Create(principal.Id, CredentialType.AgentKey, [5], [6]);
    await principalStore.AddCredentialAsync(credential);

    Credential? loadedCredential = await principalStore.GetCredentialAsync(credential.Id);
    loadedCredential.ShouldNotBeNull();
    loadedCredential.PrincipalId.ShouldBe(principal.Id);
    loadedCredential.Id.ShouldBe(credential.Id);
  }

  public async Task Nickname_and_registered_with_round_trip_through_update()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    RegisteredWith registeredWith = new(AuthenticatorAttachment.Platform, browser: "Chrome", os: "Windows");
    Credential credential = Credential.Create(
      principal.Id,
      CredentialType.Passkey,
      [7, 7],
      [8, 8],
      label: "Proton Pass",
      nickname: "  work laptop ",
      registeredWith: registeredWith);
    await principalStore.AddCredentialAsync(credential);

    Credential? loadedCredential = await principalStore.GetCredentialAsync(credential.Id);
    loadedCredential.ShouldNotBeNull();
    loadedCredential.Label.ShouldBe("Proton Pass");
    loadedCredential.Nickname.ShouldBe("work laptop");
    loadedCredential.RegisteredWith.ShouldBe(registeredWith);
    loadedCredential.Fingerprint.ShouldBe(credential.Fingerprint);

    loadedCredential.Rename("home desktop");
    await principalStore.UpdateCredentialAsync(loadedCredential);

    Credential? renamedCredential = await principalStore.GetCredentialAsync(credential.Id);
    renamedCredential.ShouldNotBeNull();
    renamedCredential.Nickname.ShouldBe("home desktop");
    renamedCredential.Label.ShouldBe("Proton Pass");
    renamedCredential.RegisteredWith.ShouldBe(registeredWith);
    renamedCredential.Version.ShouldBe(1);
  }

  public async Task Update_missing_credential_fails()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Credential credential = Credential.Create(PrincipalId.New(), CredentialType.Passkey, [1], [2]);
    await Should.ThrowAsync<InvalidOperationException>(() => principalStore.UpdateCredentialAsync(credential));
  }

  public async Task Update_rejects_PrincipalId_reparent()
  {
    if (ShouldSkip()) return;

    IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(sourcePrincipal);
    await principalStore.AddPrincipalAsync(targetPrincipal);

    Credential credential = Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [9], [9]);
    await principalStore.AddCredentialAsync(credential);
    Credential? loadedCredential = await principalStore.GetCredentialAsync(credential.Id);
    loadedCredential.ShouldNotBeNull();
    loadedCredential.ReparentTo(targetPrincipal.Id);

    await Should.ThrowAsync<InvalidOperationException>(() => principalStore.UpdateCredentialAsync(loadedCredential));

    Credential? storedCredential = await principalStore.GetCredentialAsync(credential.Id);
    storedCredential.ShouldNotBeNull();
    storedCredential.PrincipalId.ShouldBe(sourcePrincipal.Id);
  }

  public async Task Lists_in_ascending_CreatedAt_order()
  {

    if (ShouldSkip()) return; IPrincipalStore principalStore = PrincipalStoreFactory.CreateStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Credential firstCredential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [1]);
    await Task.Delay(TimeSpan.FromMilliseconds(5));
    Credential secondCredential = Credential.Create(principal.Id, CredentialType.AgentKey, [2], [2]);
    await Task.Delay(TimeSpan.FromMilliseconds(5));
    Credential thirdCredential = Credential.Create(principal.Id, CredentialType.Passkey, [3], [3]);

    await principalStore.AddCredentialAsync(thirdCredential);
    await principalStore.AddCredentialAsync(firstCredential);
    await principalStore.AddCredentialAsync(secondCredential);

    IReadOnlyList<Credential> list = await principalStore.ListCredentialsAsync(principal.Id);

    list.Count.ShouldBe(3);
    list[0].Id.ShouldBe(firstCredential.Id);
    list[1].Id.ShouldBe(secondCredential.Id);
    list[2].Id.ShouldBe(thirdCredential.Id);
  }
}
