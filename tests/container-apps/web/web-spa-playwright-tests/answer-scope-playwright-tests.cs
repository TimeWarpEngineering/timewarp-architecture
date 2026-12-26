#region Purpose
// Browser proof of the Admin → AI Answer scope card (task 620): the default text shows when
// nothing is stored, a saved text survives a reload, and Reset to default brings the default back.
#endregion

#region Design
// In-process Web.Server, shared Chromium, a virtual passkey. The first account is Administrator.
// No provider is called: the card only saves site settings. The scope text box is the shared
// TextArea (fluent-textarea), so the test fills the textarea inside it. Shots go to test output
// (PlaywrightScreenshot): the whole page with the default, and the card after a custom save.
#endregion

namespace WebSpaPlaywright_;

internal class AnswerScope_Given_Wasm
{
  private const string CustomText = "Only help with the counter and the feedback pages of this app.";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AnswerScope_Given_Wasm>();

  public static async Task Admin_Should_See_The_Default_Save_Own_Text_And_Reset()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(
      serviceCollection => serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions => aiChatOptions.ApiKey = ""));

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();

    await SignInWithNewPasskeyAsync(page, browserContext);
    await OpenAiPageAsync(page);

    ILocator cardLocator = page.Locator("[data-qa=AnswerScopeSettings]");
    ILocator textLocator = page.Locator("[data-qa=ScopeInstructions]").Locator("textarea");
    await Assertions.Expect(cardLocator).ToHaveAttributeAsync("data-scope-mode", "InstructionsOnly");
    await Assertions.Expect(textLocator).ToHaveValueAsync(AssistantScopeDefaults.Instructions);
    await Assertions.Expect(page.Locator("[data-qa=ScopeInstructionsSource]")).ToHaveTextAsync("Showing the built-in default.");
    await cardLocator.ScrollIntoViewIfNeededAsync();
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AnswerScope_Given_Wasm>("admin-ai.png"),
      FullPage = true
    });

    await textLocator.FillAsync(CustomText);
    await page.Locator("[data-qa=ScopeInstructionsSave]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=ScopeInstructionsSource]")).ToHaveTextAsync("Showing this site's own text.");

    await OpenAiPageAsync(page);
    await Assertions.Expect(textLocator).ToHaveValueAsync(CustomText);
    await Assertions.Expect(page.Locator("[data-qa=ScopeInstructionsSource]")).ToHaveTextAsync("Showing this site's own text.");
    await cardLocator.ScrollIntoViewIfNeededAsync();
    await cardLocator.ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AnswerScope_Given_Wasm>("admin-ai-own-text.png")
    });

    await page.Locator("[data-qa=ScopeInstructionsReset]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=ScopeInstructionsSource]")).ToHaveTextAsync("Showing the built-in default.");
    await Assertions.Expect(textLocator).ToHaveValueAsync(AssistantScopeDefaults.Instructions);
  }

  private static async Task OpenAiPageAsync(IPage page)
  {
    await page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Admin/AI", new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    await page.Locator("[data-qa=ScopeInstructions]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
  }

  private static async Task SignInWithNewPasskeyAsync(IPage page, IBrowserContext browserContext)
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
}
