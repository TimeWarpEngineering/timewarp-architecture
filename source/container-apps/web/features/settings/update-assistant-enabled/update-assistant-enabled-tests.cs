#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Jaribu runfile: UpdateAssistantEnabled validator (version), GetSiteSettings carrying the switch,
// JSON round-trip, the SiteSettings default (on), and handler (switch write, 409, other
// fields left untouched).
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
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Settings.UpdateAssistantEnabled;
  using UpdateHandler = TimeWarp.Architecture.Features.Settings.Application.UpdateAssistantEnabled.Handler;

  [TestTag("Contracts")]
  internal class UpdateAssistantEnabledCommandGiven
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAssistantEnabledCommandGiven>();

    public static async Task NegativeVersionShouldFailValidation()
    {
      ValidationResult validationResult = await new Validator().ValidateAsync(new Command { AssistantEnabled = false, Version = -1 });
      validationResult.IsValid.ShouldBeFalse();
    }

    [Input(true)]
    [Input(false)]
    public static async Task EitherValueShouldPassValidation(bool assistantEnabled)
    {
      ValidationResult validationResult = await new Validator().ValidateAsync(new Command { AssistantEnabled = assistantEnabled, Version = 0 });
      validationResult.IsValid.ShouldBeTrue(assistantEnabled.ToString());
    }

    public static Task CommandAndResponseShouldRoundTrip()
    {
      Command command = new() { AssistantEnabled = false, Version = 4 };
      string commandJson = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      commandJson.ShouldContain("\"assistantEnabled\":false");
      Command? parsedCommand = JsonSerializer.Deserialize<Command>(commandJson, ContractSerializationDefaults.JsonSerializerOptions);
      parsedCommand.ShouldNotBeNull();
      parsedCommand.AssistantEnabled.ShouldBeFalse();
      parsedCommand.Version.ShouldBe(4);

      Response response = new(true, 2);
      string responseJson = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      responseJson.ShouldContain("\"assistantEnabled\":true");
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(responseJson, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.AssistantEnabled.ShouldBeTrue();
      parsedResponse.Version.ShouldBe(2);
      return Task.CompletedTask;
    }

    public static Task GetSiteSettingsResponseShouldCarryTheSwitch()
    {
      GetSiteSettings.Response loadedResponse = new(
        entraSignInEnabled: true,
        entraAllowBootstrap: false,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        assistantName: "Nia",
        version: 6,
        assistantEnabled: false);
      loadedResponse.AssistantEnabled.ShouldBeFalse();
      loadedResponse.Version.ShouldBe(6);
      return Task.CompletedTask;
    }

    public static Task NewSiteSettingsAndTheResponseDefaultToOn()
    {
      SiteSettings.Create().AssistantEnabled.ShouldBeTrue();
      new GetSiteSettings.Response(true, false, PasskeyPromptMode.Soft, "Nia", 0).AssistantEnabled.ShouldBeTrue();
      new GetAssistantIdentity.Response("Nia", GetAssistantIdentity.MockAvatar).Enabled.ShouldBeTrue();
      return Task.CompletedTask;
    }
  }

  [TestTag("Application")]
  internal class UpdateAssistantEnabledHandlerGiven
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAssistantEnabledHandlerGiven>();

    public static async Task EmptyStoreShouldSeedThenTurnTheAssistantOffAtVersion0()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      UpdateHandler handler = new(
        new SeedOnReadSiteSettingsStore(
          inMemorySiteSettingsStore,
          new SiteSettingsSeeder(inMemorySiteSettingsStore),
          NullLogger<SeedOnReadSiteSettingsStore>.Instance));
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AssistantEnabled = false, Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AssistantEnabled.ShouldBeFalse();
      result.AsT0.Version.ShouldBe(1);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AssistantEnabled.ShouldBeFalse();
    }

    public static async Task UnmigratedStoreShould503()
    {
      UpdateHandler handler = new(new InMemorySiteSettingsStore());
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AssistantEnabled = false, Version = 0 },
        default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(503);
    }

    public static async Task StaleVersionShould409AndLeaveTheSwitch()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      SiteSettings? currentSiteSettings = await inMemorySiteSettingsStore.GetAsync();
      await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings!);

      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AssistantEnabled = false, Version = 0 },
        default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(409);
      (await inMemorySiteSettingsStore.GetAsync())!.AssistantEnabled.ShouldBeTrue();
    }

    public static async Task UpdateShouldStoreTheSwitchAndLeaveTheOtherAiFields()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      var createdSiteSettings = SiteSettings.Create();
      createdSiteSettings.RenameAssistant("Zawadi");
      createdSiteSettings.SetScopeInstructions("Only the counter.");
      createdSiteSettings.SetAiByokMode(AiByokMode.Required);
      await inMemorySiteSettingsStore.AddAsync(createdSiteSettings);
      UpdateHandler handler = new(inMemorySiteSettingsStore);

      OneOf<Response, SharedProblemDetails> off = await handler.Handle(new Command { AssistantEnabled = false, Version = 0 }, default);
      off.IsT0.ShouldBeTrue();
      OneOf<Response, SharedProblemDetails> on = await handler.Handle(new Command { AssistantEnabled = true, Version = off.AsT0.Version }, default);

      on.IsT0.ShouldBeTrue();
      on.AsT0.AssistantEnabled.ShouldBeTrue();
      on.AsT0.Version.ShouldBe(2);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.AssistantEnabled.ShouldBeTrue();
      storedSiteSettings.ScopeInstructions.ShouldBe("Only the counter.");
      storedSiteSettings.AssistantName.ShouldBe("Zawadi");
      storedSiteSettings.AiByokMode.ShouldBe(AiByokMode.Required);
    }
  }
}
