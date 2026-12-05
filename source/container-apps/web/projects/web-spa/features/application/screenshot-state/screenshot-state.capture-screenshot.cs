#region Purpose
// CaptureScreenshotActionSet: draws the page body, or one element, to a PNG and keeps it.
#endregion

#region Design
// Task 303-001. Every capture except the two composer buttons (the Ctrl-K command, the in-app
// model, a WebMCP agent) is this action. Ask's camera button is CaptureForAsk and Feedback's
// Capture this page button is CaptureForFeedback; all three go through CaptureAsync. Visibility Both with no required parameter: the palette lists it as a command and
// CatalogAgentToolSet offers it as a tool from every page. It is not on the read-only allow-list,
// so in Ask before editing an agent call shows the approval prompt first: the person sees every
// capture an agent takes. The selector is optional; blank means PageAgentContext.SurfaceRootSelector,
// the page body, which leaves out the app bar and the docked Ask panel (the page behind it).
// A selector longer than SelectorCap is refused before the browser sees it.
// The capture itself is ScreenshotState.CaptureAsync, the only caller of ScreenshotJsModule; this
// handler, CaptureForAsk and CaptureForFeedback are its three callers.
// Success sets Latest (path from PageAgentRoute), clears LastError, publishes an Info
// OutcomeNotification (the visible indicator; handlers never dispatch), and sets AgentCallOutcome
// to ScreenshotCaptured, whose Image (a data: URI) the WebMCP caller receives. A refusal sets LastError,
// leaves Latest alone, sets AgentCallOutcome to ScreenshotRefused (code and plain words, so an agent
// learns why), and publishes an Error notification. Nothing is uploaded here.
// [UntrustedAgentResult]: the image shows the page, which can hold text a person wrote.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class ScreenshotState
{
  internal static class CaptureScreenshotActionSet
  {
    [CatalogAction
    (
      DisplayName = "Capture screenshot",
      Description = "Capture a PNG screenshot of the current page or of the element a CSS selector names, with data-no-capture elements and password fields masked.",
      Visibility = ActionVisibility.Both
    )]
    [TrackAction]
    [UntrustedAgentResult]
    internal sealed class Action : IBaseAction
    {
      public Action(string selector = "")
      {
        Selector = selector ?? "";
      }

      public string Selector { get; }
    }

    internal sealed class Handler
    (
      IStore store,
      IJSRuntime jsRuntime,
      PageAgentRoute pageAgentRoute,
      NavigationManager navigationManager,
      AgentCallOutcome agentCallOutcome,
      IPublisher<ClientPipeline> publisher
    ) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        CaptureServices captureServices = new(jsRuntime, pageAgentRoute, navigationManager, agentCallOutcome, publisher);
        await ScreenshotState.CaptureAsync(action.Selector, captureServices, cancellationToken);
      }
    }
  }

  internal sealed record CaptureServices
  (
    IJSRuntime JsRuntime,
    PageAgentRoute PageAgentRoute,
    NavigationManager NavigationManager,
    AgentCallOutcome AgentCallOutcome,
    IPublisher<ClientPipeline> Publisher
  );

  private async Task<ScreenshotCapture?> CaptureAsync
  (
    string selectorText,
    CaptureServices captureServices,
    CancellationToken cancellationToken
  )
  {
    string trimmed = selectorText.Trim();
    string? selector = trimmed.Length == 0 ? null : trimmed;
    if (trimmed.Length > SelectorCap)
    {
      await FailAsync("selector-too-long", captureServices, cancellationToken);
      return null;
    }

    ScreenshotJsModule.Result result = await ScreenshotJsModule.CaptureAsync
    (
      captureServices.JsRuntime,
      selector ?? PageAgentContext.SurfaceRootSelector,
      MaxBytes,
      cancellationToken
    );
    if (result.Error is not null)
    {
      await FailAsync(result.Error, captureServices, cancellationToken);
      return null;
    }

    int id = NextId + 1;
    ScreenshotCapture screenshotCapture = new
    (
      id,
      result.Png,
      result.Width,
      result.Height,
      PageAgentScope.Normalize(captureServices.PageAgentRoute.PathOr(captureServices.NavigationManager)),
      selector,
      result.Masked,
      DateTimeOffset.UtcNow
    );
    NextId = id;
    LatestScreenshotCapture = screenshotCapture;
    LastError = null;
    captureServices.AgentCallOutcome.Set(ScreenshotCaptured.From(screenshotCapture));
    string masked = screenshotCapture.Masked == 0 ? "" : $" {screenshotCapture.Masked} masked.";
    await captureServices.Publisher.Publish
    (
      new OutcomeNotification(MessageBarIntent.Info, "Screenshot captured", $"{screenshotCapture.Caption}.{masked} Nothing was uploaded."),
      cancellationToken
    );
    return screenshotCapture;
  }

  private async Task FailAsync(string error, CaptureServices captureServices, CancellationToken cancellationToken)
  {
    LastError = error;
    string description = Describe(error);
    captureServices.AgentCallOutcome.Set(new ScreenshotRefused(error, description));
    await captureServices.Publisher.Publish
    (
      new OutcomeNotification(MessageBarIntent.Error, "Screenshot not captured", description),
      cancellationToken
    );
  }

  public static string Describe(string error) => error switch
  {
    "not-found" => "No element on this page matches that selector.",
    "invalid-selector" => "That is not a valid CSS selector.",
    "selector-too-long" => $"The selector is longer than {SelectorCap} characters.",
    "too-large" => "The picture is too large even after scaling it down.",
    "tainted" => "This browser does not allow the page to be drawn.",
    _ => "The browser could not draw the page.",
  };

  internal sealed record ScreenshotRefused(string Error, string Description);

  internal sealed record ScreenshotCaptured
  (
    int Width,
    int Height,
    string ContentType,
    int ByteLength,
    string Path,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Selector,
    int Masked,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Image
  ) : IAgentImageOutcome
  {
    public static ScreenshotCaptured From(ScreenshotCapture screenshotCapture) => new
    (
      screenshotCapture.Width,
      screenshotCapture.Height,
      ScreenshotState.ContentType,
      screenshotCapture.Png.Length,
      screenshotCapture.Path,
      screenshotCapture.Selector,
      screenshotCapture.Masked,
      screenshotCapture.ImageSource
    );

    public object WithoutImage() => this with { Image = null };

    public DataContent ToImage() =>
      new(Image ?? throw new InvalidOperationException("This outcome has no picture."));
  }
}
