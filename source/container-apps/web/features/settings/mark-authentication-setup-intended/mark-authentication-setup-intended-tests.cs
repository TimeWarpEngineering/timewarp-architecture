#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

// Co-located Jaribu: authentication setup checklist over the real handlers and in-memory store.
// Run standalone: dotnet run source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs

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
      InMemorySiteSettingsStore store = await Seed();
      List<AuthenticationSetupChecklistItem> rows = await Read(store, microsoft365: false);

      rows.Select(row => row.Id).ShouldBe([PasskeyOpen]);
      rows[0].Text.ShouldBe("Anyone can create an account with a passkey.");
      rows[0].Anchor.ShouldBe("setup-allow-new-passkey-accounts");
    }

    public static async Task ClosingPasskeyAccountsRemovesThatRow()
    {
      InMemorySiteSettingsStore store = await Seed();
      await Save(store, microsoft365: false, passkey: false, version: 0);

      (await Read(store, microsoft365: false)).ShouldBeEmpty();
    }

    public static async Task ConfiguredMicrosoft365ThatIsNotOfferedShowsUntilItIsOffered()
    {
      InMemorySiteSettingsStore store = await Seed();
      (await Read(store, microsoft365: true)).Select(row => row.Id)
        .ShouldBe([PasskeyOpen, ConfiguredNotOffered]);

      (await Read(store, microsoft365: false)).Select(row => row.Id).ShouldBe([PasskeyOpen]);

      await Save(store, microsoft365: true, entra: true, passkey: false, version: 0);
      (await Read(store, microsoft365: true)).Select(row => row.Id).ShouldBe([OfferedNoTenant]);
    }

    public static async Task OfferedWithNoAcceptedOrganizationShowsUntilOneIsAccepted()
    {
      var tenant = Guid.Parse("00000000-0000-0000-0000-000000000001");
      InMemorySiteSettingsStore store = await Seed();
      await Save(store, microsoft365: false, entra: true, passkey: false, version: 0);
      (await Read(store, microsoft365: false)).Select(row => row.Id).ShouldBe([OfferedNoTenant]);

      await Save(
        store,
        microsoft365: false,
        entra: true,
        passkey: false,
        tenants: [EntraAcceptedTenant.IdOnly(tenant)],
        version: 1);
      (await Read(store, microsoft365: false)).ShouldBeEmpty();
    }

    public static async Task BootstrapShowsOnlyWhileSignInIsOfferedAndAnyoneCanCreateAnAccount()
    {
      var tenant = Guid.Parse("00000000-0000-0000-0000-000000000001");
      InMemorySiteSettingsStore store = await Seed(
        SiteSettings.Create(entraAllowBootstrap: true, allowNewPasskeyAccounts: false));
      (await Read(store, microsoft365: false)).ShouldBeEmpty();

      await Save(
        store,
        microsoft365: false,
        entra: true,
        bootstrap: true,
        passkey: false,
        tenants: [EntraAcceptedTenant.IdOnly(tenant)],
        version: 0);
      (await Read(store, microsoft365: false)).Select(row => row.Id).ShouldBe([BootstrapOpen]);

      await Save(
        store,
        microsoft365: false,
        entra: false,
        bootstrap: true,
        passkey: false,
        tenants: [EntraAcceptedTenant.IdOnly(tenant)],
        version: 1);
      (await Read(store, microsoft365: false)).ShouldBeEmpty();
    }

    public static async Task AnyOrganizationShowsOnlyWhileSignInIsOfferedAndThatModeIsSelected()
    {
      InMemorySiteSettingsStore store = await Seed(
        SiteSettings.Create(
          entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any,
          allowNewPasskeyAccounts: false));
      (await Read(store, microsoft365: false)).ShouldBeEmpty();

      await Save(
        store,
        microsoft365: false,
        entra: true,
        passkey: false,
        mode: EntraTenantAcceptanceMode.Any,
        version: 0);
      (await Read(store, microsoft365: false)).Select(row => row.Id).ShouldBe([AnyTenant]);

      await Save(
        store,
        microsoft365: false,
        entra: true,
        passkey: false,
        mode: EntraTenantAcceptanceMode.Restricted,
        version: 1);
      (await Read(store, microsoft365: false)).Select(row => row.Id).ShouldBe([OfferedNoTenant]);
    }

    public static async Task MarkingIntendedHidesTheRowUntilTheConditionReturns()
    {
      InMemorySiteSettingsStore store = await Seed();
      MarkAuthenticationSetupIntended.Response marked = await Mark(store, PasskeyOpen, microsoft365: false);
      marked.SetupChecklist.ShouldBeEmpty();
      marked.Version.ShouldBe(1);
      (await store.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBe([PasskeyOpen]);
      (await Read(store, microsoft365: false)).ShouldBeEmpty();

      await Save(store, microsoft365: false, passkey: false, version: 1);
      (await store.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBeEmpty();

      await Save(store, microsoft365: false, passkey: true, version: 2);
      (await Read(store, microsoft365: false)).Select(row => row.Id).ShouldBe([PasskeyOpen]);
    }

    public static async Task MarkingARowThatIsNotShowingLeavesTheStoreUnchanged()
    {
      InMemorySiteSettingsStore store = await Seed();
      OneOf<MarkAuthenticationSetupIntended.Response, SharedProblemDetails> result =
        await MarkHandler(store, microsoft365: false).Handle(
          new MarkAuthenticationSetupIntended.Command { ItemId = ConfiguredNotOffered },
          default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(400);
      result.AsT1.Title.ShouldBe("Not on the checklist");
      (await store.GetAsync()).ShouldNotBeNull().Version.ShouldBe(0);
      (await store.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBeEmpty();
    }

    public static async Task AStaleMarkIsDroppedWhenTheReadSeesTheConditionIsGone()
    {
      InMemorySiteSettingsStore store = await Seed();
      await Mark(store, ConfiguredNotOffered, microsoft365: true);
      (await Read(store, microsoft365: true)).Select(row => row.Id).ShouldBe([PasskeyOpen]);

      List<AuthenticationSetupChecklistItem> after = await Read(store, microsoft365: false);
      after.Select(row => row.Id).ShouldBe([PasskeyOpen]);
      (await store.GetAsync()).ShouldNotBeNull().AuthenticationSetupIntendedItemIds.ShouldBeEmpty();

      (await Read(store, microsoft365: true)).Select(row => row.Id)
        .ShouldBe([PasskeyOpen, ConfiguredNotOffered]);
    }

    public static async Task DefinitionsUsePlainSentencesAndPointAtPageControls()
    {
      string razor = await File.ReadAllTextAsync(RepoFile(
        "source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor"));
      string[] forbidden =
      [
        "AllowNewPasskeyAccounts",
        "EntraSignInEnabled",
        "EntraAllowBootstrap",
        "EntraTenantAcceptanceMode",
        "SignInOptions",
      ];

      AuthenticationSetupChecklist.Definitions.Count.ShouldBe(5);
      foreach (AuthenticationSetupChecklistItem item in AuthenticationSetupChecklist.Definitions)
      {
        item.Text.Count(character => character == '.').ShouldBe(1);
        item.Text.ShouldEndWith(".");
        foreach (string name in forbidden)
        {
          item.Text.ShouldNotContain(name);
        }

        razor.ShouldContain($"id=\"{item.Anchor}\"");
      }

    }

    public static Task ChecklistItemShouldRoundTripThroughJson()
    {
      AuthenticationSetupChecklistItem item = AuthenticationSetupChecklist.Definitions[0];
      string json = JsonSerializer.Serialize(item, ContractSerializationDefaults.Options);
      AuthenticationSetupChecklistItem? parsed =
        JsonSerializer.Deserialize<AuthenticationSetupChecklistItem>(json, ContractSerializationDefaults.Options);

      parsed.ShouldNotBeNull();
      parsed.Id.ShouldBe(item.Id);
      parsed.Text.ShouldBe(item.Text);
      parsed.Anchor.ShouldBe(item.Anchor);
      json.ShouldContain("\"id\"");
      json.ShouldContain("\"text\"");
      json.ShouldContain("\"anchor\"");
      return Task.CompletedTask;
    }

    private static async Task<InMemorySiteSettingsStore> Seed(SiteSettings? settings = null)
    {
      InMemorySiteSettingsStore store = new();
      await store.AddAsync(settings ?? SiteSettings.Create());
      return store;
    }

    private static async Task<List<AuthenticationSetupChecklistItem>> Read(
      InMemorySiteSettingsStore store,
      bool microsoft365)
    {
      OneOf<GetSiteSettings.Response, SharedProblemDetails> result =
        await GetHandler(store, microsoft365).Handle(new GetSiteSettings.Query(), default);
      result.IsT0.ShouldBeTrue();
      return result.AsT0.SetupChecklist;
    }

    private static async Task Save(
      InMemorySiteSettingsStore store,
      bool microsoft365,
      long version,
      bool entra = false,
      bool bootstrap = false,
      bool passkey = true,
      EntraTenantAcceptanceMode mode = EntraTenantAcceptanceMode.Restricted,
      List<EntraAcceptedTenant>? tenants = null)
    {
      UpdateSiteSettings.Command command = new()
      {
        EntraSignInEnabled = entra,
        EntraAllowBootstrap = bootstrap,
        PasskeyPromptMode = PasskeyPromptMode.Soft,
        EntraTenantAcceptanceMode = mode,
        EntraAcceptedTenants = tenants ?? [],
        AllowNewPasskeyAccounts = passkey,
        Version = version,
      };
      OneOf<UpdateSiteSettings.Response, SharedProblemDetails> result =
        await UpdateHandler(store, microsoft365).Handle(command, default);
      result.IsT0.ShouldBeTrue(result.IsT1 ? result.AsT1.Detail : null);
    }

    private static async Task<MarkAuthenticationSetupIntended.Response> Mark(
      InMemorySiteSettingsStore store,
      string itemId,
      bool microsoft365)
    {
      OneOf<MarkAuthenticationSetupIntended.Response, SharedProblemDetails> result =
        await MarkHandler(store, microsoft365).Handle(
          new MarkAuthenticationSetupIntended.Command { ItemId = itemId },
          default);
      result.IsT0.ShouldBeTrue(result.IsT1 ? result.AsT1.Detail : null);
      return result.AsT0;
    }

    private static TimeWarp.Architecture.Features.Settings.Application.GetSiteSettings.Handler GetHandler(InMemorySiteSettingsStore store, bool microsoft365) =>
      new(store, Options.Create(new EntraAuthenticationOptions()), Options.Create(Methods(microsoft365)));

    private static TimeWarp.Architecture.Features.Settings.Application.UpdateSiteSettings.Handler UpdateHandler(InMemorySiteSettingsStore store, bool microsoft365) =>
      new(store, Options.Create(Methods(microsoft365)));

    private static TimeWarp.Architecture.Features.Settings.Application.MarkAuthenticationSetupIntended.Handler MarkHandler(
      InMemorySiteSettingsStore store,
      bool microsoft365) =>
      new(store, Options.Create(Methods(microsoft365)));

    private static SignInOptions Methods(bool microsoft365) =>
      new()
      {
        Methods = microsoft365
          ? [SignInMethod.Passkey, SignInMethod.Microsoft365]
          : [SignInMethod.Passkey],
      };

    private static string RepoFile(string relative)
    {
      DirectoryInfo? directory = new(Environment.CurrentDirectory);
      while (directory is not null)
      {
        string candidate = Path.Combine(directory.FullName, relative);
        if (File.Exists(candidate))
        {
          return candidate;
        }

        directory = directory.Parent;
      }

      throw new FileNotFoundException(relative);
    }
  }
}
