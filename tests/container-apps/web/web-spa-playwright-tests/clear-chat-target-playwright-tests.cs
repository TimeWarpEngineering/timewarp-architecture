#region Purpose
// Browser proof that Clear key asks, Cancel and Escape leave the stored key, Enter does not
// confirm, and the dialog's Clear key removes it. The design-system sample asks the same way.
// A host key shows the saved policy as having no effect.
#endregion

#region Design
// Same host shape as the design-system drawer: in-process Web.Server, shared Chromium, en-US,
// a virtual passkey. The first account is Administrator, which can open Admin → AI. The default
// host has no durable secret store, so the clear-key case registers a memory store and clears
// any host AI:ApiKey, and AcceptingChatTargetProbe so the save skips the provider. The page
// saves a key, then the real FluentUI dialog runs. Developer is granted after that so
// /DesignSystem can open the sample confirmation.
// HostKey_Should_Show_The_Policy_As_Having_No_Effect sets the host triplet and a memory store, so
// Profile renders the personal form. The select is absent. The saved policy, host endpoint, and
// host model are shown. With no personal key stored, Profile says "No key stored." and not "Your
// key is saved". Shots of Admin → AI, Profile, and Ask go to test output
// (PlaywrightScreenshot).
#endregion

namespace ClearChatTargetPlaywright_;

internal class ClearChatTarget_Given_Wasm
{
  private const string Secret = "xai-playwright-3799";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ClearChatTarget_Given_Wasm>();

  public static async Task ClearKey_Should_Ask_And_LeaveTheKey_Until_Confirmed()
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
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();

    await SignInWithNewPasskeyAsync(page, browserContext);
    await page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Admin/AI", new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });

    ILocator inputLocator = page.Locator("[data-qa=ChatApiKeyInput]");
    try
    {
      await inputLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    }
    catch (TimeoutException timeoutException)
    {
      string text = await page.Locator("body").InnerTextAsync();
      throw new TimeoutException($"Admin AI key field was not shown at {page.Url}. Page:\n{text}", timeoutException);
    }

    await Assertions.Expect(page.Locator("[data-qa=AiByokMode]")).ToBeVisibleAsync();
    await PlaywrightPageLoad.GotoAsync(page, "/Admin/Authentication");
    await Assertions.Expect(page.Locator("[data-qa=AuthenticationSave]")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=AiByokModeSettings]")).ToHaveCountAsync(0);
    await page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Admin/AI", new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    await inputLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });

