#region Purpose
// AgentLinksPage offers Revoke only on an approved row, names what each choice does, and sends the
// person's choice (link only, or link and the agent's keys) to RevokeAgentHumanLink.
#endregion

#region Design
// Task 603. Same host as ProfilePage_Should_: the shared InteractiveHtmlRenderer so the page's
// interactive-only Fetch runs, and a scripted IWebServerApiService that serves the list and records
// the revoke command. BeginRevoke and ConfirmRevokeAsync are the page's private button handlers;
// the test calls them by name on the renderer's dispatcher, as a click would. No Aspire host: the
// rendered markup, the recorded command and AgentLinksState are the facts.
#endregion

namespace AgentLinksPageRevoke_;

[TestTag("Unit")]
internal class AgentLinksPage_Should_
{
  private static readonly AgentHumanLinkId ApprovedAgentHumanLinkId = AgentHumanLinkId.From(Guid.Parse("11111111-2222-3333-4444-555555555555"));
  private static readonly AgentHumanLinkId PendingAgentHumanLinkId = AgentHumanLinkId.From(Guid.Parse("66666666-7777-8888-9999-aaaaaaaaaaaa"));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AgentLinksPage_Should_>();

  public static async Task Show_Revoke_Only_On_The_Approved_Row()
  {
    using AgentLinksSpa agentLinksSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(agentLinksSpa);

    string html = await RenderAsync(spaTestScope, interact: null);

    CountOf(html, "data-qa=\"RevokeAgentLink\"").ShouldBe(1);
    CountOf(html, "data-qa=\"ApproveAgentLink\"").ShouldBe(1);
    html.ShouldNotContain("data-qa=\"RevokeAgentLinkConfirm\"");
  }

  public static async Task Name_What_Each_Choice_Does_Before_Revoking()
  {
    using AgentLinksSpa agentLinksSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(agentLinksSpa);

    string html = await RenderAsync(spaTestScope, interact: page => Invoke(page, "BeginRevoke", ApprovedAgentHumanLinkId));

    html.ShouldContain("data-qa=\"RevokeAgentLinkConfirm\"");
    html.ShouldContain("this agent can no longer fetch your handoff document");
    html.ShouldContain("Its keys keep working");
    html.ShouldContain("also revokes every key this agent signs in with");
    html.ShouldContain("Its current tokens stop working on its next call");
    html.ShouldContain("only when no other person has an approved link to this agent");
    html.ShouldContain("data-qa=\"RevokeAgentLinkConfirmButton\"");
    html.ShouldContain("data-qa=\"RevokeAgentLinkAndKeysConfirmButton\"");
    agentLinksSpa.ScriptedAgentLinksApi.RevokeCommands.ShouldBeEmpty();
  }

  public static async Task Send_The_Keys_Choice_And_Mark_The_Row_Revoked()
  {
    using AgentLinksSpa agentLinksSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(agentLinksSpa);

    string html = await RenderAsync(spaTestScope, interact: async page =>
    {
      await Invoke(page, "BeginRevoke", ApprovedAgentHumanLinkId);
      await Invoke(page, "ConfirmRevokeAsync", ApprovedAgentHumanLinkId, true);
    });

    RevokeAgentHumanLink.Command command = agentLinksSpa.ScriptedAgentLinksApi.RevokeCommands.ShouldHaveSingleItem();
    command.AgentHumanLinkId.ShouldBe(ApprovedAgentHumanLinkId);
    command.RevokeAgentKeys.ShouldBeTrue();
    spaTestScope.Store.GetState<AgentLinksState>().Items
      .Single(item => item.AgentHumanLinkId == ApprovedAgentHumanLinkId).Status.ShouldBe("Revoked");
    html.ShouldNotContain("data-qa=\"RevokeAgentLink\"");
    html.ShouldNotContain("data-qa=\"RevokeAgentLinkConfirm\"");
  }

