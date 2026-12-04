#region Purpose
// Credential.LastUsedAt / MarkUsed — null at create, monotonic, copied by Snapshot,
// persisted by the in-memory store's Update CAS.
#endregion

#region Design
// Not_Care_About_Revocation: the authentication ladder rejects a revoked credential before any
// write point runs. MarkUsed itself carries no revoke guard.
#endregion

namespace CredentialLastUsed_;

internal class MarkUsed_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MarkUsed_Should_>();

  private static readonly DateTimeOffset T0 = new(2026, 9, 23, 12, 0, 0, TimeSpan.Zero);

  public static Task Start_Null_At_Create()
  {
    Credential credential = Credential.Create(PrincipalId.New(), CredentialType.Passkey, [1], [2]);
    credential.LastUsedAt.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Set_The_Stamp_And_Report_Advance()
  {
    Credential credential = Credential.Create(PrincipalId.New(), CredentialType.Passkey, [1], [2]);

    credential.MarkUsed(T0).ShouldBeTrue();

    credential.LastUsedAt.ShouldBe(T0);
    return Task.CompletedTask;
  }

  public static Task Be_Monotonic_Ignoring_Earlier_Or_Equal_Instants()
  {
    Credential credential = Credential.Create(PrincipalId.New(), CredentialType.AgentKey, [1], [2]);
    credential.MarkUsed(T0);

    credential.MarkUsed(T0).ShouldBeFalse("same instant must not count as an advance");
    credential.MarkUsed(T0.AddMinutes(-1)).ShouldBeFalse("a stale instant must never rewind the stamp");
    credential.LastUsedAt.ShouldBe(T0);

    credential.MarkUsed(T0.AddMinutes(1)).ShouldBeTrue();
    credential.LastUsedAt.ShouldBe(T0.AddMinutes(1));
    return Task.CompletedTask;
  }

  public static Task Not_Care_About_Revocation()
  {
    Credential credential = Credential.Create(PrincipalId.New(), CredentialType.Passkey, [1], [2]);
    credential.Revoke();

    credential.MarkUsed(T0).ShouldBeTrue();
    credential.LastUsedAt.ShouldBe(T0);
    return Task.CompletedTask;
  }

  public static Task Be_Copied_By_Snapshot()
  {
    Credential credential = Credential.Create(PrincipalId.New(), CredentialType.Passkey, [1], [2]);
    credential.MarkUsed(T0);

    Credential snapshotCredential = credential.Snapshot(7);

    snapshotCredential.LastUsedAt.ShouldBe(T0);
    snapshotCredential.Version.ShouldBe(7);
    return Task.CompletedTask;
  }

  public static async Task Persist_Through_The_Store_Update_Cas()
  {
    var inMemoryPrincipalStore = new InMemoryPrincipalStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(principal);
    Credential credential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [2]);
    await inMemoryPrincipalStore.AddCredentialAsync(credential);

    Credential inHandCredential = (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!;
    inHandCredential.MarkUsed(T0);
    await inMemoryPrincipalStore.UpdateCredentialAsync(inHandCredential);

    Credential reloadedCredential = (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!;
    reloadedCredential.LastUsedAt.ShouldBe(T0);
    reloadedCredential.Version.ShouldBe(1);
    (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.Passkey, [1]))!.LastUsedAt.ShouldBe(T0);
    (await inMemoryPrincipalStore.ListCredentialsAsync(principal.Id))[0].LastUsedAt.ShouldBe(T0);
  }
}
