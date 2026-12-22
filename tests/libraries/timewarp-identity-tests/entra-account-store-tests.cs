#region Purpose
// Finding a revoked Entra account still returns the row, restore reuses that id, and a duplicate
// handle fails.
#endregion

namespace EntraAccountStore_;

internal class RestoreRoundTrip
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RestoreRoundTrip>();

  public static async Task Find_returns_revoked_row_then_restore_reuses_same_id()
  {
    IPrincipalStore principalStore = new InMemoryPrincipalStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Guid tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    Guid objectId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    byte[] handle = EntraAccountHandle.Encode(tenantId, objectId);
    byte[] material = EntraIssuerMaterial.FromTenantId(tenantId);
    Credential credential = Credential.Create(principal.Id, CredentialType.EntraAccount, handle, material);
    CredentialId credentialId = credential.Id;
    await principalStore.AddCredentialAsync(credential);

    Credential? storedCredential = await principalStore.GetCredentialAsync(credentialId);
    storedCredential.ShouldNotBeNull();
    storedCredential.Revoke();
    await principalStore.UpdateCredentialAsync(storedCredential);

    Credential? foundRevokedCredential = await principalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle);
    foundRevokedCredential.ShouldNotBeNull();
    foundRevokedCredential.Id.ShouldBe(credentialId);
    foundRevokedCredential.IsRevoked.ShouldBeTrue();

    foundRevokedCredential.Restore();
    await principalStore.UpdateCredentialAsync(foundRevokedCredential);

    Credential? foundRestoredCredential = await principalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle);
    foundRestoredCredential.ShouldNotBeNull();
    foundRestoredCredential.Id.ShouldBe(credentialId);
    foundRestoredCredential.IsRevoked.ShouldBeFalse();
    foundRestoredCredential.RevokedAt.ShouldBeNull();
    foundRestoredCredential.CredentialType.ShouldBe(CredentialType.EntraAccount);
    foundRestoredCredential.PublicMaterial.ShouldBe(material);
  }
}

internal class UniqueHandle
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<UniqueHandle>();

  public static async Task Duplicate_entra_handle_fails_even_when_first_is_revoked()
  {
    IPrincipalStore principalStore = new InMemoryPrincipalStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);

    Guid tenantId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    Guid objectId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    byte[] handle = EntraAccountHandle.Encode(tenantId, objectId);
    byte[] material = EntraIssuerMaterial.FromTenantId(tenantId);

    Credential firstCredential = Credential.Create(principal.Id, CredentialType.EntraAccount, handle, material);
    await principalStore.AddCredentialAsync(firstCredential);

    Credential? storedCredential = await principalStore.GetCredentialAsync(firstCredential.Id);
    storedCredential.ShouldNotBeNull();
    storedCredential.Revoke();
    await principalStore.UpdateCredentialAsync(storedCredential);

    Credential duplicateCredential = Credential.Create(
      principal.Id,
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(tenantId, objectId),
      EntraIssuerMaterial.FromTenantId(tenantId));

    await Should.ThrowAsync<InvalidOperationException>(() => principalStore.AddCredentialAsync(duplicateCredential));

    Credential? stillThereCredential = await principalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle);
    stillThereCredential.ShouldNotBeNull();
    stillThereCredential.Id.ShouldBe(firstCredential.Id);
    stillThereCredential.IsRevoked.ShouldBeTrue();
  }
}
