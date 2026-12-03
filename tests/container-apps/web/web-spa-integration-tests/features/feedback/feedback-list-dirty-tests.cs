#region Purpose
// FeedbackListPage reports the filing draft dirty, and attachment rows alone do not.
#endregion

#region Design
// Task 543. The suite project is not a standalone Jaribu runfile. The empty draft is
// complaint, no title, no body, and email copy off. DraftAttachments are store state.
// An upload that does not change those four fields leaves the form clean. Typing back
// to the empty draft is an undo. A successful submit restores the empty draft, including
// kind, so a bug report is clean again. Disposal goes through the renderer, which calls
// DisposeAsync and not Dispose. That path clears the key and releases the store subscription.
// Paste registration is presentational JavaScript; the test marks it attached first.
// A stored filing draft is in the title field after OnAfterRenderAsync and leaves the
// form dirty. The markup before that step does not contain the restored title.
#endregion

namespace FeedbackListDirty_;

using System.Net;
using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using TimeWarp.Foundation.Features;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.Logging;
using TimeWarp.Architecture.Features.Feedback;

[TestTag("Unit")]
internal class FeedbackListPage_Dirty_Should_
{
  private static readonly string Form =
    FormSuggestionState.KeyFor(typeof(FeedbackState.SubmitFeedbackActionSet.Action));

  private static readonly Guid AttachmentId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FeedbackListPage_Dirty_Should_>();

  public static async Task Edit_Undo_Save_And_Dispose_Should_FlipTheFilingDraft()
  {
    ScriptedWebServer server = new();
    await using PageSession session = await PageSession.Open(server);
    SubmitFeedback.Command draft = session.Draft;

    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeFalse();

    await session.Store.GetState<FeedbackState>().UploadFeedbackAttachment("note.png", "image/png", [1, 2, 3]);
    await session.AfterRender();
    session.Store.GetState<FeedbackState>().DraftAttachments.Count.ShouldBe(1);
    session.Unsaved.IsDirty(Form).ShouldBeFalse();

    draft.Title = "Hello";
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeTrue();

    draft.Title = null!;
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeFalse();

    draft.Kind = FeedbackKind.BugReport;
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeTrue();

    draft.Kind = FeedbackKind.Complaint;
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeFalse();

    draft.Body = "Details";
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeTrue();

    draft.Body = null!;
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeFalse();

    draft.EmailCopy = true;
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeTrue();

    draft.EmailCopy = false;
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeFalse();

    draft.Title = "Hello";
    draft.Body = "Details";
    draft.EmailCopy = true;
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeTrue();

    await session.Call("SubmitAsync");
    draft.Kind.ShouldBe(FeedbackKind.Complaint);
    draft.Title.ShouldBeNull();
    draft.Body.ShouldBeNull();
    draft.EmailCopy.ShouldBeFalse();
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeFalse();

    draft.Title = "Again";
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeTrue();
    await session.ReleaseComponents();
    session.Unsaved.IsDirty(Form).ShouldBeFalse();
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(session.Page);
  }

  public static async Task NonComplaintSubmit_Should_LeaveTheFilingClean()
  {
    ScriptedWebServer server = new();
    await using PageSession session = await PageSession.Open(server);
    SubmitFeedback.Command draft = session.Draft;

    draft.Kind = FeedbackKind.BugReport;
    draft.Title = "Broken button";
    draft.Body = "It does nothing";
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeTrue();

    await session.Call("SubmitAsync");
    draft.Kind.ShouldBe(FeedbackKind.Complaint);
    draft.Title.ShouldBeNull();
    draft.Body.ShouldBeNull();
    draft.EmailCopy.ShouldBeFalse();
    await session.AfterRender();
    session.Unsaved.IsDirty(Form).ShouldBeFalse();
  }

  public static async Task RestoredFilingDraft_Should_RenderTheTitleAndStayDirty()
  {
    await using PageSession session = await PageSession.Open(new ScriptedWebServer(), restoreDraft: true);
    string before = await session.Markup();
    before.ShouldNotContain("Kept title");

    await session.AfterRender();
    string after = await session.Markup();
    after.ShouldContain("Kept title");
    session.Draft.Title.ShouldBe("Kept title");
    session.Unsaved.IsDirty(Form).ShouldBeTrue();
  }

  private sealed class PageSession : IAsyncDisposable
  {
    private readonly ServiceProvider Provider;
    private readonly IServiceScope Scope;
    private readonly InteractiveHtmlRenderer Renderer;
    private readonly HtmlRootComponent Root;

