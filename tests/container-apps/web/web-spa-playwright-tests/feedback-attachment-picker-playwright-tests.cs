#region Purpose
// Browser proof: the Feedback Attachments field opens the file picker from a FluentUI
// "Choose files" button (click, Enter and Space), never shows the browser's own file widget, and
// spaces its action row and chips with the design-system tokens, in light and dark.
#endregion

#region Design
// Same host and passkey sign-in as FeedbackAttachment_Given_Wasm. Each theme gets its own browser
// context (a fresh account), and dark mode is the stored Fluent theme setting the theme button
// leaves behind (DarkTheme_Given_Shell). FluentInputFile wires the button in OnAfterRenderAsync by
// setting fluentuiBlazorFileInputHandlerAttached on it, so the test waits for that attribute
// before the first click. Subscribe before navigation so Chromium interception stays active
// across the temporary chooser waits. Cancel each keyboard pick before the next gesture.
// Playwright's file chooser event proves the picker opened; the chooser
// then sets two files, which upload through OnFilesAsync like any pick. Spacing is measured from
// bounding boxes: buttons in the row sit --twe-space-3 (12px) apart and the chips list starts
// --twe-space-2 (8px) under the row. Element shots of the Attachments field (empty, two files,
// a captured page) go to test output; the task copies them into its evidence folder by hand.
#endregion

namespace FeedbackAttachmentPlaywright_;

using static FeedbackAttachmentPlaywright_.FeedbackAttachmentTestFixture;

internal class FeedbackAttachmentPicker_Given_Wasm
{
  private const string StoreDarkScript =
    "localStorage.setItem('fluentui-blazor:theme-settings', JSON.stringify({ mode: 'dark' }));";

  private const string ChooseFiles = "[data-qa=FeedbackChooseFiles]";

  private const string PngBase64 =
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FeedbackAttachmentPicker_Given_Wasm>();

  public static async Task ChooseFiles_Should_OpenThePicker_And_SpaceTheActions()
  {
    await using HostGraph hostGraph = await PostgresWebHost.CreateWebAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await ProveThemeAsync(browser, dark: false);
    await ProveThemeAsync(browser, dark: true);
  }

