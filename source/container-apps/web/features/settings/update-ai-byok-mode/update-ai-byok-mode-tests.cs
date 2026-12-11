#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: UpdateAiByokMode validator (defined mode, version), From copy of the mode
// and Version, JSON round-trip of the string enum, and handler (mode write, 409, policy fields
// left untouched).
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
  using static TimeWarp.Architecture.Features.Settings.UpdateAiByokMode;
  using UpdateHandler = TimeWarp.Architecture.Features.Settings.Application.UpdateAiByokMode.Handler;

  [TestTag("Contracts")]
  internal class UpdateAiByokModeCommand_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAiByokModeCommand_Given_>();

    public static Task Undefined_Mode_Should_Fail_Validation()
    {
      ValidationResult validationResult = new Validator().Validate(new Command { AiByokMode = (AiByokMode)9, Version = 0 });
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task Negative_Version_Should_Fail_Validation()
    {
      ValidationResult validationResult = new Validator().Validate(new Command { AiByokMode = AiByokMode.Allow, Version = -1 });
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    [Input(AiByokMode.Allow)]
    [Input(AiByokMode.Required)]
    [Input(AiByokMode.Off)]
    public static Task Defined_Mode_Should_Pass_Validation(AiByokMode aiByokMode)
    {
      ValidationResult validationResult = new Validator().Validate(new Command { AiByokMode = aiByokMode, Version = 0 });
      validationResult.IsValid.ShouldBeTrue(aiByokMode.ToString());
      return Task.CompletedTask;
    }

    public static Task Command_And_Response_Should_RoundTrip_The_Mode_As_A_String()
    {
      Command command = new() { AiByokMode = AiByokMode.Required, Version = 4 };
      string commandJson = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      commandJson.ShouldContain("\"aiByokMode\":\"Required\"");
      commandJson.ShouldNotContain("\"aiByokMode\":1");
      Command? parsedCommand = JsonSerializer.Deserialize<Command>(commandJson, ContractSerializationDefaults.JsonSerializerOptions);
      parsedCommand.ShouldNotBeNull();
      parsedCommand.AiByokMode.ShouldBe(AiByokMode.Required);
      parsedCommand.Version.ShouldBe(4);

      Response response = new(AiByokMode.Off, 2);
      string responseJson = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      responseJson.ShouldContain("\"aiByokMode\":\"Off\"");
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(responseJson, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.AiByokMode.ShouldBe(AiByokMode.Off);
      parsedResponse.Version.ShouldBe(2);

      Response mockResponse = GetMockResponseFactory()(new Command());
      mockResponse.AiByokMode.ShouldBe(AiByokMode.Allow);
      mockResponse.Version.ShouldBe(1);
      return Task.CompletedTask;
    }

    public static Task From_Should_CopyMode_And_Version_From_GetSiteSettings()
    {
      GetSiteSettings.Response loadedResponse = new(
        entraSignInEnabled: true,
        entraAllowBootstrap: false,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        assistantName: "Nia",
        version: 6,
        aiByokMode: AiByokMode.Required);
      Command command = Command.From(loadedResponse);
      command.AiByokMode.ShouldBe(AiByokMode.Required);
      command.Version.ShouldBe(6);

      Command plainCommand = Command.From(new ModeOnly());
      plainCommand.AiByokMode.ShouldBe(AiByokMode.Off);
      plainCommand.Version.ShouldBe(0);
      return Task.CompletedTask;
    }

    private sealed class ModeOnly : IAiByokModeDetails
    {
      public AiByokMode AiByokMode { get; set; } = AiByokMode.Off;
    }
  }

  [TestTag("Application")]
  internal class UpdateAiByokModeHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAiByokModeHandler_Given_>();

    public static async Task Empty_Store_Should_Seed_Then_Set_The_Mode_At_Version_0()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      UpdateHandler handler = new(
        new SeedOnReadSiteSettingsStore(
          inMemorySiteSettingsStore,
          new SiteSettingsSeeder(inMemorySiteSettingsStore),
          NullLogger<SeedOnReadSiteSettingsStore>.Instance));
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AiByokMode = AiByokMode.Required, Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AiByokMode.ShouldBe(AiByokMode.Required);
      result.AsT0.Version.ShouldBe(1);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.AiByokMode.ShouldBe(AiByokMode.Required);
      storedSiteSettings.EntraSignInEnabled.ShouldBeTrue();
    }

    public static async Task Unmigrated_Store_Should_503()
    {
      UpdateHandler handler = new(new InMemorySiteSettingsStore());
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AiByokMode = AiByokMode.Off, Version = 0 },
        default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(503);
    }

    public static async Task Stale_Version_Should_409_And_Leave_The_Mode()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettings createdSiteSettings = SiteSettings.Create();
      createdSiteSettings.SetAiByokMode(AiByokMode.Required);
      await inMemorySiteSettingsStore.AddAsync(createdSiteSettings);
      SiteSettings? currentSiteSettings = await inMemorySiteSettingsStore.GetAsync();
      await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings!);

      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AiByokMode = AiByokMode.Off, Version = 0 },
        default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(409);
      result.AsT1.Title.ShouldBe("Concurrency conflict");
      (await inMemorySiteSettingsStore.GetAsync())!.AiByokMode.ShouldBe(AiByokMode.Required);
    }

    public static async Task Update_Should_Store_The_Mode_And_Leave_Policy_And_The_Name()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettings createdSiteSettings = SiteSettings.Create();
      createdSiteSettings.ReplacePolicy(true, true, PasskeyPromptMode.Required);
      createdSiteSettings.RenameAssistant("Zawadi");
      await inMemorySiteSettingsStore.AddAsync(createdSiteSettings);
      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AiByokMode = AiByokMode.Off, Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AiByokMode.ShouldBe(AiByokMode.Off);
      result.AsT0.Version.ShouldBe(1);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.AiByokMode.ShouldBe(AiByokMode.Off);
      storedSiteSettings.AssistantName.ShouldBe("Zawadi");
      storedSiteSettings.EntraSignInEnabled.ShouldBeTrue();
      storedSiteSettings.EntraAllowBootstrap.ShouldBeTrue();
      storedSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
    }
  }
}
