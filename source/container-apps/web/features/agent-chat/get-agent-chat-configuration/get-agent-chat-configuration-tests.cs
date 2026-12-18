#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:include ../../../platform/authorization/caller-permission-check-fakes-tests.cs
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Proves the setup hint is the user-secrets command in Development and the
// AI__Endpoint / AI__Model / AI__ApiKey hint everywhere else, and that the configuration
// handler follows the host environment. Endpoint is returned only when the host chat target won.
// Task 635: a caller without settings.write gets no setup text (no command, no configuration key,
// no user-secrets id), and a turned-off assistant answers the named AssistantOff problem.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentChats
{

  using Microsoft.Extensions.FileProviders;
  using Microsoft.Extensions.Hosting;
  using Microsoft.Extensions.Options;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Authorization;
  using TimeWarp.Architecture.Features.AgentChats.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using Handler = TimeWarp.Architecture.Features.AgentChats.Application.GetAgentChatConfiguration.Handler;

  [TestTag("Unit")]
  internal class GetAgentChatConfigurationHint_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetAgentChatConfigurationHint_Given_>();

    public static Task Development_Hint_Is_The_User_Secrets_Command()
    {
      string command = AiChatDefaults.HostSetupText(development: true);
      command.ShouldBe(AiChatDefaults.SetupCommand);
      command.ShouldNotContain("Admin");
      return Task.CompletedTask;
    }

    public static Task Other_Environments_Name_The_Variable_And_Hide_The_User_Secrets_Id()
    {
      string hint = AiChatDefaults.HostSetupText(development: false);
      hint.ShouldBe(AiChatDefaults.DeployedSetupHint);
      hint.ShouldContain("AI__Endpoint");
      hint.ShouldContain("AI__Model");
      hint.ShouldContain("AI__ApiKey");
      hint.ShouldNotContain("Admin");
      hint.ShouldNotContain(AiChatDefaults.UserSecretsId);
      hint.ShouldNotContain("user-secrets");
      return Task.CompletedTask;
    }

    public static async Task Development_Handler_Returns_The_User_Secrets_Command()
    {
      GetAgentChatConfiguration.Response response = await Handle("Development", adminStorage: true);

      response.SetupCommand.ShouldBe(AiChatDefaults.SetupCommand);
      response.SetupCommand.ShouldNotContain("Admin");
      response.AdminHint.ShouldBe(AiChatDefaults.AdminAiSentence);

      GetAgentChatConfiguration.Response withoutStorageResponse = await Handle("Development", adminStorage: false);
      withoutStorageResponse.SetupCommand.ShouldBe(AiChatDefaults.SetupCommand);
      withoutStorageResponse.AdminHint.ShouldBeNull();
    }

    public static async Task Production_Handler_Does_Not_Name_User_Secrets()
    {
      await AssertDeployed("Production");
    }

    public static async Task Testing_Handler_Does_Not_Name_User_Secrets()
    {
      await AssertDeployed("Testing");
    }

    public static async Task Staging_Handler_Does_Not_Name_User_Secrets()
    {
      await AssertDeployed("Staging");
    }

    private static async Task AssertDeployed(string environmentName)
    {
      GetAgentChatConfiguration.Response response = await Handle(environmentName, adminStorage: true);
      response.SetupCommand.ShouldBe(AiChatDefaults.DeployedSetupHint);
      response.SetupCommand.ShouldNotContain(AiChatDefaults.UserSecretsId);
      response.SetupCommand.ShouldNotContain("user-secrets");
      response.SetupCommand.ShouldNotContain("Admin");
      response.SetupCommand.ShouldContain("AI__Endpoint");
      response.SetupCommand.ShouldContain("AI__Model");
      response.SetupCommand.ShouldContain("AI__ApiKey");
      response.AdminHint.ShouldBe(AiChatDefaults.AdminAiSentence);
    }

    public static async Task Required_Omits_The_Admin_Hint_And_Names_Profile()
    {
      Handler handler = new(
        new FixedPrincipal(),
        new UnconfiguredUpstream { AiByokMode = AiByokMode.Required },
        Options.Create(new AiChatOptions()),
        new NamedHostEnvironment("Production"),
        new FixedKeys(storageAvailable: true),
        new InMemorySiteSettingsStore(),
        Caller(admin: true));

      OneOf<GetAgentChatConfiguration.Response, SharedProblemDetails> result =
        await handler.Handle(new GetAgentChatConfiguration.Query(), CancellationToken.None);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AdminHint.ShouldBeNull();
      result.AsT0.KeyHint.ShouldBe(AiByokCopy.SetYourKey);
      result.AsT0.KeyHint!.ShouldNotContain("Admin → AI");
    }

    public static async Task Site_Target_Reports_Its_Model_But_Not_Its_Endpoint()
    {
      Handler handler = new(
        new FixedPrincipal(),
        new UnconfiguredUpstream { Configured = true, SiteModel = "site-model" },
        Options.Create(new AiChatOptions()),
        new NamedHostEnvironment("Production"),
        new FixedKeys(storageAvailable: true),
        new InMemorySiteSettingsStore(),
        Caller(admin: true));

      OneOf<GetAgentChatConfiguration.Response, SharedProblemDetails> result =
        await handler.Handle(new GetAgentChatConfiguration.Query(), CancellationToken.None);

      result.IsT0.ShouldBeTrue();
      result.AsT0.Configured.ShouldBeTrue();
      result.AsT0.Model.ShouldBe("site-model");
      result.AsT0.Endpoint.ShouldBeNull();
      result.AsT0.ManagedByHost.ShouldBeFalse();
    }

    public static async Task Host_Target_Reports_Its_Endpoint_And_Model()
    {
      Handler handler = new(
        new FixedPrincipal(),
        new UnconfiguredUpstream { Configured = true },
        Options.Create(new AiChatOptions
        {
          Endpoint = "https://llm.example.test/v1",
          Model = "example-host-model",
          ApiKey = "host-secret-key",
        }),
        new NamedHostEnvironment("Production"),
        new FixedKeys(storageAvailable: true),
        new InMemorySiteSettingsStore(),
        Caller(admin: true));

      OneOf<GetAgentChatConfiguration.Response, SharedProblemDetails> result =
        await handler.Handle(new GetAgentChatConfiguration.Query(), CancellationToken.None);

      result.IsT0.ShouldBeTrue();
      result.AsT0.Model.ShouldBe("example-host-model");
      result.AsT0.Endpoint.ShouldBe("https://llm.example.test/v1");
      result.AsT0.ManagedByHost.ShouldBeTrue();
    }

    private static async Task<GetAgentChatConfiguration.Response> Handle(string environmentName, bool adminStorage)
    {
      Handler handler = new(
        new FixedPrincipal(),
        new UnconfiguredUpstream(),
        Options.Create(new AiChatOptions()),
        new NamedHostEnvironment(environmentName),
        new FixedKeys(adminStorage),
        new InMemorySiteSettingsStore(),
        Caller(admin: true));
      OneOf<GetAgentChatConfiguration.Response, SharedProblemDetails> result =
        await handler.Handle(new GetAgentChatConfiguration.Query(), CancellationToken.None);
      result.IsT0.ShouldBeTrue();
      return result.AsT0;
    }

    public static async Task Member_Gets_A_Plain_Hint_With_No_Setup_Text()
    {
      foreach (string environmentName in new[] { "Development", "Production" })
      {
        foreach (AiByokMode aiByokMode in new[] { AiByokMode.Allow, AiByokMode.Required, AiByokMode.Off })
        {
          Handler handler = new(
            new FixedPrincipal(),
            new UnconfiguredUpstream { AiByokMode = aiByokMode },
            Options.Create(new AiChatOptions()),
            new NamedHostEnvironment(environmentName),
            new FixedKeys(storageAvailable: true),
            new InMemorySiteSettingsStore(),
            Caller(admin: false));

          OneOf<GetAgentChatConfiguration.Response, SharedProblemDetails> result =
            await handler.Handle(new GetAgentChatConfiguration.Query(), CancellationToken.None);

          result.IsT0.ShouldBeTrue();
          GetAgentChatConfiguration.Response response = result.AsT0;
          response.CanSetUp.ShouldBeFalse();
          response.SetupCommand.ShouldBeEmpty();
          response.AdminHint.ShouldBeNull();
          string keyHint = response.KeyHint.ShouldNotBeNull();
          keyHint.ShouldBe(AiByokCopy.MemberMissingKeyDetail(aiByokMode));
          keyHint.ShouldNotContain(AiChatDefaults.UserSecretsId);
          keyHint.ShouldNotContain("user-secrets");
          keyHint.ShouldNotContain("AI__");
          keyHint.ShouldNotContain("AI:");
        }
      }
    }

    public static async Task Admin_Gets_The_Setup_Text_And_CanSetUp()
    {
      GetAgentChatConfiguration.Response response = await Handle("Development", adminStorage: true);

      response.CanSetUp.ShouldBeTrue();
      response.SetupCommand.ShouldBe(AiChatDefaults.SetupCommand);
      response.KeyHint.ShouldBe(AiByokCopy.MissingKeyDetail(AiByokMode.Allow, development: true));
    }

    public static async Task Assistant_Off_Returns_The_Named_Problem()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(assistantEnabled: false), CancellationToken.None);
      Handler handler = new(
        new FixedPrincipal(),
        new UnconfiguredUpstream(),
        Options.Create(new AiChatOptions()),
        new NamedHostEnvironment("Development"),
        new FixedKeys(storageAvailable: true),
        inMemorySiteSettingsStore,
        Caller(admin: true));

      OneOf<GetAgentChatConfiguration.Response, SharedProblemDetails> result =
        await handler.Handle(new GetAgentChatConfiguration.Query(), CancellationToken.None);

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(409);
      result.AsT1.Type.ShouldBe(AiChatDefaults.AssistantOffProblemType);
      result.AsT1.Title.ShouldNotBe("AI not configured");
    }

    private static CallerPermissionCheck Caller(bool admin)
    {
      HumanPermissionGrants humanPermissionGrants = new();
      if (admin)
      {
        humanPermissionGrants.Grant(FixedPrincipal.FixedPrincipalId, PermissionIds.SettingsWrite);
      }

      return CallerPermissionCheckFactory.Create(new FixedPrincipal(), humanPermissionGrants, NoHeldAgentScopes.SharedNoHeldAgentScopes);
    }

    private sealed class FixedPrincipal : ICurrentPrincipalAccessor
    {
      public static PrincipalId FixedPrincipalId { get; } = PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult<PrincipalId?>(FixedPrincipalId);
    }

    private sealed class FixedKeys(bool storageAvailable) : ISiteChatTarget
    {
      public bool StorageAvailable => storageAvailable;

      public Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> GetStatusAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException();

      public Task<ChatTarget?> ResolveAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException();

      public Task<ChatTarget?> ReadStoredAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException();

      public Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> SetAsync(
        string endpoint,
        string model,
        string apiKey,
        PrincipalId setByPrincipalId,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

      public Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> ClearAsync(
        PrincipalId setByPrincipalId,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    }

    private sealed class UnconfiguredUpstream : IAgentChatUpstream
    {
      public AiByokMode AiByokMode { get; init; } = AiByokMode.Allow;

      public bool Configured { get; init; }

      public string? SiteModel { get; init; }

      public AiByokMode ResolvedAiByokMode => AiByokMode;

      public string? ResolvedModel => SiteModel;

      public string MissingKeyDetail(bool development) =>
        AiByokCopy.MissingKeyDetail(AiByokMode, development);

      public Task<bool> IsConfiguredAsync(CancellationToken cancellationToken)
      {
        _ = cancellationToken;
        return Task.FromResult(Configured);
      }

      public string? Model => null;

      public Task<OneOf<CompleteAgentChat.Response, SharedProblemDetails>> CompleteAsync
      (
        CompleteAgentChat.Command command,
        CancellationToken cancellationToken
      )
      {
        _ = command;
        _ = cancellationToken;
        throw new NotSupportedException(nameof(CompleteAsync));
      }
    }

    private sealed class NamedHostEnvironment(string environmentName) : IHostEnvironment
    {
      public string EnvironmentName { get; set; } = environmentName;

      public string ApplicationName { get; set; } = "tests";

      public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

      public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
  }
}
