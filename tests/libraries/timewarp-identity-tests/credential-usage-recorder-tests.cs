#region Purpose
// CredentialUsageRecorder — per-ceremony writes every time, per-request writes are
// coalesced to one per interval per credential, and a write that loses the version race is dropped
// (no exception, no retry) so a concurrent revoke always wins.
#endregion

#region Design
// Deterministic clock: a ManualClock TimeProvider so "inside the interval" / "after the interval"
// are exact instants, not sleeps. Writes are counted through Credential.Version — the store bumps it
// by exactly one per successful Update (IPrincipalStore's Design region), so "one write" is
// "Version advanced by one", which is the observable the hot-path requirement is about.
// Drop_A_Write_That_Loses_The_Race_To_A_Revoke_Without_Throwing: Ordering A: the revoke lands first; the recorder still holds the pre-revoke snapshot.
#endregion

namespace CredentialUsageRecorder_;

internal class Record_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Record_Should_>();

  private static readonly DateTimeOffset T0 = new(2026, 9, 23, 12, 0, 0, TimeSpan.Zero);

  public static async Task Write_Every_Ceremony_Call()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Credential credential, ManualClock manualClock) = await SeedAsync();
    var credentialUsageRecorder = new CredentialUsageRecorder(manualClock, TimeSpan.FromMinutes(5));

    (await credentialUsageRecorder.RecordAsync(inMemoryPrincipalStore, (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!)).ShouldBeTrue();
    manualClock.Now = T0.AddSeconds(10);
    (await credentialUsageRecorder.RecordAsync(inMemoryPrincipalStore, (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!)).ShouldBeTrue("a sign-in is per-ceremony: no coalescing on this path");

    Credential storedCredential = (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!;
    storedCredential.LastUsedAt.ShouldBe(T0.AddSeconds(10));
    storedCredential.Version.ShouldBe(2);
  }

  public static async Task Coalesce_Two_Requests_Inside_The_Interval_To_One_Write()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Credential credential, ManualClock manualClock) = await SeedAsync();
    var credentialUsageRecorder = new CredentialUsageRecorder(manualClock, TimeSpan.FromMinutes(5));

    (await credentialUsageRecorder.RecordCoalescedAsync(inMemoryPrincipalStore, credential.Id)).ShouldBeTrue();
    manualClock.Now = T0.AddMinutes(1);
    (await credentialUsageRecorder.RecordCoalescedAsync(inMemoryPrincipalStore, credential.Id)).ShouldBeFalse("inside the interval: no store round-trip");

    Credential storedCredential = (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!;
    storedCredential.Version.ShouldBe(1, "exactly one write for two requests inside the interval");
    storedCredential.LastUsedAt.ShouldBe(T0);
  }

  public static async Task Write_Again_Once_The_Interval_Has_Elapsed()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Credential credential, ManualClock manualClock) = await SeedAsync();
    var credentialUsageRecorder = new CredentialUsageRecorder(manualClock, TimeSpan.FromMinutes(5));

    await credentialUsageRecorder.RecordCoalescedAsync(inMemoryPrincipalStore, credential.Id);
    manualClock.Now = T0.AddMinutes(5);
    (await credentialUsageRecorder.RecordCoalescedAsync(inMemoryPrincipalStore, credential.Id)).ShouldBeTrue("interval boundary is inclusive: >= interval writes");

    Credential storedCredential = (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!;
    storedCredential.Version.ShouldBe(2);
    storedCredential.LastUsedAt.ShouldBe(T0.AddMinutes(5));
  }

  public static async Task Share_The_Coalescing_Window_Between_Ceremony_And_Request_Paths()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Credential credential, ManualClock manualClock) = await SeedAsync();
    var credentialUsageRecorder = new CredentialUsageRecorder(manualClock, TimeSpan.FromMinutes(5));

    await credentialUsageRecorder.RecordAsync(inMemoryPrincipalStore, (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!);
    manualClock.Now = T0.AddSeconds(1);
    (await credentialUsageRecorder.RecordCoalescedAsync(inMemoryPrincipalStore, credential.Id)).ShouldBeFalse();

    (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!.Version.ShouldBe(1);
  }

  public static async Task Coalesce_Per_Credential_Not_Globally()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Credential firstCredential, ManualClock manualClock) = await SeedAsync();
    Credential secondCredential = Credential.Create(firstCredential.PrincipalId, CredentialType.AgentKey, [9], [9]);
    await inMemoryPrincipalStore.AddCredentialAsync(secondCredential);
    var credentialUsageRecorder = new CredentialUsageRecorder(manualClock, TimeSpan.FromMinutes(5));

    (await credentialUsageRecorder.RecordCoalescedAsync(inMemoryPrincipalStore, firstCredential.Id)).ShouldBeTrue();
    (await credentialUsageRecorder.RecordCoalescedAsync(inMemoryPrincipalStore, secondCredential.Id)).ShouldBeTrue("a different credential has its own window");
  }

  public static async Task Drop_A_Write_That_Loses_The_Race_To_A_Revoke_Without_Throwing()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Credential credential, ManualClock manualClock) = await SeedAsync();
    var credentialUsageRecorder = new CredentialUsageRecorder(manualClock, TimeSpan.FromMinutes(5));
    Credential staleSnapshotCredential = (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!;

    Credential revokingCredential = (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!;
    revokingCredential.Revoke();
    await inMemoryPrincipalStore.UpdateCredentialAsync(revokingCredential);

    bool written = await credentialUsageRecorder.RecordAsync(inMemoryPrincipalStore, staleSnapshotCredential);

    written.ShouldBeFalse("a lost version race is dropped, never retried");
    Credential storedCredential = (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!;
    storedCredential.IsRevoked.ShouldBeTrue("revoke wins");
    storedCredential.LastUsedAt.ShouldBeNull("the dropped stamp must not have been persisted");
    storedCredential.Version.ShouldBe(1, "only the revoke wrote");
  }

  public static async Task Not_Write_On_The_Request_Path_For_A_Revoked_Or_Unknown_Credential()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Credential credential, ManualClock manualClock) = await SeedAsync();
    var credentialUsageRecorder = new CredentialUsageRecorder(manualClock, TimeSpan.FromMinutes(5));
    Credential revokingCredential = (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!;
    revokingCredential.Revoke();
    await inMemoryPrincipalStore.UpdateCredentialAsync(revokingCredential);

    (await credentialUsageRecorder.RecordCoalescedAsync(inMemoryPrincipalStore, credential.Id)).ShouldBeFalse();
    (await credentialUsageRecorder.RecordCoalescedAsync(inMemoryPrincipalStore, CredentialId.New())).ShouldBeFalse("unknown id is a no-op, not an exception");

    (await inMemoryPrincipalStore.GetCredentialAsync(credential.Id))!.Version.ShouldBe(1);
  }

  public static async Task Let_Non_Race_Store_Failures_Propagate()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Credential credential, ManualClock manualClock) = await SeedAsync();
    var credentialUsageRecorder = new CredentialUsageRecorder(manualClock, TimeSpan.FromMinutes(5));
    Credential neverAddedCredential = Credential.Create(credential.PrincipalId, CredentialType.Passkey, [42], [42]);

    await Should.ThrowAsync<InvalidOperationException>(() => credentialUsageRecorder.RecordAsync(inMemoryPrincipalStore, neverAddedCredential));
  }

  public static Task Reject_A_Negative_Interval_And_Default_To_Five_Minutes()
  {
    Should.Throw<ArgumentOutOfRangeException>(() => new CredentialUsageRecorder(coalesceInterval: TimeSpan.FromSeconds(-1)));
    new CredentialUsageRecorder().CoalesceInterval.ShouldBe(TimeSpan.FromMinutes(5));
    CredentialUsageRecorder.DefaultCoalesceInterval.ShouldBe(TimeSpan.FromMinutes(5));
    return Task.CompletedTask;
  }

  private static async Task<(InMemoryPrincipalStore Store, Credential Credential, ManualClock Clock)> SeedAsync()
  {
    var inMemoryPrincipalStore = new InMemoryPrincipalStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(principal);
    Credential credential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [2]);
    await inMemoryPrincipalStore.AddCredentialAsync(credential);
    return (inMemoryPrincipalStore, credential, new ManualClock { Now = T0 });
  }

  private sealed class ManualClock : TimeProvider
  {
    public DateTimeOffset Now { get; set; }

    public override DateTimeOffset GetUtcNow() => Now;
  }
}
