#region Purpose
// Browser proof that the Ask composer has focus whenever the panel opens: the top-bar
// button, close and reopen, and the expand toggle each leave the caret in the textarea so typing
// works with no click; a send returns focus to it once the answer lands; close hands focus back
// to the top-bar button that opened the panel.
#endregion

#region Design
// Same host as AskMarkdown_Given_Wasm (in-process Web.Server, fake upstream, mock principal). The
// SPA is signed out here, so the palette lists no commands: the Ctrl-K path is proven in
// AskSignInReprobe_Given_Wasm and the approval card in AskSignInRenameNavigate_Given_Wasm, which sign in. Focus checks are retrying expectations
// because the textarea mounts a render after the panel. Every typing step uses the keyboard on
// whatever has focus, never a click or Fill on the textarea. The send uses the send button, so
// focus has really left the textarea before the answer returns it.
#endregion

namespace AskFocusPlaywright_;

internal class AskFocus_Given_Wasm
{
  private const string MockPrincipalId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
  private const string ComposerSelector = ".twe-agent-ask .sc-ai-input__textarea";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskFocus_Given_Wasm>();

  public static async Task Composer_Should_HaveFocus_OnEveryOpen_AfterSend_And_ReturnItOnClose()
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

    ILocator inputLocator = page.Locator(ComposerSelector);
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

    await ExpectComposerFocusedAsync(inputLocator);
    await page.Keyboard.TypeAsync("markdown sample");
    await Assertions.Expect(inputLocator).ToHaveValueAsync("markdown sample");

    await page.Locator(".twe-agent-ask .sc-ai-input__send").ClickAsync();
    await page.Locator(".twe-agent-ask .sc-ai-message--assistant [data-qa=AskReplyMarkdown] strong")
      .WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    await ExpectComposerFocusedAsync(inputLocator);

    await page.Locator("[data-qa=AskExpand]").ClickAsync();
    await ExpectComposerFocusedAsync(inputLocator);
    await page.Keyboard.TypeAsync("expanded");
    (await inputLocator.InputValueAsync()).ShouldEndWith("expanded");

    await page.Locator("[data-qa=AgentAskClose]").ClickAsync();
    await page.Locator("[data-qa=AgentAsk]").WaitForAsync(new LocatorWaitForOptions
    {
      State = WaitForSelectorState.Detached,
      Timeout = 30_000,
    });
    await Assertions.Expect(buttonLocator).ToBeFocusedAsync(new LocatorAssertionsToBeFocusedOptions { Timeout = 10_000 });

    await buttonLocator.ClickAsync();
    await ExpectComposerFocusedAsync(inputLocator);
    await page.Keyboard.TypeAsync("again");
    (await inputLocator.InputValueAsync()).ShouldEndWith("again");
  }

  private static Task ExpectComposerFocusedAsync(ILocator inputLocator) =>
    Assertions.Expect(inputLocator).ToBeFocusedAsync(new LocatorAssertionsToBeFocusedOptions { Timeout = 30_000 });
}
