#region Purpose
// Run Ramani's profile constraints and check the constructor EF binds for Credential.
#endregion

namespace CredentialsModelDefinition_;

internal class Definition_Given_CredentialsModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_CredentialsModel>();

  public static Task Credentials_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = CredentialsModel.Definition();

    classModelDefinition.Name.ShouldBe("credentials");
    classModelDefinition.RecordEmission.ShouldBe(global::TimeWarp.Ramani.Classes.RecordEmission.Off);
    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.ProfileApplications.ShouldHaveSingleItem().ProfileName.ShouldBe("TimeWarpDomain");
    classModelDefinition.Classes.Select(modelClass => modelClass.Name).ShouldBe(["Credential"]);
    return Task.CompletedTask;
  }

  public static Task Credential_Should_KeepPrivateConstructionAndScalarBinding()
  {
    System.Reflection.ConstructorInfo[] constructors = typeof(Credential).GetConstructors(
      System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

    constructors.ShouldAllBe(constructorInfo => constructorInfo.IsPrivate);
    constructors.Single(constructorInfo => constructorInfo.GetParameters().Length == 15)
      .GetParameters().Select(parameterInfo => parameterInfo.Name).ShouldBe([
        "id", "principalId", "credentialType", "handle", "publicMaterial", "createdAt", "revokedAt",
        "label", "nickname", "registeredAuthenticatorAttachment", "registeredBrowser", "registeredOs",
        "lastUsedAt", "accountHint", "version"]);
    return Task.CompletedTask;
  }

  public static async Task Credential_Should_RoundTripSnapshotVersion()
  {
    IPrincipalStore principalStore = new InMemoryPrincipalStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);
    Credential credential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [2]).Snapshot(7);
    credential.Version.ShouldBe(7);

    await principalStore.AddCredentialAsync(credential);
    Credential storedCredential = (await principalStore.GetCredentialAsync(credential.Id)).ShouldNotBeNull();
    storedCredential.Version.ShouldBe(7);
    storedCredential.Revoke();
    await principalStore.UpdateCredentialAsync(storedCredential);

    (await principalStore.GetCredentialAsync(credential.Id)).ShouldNotBeNull().Version.ShouldBe(8);
    await Should.ThrowAsync<ConcurrencyConflictException>(() => principalStore.UpdateCredentialAsync(credential));
  }
}