  public static async Task Send_The_Link_Only_Choice()
  {
    using AgentLinksSpa agentLinksSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(agentLinksSpa);

    await RenderAsync(spaTestScope, interact: async page =>
    {
      await Invoke(page, "BeginRevoke", ApprovedAgentHumanLinkId);
      await Invoke(page, "ConfirmRevokeAsync", ApprovedAgentHumanLinkId, false);
    });

    agentLinksSpa.ScriptedAgentLinksApi.RevokeCommands.ShouldHaveSingleItem().RevokeAgentKeys.ShouldBeFalse();
  }

  private static async Task<string> RenderAsync(SpaTestScope spaTestScope, Func<AgentLinksPage, Task>? interact)
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    PageCapture pageCapture = new();
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    HtmlRootComponent htmlRootComponent = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
      interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(PageHost),
        ParameterView.FromDictionary(new Dictionary<string, object?>
        {
          [nameof(PageHost.PageCapture)] = pageCapture,
        })));

    await htmlRootComponent.QuiescenceTask;
    AgentLinksPage agentLinksPage = pageCapture.AgentLinksPage ?? throw new InvalidOperationException("AgentLinksPage did not render.");
    if (interact is not null)
    {
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => interact(agentLinksPage));
    }

    await interactiveHtmlRenderer.Dispatcher.InvokeAsync(agentLinksPage.ReRender);
    return await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString()));
  }

  private static async Task Invoke(AgentLinksPage agentLinksPage, string methodName, params object[] arguments)
  {
    MethodInfo methodInfo = typeof(AgentLinksPage).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException(methodName);
    if (methodInfo.Invoke(agentLinksPage, arguments) is Task task)
    {
      await task;
    }
  }

  private static int CountOf(string html, string fragment)
  {
    int count = 0;
    int index = html.IndexOf(fragment, StringComparison.Ordinal);
    while (index >= 0)
    {
      count++;
      index = html.IndexOf(fragment, index + fragment.Length, StringComparison.Ordinal);
    }

    return count;
  }

  private sealed class PageCapture
  {
    public AgentLinksPage? AgentLinksPage { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public PageCapture? PageCapture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(child =>
      {
        child.OpenComponent<AgentLinksPage>(0);
        child.AddComponentReferenceCapture(1, instance =>
        {
          if (PageCapture is not null)
          {
            PageCapture.AgentLinksPage = (AgentLinksPage)instance;
          }
        });
        child.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class AgentLinksSpa : ISpaTestApplication, IDisposable
  {
    public ScriptedAgentLinksApi ScriptedAgentLinksApi { get; } = new();

    public IServiceProvider ServiceProvider { get; }

    public AgentLinksSpa()
    {
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "ada")], authenticationType: "test");
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity));
      serviceCollection.AddSingleton<IWebServerApiService>(ScriptedAgentLinksApi);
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

  private sealed class ScriptedAgentLinksApi : IWebServerApiService
  {
    public List<RevokeAgentHumanLink.Command> RevokeCommands { get; } = [];

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (typeof(TResponse) == typeof(TrackEvent.Response))
      {
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)(object)new TrackEvent.Response());
      }

      if (typeof(TResponse) == typeof(ListAgentHumanLinks.Response))
      {
        ListAgentHumanLinks.Response listResponse = new(
        [
          new ListAgentHumanLinks.LinkSummary(ApprovedAgentHumanLinkId, PrincipalId.New(), PrincipalId.New(), "Approved"),
          new ListAgentHumanLinks.LinkSummary(PendingAgentHumanLinkId, PrincipalId.New(), PrincipalId.New(), "Pending")
        ]);
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)(object)listResponse);
      }

      if (apiRequest is RevokeAgentHumanLink.Command command)
      {
        RevokeCommands.Add(command);
        RevokeAgentHumanLink.Response revokeResponse = new(command.AgentHumanLinkId, "Revoked", command.RevokeAgentKeys ? 1 : 0);
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)(object)revokeResponse);
      }

      throw new InvalidOperationException("No scripted response for " + typeof(TResponse).Name + ".");
    }
  }
}
