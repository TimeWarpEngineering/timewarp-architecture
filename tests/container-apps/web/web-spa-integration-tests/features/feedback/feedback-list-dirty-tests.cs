#region Purpose
// FeedbackListPage reports the filing draft dirty, and attachment rows alone do not.
#endregion

#region Design
// The suite project is not a standalone Jaribu runfile. The empty draft is
// complaint, no title, no body, and email copy off. DraftAttachments are store state.
// An upload that does not change those four fields leaves the form clean. Typing back
// to the empty draft is an undo. A receipt resets unchanged fields, including kind,
// and preserves edits made while the request was pending. Disposal goes through the renderer, which calls
// DisposeAsync and not Dispose. That path clears the key and releases the store subscription.
// Paste registration is presentational JavaScript; the test marks it attached first.
// A stored filing draft is in the title field after OnAfterRenderAsync and leaves the
// form dirty. The markup before that step does not contain the restored title.
#endregion

namespace FeedbackListDirty_;

[TestTag("Unit")]
internal class FeedbackListPage_Dirty_Should_
{
  private static readonly string Form =
    FormSuggestionState.KeyFor(typeof(FeedbackState.SubmitFeedbackActionSet.Action));

  private static readonly FeedbackAttachmentId SampleFeedbackAttachmentId = FeedbackAttachmentId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FeedbackListPage_Dirty_Should_>();

  public static async Task Edit_Undo_Save_And_Dispose_Should_FlipTheFilingDraft()
  {
    ScriptedWebServer scriptedWebServer = new();
    await using PageSession pageSession = await PageSession.Open(scriptedWebServer);
    SubmitFeedback.Command draftCommand = pageSession.DraftCommand;

    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeFalse();

    await pageSession.Store.GetState<FeedbackState>().UploadFeedbackAttachment("note.png", "image/png", [1, 2, 3]);
    await pageSession.AfterRender();
    pageSession.Store.GetState<FeedbackState>().DraftAttachments.Count.ShouldBe(1);
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeFalse();

    draftCommand.Title = "Hello";
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeTrue();

    draftCommand.Title = null!;
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeFalse();

    draftCommand.FeedbackKind = FeedbackKind.BugReport;
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeTrue();

    draftCommand.FeedbackKind = FeedbackKind.Complaint;
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeFalse();

    draftCommand.Body = "Details";
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeTrue();

    draftCommand.Body = null!;
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeFalse();

    draftCommand.EmailCopy = true;
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeTrue();

    draftCommand.EmailCopy = false;
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeFalse();

    draftCommand.Title = "Hello";
    draftCommand.Body = "Details";
    draftCommand.EmailCopy = true;
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeTrue();

    await pageSession.Call("SubmitAsync");
    draftCommand.FeedbackKind.ShouldBe(FeedbackKind.Complaint);
    draftCommand.Title.ShouldBeNull();
    draftCommand.Body.ShouldBeNull();
    draftCommand.EmailCopy.ShouldBeFalse();
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeFalse();

    draftCommand.Title = "Again";
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeTrue();
    await pageSession.ReleaseComponents();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeFalse();
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(pageSession.FeedbackListPage);
  }

  public static async Task Edits_During_Submit_Should_Remain_In_The_Next_Draft()
  {
    TaskCompletionSource startedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    TaskCompletionSource releaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    ScriptedWebServer scriptedWebServer = new()
    {
      BeforeReceipt = async () =>
      {
        startedTaskCompletionSource.SetResult();
        await releaseTaskCompletionSource.Task;
      }
    };
    await using PageSession pageSession = await PageSession.Open(scriptedWebServer);
    SubmitFeedback.Command draftCommand = pageSession.DraftCommand;
    draftCommand.Title = "First report";
    draftCommand.Body = "First details";

    Task submit = pageSession.Call("SubmitAsync");
    await startedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(10));
    draftCommand.Title = "Next report";
    draftCommand.Body = "Next details";
    draftCommand.EmailCopy = true;
    draftCommand.FeedbackKind = FeedbackKind.FeatureRequest;
    releaseTaskCompletionSource.SetResult();
    await submit;

