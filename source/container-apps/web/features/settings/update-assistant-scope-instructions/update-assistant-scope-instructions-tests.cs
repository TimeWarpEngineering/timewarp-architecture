#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: UpdateAssistantScopeInstructions validator (length, plain text, null, version),
// From copy of the text and Version, JSON round-trip, and handler (trimmed write, empty resets to
// the default, 409, the mode and other fields left untouched).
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
  using static TimeWarp.Architecture.Features.Settings.UpdateAssistantScopeInstructions;
  using UpdateHandler = TimeWarp.Architecture.Features.Settings.Application.UpdateAssistantScopeInstructions.Handler;

  [TestTag("Contracts")]
  internal class UpdateAssistantScopeInstructionsCommand_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAssistantScopeInstructionsCommand_Given_>();

    [Input("<b>Only this app</b>")]
    [Input("Only this app\nand nothing else")]
    [Input("Only\u0007this app")]
    [Input("Only\u202Ethis app")]
    [Input("Only\u200Bthis app")]
    [Input("Only\u2028this app")]
    public static Task Non_Plain_Text_Should_Fail_Validation(string text)
    {
      ValidationResult validationResult = new Validator().Validate(new Command { ScopeInstructions = text, Version = 0 });
      validationResult.IsValid.ShouldBeFalse(text);
      validationResult.Errors.ShouldContain(error => error.ErrorMessage.StartsWith("Scope instructions", System.StringComparison.Ordinal));
      return Task.CompletedTask;
    }

    public static Task Over_Length_Text_Should_Fail_Validation()
    {
      string text = new('a', ScopeInstructionsRules.MaxLength + 1);
      ValidationResult validationResult = new Validator().Validate(new Command { ScopeInstructions = text, Version = 0 });
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(error => error.ErrorMessage.StartsWith("Scope instructions", System.StringComparison.Ordinal));
      return Task.CompletedTask;
    }

    public static Task Null_Text_Should_Fail_Validation()
    {
      ValidationResult validationResult = new Validator().Validate(new Command { ScopeInstructions = null!, Version = 0 });
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task Negative_Version_Should_Fail_Validation()
    {
      ValidationResult validationResult = new Validator().Validate(new Command { ScopeInstructions = "", Version = -1 });
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    [Input("")]
    [Input("   ")]
    [Input("Only help with the counter on this app. Decline anything else.")]
    [Input("  Only this app, with [Feedback](/Feedback) for the team.  ")]
    public static Task Valid_Text_Should_Pass_Validation(string text)
    {
      ValidationResult validationResult = new Validator().Validate(new Command { ScopeInstructions = text, Version = 0 });
      validationResult.IsValid.ShouldBeTrue(text);
      return Task.CompletedTask;
    }

    public static Task Max_Length_Text_And_The_Default_Should_Pass_Validation()
    {
      new Validator().Validate(new Command { ScopeInstructions = new string('a', ScopeInstructionsRules.MaxLength), Version = 0 })
        .IsValid.ShouldBeTrue();
      new Validator().Validate(new Command { ScopeInstructions = ScopeInstructionsRules.Default, Version = 0 })
        .IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task Command_And_Response_Should_RoundTrip()
    {
      Command command = new() { ScopeInstructions = "Only this app.", Version = 4 };
      string commandJson = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      commandJson.ShouldContain("\"scopeInstructions\":\"Only this app.\"");
      Command? parsedCommand = JsonSerializer.Deserialize<Command>(commandJson, ContractSerializationDefaults.JsonSerializerOptions);
      parsedCommand.ShouldNotBeNull();
      parsedCommand.ScopeInstructions.ShouldBe("Only this app.");
      parsedCommand.Version.ShouldBe(4);

      Response response = new("", 2);
      string responseJson = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      responseJson.ShouldContain("\"scopeInstructions\":\"\"");
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(responseJson, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.ScopeInstructions.ShouldBe("");
      parsedResponse.DefaultScopeInstructions.ShouldBe(ScopeInstructionsRules.Default);
      parsedResponse.Version.ShouldBe(2);

      Response mockResponse = GetMockResponseFactory()(new Command());
      mockResponse.ScopeInstructions.ShouldBe("");
      mockResponse.Version.ShouldBe(1);
      return Task.CompletedTask;
    }

    public static Task GetSiteSettings_Response_Should_RoundTrip_The_Scope_Fields()
    {
      GetSiteSettings.Response loadedResponse = new(
        entraSignInEnabled: true,
        entraAllowBootstrap: false,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        assistantName: "Nia",
        version: 7,
        assistantScopeMode: AssistantScopeMode.Off,
        scopeInstructions: "Only this app.");
      string json = JsonSerializer.Serialize(loadedResponse, ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldContain("\"assistantScopeMode\":\"Off\"");
      GetSiteSettings.Response? parsedResponse =
        JsonSerializer.Deserialize<GetSiteSettings.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
      parsedResponse.ScopeInstructions.ShouldBe("Only this app.");
      parsedResponse.DefaultScopeInstructions.ShouldBe(ScopeInstructionsRules.Default);
      parsedResponse.Version.ShouldBe(7);
      return Task.CompletedTask;
    }

    public static Task From_Should_CopyText_And_Version_From_GetSiteSettings()
    {
      GetSiteSettings.Response loadedResponse = new(
        entraSignInEnabled: true,
        entraAllowBootstrap: false,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        assistantName: "Nia",
        version: 6,
        scopeInstructions: "Only the counter.");
      Command command = Command.From(loadedResponse);
      command.ScopeInstructions.ShouldBe("Only the counter.");
      command.Version.ShouldBe(6);

      Command plainCommand = Command.From(new TextOnly());
      plainCommand.ScopeInstructions.ShouldBe("Only this app.");
      plainCommand.Version.ShouldBe(0);
      return Task.CompletedTask;
    }

    private sealed class TextOnly : IAssistantScopeInstructionsDetails
    {
      public string ScopeInstructions { get; set; } = "Only this app.";
    }
  }

  [TestTag("Application")]
  internal class UpdateAssistantScopeInstructionsHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAssistantScopeInstructionsHandler_Given_>();

    public static async Task Empty_Store_Should_Seed_Then_Store_The_Trimmed_Text_At_Version_0()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      UpdateHandler handler = new(
        new SeedOnReadSiteSettingsStore(
          inMemorySiteSettingsStore,
          new SiteSettingsSeeder(inMemorySiteSettingsStore),
          NullLogger<SeedOnReadSiteSettingsStore>.Instance));
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { ScopeInstructions = "  Only the counter.  ", Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.ScopeInstructions.ShouldBe("Only the counter.");
      result.AsT0.Version.ShouldBe(1);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.ScopeInstructions.ShouldBe("Only the counter.");
    }

    public static async Task Empty_Text_Should_Reset_To_The_Default()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(scopeInstructions: "Only the counter."));
      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { ScopeInstructions = "", Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.ScopeInstructions.ShouldBe("");
      result.AsT0.DefaultScopeInstructions.ShouldBe(ScopeInstructionsRules.Default);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.ScopeInstructions.ShouldBe("");
      ScopeInstructionsRules.Effective(storedSiteSettings.ScopeInstructions).ShouldBe(ScopeInstructionsRules.Default);
    }

    public static async Task Stale_Version_Should_409_And_Leave_The_Text()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      SiteSettings? currentSiteSettings = await inMemorySiteSettingsStore.GetAsync();
      await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings!);

      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { ScopeInstructions = "Only the counter.", Version = 0 },
        default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(409);
      result.AsT1.Title.ShouldBe("Concurrency conflict");
      (await inMemorySiteSettingsStore.GetAsync())!.ScopeInstructions.ShouldBe("");
    }

    public static async Task Update_Should_Leave_The_Mode_And_The_Name()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettings createdSiteSettings = SiteSettings.Create();
      createdSiteSettings.RenameAssistant("Zawadi");
      createdSiteSettings.SetScopeMode(AssistantScopeMode.Off);
      await inMemorySiteSettingsStore.AddAsync(createdSiteSettings);
      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { ScopeInstructions = "Only the counter.", Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.ScopeInstructions.ShouldBe("Only the counter.");
      storedSiteSettings.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
      storedSiteSettings.AssistantName.ShouldBe("Zawadi");
    }
  }
}
