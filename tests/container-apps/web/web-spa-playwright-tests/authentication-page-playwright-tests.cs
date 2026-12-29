#region Purpose
// Browser proof that sign-in policy is not seeded from configuration: with Microsoft 365 wired by
// Authentication:Entra:ClientId and a GUID home tenant, /Login offers passkey and Microsoft 365,
// /Admin/Setup lists Microsoft 365 offered by default, and /Admin/Authentication shows the home
// tenant as a fixed row and no checklist.
#endregion

#region Design
// In-process Web.Server, shared Chromium, en-US, a virtual passkey. The host gets Entra wiring as
// configuration overrides (ClientId, a GUID TenantId, Instance, CallbackPath); user secrets are
// stripped by WebApplicationHost, so nothing else reaches it. No site settings row exists, so every
// value on the page is a default. /Login is shot before the first account exists: it must show
// CreatePasskey and ContinueWithMicrosoft365. The first passkey account is Administrator, so it
// opens /Admin/Setup and waits for the page to be interactive (This is intended enabled): the
// checklist shows the offered-by-default item (task 615). Clicking that row's sentence goes to
// /Admin/Authentication#setup-offer-microsoft-365. There Microsoft 365 is offered by default, the
// home tenant row carries the configured id and no Remove button, there is no stored accepted
// tenant, and no setup checklist renders. All three pages are shot to test output
// (PlaywrightScreenshot) as review evidence.
#endregion

namespace AuthenticationPagePlaywright_;

internal class AuthenticationPage_Given_Wasm
{
  private const string HomeTenantId = "11111111-2222-3333-4444-555555555555";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AuthenticationPage_Given_Wasm>();

