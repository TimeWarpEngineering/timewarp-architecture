#region Purpose
// Browser proof that the feedback form accepts a picked file and a pasted image, that the
// Details visible box matches Title, and that every shared TextArea (filer reply, admin reply,
// admin note) fills its field and resizes.
#endregion

#region Design
// Same host as the other WASM proofs: appsettings UseMock on the server, wwwroot UseMock left
// false so the page calls the real API, over its own Postgres database (PostgresWebHost,
// There is no in-memory feedback store). /Feedback is [Authorize] for
// feedback.file.self. That gate reads the SPA authentication state, which comes from the
// identity-session cookie. X-TimeWarp-Mock-Principal-Id authenticates server API calls only,
// so a direct visit while signed out renders RedirectToLogin (no app bar). The test creates
// an account with a virtual passkey, the same ceremony as AskSignInReprobe_Given_Wasm, then opens
// /Feedback. A new account's role includes feedback.file.self. Shots go to test output
// (PlaywrightScreenshot). Each test boots its own host (the admin proofs need a fresh one) and
// opens its own context on the suite's shared browser (PlaywrightBrowserSession). Layout
// measures fluent-textarea's shadow part=root and part=control against Title's
// shadow part=root and input. The host element can be full width while the visible box stays
// at the component's 18rem inline size, so a host BoundingBox check does not prove the fix.
// The reply and note boxes have no Title beside them, so they measure part=root against the
// content box of the element that holds the shared TextArea. The first passkey
// account on a fresh host claims Administrator, so the same session opens /Admin/Feedback/{id}.
#endregion

namespace FeedbackAttachmentPlaywright_;

using static FeedbackAttachmentPlaywright_.FeedbackAttachmentTestFixture;

internal class FeedbackAttachment_Given_Wasm
{
  private const string PngBase64 =
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FeedbackAttachment_Given_Wasm>();

  private static string ScreenshotPath(string fileName) =>
    PlaywrightScreenshot.PathFor<FeedbackAttachment_Given_Wasm>(fileName);