    draftCommand.Title.ShouldBe("Next report");
    draftCommand.Body.ShouldBe("Next details");
    draftCommand.EmailCopy.ShouldBeTrue();
    draftCommand.FeedbackKind.ShouldBe(FeedbackKind.FeatureRequest);
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeTrue();
  }

  public static async Task NonComplaintSubmit_Should_LeaveTheFilingClean()
  {
    ScriptedWebServer scriptedWebServer = new();
    await using PageSession pageSession = await PageSession.Open(scriptedWebServer);
    SubmitFeedback.Command draftCommand = pageSession.DraftCommand;

    draftCommand.FeedbackKind = FeedbackKind.BugReport;
    draftCommand.Title = "Broken button";
    draftCommand.Body = "It does nothing";
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeTrue();

    await pageSession.Call("SubmitAsync");
    draftCommand.FeedbackKind.ShouldBe(FeedbackKind.Complaint);
    draftCommand.Title.ShouldBeNull();
    draftCommand.Body.ShouldBeNull();
    draftCommand.EmailCopy.ShouldBeFalse();
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeFalse();
  }

  public static async Task RestoredFilingDraft_Should_RenderTheTitleAndStayDirty()
  {
    await using PageSession pageSession = await PageSession.Open(new ScriptedWebServer(), restoreDraft: true);
    string before = await pageSession.Markup();
    before.ShouldNotContain("Kept title");

    await pageSession.AfterRender();
    string after = await pageSession.Markup();
    after.ShouldContain("Kept title");
    pageSession.DraftCommand.Title.ShouldBe("Kept title");
    pageSession.UnsavedChangesState.IsDirty(Form).ShouldBeTrue();
  }

  private sealed class PageSession : IAsyncDisposable
  {
    private readonly ServiceProvider ServiceProvider;
    private readonly IServiceScope ServiceScope;
    private readonly InteractiveHtmlRenderer InteractiveHtmlRenderer;
    private readonly HtmlRootComponent HtmlRootComponent;

    private PageSession
    (
      ServiceProvider serviceProvider,
      IServiceScope serviceScope,
      InteractiveHtmlRenderer interactiveHtmlRenderer,
      HtmlRootComponent htmlRootComponent,
      FeedbackListPage feedbackListPage
    )
    {
      ServiceProvider = serviceProvider;
      ServiceScope = serviceScope;
      InteractiveHtmlRenderer = interactiveHtmlRenderer;
      HtmlRootComponent = htmlRootComponent;
      FeedbackListPage = feedbackListPage;
      Store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
      DraftCommand = (SubmitFeedback.Command)(typeof(FeedbackListPage)
        .GetField("Draft", BindingFlags.Instance | BindingFlags.NonPublic)
        ?.GetValue(feedbackListPage) ?? throw new InvalidOperationException("Draft"));
    }

    public FeedbackListPage FeedbackListPage { get; }

    public IStore Store { get; }

    public UnsavedChangesState UnsavedChangesState => Store.GetState<UnsavedChangesState>();

    public SubmitFeedback.Command DraftCommand { get; }

    public static async Task<PageSession> Open(ScriptedWebServer scriptedWebServer, bool restoreDraft = false)
    {
      ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "ada")], authenticationType: "test"));
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: userClaimsPrincipal);
      serviceCollection.AddScoped<IWebServerApiService>(_ => scriptedWebServer);
      serviceCollection.AddScoped<NavigationHistory>();
      if (restoreDraft)
      {
        serviceCollection.AddScoped<FormDraftSession>();
      }

      ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
      IServiceScope serviceScope = serviceProvider.CreateScope();
      if (restoreDraft)
      {
        await SeedFilingDraft(serviceScope.ServiceProvider, userClaimsPrincipal);
      }

      InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceScope.ServiceProvider, serviceScope.ServiceProvider.GetRequiredService<ILoggerFactory>());
      Capture capture = new();
      HtmlRootComponent htmlRootComponent = default;
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
      {
        htmlRootComponent = interactiveHtmlRenderer.BeginRenderingComponent(
          typeof(PageHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(PageHost.Capture)] = capture,
          }));
        await htmlRootComponent.QuiescenceTask;
      });
      FeedbackListPage feedbackListPage = capture.FeedbackListPage ?? throw new InvalidOperationException("FeedbackListPage did not render.");
      typeof(FeedbackListPage).GetField("PasteAttached", BindingFlags.Instance | BindingFlags.NonPublic)
        ?.SetValue(feedbackListPage, true);
      return new PageSession(serviceProvider, serviceScope, interactiveHtmlRenderer, htmlRootComponent, feedbackListPage);
    }

    public Task<string> Markup() =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(HtmlRootComponent.ToHtmlString()));

    private static async Task SeedFilingDraft(IServiceProvider serviceProvider, ClaimsPrincipal userClaimsPrincipal)
    {
      IStore store = serviceProvider.GetRequiredService<IStore>();
      await store.WaitForInitializationAsync<FormDraftState>();
      string principalId = AskReferenceState.PrincipalIdOf(userClaimsPrincipal);
      FormDraftState formDraftState = store.GetState<FormDraftState>();
      await formDraftState.SessionChanged(principalId);
      string baseline = FormDraftJson.Of(new SubmitFeedback.Command { FeedbackKind = FeedbackKind.Complaint });
      string draft = FormDraftJson.Of(new SubmitFeedback.Command { FeedbackKind = FeedbackKind.Complaint, Title = "Kept title" });
      await formDraftState.SaveDraft(Form, principalId, draft, baseline);
    }

    public Task ReleaseComponents() => ((IAsyncDisposable)InteractiveHtmlRenderer).DisposeAsync().AsTask();

    public Task AfterRender() =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(FeedbackListPage));

    public Task Call(string name) =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
      {
        MethodInfo methodInfo = typeof(FeedbackListPage).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
          ?? throw new InvalidOperationException(name);
        Task task = (Task?)methodInfo.Invoke(FeedbackListPage, null) ?? throw new InvalidOperationException(name);
        await task;
      });

    public async ValueTask DisposeAsync()
    {
      await ((IAsyncDisposable)InteractiveHtmlRenderer).DisposeAsync();
      ServiceScope.Dispose();
      await ServiceProvider.DisposeAsync();
    }
  }

  private sealed class Capture
  {
    public FeedbackListPage? FeedbackListPage { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public Capture? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<FeedbackListPage>(0);
        childRenderTreeBuilder.AddComponentReferenceCapture(1, instance =>
        {
          if (Capture is not null)
          {
            Capture.FeedbackListPage = (FeedbackListPage)instance;
          }
        });
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    public Func<Task>? BeforeReceipt { get; init; }

    public async Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (apiRequest is SubmitFeedback.Command && BeforeReceipt is not null)
      {
        await BeforeReceipt();
      }

      object response = apiRequest switch
      {
        ListMyFeedback.Query => new ListMyFeedback.Response([], emailCopyAvailable: true),
        SubmitFeedback.Command command => new SubmitFeedback.Response(
          FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111")),
          "/Feedback/11111111-1111-1111-1111-111111111111",
          command.FeedbackKind,
          command.Title,
          command.Body,
          emailCopySent: command.EmailCopy),
        UploadFeedbackAttachment.Command => new UploadFeedbackAttachment.Response(
          SampleFeedbackAttachmentId,
          "note.png",
          "image/png",
          3,
          "/api/feedback/attachments/" + SampleFeedbackAttachmentId.Value.ToString("D")),
        _ => throw new InvalidOperationException("No scripted response for " + apiRequest.GetType().Name + "."),
      };
      return (TResponse)response;
    }
  }
}
