#region Purpose
// A failed Ask turn shows the relay's problem detail in the error banner, and Retry resends the turn.
#endregion

#region Design
// Task 581. The product path with no host: UIAgent and AgentContext over RelayChatClient, with a
// scripted IWebServerApiService that answers the first completion with the credits problem the web
// server returns for a site key, then answers in text. AskTurnFooter, the MessageList Footer that
// AgentAsk passes, is rendered with HtmlRenderer for the context in Error and again after
// RetryAsync. HtmlRenderer cannot click, so the banner is checked for the Retry button and Retry is
// proved through the same AgentContext.RetryAsync the button calls.
// The relay and banner text helpers are pinned on their own: a detail is shown as prose without
// Describe's "502 Title:" prefix, an empty detail falls back to Describe, and an error with no
// message falls back to the library's sentence.
#endregion

namespace AskTurnError_;

[TestTag("Unit")]
internal class AskTurnError_Should_
{
  private const string CreditsDetail =
    "The site's AI service has run out of credits or reached its spending limit. Contact a site administrator. "
    + "You can also set your own chat target on Profile.";

  private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskTurnError_Should_>();

  [Proves(typeof(ChatReadinessProbe), nameof(ChatReadinessProbe.UserText))]
  public static async Task Relay_Throws_The_Problem_Detail_As_Prose()
  {
    ScriptedModelApi scriptedModelApi = new() { FailNext = true };
    using RelayChatClient relayChatClient = new(scriptedModelApi);

    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      () => relayChatClient.GetResponseAsync([new ChatMessage(ChatRole.User, "hello")])
    );

    invalidOperationException.Message.ShouldBe(CreditsDetail);
    invalidOperationException.Message.ShouldNotContain("502");
  }

  [Proves(typeof(ChatReadinessProbe), nameof(ChatReadinessProbe.UserText))]
  public static Task UserText_Falls_Back_To_Describe_Without_A_Detail()
  {
    ChatReadinessProbe.UserText(new SharedProblemDetails { Status = 502, Title = "Model request failed" })
      .ShouldBe("502 Model request failed");
    ChatReadinessProbe.UserText(new SharedProblemDetails { Status = 502, Title = "Model request failed", Detail = "  The model request failed.  " })
      .ShouldBe("The model request failed.");
    return Task.CompletedTask;
  }

  [Proves(typeof(ChatReadinessProbe), nameof(ChatReadinessProbe.TurnErrorText))]
  public static Task TurnErrorText_Falls_Back_Only_When_Empty()
  {
    ChatReadinessProbe.TurnErrorText(null).ShouldBe(ChatReadinessProbe.TurnErrorFallback);
    ChatReadinessProbe.TurnErrorText(new InvalidOperationException(" ")).ShouldBe(ChatReadinessProbe.TurnErrorFallback);
    ChatReadinessProbe.TurnErrorText(new InvalidOperationException(CreditsDetail)).ShouldBe(CreditsDetail);
    return Task.CompletedTask;
  }

  public static async Task Banner_Shows_The_Detail_And_Retry_Resends_The_Turn()
  {
    ScriptedModelApi scriptedModelApi = new() { FailNext = true };
    using RelayChatClient relayChatClient = new(scriptedModelApi);
    using UIAgent uiAgent = new(relayChatClient, static _ => { });
    using AgentContext agentContext = new(uiAgent);
    ServiceCollection serviceCollection = new();
    serviceCollection.AddLogging();
    serviceCollection.AddFluentUIComponents();
    serviceCollection.AddSingleton(A.Fake<IJSRuntime>());
    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());

    await agentContext.SendMessageAsync("What is on this page?").WaitAsync(Timeout);

    agentContext.Status.ShouldBe(ConversationStatus.Error);
    string errorHtml = await RenderFooterAsync(htmlRenderer, agentContext);
    errorHtml.ShouldContain("role=\"alert\"");
    errorHtml.ShouldContain("data-qa=\"AskTurnErrorMessage\"");
    errorHtml.ShouldContain("The site&#x27;s AI service has run out of credits or reached its spending limit.");
    errorHtml.ShouldContain("You can also set your own chat target on Profile.");
    errorHtml.ShouldNotContain(ChatReadinessProbe.TurnErrorFallback);
    errorHtml.ShouldContain("data-qa=\"AskTurnRetry\"");

    await agentContext.RetryAsync().WaitAsync(Timeout);

    agentContext.Error.ShouldBeNull(agentContext.Error?.Message);
    agentContext.Status.ShouldBe(ConversationStatus.Idle);
    scriptedModelApi.Calls.ShouldBe(2);
    scriptedModelApi.Commands[^1].Messages[^1].Text.ShouldBe("What is on this page?");
    string idleHtml = await RenderFooterAsync(htmlRenderer, agentContext);
    idleHtml.ShouldNotContain("AskTurnError");
  }

  private static Task<string> RenderFooterAsync(HtmlRenderer htmlRenderer, AgentContext agentContext) =>
    htmlRenderer.Dispatcher.InvokeAsync
    (
      async () =>
      {
        ParameterView parameterView = ParameterView.FromDictionary
        (
          new Dictionary<string, object?> { [nameof(AskTurnFooter.AgentContext)] = agentContext }
        );
        HtmlRootComponent htmlRootComponent = await htmlRenderer.RenderComponentAsync<AskTurnFooter>(parameterView);
        return htmlRootComponent.ToHtmlString();
      }
    );

  private sealed class ScriptedModelApi : IWebServerApiService
  {
    public List<CompleteAgentChat.Command> Commands { get; } = [];

    public int Calls => Commands.Count;

    public bool FailNext { get; set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      CompleteAgentChat.Command command = apiRequest.ShouldBeOfType<CompleteAgentChat.Command>();
      Commands.Add(command);
      if (FailNext)
      {
        FailNext = false;
        SharedProblemDetails sharedProblemDetails = new() { Status = 502, Title = "AI credits exhausted", Detail = CreditsDetail };
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(sharedProblemDetails);
      }

      CompleteAgentChat.Response response = new() { Text = "Answered." };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response.ShouldBeOfType<TResponse>());
    }
  }
}
