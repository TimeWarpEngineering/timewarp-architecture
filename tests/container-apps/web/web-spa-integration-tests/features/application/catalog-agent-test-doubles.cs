#region Purpose
// Nested test doubles for the CatalogAgent_Should partial class: feedback SPA, scripted APIs and chat clients, stuck navigation provider.
#endregion

namespace CatalogAgent_;

[TestTag("Integration")]
internal partial class CatalogAgent_Should
{
#if postgres
  internal sealed class FeedbackSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public ScriptedFeedbackApiService ScriptedFeedbackApiService { get; } = new();

    public FeedbackSpa()
    {
      ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity(
        [
          new Claim("sub", Guid.NewGuid().ToString()),
          .. PermissionIds.All.Select(static permission => new Claim(PermissionIds.ClaimType, permission)),
        ],
        authenticationType: "test"));

      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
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
      serviceCollection.AddAuthorizationCore(TimeWarp.Architecture.PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new FixedAuthenticationStateProvider(userClaimsPrincipal));
      serviceCollection.AddSingleton<TimeWarp.Architecture.Services.IWebServerApiService>(ScriptedFeedbackApiService);
      serviceCollection.AddScoped(_ => FakeItEasy.A.Fake<Microsoft.JSInterop.IJSRuntime>());
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();
      serviceCollection.AddScoped<NavigationHistory>();
      serviceCollection.AddScoped<PageAgentRoute>();
      serviceCollection.AddScoped<AgentCallOutcome>();
      serviceCollection.AddScoped<WebMcpApprovalGate>();
      serviceCollection.AddScoped<WebMcpDispatcher>();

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

#endif
  private sealed class FixedAuthenticationStateProvider(ClaimsPrincipal userClaimsPrincipal) : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(userClaimsPrincipal));
  }
#if postgres

  internal sealed class ScriptedFeedbackApiService : TimeWarp.Architecture.Services.IWebServerApiService
  {
    private static readonly DateTimeOffset FiledAt = new(2026, 10, 9, 0, 0, 0, TimeSpan.Zero);

    public List<SubmitFeedback.Command> Requests { get; } = [];
    public FeedbackItemId? LastFeedbackItemId { get; private set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      if (apiRequest is SubmitFeedback.Command command)
      {
        Requests.Add(command);
        FeedbackItemId feedbackItemId = FeedbackItemId.New();
        LastFeedbackItemId = feedbackItemId;
        SubmitFeedback.Response response = new
        (
          feedbackItemId,
          $"/Feedback/{feedbackItemId.Value:D}",
          command.FeedbackKind,
          command.Title.Trim(),
          command.Body.Trim(),
          emailCopySent: false
        );
        if (response is TResponse typed)
        {
          return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(typed);
        }
      }

      if (apiRequest is ListMyFeedback.Query)
      {
        List<ListMyFeedback.Item> items = [];
        for (int index = 1; index <= 21; index++)
        {
          Guid id = Guid.Parse($"00000000-0000-0000-0000-{index:x12}");
          items.Add
          (
            new ListMyFeedback.Item
            (
              FeedbackItemId.From(id),
              $"/Feedback/{id:D}",
              FeedbackKind.Complaint,
              $"Filing {index - 1}",
              FiledAt
            )
          );
        }

        ListMyFeedback.Response listedResponse = new(items, emailCopyAvailable: true);
        if (listedResponse is TResponse listedTyped)
        {
          return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(listedTyped);
        }
      }

      if (apiRequest is GetFeedback.Query query)
      {
        GetFeedback.Response openedResponse = new
        (
          query.FeedbackItemId,
          $"/Feedback/{query.FeedbackItemId:D}",
          FeedbackKind.Complaint,
          "Filing 0",
          "secret body that must not reach the model",
          FiledAt
        );
        if (openedResponse is TResponse openedTyped)
        {
          return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(openedTyped);
        }
      }

      throw new InvalidOperationException($"No scripted response for {apiRequest.GetType()} → {typeof(TResponse)}.");
    }
  }
