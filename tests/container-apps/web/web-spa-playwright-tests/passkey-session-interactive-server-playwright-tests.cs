#region Purpose
// Browser proof for passkey ceremonies under InteractiveServer: Create account and Sign in leave
// the browser holding the identity-session cookie, and Sign in with an empty virtual
// authenticator shows the plain-language "no passkey on this device" warning bar on /Login.
#endregion

#region Design
// The host is forced to InteractiveServer with prerender off, which is what a clean browser gets on
// a deployment before WASM is cached (InteractiveAuto's first visit). Prerender off means the Login
// buttons only exist once the circuit is up, so a click always reaches the action handler.
// A Chrome DevTools virtual authenticator answers both WebAuthn ceremonies. The old code completed
// the ceremony on web-server's own HttpClient (the self-call), so Set-Cookie never reached the
// browser: the cookie assertion is the regression check. The fresh GotoAsync of /Settings is the
// "signed in on the next request" check: an anonymous load redirects to /Login.
// Sign-in reuses the account the first ceremony made: the resident credential stays in the virtual
// authenticator, and the context's cookies are cleared before Sign in so only that ceremony can
// issue the session.
// Authentication:UseMock is turned off for this host (the project appsettings turn it on): with it
// on, the circuit's auth state is the fixed mock principal, which the server permission store does
// not know, so /Settings renders 403 whatever the cookie says.
// Both tests need the same forced InteractiveServer host and neither depends on a fresh one (no
// Administrator claim, no list counts), so the class boots it once in SetupOnce and disposes it in
// CleanUpOnce (C-create per class). Each test still gets its own browser context, and with it its
// own virtual authenticator, from the suite's shared browser (PlaywrightBrowserSession).
// CreateInteractiveServerHostAsync: The endpoints dictionary is the host's last configuration source. UseMock off so the circuit runs the real identity-session auth state provider, not the fixed mock principal.
#endregion

namespace PasskeySessionInteractiveServerPlaywright_;

internal class PasskeySession_Given_InteractiveServer
{
  private const string SessionCookieName = ".timewarp.identity.session";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PasskeySession_Given_InteractiveServer>();

  private static HostGraph? HostGraph;

  public static async Task SetupOnce() => HostGraph = await CreateInteractiveServerHostAsync();

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task CreateAccount_Should_SignInTheBrowser()
  {
    await using Session session = await Session.StartAsync();

    await session.CreateAccountAsync();

    await session.AssertSignedInAsync("create-account");
  }

  public static async Task SignIn_Should_SignInTheBrowser()
  {
    await using Session session = await Session.StartAsync();

    await session.CreateAccountAsync();
    await session.BrowserContext.ClearCookiesAsync();

    await session.GoToLoginAsync();
    await session.Page.Locator("[data-qa=ContinueWithPasskey]").ClickAsync();
    await session.Page.WaitForURLAsync(url => !url.Contains("/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions
    {
      Timeout = 60_000,
    });

    await session.AssertSignedInAsync("sign-in");
  }

  public static async Task SignIn_Given_VirtualAuthenticatorWithNoCredential_Should_ShowNoPasskeyMessageOnLogin()
  {
    await using Session session = await Session.StartAsync();

    await session.GoToLoginAsync();
    await session.Page.Locator("[data-qa=ContinueWithPasskey]").ClickAsync();

    ILocator messageBarsLocator = session.Page.Locator("[data-qa=MessageBars]");
    await messageBarsLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });

