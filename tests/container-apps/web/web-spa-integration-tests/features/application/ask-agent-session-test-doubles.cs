#region Purpose
// In-proc host and scripted chat clients for the Ask session remount proofs.
#endregion

#region Design
// SessionHost is the readiness host plus AskAgentSession, a scripted chat configuration, and
// dictionary local storage so the panel's first render can dismiss nothing. RemountHost hides
// and shows AgentAsk when RemountSignal changes, which is the TimeWarpPage dispose and remount.
// NavigatingChatClient's reply waits until the test has remounted. HeldChatClient stays open
// until the conversation cancels the stream. RecordingRuntime also records each call on an
// imported module as module:<export> (task 616), and SessionHost takes an optional registration
// that runs last, so a test can swap the action catalog. This file is a project test, not a standalone
// runfile: the integration project compiles it, and CI runs that project.
#endregion

namespace AskAgentSession_;

internal partial class AskAgentSession_Should_
{
  private sealed class RemountSignal
  {
    private Action? Changed;

    public bool Show { get; private set; } = true;

    public void Listen(Action onChanged) => Changed += onChanged;

    public void Forget(Action onChanged) => Changed -= onChanged;

    public void Set(bool show)
    {
      Show = show;
      Changed?.Invoke();
    }
  }

  private sealed class RemountHost : ComponentBase, IDisposable
  {
    [Inject] public RemountSignal RemountSignal { get; set; } = null!;

    [Parameter] public Action<AgentAsk?>? Capture { get; set; }

    protected override void OnInitialized()
    {
      base.OnInitialized();
      RemountSignal.Listen(RequestRender);
    }

    public void Dispose() => RemountSignal.Forget(RequestRender);

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      if (!RemountSignal.Show)
      {
        Capture?.Invoke(null);
        return;
      }

      builder.OpenComponent<AgentAsk>(0);
      builder.AddComponentReferenceCapture(1, instance => Capture?.Invoke((AgentAsk)instance));
      builder.CloseComponent();
    }

