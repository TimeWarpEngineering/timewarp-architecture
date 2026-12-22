#region Purpose
// Browser proof that Ask renders an assistant reply as safe Markdown: bold, a list and
// links are elements, raw HTML is text, the user's own message stays plain, and an in-app link
// navigates through the routing State action without reloading the page.
#endregion

#region Design
// Same host as AskPanelDesign_Given_Wasm (in-process Web.Server, fake upstream, mock principal).
// "markdown sample" makes the fake answer with its MarkdownSample. A marker set on window before
// the click survives only if the page did not reload. /Login is the in-app link because the SPA is
// signed out here. The external link carries target=_blank and rel noopener noreferrer.
#endregion

namespace AskMarkdownPlaywright_;

internal class AskMarkdown_Given_Wasm
{
  private const string MockPrincipalId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskMarkdown_Given_Wasm>();

  public static async Task Reply_Should_RenderMarkdown_And_NavigateInApp()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(serviceCollection =>
    {
      serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions =>
      {
        aiChatOptions.UseFakeUpstream = true;
        aiChatOptions.ApiKey = "playwright-placeholder-key";
        aiChatOptions.Endpoint = AiChatDefaults.DefaultEndpoint;
        aiChatOptions.Model = AiChatDefaults.DefaultModel;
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

    await inputLocator.FillAsync("markdown sample **not bold**");
    await inputLocator.PressAsync("Enter");

    ILocator replyLocator = page.Locator(".twe-agent-ask .sc-ai-message--assistant [data-qa=AskReplyMarkdown]");
    await replyLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    await replyLocator.Locator("a[href='/Login']").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

    (await replyLocator.Locator("strong").InnerTextAsync()).ShouldBe("bold");
    (await replyLocator.Locator("ul > li").CountAsync()).ShouldBe(2);
    (await replyLocator.Locator("ul > li").Nth(0).InnerTextAsync()).ShouldBe("first item");

    ILocator externalLocator = replyLocator.Locator("a[href='https://example.com']");
    (await externalLocator.GetAttributeAsync("target")).ShouldBe("_blank");
    (await externalLocator.GetAttributeAsync("rel") ?? "").ShouldContain("noopener noreferrer");
    (await replyLocator.Locator("a[href='/Login']").GetAttributeAsync("target")).ShouldBeNull();

    (await page.Locator("[data-qa=AskRawHtml]").CountAsync()).ShouldBe(0);
    (await replyLocator.InnerTextAsync()).ShouldContain("<b data-qa=\"AskRawHtml\">raw</b>");

    ILocator userLocator = page.Locator(".twe-agent-ask .sc-ai-message--user");
    (await userLocator.InnerTextAsync()).ShouldContain("**not bold**");
    (await userLocator.Locator("strong").CountAsync()).ShouldBe(0);

    await page.Locator(".twe-agent-ask").ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AskMarkdown_Given_Wasm>("ask-markdown-reply.png"),
    });

    await page.EvaluateAsync("() => { window.__askNoReload = true; }");
    await replyLocator.Locator("a[href='/Login']").ClickAsync();
    await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.StartsWith("/Login", StringComparison.OrdinalIgnoreCase),
      new PageWaitForURLOptions { Timeout = 30_000 });

    (await page.EvaluateAsync<bool>("() => window.__askNoReload === true")).ShouldBeTrue(
      "The in-app link reloaded the page instead of routing in the SPA");
  }
}
