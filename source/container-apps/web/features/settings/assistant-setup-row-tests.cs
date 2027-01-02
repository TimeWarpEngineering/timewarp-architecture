#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:include assistant-chat-target-check-fakes-tests.cs
#:package Shouldly
#:property PublishAot=false
#:property UseArchitectureAttributesNamespace=true

#region Purpose
// Jaribu runfile: the assistant-no-chat-target setup row (task 635) shows while the assistant is
// on with no site-wide chat target, hides for each other state, "This is intended" turns the
// assistant off instead of storing the id, and turning the assistant back on brings the row back.
#endregion

#region Design
// The facts drive the real GetSiteSettings, MarkAuthenticationSetupIntended and
// UpdateAssistantEnabled handlers over an in-memory store. FixedAssistantChatTarget stands in
// for the agent-chat answer. PasskeyAudience is ExistingAccounts and Microsoft 365 is not wired,
// so no other row shows and the list is the assistant row or nothing.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Settings
{
  using Microsoft.Extensions.Options;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Architecture.Features.Settings.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Application")]
  internal class AssistantSetupRowGiven
  {
    private const string AssistantRow = AuthenticationSetupChecklist.AssistantNoChatTargetId;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AssistantSetupRowGiven>();

    public static Task WalkthroughShouldAdaptToAvailableDirectoryAndCurrentAssistant()
    {
      var siteSettings = SiteSettings.Create();
      List<SetupStep> steps = AuthenticationSetupChecklist.Steps(siteSettings, new(false, null), false);
      steps.Select(setupStep => setupStep.Id).ShouldBe(["administrator", "identity", "access", "email", "assistant"]);
      steps.Single(setupStep => setupStep.Id == "email").PagePath.ShouldBe("/Admin/Mail");
      siteSettings.SetAssistantEnabled(false);
      steps = AuthenticationSetupChecklist.Steps(siteSettings, new(true, Guid.NewGuid()), true);
      steps[^1].Id.ShouldBe("directory");
      steps.Single(setupStep => setupStep.Id == "assistant").Status.ShouldBe("Off");
      return Task.CompletedTask;
    }

    public static async Task MicrosoftInstructionsShouldUseOnlyTrustedOriginsAndRequireApproval()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await StoreWith(SiteSettings.Create());
      EntraAuthenticationOptions entraAuthenticationOptions = new() { ClientSecret = "private-test-value" };
      using Microsoft.Extensions.Configuration.ConfigurationManager configurationManager = new();
      configurationManager["Publish:Target"] = "aca-neon";
      async Task<string> Instructions()
      {
        OneOf<GetSiteSettings.Response, SharedProblemDetails> result =
          await new TimeWarp.Architecture.Features.Settings.Application.GetSiteSettings.Handler(
            inMemorySiteSettingsStore, Options.Create(entraAuthenticationOptions), new PasskeyHostSightings(),
            FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget, configurationManager)
            .Handle(new GetSiteSettings.Query(), default);
        string prompt = result.AsT0.MicrosoftInstructions;
        prompt.ShouldNotContain("private-test-value");
        prompt.ShouldContain("Wait for my explicit yes");
        prompt.ShouldContain("dev deploy --target aca-neon --yes");
        prompt.ShouldContain("dev entra status --target aca-neon");
        return prompt;
      }

      (await Instructions()).ShouldContain("First setup");
      (await Instructions()).ShouldContain("Ask me whether to accept");
      (await Instructions()).ShouldContain("Ask me for the public HTTPS origin");
      entraAuthenticationOptions.ClientId = Guid.NewGuid().ToString();
      entraAuthenticationOptions.PublicOrigin = "https://old.example";
      (await Instructions()).ShouldContain("Repair");
      (await Instructions()).ShouldNotContain("--audience");
      configurationManager["SiteMetadata:BaseUrl"] = "https://new.example";
      (await Instructions()).ShouldContain("Change of address");
      (await Instructions()).ShouldNotContain("--audience");
      (await Instructions()).ShouldContain("--public-origin https://new.example");
    }

    private sealed class DevelopmentHostEnvironment : Microsoft.Extensions.Hosting.IHostEnvironment
    {
      public string EnvironmentName { get; set; } = "Development";
      public string ApplicationName { get; set; } = "tests";
      public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
      public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }

    public static async Task DevelopmentUsesAutomaticCallbacksOrTheConfiguredAddress()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await StoreWith(SiteSettings.Create());
      foreach (string origin in new[] { "", "https://localhost:63610", "https://named.example" })
      {
        EntraAuthenticationOptions entraAuthenticationOptions = new()
        {
          ClientId = Guid.NewGuid().ToString(), TenantId = Guid.NewGuid().ToString(), ClientSecret = "fixture", PublicOrigin = origin
        };
        OneOf<GetSiteSettings.Response, SharedProblemDetails> result =
          await new TimeWarp.Architecture.Features.Settings.Application.GetSiteSettings.Handler(
            inMemorySiteSettingsStore, Options.Create(entraAuthenticationOptions), new PasskeyHostSightings(),
            FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget, hostEnvironment: new DevelopmentHostEnvironment())
            .Handle(new GetSiteSettings.Query(), default);
        result.AsT0.MicrosoftStatus.ShouldBe("Configured for sign-in");
        result.AsT0.SignInOrigin.ShouldBe(origin.Length == 0 ? "Localhost (automatic)" : origin);
        string[] commands = result.AsT0.MicrosoftInstructions.Split('\n').Where(line => line.StartsWith("dev entra setup", StringComparison.Ordinal)).ToArray();
        commands.Length.ShouldBe(2);
        foreach (string command in commands)
        {
          if (origin.Length == 0) command.ShouldNotContain("--public-origin");
          else command.ShouldContain("--public-origin " + origin);
        }
      }
    }

    public static Task UnconfirmedRegistrationShouldNeverAdvertiseAnyOrganization()
    {
      var siteSettings = SiteSettings.Create(entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any);
      AuthenticationWiring authenticationWiring = new(true, Guid.NewGuid()) { TenantRegistration = "client" };
      string[] ids = AuthenticationSetupChecklist.Visible(siteSettings, authenticationWiring).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ToArray();
      ids.ShouldContain("confirm-work-accounts");
      ids.ShouldNotContain("any-microsoft-365-tenant");
      return Task.CompletedTask;
    }

    public static Task DisabledSignInShouldHideWorkAccountConfirmation()
    {
      var siteSettings = SiteSettings.Create(
        entraSignInEnabled: false,
        entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any);
      AuthenticationWiring authenticationWiring = new(true, Guid.NewGuid()) { TenantRegistration = "client" };
      string[] ids = AuthenticationSetupChecklist.Visible(siteSettings, authenticationWiring)
        .Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ToArray();
      ids.ShouldContain("microsoft-365-configured-not-offered");
      ids.ShouldNotContain("confirm-work-accounts");
      ids.ShouldNotContain("any-microsoft-365-tenant");
      return Task.CompletedTask;
    }

    public static Task MicrosoftInstructionsFollowTheRunningHost()
    {
      var home = Guid.NewGuid();
      AuthenticationWiring authenticationWiring = new(true, home);
      string Prompt(bool local, string? target) =>
        MicrosoftSetupInstructions.Create(authenticationWiring, "https://local.example", "https://local.example", local, target);
      string local = Prompt(true, "aca");
      local.ShouldContain($"dev entra setup --public-origin https://local.example --tenant {home:D} --dry-run");
      local.ShouldContain("Restart the local app");
      local.ShouldContain("dev entra status");
      local.ShouldNotContain("--target");
      local.ShouldNotContain("dev deploy");
      local.ShouldContain("--sync to both setup commands");
      Prompt(false, "aca").ShouldContain("dev deploy --target aca --yes");
      Prompt(false, null).ShouldContain("Ask me which target");
      Prompt(false, "compose").ShouldNotContain("dev entra setup");
      return Task.CompletedTask;
    }

    public static async Task NoChatTargetShowsADismissableRowThatLinksToAdminAi()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await StoreWith(SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts));

      List<AuthenticationSetupChecklistItem> rows = await Read(inMemorySiteSettingsStore, FixedAssistantChatTarget.UnconfiguredFixedAssistantChatTarget);

      rows.Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([AssistantRow]);
      rows[0].Text.ShouldBe("The Ask assistant isn't set up, so it can't answer anyone.");
      rows[0].PagePath.ShouldBe("/Admin/AI");
      rows[0].Anchor.ShouldBe(AuthenticationSetupChecklist.AssistantSettingsAnchor);
      rows[0].DecisionLabel.ShouldBe("Turn off Ask for everyone");
      rows[0].Dismissable.ShouldBeTrue();
    }

    public static async Task AChatTargetHidesTheRow()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await StoreWith(SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts));

      (await Read(inMemorySiteSettingsStore, FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget)).ShouldBeEmpty();
    }

    public static async Task TheAssistantOffHidesTheRow()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await StoreWith(
        SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts, assistantEnabled: false));

      (await Read(inMemorySiteSettingsStore, FixedAssistantChatTarget.UnconfiguredFixedAssistantChatTarget)).ShouldBeEmpty();
    }

    public static async Task RequiredKeyModeHidesTheRow()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await StoreWith(
        SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts, aiByokMode: AiByokMode.Required));

      (await Read(inMemorySiteSettingsStore, FixedAssistantChatTarget.UnconfiguredFixedAssistantChatTarget)).ShouldBeEmpty();
    }

    public static async Task ThisIsIntendedTurnsTheAssistantOffAndTurningItBackOnRestoresTheRow()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await StoreWith(SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts));

      OneOf<MarkAuthenticationSetupIntended.Response, SharedProblemDetails> marked =
        await new TimeWarp.Architecture.Features.Settings.Application.MarkAuthenticationSetupIntended.Handler(
            inMemorySiteSettingsStore,
            Unwired(),
            new PasskeyHostSightings(),
            FixedAssistantChatTarget.UnconfiguredFixedAssistantChatTarget)
          .Handle(new MarkAuthenticationSetupIntended.Command { ItemId = AssistantRow }, default);

      marked.IsT0.ShouldBeTrue();
      marked.AsT0.SetupChecklist.ShouldBeEmpty();
      SiteSettings storedSiteSettings = (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
      storedSiteSettings.AssistantEnabled.ShouldBeFalse();
      storedSiteSettings.AuthenticationSetupIntendedItemIds.ShouldBeEmpty();
      (await Read(inMemorySiteSettingsStore, FixedAssistantChatTarget.UnconfiguredFixedAssistantChatTarget)).ShouldBeEmpty();

      OneOf<UpdateAssistantEnabled.Response, SharedProblemDetails> turnedOn =
        await new TimeWarp.Architecture.Features.Settings.Application.UpdateAssistantEnabled.Handler(inMemorySiteSettingsStore)
          .Handle(new UpdateAssistantEnabled.Command { AssistantEnabled = true, Version = storedSiteSettings.Version }, default);

      turnedOn.IsT0.ShouldBeTrue();
      turnedOn.AsT0.AssistantEnabled.ShouldBeTrue();
      (await Read(inMemorySiteSettingsStore, FixedAssistantChatTarget.UnconfiguredFixedAssistantChatTarget)).Select(authenticationSetupChecklistItem => authenticationSetupChecklistItem.Id).ShouldBe([AssistantRow]);
    }

    public static async Task ThisIsIntendedIsRefusedOnceAChatTargetExists()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = await StoreWith(SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts));

      OneOf<MarkAuthenticationSetupIntended.Response, SharedProblemDetails> refused =
        await new TimeWarp.Architecture.Features.Settings.Application.MarkAuthenticationSetupIntended.Handler(
            inMemorySiteSettingsStore,
            Unwired(),
            new PasskeyHostSightings(),
            FixedAssistantChatTarget.ConfiguredFixedAssistantChatTarget)
          .Handle(new MarkAuthenticationSetupIntended.Command { ItemId = AssistantRow }, default);

      refused.IsT1.ShouldBeTrue();
      refused.AsT1.Status.ShouldBe(400);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().AssistantEnabled.ShouldBeTrue();
    }

    public static Task AStoredIdForTheRowIsNeverKept()
    {
      var siteSettings = SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts);
      AuthenticationWiring authenticationWiring = new(Microsoft365Wired: false, HomeTenantId: null) { AssistantHasChatTarget = false };

      AuthenticationSetupChecklist.IntendedStillInEffect([AssistantRow], siteSettings, authenticationWiring).ShouldBeEmpty();
      return Task.CompletedTask;
    }

    private static async Task<InMemorySiteSettingsStore> StoreWith(SiteSettings siteSettings)
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(siteSettings);
      return inMemorySiteSettingsStore;
    }

    private static async Task<List<AuthenticationSetupChecklistItem>> Read(
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      IAssistantChatTargetCheck assistantChatTargetCheck)
    {
      OneOf<GetSiteSettings.Response, SharedProblemDetails> result =
        await new TimeWarp.Architecture.Features.Settings.Application.GetSiteSettings.Handler(
            inMemorySiteSettingsStore,
            Unwired(),
            new PasskeyHostSightings(),
            assistantChatTargetCheck)
          .Handle(new GetSiteSettings.Query(), default);
      result.IsT0.ShouldBeTrue();
      return result.AsT0.SetupChecklist;
    }

    private static IOptions<EntraAuthenticationOptions> Unwired() => Options.Create(new EntraAuthenticationOptions());
  }
}
