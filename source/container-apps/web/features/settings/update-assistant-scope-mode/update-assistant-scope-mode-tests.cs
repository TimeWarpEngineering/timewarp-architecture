#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Jaribu runfile: UpdateAssistantScopeMode validator (defined mode, version), From copy of the
// mode and Version, JSON round-trip of the string enum, and handler (mode write, 409, the scope
// text and other fields left untouched).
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
  using static TimeWarp.Architecture.Features.Settings.UpdateAssistantScopeMode;
  using UpdateHandler = TimeWarp.Architecture.Features.Settings.Application.UpdateAssistantScopeMode.Handler;

  [TestTag("Contracts")]
  internal class UpdateAssistantScopeModeCommandGiven
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAssistantScopeModeCommandGiven>();

    public static async Task UndefinedModeShouldFailValidation()
    {
      ValidationResult validationResult = await new Validator().ValidateAsync(new Command { AssistantScopeMode = (AssistantScopeMode)9, Version = 0 });
      validationResult.IsValid.ShouldBeFalse();
    }

    public static async Task NegativeVersionShouldFailValidation()
    {
      ValidationResult validationResult = await new Validator().ValidateAsync(new Command { AssistantScopeMode = AssistantScopeMode.Off, Version = -1 });
      validationResult.IsValid.ShouldBeFalse();
    }

    [Input(AssistantScopeMode.InstructionsOnly)]
    [Input(AssistantScopeMode.Off)]
    public static async Task DefinedModeShouldPassValidation(AssistantScopeMode assistantScopeMode)
    {
      ValidationResult validationResult = await new Validator().ValidateAsync(new Command { AssistantScopeMode = assistantScopeMode, Version = 0 });
      validationResult.IsValid.ShouldBeTrue(assistantScopeMode.ToString());
    }

    public static Task OmittedModeShouldBindAsInstructionsOnly()
    {
      Command? parsedCommand = JsonSerializer.Deserialize<Command>("""{"version":3}""", ContractSerializationDefaults.JsonSerializerOptions);
      parsedCommand.ShouldNotBeNull();
      parsedCommand.AssistantScopeMode.ShouldBe(AssistantScopeMode.InstructionsOnly);
      return Task.CompletedTask;
    }

    public static Task CommandAndResponseShouldRoundTripTheModeAsAString()
    {
      Command command = new() { AssistantScopeMode = AssistantScopeMode.Off, Version = 4 };
      string commandJson = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      commandJson.ShouldContain("\"assistantScopeMode\":\"Off\"");
      commandJson.ShouldNotContain("\"assistantScopeMode\":1");
      Command? parsedCommand = JsonSerializer.Deserialize<Command>(commandJson, ContractSerializationDefaults.JsonSerializerOptions);
      parsedCommand.ShouldNotBeNull();
      parsedCommand.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
      parsedCommand.Version.ShouldBe(4);

      Response response = new(AssistantScopeMode.InstructionsOnly, 2);
      string responseJson = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      responseJson.ShouldContain("\"assistantScopeMode\":\"InstructionsOnly\"");
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(responseJson, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.AssistantScopeMode.ShouldBe(AssistantScopeMode.InstructionsOnly);
      parsedResponse.Version.ShouldBe(2);

      Response mockResponse = GetMockResponseFactory()(new Command());
      mockResponse.AssistantScopeMode.ShouldBe(AssistantScopeMode.InstructionsOnly);
      mockResponse.Version.ShouldBe(1);
      return Task.CompletedTask;
    }

    public static Task FromShouldCopyModeAndVersionFromGetSiteSettings()
    {
      GetSiteSettings.Response loadedResponse = new(
        entraSignInEnabled: true,
        entraAllowBootstrap: false,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        assistantName: "Nia",
        version: 6,
        assistantScopeMode: AssistantScopeMode.Off);
      var command = Command.From(loadedResponse);
      command.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
      command.Version.ShouldBe(6);

      var plainCommand = Command.From(new ModeOnly());
      plainCommand.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
      plainCommand.Version.ShouldBe(0);
      return Task.CompletedTask;
    }

    private sealed class ModeOnly : IAssistantScopeModeDetails
    {
      public AssistantScopeMode AssistantScopeMode { get; set; } = AssistantScopeMode.Off;
    }
  }

  [TestTag("Application")]
  internal class UpdateAssistantScopeModeHandlerGiven
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAssistantScopeModeHandlerGiven>();

    public static async Task EmptyStoreShouldSeedThenSetTheModeAtVersion0()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      UpdateHandler handler = new(
        new SeedOnReadSiteSettingsStore(
          inMemorySiteSettingsStore,
          new SiteSettingsSeeder(inMemorySiteSettingsStore),
          NullLogger<SeedOnReadSiteSettingsStore>.Instance));
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AssistantScopeMode = AssistantScopeMode.Off, Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
      result.AsT0.Version.ShouldBe(1);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
    }

    public static async Task UnmigratedStoreShould503()
    {
      UpdateHandler handler = new(new InMemorySiteSettingsStore());
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AssistantScopeMode = AssistantScopeMode.Off, Version = 0 },
        default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(503);
    }

    public static async Task StaleVersionShould409AndLeaveTheMode()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      SiteSettings? currentSiteSettings = await inMemorySiteSettingsStore.GetAsync();
      await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings!);

      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AssistantScopeMode = AssistantScopeMode.Off, Version = 0 },
        default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(409);
      result.AsT1.Title.ShouldBe("Concurrency conflict");
      (await inMemorySiteSettingsStore.GetAsync())!.AssistantScopeMode.ShouldBe(AssistantScopeMode.InstructionsOnly);
    }

    public static async Task UpdateShouldStoreTheModeAndLeaveTheTextAndTheName()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      var createdSiteSettings = SiteSettings.Create();
      createdSiteSettings.RenameAssistant("Zawadi");
      createdSiteSettings.SetScopeInstructions("Only the counter.");
      createdSiteSettings.SetAiByokMode(AiByokMode.Required);
      await inMemorySiteSettingsStore.AddAsync(createdSiteSettings);
      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AssistantScopeMode = AssistantScopeMode.Off, Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
      result.AsT0.Version.ShouldBe(1);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
      storedSiteSettings.ScopeInstructions.ShouldBe("Only the counter.");
      storedSiteSettings.AssistantName.ShouldBe("Zawadi");
      storedSiteSettings.AiByokMode.ShouldBe(AiByokMode.Required);
    }
  }
}