  public static async Task Login_And_AuthenticationPage_Should_Show_Wired_Microsoft365_And_HomeTenant()
  {
    Dictionary<string, string?> configuration = new(WebTestServerApplication.HttpsServiceEndpoints)
    {
      ["Authentication:Entra:Instance"] = "https://login.microsoftonline.com/",
      ["Authentication:Entra:TenantId"] = HomeTenantId,
      ["Authentication:Entra:ClientSecret"] = "synthetic-test-value",
      ["Authentication:Entra:ClientId"] = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
      ["Authentication:Entra:CallbackPath"] = "/signin-oidc",
    };
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(serviceEndpoints: configuration);
    hostGraph.WebTestServerApplication.ShouldNotBeNull();

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
      ColorScheme = ColorScheme.Light,
    });
    IPage page = await browserContext.NewPageAsync();
    await AddVirtualAuthenticatorAsync(page, browserContext);

    await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    await page.Locator(".twe-appbar").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    await page.Locator("[data-qa=HomeSignIn]").ClickAsync();
    await page.WaitForURLAsync("**/Login**", new PageWaitForURLOptions { Timeout = 30_000 });
    ILocator createPasskeyLocator = page.Locator("[data-qa=CreatePasskey]");
    await Assertions.Expect(createPasskeyLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await Assertions.Expect(page.Locator("[data-qa=ContinueWithMicrosoft365]")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AuthenticationPage_Given_Wasm>("login-page.png"),
      FullPage = true,
    });

    await createPasskeyLocator.ClickAsync();
    await page.WaitForURLAsync("**/Settings", new PageWaitForURLOptions { Timeout = 60_000 });
    await page.Locator(".twe-appbar").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

    await PlaywrightPageLoad.GotoAsync(page, "/Admin/Setup");
    ILocator offeredByDefaultLocator = page.Locator("[data-qa=SetupChecklistItem][data-setup-item=microsoft-365-offered-by-default]");
    await Assertions.Expect(offeredByDefaultLocator).ToContainTextAsync(
      "Microsoft 365 sign-in is offered because this app is wired to it",
      new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });
    await page.Locator("[data-qa=SetupChecklistIntended]:not([disabled])").First.WaitForAsync(
      new LocatorWaitForOptions { Timeout = 60_000 });
    await Assertions.Expect(page.Locator("[data-qa=OpenEntraGuide]")).ToBeVisibleAsync();
    await Assertions.Expect(page.GetByText("Save any tenant changes before opening the guide.")).ToHaveCountAsync(0);
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AuthenticationPage_Given_Wasm>("admin-setup.png"),
      FullPage = true,
    });

    await OpenGuideAsync(page);
    await PlaywrightPageLoad.GotoAsync(page, "/Admin/Setup");
    await offeredByDefaultLocator.Locator("a").ClickAsync();
    await page.WaitForURLAsync("**/Admin/Authentication#setup-offer-microsoft-365", new PageWaitForURLOptions { Timeout = 30_000 });
    ILocator homeTenantLocator = page.Locator("[data-qa=HomeTenant]");
    await Assertions.Expect(homeTenantLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    (await homeTenantLocator.GetAttributeAsync("data-tenant-id")).ShouldBe(HomeTenantId);
    await Assertions.Expect(homeTenantLocator.Locator("[data-qa=AcceptedTenantRemove]")).ToHaveCountAsync(0);
    await Assertions.Expect(page.Locator("[data-qa=AcceptedTenant]")).ToHaveCountAsync(0);
    await Assertions.Expect(page.Locator("[data-qa=AuthenticationSettings]").First)
      .ToHaveAttributeAsync("data-entra-sign-in-enabled", "true");
    await page.Locator("[data-qa=AuthenticationSave]:not([disabled])").WaitForAsync(
      new LocatorWaitForOptions { Timeout = 60_000 });
    await Assertions.Expect(page.Locator("#setup-offer-microsoft-365")).ToHaveCountAsync(1);
    await Assertions.Expect(page.Locator("[data-qa=SetupChecklist]")).ToHaveCountAsync(0);
    await Assertions.Expect(page.Locator("[data-setup-item]")).ToHaveCountAsync(0);
    await page.EvaluateAsync("() => window.sameDocument = true");
    await OpenGuideAsync(page);
    await AssertShellAsync(page);
    await page.Locator(".twe-nav-column a[href='/admin/directory-sync']").ClickAsync();
    await Assertions.Expect(page.Locator(".twe-page__body")).ToContainTextAsync("No runs yet");
    await AssertShellAsync(page);
    await page.RouteAsync("**/api/admin/directory-sync/preview", route => route.FulfillAsync(new()
    {
      ContentType = "application/json",
      Body = """
        {"directoryData":{"token":"form","consentUri":"https://portal.azure.com/","revision":"preview","history":[],
         "rows":[{"key":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","directoryChange":"Lock","name":"<em>Mira</em>",
         "email":"mira@example.test","details":"Sales","changes":[],"reason":"Missing from directory","selected":true}]}}
        """
    }));
    await page.Locator(".twe-page__body fluent-button").Filter(new() { HasText = "Read people" }).ClickAsync();
    await Assertions.Expect(page.Locator(".twe-page__body")).ToContainTextAsync("To be locked · 1");
    await Assertions.Expect(page.Locator(".twe-page__body")).ToContainTextAsync("<em>Mira</em>");
    await Assertions.Expect(page.Locator(".twe-page__body article em")).ToHaveCountAsync(0);
    await page.UnrouteAsync("**/api/admin/directory-sync/preview");
    await page.Locator(".twe-nav-column a[href='/admin/microsoft-365']").ClickAsync();
    await Assertions.Expect(page.Locator(".twe-page__body")).ToContainTextAsync("Provisioning client missing or disabled");
    await AssertShellAsync(page);
    await page.Locator(".twe-nav-column a[href='/Admin/Authentication']").ClickAsync();
    await page.Locator("[data-qa=OpenDirectorySync]").ClickAsync();
    await Assertions.Expect(page.Locator(".twe-page__body")).ToContainTextAsync("No runs yet");
    await AssertShellAsync(page);
    await page.Locator(".twe-nav-column a[href='/Admin/Authentication']").ClickAsync();
    await Assertions.Expect(homeTenantLocator).ToBeVisibleAsync();
    await page.SetViewportSizeAsync(1280, 1500);
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AuthenticationPage_Given_Wasm>("authentication-page.png"),
      FullPage = true,
    });
    await page.Locator("#setup-offer-microsoft-365 label").ClickAsync();
    await Assertions.Expect(homeTenantLocator).ToHaveCountAsync(0);
    await Assertions.Expect(page.GetByText("Unsaved changes", new() { Exact = true })).ToBeVisibleAsync();
    await page.Locator("#setup-offer-microsoft-365 label").ClickAsync();
    await Assertions.Expect(homeTenantLocator).ToBeVisibleAsync();
  }

  private static async Task AssertShellAsync(IPage page)
  {
    await Assertions.Expect(page.Locator(".twe-appbar")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator(".twe-nav-column")).ToBeVisibleAsync();
    (await page.EvaluateAsync<bool>("() => window.sameDocument === true")).ShouldBeTrue();
  }

  private static async Task OpenGuideAsync(IPage page)
  {
    await page.Locator("[data-qa=OpenEntraGuide]").ClickAsync();
    await page.WaitForURLAsync("**/admin/entra-provisioning?guide=start");
    await Assertions.Expect(page.Locator(".twe-nav-column a[href='/admin/entra-provisioning?guide=start']")).ToHaveAttributeAsync("aria-current", "page");
    await Assertions.Expect(page.Locator(".twe-page__body")).ToContainTextAsync("Provisioning client missing or disabled");
    await Assertions.Expect(page.Locator(".twe-page__body")).ToContainTextAsync(HomeTenantId);
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<AuthenticationPage_Given_Wasm>("admin-entra-provisioning.png"),
      FullPage = true,
    });
  }

  private static async Task AddVirtualAuthenticatorAsync(IPage page, IBrowserContext browserContext)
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
  }
}
