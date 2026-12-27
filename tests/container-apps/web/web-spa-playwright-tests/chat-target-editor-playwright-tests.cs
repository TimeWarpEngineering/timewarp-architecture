#region Purpose
// Browser proof that Admin → AI and Profile share the chat-target editor: Provider, Load models,
// Model, and the API key eye toggle.
#endregion

#region Design
// In-process Web.Server, shared Chromium, a virtual passkey. The first account is Administrator.
// A memory store and no host AI:ApiKey keep the forms editable. AcceptingChatTargetProbe skips
// the provider so a later save would not leave this process. Shots go to test output
// (PlaywrightScreenshot). The eye check types a fake key into the shadow input, reads that
// input's type property (what the browser masks), clicks the toggle, and reads it again; each
// page is shot masked and shown, then masked again.
#endregion

namespace WebSpaPlaywright_;

internal class ChatTargetEditor_Given_Wasm
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ChatTargetEditor_Given_Wasm>();

  public static async Task Admin_And_Profile_Should_Show_The_Shared_Editor()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(serviceCollection =>
    {
      serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions => aiChatOptions.ApiKey = "");
      serviceCollection.RemoveAll<IProtectedSecretStore>();
      serviceCollection.AddSingleton<IProtectedSecretStore, MemoryProtectedSecretStore>();
      serviceCollection.RemoveAll<IChatTargetProbe>();
      serviceCollection.AddSingleton<IChatTargetProbe, AcceptingChatTargetProbe>();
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
    await ToggleApiKeyAsync(page, "Chat", "admin-ai");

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
    await ToggleApiKeyAsync(page, "UserChat", "profile");
  }

  private static async Task ToggleApiKeyAsync(IPage page, string qaPrefix, string shotName)
  {
    ILocator inputLocator = page.Locator($"[data-qa={qaPrefix}ApiKeyInput]").Locator("input");
    ILocator toggleLocator = page.Locator($"[data-qa={qaPrefix}ApiKeyToggle]");
    await inputLocator.FillAsync("xai-demo-key-610-not-real");
    await Assertions.Expect(inputLocator).ToHaveJSPropertyAsync("type", "password");
    await Assertions.Expect(toggleLocator).ToHaveAttributeAsync("aria-label", "Show API key");
    await Assertions.Expect(toggleLocator).ToHaveAttributeAsync("aria-pressed", "false");
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<ChatTargetEditor_Given_Wasm>(shotName + ".png"),
      FullPage = true
    });

    await toggleLocator.ClickAsync();

    await Assertions.Expect(inputLocator).ToHaveJSPropertyAsync("type", "text");
    await Assertions.Expect(toggleLocator).ToHaveAttributeAsync("aria-label", "Hide API key");
    await Assertions.Expect(toggleLocator).ToHaveAttributeAsync("aria-pressed", "true");
    await Assertions.Expect(inputLocator).ToHaveValueAsync("xai-demo-key-610-not-real");
    await VerifyMaskAsync(page, qaPrefix);
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<ChatTargetEditor_Given_Wasm>(shotName + "-key-shown.png"),
      FullPage = true
    });

    await toggleLocator.ClickAsync();

    await Assertions.Expect(inputLocator).ToHaveJSPropertyAsync("type", "password");
    await VerifyMaskAsync(page, qaPrefix);
  }

  private static async Task VerifyMaskAsync(IPage page, string qaPrefix)
  {
    bool masked = await page.EvaluateAsync<bool>(
      """
      async selector => {
        const screenshot = await import('/js/features/screenshot.js');
        const result = await screenshot.capture(selector, 1000000);
        if (result.error) throw new Error(result.error);
        const bytes = await screenshot.takeBytes(result.token);
        const image = await createImageBitmap(new Blob([bytes], {type: 'image/png'}));
        const canvas = new OffscreenCanvas(image.width, image.height);
        const context = canvas.getContext('2d');
        context.drawImage(image, 0, 0);
        const pixels = context.getImageData(4, 4, image.width - 8, image.height - 8).data;
        return image.width > 40 && image.height > 12 &&
          pixels.every((value, index) => value === (index % 4 === 3 ? 255 : 96));
      }
      """, $"[data-qa={qaPrefix}ApiKeyInput]");
    masked.ShouldBeTrue();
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
