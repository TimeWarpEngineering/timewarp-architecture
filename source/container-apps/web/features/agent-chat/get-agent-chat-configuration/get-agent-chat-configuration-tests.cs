#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Proves the setup hint is the user-secrets command in Development and the
// AI__Endpoint / AI__Model / AI__ApiKey hint everywhere else, and that the configuration
// handler follows the host environment.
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
        new FixedKeys(storageAvailable: true));

      OneOf<GetAgentChatConfiguration.Response, SharedProblemDetails> result =
        await handler.Handle(new GetAgentChatConfiguration.Query(), CancellationToken.None);

      result.IsT0.ShouldBeTrue();
      result.AsT0.AdminHint.ShouldBeNull();
      result.AsT0.KeyHint.ShouldBe(AiByokCopy.SetYourKey);
      result.AsT0.KeyHint!.ShouldNotContain("Admin → AI");
    }

    private static async Task<GetAgentChatConfiguration.Response> Handle(string environmentName, bool adminStorage)
    {
      Handler handler = new(
        new FixedPrincipal(),
        new UnconfiguredUpstream(),
        Options.Create(new AiChatOptions()),
        new NamedHostEnvironment(environmentName),
        new FixedKeys(adminStorage));
      OneOf<GetAgentChatConfiguration.Response, SharedProblemDetails> result =
        await handler.Handle(new GetAgentChatConfiguration.Query(), CancellationToken.None);
      result.IsT0.ShouldBeTrue();
      return result.AsT0;
    }

    private sealed class FixedPrincipal : ICurrentPrincipalAccessor
    {
      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult<PrincipalId?>(PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")));
    }

    private sealed class FixedKeys(bool storageAvailable) : ISiteChatTarget
    {
      public bool StorageAvailable => storageAvailable;

      public Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> GetStatusAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException();

      public Task<ChatTarget?> ResolveAsync(CancellationToken cancellationToken) =>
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

      public AiByokMode ResolvedAiByokMode => AiByokMode;

      public string MissingKeyDetail(bool development) =>
        AiByokCopy.MissingKeyDetail(AiByokMode, development);

      public Task<bool> IsConfiguredAsync(CancellationToken cancellationToken)
      {
        _ = cancellationToken;
        return Task.FromResult(false);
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
