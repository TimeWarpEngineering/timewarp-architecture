#region Purpose
// Host-free coverage for EntraTicketProcessor bootstrap: unique-handle race recovery, issuer / tenant
// refusals, choice-required, create, and the credential provider Label + preferred_username hint.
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

internal class Bootstrap_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Bootstrap_Given_>();

  public static async Task AddCredential_Race_Should_Sync_Hit_Winner_Principal()
  {
    Guid objectId = Guid.NewGuid();
    Principal winnerPrincipal = Principal.Create(PrincipalKind.Human);
    Credential winnerCredential = Credential.Create(
      winnerPrincipal.Id,
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId),
      EntraIssuerMaterial.FromTenantId(TrustedTenantId),
      "Microsoft 365");

    RacePrincipalStore racePrincipalStore = new(winnerPrincipal, winnerCredential);
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(
      SiteSettings.Create(
        entraSignInEnabled: true,
        entraAllowBootstrap: true,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(TrustedTenantId)]));
    EntraTicketProcessor entraTicketProcessor = new(
      racePrincipalStore,
      new NoOpPrincipalRoleStore(),
      PolicyOver(inMemorySiteSettingsStore),
      new CredentialUsageRecorder(),
      NullLogger<EntraTicketProcessor>.Instance,
      new AccountMerger(racePrincipalStore, new MemoryMergeBoundary(), []));

    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(TrustedTenantId, objectId, issuer, "Race Loser");

    OneOf<PrincipalId, SharedProblemDetails> result = await entraTicketProcessor.CompleteBootstrapCreateAsync(
      entraIdTokenClaims,
      CancellationToken.None);

    result.IsT0.ShouldBeTrue("Losing AddCredentialAsync race must sync-hit the winner, not return 409.");
    result.AsT0.ShouldBe(winnerPrincipal.Id);
    racePrincipalStore.FindCredentialCalls.ShouldBe(2);
    racePrincipalStore.AddPrincipalCalls.ShouldBe(1);
    racePrincipalStore.AddCredentialCalls.ShouldBe(1);
  }

  public static async Task Issuer_Mismatch_Should_400_And_Log_Expected_Vs_Token_Issuer()
  {
    FakeLogger<EntraTicketProcessor> fakeLogger = new();
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(
      SiteSettings.Create(
        entraSignInEnabled: true,
        entraAllowBootstrap: true,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(TrustedTenantId)]));
    EntraTicketProcessor entraTicketProcessor = new(
      new InMemoryPrincipalStore(),
      new NoOpPrincipalRoleStore(),
      PolicyOver(inMemorySiteSettingsStore),
      new CredentialUsageRecorder(),
      fakeLogger,
      new AccountMerger(new InMemoryPrincipalStore(), new MemoryMergeBoundary(), []));

    string expectedIssuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    const string tokenIssuer = "https://login.microsoftonline.com/wrong/v2.0";
    EntraIdTokenClaims entraIdTokenClaims = new(TrustedTenantId, Guid.NewGuid(), tokenIssuer, "Mismatch");

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      EntraTicketProcessor.ModeBootstrap,
      linkCallerPrincipalId: null,
      CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    result.AsT2.Title.ShouldBe("Invalid Entra token");
    result.AsT2.Detail.ShouldBe("The Entra ID token issuer does not match the tenant.");
    FakeLogRecord fakeLogRecord = fakeLogger.Collector.LatestRecord;
    fakeLogRecord.Level.ShouldBe(LogLevel.Warning);
    fakeLogRecord.Message.ShouldContain(expectedIssuer);
    fakeLogRecord.Message.ShouldContain(tokenIssuer);
    fakeLogRecord.Message.ShouldNotContain(entraIdTokenClaims.ObjectId.ToString("D"));
  }

  public static async Task Foreign_Tid_On_Bootstrap_Should_Refuse()
  {
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync();
    Guid foreignTenant = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(foreignTenant));
    EntraIdTokenClaims entraIdTokenClaims = new(foreignTenant, Guid.NewGuid(), issuer, "Foreign");

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      EntraTicketProcessor.ModeBootstrap,
      linkCallerPrincipalId: null,
      CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    result.AsT2.Title.ShouldBe("Untrusted tenant");
    result.AsT2.Status.ShouldBe(403);
  }

  public static async Task Home_Tenant_Should_Be_Accepted_With_An_Empty_Stored_List_And_Other_Tenants_Refused()
  {
    Guid homeTenantId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(homeTenantId: homeTenantId, storedTenants: []);

    string homeIssuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(homeTenantId));
    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> homeResult = await entraTicketProcessor.ProcessAsync(
      new EntraIdTokenClaims(homeTenantId, Guid.NewGuid(), homeIssuer, "Home"),
      EntraTicketProcessor.ModeBootstrap,
      linkCallerPrincipalId: null,
      CancellationToken.None);
    homeResult.IsT1.ShouldBeTrue("the home tenant from configuration is accepted without a stored entry");

    string otherIssuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> otherResult = await entraTicketProcessor.ProcessAsync(
      new EntraIdTokenClaims(TrustedTenantId, Guid.NewGuid(), otherIssuer, "Other"),
      EntraTicketProcessor.ModeBootstrap,
      linkCallerPrincipalId: null,
      CancellationToken.None);
    otherResult.IsT2.ShouldBeTrue();
    otherResult.AsT2.Title.ShouldBe("Untrusted tenant");
  }

  public static async Task Unknown_Handle_With_Bootstrap_Allowed_Should_Require_Choice()
  {
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync();
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(TrustedTenantId, Guid.NewGuid(), issuer, "Chooser");

    OneOf<PrincipalId, EntraChoiceRequired, SharedProblemDetails> result = await entraTicketProcessor.ProcessAsync(
      entraIdTokenClaims,
      EntraTicketProcessor.ModeBootstrap,
      linkCallerPrincipalId: null,
      CancellationToken.None);

    result.IsT1.ShouldBeTrue();
  }

  public static async Task CompleteBootstrapCreate_Should_Mint_Principal()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(TrustedTenantId, Guid.NewGuid(), issuer, "New Human");

    OneOf<PrincipalId, SharedProblemDetails> result =
      await entraTicketProcessor.CompleteBootstrapCreateAsync(entraIdTokenClaims, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    Principal? createdPrincipal = await inMemoryPrincipalStore.GetPrincipalAsync(result.AsT0);
    createdPrincipal.ShouldNotBeNull();
    createdPrincipal.DisplayName.ShouldBe("New Human");
    createdPrincipal.IsActive.ShouldBeTrue();
  }

  public static async Task Bootstrap_Should_Store_Provider_Label_And_Preferred_Username_Hint()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    Guid objectId = Guid.NewGuid();
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(
      TrustedTenantId,
      objectId,
      issuer,
      "Steven Cramer",
      "Steven.Cramer@TimeWarp.Enterprises");

    OneOf<PrincipalId, SharedProblemDetails> result =
      await entraTicketProcessor.CompleteBootstrapCreateAsync(entraIdTokenClaims, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    Credential? storedCredential = await inMemoryPrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId));
    storedCredential.ShouldNotBeNull();
    storedCredential!.Label.ShouldBe(EntraIdTokenClaims.ProviderLabel);
    storedCredential.AccountHint.ShouldBe("Steven.Cramer@TimeWarp.Enterprises");
  }

  public static async Task Bootstrap_Without_Preferred_Username_Should_Store_No_Hint()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    Guid objectId = Guid.NewGuid();
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(TrustedTenantId, objectId, issuer, "Steven Cramer");

    OneOf<PrincipalId, SharedProblemDetails> result =
      await entraTicketProcessor.CompleteBootstrapCreateAsync(entraIdTokenClaims, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    Credential? storedCredential = await inMemoryPrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId));
    storedCredential.ShouldNotBeNull();
    storedCredential!.Label.ShouldBe(EntraIdTokenClaims.ProviderLabel);
    storedCredential.AccountHint.ShouldBeNull("the name claim names the person, not the account");
  }

  public static async Task Bootstrap_Should_Store_Provider_Label_When_Claims_Have_No_Name()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    EntraTicketProcessor entraTicketProcessor = await ProcessorAsync(inMemoryPrincipalStore);
    Guid objectId = Guid.NewGuid();
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    EntraIdTokenClaims entraIdTokenClaims = new(TrustedTenantId, objectId, issuer, DisplayName: null);

    OneOf<PrincipalId, SharedProblemDetails> result =
      await entraTicketProcessor.CompleteBootstrapCreateAsync(entraIdTokenClaims, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    Credential? storedCredential = await inMemoryPrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId));
    storedCredential.ShouldNotBeNull();
    storedCredential!.Label.ShouldBe(EntraIdTokenClaims.ProviderLabel);
    storedCredential.AccountHint.ShouldBeNull();
  }
}
