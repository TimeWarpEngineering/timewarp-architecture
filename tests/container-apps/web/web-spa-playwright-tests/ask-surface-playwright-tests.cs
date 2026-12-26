#region Purpose
// Browser proof that Ask renders in WebAssembly, with and without a chat API key.
#endregion

#region Design
// WebApplicationHost layers this project's appsettings (UseMock, InteractiveWebAssembly,
// prerender off) and strips secrets.json. PostConfigure clears any machine AI__ApiKey.
// The configured pass sets UseFakeUpstream so no request leaves the process. The mock
// principal header lets the relay's identity-session policy succeed. Opening Ctrl-K dispatches
// ApplicationState.SetActiveModal through StateTransactionBehavior, so a visible palette proves a
// store action ran in WASM. The SPA is signed out, so Ask opens from the app-bar button. Console text is
// checked for the TimeWarp.State SemaphoreSlim.Wait failure.
// The configured pass also proves the behaviours a fake upstream can reach: the
// transcript survives an edit-mode rebuild and Close plus reopen; Close resets the mode to Ask
// before editing; @ insertion does not double the @
// and adds one space unless whitespace already follows;
// Copy writes the last answer (not the whole panel) to the clipboard. Copy conversation
// writes the two-turn thread in order: "You:" then the prompt, then "{AssistantName}:" then the
// answer, for each turn. The name is not pinned here because another suite may rename it.
// Geometry: at 1280 the aside is the right 450px — panel x about 830, its right
// edge on the viewport, the layout wider than 800, and FluentLayout has no mobile attribute.
// Closed, the layout is the viewport. Below 880 and when expanded, the panel covers the
// viewport. Shots go to test output (PlaywrightScreenshot).
// Composer: the inner textarea.sc-ai-input__textarea starts inside the
// .sc-ai-input padding (12px, --twe-space-3), its width is at least 90% of that box, and send
// sits below it. The Tag button sits in the lead slot. Shift+Enter grows the field; Enter sends.
// Edit mode: the pill sits on Tag's row, right of it, and the old "Edit behavior" row is
// gone. The pill's data-mode is the state's mode. With the mouse, clicking the pill opens the radio
// menu and clicking Automatically edit switches the mode and closes it. With the keyboard, Enter
// or Space opens it (aria-expanded true, focus in the menu), the arrows move, Enter chooses, and Esc closes
// it without a change; focus returns to the pill. Showing the Copy tooltip while that menu is open
// leaves the menu open: the tooltip is a hint popover, and the test does not reopen a
// menu that closed. Not configured, there is no composer, so no pill.
// Settings: the sliders button sits on the footer row left of send and is a menu trigger.
// Enter opens it with the credential status first (disabled), Esc closes it and focus returns to
// the button. The same Copy tooltip leaves this menu open. The SPA is signed out here, so no
// credential is minted and the status is Absent.
// Choosing Configure permissions closes the panel and routes to Agent links (or to Login with
// Agent links as the return path, since the SPA is signed out).
// @ references: typing @ in the textarea opens the picker with focus in its input.
// The SPA itself is signed out here, so it lists no types; Esc closes it, keeps the typed @,
// and returns focus to the textarea. A mid-word @ (ada@example.com) opens nothing. The
// signed-in choose-and-send flow is AskSignInReprobe_Given_Wasm.
// Send: the library send button keeps its "Send message" name and click, its paper
// plane is hidden, and AskSendButton's arrow-up glyph sits over it. Empty, the button is muted
// (not the brand primary); once text is typed it is solid primary, and the click sends.
// Each pass opens its own context on the suite's shared browser (PlaywrightBrowserSession).
// RunAsync: The reply must not push the modal title out of the dialog (ChatPage is 100vh by default).
#endregion

namespace AskSurfacePlaywright_;

using static AskSurfacePlaywright_.AskSurfaceLayoutAsserts;
using static AskSurfacePlaywright_.AskSurfaceInteractionAsserts;

internal class AskSurface_Given_Wasm
{
  private const string MockPrincipalId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskSurface_Given_Wasm>();

  public static async Task CtrlK_Should_ShowAsk_And_TheKeyState()
  {
    await RunAsync(useFakeUpstream: false);
    await RunAsync(useFakeUpstream: true);
  }

