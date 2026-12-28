#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:include ../assistant-chat-target-check-fakes-tests.cs
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: UpdateSiteSettings validator (passkey mode, accepted tenants),
// emptied store gets the default row at Version 0, 409, successful update. A policy save leaves the assistant name.
// From copies Version through CopyBeyondDetails, and Clone does not share the tenant list.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Settings
{

  using System.Text.Json;
  using System.Threading.Tasks;
  using FluentValidation.Results;
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Settings.UpdateSiteSettings;
  using UpdateHandler = TimeWarp.Architecture.Features.Settings.Application.UpdateSiteSettings.Handler;

  [TestTag("Contracts")]
  internal class UpdateSiteSettingsCommand_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateSiteSettingsCommand_Given_>();

    public static Task Undefined_Passkey_Mode_Should_Fail_Validation()
    {
      Command command = new()
      {
        PasskeyPromptMode = (PasskeyPromptMode)99,
        Version = 0
      };

      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task Defined_Passkey_Mode_Should_Pass_Validation()
    {
      Command command = new()
      {
        EntraSignInEnabled = true,
        EntraAllowBootstrap = true,
        PasskeyPromptMode = PasskeyPromptMode.Required,
        Version = 0
      };

      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task Empty_Accepted_Tenant_Should_Fail_Validation()
    {
      Command command = ValidCommand();
      command.EntraAcceptedTenants = [EntraAcceptedTenant.IdOnly(Guid.Empty)];
      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(validationFailure => validationFailure.ErrorMessage == "Accepted tenant ids must be non-empty GUIDs.");
      return Task.CompletedTask;
    }

    public static Task Duplicate_Accepted_Tenants_Past_The_Raw_Cap_Should_Pass_Validation()
    {
      Guid tenantId = Guid.Parse("00000000-0000-0000-0000-000000000001");
      List<EntraAcceptedTenant> tenantIds = [];
      for (int index = 0; index < EntraTenantIds.MaxAcceptedCount + 1; index++)
      {
        tenantIds.Add(EntraAcceptedTenant.IdOnly(tenantId));
      }

      Command command = ValidCommand();
      command.EntraAcceptedTenants = tenantIds;
      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task Too_Many_Distinct_Accepted_Tenants_Should_Fail_Validation()
    {
      List<EntraAcceptedTenant> tenantIds = [];
      for (int index = 1; index <= EntraTenantIds.MaxAcceptedCount + 1; index++)
      {
        tenantIds.Add(EntraAcceptedTenant.IdOnly(Guid.Parse($"00000000-0000-0000-0000-{index:D12}")));
      }

      Command command = ValidCommand();
      command.EntraAcceptedTenants = tenantIds;
      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(validationFailure => validationFailure.ErrorMessage == $"At most {EntraTenantIds.MaxAcceptedCount} accepted tenant ids.");
      return Task.CompletedTask;
    }

    public static Task Undefined_Tenant_Acceptance_Mode_Should_Fail_Validation()
    {
      Command command = ValidCommand();
      command.EntraTenantAcceptanceMode = (EntraTenantAcceptanceMode)99;
      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task From_Should_CopyVersion_And_NotShareTenants()
    {
      Guid tenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");
      List<EntraAcceptedTenant> tenants = [new EntraAcceptedTenant(tenantId, "example.com")];
      GetSiteSettings.Response loadedResponse = new(
        entraSignInEnabled: true,
        entraAllowBootstrap: false,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        assistantName: "Ada",
        version: 7,
        entraAcceptedTenants: tenants);

      GetSiteSettings.Response cloneResponse = (GetSiteSettings.Response)((System.ICloneable)loadedResponse).Clone();
      cloneResponse.Version.ShouldBe(7);
      cloneResponse.AssistantName.ShouldBe("Ada");
      cloneResponse.EntraAcceptedTenants.ShouldNotBeSameAs(loadedResponse.EntraAcceptedTenants);
      cloneResponse.EntraAcceptedTenants.Count.ShouldBe(1);
      cloneResponse.EntraAcceptedTenants[0].ShouldBe(tenants[0]);

      Command command = Command.From(loadedResponse);
      command.Version.ShouldBe(7);
      command.EntraSignInEnabled.ShouldBeTrue();
      command.EntraAcceptedTenants.ShouldNotBeSameAs(loadedResponse.EntraAcceptedTenants);
      command.EntraAcceptedTenants[0].TenantId.ShouldBe(tenantId);

      Response savedResponse = new(
        entraSignInEnabled: false,
        entraAllowBootstrap: true,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        assistantName: "Ada",
        version: 8,
        entraAcceptedTenants: tenants);
      Command againCommand = Command.From(savedResponse);
      againCommand.Version.ShouldBe(8);
      againCommand.EntraAllowBootstrap.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task PasskeyAudience_Should_RoundTrip_And_Omitted_Json_Stays_Anyone()
    {
      Command closedCommand = new()
      {
        PasskeyPromptMode = PasskeyPromptMode.Soft,
        PasskeyAudience = PasskeyAudience.ExistingAccounts,
        Version = 2
      };
      string json = JsonSerializer.Serialize(closedCommand, ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldContain("\"passkeyAudience\":\"ExistingAccounts\"");
      Command? parsedCommand = JsonSerializer.Deserialize<Command>(json, ContractSerializationDefaults.JsonSerializerOptions);
      parsedCommand.ShouldNotBeNull();
      parsedCommand.PasskeyAudience.ShouldBe(PasskeyAudience.ExistingAccounts);

      const string omitted = """{"entraSignInEnabled":true,"passkeyPromptMode":"Soft","version":1}""";
      Command? openCommand = JsonSerializer.Deserialize<Command>(omitted, ContractSerializationDefaults.JsonSerializerOptions);
      openCommand.ShouldNotBeNull();
      openCommand.PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);

      Response savedResponse = new(
        entraSignInEnabled: true,
        entraAllowBootstrap: false,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        assistantName: "Akili",
        version: 4,
        passkeyAudience: PasskeyAudience.AdministratorsOnly);
      string responseJson = JsonSerializer.Serialize(savedResponse, ContractSerializationDefaults.JsonSerializerOptions);
      Response? response = JsonSerializer.Deserialize<Response>(responseJson, ContractSerializationDefaults.JsonSerializerOptions);
      response.ShouldNotBeNull();
      response.PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
      Command copiedCommand = Command.From(savedResponse);
      copiedCommand.PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
      return Task.CompletedTask;
    }

    public static async Task Undefined_PasskeyAudience_Should_Fail_Validation()
    {
      Command command = ValidCommand();
      command.PasskeyAudience = (PasskeyAudience)9;
      FluentValidation.Results.ValidationResult validationResult = await new Validator().ValidateAsync(command);
      validationResult.IsValid.ShouldBeFalse();
    }

    private static Command ValidCommand() =>
      new()
      {
        PasskeyPromptMode = PasskeyPromptMode.Soft,
        Version = 0
      };
  }

  [TestTag("Application")]
  internal class UpdateSiteSettingsHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateSiteSettingsHandler_Given_>();

    public static async Task Empty_Store_Should_Create_The_Default_Row_Then_Update_At_Version_0()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      UpdateHandler handler = new(
        new SeedOnReadSiteSettingsStore(
          inMemorySiteSettingsStore,
          new SiteSettingsSeeder(inMemorySiteSettingsStore),
          NullLogger<SeedOnReadSiteSettingsStore>.Instance),
        Unwired(),
        new TimeWarp.Architecture.Abstractions.PasskeyHostSightings(), Application.FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command
        {
          EntraSignInEnabled = true,
          EntraAllowBootstrap = true,
          PasskeyPromptMode = PasskeyPromptMode.Required,
          Version = 0
        },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.EntraSignInEnabled.ShouldBeTrue();
      result.AsT0.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      result.AsT0.PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);
      result.AsT0.Version.ShouldBe(1);
      SiteSettings? storedSiteSettings = await inMemorySiteSettingsStore.GetAsync();
      storedSiteSettings.ShouldNotBeNull();
      storedSiteSettings.Version.ShouldBe(1);
    }

    public static async Task Stale_Version_Should_409()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      SiteSettings? currentSiteSettings = await inMemorySiteSettingsStore.GetAsync();
      currentSiteSettings!.ReplacePolicy(true, false, PasskeyPromptMode.Soft);
      await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);

      UpdateHandler handler = new(inMemorySiteSettingsStore, Unwired(), new TimeWarp.Architecture.Abstractions.PasskeyHostSightings(), Application.FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command
        {
          EntraSignInEnabled = false,
          EntraAllowBootstrap = true,
          PasskeyPromptMode = PasskeyPromptMode.Required,
          Version = 0
        },
        default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(409);
      result.AsT1.Title.ShouldBe("Concurrency conflict");
      SiteSettings? storedSiteSettings = await inMemorySiteSettingsStore.GetAsync();
      storedSiteSettings!.EntraSignInEnabled.ShouldBeTrue();
    }

    public static async Task Matching_Version_Should_Persist_And_Advance()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      UpdateHandler handler = new(inMemorySiteSettingsStore, Unwired(), new TimeWarp.Architecture.Abstractions.PasskeyHostSightings(), Application.FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command
        {
          EntraSignInEnabled = true,
          EntraAllowBootstrap = true,
          PasskeyPromptMode = PasskeyPromptMode.Required,
          Version = 0
        },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.EntraSignInEnabled.ShouldBeTrue();
      result.AsT0.EntraAllowBootstrap.ShouldBeTrue();
      result.AsT0.Version.ShouldBe(1);
    }

    public static async Task Policy_Save_Should_Leave_The_Assistant_Name()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettings createdSiteSettings = SiteSettings.Create();
      createdSiteSettings.RenameAssistant("Zawadi");
      createdSiteSettings.SetAiByokMode(AiByokMode.Required);
      await inMemorySiteSettingsStore.AddAsync(createdSiteSettings);
      UpdateHandler handler = new(inMemorySiteSettingsStore, Unwired(), new TimeWarp.Architecture.Abstractions.PasskeyHostSightings(), Application.FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command
        {
          PasskeyPromptMode = PasskeyPromptMode.Soft,
          Version = 0
        },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AssistantName.ShouldBe("Zawadi");
      result.AsT0.AiByokMode.ShouldBe(AiByokMode.Required);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.AssistantName.ShouldBe("Zawadi");
      storedSiteSettings.AiByokMode.ShouldBe(AiByokMode.Required);
    }

    public static async Task PasskeyAudience_Should_Persist()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      UpdateHandler handler = new(inMemorySiteSettingsStore, Unwired(), new TimeWarp.Architecture.Abstractions.PasskeyHostSightings(), Application.FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);
      OneOf<Response, SharedProblemDetails> closed = await handler.Handle(
        new Command
        {
          PasskeyPromptMode = PasskeyPromptMode.Soft,
          PasskeyAudience = PasskeyAudience.ExistingAccounts,
          Version = 0
        },
        default);

      closed.IsT0.ShouldBeTrue();
      closed.AsT0.PasskeyAudience.ShouldBe(PasskeyAudience.ExistingAccounts);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.PasskeyAudience.ShouldBe(PasskeyAudience.ExistingAccounts);

      OneOf<Response, SharedProblemDetails> reopened = await handler.Handle(
        new Command
        {
          PasskeyPromptMode = PasskeyPromptMode.Soft,
          PasskeyAudience = PasskeyAudience.Anyone,
          Version = storedSiteSettings.Version
        },
        default);
      reopened.IsT0.ShouldBeTrue();
      reopened.AsT0.PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);
    }

    public static async Task AdministratorsOnly_Should_Need_Microsoft365_Offered()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());

      UpdateHandler unwiredHandler = new(inMemorySiteSettingsStore, Unwired(), new TimeWarp.Architecture.Abstractions.PasskeyHostSightings(), Application.FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);
      OneOf<Response, SharedProblemDetails> notWired = await unwiredHandler.Handle(
        new Command
        {
          EntraSignInEnabled = true,
          PasskeyPromptMode = PasskeyPromptMode.Soft,
          PasskeyAudience = PasskeyAudience.AdministratorsOnly,
          Version = 0
        },
        default);
      notWired.IsT1.ShouldBeTrue();
      notWired.AsT1.Status.ShouldBe(400);
      notWired.AsT1.Type.ShouldBe(AdministratorsOnlyNeedsMicrosoft365ProblemType);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);

      UpdateHandler wiredHandler = new(
        inMemorySiteSettingsStore,
        Options.Create(new EntraAuthenticationOptions { ClientId = "00000000-0000-0000-0000-0000000000c1" }),
        new TimeWarp.Architecture.Abstractions.PasskeyHostSightings(), Application.FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);
      OneOf<Response, SharedProblemDetails> notOffered = await wiredHandler.Handle(
        new Command
        {
          EntraSignInEnabled = false,
          PasskeyPromptMode = PasskeyPromptMode.Soft,
          PasskeyAudience = PasskeyAudience.AdministratorsOnly,
          Version = 0
        },
        default);
      notOffered.IsT1.ShouldBeTrue();
      notOffered.AsT1.Type.ShouldBe(AdministratorsOnlyNeedsMicrosoft365ProblemType);

      OneOf<Response, SharedProblemDetails> empty = await wiredHandler.Handle(
        new Command
        {
          EntraSignInEnabled = true,
          PasskeyAudience = PasskeyAudience.AdministratorsOnly,
          PasskeyPromptMode = PasskeyPromptMode.Soft
        }, default);
      empty.AsT1.Status.ShouldBe(400);
      empty.AsT1.Detail.ShouldNotBeNull().ShouldContain("at least one organization");

      OneOf<Response, SharedProblemDetails> offered = await wiredHandler.Handle(
        new Command
        {
          EntraTenantAcceptanceMode = EntraTenantAcceptanceMode.Any,
          EntraSignInEnabled = true,
          PasskeyPromptMode = PasskeyPromptMode.Soft,
          PasskeyAudience = PasskeyAudience.AdministratorsOnly,
          Version = 0
        },
        default);
      offered.IsT0.ShouldBeTrue(offered.IsT1 ? offered.AsT1.Detail : null);
      offered.AsT0.PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
    }

    public static async Task Any_Mode_Should_Persist_The_Accepted_List()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      Guid first = Guid.Parse("00000000-0000-0000-0000-000000000001");
      Guid second = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
      UpdateHandler handler = new(inMemorySiteSettingsStore, Unwired(), new TimeWarp.Architecture.Abstractions.PasskeyHostSightings(), Application.FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command
        {
          PasskeyPromptMode = PasskeyPromptMode.Soft,
          EntraTenantAcceptanceMode = EntraTenantAcceptanceMode.Any,
          EntraAcceptedTenants =
          [
            EntraAcceptedTenant.IdOnly(second),
            EntraAcceptedTenant.IdOnly(first),
            EntraAcceptedTenant.IdOnly(first),
          ],
          Version = 0
        },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Any);
      result.AsT0.EntraAcceptedTenants.Count.ShouldBe(2);
      result.AsT0.EntraAcceptedTenants.ShouldContain(EntraAcceptedTenant.IdOnly(first));
      result.AsT0.EntraAcceptedTenants.ShouldContain(EntraAcceptedTenant.IdOnly(second));
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.AcceptsEntraTenant(Guid.NewGuid(), homeTenantId: null).ShouldBeTrue();
      storedSiteSettings.EntraTenantAcceptanceInitialized.ShouldBeTrue();
      storedSiteSettings.AssistantName.ShouldBe(AssistantNameRules.Default);
    }

    private static IOptions<EntraAuthenticationOptions> Unwired() =>
      Options.Create(new EntraAuthenticationOptions());
  }
}
