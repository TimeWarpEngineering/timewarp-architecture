#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Jaribu runfile: each checklist row appears only while its condition holds, a mark hides it,
// and clearing that condition brings the row back. Sentences stay free of setting names.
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
  using TimeWarp.Architecture.Features.Identity;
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
    private const string ConfiguredNotOffered = "microsoft-365-configured-not-offered";
    private const string OfferedNoTenant = "microsoft-365-offered-no-tenant";
    private const string BootstrapOpen = "microsoft-365-bootstrap-open";
    private const string AnyTenant = "any-microsoft-365-tenant";

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AuthenticationSetupChecklistGiven>();

    public static async Task FreshReadShowsOnlyOpenPasskeyAccounts()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      List<AuthenticationSetupChecklistItem> rows = await Read(inMemorySiteSettingsStore, microsoft365: false);

      rows.Select(row => row.Id).ShouldBe([PasskeyOpen]);
      rows[0].Text.ShouldBe("Anyone can create an account with a passkey, without Microsoft 365.");
      rows[0].Anchor.ShouldBe("setup-passkey-audience");
    }

    public static async Task ClosingPasskeyAccountsRemovesThatRow()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      await Save(inMemorySiteSettingsStore, microsoft365: false, passkey: false, version: 0);

      (await Read(inMemorySiteSettingsStore, microsoft365: false)).ShouldBeEmpty();
    }

    public static async Task AdministratorsOnlyPasskeysAlsoCloseThatRow()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed(
        SiteSettings.Create(passkeyAudience: PasskeyAudience.AdministratorsOnly));

      (await Read(inMemorySiteSettingsStore, microsoft365: false)).ShouldBeEmpty();
    }

    public static async Task ConfiguredMicrosoft365ThatIsNotOfferedShowsUntilItIsOffered()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(row => row.Id)
        .ShouldBe([PasskeyOpen, ConfiguredNotOffered]);

      (await Read(inMemorySiteSettingsStore, microsoft365: false)).Select(row => row.Id).ShouldBe([PasskeyOpen]);

      await Save(inMemorySiteSettingsStore, microsoft365: true, entra: true, passkey: false, version: 0);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(row => row.Id).ShouldBe([OfferedNoTenant]);
    }

    public static async Task OfferedWithNoAcceptedOrganizationShowsUntilOneIsAccepted()
    {
      var tenant = Guid.Parse("00000000-0000-0000-0000-000000000001");
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      await Save(inMemorySiteSettingsStore, microsoft365: false, entra: true, passkey: false, version: 0);
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).Select(row => row.Id).ShouldBe([OfferedNoTenant]);

      await Save(
        inMemorySiteSettingsStore,
        microsoft365: false,
        entra: true,
        passkey: false,
        tenants: [EntraAcceptedTenant.IdOnly(tenant)],
        version: 1);
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).ShouldBeEmpty();
    }

    public static async Task BootstrapShowsOnlyWhileSignInIsOfferedAndAnyoneCanCreateAnAccount()
    {
      var tenant = Guid.Parse("00000000-0000-0000-0000-000000000001");
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed(
        SiteSettings.Create(entraAllowBootstrap: true, passkeyAudience: PasskeyAudience.ExistingAccounts));
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).ShouldBeEmpty();

      await Save(
        inMemorySiteSettingsStore,
        microsoft365: false,
        entra: true,
        bootstrap: true,
        passkey: false,
        tenants: [EntraAcceptedTenant.IdOnly(tenant)],
        version: 0);
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).Select(row => row.Id).ShouldBe([BootstrapOpen]);

      await Save(
        inMemorySiteSettingsStore,
        microsoft365: false,
        entra: false,
        bootstrap: true,
        passkey: false,
        tenants: [EntraAcceptedTenant.IdOnly(tenant)],
        version: 1);
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).ShouldBeEmpty();
    }

    public static async Task AnyOrganizationShowsOnlyWhileSignInIsOfferedAndThatModeIsSelected()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed(
        SiteSettings.Create(
          entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any,
          passkeyAudience: PasskeyAudience.ExistingAccounts));
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).ShouldBeEmpty();

      await Save(
        inMemorySiteSettingsStore,
        microsoft365: false,
        entra: true,
        passkey: false,
        entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any,
        version: 0);
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).Select(row => row.Id).ShouldBe([AnyTenant]);

      await Save(
        inMemorySiteSettingsStore,
        microsoft365: false,
        entra: true,
        passkey: false,
        entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Restricted,
        version: 1);
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).Select(row => row.Id).ShouldBe([OfferedNoTenant]);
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
      (await Read(inMemorySiteSettingsStore, microsoft365: false)).Select(row => row.Id).ShouldBe([PasskeyOpen]);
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
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await Seed();
      await Mark(inMemorySiteSettingsStore, ConfiguredNotOffered, microsoft365: true);
      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(row => row.Id).ShouldBe([PasskeyOpen]);

      List<AuthenticationSetupChecklistItem> after = await Read(inMemorySiteSettingsStore, microsoft365: false);
      after.Select(row => row.Id).ShouldBe([PasskeyOpen]);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBeEmpty();

      (await Read(inMemorySiteSettingsStore, microsoft365: true)).Select(row => row.Id)
        .ShouldBe([PasskeyOpen, ConfiguredNotOffered]);
    }

    public static async Task DefinitionsUsePlainSentencesAndPointAtPageControls()
    {
      string razor = await File.ReadAllTextAsync(RepoFile(
        "source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor"));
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

      AuthenticationSetupChecklist.Definitions.Count.ShouldBe(5);
      foreach (AuthenticationSetupChecklistItem authenticationSetupChecklistItem in AuthenticationSetupChecklist.Definitions)
      {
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
      json.ShouldContain("\"id\"");
      json.ShouldContain("\"text\"");
      json.ShouldContain("\"anchor\"");
      return Task.CompletedTask;
    }

    private static async Task<InMemorySiteSettingsStore> Seed(SiteSettings? siteSettings = null)
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(siteSettings ?? SiteSettings.Create());
      return inMemorySiteSettingsStore;
    }

    private static async Task<List<AuthenticationSetupChecklistItem>> Read(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      bool microsoft365)
    {
      OneOf<GetSiteSettings.Response, SharedProblemDetails> result =
        await GetHandler(inMemorySiteSettingsStore, microsoft365).Handle(new GetSiteSettings.Query(), default);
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
        await UpdateHandler(inMemorySiteSettingsStore, microsoft365).Handle(command, default);
      result.IsT0.ShouldBeTrue(result.IsT1 ? result.AsT1.Detail : null);
    }

    private static async Task<MarkAuthenticationSetupIntended.Response> Mark(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      string itemId,
      bool microsoft365)
    {
      OneOf<MarkAuthenticationSetupIntended.Response, SharedProblemDetails> result =
        await MarkHandler(inMemorySiteSettingsStore, microsoft365).Handle(
          new MarkAuthenticationSetupIntended.Command { ItemId = itemId },
          default);
      result.IsT0.ShouldBeTrue(result.IsT1 ? result.AsT1.Detail : null);
      return result.AsT0;
    }

    private static TimeWarp.Architecture.Features.Settings.Application.GetSiteSettings.Handler GetHandler(InMemorySiteSettingsStore inMemorySiteSettingsStore, bool microsoft365) =>
      new(inMemorySiteSettingsStore, Options.Create(new EntraAuthenticationOptions()), Options.Create(Methods(microsoft365)));

    private static TimeWarp.Architecture.Features.Settings.Application.UpdateSiteSettings.Handler UpdateHandler(InMemorySiteSettingsStore inMemorySiteSettingsStore, bool microsoft365) =>
      new(inMemorySiteSettingsStore, Options.Create(Methods(microsoft365)));

    private static TimeWarp.Architecture.Features.Settings.Application.MarkAuthenticationSetupIntended.Handler MarkHandler(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      bool microsoft365) =>
      new(inMemorySiteSettingsStore, Options.Create(Methods(microsoft365)));

    private static SignInOptions Methods(bool microsoft365) =>
      new()
      {
        Methods = microsoft365
          ? [SignInMethod.Passkey, SignInMethod.Microsoft365]
          : [SignInMethod.Passkey],
      };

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