  private static async Task ProveThemeAsync(IBrowser browser, bool dark)
  {
    string theme = dark ? "dark" : "light";
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
      ColorScheme = ColorScheme.Light,
    });
    if (dark)
    {
      await browserContext.AddInitScriptAsync(StoreDarkScript);
    }

    IPage page = await browserContext.NewPageAsync();
    page.FileChooser += static (_, _) => { };
    ConcurrentQueue<string> consoleConcurrentQueue = new();
    page.Console += (_, consoleMessage) => consoleConcurrentQueue.Enqueue($"{consoleMessage.Type}: {consoleMessage.Text}");
    page.PageError += (_, error) => consoleConcurrentQueue.Enqueue(error);

    await SignInWithNewPasskeyAsync(page, browserContext);
    await OpenFeedbackAsync(page, consoleConcurrentQueue);
    await page.WaitForFunctionAsync(
      $"() => (document.body.getAttribute('data-theme') ?? 'light') === '{theme}'",
      null,
      new PageWaitForFunctionOptions { Timeout = 30_000 });

    ILocator fieldLocator = page.Locator(".twe-form-field").Filter(new LocatorFilterOptions { Has = page.Locator(ChooseFiles) });
    ILocator inputLocator = page.Locator("[data-qa=FeedbackFile]");
    ILocator buttonLocator = page.Locator(ChooseFiles);
    ILocator attachmentsLocator = page.Locator("[data-qa=FeedbackAttachment]");

    (await inputLocator.EvaluateAsync<string>("element => element.tagName")).ShouldBe("INPUT");
    (await inputLocator.GetAttributeAsync("type")).ShouldBe("file");
    (await inputLocator.GetAttributeAsync("aria-label")).ShouldBe("Attachments");
    (await inputLocator.GetAttributeAsync("multiple")).ShouldNotBeNull();
    (await inputLocator.IsVisibleAsync()).ShouldBeFalse($"{theme}: the native file widget is visible");
    (await fieldLocator.InnerTextAsync()).ShouldNotContain("No file chosen");
    (await buttonLocator.EvaluateAsync<string>("element => element.tagName")).ShouldBe("FLUENT-BUTTON");
    (await buttonLocator.InnerTextAsync()).Trim().ShouldBe("Choose files");
    (await attachmentsLocator.CountAsync()).ShouldBe(0);
    (await page.Locator(".feedback-attachments").CountAsync()).ShouldBe(0, "an empty chips list renders nothing");

    await AssertActionRowAsync(page, theme);
    await fieldLocator.ScreenshotAsync(new LocatorScreenshotOptions { Path = ShotPath($"attachments-empty-{theme}.png") });

    await page.Locator($"{ChooseFiles}[fluentuiBlazorFileInputHandlerAttached]")
      .WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

    foreach (string key in new[] { "Enter", " " })
    {
      await buttonLocator.FocusAsync();
      (await buttonLocator.EvaluateAsync<bool>("element => document.activeElement === element"))
        .ShouldBeTrue($"{theme}: Choose files did not take focus");
      IFileChooser keyedFileChooser = await page.RunAndWaitForFileChooserAsync(
        () => page.Keyboard.PressAsync(key),
        new PageRunAndWaitForFileChooserOptions { Timeout = 10_000 });
      keyedFileChooser.IsMultiple.ShouldBeTrue();
      await keyedFileChooser.SetFilesAsync(Array.Empty<FilePayload>());
    }

    IFileChooser fileChooser = await page.RunAndWaitForFileChooserAsync(
      () => buttonLocator.ClickAsync(),
      new PageRunAndWaitForFileChooserOptions { Timeout = 10_000 });
    fileChooser.IsMultiple.ShouldBeTrue();
    await fileChooser.SetFilesAsync(
    [
      new FilePayload { Name = "steps.txt", MimeType = "text/plain", Buffer = "steps to reproduce"u8.ToArray() },
      new FilePayload { Name = "pixel.png", MimeType = "image/png", Buffer = Convert.FromBase64String(PngBase64) },
    ]);
    await Assertions.Expect(attachmentsLocator).ToHaveCountAsync(2, new LocatorAssertionsToHaveCountOptions { Timeout = 30_000 });
    await AssertChipsUnderActionsAsync(page, theme);
    await fieldLocator.ScreenshotAsync(new LocatorScreenshotOptions { Path = ShotPath($"attachments-two-files-{theme}.png") });

    await attachmentsLocator.First.Locator("[data-qa=FeedbackAttachmentRemove]").ClickAsync();
    await Assertions.Expect(attachmentsLocator).ToHaveCountAsync(1, new LocatorAssertionsToHaveCountOptions { Timeout = 30_000 });
    await attachmentsLocator.First.Locator("[data-qa=FeedbackAttachmentRemove]").ClickAsync();
    await Assertions.Expect(attachmentsLocator).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 30_000 });
    await page.Locator("[data-qa=FeedbackCaptureScreenshot]").ClickAsync();
    await Assertions.Expect(attachmentsLocator).ToHaveCountAsync(1, new LocatorAssertionsToHaveCountOptions { Timeout = 30_000 });
    await attachmentsLocator.First.Locator("img").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    await AssertChipsUnderActionsAsync(page, theme);
    await fieldLocator.ScreenshotAsync(new LocatorScreenshotOptions { Path = ShotPath($"attachments-captured-page-{theme}.png") });

    string log = string.Join('\n', consoleConcurrentQueue);
    log.ShouldNotContain("Unhandled exception rendering component");
  }

  private static async Task AssertActionRowAsync(IPage page, string theme)
  {
    double[] gaps = await page.EvaluateAsync<double[]>(
      """
      () => {
        const buttons = [...document.querySelectorAll('.feedback-attachment-actions > fluent-button')];
        const gaps = [];
        for (let index = 1; index < buttons.length; index++) {
          const before = buttons[index - 1].getBoundingClientRect();
          const after = buttons[index].getBoundingClientRect();
          if (Math.abs(before.top - after.top) < 1) { gaps.push(after.left - before.right); }
        }
        return gaps;
      }
      """);
    gaps.ShouldNotBeEmpty($"{theme}: the action row has fewer than two buttons on one line");
    foreach (double gap in gaps)
    {
      gap.ShouldBe(12, 0.5, $"{theme}: action row gap");
    }
  }

  private static async Task AssertChipsUnderActionsAsync(IPage page, string theme)
  {
    double gap = await page.EvaluateAsync<double>(
      """
      () => {
        const actions = document.querySelector('.feedback-attachment-actions').getBoundingClientRect();
        const chips = document.querySelector('.feedback-attachments').getBoundingClientRect();
        return chips.top - actions.bottom;
      }
      """);
    gap.ShouldBe(8, 0.5, $"{theme}: chips gap under the action row");
  }

  private static string ShotPath(string fileName) =>
    PlaywrightScreenshot.PathFor<FeedbackAttachmentPicker_Given_Wasm>(fileName);
}
