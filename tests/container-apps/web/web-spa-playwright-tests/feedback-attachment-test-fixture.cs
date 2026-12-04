#region Purpose
// Shared helpers for the FeedbackAttachment Playwright test classes: grid layout and form assertions,
// feedback filing, edge-box measurement and passkey sign-in.
#endregion

#region Design
// SubmitFeedbackAsync: The submit button is Disabled while any action is active, and blurring Details dispatches the composer-context action, so a click straight after typing can land on a disabled button and do nothing. Wait until the button has stayed enabled for 500ms, then click exactly once: a re-click could file a duplicate item and would hide a submit that really did nothing.
// SignInWithNewPasskeyAsync: A platform authenticator that always verifies the user, so the passkey ceremony completes headless.
#endregion

namespace FeedbackAttachmentPlaywright_;

internal static class FeedbackAttachmentTestFixture
{
  internal static async Task OpenAdminGridAsync<TTest>(IPage page, ConcurrentQueue<string> consoleConcurrentQueue, string path, string rowQa)
  {
    await page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + path, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    try
    {
      await page.Locator($"[data-qa={rowQa}]").First.WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    }
    catch (TimeoutException timeoutException)
    {
      await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath<TTest>($"admin-grid-{rowQa}-failed.png"), FullPage = true });
      string text = await page.Locator("body").InnerTextAsync();
      string log = string.Join('\n', consoleConcurrentQueue);
      throw new TimeoutException($"{path} showed no {rowQa}. Page:\n{text}\nConsole:\n{log}", timeoutException);
    }
  }

  internal static async Task OpenAskPanelAsync(IPage page)
  {
    ILocator buttonLocator = page.Locator("[data-qa=AskAiButton]");
    ILocator panelLocator = page.Locator("[data-qa=AgentAsk]");
    for (int attempt = 0; attempt < 15; attempt++)
    {
      await buttonLocator.ClickAsync();
      try
      {
        await panelLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 4_000 });
        return;
      }
      catch (TimeoutException)
      {
      }
    }

    throw new TimeoutException("The top-bar Ask button did not open the Ask panel.");
  }

  internal static async Task AssertGridLayoutAsync<TTest>(IPage page, string gridQa, string rowQa, string shot)
  {
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath<TTest>($"admin-grid-{shot}.png"), FullPage = true });
    string[] problems = await page.EvaluateAsync<string[]>(
      """
      ([gridQa, rowQa]) => {
        const problems = [];
        const grid = document.querySelector(`[data-qa=${gridQa}]`);
        if (!grid) { return [`no grid ${gridQa}`]; }
        const headers = [...grid.querySelectorAll('th[cell-type=columnheader]')];
        if (headers.length < 2) { problems.push(`only ${headers.length} header cells`); }
        headers.forEach((th, index) => {
          const box = th.getBoundingClientRect();
          const label = th.innerText.trim() || `#${index}`;
          if (box.width < 40) { problems.push(`header ${label} is ${box.width}px wide`); }
          const next = headers[index + 1];
          if (next && box.right > next.getBoundingClientRect().left + 1) {
            problems.push(`header ${label} (right ${box.right}) overlaps the next (left ${next.getBoundingClientRect().left})`);
          }
          const clips = ['hidden', 'clip'].includes(getComputedStyle(th).overflowX);
          for (const child of th.querySelectorAll('[col-sort-button], [col-title]')) {
            const childBox = child.getBoundingClientRect();
            if (!clips && childBox.right > box.right + 1) {
              problems.push(`header ${label} content (right ${childBox.right}) spills past its cell (right ${box.right})`);
            }
          }
        });
        const links = [...grid.querySelectorAll(`[data-qa=${rowQa}]`)];
        if (links.length === 0) { problems.push(`no ${rowQa} links`); }
        for (const link of links) {
          const cell = link.closest('td');
          const cellBox = cell.getBoundingClientRect();
          const linkBox = link.getBoundingClientRect();
          if (cellBox.width < 200) { problems.push(`primary cell is ${cellBox.width}px wide`); }
          if (linkBox.width <= 0 || linkBox.height <= 0) { problems.push(`${rowQa} link has no box`); }
        }
        return problems;
      }
      """,
      new[] { gridQa, rowQa });
    problems.ShouldBeEmpty($"{gridQa} at {shot}: {string.Join("; ", problems)}");
  }

  internal static async Task AssertGridScrollsAsync(IPage page, string gridQa)
  {
    int[] widths = await page.EvaluateAsync<int[]>(
      """
      (gridQa) => {
        const frame = document.querySelector(`[data-qa=${gridQa}]`).closest('.twe-data-grid-frame');
        if (!frame) { return []; }
        const before = frame.scrollLeft;
        frame.scrollLeft = 10000;
        const scrolled = frame.scrollLeft;
        frame.scrollLeft = before;
        const root = document.documentElement;
        return [frame.clientWidth, frame.scrollWidth, Math.round(scrolled), root.clientWidth, root.scrollWidth];
      }
      """,
      gridQa);
    widths.Length.ShouldBe(5, $"{gridQa} is not inside DataGridFrame");
    string report = $"{gridQa} frame={widths[0]}/{widths[1]} scrolled={widths[2]} page={widths[3]}/{widths[4]}";
    Console.WriteLine(report);
    widths[1].ShouldBeGreaterThan(widths[0], report);
    widths[2].ShouldBeGreaterThan(0, report);
    widths[4].ShouldBeLessThanOrEqualTo(widths[3] + 1, report);
  }

  internal static async Task<ILocator> SubmitFeedbackAsync<TTest>(IPage page)
  {
    await page.WaitForFunctionAsync(
      """
      () => {
        const button = document.querySelector('[data-qa=FeedbackSubmit]');
        const enabled = button && !button.hasAttribute('disabled');
        if (!enabled) { window.feedbackSubmitEnabledSince = undefined; return false; }
        window.feedbackSubmitEnabledSince ??= performance.now();
        return performance.now() - window.feedbackSubmitEnabledSince >= 500;
      }
      """,
      null,
      new PageWaitForFunctionOptions { Timeout = 30_000, PollingInterval = 50 });
    await page.Locator("[data-qa=FeedbackSubmit]").ClickAsync();

    ILocator receiptLocator = page.Locator("[data-qa=FeedbackReceiptId]");
    try
    {
      await receiptLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    }
    catch (TimeoutException timeoutException)
    {
      await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath<TTest>("feedback-reply-submit-failed.png"), FullPage = true });
      throw new TimeoutException("Feedback submit showed no receipt after one click on an enabled button.", timeoutException);
    }

    return receiptLocator;
  }

  internal static async Task AssertBoxesFillTheirFieldAsync<TTest>(IPage page, string surface, string[] qas)
  {
    foreach (string qa in qas)
    {
      await AssertFillsFieldAsync(page, qa, $"{surface}-1280");
    }

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = ScreenshotPath<TTest>($"feedback-{surface}-textareas-1280.png"),
      FullPage = true,
    });

    foreach (string qa in qas)
    {
      await AssertGripResizesAsync(page, qa);
    }

    await page.SetViewportSizeAsync(600, 900);
    await page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");
    foreach (string qa in qas)
    {
      await AssertFillsFieldAsync(page, qa, $"{surface}-600");
    }

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = ScreenshotPath<TTest>($"feedback-{surface}-textareas-600.png"),
      FullPage = true,
    });
  }

  internal static async Task AssertFillsFieldAsync(IPage page, string qa, string viewport)
  {
    const string fieldScript = """
      (qa) => {
        const host = document.querySelector(`[data-qa=${qa}]`);
        const wrapper = host && host.closest('.twe-text-area');
        const field = wrapper && wrapper.parentElement;
        if (!field) {
          return null;
        }
        const rect = field.getBoundingClientRect();
        const style = getComputedStyle(field);
        const left = rect.left + parseFloat(style.paddingLeft) + parseFloat(style.borderLeftWidth);
        const right = rect.right - parseFloat(style.paddingRight) - parseFloat(style.borderRightWidth);
        return [left, right];
      }
      """;
    await page.Locator($"[data-qa={qa}]").ScrollIntoViewIfNeededAsync();
    float[] field = (await page.EvaluateAsync<float[]?>(fieldScript, qa)).ShouldNotBeNull($"{qa} has no TextArea field");
    EdgeBox fieldEdgeBox = new(field[0], 0f, field[1] - field[0], 0f);
    EdgeBox rootEdgeBox = await ShadowBoxAsync(page, qa, "root");
    EdgeBox controlEdgeBox = await ShadowBoxAsync(page, qa, "control");
    string report = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"viewport={viewport} qa={qa} field={fieldEdgeBox.X:0.#}..{fieldEdgeBox.Right:0.#} {fieldEdgeBox.Width:0.#} root={rootEdgeBox.X:0.#}..{rootEdgeBox.Right:0.#} {rootEdgeBox.Width:0.#}x{rootEdgeBox.Height:0.#} control={controlEdgeBox.Width:0.#}x{controlEdgeBox.Height:0.#}");
    Console.WriteLine(report);
    SameEdges(fieldEdgeBox, rootEdgeBox, report);
    ((double)rootEdgeBox.Height).ShouldBeGreaterThanOrEqualTo(140d, report);
    ((double)controlEdgeBox.Height).ShouldBeGreaterThan(100d, report);
  }

  internal static async Task AssertGripResizesAsync(IPage page, string qa)
  {
    const float dragDistance = 80f;
    ILocator rootLocator = page.Locator($"[data-qa={qa}]").Locator("[part=root]");
    await rootLocator.ScrollIntoViewIfNeededAsync();
    EdgeBox beforeEdgeBox = await ShadowBoxAsync(page, qa, "root");
    float gripX = beforeEdgeBox.Right - 8f;
    float gripY = beforeEdgeBox.Y + beforeEdgeBox.Height - 4f;
    await page.Mouse.MoveAsync(gripX, gripY);
    await page.Mouse.DownAsync();
    await page.Mouse.MoveAsync(gripX, gripY + dragDistance, new MouseMoveOptions { Steps = 12 });
    await page.Mouse.UpAsync();
    EdgeBox afterEdgeBox = await ShadowBoxAsync(page, qa, "root");
    double grown = afterEdgeBox.Height - beforeEdgeBox.Height;
    string dragReport = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"qa={qa} drag={dragDistance:0.#} before={beforeEdgeBox.Height:0.#} after={afterEdgeBox.Height:0.#} grown={grown:0.#}");
    Console.WriteLine(dragReport);
    grown.ShouldBeGreaterThan(dragDistance - 20d, dragReport);
    grown.ShouldBeLessThan(dragDistance + 20d, dragReport);
  }

  internal static async Task FileFeedbackAsync<TTest>(IPage page, ConcurrentQueue<string> consoleConcurrentQueue, string title, string? kindLabel)
  {
    await OpenFeedbackAsync(page, consoleConcurrentQueue);
    if (kindLabel is not null)
    {
      await ChooseOptionAsync(page, "FeedbackKind", kindLabel);
    }

    await page.Locator("[data-qa=FeedbackTitle]").Locator("input").FillAsync(title);
    await page.Locator("[data-qa=FeedbackBody]").Locator("textarea").FillAsync("Filter me.");
    await page.Locator("[data-qa=FeedbackBody]").Locator("textarea").PressAsync("Tab");
    await SubmitFeedbackAsync<TTest>(page);
  }

  internal static async Task ChooseOptionAsync(IPage page, string dataQa, string optionText)
  {
    ILocator hostLocator = page.Locator($"[data-qa={dataQa}]");
    await hostLocator.ClickAsync();
    ILocator optionLocator = page.Locator("fluent-option").Filter(new LocatorFilterOptions { HasText = optionText });
    await optionLocator.Last.ClickAsync(new LocatorClickOptions { Timeout = 10_000 });
  }

  internal static async Task OpenFeedbackAsync(IPage page, ConcurrentQueue<string> consoleConcurrentQueue)
  {
    string feedbackUrl = InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Feedback";
    await page.GotoAsync(feedbackUrl, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    try
    {
      await page.Locator(".twe-appbar").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
      await page.Locator("[data-qa=FeedbackBody]").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    }
    catch (TimeoutException timeoutException)
    {
      string startupLog = string.Join('\n', consoleConcurrentQueue);
      throw new TimeoutException(
        $"Feedback form did not render at {page.Url}. Console:\n{startupLog}",
        timeoutException);
    }
  }

  internal static async Task AssertDetailsMatchesTitleAsync(IPage page, string viewport)
  {
    EdgeBox hostEdgeBox = await HostBoxAsync(page, "FeedbackBody");
    EdgeBox titleRootEdgeBox = await ShadowBoxAsync(page, "FeedbackTitle", "root");
    EdgeBox detailsRootEdgeBox = await ShadowBoxAsync(page, "FeedbackBody", "root");
    EdgeBox titleControlEdgeBox = await ShadowBoxAsync(page, "FeedbackTitle", "control");
    EdgeBox detailsControlEdgeBox = await ShadowBoxAsync(page, "FeedbackBody", "control");
    string report = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"viewport={viewport} host={hostEdgeBox.Width:0.#}x{hostEdgeBox.Height:0.#} detailsRoot={detailsRootEdgeBox.X:0.#}..{detailsRootEdgeBox.Right:0.#} {detailsRootEdgeBox.Width:0.#}x{detailsRootEdgeBox.Height:0.#} titleRoot={titleRootEdgeBox.X:0.#}..{titleRootEdgeBox.Right:0.#} {titleRootEdgeBox.Width:0.#}x{titleRootEdgeBox.Height:0.#} detailsControl={detailsControlEdgeBox.X:0.#}..{detailsControlEdgeBox.Right:0.#} {detailsControlEdgeBox.Width:0.#}x{detailsControlEdgeBox.Height:0.#} titleControl={titleControlEdgeBox.X:0.#}..{titleControlEdgeBox.Right:0.#} {titleControlEdgeBox.Width:0.#}x{titleControlEdgeBox.Height:0.#}");
    Console.WriteLine(report);
    SameEdges(titleRootEdgeBox, detailsRootEdgeBox, report);
    SameEdges(titleControlEdgeBox, detailsControlEdgeBox, report);
    ((double)detailsRootEdgeBox.Height).ShouldBeGreaterThanOrEqualTo(140d, report);
    ((double)detailsControlEdgeBox.Height).ShouldBeGreaterThan(100d, report);
  }

  internal static void SameEdges(EdgeBox expectedEdgeBox, EdgeBox actualEdgeBox, string report)
  {
    ((double)Math.Abs(expectedEdgeBox.X - actualEdgeBox.X)).ShouldBeLessThan(4d, report);
    ((double)Math.Abs(expectedEdgeBox.Right - actualEdgeBox.Right)).ShouldBeLessThan(4d, report);
  }

  internal static async Task<EdgeBox> HostBoxAsync(IPage page, string qa)
  {
    LocatorBoundingBoxResult locatorBoundingBoxResult = (await page.Locator($"[data-qa={qa}]").BoundingBoxAsync()).ShouldNotBeNull();
    return new EdgeBox(locatorBoundingBoxResult.X, locatorBoundingBoxResult.Y, locatorBoundingBoxResult.Width, locatorBoundingBoxResult.Height);
  }

  internal static async Task<EdgeBox> ShadowBoxAsync(IPage page, string qa, string part)
  {
    ILocator locator = page.Locator($"[data-qa={qa}]").Locator($"[part={part}]");
    LocatorBoundingBoxResult locatorBoundingBoxResult = (await locator.BoundingBoxAsync()).ShouldNotBeNull($"{qa} part={part}");
    return new EdgeBox(locatorBoundingBoxResult.X, locatorBoundingBoxResult.Y, locatorBoundingBoxResult.Width, locatorBoundingBoxResult.Height);
  }

  internal readonly record struct EdgeBox(float X, float Y, float Width, float Height)
  {
    public float Right => X + Width;
  }

  internal static async Task SignInWithNewPasskeyAsync(IPage page, IBrowserContext browserContext)
  {
    ICDPSession cdpSession = await browserContext.NewCDPSessionAsync(page);
    await cdpSession.SendAsync("WebAuthn.enable");
    await cdpSession.SendAsync("WebAuthn.addVirtualAuthenticator", new Dictionary<string, object>
    {
      ["options"] = new Dictionary<string, object>
      {
        ["protocol"] = "ctap2",
        ["transport"] = "internal",
        ["hasResidentKey"] = true,
        ["hasUserVerification"] = true,
        ["isUserVerified"] = true,
        ["automaticPresenceSimulation"] = true,
      },
    });

    await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    await page.Locator(".twe-appbar").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    await page.Locator("[data-qa=HomeSignIn]").ClickAsync();
    await page.WaitForURLAsync("**/Login**", new PageWaitForURLOptions { Timeout = 30_000 });
    await page.Locator("[data-qa=CreatePasskey]").ClickAsync();
    await page.WaitForURLAsync("**/Settings", new PageWaitForURLOptions { Timeout = 60_000 });
    await page.Locator(".twe-appbar").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
  }

  internal static string ScreenshotPath<TTest>(string fileName) =>
    PlaywrightScreenshot.PathFor<TTest>(fileName);
}