    await inputLocator.Locator("input").FillAsync(Secret);
    await page.Locator("[data-qa=ChatApiKeySave]").ClickAsync();
    ILocator statusLocator = page.Locator("[data-qa=ChatTargetStatus]");
    await Assertions.Expect(statusLocator).ToContainTextAsync("3799", new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });

    await page.Locator("[data-qa=ChatApiKeyClear]").ClickAsync();
    ILocator dialogLocator = page.Locator("fluent-dialog");
    await Assertions.Expect(dialogLocator.GetByText("Clear the site chat target?")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await Assertions.Expect(dialogLocator.GetByText("Ask stops working until a new key is saved.")).ToBeVisibleAsync();

    await page.Keyboard.PressAsync("Enter");
    await page.WaitForTimeoutAsync(800);
    await Assertions.Expect(dialogLocator.GetByText("Clear the site chat target?")).ToBeVisibleAsync();
    await Assertions.Expect(statusLocator).ToContainTextAsync("3799");

    await dialogLocator.GetByText("Cancel", new LocatorGetByTextOptions { Exact = true }).ClickAsync();
    await Assertions.Expect(dialogLocator).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 10_000 });
    await Assertions.Expect(statusLocator).ToContainTextAsync("3799");

    await page.Locator("[data-qa=ChatApiKeyClear]").ClickAsync();
    await Assertions.Expect(dialogLocator.GetByText("Clear the site chat target?")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await page.Keyboard.PressAsync("Escape");
    await Assertions.Expect(dialogLocator).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 10_000 });
    await Assertions.Expect(statusLocator).ToContainTextAsync("3799");

    await page.Locator("[data-qa=ChatApiKeyClear]").ClickAsync();
    await Assertions.Expect(dialogLocator.GetByText("Clear the site chat target?")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await dialogLocator.GetByText("Clear key", new LocatorGetByTextOptions { Exact = true }).ClickAsync();
    await Assertions.Expect(dialogLocator).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 10_000 });
    await Assertions.Expect(statusLocator).ToContainTextAsync("No key stored.", new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });
    await Assertions.Expect(page.Locator("[data-qa=ChatApiKeyClear]")).ToHaveCountAsync(0);
    await Assertions.Expect(page.Locator("[data-qa=MessageBars]")).ToContainTextAsync("Chat target cleared.");

    await GrantDeveloperAsync(hostGraph);
    await page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/DesignSystem/confirmations", new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    ILocator sampleLocator = page.Locator("[data-qa=ConfirmSample]");
    await sampleLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    await sampleLocator.ClickAsync();
    await Assertions.Expect(dialogLocator.GetByText("Confirm this sample?")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await page.Keyboard.PressAsync("Escape");
    await Assertions.Expect(dialogLocator).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 10_000 });
    await Assertions.Expect(page.GetByText("Sample confirmed.")).ToHaveCountAsync(0);

    await sampleLocator.ClickAsync();
    await Assertions.Expect(dialogLocator.GetByText("Confirm this sample?")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await dialogLocator.GetByText("Confirm", new LocatorGetByTextOptions { Exact = true }).ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=MessageBars]")).ToContainTextAsync(
      "Sample confirmed.",
      new LocatorAssertionsToContainTextOptions { Timeout = 10_000 });
  }

  public static async Task HostKey_Should_Show_The_Policy_As_Having_No_Effect()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(serviceCollection =>
    {
      serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions =>
      {
        aiChatOptions.ApiKey = "playwright-host-key";
        aiChatOptions.Endpoint = "https://llm.example.test/v1";
        aiChatOptions.Model = "example-host-model";
      });
      serviceCollection.RemoveAll<IProtectedSecretStore>();
      serviceCollection.AddSingleton<IProtectedSecretStore, MemoryProtectedSecretStore>();
    });
    hostGraph.WebTestServerApplication.ShouldNotBeNull();

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();
    await SignInWithNewPasskeyAsync(page, browserContext);
    await page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Admin/AI", new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    await page.Locator(".twe-appbar").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    await Assertions.Expect(page.Locator("[data-qa=ChatTargetManagedByHost]")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 120_000 });
    await Assertions.Expect(page.Locator("[data-qa=ChatTargetHostEndpoint]")).ToContainTextAsync(
      "https://llm.example.test/v1");
    await Assertions.Expect(page.Locator("[data-qa=ChatTargetHostModel]")).ToContainTextAsync(
      "example-host-model");
    await Assertions.Expect(page.Locator("[data-qa=AiByokMode]")).ToHaveCountAsync(0);
    await Assertions.Expect(page.Locator("[data-qa=AiByokModeReadOnly]")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=AiByokModeHostReason]")).ToContainTextAsync(
      "this policy has no effect");
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = WebSpaPlaywright_.PlaywrightScreenshot.PathFor<ClearChatTarget_Given_Wasm>("admin-ai.png"),
      FullPage = true
    });

    await page.Locator("[data-qa=AskAiButton]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=AgentAskHostTarget]")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 120_000 });
    await Assertions.Expect(page.Locator("[data-qa=AgentAskHostTarget]")).ToContainTextAsync(
      "https://llm.example.test/v1");
    await Assertions.Expect(page.Locator("[data-qa=AgentAskHostTarget]")).ToContainTextAsync(
      "example-host-model");
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = WebSpaPlaywright_.PlaywrightScreenshot.PathFor<ClearChatTarget_Given_Wasm>("agent-ask.png"),
      FullPage = true
    });
    await page.Locator("[data-qa=AgentAskClose]").ClickAsync();

    await page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Profile", new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    await page.Locator(".twe-appbar").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    await Assertions.Expect(page.Locator("[data-qa=UserChatTargetHost]")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 120_000 });
    await Assertions.Expect(page.Locator("[data-qa=UserChatTargetHost]")).ToContainTextAsync(
      "https://llm.example.test/v1");
    await Assertions.Expect(page.Locator("[data-qa=UserChatTargetHost]")).ToContainTextAsync(
      "example-host-model");
    await Assertions.Expect(page.Locator("[data-qa=UserChatTargetStatus]")).ToContainTextAsync(
      "No key stored.");
    await Assertions.Expect(page.Locator("[data-qa=UserChatTargetHost]")).Not.ToContainTextAsync(
      "Your key is saved");
    await page.Locator("[data-qa=UserChatTargetHost]").ScrollIntoViewIfNeededAsync();
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = WebSpaPlaywright_.PlaywrightScreenshot.PathFor<ClearChatTarget_Given_Wasm>("profile-page.png"),
      FullPage = true
    });
  }

  private static async Task GrantDeveloperAsync(HostGraph hostGraph)
  {
    await using AsyncServiceScope asyncServiceScope = hostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IReadOnlyList<Principal> all = await principalStore.ListPrincipalsAsync();
    Principal? administratorPrincipal = null;
    foreach (Principal principal in all)
    {
      IReadOnlyList<RoleId> current = await principalRoleStore.GetRoleIdsAsync(principal.Id);
      if (!current.Contains(RoleIds.AdministratorRoleId))
      {
        continue;
      }

      administratorPrincipal = principal;
      if (!current.Contains(RoleIds.DeveloperRoleId))
      {
        await principalRoleStore.SetRoleIdsAsync(principal.Id, [.. current, RoleIds.DeveloperRoleId]);
      }

      break;
    }

    administratorPrincipal.ShouldNotBeNull("the first passkey account claims Administrator");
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
