#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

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

  using TimeWarp.Architecture.Features.AgentChats.Application;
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
  internal class UpdateAssistantScopeInstructionsCommandGiven
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAssistantScopeInstructionsCommandGiven>();

    [Input("<b>Only this app</b>")]
    [Input("Only this app\nand nothing else")]
    [Input("Only\u0007this app")]
    [Input("Only\u202Ethis app")]
    [Input("Only\u200Bthis app")]
    [Input("Only\u2028this app")]
    public static async Task NonPlainTextShouldFailValidation(string text)
    {
      ValidationResult validationResult = await new Validator().ValidateAsync(new Command { ScopeInstructions = text, Version = 0 });
      validationResult.IsValid.ShouldBeFalse(text);
      validationResult.Errors.ShouldContain(validationFailure => validationFailure.ErrorMessage.StartsWith("Scope instructions", System.StringComparison.Ordinal));
    }

    public static async Task OverLengthTextShouldFailValidation()
    {
      string text = new('a', ScopeInstructionsRules.MaxLength + 1);
      ValidationResult validationResult = await new Validator().ValidateAsync(new Command { ScopeInstructions = text, Version = 0 });
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(validationFailure => validationFailure.ErrorMessage.StartsWith("Scope instructions", System.StringComparison.Ordinal));
    }

    public static async Task NullTextShouldFailValidation()
    {
      ValidationResult validationResult = await new Validator().ValidateAsync(new Command { ScopeInstructions = null!, Version = 0 });
      validationResult.IsValid.ShouldBeFalse();
    }

    public static async Task NegativeVersionShouldFailValidation()
    {
      ValidationResult validationResult = await new Validator().ValidateAsync(new Command { ScopeInstructions = "", Version = -1 });
      validationResult.IsValid.ShouldBeFalse();
    }

    [Input("")]
    [Input("   ")]
    [Input("Only help with the counter on this app. Decline anything else.")]
    [Input("  Only this app, with [Feedback](/Feedback) for the team.  ")]
    public static async Task ValidTextShouldPassValidation(string text)
    {
      ValidationResult validationResult = await new Validator().ValidateAsync(new Command { ScopeInstructions = text, Version = 0 });
      validationResult.IsValid.ShouldBeTrue(text);
    }

    public static async Task MaxLengthTextAndTheDefaultShouldPassValidation()
    {
      (await new Validator().ValidateAsync(new Command { ScopeInstructions = new string('a', ScopeInstructionsRules.MaxLength), Version = 0 }))
        .IsValid.ShouldBeTrue();
      (await new Validator().ValidateAsync(new Command { ScopeInstructions = AssistantScopeDefaults.Instructions, Version = 0 }))
        .IsValid.ShouldBeTrue();
    }

    public static Task CommandAndResponseShouldRoundTrip()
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
      parsedResponse.DefaultScopeInstructions.ShouldBe(AssistantScopeDefaults.Instructions);
      parsedResponse.Version.ShouldBe(2);

      Response mockResponse = GetMockResponseFactory()(new Command());
      mockResponse.ScopeInstructions.ShouldBe("");
      mockResponse.Version.ShouldBe(1);
      return Task.CompletedTask;
    }

    public static Task GetSiteSettingsResponseShouldRoundTripTheScopeFields()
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
      parsedResponse.DefaultScopeInstructions.ShouldBe(AssistantScopeDefaults.Instructions);
      parsedResponse.Version.ShouldBe(7);
      return Task.CompletedTask;
    }

    public static Task FromShouldCopyTextAndVersionFromGetSiteSettings()
    {
      GetSiteSettings.Response loadedResponse = new(
        entraSignInEnabled: true,
        entraAllowBootstrap: false,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        assistantName: "Nia",
        version: 6,
        scopeInstructions: "Only the counter.");
      var command = Command.From(loadedResponse);
      command.ScopeInstructions.ShouldBe("Only the counter.");
      command.Version.ShouldBe(6);

      var plainCommand = Command.From(new TextOnly());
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
  internal class UpdateAssistantScopeInstructionsHandlerGiven
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAssistantScopeInstructionsHandlerGiven>();

    public static async Task EmptyStoreShouldSeedThenStoreTheTrimmedTextAtVersion0()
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

    public static async Task EmptyTextShouldResetToTheDefault()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(scopeInstructions: "Only the counter."));
      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { ScopeInstructions = "", Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.ScopeInstructions.ShouldBe("");
      result.AsT0.DefaultScopeInstructions.ShouldBe(AssistantScopeDefaults.Instructions);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.ScopeInstructions.ShouldBe("");
      ResolvedChatTarget resolvedChatTarget = new(null, null, null, AiByokMode.Off, ChatTargetOrigin.Host,
        ScopeInstructions: storedSiteSettings.ScopeInstructions);
      AnswerScope.InstructionsFor(resolvedChatTarget, null).ShouldBe(result.AsT0.DefaultScopeInstructions);
    }

    public static async Task StaleVersionShould409AndLeaveTheText()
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

    public static async Task UpdateShouldLeaveTheModeAndTheName()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      var createdSiteSettings = SiteSettings.Create();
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