    await session.Page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<PasskeySession_Given_InteractiveServer>("login-no-passkey.png"),
    });

    new Uri(session.Page.Url).AbsolutePath.ShouldBe("/Login");
    string barText = await messageBarsLocator.InnerTextAsync();
    barText.ShouldContain(PasskeyCeremonyFailureReporting.NoPasskeyOnDeviceTitle);
    barText.ShouldContain(PasskeyCeremonyFailureReporting.NoPasskeyOnDeviceBody);
    barText.ShouldNotContain("w3.org/TR/webauthn");
    barText.ShouldNotContain("The operation either timed out");
    barText.ShouldNotContain("undefined", Case.Insensitive);

    string? intent = await messageBarsLocator.Locator("fluent-message-bar").First.GetAttributeAsync("intent");
    intent.ShouldBe("warning");
    session.AssertNoUnhandledComponentError();
  }

  private static Task<HostGraph> CreateInteractiveServerHostAsync() =>
    HostGraphFactory.CreateWebAsync(
      serviceCollection =>
        serviceCollection.AddSingleton<IOptions<BlazorSettings>>(Options.Create(new BlazorSettings
        {
          RenderMode = RenderMode.InteractiveServer,
          Prerender = false,
        })),
      new Dictionary<string, string?>(WebTestServerApplication.HttpsServiceEndpoints)
      {
        ["Authentication:UseMock"] = "false",
      });

  private sealed class Session : IAsyncDisposable
  {
    private readonly ConcurrentQueue<string> ConsoleConcurrentQueue = new();

    private Session(IBrowserContext browserContext, IPage page)
    {
      BrowserContext = browserContext;
      Page = page;
    }

    public IBrowserContext BrowserContext { get; }

    public IPage Page { get; }

    public static async Task<Session> StartAsync()
    {
      IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
      IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
      {
        IgnoreHTTPSErrors = true,
        Locale = "en-US",
      });
      IPage page = await browserContext.NewPageAsync();
      Session session = new(browserContext, page);
      page.Console += (_, consoleMessage) => session.ConsoleConcurrentQueue.Enqueue($"{consoleMessage.Type}: {consoleMessage.Text}");
      page.PageError += (_, error) => session.ConsoleConcurrentQueue.Enqueue(error);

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
      return session;
    }

    public async Task GoToLoginAsync()
    {
      await Page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Login", new PageGotoOptions
      {
        WaitUntil = WaitUntilState.DOMContentLoaded,
        Timeout = 120_000,
      });
      await Page.Locator("[data-qa=CreatePasskey]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    }

    public async Task CreateAccountAsync()
    {
      await GoToLoginAsync();
      await Page.Locator("[data-qa=CreatePasskey]").ClickAsync();
      await Page.WaitForURLAsync("**/Settings", new PageWaitForURLOptions { Timeout = 60_000 });
    }

    public async Task AssertSignedInAsync(string flow)
    {
      IReadOnlyList<BrowserContextCookiesResult> cookies = await BrowserContext.CookiesAsync();
      cookies.Select(browserContextCookiesResult => browserContextCookiesResult.Name).ShouldContain(
        SessionCookieName,
        $"{flow}: the browser has no {SessionCookieName} cookie. Console: {string.Join(" | ", ConsoleConcurrentQueue)}");

      await Page.GotoAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/Settings", new PageGotoOptions
      {
        WaitUntil = WaitUntilState.DOMContentLoaded,
        Timeout = 120_000,
      });
      ILocator settledLocator = Page.Locator("[data-qa=SignedInAccount], [data-qa=ContinueWithPasskey]").First;
      try
      {
        await settledLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      }
      finally
      {
        await Page.ScreenshotAsync(new PageScreenshotOptions
        {
          Path = PlaywrightScreenshot.PathFor<PasskeySession_Given_InteractiveServer>($"{flow}-settings.png"),
        });
      }

      new Uri(Page.Url).AbsolutePath.ShouldBe("/Settings", $"{flow}: /Settings did not load signed in");
      AssertNoUnhandledComponentError();
    }

    public void AssertNoUnhandledComponentError()
    {
      string log = string.Join('\n', ConsoleConcurrentQueue);
      log.ShouldNotContain("Unhandled exception rendering component");
    }

    public ValueTask DisposeAsync() => BrowserContext.DisposeAsync();
  }
}