  private static async Task RunAsync(bool useFakeUpstream)
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(serviceCollection =>
    {
      serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions =>
      {
        aiChatOptions.UseFakeUpstream = useFakeUpstream;
        aiChatOptions.ApiKey = useFakeUpstream ? "playwright-placeholder-key" : null;
        aiChatOptions.Endpoint = useFakeUpstream ? AiChatDefaults.DefaultEndpoint : null;
        aiChatOptions.Model = useFakeUpstream ? AiChatDefaults.DefaultModel : null;
      });
    });

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
      Locale = "en-US",
      Permissions = ["clipboard-read", "clipboard-write"],
      ExtraHTTPHeaders = new Dictionary<string, string>
      {
        ["X-TimeWarp-Mock-Principal-Id"] = MockPrincipalId,
      },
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

    await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    ILocator appBarLocator = page.Locator(".twe-appbar");
    try
    {
      await appBarLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    }
    catch (TimeoutException timeoutException)
    {
      string startupLog = string.Join('\n', consoleConcurrentQueue);
      throw new TimeoutException($"App bar did not render. Console:\n{startupLog}", timeoutException);
    }

    Volatile.Read(ref sawWasm).ShouldBe(1, "InteractiveWebAssembly did not download a .wasm");
    string html = await page.ContentAsync();
    html.ShouldContain("webassembly", Case.Insensitive);
    await page.Locator("[data-qa=AskAiButton]").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

    ILocator paletteInputLocator = page.Locator("[data-qa=CommandPaletteInput]");
    bool opened = false;
    for (int attempt = 0; attempt < 15 && !opened; attempt++)
    {
      await page.Keyboard.PressAsync("Control+k");
      try
      {
        await paletteInputLocator.WaitForAsync(new LocatorWaitForOptions
        {
          Timeout = 2_000,
          State = WaitForSelectorState.Visible,
        });
        opened = true;
      }
      catch (TimeoutException)
      {
        await page.Keyboard.PressAsync("Escape");
      }
    }

    opened.ShouldBeTrue("Ctrl-K did not open the palette");
    (await page.Locator("[data-qa=CommandPaletteAsk]").CountAsync()).ShouldBe(0, "The footer Ask button was replaced by the derived row (task 301)");
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = ScreenshotPath(useFakeUpstream ? "ctrl-k-palette-configured-page.png" : "ctrl-k-palette-page.png"),
    });
    await page.Keyboard.PressAsync("Escape");
    await page.Locator("[data-qa=CommandPalette]").WaitForAsync(new LocatorWaitForOptions
    {
      Timeout = 30_000,
      State = WaitForSelectorState.Hidden,
    });

    await page.Locator("[data-qa=AskAiButton]").ClickAsync();
    if (useFakeUpstream)
    {
      ILocator inputLocator = page.Locator(".sc-ai-input__textarea");
      await inputLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      (await page.Locator("[data-qa=AskStarterPrompt]").CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
      (await page.Locator("[data-qa=AskPrivacyNotice]").CountAsync()).ShouldBe(0);
      await page.Locator("[data-qa=AskEditMode]").WaitForAsync();
      (await page.Locator(".twe-agent-ask__edit").CountAsync()).ShouldBe(0);
      (await page.GetByText("Edit behavior").CountAsync()).ShouldBe(0);
      await AssertComposerLayoutAsync(page);
      await AssertAtPickerWithNoTypesAsync(page);
      await AssertSendMutedThenSolidAsync(page, inputLocator, "What is on this page?");
      await page.Locator(".sc-ai-input__send").ClickAsync();
      ILocator answerLocator = page.Locator(".sc-ai-root").GetByText("page_context:").Nth(1);
      await answerLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      string text = await page.Locator(".sc-ai-root").InnerTextAsync();
      text.ShouldContain("page_context:");
      text.ShouldContain("path");
      text.ShouldNotContain("\\u0022");
      LocatorBoundingBoxResult? titleLocatorBoundingBoxResult = await page.Locator(".twe-agent-ask__title").BoundingBoxAsync();
      LocatorBoundingBoxResult? chatLocatorBoundingBoxResult = await page.Locator(".sc-ai-chat-page").BoundingBoxAsync();
      titleLocatorBoundingBoxResult.ShouldNotBeNull();
      chatLocatorBoundingBoxResult.ShouldNotBeNull();
      titleLocatorBoundingBoxResult.Y.ShouldBeGreaterThanOrEqualTo(0);
      (chatLocatorBoundingBoxResult.Y + chatLocatorBoundingBoxResult.Height).ShouldBeLessThanOrEqualTo(page.ViewportSize!.Height);
      await page.Locator("[data-qa=AskCopy]").WaitForAsync();
      await AssertIconButtonAsync(page, "AskCopy", "Copy");
      await AssertIconButtonAsync(page, "AskCopyConversation", "Copy conversation");
#if postgres
      await page.Locator("[data-qa=AskThumbsUp]").WaitForAsync();
      await page.Locator("[data-qa=AskThumbsDown]").WaitForAsync();
      await AssertIconButtonAsync(page, "AskThumbsUp", "Thumbs up");
      await AssertIconButtonAsync(page, "AskThumbsDown", "Thumbs down");
      await page.Locator("[data-qa=AskSupport]").WaitForAsync();
#else
      await Assertions.Expect(page.Locator("[data-qa=AskThumbsUp], [data-qa=AskThumbsDown], [data-qa=AskSupport]")).ToHaveCountAsync(0);
#endif
      await AssertCopyWritesTheLastAnswerAsync(page);
      await AssertCopyConversationWritesBothTurnsAsync(page);
      await AssertReferenceInsertReplacesTypedAtAsync(page);

      await ModeShouldBeAsync(page, "AskBeforeEditing");
      await page.Locator("[data-qa=AskEditMode]").ClickAsync();
      ILocator autoEditLocator = page.Locator("[data-qa=AskAutomaticallyEdit]");
      await autoEditLocator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
      (await page.Locator("[data-qa=AskBeforeEditing]").EvaluateAsync<bool>("item => item.checked")).ShouldBeTrue();
      (await autoEditLocator.EvaluateAsync<bool>("item => item.checked")).ShouldBeFalse();
      await ShowCopyTooltipMustKeepMenuOpenAsync(page, "AskAutomaticallyEdit");
      await page.Locator("[data-qa=AgentAsk]").ScreenshotAsync(new LocatorScreenshotOptions
      {
        Path = ScreenshotPath("ask-edit-mode-menu.png"),
      });
      await autoEditLocator.ClickAsync();
      await ModeShouldBeAsync(page, "AutomaticallyEdit");
      await autoEditLocator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 10_000 });
      await page.Locator("[data-qa=AgentAsk][data-built-mode=AutomaticallyEdit]").WaitForAsync(new LocatorWaitForOptions
      {
        Timeout = 30_000,
      });
      await answerLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

      await AssertDockedPanelAsync(page);

      await page.Locator(".sc-ai-root").GetByText("page_context:").Nth(1).WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
      await ModeShouldBeAsync(page, "AskBeforeEditing");
      await AssertEditModeKeyboardAsync(page);
      await page.Locator("[data-qa=AgentAsk]").ScreenshotAsync(new LocatorScreenshotOptions
      {
        Path = ScreenshotPath("ctrl-k-ask-result.png"),
      });
      await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("ctrl-k-ask-result-page.png") });
      await AssertSettingsMenuAsync(page);
    }
    else
    {
      ILocator missingLocator = page.Locator("[data-qa=AgentAskNotAvailable]");
      await missingLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
      (await missingLocator.InnerTextAsync()).ShouldBe(AiChatDefaults.MemberNotAvailable);
      await Assertions.Expect(page.Locator("[data-qa=AgentAskSetupCommand]")).ToHaveCountAsync(0);
      (await page.Locator("[data-qa=AskEditMode]").CountAsync()).ShouldBe(0);
      (await page.Locator("[data-qa=AskSettings]").CountAsync()).ShouldBe(0);
      await AssertIconButtonAsync(page, "AskNewConversation", "New conversation");
      await AssertIconButtonAsync(page, "AskExpand", "Expand");
      await AssertIconButtonAsync(page, "AgentAskClose", "Close");
      (await page.Locator("[data-qa=AskPrivacyNotice]").CountAsync()).ShouldBe(0);
      await page.Locator("[data-qa=AgentAsk]").ScreenshotAsync(new LocatorScreenshotOptions
      {
        Path = ScreenshotPath("ctrl-k-ask-not-configured.png"),
      });
      await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("ctrl-k-ask-not-configured-page.png") });
    }

    string log = string.Join('\n', consoleConcurrentQueue);
    log.ShouldNotContain("PlatformNotSupportedException");
    log.ShouldNotContain("SemaphoreSlim.Wait");
  }
}
