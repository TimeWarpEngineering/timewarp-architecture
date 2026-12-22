#region Purpose
// Shared private helpers and nested test doubles (RecordingChatClient, TagSpa) for the AskTag_Should_ partial class.
#endregion

namespace AskTag_;

[TestTag("Unit")]
internal partial class AskTag_Should_
{

  private static async Task<string> RenderAdminSectionAsync(string[] permissions)
  {
    using TagSpa tagSpa = new(permissions);
    using IServiceScope serviceScope = tagSpa.ServiceProvider.CreateScope();
    await using HtmlRenderer htmlRenderer = new(serviceScope.ServiceProvider, NullLoggerFactory.Instance);
    return await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      RenderFragment sectionRenderFragment = renderTreeBuilder =>
      {
        renderTreeBuilder.OpenComponent<Section>(0);
        renderTreeBuilder.AddComponentParameter(1, nameof(Section.Title), "Admin only");
        renderTreeBuilder.AddComponentParameter(2, nameof(Section.Policy), PermissionIds.AdminFeedbackRead);
        renderTreeBuilder.AddComponentParameter(3, nameof(Section.ChildContent), (RenderFragment)(contentRenderTreeBuilder => contentRenderTreeBuilder.AddContent(0, "Secret admin text")));
        renderTreeBuilder.CloseComponent();
      };
      ParameterView parameterView = ParameterView.FromDictionary
      (
        new Dictionary<string, object?> { [nameof(CascadingAuthenticationState.ChildContent)] = sectionRenderFragment }
      );
      Microsoft.AspNetCore.Components.Web.HtmlRendering.HtmlRootComponent htmlRootComponent = await htmlRenderer.RenderComponentAsync<CascadingAuthenticationState>(parameterView);
      await htmlRootComponent.QuiescenceTask;
      return htmlRootComponent.ToHtmlString();
    });
  }

  private static AskTagCandidate Candidate(string kind, string label) =>
    new(kind, label, label + " text", DataQa: null, Landmark: null, Reference: null);

  private static AskTagCandidate Row(string reference) =>
    new("Feedback row", "Dark theme broken", "Dark theme broken Bug Open", "AdminFeedbackRow", "Card: Feedback", reference);

  private static readonly JsonSerializerOptions WebJsonSerializerOptions = new(JsonSerializerDefaults.Web);

  private static string RowJson(string prefix) => JsonSerializer.Serialize(Row("@" + prefix + ":" + FeedbackId), WebJsonSerializerOptions);

  private sealed class RecordingChatClient : IChatClient
  {
    public List<List<ChatMessage>> Requests { get; } = [];

    public List<ChatOptions?> Options { get; } = [];

    public bool Fail { get; init; }

    public Task<ChatResponse> GetResponseAsync
    (
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      CancellationToken cancellationToken = default
    )
    {
      if (Fail)
      {
        throw new InvalidOperationException("upstream failed");
      }

      Requests.Add([.. messages]);
      Options.Add(options);
      return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync
    (
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
      ChatResponse chatResponse = await GetResponseAsync(messages, options, cancellationToken);
      foreach (ChatResponseUpdate chatResponseUpdate in chatResponse.ToChatResponseUpdates())
      {
        yield return chatResponseUpdate;
      }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
  }

  private sealed class TagSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public ClaimsPrincipal UserClaimsPrincipal { get; }

    private readonly object ModuleFake;

    public IReadOnlyList<object?> ModuleCalls(string identifier) =>
    [
      .. Fake.GetCalls(ModuleFake)
        .Where(completedFakeObjectCall => Equals(completedFakeObjectCall.Arguments.FirstOrDefault(), identifier))
        .Select(static completedFakeObjectCall => completedFakeObjectCall.Arguments.OfType<object?[]>().FirstOrDefault()?.FirstOrDefault()),
    ];

    public TagSpa(string[]? permissions, Func<ValueTask<string?>>? pick = null, Func<ValueTask<bool>>? start = null)
    {
      UserClaimsPrincipal = permissions is null
        ? new ClaimsPrincipal(new ClaimsIdentity())
        : new ClaimsPrincipal(new ClaimsIdentity(
          [
            new Claim("sub", Guid.NewGuid().ToString()),
            .. permissions.Select(static permission => new Claim(PermissionIds.ClaimType, permission)),
          ],
          authenticationType: "test"));

      IJSObjectReference moduleJSObjectReference = A.Fake<IJSObjectReference>();
      ModuleFake = moduleJSObjectReference;
      Func<ValueTask<string?>> answer = pick ?? (static () => new ValueTask<string?>(""));
      Func<ValueTask<bool>> armed = start ?? (static () => new ValueTask<bool>(true));
      A.CallTo(moduleJSObjectReference).WithReturnType<ValueTask<string?>>().ReturnsLazily(answer);
      A.CallTo(moduleJSObjectReference).WithReturnType<ValueTask<bool>>().ReturnsLazily(armed);
      IJSRuntime jsRuntime = A.Fake<IJSRuntime>();
      A.CallTo(jsRuntime).WithReturnType<ValueTask<IJSObjectReference>>().Returns(new ValueTask<IJSObjectReference>(moduleJSObjectReference));

      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
      serviceCollection.AddFluentUIComponents();
      serviceCollection.AddWebSpaGeneratedMediator();
      serviceCollection.AddTimeWarpState
      (
        timeWarpStateOptions =>
        {
          timeWarpStateOptions.Assemblies =
          [
            typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
            typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
          ];
        }
      );
      serviceCollection.AddTimeWarpStateBlazor();
      serviceCollection.AddActionCatalog(typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly);
      serviceCollection.AddTimeWarpStatePersistence();
      serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new FixedAuthenticationStateProvider(UserClaimsPrincipal));
      serviceCollection.AddScoped(_ => jsRuntime);
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();
      serviceCollection.AddScoped<IWebServerApiService>(serviceProvider => new MockWebApiService
      (
        A.Fake<IApiService>(),
        serviceProvider.GetRequiredService<ILogger<MockWebApiService>>(),
        serviceProvider
      ));

      ServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }

  private sealed class FixedAuthenticationStateProvider(ClaimsPrincipal userClaimsPrincipal) : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(userClaimsPrincipal));
  }
}
