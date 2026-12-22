#region Purpose
// The Ask composer's send cell is the library send button with the arrow-up glyph while
// idle, and Stop (with the send button disabled) while an answer streams; Stop's cancel returns it.
#endregion

#region Design
// C-create in-proc SPA ServiceProvider per test, the settings menu tests' container shape. The
// composer is the real MessageInput with AskSendButton as its leading action, inside a cascaded
// AgentContext over a real UIAgent. The chat client holds its stream open until cancelled, so the
// conversation stays Streaming for as long as the test needs. HtmlRenderer dispatches no DOM
// events, so a click on Stop and the empty/sendable CSS states are the Playwright Ask surface test;
// here the markup for each conversation status is pinned, and cancel goes through the same
// AgentContext.CancelAsync that Stop calls. Send and cancel run on the renderer's dispatcher:
// MessageInput renders from the conversation's status callback.
#endregion

namespace AskSendButton_;

[TestTag("Unit")]
internal partial class AskSendButton_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskSendButton_Should_>();

  public static async Task Show_The_Arrow_Glyph_Over_An_Enabled_Send_When_Idle()
  {
    using SendSpa sendSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(sendSpa);
    using HeldStreamChatClient heldStreamChatClient = new();
    using UIAgent uiAgent = new(heldStreamChatClient);
    using AgentContext conversationAgentContext = new(uiAgent);
    await using HtmlRenderer htmlRenderer = new(spaTestScope.ServiceProvider, spaTestScope.ServiceProvider.GetRequiredService<ILoggerFactory>());

    HtmlRootComponent composerHtmlRootComponent = await RenderAsync(htmlRenderer, conversationAgentContext);
    string html = await HtmlAsync(htmlRenderer, composerHtmlRootComponent);

    string send = SendTag(html);
    send.ShouldContain("aria-label=\"Send message\"");
    send.ShouldNotContain("disabled");
    html.ShouldContain("data-qa=\"AskSendGlyph\"");
    TagOf(html, "AskSendGlyph").ShouldContain("aria-hidden=\"true\"");
    html.ShouldNotContain("data-qa=\"AskStop\"");
  }

  public static async Task Show_Stop_And_Disable_Send_While_Streaming_Then_Return_On_Cancel()
  {
    using SendSpa sendSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(sendSpa);
    using HeldStreamChatClient heldStreamChatClient = new();
    using UIAgent uiAgent = new(heldStreamChatClient);
    using AgentContext conversationAgentContext = new(uiAgent);
    await using HtmlRenderer htmlRenderer = new(spaTestScope.ServiceProvider, spaTestScope.ServiceProvider.GetRequiredService<ILoggerFactory>());
    HtmlRootComponent composerHtmlRootComponent = await RenderAsync(htmlRenderer, conversationAgentContext);

    Task turn = Task.CompletedTask;
    void Send() => turn = conversationAgentContext.SendMessageAsync("Hello");
    await htmlRenderer.Dispatcher.InvokeAsync(Send);
    await heldStreamChatClient.StartedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(10));
    string streaming = await WaitForHtmlAsync(htmlRenderer, composerHtmlRootComponent, html => html.Contains("data-qa=\"AskStop\"", StringComparison.Ordinal));

    conversationAgentContext.Status.ShouldBe(ConversationStatus.Streaming);
    string stop = TagOf(streaming, "AskStop");
    stop.ShouldContain("aria-label=\"Stop\"");
    streaming.ShouldNotContain("data-qa=\"AskSendGlyph\"");
    SendTag(streaming).ShouldContain("disabled");

    await htmlRenderer.Dispatcher.InvokeAsync(conversationAgentContext.CancelAsync);
    await turn.WaitAsync(TimeSpan.FromSeconds(10));
    string idle = await WaitForHtmlAsync(htmlRenderer, composerHtmlRootComponent, html => html.Contains("data-qa=\"AskSendGlyph\"", StringComparison.Ordinal));

    conversationAgentContext.Status.ShouldBe(ConversationStatus.Idle);
    idle.ShouldNotContain("data-qa=\"AskStop\"");
    SendTag(idle).ShouldNotContain("disabled");
  }

  private static Task<HtmlRootComponent> RenderAsync(HtmlRenderer htmlRenderer, AgentContext conversationAgentContext)
  {
    RenderFragment leadingRenderFragment = renderTreeBuilder =>
    {
      renderTreeBuilder.OpenComponent<AskSendButton>(0);
      renderTreeBuilder.CloseComponent();
    };
    RenderFragment inputRenderFragment = renderTreeBuilder =>
    {
      renderTreeBuilder.OpenComponent<MessageInput>(0);
      renderTreeBuilder.AddComponentParameter(1, nameof(MessageInput.LeadingActions), leadingRenderFragment);
      renderTreeBuilder.CloseComponent();
    };
    ParameterView parameterView = ParameterView.FromDictionary
    (
      new Dictionary<string, object?>
      {
        [nameof(CascadingValue<>.Value)] = conversationAgentContext,
        [nameof(CascadingValue<>.ChildContent)] = inputRenderFragment,
      }
    );
    return htmlRenderer.Dispatcher.InvokeAsync(() => htmlRenderer.RenderComponentAsync<CascadingValue<AgentContext>>(parameterView));
  }

  private static Task<string> HtmlAsync(HtmlRenderer htmlRenderer, HtmlRootComponent composerHtmlRootComponent) =>
    htmlRenderer.Dispatcher.InvokeAsync(composerHtmlRootComponent.ToHtmlString);

  private static async Task<string> WaitForHtmlAsync(HtmlRenderer htmlRenderer, HtmlRootComponent composerHtmlRootComponent, Func<string, bool> ready)
  {
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    string html = await HtmlAsync(htmlRenderer, composerHtmlRootComponent);
    while (!ready(html))
    {
      DateTime.UtcNow.ShouldBeLessThan(deadline, html);
      await Task.Delay(20);
      html = await HtmlAsync(htmlRenderer, composerHtmlRootComponent);
    }

    return html;
  }

  private static string SendTag(string html)
  {
    string? tag = OpeningTag().Matches(html)
      .Select(static match => match.Value)
      .FirstOrDefault(static value => value.Contains("class=\"sc-ai-input__send\"", StringComparison.Ordinal));
    tag.ShouldNotBeNull("sc-ai-input__send");
    return tag;
  }

  private static string TagOf(string html, string dataQa)
  {
    string? tag = OpeningTag().Matches(html)
      .Select(static match => match.Value)
      .FirstOrDefault(value => value.Contains($"data-qa=\"{dataQa}\"", StringComparison.Ordinal));
    tag.ShouldNotBeNull(dataQa);
    return tag;
  }

  [GeneratedRegex("<[^>]+>")]
  private static partial Regex OpeningTag();

  private sealed class HeldStreamChatClient : IChatClient
  {
    public TaskCompletionSource StartedTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<ChatResponse> GetResponseAsync
    (
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      CancellationToken cancellationToken = default
    ) => throw new NotSupportedException(nameof(GetResponseAsync));

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync
    (
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
      StartedTaskCompletionSource.TrySetResult();
      await Task.Delay(Timeout.Infinite, cancellationToken);
      yield break;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
  }

  private sealed class SendSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }

    public SendSpa()
    {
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
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new AnonymousAuthenticationStateProvider());
      serviceCollection.AddScoped<IJSRuntime, NoJsRuntime>();
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();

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

  private sealed class NoJsRuntime : IJSRuntime
  {
#pragma warning disable BL0016
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
      throw new NotSupportedException(identifier);
  }

  private sealed class AnonymousAuthenticationStateProvider : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
  }
}
