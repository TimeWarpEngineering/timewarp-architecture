#region Purpose
// Browser proof that Admin → AI and Profile share the chat-target editor: Provider, Load models, Model.
#endregion

#region Design
// In-process Web.Server, shared Chromium, a virtual passkey. The first account is Administrator.
// A memory store and no host AI:ApiKey keep the forms editable. AcceptingChatTargetProbe skips
// the provider so a later save would not leave this process. Shots go to test output
// (PlaywrightScreenshot).
#endregion

namespace WebSpaPlaywright_;

internal class ChatTargetEditor_Given_Wasm
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ChatTargetEditor_Given_Wasm>();

  public static async Task Admin_And_Profile_Should_Show_The_Shared_Editor()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(services =>
    {
      services.PostConfigure<AiChatOptions>(options => options.ApiKey = "");
      services.RemoveAll<IProtectedSecretStore>();
      services.AddSingleton<IProtectedSecretStore, MemoryProtectedSecretStore>();
      services.RemoveAll<IChatTargetProbe>();
      services.AddSingleton<IChatTargetProbe, AcceptingChatTargetProbe>();
    });

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();

    await SignInWithNewPasskeyAsync(page, browserContext);
    await page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Admin/AI", new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    await page.Locator("[data-qa=ChatProvider]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    await Assertions.Expect(page.Locator("[data-qa=ChatLoadModels]")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=ChatEndpointInput]")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=ChatModelInput]")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=ChatApiKeyInput]")).ToBeVisibleAsync();
    await page.Locator("[data-qa=ChatTargetSettings]").ScrollIntoViewIfNeededAsync();
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<ChatTargetEditor_Given_Wasm>("admin-ai.png"),
      FullPage = true
    });

    await page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Profile", new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    await page.Locator("[data-qa=UserChatProvider]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    await Assertions.Expect(page.Locator("[data-qa=UserChatLoadModels]")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=UserChatEndpointInput]")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=UserChatModelInput]")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=UserChatApiKeyInput]")).ToBeVisibleAsync();
    await page.Locator("[data-qa=UserChatTargetSettings]").ScrollIntoViewIfNeededAsync();
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<ChatTargetEditor_Given_Wasm>("profile.png"),
      FullPage = true
    });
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
