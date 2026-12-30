#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:include ../assistant-chat-target-check-fakes-tests.cs
#:package Shouldly
#:property PublishAot=false
#:property UseArchitectureAttributesNamespace=true

#region Purpose
// Jaribu runfile: each checklist row appears only while its condition holds, a mark hides it,
// and clearing that condition brings the row back. Sentences stay free of setting names.
// Every Microsoft 365 row needs the host to wire Microsoft 365 (a client id), so the tests pass
// "microsoft365" as wired; a GUID tenant id is the home tenant.
// Every choice row is dismissable and points at its admin page (tasks 615 and 635). A row
// that is not dismissable is proved through the catalog overloads with a test entry: it shows
// while its condition holds, a mark is refused with 400, and a stored id for it is dropped.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Settings
{
  using System.Text.Json;
  using Microsoft.Extensions.Options;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Architecture.Features.Settings.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Application")]
  internal class AuthenticationSetupChecklistGiven
  {
    private const string PasskeyOpen = "new-passkey-accounts-open";
    private const string OfferedByDefault = "microsoft-365-offered-by-default";
    private const string ConfiguredNotOffered = "microsoft-365-configured-not-offered";
    private const string OfferedNoTenant = "microsoft-365-offered-no-tenant";
    private const string BootstrapOpen = "microsoft-365-bootstrap-open";
    private const string AnyTenant = "any-microsoft-365-tenant";
    private const string TestChoice = "test-choice";
    private const string TestValidation = "test-validation";
    private const string PasskeyHostNotAllowed = "passkey-host-not-allowed";

    private static readonly AuthenticationSetupChecklist.Entry[] TestCatalog =
    [
      new(TestChoice, "Anyone can try this.", "/Admin/Authentication", "setup-passkey-audience", Dismissable: true, static (_, _) => true),
      new(TestValidation, "Nobody outside this server can reach it.", "/Admin/AI", "setup-public-origin", Dismissable: false, static (_, _) => true),
    ];

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AuthenticationSetupChecklistGiven>();

    public static async Task FreshReadShowsOnlyOpenPasskeyAccounts()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      List<AuthenticationSetupChecklistItem> rows = await Read(inMemorySiteSettingsStore, microsoft365: false);

      rows.Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyOpen]);
      rows[0].Text.ShouldBe("Anyone can create an account with a passkey, without Microsoft 365.");
      rows[0].Anchor.ShouldBe("setup-passkey-audience");
      rows[0].PagePath.ShouldBe("/Admin/Authentication");
      rows[0].Dismissable.ShouldBeTrue();
    }

    public static async Task ClosingPasskeyAccountsRemovesThatRow()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      await Save(inMemorySiteSettingsStore, microsoft365: false, passkey: false, version: 0);

      (await Read(inMemorySiteSettingsStore, microsoft365: false)).ShouldBeEmpty();
    }

    public static async Task AdministratorsOnlyReportsLostMicrosoft365OnRead()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed(
        SiteSettings.Create(passkeyAudience: PasskeyAudience.AdministratorsOnly));

      (await Read(inMemorySiteSettingsStore, microsoft365: false)).Single().Id.ShouldBe("administrators-only-no-alternative");
    }

    public static async Task WiredHostWithTheDefaultRowOffersMicrosoft365ByDefault()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();

      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([PasskeyOpen, OfferedByDefault, OfferedNoTenant]);
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyOpen]);
    }

    public static async Task OfferedByDefaultHidesWhenMarkedAndGoesWhenSwitchedOff()
    {
      var home = Guid.Parse("00000000-0000-0000-0000-0000000000a0");
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      (await Read(inMemorySiteSettingsStore, microsoft365: true, home)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([PasskeyOpen, OfferedByDefault]);

      await Mark(inMemorySiteSettingsStore, OfferedByDefault, microsoft365: true, home);
      (await Read(inMemorySiteSettingsStore, microsoft365: true, home)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyOpen]);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBe([OfferedByDefault]);

      await Save(inMemorySiteSettingsStore, microsoft365: true, home, entra: false, passkey: true, version: 1);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBeEmpty();
      (await Read(inMemorySiteSettingsStore, microsoft365: true, home)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([PasskeyOpen, ConfiguredNotOffered]);
    }

    public static async Task ConfiguredMicrosoft365ThatIsNotOfferedShowsUntilItIsOffered()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed(SiteSettings.Create(entraSignInEnabled: false));
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([PasskeyOpen, ConfiguredNotOffered]);

      (await Read(inMemorySiteSettingsStore, microsoft365: false)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyOpen]);

      await Save(inMemorySiteSettingsStore, microsoft365: true, entra: true, passkey: false, version: 0);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([OfferedByDefault, OfferedNoTenant]);
    }

    public static async Task OfferedWithNoAcceptedOrganizationShowsUntilOneIsAccepted()
    {
      var tenant = Guid.Parse("00000000-0000-0000-0000-000000000001");
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      await Save(inMemorySiteSettingsStore, microsoft365: true, entra: true, passkey: false, version: 0);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([OfferedByDefault, OfferedNoTenant]);

      await Save(
        inMemorySiteSettingsStore,
        microsoft365: true,
        entra: true,
        passkey: false,
        tenants: [EntraAcceptedTenant.IdOnly(tenant)],
        version: 1);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([OfferedByDefault]);
    }

    public static async Task AHomeTenantMeansNoAcceptedOrganizationRowEvenWithAnEmptyList()
    {
      var home = Guid.Parse("00000000-0000-0000-0000-0000000000a0");
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed(SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts));

      (await Read(inMemorySiteSettingsStore, microsoft365: true, home)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([OfferedByDefault]);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([OfferedByDefault, OfferedNoTenant]);
    }

    public static async Task BootstrapShowsOnlyWhileSignInIsOfferedAndAnyoneCanCreateAnAccount()
    {
      var tenant = Guid.Parse("00000000-0000-0000-0000-000000000001");
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed(
        SiteSettings.Create(entraSignInEnabled: false, entraAllowBootstrap: true, passkeyAudience: PasskeyAudience.ExistingAccounts));
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([ConfiguredNotOffered]);

      await Save(
        inMemorySiteSettingsStore,
        microsoft365: true,
        entra: true,
        bootstrap: true,
        passkey: false,
        tenants: [EntraAcceptedTenant.IdOnly(tenant)],
        version: 0);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([OfferedByDefault, BootstrapOpen]);

      await Save(
        inMemorySiteSettingsStore,
        microsoft365: true,
        entra: false,
        bootstrap: true,
        passkey: false,
        tenants: [EntraAcceptedTenant.IdOnly(tenant)],
        version: 1);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([ConfiguredNotOffered]);
    }

    public static async Task AnyOrganizationShowsOnlyWhileSignInIsOfferedAndThatModeIsSelected()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed(
        SiteSettings.Create(
          entraSignInEnabled: false,
          entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any,
          passkeyAudience: PasskeyAudience.ExistingAccounts));
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([ConfiguredNotOffered]);

      await Save(
        inMemorySiteSettingsStore,
        microsoft365: true,
        entra: true,
        passkey: false,
        entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any,
        version: 0);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([OfferedByDefault, AnyTenant]);

      await Save(
        inMemorySiteSettingsStore,
        microsoft365: true,
        entra: true,
        passkey: false,
        entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Restricted,
        version: 1);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([OfferedByDefault, OfferedNoTenant]);
    }

    public static async Task MarkingIntendedHidesTheRowUntilTheConditionReturns()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      MarkAuthenticationSetupIntended.Response markedResponse = await Mark(inMemorySiteSettingsStore, PasskeyOpen, microsoft365: false);
      markedResponse.SetupChecklist.ShouldBeEmpty();
      markedResponse.Version.ShouldBe(1);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBe([PasskeyOpen]);
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).ShouldBeEmpty();

      await Save(inMemorySiteSettingsStore, microsoft365: false, passkey: false, version: 1);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBeEmpty();

      await Save(inMemorySiteSettingsStore, microsoft365: false, passkey: true, version: 2);
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyOpen]);
    }

    public static async Task MarkingARowThatIsNotShowingLeavesTheStoreUnchanged()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      OneOf<MarkAuthenticationSetupIntended.Response, SharedProblemDetails> result =
        await MarkHandler(inMemorySiteSettingsStore, microsoft365: false).Handle(
          new MarkAuthenticationSetupIntended.Command { ItemId = ConfiguredNotOffered },
          default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(400);
      result.AsT1.Title.ShouldBe("Not on the checklist");
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().Version.ShouldBe(0);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBeEmpty();
    }

    public static async Task AStaleMarkIsDroppedWhenTheReadSeesTheConditionIsGone()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed(SiteSettings.Create(entraSignInEnabled: false));
      await Mark(inMemorySiteSettingsStore, ConfiguredNotOffered, microsoft365: true);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyOpen]);

      List<AuthenticationSetupChecklistItem> after = await Read(inMemorySiteSettingsStore, microsoft365: false);
      after.Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([PasskeyOpen]);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBeEmpty();

      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([PasskeyOpen, ConfiguredNotOffered]);
    }

    public static async Task DefinitionsUsePlainSentencesAndPointAtPageControls()
    {
      string razor = await File.ReadAllTextAsync(RepoFile(
        "source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor"))
        + await File.ReadAllTextAsync(RepoFile("source/container-apps/web/projects/web-spa/features/admin/ai/pages/AiPage.razor"));
      string[] forbidden =
      [
        "PasskeyAudience",
        "AdministratorsOnly",
        "ExistingAccounts",
        "EntraSignInEnabled",
        "EntraAllowBootstrap",
        "EntraTenantAcceptanceMode",
        "SignInOptions",
      ];

      AuthenticationSetupChecklist.Definitions.Count.ShouldBe(10);
      foreach (AuthenticationSetupChecklistItem authenticationSetupChecklistItem in AuthenticationSetupChecklist.Definitions)
      {
        authenticationSetupChecklistItem.PagePath.ShouldBe(authenticationSetupChecklistItem.Id == AuthenticationSetupChecklist.AssistantNoChatTargetId ? "/Admin/AI" : "/Admin/Authentication");
        authenticationSetupChecklistItem.Dismissable.ShouldBe(authenticationSetupChecklistItem.Id != PasskeyHostNotAllowed && authenticationSetupChecklistItem.Id is not ("administrators-only-no-alternative" or "confirm-work-accounts"));
        authenticationSetupChecklistItem.Text.Count(character => character == '.').ShouldBe(1);
        authenticationSetupChecklistItem.Text.ShouldEndWith(".");
        foreach (string name in forbidden)
        {
          authenticationSetupChecklistItem.Text.ShouldNotContain(name);
        }

        razor.ShouldContain($"id=\"{authenticationSetupChecklistItem.Anchor}\"");
      }
    }

    public static Task ChecklistItemShouldRoundTripThroughJson()
    {
      AuthenticationSetupChecklistItem authenticationSetupChecklistItem = AuthenticationSetupChecklist.Definitions[0];
      string json = JsonSerializer.Serialize(authenticationSetupChecklistItem, ContractSerializationDefaults.JsonSerializerOptions);
      AuthenticationSetupChecklistItem? parsedAuthenticationSetupChecklistItem =
        JsonSerializer.Deserialize<AuthenticationSetupChecklistItem>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedAuthenticationSetupChecklistItem.ShouldNotBeNull();
      parsedAuthenticationSetupChecklistItem.Id.ShouldBe(authenticationSetupChecklistItem.Id);
      parsedAuthenticationSetupChecklistItem.Text.ShouldBe(authenticationSetupChecklistItem.Text);
      parsedAuthenticationSetupChecklistItem.Anchor.ShouldBe(authenticationSetupChecklistItem.Anchor);
      parsedAuthenticationSetupChecklistItem.PagePath.ShouldBe(authenticationSetupChecklistItem.PagePath);
      parsedAuthenticationSetupChecklistItem.Dismissable.ShouldBe(authenticationSetupChecklistItem.Dismissable);
      json.ShouldContain("\"id\"");
      json.ShouldContain("\"text\"");
      json.ShouldContain("\"pagePath\"");
      json.ShouldContain("\"anchor\"");
      json.ShouldContain("\"dismissable\"");

      AuthenticationSetupChecklistItem validationAuthenticationSetupChecklistItem = new("validation", "Something must be fixed.", "/Admin/AI", "setup-x", dismissable: false);
      AuthenticationSetupChecklistItem? parsedValidationAuthenticationSetupChecklistItem = JsonSerializer.Deserialize<AuthenticationSetupChecklistItem>(
        JsonSerializer.Serialize(validationAuthenticationSetupChecklistItem, ContractSerializationDefaults.JsonSerializerOptions),
        ContractSerializationDefaults.JsonSerializerOptions);
      parsedValidationAuthenticationSetupChecklistItem.ShouldNotBeNull().Dismissable.ShouldBeFalse();
      parsedValidationAuthenticationSetupChecklistItem.PagePath.ShouldBe("/Admin/AI");
      return Task.CompletedTask;
    }

    public static Task ARowThatIsNotDismissableShowsWithoutAMarkAndIsRefused()
    {
      var siteSettings = SiteSettings.Create();
      var authenticationWiring = new AuthenticationWiring(Microsoft365Wired: false, HomeTenantId: null);

      List<AuthenticationSetupChecklistItem> rows =
        AuthenticationSetupChecklist.Visible(siteSettings, authenticationWiring, TestCatalog);
      rows.Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([TestChoice, TestValidation]);
      rows.Single(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id == TestValidation).Dismissable.ShouldBeFalse();
      rows.Single(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id == TestValidation).PagePath.ShouldBe("/Admin/AI");

      SharedProblemDetails refusedSharedProblemDetails = AuthenticationSetupChecklist
        .MarkIntended(TestValidation, siteSettings, authenticationWiring, TestCatalog)
        .ShouldNotBeNull();
      refusedSharedProblemDetails.Status.ShouldBe(400);
      refusedSharedProblemDetails.Title.ShouldBe("Cannot be marked intended");
      siteSettings.AuthenticationSetupIntendedItemIds.ShouldBeEmpty();
      AuthenticationSetupChecklist.Visible(siteSettings, authenticationWiring, TestCatalog).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([TestChoice, TestValidation]);

      AuthenticationSetupChecklist.MarkIntended(TestChoice, siteSettings, authenticationWiring, TestCatalog).ShouldBeNull();
      siteSettings.AuthenticationSetupIntendedItemIds.ShouldBe([TestChoice]);
      AuthenticationSetupChecklist.Visible(siteSettings, authenticationWiring, TestCatalog).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([TestValidation]);
      return Task.CompletedTask;
    }

    public static Task AStoredIdForARowThatIsNotDismissableIsDroppedAndDoesNotHideIt()
    {
      var siteSettings = SiteSettings.Create();
      var authenticationWiring = new AuthenticationWiring(Microsoft365Wired: false, HomeTenantId: null);
      siteSettings.ReplaceAuthenticationSetupIntended([TestValidation]);

      AuthenticationSetupChecklist.Visible(siteSettings, authenticationWiring, TestCatalog).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id)
        .ShouldBe([TestChoice, TestValidation]);
      AuthenticationSetupChecklist.IntendedStillInEffect([TestValidation, TestChoice], siteSettings, authenticationWiring, TestCatalog)
        .ShouldBe([TestChoice]);
      return Task.CompletedTask;
    }

    public static async Task TheHandlerRefusesAnIdTheCatalogDoesNotShipAndStoresNothing()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      OneOf<MarkAuthenticationSetupIntended.Response, SharedProblemDetails> result =
        await MarkHandler(inMemorySiteSettingsStore, microsoft365: false).Handle(
          new MarkAuthenticationSetupIntended.Command { ItemId = TestValidation },
          default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(400);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().Version.ShouldBe(0);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBeEmpty();
    }

    private static async Task<InMemorySiteSettingsStore> Seed(SiteSettings? siteSettings = null)
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(siteSettings ?? SiteSettings.Create());
      return inMemorySiteSettingsStore;
    }

    private static async Task<List<AuthenticationSetupChecklistItem>> Read(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      bool microsoft365,
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId = null)
    {
      OneOf<GetSiteSettings.Response, SharedProblemDetails> result =
        await GetHandler(inMemorySiteSettingsStore, microsoft365, homeTenantId).Handle(new GetSiteSettings.Query(), default);
      result.IsT0.ShouldBeTrue();
      return result.AsT0.SetupChecklist;
    }

    private static async Task Save(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      bool microsoft365,
      long version,
      bool entra = false,
      bool bootstrap = false,
      bool passkey = true,
      EntraTenantAcceptanceMode entraTenantAcceptanceMode = EntraTenantAcceptanceMode.Restricted,
      List<EntraAcceptedTenant>? tenants = null)
    {
      await Save(inMemorySiteSettingsStore, microsoft365, null, entra, bootstrap, passkey, entraTenantAcceptanceMode, tenants, version);
    }

    private static async Task Save(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      bool microsoft365,
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId,
      bool entra,
      bool passkey,
      long version)
    {
      await Save(inMemorySiteSettingsStore, microsoft365, homeTenantId, entra, false, passkey, EntraTenantAcceptanceMode.Restricted, null, version);
    }

    private static async Task Save(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      bool microsoft365,
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId,
      bool entra,
      bool bootstrap,
      bool passkey,
      EntraTenantAcceptanceMode entraTenantAcceptanceMode,
      List<EntraAcceptedTenant>? tenants,
      long version)
    {
      UpdateSiteSettings.Command command = new()
      {
        EntraSignInEnabled = entra,
        EntraAllowBootstrap = bootstrap,
        PasskeyPromptMode = PasskeyPromptMode.Soft,
        EntraTenantAcceptanceMode = entraTenantAcceptanceMode,
        EntraAcceptedTenants = tenants ?? [],
        PasskeyAudience = passkey ? PasskeyAudience.Anyone : PasskeyAudience.ExistingAccounts,
        Version = version,
      };
      OneOf<UpdateSiteSettings.Response, SharedProblemDetails> result =
        await UpdateHandler(inMemorySiteSettingsStore, microsoft365, homeTenantId).Handle(command, default);
      result.IsT0.ShouldBeTrue(result.IsT1 ? result.AsT1.Detail : null);
    }

    private static async Task<MarkAuthenticationSetupIntended.Response> Mark(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      string itemId,
      bool microsoft365,
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId = null)
    {
      OneOf<MarkAuthenticationSetupIntended.Response, SharedProblemDetails> result =
        await MarkHandler(inMemorySiteSettingsStore, microsoft365, homeTenantId).Handle(
          new MarkAuthenticationSetupIntended.Command { ItemId = itemId },
          default);
      result.IsT0.ShouldBeTrue(result.IsT1 ? result.AsT1.Detail : null);
      return result.AsT0;
    }

    private static TimeWarp.Architecture.Features.Settings.Application.GetSiteSettings.Handler GetHandler(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      bool microsoft365,
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId = null) =>
      new(inMemorySiteSettingsStore, Wiring(microsoft365, homeTenantId), new PasskeyHostSightings(), FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);

    private static TimeWarp.Architecture.Features.Settings.Application.UpdateSiteSettings.Handler UpdateHandler(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      bool microsoft365,
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId = null) =>
      new(inMemorySiteSettingsStore, Wiring(microsoft365, homeTenantId), new PasskeyHostSightings(), FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);

    private static TimeWarp.Architecture.Features.Settings.Application.MarkAuthenticationSetupIntended.Handler MarkHandler(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      bool microsoft365,
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId = null) =>
      new(inMemorySiteSettingsStore, Wiring(microsoft365, homeTenantId), new PasskeyHostSightings(), FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);

    private static IOptions<EntraAuthenticationOptions> Wiring(bool microsoft365, [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId) =>
      Options.Create(
        new EntraAuthenticationOptions
        {
          ClientId = microsoft365 ? "00000000-0000-0000-0000-0000000000c1" : string.Empty,
          TenantId = homeTenantId?.ToString("D") ?? string.Empty,
        });

    private static string RepoFile(string relative)
    {
      DirectoryInfo? directoryInfo = new(Environment.CurrentDirectory);
      while (directoryInfo is not null)
      {
        string candidate = Path.Combine(directoryInfo.FullName, relative);
        if (File.Exists(candidate))
        {
          return candidate;
        }

        directoryInfo = directoryInfo.Parent;
      }

      throw new FileNotFoundException(relative);
    }
  }
}
