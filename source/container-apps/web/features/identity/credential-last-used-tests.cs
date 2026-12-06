#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0005;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: a concurrent MarkUsed write never beats or breaks RevokeCredential — the revoke
// handler's snapshot + Version retry absorbs a stamp that landed first, and a stamp that lands
// second is dropped by CredentialUsageRecorder; GetCredentials round-trips LastUsedAt (null = never).
#endregion

#region Design
// Handler-seam tests against a real InMemoryPrincipalStore (same posture as
// revoke-credential-concurrency-retry-tests): the two orderings are forced deterministically —
// "stamp first" by an interleaving store decorator that performs the recorder's write from inside
// the revoke handler's FIRST UpdateCredentialAsync (so the handler's in-hand snapshot is stale by
// the time it writes), "revoke first" by simply running the handler to completion before the
// recorder writes with a pre-revoke snapshot.
// StampBeforeFirstUpdateStore: Performs the recorder's stamp from inside the revoke handler's first
// Update so that handler's snapshot goes stale.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Identity
{

  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using GetCredentialsHandler = TimeWarp.Architecture.Features.Identity.Application.GetCredentials.Handler;
  using RevokeHandler = TimeWarp.Architecture.Features.Identity.Application.RevokeCredential.Handler;

  [TestTag("Concurrency")]
  internal class LastUsedVersusRevoke_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<LastUsedVersusRevoke_Given_>();

    private static readonly DateTimeOffset T0 = new(2026, 9, 23, 12, 0, 0, TimeSpan.Zero);

    public static async Task Revoke_Lands_First_Should_Drop_The_Stamp_And_Keep_The_Row_Revoked()
    {
      (InMemoryPrincipalStore inMemoryPrincipalStore, PrincipalId ownerPrincipalId, Credential targetCredential) = await SeedAsync();
      var credentialUsageRecorder = new CredentialUsageRecorder(new ManualClock(T0));
      Credential preRevokeSnapshotCredential = (await inMemoryPrincipalStore.GetCredentialAsync(targetCredential.Id))!;

      RevokeHandler revokeHandler = new(inMemoryPrincipalStore, new StubCurrentPrincipalAccessor(ownerPrincipalId));
      OneOf.OneOf<RevokeCredential.Response, SharedProblemDetails> revoked =
        await revokeHandler.Handle(new RevokeCredential.Command { CredentialId = targetCredential.Id.Value }, CancellationToken.None);
      revoked.IsT0.ShouldBeTrue();

      bool written = await credentialUsageRecorder.RecordAsync(inMemoryPrincipalStore, preRevokeSnapshotCredential);

      written.ShouldBeFalse("the stale stamp lost the Version race and is dropped, not retried");
      Credential storedCredential = (await inMemoryPrincipalStore.GetCredentialAsync(targetCredential.Id))!;
      storedCredential.IsRevoked.ShouldBeTrue();
      storedCredential.LastUsedAt.ShouldBeNull();
      storedCredential.Version.ShouldBe(1, "only the revoke wrote");
    }

    public static async Task Stamp_Lands_First_Should_Make_Revoke_Retry_And_Still_Win()
    {
      (InMemoryPrincipalStore inMemoryPrincipalStore, PrincipalId ownerPrincipalId, Credential targetCredential) = await SeedAsync();
      var credentialUsageRecorder = new CredentialUsageRecorder(new ManualClock(T0));
      var interleavingStampBeforeFirstUpdateStore = new StampBeforeFirstUpdateStore(inMemoryPrincipalStore, credentialUsageRecorder, targetCredential.Id);

      RevokeHandler revokeHandler = new(interleavingStampBeforeFirstUpdateStore, new StubCurrentPrincipalAccessor(ownerPrincipalId));
      OneOf.OneOf<RevokeCredential.Response, SharedProblemDetails> result =
        await revokeHandler.Handle(new RevokeCredential.Command { CredentialId = targetCredential.Id.Value }, CancellationToken.None);

      result.IsT0.ShouldBeTrue("one stale conflict caused by the stamp is absorbed by the revoke retry loop");
      interleavingStampBeforeFirstUpdateStore.StampWritten.ShouldBeTrue();
      interleavingStampBeforeFirstUpdateStore.UpdateAttempts.ShouldBe(2, "first attempt conflicted on the stamp, second succeeded");

      Credential storedCredential = (await inMemoryPrincipalStore.GetCredentialAsync(targetCredential.Id))!;
      storedCredential.IsRevoked.ShouldBeTrue("revoke wins");
      storedCredential.LastUsedAt.ShouldBe(T0, "the earlier stamp is retained on the revoked row");
      storedCredential.Version.ShouldBe(2);
    }

    public static async Task Request_Path_After_Revoke_Should_Not_Write()
    {
      (InMemoryPrincipalStore inMemoryPrincipalStore, PrincipalId ownerPrincipalId, Credential targetCredential) = await SeedAsync();
      var credentialUsageRecorder = new CredentialUsageRecorder(new ManualClock(T0));
      RevokeHandler revokeHandler = new(inMemoryPrincipalStore, new StubCurrentPrincipalAccessor(ownerPrincipalId));
      (await revokeHandler.Handle(new RevokeCredential.Command { CredentialId = targetCredential.Id.Value }, CancellationToken.None)).IsT0.ShouldBeTrue();

      (await credentialUsageRecorder.RecordCoalescedAsync(inMemoryPrincipalStore, targetCredential.Id)).ShouldBeFalse();
      (await inMemoryPrincipalStore.GetCredentialAsync(targetCredential.Id))!.Version.ShouldBe(1);
    }

    private static async Task<(InMemoryPrincipalStore Store, PrincipalId Owner, Credential Target)> SeedAsync()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      Principal principal = Principal.Create(PrincipalKind.Human);
      await inMemoryPrincipalStore.AddPrincipalAsync(principal);
      Credential targetCredential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [1], "Proton Pass");
      Credential siblingCredential = Credential.Create(principal.Id, CredentialType.Passkey, [2], [2]);
      await inMemoryPrincipalStore.AddCredentialAsync(targetCredential);
      await inMemoryPrincipalStore.AddCredentialAsync(siblingCredential);
      return (inMemoryPrincipalStore, principal.Id, targetCredential);
    }

    private sealed class StampBeforeFirstUpdateStore : IPrincipalStore
    {
      private readonly IPrincipalStore InnerPrincipalStore;
      private readonly CredentialUsageRecorder CredentialUsageRecorder;
      private readonly CredentialId TargetCredentialId;

      public StampBeforeFirstUpdateStore(IPrincipalStore innerPrincipalStore, CredentialUsageRecorder credentialUsageRecorder, CredentialId targetCredentialId)
      {
        InnerPrincipalStore = innerPrincipalStore;
        CredentialUsageRecorder = credentialUsageRecorder;
        TargetCredentialId = targetCredentialId;
      }

      public int UpdateAttempts { get; private set; }
      public bool StampWritten { get; private set; }

      public async Task UpdateCredentialAsync(Credential credential, CancellationToken cancellationToken = default)
      {
        UpdateAttempts++;
        if (UpdateAttempts == 1)
        {
          Credential freshCredential = (await InnerPrincipalStore.GetCredentialAsync(TargetCredentialId, cancellationToken))!;
          StampWritten = await CredentialUsageRecorder.RecordAsync(InnerPrincipalStore, freshCredential, cancellationToken);
        }

        await InnerPrincipalStore.UpdateCredentialAsync(credential, cancellationToken);
      }

      public Task AddPrincipalAsync(Principal principal, CancellationToken cancellationToken = default) => InnerPrincipalStore.AddPrincipalAsync(principal, cancellationToken);
      public Task<Principal?> GetPrincipalAsync(PrincipalId principalId, CancellationToken cancellationToken = default) => InnerPrincipalStore.GetPrincipalAsync(principalId, cancellationToken);
      public Task UpdatePrincipalAsync(Principal principal, CancellationToken cancellationToken = default) => InnerPrincipalStore.UpdatePrincipalAsync(principal, cancellationToken);
      public Task<IReadOnlyList<Principal>> ListPrincipalsAsync(CancellationToken cancellationToken = default) => InnerPrincipalStore.ListPrincipalsAsync(cancellationToken);
      public Task AddCredentialAsync(Credential credential, CancellationToken cancellationToken = default) => InnerPrincipalStore.AddCredentialAsync(credential, cancellationToken);
      public Task<Credential?> GetCredentialAsync(CredentialId credentialId, CancellationToken cancellationToken = default) => InnerPrincipalStore.GetCredentialAsync(credentialId, cancellationToken);
      public Task<Credential?> FindCredentialByHandleAsync(CredentialType credentialType, byte[] handle, CancellationToken cancellationToken = default) => InnerPrincipalStore.FindCredentialByHandleAsync(credentialType, handle, cancellationToken);
      public Task<IReadOnlyList<Credential>> ListCredentialsAsync(PrincipalId principalId, bool includeRevoked = false, CancellationToken cancellationToken = default) => InnerPrincipalStore.ListCredentialsAsync(principalId, includeRevoked, cancellationToken);
      public Task MergePrincipalAsync(PrincipalId sourcePrincipalId, PrincipalId targetPrincipalId, CancellationToken cancellationToken = default) => InnerPrincipalStore.MergePrincipalAsync(sourcePrincipalId, targetPrincipalId, cancellationToken);
    }
  }

  [TestTag("Handler")]
  internal class GetCredentialsLastUsed_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetCredentialsLastUsed_Given_>();

    public static async Task Used_And_Never_Used_Rows_Should_Round_Trip_LastUsedAt()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      Principal principal = Principal.Create(PrincipalKind.Human);
      await inMemoryPrincipalStore.AddPrincipalAsync(principal);
      Credential usedCredential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [1]);
      Credential neverUsedCredential = Credential.Create(principal.Id, CredentialType.AgentKey, [2], [2]);
      await inMemoryPrincipalStore.AddCredentialAsync(usedCredential);
      await inMemoryPrincipalStore.AddCredentialAsync(neverUsedCredential);

      DateTimeOffset stamp = new(2026, 9, 23, 12, 0, 0, TimeSpan.Zero);
      var credentialUsageRecorder = new CredentialUsageRecorder(new ManualClock(stamp));
      (await credentialUsageRecorder.RecordAsync(inMemoryPrincipalStore, (await inMemoryPrincipalStore.GetCredentialAsync(usedCredential.Id))!)).ShouldBeTrue();

      GetCredentialsHandler handler = new
      (
        inMemoryPrincipalStore,
        new StubCurrentPrincipalAccessor(principal.Id),
        Microsoft.Extensions.Options.Options.Create(new Application.SignInOptions
        {
          Methods = [SignInMethod.Passkey]
        }),
        new InMemorySiteSettingsStore(),
        new NoPermissionEvaluator()
      );
      OneOf.OneOf<GetCredentials.Response, SharedProblemDetails> result =
        await handler.Handle(new GetCredentials.Query(), CancellationToken.None);

      result.IsT0.ShouldBeTrue();
      GetCredentials.CredentialSummary usedRowCredentialSummary = result.AsT0.Credentials.Single(row => row.CredentialId == usedCredential.Id);
      GetCredentials.CredentialSummary neverUsedRowCredentialSummary = result.AsT0.Credentials.Single(row => row.CredentialId == neverUsedCredential.Id);
      usedRowCredentialSummary.LastUsedAt.ShouldBe(stamp);
      neverUsedRowCredentialSummary.LastUsedAt.ShouldBeNull();
    }
  }

  internal sealed class ManualClock : TimeProvider
  {
    private readonly DateTimeOffset Now;

    public ManualClock(DateTimeOffset now) => Now = now;

    public override DateTimeOffset GetUtcNow() => Now;
  }

  internal sealed class StubCurrentPrincipalAccessor : ICurrentPrincipalAccessor
  {
    private readonly PrincipalId? PrincipalId;

    public StubCurrentPrincipalAccessor(PrincipalId? principalId) => PrincipalId = principalId;

    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult(PrincipalId);
  }

  internal sealed class NoPermissionEvaluator : TimeWarp.Architecture.Authorization.IPermissionEvaluator
  {
    public Task<bool> HasPermissionAsync(
      PrincipalId principalId,
      string? authenticationScheme,
      string permissionId,
      CancellationToken cancellationToken = default) =>
      Task.FromResult(false);

    public Task<IReadOnlyList<string>> GetPermissionsAsync(
      PrincipalId principalId,
      string? authenticationScheme,
      CancellationToken cancellationToken = default) =>
      Task.FromResult<IReadOnlyList<string>>([]);
  }
}
