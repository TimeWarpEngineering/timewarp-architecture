#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: UpdateAssistantName validator (plain-text name, version), From copy of the
// name and Version, and handler (trimmed rename, 409, policy fields left untouched).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Settings
{

  using System.Threading.Tasks;
  using FluentValidation.Results;
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Features.Identity;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Settings.UpdateAssistantName;
  using UpdateHandler = TimeWarp.Architecture.Features.Settings.Application.UpdateAssistantName.Handler;

  [TestTag("Contracts")]
  internal class UpdateAssistantNameCommand_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAssistantNameCommand_Given_>();

    [Input("")]
    [Input("   ")]
    [Input("123456789012345678901234567890123")]
    [Input("<b>Akili</b>")]
    [Input("Ak<ili")]
    [Input("Ak\u0007ili")]
    [Input("Akili\nZawadi")]
    [Input("Ak\u2028ili")]
    [Input("Ak\u202Eili")]
    [Input("Ak\u200Bili")]
    [Input("Ak\U000E0041ili")]
    public static Task Invalid_Assistant_Name_Should_Fail_Validation(string name)
    {
      ValidationResult validationResult = new Validator().Validate(new Command { AssistantName = name, Version = 0 });
      validationResult.IsValid.ShouldBeFalse(name);
      validationResult.Errors.ShouldContain(error => error.ErrorMessage.StartsWith("Assistant name", System.StringComparison.Ordinal));
      return Task.CompletedTask;
    }

    public static Task Lone_Surrogate_Assistant_Name_Should_Fail_Validation()
    {
      ValidationResult validationResult = new Validator().Validate(new Command { AssistantName = LoneSurrogateName(), Version = 0 });
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(error => error.ErrorMessage.StartsWith("Assistant name", System.StringComparison.Ordinal));
      return Task.CompletedTask;
    }

    public static Task Null_Assistant_Name_Should_Fail_Validation()
    {
      ValidationResult validationResult = new Validator().Validate(new Command { AssistantName = null!, Version = 0 });
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task Negative_Version_Should_Fail_Validation()
    {
      ValidationResult validationResult = new Validator().Validate(new Command { AssistantName = AssistantNameRules.Default, Version = -1 });
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    [Input("Akili")]
    [Input("Zawadi")]
    [Input("  Zawadi  ")]
    [Input("Q&A Helper")]
    [Input("12345678901234567890123456789012")]
    [Input("Akili \U0001F916")]
    public static Task Valid_Assistant_Name_Should_Pass_Validation(string name)
    {
      ValidationResult validationResult = new Validator().Validate(new Command { AssistantName = name, Version = 0 });
      validationResult.IsValid.ShouldBeTrue(name);
      return Task.CompletedTask;
    }

    public static Task From_Should_CopyName_And_Version_From_GetSiteSettings()
    {
      GetSiteSettings.Response loadedResponse = new(
        entraSignInEnabled: true,
        entraAllowBootstrap: false,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        assistantName: "Nia",
        version: 4,
        xaiByokMode: XaiByokMode.Off);
      Command command = Command.From(loadedResponse);
      command.AssistantName.ShouldBe("Nia");
      command.Version.ShouldBe(4);

      Command plainCommand = Command.From(new NameOnly());
      plainCommand.AssistantName.ShouldBe("Nia");
      plainCommand.Version.ShouldBe(0);
      return Task.CompletedTask;
    }

    private static string LoneSurrogateName() => "Ak" + (char)0xD800 + "ili";

    private sealed class NameOnly : IAssistantNameDetails
    {
      public string AssistantName { get; set; } = "Nia";
    }
  }

  [TestTag("Application")]
  internal class UpdateAssistantNameHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateAssistantNameHandler_Given_>();

    public static async Task Empty_Store_Should_Seed_Then_Rename_At_Version_0()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      IOptions<EntraAuthenticationOptions> configuredOptions = Options.Create(new EntraAuthenticationOptions());
      UpdateHandler handler = new(
        new SeedOnReadSiteSettingsStore(
          inMemorySiteSettingsStore,
          new SiteSettingsSeeder(
            inMemorySiteSettingsStore,
            configuredOptions,
            Options.Create(new SignInOptions { Methods = [SignInMethod.Passkey] }),
            NullLogger<SiteSettingsSeeder>.Instance),
          isDevelopment: false,
          NullLogger<SeedOnReadSiteSettingsStore>.Instance));
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AssistantName = "  Zawadi  ", Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AssistantName.ShouldBe("Zawadi");
      result.AsT0.Version.ShouldBe(1);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.AssistantName.ShouldBe("Zawadi");
      storedSiteSettings.EntraSignInEnabled.ShouldBeFalse();
    }

    public static async Task Stale_Version_Should_409_And_Leave_The_Name()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      SiteSettings? currentSiteSettings = await inMemorySiteSettingsStore.GetAsync();
      currentSiteSettings!.RenameAssistant("Akili");
      await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);

      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AssistantName = "Zawadi", Version = 0 },
        default);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(409);
      result.AsT1.Title.ShouldBe("Concurrency conflict");
      (await inMemorySiteSettingsStore.GetAsync())!.AssistantName.ShouldBe("Akili");
    }

    public static async Task Rename_Should_Store_The_Trimmed_Name_And_Leave_Policy()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettings createdSiteSettings = SiteSettings.Create();
      createdSiteSettings.ReplacePolicy(true, true, PasskeyPromptMode.Required);
      await inMemorySiteSettingsStore.AddAsync(createdSiteSettings);
      UpdateHandler handler = new(inMemorySiteSettingsStore);
      OneOf<Response, SharedProblemDetails> result = await handler.Handle(
        new Command { AssistantName = "  Zawadi  ", Version = 0 },
        default);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AssistantName.ShouldBe("Zawadi");
      result.AsT0.Version.ShouldBe(1);
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.AssistantName.ShouldBe("Zawadi");
      storedSiteSettings.EntraSignInEnabled.ShouldBeTrue();
      storedSiteSettings.EntraAllowBootstrap.ShouldBeTrue();
      storedSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
    }
  }
}