    private PageSession
    (
      ServiceProvider provider,
      IServiceScope scope,
      InteractiveHtmlRenderer renderer,
      HtmlRootComponent root,
      FeedbackListPage page
    )
    {
      Provider = provider;
      Scope = scope;
      Renderer = renderer;
      Root = root;
      Page = page;
      Store = scope.ServiceProvider.GetRequiredService<IStore>();
      Draft = (SubmitFeedback.Command)(typeof(FeedbackListPage)
        .GetField("Draft", BindingFlags.Instance | BindingFlags.NonPublic)
        ?.GetValue(page) ?? throw new InvalidOperationException("Draft"));
    }

    public FeedbackListPage Page { get; }

    public IStore Store { get; }

    public UnsavedChangesState Unsaved => Store.GetState<UnsavedChangesState>();

    public SubmitFeedback.Command Draft { get; }

    public static async Task<PageSession> Open(ScriptedWebServer server, bool restoreDraft = false)
    {
      ClaimsPrincipal user = new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "ada")], authenticationType: "test"));
      ServiceCollection services = StaticRenderHost.CreateServices(user: user);
      services.AddScoped<IWebServerApiService>(_ => server);
      services.AddScoped<NavigationHistory>();
      if (restoreDraft)
      {
        services.AddScoped<FormDraftSession>();
      }

      ServiceProvider provider = services.BuildServiceProvider();
      IServiceScope scope = provider.CreateScope();
      if (restoreDraft)
      {
        await SeedFilingDraft(scope.ServiceProvider, user);
      }

      InteractiveHtmlRenderer renderer = new(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ILoggerFactory>());
      Capture capture = new();
      HtmlRootComponent root = default;
      await renderer.Dispatcher.InvokeAsync(async () =>
      {
        root = renderer.BeginRenderingComponent(
          typeof(PageHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(PageHost.Capture)] = capture,
          }));
        await root.QuiescenceTask;
      });
      FeedbackListPage page = capture.Page ?? throw new InvalidOperationException("FeedbackListPage did not render.");
      typeof(FeedbackListPage).GetField("PasteAttached", BindingFlags.Instance | BindingFlags.NonPublic)
        ?.SetValue(page, true);
      return new PageSession(provider, scope, renderer, root, page);
    }

    public Task<string> Markup() =>
      Renderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(Root.ToHtmlString()));

    private static async Task SeedFilingDraft(IServiceProvider services, ClaimsPrincipal user)
    {
      IStore store = services.GetRequiredService<IStore>();
      await store.WaitForInitializationAsync<FormDraftState>();
      string principalId = AskReferenceState.PrincipalIdOf(user);
      FormDraftState state = store.GetState<FormDraftState>();
      await state.SessionChanged(principalId);
      string baseline = FormDraftJson.Of(new SubmitFeedback.Command { Kind = FeedbackKind.Complaint });
      string draft = FormDraftJson.Of(new SubmitFeedback.Command { Kind = FeedbackKind.Complaint, Title = "Kept title" });
      await state.SaveDraft(Form, principalId, draft, baseline);
    }

    public Task ReleaseComponents() => ((IAsyncDisposable)Renderer).DisposeAsync().AsTask();

    public Task AfterRender() =>
      Renderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(Page));

    public Task Call(string name) =>
      Renderer.Dispatcher.InvokeAsync(async () =>
      {
        MethodInfo method = typeof(FeedbackListPage).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
          ?? throw new InvalidOperationException(name);
        Task task = (Task?)method.Invoke(Page, null) ?? throw new InvalidOperationException(name);
        await task;
      });

    public async ValueTask DisposeAsync()
    {
      await ((IAsyncDisposable)Renderer).DisposeAsync();
      Scope.Dispose();
      await Provider.DisposeAsync();
    }
  }

  private sealed class Capture
  {
    public FeedbackListPage? Page { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public Capture? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(child =>
      {
        child.OpenComponent<FeedbackListPage>(0);
        child.AddComponentReferenceCapture(1, instance =>
        {
          if (Capture is not null)
          {
            Capture.Page = (FeedbackListPage)instance;
          }
        });
        child.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest request,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      object response = request switch
      {
        ListMyFeedback.Query => new ListMyFeedback.Response([], emailCopyAvailable: true),
        SubmitFeedback.Command command => new SubmitFeedback.Response(
          Guid.Parse("11111111-1111-1111-1111-111111111111"),
          "/Feedback/11111111-1111-1111-1111-111111111111",
          command.Kind,
          command.Title,
          command.Body,
          emailCopySent: command.EmailCopy),
        UploadFeedbackAttachment.Command => new UploadFeedbackAttachment.Response(
          AttachmentId,
          "note.png",
          "image/png",
          3,
          "/api/feedback/attachments/" + AttachmentId.ToString("D")),
        _ => throw new InvalidOperationException("No scripted response for " + request.GetType().Name + "."),
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)response);
    }
  }
}
