#region Purpose
// Host-free coverage for the last-used stamp on every Entra sign-in / link and the sync-hit account
// hint refresh.
#endregion

#region Design
// Fake IPrincipalStore: first Find misses, AddPrincipal succeeds, AddCredential throws
// InvalidOperationException, re-Find returns the winner credential — processor must sync-hit the
// winner PrincipalId (not 409). Losing AddPrincipal row is abandoned (no delete-principal port).
// Last-used tests pin the recorder's clock (ManualClock) and advance it between sign-ins: a stamp that
// does not advance is not written, so the hint + stamp single-write is asserted as exactly one
// Version bump per sign-in on InMemoryPrincipalStore.
#endregion

namespace EntraTicketProcessor_;

using static EntraTicketProcessor_.EntraTicketProcessorFixture;

internal class LastUsed_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<LastUsed_Given_>();

  public static async Task Sync_Hit_Should_Refresh_Account_Hint_And_Keep_It_When_Claim_Absent()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(ownerPrincipal);
    Guid objectId = Guid.NewGuid();
    byte[] handle = EntraAccountHandle.Encode(TrustedTenantId, objectId);
    await inMemoryPrincipalStore.AddCredentialAsync(
      Credential.Create(
        ownerPrincipal.Id,
        CredentialType.EntraAccount,
        handle,
        EntraIssuerMaterial.FromTenantId(TrustedTenantId),
        EntraIdTokenClaims.ProviderLabel));
    ManualClock manualClock = new(T0);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore, manualClock);
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> signedIn = await entraTicketProcessor.ProcessAsync(
      new EntraIdTokenClaims(TrustedTenantId, objectId, issuer, "Steven Cramer", "steve@contoso.com"),
      EntraTicketProcessor.ModeBootstrap,
      linkCallerPrincipalId: null,
      CancellationToken.None);

    signedIn.IsT0.ShouldBeTrue();
    signedIn.AsT0.ShouldBe(ownerPrincipal.Id);
    Credential? refreshedCredential = await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle);
    refreshedCredential!.AccountHint.ShouldBe("steve@contoso.com", "sign-in backfills a pre-250 link");
    long versionAfterRefresh = refreshedCredential.Version;

    manualClock.Advance(TimeSpan.FromMinutes(1));
    (await entraTicketProcessor.ProcessAsync(
      new EntraIdTokenClaims(TrustedTenantId, objectId, issuer, "Steven Cramer", "steve@contoso.com"),
      EntraTicketProcessor.ModeBootstrap,
      linkCallerPrincipalId: null,
      CancellationToken.None)).IsT0.ShouldBeTrue();
    (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!
      .Version.ShouldBe(versionAfterRefresh + 1, "an unchanged hint adds no write beyond the stamp");

    manualClock.Advance(TimeSpan.FromMinutes(1));
    (await entraTicketProcessor.ProcessAsync(
      new EntraIdTokenClaims(TrustedTenantId, objectId, issuer, "Steven Cramer"),
      EntraTicketProcessor.ModeBootstrap,
      linkCallerPrincipalId: null,
      CancellationToken.None)).IsT0.ShouldBeTrue();
    (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!
      .AccountHint.ShouldBe("steve@contoso.com");

    manualClock.Advance(TimeSpan.FromMinutes(1));
    (await entraTicketProcessor.ProcessAsync(
      new EntraIdTokenClaims(TrustedTenantId, objectId, issuer, "Steven Cramer", "steven@contoso.com"),
      EntraTicketProcessor.ModeBootstrap,
      linkCallerPrincipalId: null,
      CancellationToken.None)).IsT0.ShouldBeTrue();
    (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!
      .AccountHint.ShouldBe("steven@contoso.com");
  }

  public static async Task Sync_Hit_Should_Stamp_Last_Used_And_Advance_On_Next_Sign_In()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(ownerPrincipal);
    Guid objectId = Guid.NewGuid();
    byte[] handle = await AddEntraCredentialAsync(inMemoryPrincipalStore, ownerPrincipal.Id, objectId, "steve@contoso.com");
    ManualClock manualClock = new(T0);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore, manualClock);
    EntraIdTokenClaims entraIdTokenClaims = Claims(objectId, "steve@contoso.com");

    (await entraTicketProcessor.ProcessAsync(entraIdTokenClaims, EntraTicketProcessor.ModeBootstrap, null, CancellationToken.None))
      .IsT0.ShouldBeTrue();
    (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!
      .LastUsedAt.ShouldBe(T0, "Microsoft 365 sign-in on an existing link stamps last-used");

    manualClock.Advance(TimeSpan.FromHours(1));
    (await entraTicketProcessor.ProcessAsync(entraIdTokenClaims, EntraTicketProcessor.ModeBootstrap, null, CancellationToken.None))
      .IsT0.ShouldBeTrue();
    (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!
      .LastUsedAt.ShouldBe(T0.AddHours(1), "a second sign-in advances the stamp");
  }

  public static async Task Sync_Hit_Should_Persist_Hint_And_Stamp_In_One_Write()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(ownerPrincipal);
    Guid objectId = Guid.NewGuid();
    byte[] handle = await AddEntraCredentialAsync(inMemoryPrincipalStore, ownerPrincipal.Id, objectId, accountHint: null);
    long versionBefore = (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!
      .Version;
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);

    (await entraTicketProcessor.ProcessAsync(
      Claims(objectId, "steve@contoso.com"),
      EntraTicketProcessor.ModeBootstrap,
      null,
      CancellationToken.None)).IsT0.ShouldBeTrue();

    Credential storedCredential = (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!;
    storedCredential.AccountHint.ShouldBe("steve@contoso.com");
    storedCredential.LastUsedAt.ShouldBe(T0);
    storedCredential.Version.ShouldBe(versionBefore + 1, "hint refresh and last-used stamp persist in one UPDATE");
  }

  public static async Task Bootstrap_Create_On_Already_Linked_Handle_Should_Stamp_Last_Used()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(ownerPrincipal);
    Guid objectId = Guid.NewGuid();
    byte[] handle = await AddEntraCredentialAsync(inMemoryPrincipalStore, ownerPrincipal.Id, objectId, "steve@contoso.com");
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);

    OneOf<PrincipalId, SharedProblemDetails> result = await entraTicketProcessor.CompleteBootstrapCreateAsync(
      Claims(objectId, "steve@contoso.com"),
      CancellationToken.None);

    result.AsT0.ShouldBe(ownerPrincipal.Id);
    (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!
      .LastUsedAt.ShouldBe(T0);
  }

  public static async Task Link_And_Bootstrap_Mint_Should_Stamp_Last_Used()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(callerPrincipal);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    Guid linkedObjectId = Guid.NewGuid();
    Guid mintedObjectId = Guid.NewGuid();

    (await entraTicketProcessor.ProcessAsync(
      Claims(linkedObjectId, "steve@contoso.com"),
      EntraTicketProcessor.ModeLink,
      callerPrincipal.Id,
      CancellationToken.None)).IsT0.ShouldBeTrue();
    (await entraTicketProcessor.CompleteBootstrapCreateAsync(
      Claims(mintedObjectId, "new@contoso.com"),
      CancellationToken.None)).IsT0.ShouldBeTrue();

    (await inMemoryPrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, linkedObjectId)))!.LastUsedAt.ShouldBe(T0, "linking stamps");
    (await inMemoryPrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, mintedObjectId)))!.LastUsedAt.ShouldBe(T0, "bootstrap mint stamps");
  }

  public static async Task Link_Merge_Of_Foreign_Owner_Should_Stamp_Last_Used()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(ownerPrincipal);
    await inMemoryPrincipalStore.AddPrincipalAsync(callerPrincipal);
    Guid objectId = Guid.NewGuid();
    byte[] handle = await AddEntraCredentialAsync(inMemoryPrincipalStore, ownerPrincipal.Id, objectId, accountHint: null);
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);

    (await entraTicketProcessor.ProcessAsync(
      Claims(objectId, "steve@contoso.com"),
      EntraTicketProcessor.ModeLink,
      callerPrincipal.Id,
      CancellationToken.None, ownerPrincipal.Id)).AsT0.ShouldBe(callerPrincipal.Id);

    Credential storedCredential = (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!;
    storedCredential.PrincipalId.ShouldBe(callerPrincipal.Id);
    storedCredential.LastUsedAt.ShouldBe(T0);
    storedCredential.AccountHint.ShouldBe("steve@contoso.com");
  }

  public static async Task Quarantined_Principal_Should_Not_Stamp_Last_Used()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    ownerPrincipal.Quarantine();
    await inMemoryPrincipalStore.AddPrincipalAsync(ownerPrincipal);
    Guid objectId = Guid.NewGuid();
    byte[] handle = await AddEntraCredentialAsync(inMemoryPrincipalStore, ownerPrincipal.Id, objectId, "steve@contoso.com");
    long versionBefore = (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!
      .Version;
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> signIn = await entraTicketProcessor.ProcessAsync(
      Claims(objectId, "renamed@contoso.com"),
      EntraTicketProcessor.ModeBootstrap,
      null,
      CancellationToken.None);
    OneOf<PrincipalId, SharedProblemDetails> bootstrap = await entraTicketProcessor.CompleteBootstrapCreateAsync(
      Claims(objectId, "renamed@contoso.com"),
      CancellationToken.None);

    signIn.IsT2.ShouldBeTrue();
    bootstrap.IsT1.ShouldBeTrue();
    Credential storedCredential = (await inMemoryPrincipalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount, handle))!;
    storedCredential.LastUsedAt.ShouldBeNull("a quarantined principal never stamps");
    storedCredential.AccountHint.ShouldBe("steve@contoso.com");
    storedCredential.Version.ShouldBe(versionBefore);

    Principal principal = (await inMemoryPrincipalStore.GetPrincipalAsync(ownerPrincipal.Id))!;
    principal.ClearQuarantine();
    await inMemoryPrincipalStore.UpdatePrincipalAsync(principal);
    (await entraTicketProcessor.ProcessAsync(
      Claims(objectId, "renamed@contoso.com"), EntraTicketProcessor.ModeBootstrap, null, CancellationToken.None))
      .AsT0.ShouldBe(ownerPrincipal.Id);
  }
}