  public static async Task PasteAndUpload_Should_ShowAttachmentsOnTheItem()
  {
    await using HostGraph hostGraph = await PostgresWebHost.CreateWebAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();
    ConcurrentQueue<string> consoleConcurrentQueue = new();
    int sawWasm = 0;
    page.Console += (_, consoleMessage) => consoleConcurrentQueue.Enqueue($"{consoleMessage.Type}: {consoleMessage.Text}");
    page.PageError += (_, error) => consoleConcurrentQueue.Enqueue(error);
    page.Response += (_, response) =>
    {
      if (response.Status == 200 && response.Url.Contains(".wasm", StringComparison.OrdinalIgnoreCase))
      {
        Interlocked.Exchange(ref sawWasm, 1);
      }
    };

    await SignInWithNewPasskeyAsync(page, browserContext);
    await OpenFeedbackAsync(page, consoleConcurrentQueue);

    Volatile.Read(ref sawWasm).ShouldBe(1, "InteractiveWebAssembly did not download a .wasm");

    await AssertDetailsMatchesTitleAsync(page, "attachment");

    await page.Locator("[data-qa=FeedbackTitle]").Locator("input").FillAsync("Picker and paste");
    await page.Locator("[data-qa=FeedbackBody]").Locator("textarea").FillAsync("Details before the file.");
    await page.Locator("[data-qa=FeedbackFile]").SetInputFilesAsync(new FilePayload
    {
      Name = "notes.txt",
      MimeType = "text/plain",
      Buffer = "hello from the picker"u8.ToArray(),
    });
    await page.Locator("[data-qa=FeedbackAttachment]").First.WaitForAsync(new LocatorWaitForOptions
    {
      Timeout = 30_000,
    });
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("feedback-upload.png") });

    await PasteAsync(page);
    await page.Locator("[data-qa=FeedbackAttachment]").Nth(1).WaitForAsync(new LocatorWaitForOptions
    {
      Timeout = 30_000,
    });
    string body = await page.Locator("[data-qa=FeedbackBody]").Locator("textarea").InputValueAsync();
    body.ShouldContain("/api/feedback/attachments/");
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("feedback-paste.png") });

    await page.Locator("[data-qa=FeedbackSubmit]").ClickAsync();
    await page.Locator("[data-qa=FeedbackReceiptId]").WaitForAsync(new LocatorWaitForOptions
    {
      Timeout = 30_000,
    });
    await page.Locator("[data-qa=FeedbackPermalink]").ClickAsync();
    await page.Locator("[data-qa=FeedbackItemBody] img").First.WaitForAsync(new LocatorWaitForOptions
    {
      Timeout = 30_000,
    });
    (await page.Locator("[data-qa=FeedbackItemBody] img").CountAsync()).ShouldBe(1);
    (await page.Locator("img[src*='/api/feedback/attachments/']").CountAsync()).ShouldBe(1);
    (await page.Locator("[data-qa=FeedbackItemBody] a", new PageLocatorOptions { HasText = "notes.txt" }).CountAsync()).ShouldBe(1);
    (await page.Locator("[data-qa=FeedbackItemBody]").InnerTextAsync()).ShouldNotContain("![");
    (await page.Locator("[data-qa=FeedbackItemAttachment]").CountAsync()).ShouldBe(0);
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("feedback-item-attachments.png") });
  }

  public static async Task Receipt_Should_Keep_Edits_In_The_Focused_Field()
  {
    await using HostGraph hostGraph = await PostgresWebHost.CreateWebAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();
    await SignInWithNewPasskeyAsync(page, browserContext);
    await OpenFeedbackAsync(page, new ConcurrentQueue<string>());
    ILocator titleLocator = page.Locator("[data-qa=FeedbackTitle] input");
    ILocator detailsLocator = page.Locator("[data-qa=FeedbackBody] textarea");
    await titleLocator.FillAsync("First report");
    await detailsLocator.FillAsync("First details");
    await detailsLocator.PressAsync("Tab");
    await page.RouteAsync("**/api/feedback", async route =>
    {
      if (route.Request.Method == "POST")
      {
        await titleLocator.FillAsync("Next report");
        await detailsLocator.FillAsync("Next details");
      }

      await route.ContinueAsync();
    });

    await SubmitFeedbackAsync<FeedbackAttachment_Given_Wasm>(page);
    await Assertions.Expect(titleLocator).ToHaveValueAsync("Next report");
    await Assertions.Expect(detailsLocator).ToHaveValueAsync("Next details");
    await Assertions.Expect(detailsLocator).ToBeFocusedAsync();
  }

  public static async Task SecondReport_Should_AcceptPastedImage()
  {
    await using HostGraph hostGraph = await PostgresWebHost.CreateWebAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await FileFirstReportAsync(browserContext);
    await PasteAsync(page);
    await Assertions.Expect(page.Locator("[data-qa=FeedbackAttachment]")).ToHaveCountAsync(1);
    (await page.Locator("[data-qa=FeedbackBody] textarea").InputValueAsync()).ShouldContain("/api/feedback/attachments/");
  }

  [TimeWarp.Jaribu.Input(false, false)]
  [TimeWarp.Jaribu.Input(false, true)]
  [TimeWarp.Jaribu.Input(true, false)]
  [TimeWarp.Jaribu.Input(true, true)]
  public static async Task FailedOpen_Should_HidePreviousItem_And_Reply(bool admin, bool abort)
  {
    await using HostGraph hostGraph = await PostgresWebHost.CreateWebAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await FileFirstReportAsync(browserContext);
    ILocator receiptLocator = page.Locator("[data-qa=FeedbackReceiptId]");
    string id = (await receiptLocator.InnerTextAsync()).Replace("Filed as", string.Empty, StringComparison.Ordinal).Trim();
    string prefix = admin ? "AdminFeedback" : "Feedback";
    string path = admin ? "/Admin/Feedback/" : "/Feedback/";
    await page.EvaluateAsync("path => Blazor.navigateTo(path)", path + id);
    ILocator sendLocator = page.Locator($"[data-qa={prefix}SendReply]");
    await sendLocator.WaitForAsync();
    string next = Guid.NewGuid().ToString("D");
    await page.RouteAsync("**/" + next + "**", route => abort
      ? route.AbortAsync()
      : route.FulfillAsync(new RouteFulfillOptions
      {
        Status = 500,
        ContentType = "application/problem+json",
        Body = """{"title":"Failed to load","status":500}""",
      }));
    await page.EvaluateAsync("path => Blazor.navigateTo(path)", path + next);
    await Assertions.Expect(page.Locator($"[data-qa={prefix}LoadError]")).ToBeVisibleAsync();
    await Assertions.Expect(sendLocator).ToHaveCountAsync(0);
    await Assertions.Expect(page.Locator(admin ? "[data-qa=AdminFeedbackTitle]" : "[data-qa=FeedbackItemBody]")).ToHaveCountAsync(0);
  }

  public static async Task VisibleDetailsBox_Should_MatchTitle_And_Resize()
  {
    await using HostGraph hostGraph = await PostgresWebHost.CreateWebAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();
    ConcurrentQueue<string> consoleConcurrentQueue = new();
    page.Console += (_, consoleMessage) => consoleConcurrentQueue.Enqueue($"{consoleMessage.Type}: {consoleMessage.Text}");
    page.PageError += (_, error) => consoleConcurrentQueue.Enqueue(error);

    await SignInWithNewPasskeyAsync(page, browserContext);
    await OpenFeedbackAsync(page, consoleConcurrentQueue);

    await AssertDetailsMatchesTitleAsync(page, "default-1280");
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = ScreenshotPath("feedback-details.png"),
      FullPage = true,
    });

    await AssertGripResizesAsync(page, "FeedbackBody");

    await page.SetViewportSizeAsync(600, 900);
    await page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");
    await AssertDetailsMatchesTitleAsync(page, "narrow-600");
  }

  public static async Task ReplyAndNoteBoxes_Should_FillTheirField_And_Resize()
  {
    await using HostGraph hostGraph = await PostgresWebHost.CreateWebAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();
    ConcurrentQueue<string> consoleConcurrentQueue = new();
    page.Console += (_, consoleMessage) => consoleConcurrentQueue.Enqueue($"{consoleMessage.Type}: {consoleMessage.Text}");
    page.PageError += (_, error) => consoleConcurrentQueue.Enqueue(error);

    await SignInWithNewPasskeyAsync(page, browserContext);
    await OpenFeedbackAsync(page, consoleConcurrentQueue);

    await page.Locator("[data-qa=FeedbackTitle]").Locator("input").FillAsync("Reply box sizing");
    await page.Locator("[data-qa=FeedbackBody]").Locator("textarea").FillAsync("Measure the reply and note boxes.");
    await page.Locator("[data-qa=FeedbackBody]").Locator("textarea").PressAsync("Tab");
    ILocator receiptLocator = await SubmitFeedbackAsync<FeedbackAttachment_Given_Wasm>(page);
    string receiptText = await receiptLocator.InnerTextAsync();
    string feedbackItemId = receiptText.Replace("Filed as", string.Empty, StringComparison.Ordinal).Trim();
    Guid.TryParse(feedbackItemId, out _).ShouldBeTrue(receiptText);

    await page.Locator("[data-qa=FeedbackPermalink]").ClickAsync();
    await page.Locator("[data-qa=FeedbackReply]").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    await AssertBoxesFillTheirFieldAsync<FeedbackAttachment_Given_Wasm>(page, "filer", ["FeedbackReply"]);

    await page.SetViewportSizeAsync(1280, 900);
    string adminUrl = InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Admin/Feedback/" + feedbackItemId;
    await page.GotoAsync(adminUrl, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    try
    {
      await page.Locator("[data-qa=AdminFeedbackNote]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    }
    catch (TimeoutException timeoutException)
    {
      string log = string.Join('\n', consoleConcurrentQueue);
      throw new TimeoutException($"Admin feedback item did not render at {page.Url}. Console:\n{log}", timeoutException);
    }

    await AssertBoxesFillTheirFieldAsync<FeedbackAttachment_Given_Wasm>(page, "admin", ["AdminFeedbackReply", "AdminFeedbackNote"]);
  }

  private static async Task<IPage> FileFirstReportAsync(IBrowserContext browserContext)
  {
    IPage page = await browserContext.NewPageAsync();
    ConcurrentQueue<string> consoleConcurrentQueue = new();
    page.PageError += (_, error) => consoleConcurrentQueue.Enqueue(error);
    await SignInWithNewPasskeyAsync(page, browserContext);
    await OpenFeedbackAsync(page, consoleConcurrentQueue);
    await page.Locator("[data-qa=FeedbackTitle] input").FillAsync("First filing");
    await page.Locator("[data-qa=FeedbackBody] textarea").FillAsync("First details");
    await page.Locator("[data-qa=FeedbackBody] textarea").PressAsync("Tab");
    await SubmitFeedbackAsync<FeedbackAttachment_Given_Wasm>(page);
    return page;
  }

  private static async Task PasteAsync(IPage page)
  {
    const string pasteScript = """
      (pngBase64) => {
        const host = document.querySelector('[data-qa=FeedbackBody]');
        const textarea = host && host.shadowRoot && host.shadowRoot.querySelector('textarea');
        if (!textarea) {
          return 'missing-textarea';
        }
        const binary = Uint8Array.from(atob(pngBase64), (character) => character.charCodeAt(0));
        const file = new File([binary], 'pasted-image.png', { type: 'image/png' });
        const data = new DataTransfer();
        data.items.add(file);
        const event = new Event('paste', { bubbles: true, cancelable: true });
        Object.defineProperty(event, 'clipboardData', { value: data });
        textarea.dispatchEvent(event);
        return 'pasted';
      }
      """;
    string pasted = await page.EvaluateAsync<string>(pasteScript, PngBase64);
    pasted.ShouldBe("pasted");
  }
}