    private void RequestRender() => _ = InvokeAsync(StateHasChanged);
  }

  private sealed class NavigatingChatClient : IChatClient
  {
    private readonly TaskCompletionSource ToolResultReachedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource RemountedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int Phase;

    public Task ToolResultReached => ToolResultReachedTaskCompletionSource.Task;

    public int NavigateOffers { get; private set; }

    public IReadOnlyList<ChatMessage>? SecondTurn { get; private set; }

    public string? SecondTurnInstructions { get; private set; }

    public void Continue() => RemountedTaskCompletionSource.TrySetResult();

    public async Task<ChatResponse> GetResponseAsync(
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      CancellationToken cancellationToken = default)
    {
      List<ChatMessage> list = [.. messages];
      cancellationToken.ThrowIfCancellationRequested();
      if (Phase == 0)
      {
        Phase = 1;
        NavigateOffers++;
        FunctionCallContent functionCallContent = new(
          "call-navigate",
          AgentNavigate.ToolName,
          new Dictionary<string, object?> { ["url"] = "/Admin/Roles/New" });
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, [functionCallContent]));
      }

      if (Phase == 1)
      {
        Phase = 2;
        ToolResultReachedTaskCompletionSource.TrySetResult();
        await RemountedTaskCompletionSource.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, "Opened the new role page."));
      }

      SecondTurn = list;
      SecondTurnInstructions = options?.Instructions;
      return new ChatResponse(new ChatMessage(ChatRole.Assistant, "The new role page is open."));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
      ChatResponse chatResponse = await GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
      foreach (ChatMessage chatMessage in chatResponse.Messages)
      {
        yield return new ChatResponseUpdate(chatMessage.Role, chatMessage.Contents);
      }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
  }

  private sealed class AliasCallChatClient(string toolName) : IChatClient
  {
    private bool Called;

    public List<string> OfferedToolNames { get; } = [];

    public List<string> CalledToolNames { get; } = [];

    public Task<ChatResponse> GetResponseAsync(
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      CancellationToken cancellationToken = default)
    {
      cancellationToken.ThrowIfCancellationRequested();
      foreach (AITool aiTool in options?.Tools ?? [])
      {
        OfferedToolNames.Add(aiTool.Name);
      }

      foreach (FunctionCallContent functionCallContent in messages.SelectMany(static chatMessage => chatMessage.Contents).OfType<FunctionCallContent>())
      {
        CalledToolNames.Add(functionCallContent.Name);
      }

      if (!Called && options?.Tools?.Any(aiTool => aiTool.Name == toolName) == true)
      {
        Called = true;
        FunctionCallContent functionCallContent = new("call-alias", toolName, new Dictionary<string, object?>());
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, [functionCallContent])));
      }

      return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Done.")));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
      ChatResponse chatResponse = await GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
      foreach (ChatMessage chatMessage in chatResponse.Messages)
      {
        yield return new ChatResponseUpdate(chatMessage.Role, chatMessage.Contents);
      }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
  }

  private sealed class HeldChatClient : IChatClient
  {
    public TaskCompletionSource StartedTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource CancelledTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<ChatResponse> GetResponseAsync(
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      CancellationToken cancellationToken = default) =>
      throw new NotSupportedException(nameof(GetResponseAsync));

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
      _ = messages;
      _ = options;
      StartedTaskCompletionSource.TrySetResult();
      try
      {
        await Task.Delay(System.Threading.Timeout.Infinite, cancellationToken).ConfigureAwait(false);
      }
      catch (OperationCanceledException)
      {
        CancelledTaskCompletionSource.TrySetResult();
        throw;
      }

      yield break;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
  }

  private sealed class SessionHost : IDisposable
  {
    private readonly ServiceProvider ServiceProvider;

    public RecordingRuntime RecordingRuntime { get; } = new();

    public SessionHost(IChatClient chatClient, Action<IServiceCollection>? configure = null)
    {
      ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity(
        [
          new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
          .. PermissionIds.All.Select(static permission => new Claim(PermissionIds.ClaimType, permission)),
        ],
        authenticationType: "test"));
      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
      serviceCollection.AddFluentUIComponents();
      serviceCollection.AddWebSpaGeneratedMediator();
      serviceCollection.AddTimeWarpState(timeWarpStateOptions =>
      {
        timeWarpStateOptions.Assemblies =
        [
          typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
          typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly,
        ];
      });
      serviceCollection.AddTimeWarpStateBlazor();
      serviceCollection.AddActionCatalog(typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly);
      serviceCollection.AddTimeWarpStatePersistence();
      serviceCollection.AddBlazoredLocalStorage();
      serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new FixedAuthenticationStateProvider(userClaimsPrincipal));
      serviceCollection.AddScoped<IJSRuntime>(_ => RecordingRuntime);
      serviceCollection.AddScoped(serviceProvider => new AskDiagnostics(isDevelopment: true, serviceProvider.GetRequiredService<IJSRuntime>()));
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();
      serviceCollection.AddScoped<PageAgentRoute>();
      serviceCollection.AddScoped<AgentCallOutcome>();
      serviceCollection.AddScoped<AskConversationThreads>();
      serviceCollection.AddScoped<AskAgentSession>();
      serviceCollection.AddScoped<RemountSignal>();
      serviceCollection.AddScoped<IWebServerApiService>(_ => new ScriptedServer());
      serviceCollection.AddSingleton<IChatClient>(chatClient);
      configure?.Invoke(serviceCollection);
      ServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public IServiceScope CreateScope() => ServiceProvider.CreateScope();

    public void Dispose() => ServiceProvider.Dispose();
  }

  private sealed class ScriptedServer : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>(
      IApiRequest apiRequest,
      CancellationToken cancellationToken) where TResponse : class
    {
      _ = apiRequest;
      _ = cancellationToken;
      if (typeof(TResponse) == typeof(GetAgentChatConfiguration.Response))
      {
        GetAgentChatConfiguration.Response response = new()
        {
          Configured = true,
          SetupCommand = AiChatDefaults.SetupCommand,
          Model = "grok-4.7",
        };
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(
          (TResponse)(object)response);
      }

      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(
        new SharedProblemDetails { Status = 500, Title = "No scripted outcome" });
    }
  }

  private sealed class FixedAuthenticationStateProvider(ClaimsPrincipal userClaimsPrincipal) : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(userClaimsPrincipal));
  }

  private sealed class RecordingRuntime : IJSRuntime
  {
    public List<(string Identifier, object?[] Arguments)> Calls { get; } = [];

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
      Calls.Add((identifier, args ?? []));
      if (string.Equals(identifier, "import", StringComparison.Ordinal)
        && typeof(TValue).IsAssignableFrom(typeof(NoopModule)))
      {
        return ValueTask.FromResult((TValue)(object)new NoopModule(Calls));
      }

      return ValueTask.FromResult<TValue>(default!);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      _ = cancellationToken;
      Calls.Add((identifier, args ?? []));
      if (string.Equals(identifier, "import", StringComparison.Ordinal)
        && typeof(TValue).IsAssignableFrom(typeof(NoopModule)))
      {
        return ValueTask.FromResult((TValue)(object)new NoopModule(Calls));
      }

      return ValueTask.FromResult<TValue>(default!);
    }
  }

  private sealed class NoopModule(List<(string Identifier, object?[] Arguments)> calls) : IJSObjectReference
  {
    public const string Prefix = "module:";

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
      calls.Add((Prefix + identifier, args ?? []));
      return ValueTask.FromResult(default(TValue)!);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      _ = cancellationToken;
      calls.Add((Prefix + identifier, args ?? []));
      return ValueTask.FromResult(default(TValue)!);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
  }
}
