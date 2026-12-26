#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:include ../assistant-chat-target-check-fakes-tests.cs
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: GetSiteSettings round-trip, mock factory, emptied store gets the default row, unmigrated table 503, wiring and home tenant projection.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Settings
{

  using System;
  using System.Text.Json;
  using System.Threading;
  using System.Threading.Tasks;
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Settings.GetSiteSettings;
  using GetHandler = TimeWarp.Architecture.Features.Settings.Application.GetSiteSettings.Handler;

  [TestTag("Contracts")]
  internal class GetSiteSettingsResponse_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetSiteSettingsResponse_Given_>();

    public static Task ValidResponse_Should_RoundTripThroughJson()
    {
      Guid configured = Guid.Parse("a16bcaef-ea01-44ad-be12-249a17658692");
      Guid accepted = Guid.Parse("00000000-0000-0000-0000-000000000001");
      Response response = new(
        entraSignInEnabled: true,
        entraAllowBootstrap: true,
        passkeyPromptMode: PasskeyPromptMode.Required,
        assistantName: "Zawadi",
        version: 3,
        configurationTenantId: configured.ToString("D"),
        configurationTenantDisplayName: "TimeWarp Enterprises LLC",
        configurationTenantDomain: "timewarp.engineering",
        configurationHomeTenantId: configured,
        microsoft365Wired: true,
        entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any,
        entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(accepted)],
        passkeyAudience: PasskeyAudience.ExistingAccounts);

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedResponse.ShouldNotBeNull();
      parsedResponse.EntraSignInEnabled.ShouldBeTrue();
      parsedResponse.EntraAllowBootstrap.ShouldBeTrue();
      parsedResponse.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      parsedResponse.AssistantName.ShouldBe("Zawadi");
      parsedResponse.Version.ShouldBe(3);
      parsedResponse.ConfigurationTenantId.ShouldBe(configured.ToString("D"));
      parsedResponse.ConfigurationTenantDisplayName.ShouldBe("TimeWarp Enterprises LLC");
      parsedResponse.ConfigurationTenantDomain.ShouldBe("timewarp.engineering");
      parsedResponse.ConfigurationHomeTenantId.ShouldBe(configured);
      parsedResponse.Microsoft365Wired.ShouldBeTrue();
      parsedResponse.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Any);
      parsedResponse.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(accepted)]);
      parsedResponse.PasskeyAudience.ShouldBe(PasskeyAudience.ExistingAccounts);
      json.ShouldContain("\"passkeyAudience\":\"ExistingAccounts\"");
      json.ShouldContain("passkeyPromptMode");
      json.ShouldContain("configurationTenantId");
      json.ShouldContain("entraTenantAcceptanceMode");
      json.ShouldContain("entraAcceptedTenants");
      json.ShouldContain("tenantId");
      json.ShouldNotContain("entraTrustedTenants");
      return Task.CompletedTask;
    }

    public static Task MockFactory_Should_ReturnDefaults()
    {
      Response response = GetMockResponseFactory()(new Query());
      response.EntraSignInEnabled.ShouldBeTrue();
      response.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
      return Task.CompletedTask;
    }
  }

  [TestTag("Application")]
  internal class GetSiteSettingsHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetSiteSettingsHandler_Given_>();

    public static async Task Emptied_Store_Should_Return_The_Default_Row()
    {
      EmptiableSiteSettingsStore innerEmptiableSiteSettingsStore = new();
      await innerEmptiableSiteSettingsStore.AddAsync(SiteSettings.Create(false, false, PasskeyPromptMode.Required));
      GetHandler handler = CreateHandler(SeedOnRead(innerEmptiableSiteSettingsStore), new EntraAuthenticationOptions());

      innerEmptiableSiteSettingsStore.Clear();
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.EntraSignInEnabled.ShouldBeTrue();
      result.AsT0.EntraAllowBootstrap.ShouldBeFalse();
      result.AsT0.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
      result.AsT0.AssistantName.ShouldBe(AssistantNameRules.Default);
      result.AsT0.Version.ShouldBe(0);
      (await innerEmptiableSiteSettingsStore.GetAsync()).ShouldNotBeNull();
    }

    public static async Task Unmigrated_Table_Should_Return_Unavailable()
    {
      EmptiableSiteSettingsStore innerEmptiableSiteSettingsStore = new() { ThrowUndefinedTable = true };
      GetHandler handler = CreateHandler(SeedOnRead(innerEmptiableSiteSettingsStore), new EntraAuthenticationOptions());

      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(503);
      result.AsT1.Title.ShouldBe("Site settings unavailable");
    }

    public static async Task Snapshot_Should_Include_Configuration_Tenant_And_Wiring()
    {
      Guid configured = Guid.Parse("a16bcaef-ea01-44ad-be12-249a17658692");
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(true, true, PasskeyPromptMode.Soft));
      GetHandler handler = CreateHandler(
        inMemorySiteSettingsStore,
        new EntraAuthenticationOptions
        {
          ClientId = "00000000-0000-0000-0000-0000000000c1",
          TenantId = configured.ToString("D"),
          TenantDisplayName = "TimeWarp Enterprises LLC",
          TenantDomain = "timewarp.engineering"
        });
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), default);
      result.IsT0.ShouldBeTrue();
      result.AsT0.EntraSignInEnabled.ShouldBeTrue();
      result.AsT0.ConfigurationTenantId.ShouldBe(configured.ToString("D"));
      result.AsT0.ConfigurationTenantDisplayName.ShouldBe("TimeWarp Enterprises LLC");
      result.AsT0.ConfigurationTenantDomain.ShouldBe("timewarp.engineering");
      result.AsT0.ConfigurationHomeTenantId.ShouldBe(configured);
      result.AsT0.Microsoft365Wired.ShouldBeTrue();
    }

    public static async Task Unwired_Organizations_Snapshot_Should_Have_No_Home_Tenant()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      GetHandler handler = CreateHandler(
        inMemorySiteSettingsStore,
        new EntraAuthenticationOptions { TenantId = "organizations" });
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), default);
      result.IsT0.ShouldBeTrue();
      result.AsT0.ConfigurationHomeTenantId.ShouldBeNull();
      result.AsT0.Microsoft365Wired.ShouldBeFalse();
    }

    public static async Task Snapshot_Should_Carry_The_Answer_Scope_And_Its_Default()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(
        SiteSettings.Create(assistantScopeMode: AssistantScopeMode.Off, scopeInstructions: "  Only the counter.  "));
      GetHandler handler = CreateHandler(inMemorySiteSettingsStore, new EntraAuthenticationOptions());

      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
      result.AsT0.ScopeInstructions.ShouldBe("Only the counter.");
      result.AsT0.DefaultScopeInstructions.ShouldBe(AssistantScopeDefaults.Instructions);
    }

    public static async Task Default_Row_Should_Be_Scoped_With_Empty_Text()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      GetHandler handler = CreateHandler(inMemorySiteSettingsStore, new EntraAuthenticationOptions());

      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AssistantScopeMode.ShouldBe(AssistantScopeMode.InstructionsOnly);
      result.AsT0.ScopeInstructions.ShouldBe("");
    }

    private static GetHandler CreateHandler(
      ISiteSettingsStore siteSettingsStore,
      EntraAuthenticationOptions entraAuthenticationOptions) =>
      new(siteSettingsStore, Options.Create(entraAuthenticationOptions), new TimeWarp.Architecture.Abstractions.PasskeyHostSightings(), Application.FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);

    private static SeedOnReadSiteSettingsStore SeedOnRead(ISiteSettingsStore innerSiteSettingsStore) =>
      new(
        innerSiteSettingsStore,
        new SiteSettingsSeeder(innerSiteSettingsStore),
        NullLogger<SeedOnReadSiteSettingsStore>.Instance);
  }

  internal sealed class EmptiableSiteSettingsStore : ISiteSettingsStore
  {
    private InMemorySiteSettingsStore CurrentInMemorySiteSettingsStore = new();

    public bool ThrowUndefinedTable { get; set; }

    public void Clear() => CurrentInMemorySiteSettingsStore = new InMemorySiteSettingsStore();

    public Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default) =>
      ThrowUndefinedTable
        ? throw new InvalidOperationException("42P01: relation \"identity.site_settings\" does not exist")
        : CurrentInMemorySiteSettingsStore.GetAsync(cancellationToken);

    public Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
      CurrentInMemorySiteSettingsStore.AddAsync(siteSettings, cancellationToken);

    public Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
      CurrentInMemorySiteSettingsStore.UpdateAsync(siteSettings, cancellationToken);
  }
}
