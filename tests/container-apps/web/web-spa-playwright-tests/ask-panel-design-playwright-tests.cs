#region Purpose
// Browser proof of the Ask panel's empty-state design: header, greeting, starter
// cards, the privacy notice, and the composer, docked at 1280 and full-viewport at 800.
#endregion

#region Design
// Same host as AskSurface_Given_Wasm (in-process Web.Server, fake upstream, mock principal), with
// AI:RecordChats on and a PrivacyUrl so the notice and its link render. The top-bar Ask
// button opens the panel. The checks are layout facts, not pixels: the greeting sits above the
// cards, every card has its icon tile, title and subtitle, the notice sits directly above the
// composer, and the composer is the last block of the panel body. Shots go to test output
// (PlaywrightScreenshot) as the before/after record for design changes.
#endregion

namespace AskPanelDesignPlaywright_;

internal class AskPanelDesign_Given_Wasm
{
  private const string MockPrincipalId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskPanelDesign_Given_Wasm>();

  public static async Task EmptyState_Should_ShowGreetingCardsNoticeAndComposer()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(serviceCollection =>
    {
      serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions =>
      {
        aiChatOptions.UseFakeUpstream = true;
        aiChatOptions.ApiKey = "playwright-placeholder-key";
        aiChatOptions.Endpoint = AiChatDefaults.DefaultEndpoint;
        aiChatOptions.Model = AiChatDefaults.DefaultModel;
        aiChatOptions.RecordChats = true;
        aiChatOptions.PrivacyUrl = "/privacy";
      });
    });

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
      Locale = "en-US",
      ExtraHTTPHeaders = new Dictionary<string, string>
      {
        ["X-TimeWarp-Mock-Principal-Id"] = MockPrincipalId,
      },
    });
    IPage page = await browserContext.NewPageAsync();
    await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    ILocator buttonLocator = page.Locator("[data-qa=AskAiButton]");
    await buttonLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });

    ILocator inputLocator = page.Locator(".twe-agent-ask .sc-ai-input__textarea");
    bool opened = false;
    for (int attempt = 0; attempt < 15 && !opened; attempt++)
    {
      await buttonLocator.ClickAsync();
      try
      {
        await inputLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 4_000 });
        opened = true;
      }
      catch (TimeoutException)
      {
      }
    }

    opened.ShouldBeTrue("The top-bar Ask button did not open the panel with a composer");
    ILocator noticeLocator = page.Locator("[data-qa=AskPrivacyNotice]");
    await noticeLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    await page.Locator("[data-qa=AskPrivacyLink]").WaitForAsync();

    await page.Locator("[data-qa=AgentAsk]").ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = ScreenshotPath("ask-empty-state-1280.png"),
    });

    await page.SetViewportSizeAsync(800, 700);
    await WaitForBoxAsync(page, "[data-qa=AgentAsk]", locatorBoundingBoxResult => locatorBoundingBoxResult.X <= 2 && Math.Abs(locatorBoundingBoxResult.Width - 800) <= 2);
    await page.Locator("[data-qa=AgentAsk]").ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = ScreenshotPath("ask-empty-state-800.png"),
    });

    await page.SetViewportSizeAsync(1280, 800);
    await WaitForBoxAsync(page, "[data-qa=AgentAsk]", locatorBoundingBoxResult => Math.Abs(locatorBoundingBoxResult.Width - 450) <= 2);

    LocatorBoundingBoxResult greetingLocatorBoundingBoxResult = await BoxAsync(page, "[data-qa=AskGreeting]");
    LocatorBoundingBoxResult firstCardLocatorBoundingBoxResult = await BoxAsync(page, "[data-qa=AskStarterPrompt] >> nth=0");
    ((double)firstCardLocatorBoundingBoxResult.Y).ShouldBeGreaterThan(greetingLocatorBoundingBoxResult.Y + greetingLocatorBoundingBoxResult.Height - 1);

    int cards = await page.Locator("[data-qa=AskStarterPrompt]").CountAsync();
    cards.ShouldBeGreaterThanOrEqualTo(3);
    for (int index = 0; index < cards; index++)
    {
      ILocator cardLocator = page.Locator("[data-qa=AskStarterPrompt]").Nth(index);
      (await cardLocator.Locator(".twe-ask-starters__icon svg").CountAsync()).ShouldBe(1, $"card {index} icon");
      (await cardLocator.Locator("[data-qa=AskStarterPromptTitle]").InnerTextAsync()).ShouldNotBeNullOrWhiteSpace();
      (await cardLocator.Locator("[data-qa=AskStarterPromptSubtitle]").InnerTextAsync()).ShouldNotBeNullOrWhiteSpace();
    }

    LocatorBoundingBoxResult noticeLocatorBoundingBoxResult = await BoxAsync(page, "[data-qa=AskPrivacyNotice]");
    LocatorBoundingBoxResult composerLocatorBoundingBoxResult = await BoxAsync(page, ".twe-agent-ask .sc-ai-input");
    double gap = composerLocatorBoundingBoxResult.Y - (noticeLocatorBoundingBoxResult.Y + noticeLocatorBoundingBoxResult.Height);
    gap.ShouldBeGreaterThanOrEqualTo(0);
    gap.ShouldBeLessThanOrEqualTo(24);
    LocatorBoundingBoxResult panelLocatorBoundingBoxResult = await BoxAsync(page, "[data-qa=AgentAsk]");
    ((double)(composerLocatorBoundingBoxResult.Y + composerLocatorBoundingBoxResult.Height)).ShouldBeLessThanOrEqualTo(panelLocatorBoundingBoxResult.Y + panelLocatorBoundingBoxResult.Height + 1);
  }

  private static string ScreenshotPath(string fileName) =>
    PlaywrightScreenshot.PathFor<AskPanelDesign_Given_Wasm>(fileName);

  private static async Task<LocatorBoundingBoxResult> BoxAsync(IPage page, string selector)
  {
    LocatorBoundingBoxResult? locatorBoundingBoxResult = await page.Locator(selector).BoundingBoxAsync();
    locatorBoundingBoxResult.ShouldNotBeNull(selector);
    return locatorBoundingBoxResult;
  }

  private static async Task<LocatorBoundingBoxResult> WaitForBoxAsync(
    IPage page,
    string selector,
    Func<LocatorBoundingBoxResult, bool> ready)
  {
    LocatorBoundingBoxResult? lastLocatorBoundingBoxResult = null;
    for (int attempt = 0; attempt < 50; attempt++)
    {
      lastLocatorBoundingBoxResult = await page.Locator(selector).BoundingBoxAsync();
      if (lastLocatorBoundingBoxResult is not null && ready(lastLocatorBoundingBoxResult))
      {
        return lastLocatorBoundingBoxResult;
      }

      await Task.Delay(100);
    }

    lastLocatorBoundingBoxResult.ShouldNotBeNull(selector);
    ready(lastLocatorBoundingBoxResult).ShouldBeTrue($"{selector} never reached the expected box: x={lastLocatorBoundingBoxResult.X}, width={lastLocatorBoundingBoxResult.Width}");
    return lastLocatorBoundingBoxResult;
  }
}
