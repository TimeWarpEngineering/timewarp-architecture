#region Purpose
// The server relay's chat target resolution: stored key, replacement without restart, host key
// precedence, one unprotect per turn, and the resolved endpoint and model reaching the factory.
#endregion

#region Design
// UseFakeUpstream is honored in Development and ignored in Production. The fake returns a
// page_context function call and, on the next turn, text that includes the tool result. When
// site_map or navigate is offered it also scripts "where" -> site_map, a site_map result ->
// a markdown link answer, and "take me there" -> navigate. Tool declarations are
// AIFunctionDeclaration, not AIFunction, so the server has no InvokeAsync.
#endregion

namespace AiChatUpstream_;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;
using static AiChatUpstream_.AiChatUpstreamFixture;

internal class AiChatUpstream_Key_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AiChatUpstream_Key_Given_>();

  public static async Task Stored_Key_Is_Sent_And_A_Replacement_Is_Used_Without_A_Restart()
  {
    const string first = "xai-test-key-398-aaaa";
    const string second = "xai-test-key-398-bbbb";
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    CapturingChatClientFactory capturingChatClientFactory = new();
    await using ServiceProvider serviceProvider = Build("Production", useFake: false, apiKey: null, memoryProtectedSecretStore, capturingChatClientFactory);
    await memoryProtectedSecretStore.SetAsync(
      SiteChatTargetNames.Name,
      SiteChatTargetNames.Purpose,
      new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, first).ToPayload(),
      ProtectedSecretSuffix.From(first),
      PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
      DateTimeOffset.UnixEpoch,
      CancellationToken.None);
    IAgentChatUpstream agentChatUpstream = serviceProvider.GetRequiredService<IAgentChatUpstream>();

    OneOf<Response, SharedProblemDetails> firstTurn = await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);
    await memoryProtectedSecretStore.SetAsync(
      SiteChatTargetNames.Name,
      SiteChatTargetNames.Purpose,
      new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, second).ToPayload(),
      ProtectedSecretSuffix.From(second),
      PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
      DateTimeOffset.UnixEpoch,
      CancellationToken.None);
    OneOf<Response, SharedProblemDetails> secondTurn = await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    firstTurn.IsT0.ShouldBeTrue();
    secondTurn.IsT0.ShouldBeTrue();
    capturingChatClientFactory.Keys.ShouldBe([first, second]);
  }

  public static async Task Host_Key_Wins_Over_The_Stored_Key()
  {
    const string host = "xai-host-key-398-hhhh";
    const string stored = "xai-test-key-398-aaaa";
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    CapturingChatClientFactory capturingChatClientFactory = new();
    await memoryProtectedSecretStore.SetAsync(
      SiteChatTargetNames.Name,
      SiteChatTargetNames.Purpose,
      new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, stored).ToPayload(),
      ProtectedSecretSuffix.From(stored),
      PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
      DateTimeOffset.UnixEpoch,
      CancellationToken.None);
    await using ServiceProvider serviceProvider = Build("Production", useFake: false, apiKey: host, memoryProtectedSecretStore, capturingChatClientFactory);
    IAgentChatUpstream agentChatUpstream = serviceProvider.GetRequiredService<IAgentChatUpstream>();

    OneOf<Response, SharedProblemDetails> turn = await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    turn.IsT0.ShouldBeTrue();
    capturingChatClientFactory.Keys.ShouldBe([host]);
    capturingChatClientFactory.Targets.ShouldBe([(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel)]);
  }

  public static async Task Site_Target_Endpoint_And_Model_Reach_The_Factory()
  {
    const string key = "site-target-key-454-ssss";
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    CapturingChatClientFactory capturingChatClientFactory = new();
    await StoreSiteTargetAsync(memoryProtectedSecretStore, new ChatTarget("https://llm.example.test/openai/v1/", "example-site-model", key));
    await using ServiceProvider serviceProvider = Build("Production", useFake: false, apiKey: null, memoryProtectedSecretStore, capturingChatClientFactory);
    IAgentChatUpstream agentChatUpstream = serviceProvider.GetRequiredService<IAgentChatUpstream>();

    OneOf<Response, SharedProblemDetails> turn = await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    turn.IsT0.ShouldBeTrue();
    capturingChatClientFactory.Keys.ShouldBe([key]);
    capturingChatClientFactory.Targets.ShouldBe([("https://llm.example.test/openai/v1", "example-site-model")]);
  }

  public static async Task User_Target_Endpoint_And_Model_Reach_The_Factory()
  {
    const string siteKey = "site-target-key-454-ssss";
    const string userKey = "user-target-key-454-uuuu";
    PrincipalId userPrincipalId = PrincipalId.From(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    CapturingChatClientFactory capturingChatClientFactory = new();
    await StoreSiteTargetAsync(memoryProtectedSecretStore, new ChatTarget("https://llm.example.test/site/v1", "example-site-model", siteKey));
    await StoreUserTargetAsync(memoryProtectedSecretStore, userPrincipalId, new ChatTarget("https://user-llm.example.test/v1", "example-user-model", userKey));
    SwitchingPrincipal switchingPrincipal = new() { PrincipalId = userPrincipalId };
    await using ServiceProvider serviceProvider = Build(
      "Production",
      useFake: false,
      apiKey: null,
      memoryProtectedSecretStore,
      capturingChatClientFactory,
      currentPrincipalAccessor: switchingPrincipal);
    IAgentChatUpstream agentChatUpstream = serviceProvider.GetRequiredService<IAgentChatUpstream>();

    TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration.Response configurationResponse =
      await Configuration(serviceProvider, switchingPrincipal);
    OneOf<Response, SharedProblemDetails> turn = await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    configurationResponse.Model.ShouldBe("example-user-model");
    turn.IsT0.ShouldBeTrue();
    capturingChatClientFactory.Keys.ShouldBe([userKey]);
    capturingChatClientFactory.Targets.ShouldBe([("https://user-llm.example.test/v1", "example-user-model")]);
  }

  public static async Task One_Turn_Unprotects_The_Stored_Key_Once()
  {
    const string key = "xai-test-key-398-aaaa";
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    CapturingChatClientFactory capturingChatClientFactory = new();
    await memoryProtectedSecretStore.SetAsync(
      SiteChatTargetNames.Name,
      SiteChatTargetNames.Purpose,
      new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, key).ToPayload(),
      ProtectedSecretSuffix.From(key),
      PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
      DateTimeOffset.UnixEpoch,
      CancellationToken.None);
    await using ServiceProvider serviceProvider = Build("Production", useFake: false, apiKey: null, memoryProtectedSecretStore, capturingChatClientFactory);
    IAgentChatUpstream agentChatUpstream = serviceProvider.GetRequiredService<IAgentChatUpstream>();

    agentChatUpstream.BeginKeyResolution();
    (await agentChatUpstream.IsConfiguredAsync(CancellationToken.None)).ShouldBeTrue();
    OneOf<Response, SharedProblemDetails> turn = await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    turn.IsT0.ShouldBeTrue();
    memoryProtectedSecretStore.UnprotectCalls.ShouldBe(1);
    capturingChatClientFactory.Keys.ShouldBe([key]);
  }
}