#endif

  private sealed class RecordingModelContext : IWebMcpModelContext
  {
    public List<WebMcpToolDescriptor> Tools { get; } = [];

    public ValueTask<WebMcpApplyResult> ReplaceAsync
    (
      IReadOnlyList<WebMcpToolDescriptor> tools,
      CancellationToken cancellationToken
    )
    {
      Tools.Clear();
      Tools.AddRange(tools);
      return ValueTask.FromResult(new WebMcpApplyResult(Available: true, Registered: tools.Count));
    }
  }

  private sealed class ScriptedChatClient : IChatClient
  {
    private readonly string ToolName;
    private readonly Dictionary<string, object?> Arguments;
    private bool OfferedCall;

    public ScriptedChatClient()
      : this("Counter_IncrementCounter", new Dictionary<string, object?> { ["amount"] = 5 })
    {
    }

    public ScriptedChatClient(string toolName, Dictionary<string, object?> arguments)
    {
      ToolName = toolName;
      Arguments = arguments;
    }

    public Task<ChatResponse> GetResponseAsync
    (
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      CancellationToken cancellationToken = default
    )
    {
      if (!OfferedCall)
      {
        OfferedCall = true;
        FunctionCallContent functionCallContent = new("call-scripted", ToolName, Arguments);
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, [functionCallContent])));
      }

      return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Done.")));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync
    (
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
      ChatResponse chatResponse = await GetResponseAsync(messages, options, cancellationToken);
      foreach (ChatMessage chatMessage in chatResponse.Messages)
      {
        yield return new ChatResponseUpdate(chatMessage.Role, chatMessage.Contents);
      }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
  }

  private sealed class CapturingChatApi : TimeWarp.Architecture.Services.IWebServerApiService
  {
    public CompleteAgentChat.Command? Command { get; private set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      Command = apiRequest.ShouldBeOfType<CompleteAgentChat.Command>();
      CompleteAgentChat.Response response = new() { Text = "ok" };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>
      (
        response.ShouldBeOfType<TResponse>()
      );
    }
  }
#if postgres

  private sealed class PageContextEchoClient : IChatClient
  {
    private bool OfferedCall;

    public string? ToolResult { get; private set; }

    public Task<ChatResponse> GetResponseAsync
    (
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      CancellationToken cancellationToken = default
    )
    {
      _ = options;
      _ = cancellationToken;
      foreach (ChatMessage chatMessage in messages)
      {
        foreach (AIContent aiContent in chatMessage.Contents)
        {
          if (aiContent is FunctionResultContent functionResultContent)
          {
            ToolResult = functionResultContent.Result switch
            {
              string text => text,
              JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
              _ => functionResultContent.Result?.ToString(),
            };
          }
        }
      }

      if (!OfferedCall)
      {
        OfferedCall = true;
        FunctionCallContent functionCallContent = new
        (
          "call-page",
          PageAgentContext.ToolName,
          new Dictionary<string, object?>()
        );
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, [functionCallContent])));
      }

      return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "done")));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync
    (
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
      ChatResponse chatResponse = await GetResponseAsync(messages, options, cancellationToken);
      foreach (ChatMessage chatMessage in chatResponse.Messages)
      {
        yield return new ChatResponseUpdate(chatMessage.Role, chatMessage.Contents);
      }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
  }

  private sealed class StuckNavigationProvider : IServiceProvider
  {
    private readonly IServiceProvider InnerServiceProvider;
    private readonly NavigationManager StuckNavigationManager = new TestNavigationManager();

    public StuckNavigationProvider(IServiceProvider innerServiceProvider)
    {
      InnerServiceProvider = innerServiceProvider;
    }

    public object? GetService(Type serviceType) =>
      serviceType == typeof(NavigationManager) ? StuckNavigationManager : InnerServiceProvider.GetService(serviceType);
  }
#endif
}
