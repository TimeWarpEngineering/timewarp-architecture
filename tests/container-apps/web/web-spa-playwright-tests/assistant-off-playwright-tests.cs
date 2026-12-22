#region Purpose
// Browser proof of task 635: the assistant Setup row, "This is intended" turning Ask off, Admin → AI
// turning it back on, and the member vs admin not-configured message in the Ask panel.
#endregion

#region Design
// In-process Web.Server, shared Chromium, virtual passkeys. No host AI:ApiKey and no fake upstream,
// so the assistant has no chat target. The first account is Administrator; a second browser
// context signs up a second account, which is a member. Shots go to test output
// (PlaywrightScreenshot) and are copied to the task's evidence folder: the Setup row, the admin Ask
// panel, the shell with Ask gone, Admin → AI with the switch off, and the member Ask panel.
#endregion

namespace WebSpaPlaywright_;

internal class AssistantOff_Given_Wasm
{
  private const string AssistantRowSelector = "[data-qa=SetupChecklistItem][data-setup-item=assistant-no-chat-target]";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AssistantOff_Given_Wasm>();

  public static async Task Admin_Should_Turn_Ask_Off_From_Setup_And_Back_On_From_Admin_Ai()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(
      serviceCollection => serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions =>
      {
        aiChatOptions.ApiKey = "";
        aiChatOptions.UseFakeUpstream = false;
      }));

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext adminBrowserContext = await NewContextAsync(browser);
    IPage adminPage = await adminBrowserContext.NewPageAsync();
    await SignInWithNewPasskeyAsync(adminPage, adminBrowserContext);

    await OpenAsync(adminPage, "/Admin/Setup", "[data-qa=SetupChecklist]");
    ILocator assistantRowLocator = adminPage.Locator(AssistantRowSelector);
    await Assertions.Expect(assistantRowLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await Assertions.Expect(assistantRowLocator).ToContainTextAsync("The Ask assistant isn't set up");
    await adminPage.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AssistantOff_Given_Wasm>("admin-setup.png"),
      FullPage = true
    });

    await adminPage.Locator("[data-qa=AskAiButton]").ClickAsync();
    await Assertions.Expect(adminPage.Locator("[data-qa=AgentAskOpenAdminAi]")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await Assertions.Expect(adminPage.Locator("[data-qa=AgentAskSetupCommand]")).ToBeVisibleAsync();
    await adminPage.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AssistantOff_Given_Wasm>("agent-ask-admin.png")
    });

    await assistantRowLocator.Locator("[data-qa=SetupChecklistIntended]").ClickAsync();
    await Assertions.Expect(assistantRowLocator).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 30_000 });
    await Assertions.Expect(adminPage.Locator("[data-qa=AskAiButton]")).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 30_000 });
    await Assertions.Expect(adminPage.Locator("[data-qa=AgentAsk]")).ToHaveCountAsync(0);
    await adminPage.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AssistantOff_Given_Wasm>("time-warp-page-assistant-off.png")
    });

    await OpenAsync(adminPage, "/Admin/AI", "[data-qa=AssistantEnabledSettings]");
    ILocator settingsLocator = adminPage.Locator("[data-qa=AssistantEnabledSettings]");
    await Assertions.Expect(settingsLocator).ToHaveAttributeAsync("data-assistant-enabled", "false");
    await Assertions.Expect(adminPage.Locator("[data-qa=AssistantEnabledStatus]")).ToHaveTextAsync("Off. Nobody sees Ask on this site.");
    await Assertions.Expect(adminPage.Locator("[data-qa=AskAiButton]")).ToHaveCountAsync(0);
    await adminPage.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AssistantOff_Given_Wasm>("admin-ai.png"),
      FullPage = true
    });

    await adminPage.Locator("[data-qa=AssistantEnabledToggle]").ClickAsync();
    await Assertions.Expect(settingsLocator).ToHaveAttributeAsync("data-assistant-enabled", "true", new LocatorAssertionsToHaveAttributeOptions { Timeout = 30_000 });
    await Assertions.Expect(adminPage.Locator("[data-qa=AskAiButton]")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

    await OpenAsync(adminPage, "/Admin/Setup", "[data-qa=SetupChecklist]");
    await Assertions.Expect(adminPage.Locator(AssistantRowSelector)).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

    await using IBrowserContext memberBrowserContext = await NewContextAsync(browser);
    IPage memberPage = await memberBrowserContext.NewPageAsync();
    await SignInWithNewPasskeyAsync(memberPage, memberBrowserContext);
    await memberPage.Locator("[data-qa=AskAiButton]").ClickAsync();
    await Assertions.Expect(memberPage.Locator("[data-qa=AgentAskNotAvailable]")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await Assertions.Expect(memberPage.Locator("[data-qa=AgentAskSetupCommand]")).ToHaveCountAsync(0);
    await Assertions.Expect(memberPage.Locator("[data-qa=AgentAskOpenAdminAi]")).ToHaveCountAsync(0);
    await Assertions.Expect(memberPage.Locator("[data-qa=AgentAsk]")).Not.ToContainTextAsync("user-secrets");
    await memberPage.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AssistantOff_Given_Wasm>("agent-ask-member.png")
    });
  }

  private static Task<IBrowserContext> NewContextAsync(IBrowser browser) =>
    browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });

  private static async Task OpenAsync(IPage page, string path, string readySelector)
  {
    await page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + path, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    await page.Locator(readySelector).WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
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
