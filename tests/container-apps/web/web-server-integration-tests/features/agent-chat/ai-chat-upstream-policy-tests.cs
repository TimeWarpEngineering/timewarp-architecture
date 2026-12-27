#region Purpose
// The server relay's user-key policy (Allow / Required / Off) and the per-key chat client cache bound.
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

internal class AiChatUpstream_Policy_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AiChatUpstream_Policy_Given_>();

  public static async Task Both_Handlers_Refuse_Unreadable_User_Keys_And_Storage_Failures()
  {
    PrincipalId principalId = PrincipalId.New();
    SwitchingPrincipal switchingPrincipal = new() { PrincipalId = principalId };
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    await StoreSiteTargetAsync(memoryProtectedSecretStore, new ChatTarget(
      AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, "synthetic-site-key"));
    string name = UserChatTargetNames.NameFor(principalId);
    await memoryProtectedSecretStore.SetAsync(name, UserChatTargetNames.PurposeFor(principalId),
      "invalid payload", "test", principalId, DateTimeOffset.UnixEpoch, CancellationToken.None);
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(aiByokMode: AiByokMode.Allow));
    CapturingChatClientFactory capturingChatClientFactory = new();
    await using ServiceProvider serviceProvider = Build("Production", false, null,
      memoryProtectedSecretStore, capturingChatClientFactory, inMemorySiteSettingsStore, switchingPrincipal);
    ResolutionOnlyUpstream resolutionOnlyUpstream = new(serviceProvider.GetRequiredService<IAgentChatUpstream>());
    using AgentChatAdmission agentChatAdmission = new();
    TimeWarp.Architecture.Features.AgentChats.Application.CompleteAgentChat.Handler handler = new(
      switchingPrincipal, resolutionOnlyUpstream, agentChatAdmission,
      serviceProvider.GetRequiredService<IHostEnvironment>(), inMemorySiteSettingsStore);

    OneOf<Response, SharedProblemDetails> refused = await handler.Handle(UserTurn(), CancellationToken.None);
    refused.AsT1.Detail.ShouldBe(AiByokCopy.ReplaceYourKey);
    foreach (bool admin in new[] { false, true })
    {
      OneOf<TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration.Response, SharedProblemDetails> configuration = await ConfigurationResult(serviceProvider, switchingPrincipal, admin);
      configuration.AsT0.Configured.ShouldBeFalse();
      configuration.AsT0.CanSetUp.ShouldBe(admin);
      configuration.AsT0.KeyHint.ShouldBe(AiByokCopy.ReplaceYourKey);
      configuration.AsT0.AdminHint.ShouldBeNull();
    }

    memoryProtectedSecretStore.FailingName = name;
    OneOf<Response, SharedProblemDetails> failed = await handler.Handle(UserTurn(), CancellationToken.None);
    OneOf<TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration.Response, SharedProblemDetails> failedConfiguration = await ConfigurationResult(serviceProvider, switchingPrincipal, admin: false);
    foreach (SharedProblemDetails sharedProblemDetails in new[] { failed.AsT1, failedConfiguration.AsT1 })
    {
      sharedProblemDetails.Status.ShouldBe(503);
      sharedProblemDetails.Title.ShouldBe(ChatTargetProblems.StorageFailed().Title);
      sharedProblemDetails.Detail.ShouldBe(ChatTargetProblems.StorageFailed().Detail);
    }

    capturingChatClientFactory.Targets.ShouldBeEmpty();
  }

  private sealed class ResolutionOnlyUpstream(IAgentChatUpstream agentChatUpstream) : IAgentChatUpstream
  {
    public string? Model => agentChatUpstream.Model;
    public SharedProblemDetails? StorageSharedProblemDetails => agentChatUpstream.StorageSharedProblemDetails;
    public void BeginKeyResolution() => agentChatUpstream.BeginKeyResolution();
    public Task<bool> IsConfiguredAsync(CancellationToken cancellationToken) => agentChatUpstream.IsConfiguredAsync(cancellationToken);
    public string MissingKeyDetail(bool development) => agentChatUpstream.MissingKeyDetail(development);
    public Task<OneOf<Response, SharedProblemDetails>> CompleteAsync(Command command, CancellationToken cancellationToken) =>
      throw new InvalidOperationException("A refused turn must never reach CompleteAsync.");
  }

  public static async Task Allow_Sends_The_Signed_In_Users_Key_And_A_Policy_Change_Is_The_Next_Turn()
  {
    const string userKey = "xai-user-key-399-aaaa";
    const string siteKey = "xai-site-key-399-ssss";
    PrincipalId userAPrincipalId = PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
    PrincipalId userBPrincipalId = PrincipalId.From(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    await memoryProtectedSecretStore.SetAsync(
      UserChatTargetNames.NameFor(userAPrincipalId),
      UserChatTargetNames.PurposeFor(userAPrincipalId),
      new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, userKey).ToPayload(),
      ProtectedSecretSuffix.From(userKey),
      userAPrincipalId,
      DateTimeOffset.UnixEpoch,
      CancellationToken.None);
    await memoryProtectedSecretStore.SetAsync(
      SiteChatTargetNames.Name,
      SiteChatTargetNames.Purpose,
      new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, siteKey).ToPayload(),
      ProtectedSecretSuffix.From(siteKey),
      userAPrincipalId,
      DateTimeOffset.UnixEpoch,
      CancellationToken.None);
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
    SwitchingPrincipal switchingPrincipal = new() { PrincipalId = userAPrincipalId };
    CapturingChatClientFactory capturingChatClientFactory = new();
    await using ServiceProvider serviceProvider = Build(
      "Production",
      useFake: false,
      apiKey: null,
      memoryProtectedSecretStore,
      capturingChatClientFactory,
      inMemorySiteSettingsStore,
      switchingPrincipal);
    IAgentChatUpstream agentChatUpstream = serviceProvider.GetRequiredService<IAgentChatUpstream>();

    OneOf<Response, SharedProblemDetails> userTurn = await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);
    SiteSettings? currentSiteSettings = await inMemorySiteSettingsStore.GetAsync();
    currentSiteSettings.ShouldNotBeNull();
    currentSiteSettings.SetAiByokMode(AiByokMode.Off);
    await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);
    OneOf<Response, SharedProblemDetails> offTurn = await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);
    currentSiteSettings = await inMemorySiteSettingsStore.GetAsync();
    currentSiteSettings.ShouldNotBeNull();
    currentSiteSettings.SetAiByokMode(AiByokMode.Required);
    await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);
    OneOf<Response, SharedProblemDetails> requiredTurn =
      await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);
    currentSiteSettings = await inMemorySiteSettingsStore.GetAsync();
    currentSiteSettings.ShouldNotBeNull();
    currentSiteSettings.SetAiByokMode(AiByokMode.Allow);
    await inMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);
    switchingPrincipal.PrincipalId = userBPrincipalId;
    OneOf<Response, SharedProblemDetails> otherTurn = await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    userTurn.IsT0.ShouldBeTrue();
    offTurn.IsT0.ShouldBeTrue();
    requiredTurn.IsT0.ShouldBeTrue();
    otherTurn.IsT0.ShouldBeTrue();
    capturingChatClientFactory.Keys.ShouldBe([userKey, siteKey, userKey, siteKey]);
    agentChatUpstream.MissingKeyDetail(development: false).ShouldNotContain(userKey);
  }

  public static async Task Required_Names_Profile_And_Omits_The_Admin_Hint()
  {
    const string siteKey = "xai-site-key-399-ssss";
    PrincipalId userAPrincipalId = PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    await memoryProtectedSecretStore.SetAsync(
      SiteChatTargetNames.Name,
      SiteChatTargetNames.Purpose,
      new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, siteKey).ToPayload(),
      ProtectedSecretSuffix.From(siteKey),
      userAPrincipalId,
      DateTimeOffset.UnixEpoch,
      CancellationToken.None);
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(aiByokMode: AiByokMode.Required));
    SwitchingPrincipal switchingPrincipal = new() { PrincipalId = userAPrincipalId };
    await using ServiceProvider serviceProvider = Build(
      "Production",
      useFake: false,
      apiKey: null,
      memoryProtectedSecretStore,
      new CapturingChatClientFactory(),
      inMemorySiteSettingsStore,
      switchingPrincipal);
    TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration.Response response =
      await Configuration(serviceProvider, switchingPrincipal);

    response.Configured.ShouldBeFalse();
    response.AdminHint.ShouldBeNull();
    response.KeyHint.ShouldBe(AiByokCopy.SetYourKey);
    response.KeyHint!.ShouldNotContain(siteKey);
  }

  public static async Task Off_Names_An_Admin_And_Does_Not_Use_The_User_Key()
  {
    const string userKey = "xai-user-key-399-aaaa";
    PrincipalId userAPrincipalId = PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    await memoryProtectedSecretStore.SetAsync(
      UserChatTargetNames.NameFor(userAPrincipalId),
      UserChatTargetNames.PurposeFor(userAPrincipalId),
      new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, userKey).ToPayload(),
      ProtectedSecretSuffix.From(userKey),
      userAPrincipalId,
      DateTimeOffset.UnixEpoch,
      CancellationToken.None);
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(aiByokMode: AiByokMode.Off));
    SwitchingPrincipal switchingPrincipal = new() { PrincipalId = userAPrincipalId };
    await using ServiceProvider serviceProvider = Build(
      "Production",
      useFake: false,
      apiKey: null,
      memoryProtectedSecretStore,
      new CapturingChatClientFactory(),
      inMemorySiteSettingsStore,
      switchingPrincipal);
    TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration.Response response =
      await Configuration(serviceProvider, switchingPrincipal);

    response.Configured.ShouldBeFalse();
    response.AdminHint.ShouldBe(AiChatDefaults.AdminAiSentence);
    response.KeyHint.ShouldBe(AiByokCopy.AskAdmin + " " + AiChatDefaults.HostSetupText(development: false));
    response.KeyHint!.ShouldNotContain(userKey);
  }

  public static async Task Two_Keys_Alternating_Reuse_The_Cached_Clients()
  {
    PrincipalId userAPrincipalId = PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
    PrincipalId userBPrincipalId = PrincipalId.From(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    await StoreUserKeyAsync(memoryProtectedSecretStore, userAPrincipalId, "xai-user-key-399-aaaa");
    await StoreUserKeyAsync(memoryProtectedSecretStore, userBPrincipalId, "xai-user-key-399-bbbb");
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(aiByokMode: AiByokMode.Required));
    SwitchingPrincipal switchingPrincipal = new() { PrincipalId = userAPrincipalId };
    TrackingChatClientFactory trackingChatClientFactory = new();
    await using ServiceProvider serviceProvider = Build(
      "Production",
      useFake: false,
      apiKey: null,
      memoryProtectedSecretStore,
      trackingChatClientFactory,
      inMemorySiteSettingsStore,
      switchingPrincipal);
    IAgentChatUpstream agentChatUpstream = serviceProvider.GetRequiredService<IAgentChatUpstream>();

    for (int turn = 0; turn < 10; turn++)
    {
      switchingPrincipal.PrincipalId = turn % 2 == 0 ? userAPrincipalId : userBPrincipalId;
      OneOf<Response, SharedProblemDetails> result =
        await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);
      result.IsT0.ShouldBeTrue();
    }

    trackingChatClientFactory.Created.ShouldBe(2);
    trackingChatClientFactory.Live.ShouldBe(2);
  }

  public static async Task Distinct_Keys_Past_The_Cache_Bound_Do_Not_Keep_Every_Client()
  {
    const int keys = AiChatUpstream.MaxCachedClients + 4;
    MemoryProtectedSecretStore memoryProtectedSecretStore = new();
    PrincipalId[] users = new PrincipalId[keys];
    for (int index = 0; index < keys; index++)
    {
      users[index] = PrincipalId.From(Guid.Parse($"00000000-0000-0000-0000-{index + 1:x12}"));
      await StoreUserKeyAsync(memoryProtectedSecretStore, users[index], $"xai-user-key-399-{index:x4}");
    }

    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(aiByokMode: AiByokMode.Required));
    SwitchingPrincipal switchingPrincipal = new() { PrincipalId = users[0] };
    TrackingChatClientFactory trackingChatClientFactory = new();
    await using ServiceProvider serviceProvider = Build(
      "Production",
      useFake: false,
      apiKey: null,
      memoryProtectedSecretStore,
      trackingChatClientFactory,
      inMemorySiteSettingsStore,
      switchingPrincipal);
    IAgentChatUpstream agentChatUpstream = serviceProvider.GetRequiredService<IAgentChatUpstream>();

    foreach (PrincipalId userPrincipalId in users)
    {
      switchingPrincipal.PrincipalId = userPrincipalId;
      OneOf<Response, SharedProblemDetails> result =
        await agentChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);
      result.IsT0.ShouldBeTrue();
    }

    trackingChatClientFactory.Created.ShouldBe(keys);
    trackingChatClientFactory.Live.ShouldBe(AiChatUpstream.MaxCachedClients);
  }
}
