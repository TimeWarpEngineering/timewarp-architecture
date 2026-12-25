#region Purpose
// Browser proof: in dark mode every shell surface and page is dark, and the top-bar
// theme button switches Fluent's mode, remembers it, and switches back to the unchanged light shell.
// A first visit on a dark OS paints dark before Blazor starts, and a stored light mode
// on a dark OS stays light.
#endregion

#region Design
// One in-process host with prerender on and InteractiveWebAssembly and the fake chat upstream,
// the same graph the shell-nav and Ask suites use.
// Fluent marks dark mode with body[data-theme="dark"], and tokens.css keys its dark overrides on
// that attribute. On first load BrandThemeScript sets it from the stored mode, else the OS
// preference, and Fluent keeps that answer. The walk test stores mode dark (what the theme button leaves) in an init
// script, signs in with a new passkey, and adds the Developer role so the demo and developer
// pages render. Then it opens every PageRegistry entry and shoots each page to test output
// (PlaywrightScreenshot). The Ask panel is opened from the top bar and shot too. The checks are
// not pixel checks. The body background must be dark and its text light. No visible light-DOM
// box may paint a near-white background (relative luminance over 0.6). A design-system swatch
// ([data-token]) paints its token on purpose and is skipped. Fluent's shadow DOM is Fluent's own
// theme and is not walked.
// Fluent's default sheet paints body itself (colorNeutralBackground1) in both modes, so the
// light check reads the shell's own token surfaces: the app bar is --twe-paper (#ffffff), the
// nav column is --twe-paper-2 (#f5f5f7), and --twe-ink is #1a1d28. The toggle test starts in a
// light context and checks those. The button dispatches ApplicationState.ToggleTheme. A reload
// keeps dark, because Fluent stores the mode, and a second click returns to the same light
// values. With light stored, an OS switch to dark leaves the page light.
// First paint is the page with blazor.web.js aborted, so neither Fluent nor Blazor runs
// and only BrandThemeScript can have set the attribute. A fresh context has empty storage. The OS
// test emulates colorScheme dark, checks the attribute and the dark app bar (--twe-paper, #303030)
// on that page, then loads normally and checks every dark surface once interactive. Storage must
// still hold no mode, and an OS switch to light turns the page light (Fluent's system listener).
// The stored-light test runs the same two loads on a dark OS and expects the light shell both times.
// Focus rings and focused-field borders read --twe-focus-ring. Each page check resolves that
// token and --twe-paper on a probe element and requires the 3:1 non-text contrast of WCAG 1.4.11.
// Task 630: the dark-logo tests bind BrandOptions.LogoSrcDark to icon-512.png (a file under wwwroot)
// and read the src of each brand logo img that paints (a box, and no display:none on it or its
// picture). On a dark OS the first paint (Blazor aborted) shows LogoSrcDark on the app bar and on
// /Login, and the theme button swaps to LogoSrc and back. Signed in as a developer, the
// /DesignSystem/brand card paints LogoSrcDark and names it. With no LogoSrcDark the dark first
// paint shows LogoSrc.
// SettledDarkFailuresAsync: FluentNav items animate their background, so the first read after the attribute flips can land mid-transition. Poll until the page settles or two seconds pass.
#endregion

namespace DarkThemePlaywright_;

internal class DarkTheme_Given_Shell
{
  private const string LightPaper = "rgb(255, 255, 255)";
  private const string LightPaper2 = "rgb(245, 245, 247)";
  private const string LightInk = "#1a1d28";

  private const string BrightSurfacesScript =
    """
    () => {
      const channel = v => v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4);
      const luminance = text => {
        let parts, scale = 255;
        let m = text.match(/^rgba?\(([^)]+)\)$/);
        if (!m) { m = text.match(/^color\(srgb ([^)]+)\)$/); scale = 1; }
        if (!m) return null;
        parts = m[1].split(/[\s,\/]+/).filter(Boolean).map(Number);
        if (parts.length > 3 && parts[3] < 0.5) return null;
        return 0.2126 * channel(parts[0] / scale) + 0.7152 * channel(parts[1] / scale) + 0.0722 * channel(parts[2] / scale);
      };
      const out = [];
      for (const el of document.querySelectorAll('body *')) {
        const box = el.getBoundingClientRect();
        if (box.width < 24 || box.height < 16) continue;
        const style = getComputedStyle(el);
        if (style.visibility === 'hidden' || style.display === 'none') continue;
        if (el.closest('[data-token]')) continue;
        const l = luminance(style.backgroundColor);
        if (l !== null && l > 0.6) {
          out.push(el.tagName.toLowerCase() + [...el.classList].map(c => '.' + c).join('') + ' ' + style.backgroundColor);
          if (out.length >= 20) break;
        }
      }
      return out;
    }
    """;

  private const string FocusRingContrastScript =
    """
    () => {
      const probe = document.createElement('div');
      document.body.appendChild(probe);
      const resolve = token => { probe.style.color = `var(${token})`; return getComputedStyle(probe).color; };
      const channel = v => v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4);
      const luminance = text => {
        const p = text.match(/[\d.]+/g).map(Number);
        return 0.2126 * channel(p[0] / 255) + 0.7152 * channel(p[1] / 255) + 0.0722 * channel(p[2] / 255);
      };
      const ring = luminance(resolve('--twe-focus-ring'));
      const paper = luminance(resolve('--twe-paper'));
      probe.remove();
      return (Math.max(ring, paper) + 0.05) / (Math.min(ring, paper) + 0.05);
    }
    """;

  private const string StoreDarkScript =
    "localStorage.setItem('fluentui-blazor:theme-settings', JSON.stringify({ mode: 'dark' }));";

  private const string DarkPaper = "rgb(48, 48, 48)";

  private const string StoreLightScript =
    "localStorage.setItem('fluentui-blazor:theme-settings', JSON.stringify({ mode: 'light' }));";

  private const string StoredModeScript =
    "() => { const raw = localStorage.getItem('fluentui-blazor:theme-settings'); return raw ? (JSON.parse(raw).mode ?? null) : null; }";

  private const string DarkLogoSrc = "icon-512.png";

  private const string PaintedLogosScript =
    """
    selector => [...document.querySelectorAll(selector)]
      .filter(img => {
        const box = img.getBoundingClientRect();
        if (box.width === 0 || box.height === 0) return false;
        for (let el = img; el; el = el.parentElement) {
          if (getComputedStyle(el).display === 'none') return false;
        }
        return true;
      })
      .map(img => img.getAttribute('src'))
    """;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DarkTheme_Given_Shell>();

  public static async Task DarkLogo_Should_Paint_First_On_Dark_And_Follow_The_Toggle()
  {
    await using HostGraph hostGraph = await CreateHostAsync(serviceCollection =>
      serviceCollection.PostConfigure<BrandOptions>(brandOptions => brandOptions.LogoSrcDark = DarkLogoSrc));
    BrandOptions brandOptions = BoundBrand.Read(hostGraph);
    brandOptions.LogoSrcDark.ShouldBe(DarkLogoSrc);
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await NewContextAsync(browser, ColorScheme.Dark);

    IPage firstPaintPage = await FirstPaintPageAsync(browserContext);
    await firstPaintPage.ScreenshotAsync(new PageScreenshotOptions { Path = PlaywrightScreenshot.PathFor<DarkTheme_Given_Shell>("dark-logo-first-paint.png") });
    (await PaintedLogosAsync(firstPaintPage, ".twe-brand__logo")).ShouldBe([DarkLogoSrc]);
    await firstPaintPage.CloseAsync();

    IPage loginFirstPaintPage = await FirstPaintPageAsync(browserContext, "/Login", ".twe-focused");
    await loginFirstPaintPage.ScreenshotAsync(new PageScreenshotOptions { Path = PlaywrightScreenshot.PathFor<DarkTheme_Given_Shell>("dark-logo-login-first-paint.png") });
    (await PaintedLogosAsync(loginFirstPaintPage, ".twe-focused__logo")).ShouldBe([DarkLogoSrc]);
    await loginFirstPaintPage.CloseAsync();

    IPage page = await browserContext.NewPageAsync();
    await GotoAsync(page, "/");
    await WaitInteractiveAsync(page);
    await WaitThemeAsync(page, dark: true);
    (await PaintedLogosAsync(page, ".twe-brand__logo")).ShouldBe([DarkLogoSrc]);

    ILocator toggleLocator = page.Locator("[data-qa=ThemeToggle]");
    await ClickUntilThemeAsync(page, toggleLocator, dark: false);
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = PlaywrightScreenshot.PathFor<DarkTheme_Given_Shell>("dark-logo-toggled-light.png") });
    (await PaintedLogosAsync(page, ".twe-brand__logo")).ShouldBe([brandOptions.LogoSrc]);

    await ClickUntilThemeAsync(page, toggleLocator, dark: true);
    (await PaintedLogosAsync(page, ".twe-brand__logo")).ShouldBe([DarkLogoSrc]);

    await SignInAsDeveloperAsync(page, browserContext, hostGraph);
    await GotoAsync(page, "/DesignSystem/brand");
    await WaitInteractiveAsync(page);
    await WaitThemeAsync(page, dark: true);
    await page.Locator("[data-qa=DesignSystemBrandDarkLogo]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    (await page.Locator("[data-qa=DesignSystemBrandDarkLogo]").InnerTextAsync()).ShouldContain(DarkLogoSrc);
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = PlaywrightScreenshot.PathFor<DarkTheme_Given_Shell>("dark-logo-design-system-brand.png") });
    (await PaintedLogosAsync(page, ".ds-brand__logo")).ShouldBe([DarkLogoSrc]);
    _ = hostGraph;
  }

  public static async Task NoDarkLogo_Should_Paint_LogoSrc_On_Dark()
  {
    await using HostGraph hostGraph = await CreateHostAsync();
    BrandOptions brandOptions = BoundBrand.Read(hostGraph);
    brandOptions.HasDarkLogo.ShouldBeFalse();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await NewContextAsync(browser, ColorScheme.Dark);

    IPage firstPaintPage = await FirstPaintPageAsync(browserContext);
    (await firstPaintPage.EvaluateAsync<string?>("() => document.body.getAttribute('data-theme')")).ShouldBe("dark");
    (await PaintedLogosAsync(firstPaintPage, ".twe-brand__logo")).ShouldBe([brandOptions.LogoSrc]);
    await firstPaintPage.CloseAsync();

    IPage loginFirstPaintPage = await FirstPaintPageAsync(browserContext, "/Login", ".twe-focused");
    (await PaintedLogosAsync(loginFirstPaintPage, ".twe-focused__logo")).ShouldBe([brandOptions.LogoSrc]);
    _ = hostGraph;
  }

  public static async Task StoredDark_Should_Darken_EveryPage_And_Ask()
  {
    await using HostGraph hostGraph = await CreateHostAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await NewContextAsync(browser, ColorScheme.Light);
    await browserContext.AddInitScriptAsync(StoreDarkScript);
    IPage page = await browserContext.NewPageAsync();
    await SignInAsDeveloperAsync(page, browserContext, hostGraph);

    List<string> failures = [];
    foreach (PageRegistryEntry pageRegistryEntry in PageRegistry.All)
    {
      await GotoAsync(page, pageRegistryEntry.Url);
      try
      {
        await WaitInteractiveAsync(page, timeout: 30_000);
      }
      catch (TimeoutException)
      {
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = ShotPath("stuck", pageRegistryEntry.Url), FullPage = true });
        failures.Add($"{pageRegistryEntry.Url}: not interactive at {page.Url}");
        continue;
      }

      await WaitThemeAsync(page, dark: true);
      await page.WaitForTimeoutAsync(500);
      await page.ScreenshotAsync(new PageScreenshotOptions { Path = ShotPath("dark", pageRegistryEntry.Url), FullPage = true });
      failures.AddRange(await DarkFailuresAsync(page, pageRegistryEntry.Url));
    }

    await GotoAsync(page, "/");
    await WaitInteractiveAsync(page);
    await WaitThemeAsync(page, dark: true);
    await OpenAskAsync(page);
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = PlaywrightScreenshot.PathFor<DarkTheme_Given_Shell>("dark-ask.png") });
    failures.AddRange(await DarkFailuresAsync(page, "Ask"));

    failures.ShouldBeEmpty("Dark mode left light surfaces:\n" + string.Join('\n', failures));
    _ = hostGraph;
  }

  public static async Task ThemeButton_Should_Toggle_Remember_And_Restore_Light()
  {
    await using HostGraph hostGraph = await CreateHostAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await NewContextAsync(browser, ColorScheme.Light);
    IPage page = await browserContext.NewPageAsync();

    await GotoAsync(page, "/");
    await WaitInteractiveAsync(page);
    await WaitThemeAsync(page, dark: false);
    await AssertLightAsync(page);
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = PlaywrightScreenshot.PathFor<DarkTheme_Given_Shell>("light-home.png") });

    ILocator toggleLocator = page.Locator("[data-qa=ThemeToggle]");
    await ClickUntilThemeAsync(page, toggleLocator, dark: true);
    (await SettledDarkFailuresAsync(page, "/ after toggle")).ShouldBeEmpty();

    await page.ReloadAsync(new PageReloadOptions { WaitUntil = WaitUntilState.Load, Timeout = 120_000 });
    await WaitInteractiveAsync(page);
    await WaitThemeAsync(page, dark: true);

    await ClickUntilThemeAsync(page, toggleLocator, dark: false);
    await AssertLightAsync(page);

    await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = ColorScheme.Dark });
    await page.WaitForTimeoutAsync(500);
    await AssertLightAsync(page);
    _ = hostGraph;
  }

  public static async Task FirstVisit_On_DarkOs_Should_Paint_Dark_Without_Storing_A_Mode()
  {
    await using HostGraph hostGraph = await CreateHostAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await NewContextAsync(browser, ColorScheme.Dark);

    IPage firstPaintPage = await FirstPaintPageAsync(browserContext);
    await firstPaintPage.ScreenshotAsync(new PageScreenshotOptions { Path = PlaywrightScreenshot.PathFor<DarkTheme_Given_Shell>("os-dark-first-paint.png") });
    (await firstPaintPage.EvaluateAsync<string?>("() => document.body.getAttribute('data-theme')")).ShouldBe("dark");
    (await AppBarBackgroundAsync(firstPaintPage)).ShouldBe(DarkPaper);
    (await firstPaintPage.EvaluateAsync<string?>(StoredModeScript)).ShouldBeNull();
    await firstPaintPage.CloseAsync();

    IPage page = await browserContext.NewPageAsync();
    await GotoAsync(page, "/");
    await WaitInteractiveAsync(page);
    await WaitThemeAsync(page, dark: true);
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = PlaywrightScreenshot.PathFor<DarkTheme_Given_Shell>("os-dark-interactive.png") });
    (await SettledDarkFailuresAsync(page, "/ on a dark OS")).ShouldBeEmpty();
    (await page.EvaluateAsync<string?>(StoredModeScript)).ShouldBeNull();

    await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = ColorScheme.Light });
    await WaitThemeAsync(page, dark: false);
    await AssertLightAsync(page);
    _ = hostGraph;
  }

  public static async Task StoredLight_On_DarkOs_Should_Stay_Light()
  {
    await using HostGraph hostGraph = await CreateHostAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await NewContextAsync(browser, ColorScheme.Dark);
    await browserContext.AddInitScriptAsync(StoreLightScript);

    IPage firstPaintPage = await FirstPaintPageAsync(browserContext);
    await firstPaintPage.ScreenshotAsync(new PageScreenshotOptions { Path = PlaywrightScreenshot.PathFor<DarkTheme_Given_Shell>("stored-light-first-paint.png") });
    (await firstPaintPage.EvaluateAsync<string?>("() => document.body.getAttribute('data-theme')")).ShouldBe("light");
    (await AppBarBackgroundAsync(firstPaintPage)).ShouldBe(LightPaper);
    await firstPaintPage.CloseAsync();

    IPage page = await browserContext.NewPageAsync();
    await GotoAsync(page, "/");
    await WaitInteractiveAsync(page);
    await page.WaitForTimeoutAsync(500);
    (await page.EvaluateAsync<string?>("() => document.body.getAttribute('data-theme')")).ShouldNotBe("dark");
    await AssertLightAsync(page);
    (await page.EvaluateAsync<string?>(StoredModeScript)).ShouldBe("light");
    _ = hostGraph;
  }

  private static async Task<IPage> FirstPaintPageAsync(IBrowserContext browserContext, string url = "/", string readySelector = ".twe-appbar")
  {
    IPage page = await browserContext.NewPageAsync();
    await page.RouteAsync("**/_framework/blazor.web*.js", route => route.AbortAsync());
    await GotoAsync(page, url);
    await page.Locator(readySelector).WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    return page;
  }

  private static Task<string[]> PaintedLogosAsync(IPage page, string selector) =>
    page.EvaluateAsync<string[]>(PaintedLogosScript, selector);

  private static Task<string> AppBarBackgroundAsync(IPage page) =>
    page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('.twe-appbar')).backgroundColor");

  private static Task<HostGraph> CreateHostAsync(Action<IServiceCollection>? configure = null) =>
    HostGraphFactory.CreateWebAsync(serviceCollection =>
    {
      configure?.Invoke(serviceCollection);
      serviceCollection.AddSingleton<IOptions<BlazorSettings>>(Options.Create(new BlazorSettings
      {
        RenderMode = TimeWarp.Architecture.Configuration.RenderMode.InteractiveWebAssembly,
        Prerender = true,
      }));
      serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions =>
      {
        aiChatOptions.UseFakeUpstream = true;
        aiChatOptions.ApiKey = "playwright-placeholder-key";
        aiChatOptions.Endpoint = AiChatDefaults.DefaultEndpoint;
        aiChatOptions.Model = AiChatDefaults.DefaultModel;
      });
    });

  private static async Task<IBrowserContext> NewContextAsync(IBrowser browser, ColorScheme colorScheme) =>
    await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      Locale = "en-US",
      ColorScheme = colorScheme,
      ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
    });

  private static async Task SignInAsDeveloperAsync(IPage page, IBrowserContext browserContext, HostGraph hostGraph)
  {
    await FeedbackAttachmentTestFixture.SignInWithNewPasskeyAsync(page, browserContext);
    await WaitInteractiveAsync(page);
    await page.Locator("[data-qa=SignedInAccount]").WaitForAsync();
    await DesignSystemCatalog_Given_Wasm.GrantDeveloperAsync(hostGraph);
  }

  private static Task GotoAsync(IPage page, string url) =>
    page.GotoAsync
    (
      new Uri(new Uri(InProcTestPorts.WebHostUrl), url).ToString(),
      new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = 120_000 }
    );

  private static Task WaitInteractiveAsync(IPage page, float timeout = 120_000) =>
    page.WaitForFunctionAsync
    (
      "() => { const e = document.querySelector('[data-qa=RenderMode]'); return e && e.dataset.mode !== 'Static'; }",
      null,
      new PageWaitForFunctionOptions { Timeout = timeout }
    );

  private static Task WaitThemeAsync(IPage page, bool dark) =>
    page.WaitForFunctionAsync
    (
      dark
        ? "() => document.body.getAttribute('data-theme') === 'dark'"
        : "() => document.body.getAttribute('data-theme') !== 'dark'",
      null,
      new PageWaitForFunctionOptions { Timeout = 30_000 }
    );

  private static async Task ClickUntilThemeAsync(IPage page, ILocator toggleLocator, bool dark)
  {
    await toggleLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    for (int attempt = 0; attempt < 10; attempt++)
    {
      await toggleLocator.ClickAsync();
      try
      {
        await WaitThemeAsync(page, dark);
        return;
      }
      catch (TimeoutException) when (attempt < 9)
      {
      }
    }
  }

  private static async Task OpenAskAsync(IPage page)
  {
    ILocator buttonLocator = page.Locator("[data-qa=AskAiButton]");
    await buttonLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    ILocator inputLocator = page.Locator(".twe-agent-ask .sc-ai-input__textarea");
    for (int attempt = 0; attempt < 15; attempt++)
    {
      await buttonLocator.ClickAsync();
      try
      {
        await inputLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 4_000 });
        await page.WaitForTimeoutAsync(500);
        return;
      }
      catch (TimeoutException) when (attempt < 14)
      {
      }
    }
  }

  private static async Task<List<string>> DarkFailuresAsync(IPage page, string label)
  {
    List<string> failures = [];
    double background = await page.EvaluateAsync<double>(LuminanceOf("getComputedStyle(document.body).backgroundColor"));
    double ink = await page.EvaluateAsync<double>(LuminanceOf("getComputedStyle(document.body).color"));
    if (background > 0.05)
    {
      failures.Add($"{label}: body background luminance {background:0.000}");
    }

    if (ink < 0.5)
    {
      failures.Add($"{label}: body text luminance {ink:0.000}");
    }

    double focusRing = await page.EvaluateAsync<double>(FocusRingContrastScript);
    if (!(focusRing >= 3))
    {
      failures.Add($"{label}: --twe-focus-ring contrast on paper {focusRing:0.00}:1");
    }

    string[] bright = await page.EvaluateAsync<string[]>(BrightSurfacesScript);
    failures.AddRange(bright.Select(offender => $"{label}: {offender}"));
    return failures;
  }

  private static async Task<List<string>> SettledDarkFailuresAsync(IPage page, string label)
  {
    List<string> failures = await DarkFailuresAsync(page, label);
    for (int attempt = 0; attempt < 10 && failures.Count > 0; attempt++)
    {
      await page.WaitForTimeoutAsync(200);
      failures = await DarkFailuresAsync(page, label);
    }

    return failures;
  }

  private static async Task AssertLightAsync(IPage page)
  {
    (await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('.twe-appbar')).backgroundColor"))
      .ShouldBe(LightPaper);
    (await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('.twe-nav-column')).backgroundColor"))
      .ShouldBe(LightPaper2);
    (await page.EvaluateAsync<string>("() => getComputedStyle(document.body).getPropertyValue('--twe-ink').trim()"))
      .ShouldBe(LightInk);
    (await page.EvaluateAsync<double>(FocusRingContrastScript)).ShouldBeGreaterThanOrEqualTo(3);
  }

  private static string LuminanceOf(string expression) =>
    "() => { const p = " + expression + ".match(/[\\d.]+/g).map(Number);"
    + " const c = v => { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); };"
    + " return 0.2126 * c(p[0]) + 0.7152 * c(p[1]) + 0.0722 * c(p[2]); }";

  private static string ShotPath(string mode, string url)
  {
    string slug = url.Trim('/').Replace('/', '-').ToLowerInvariant();
    return PlaywrightScreenshot.PathFor<DarkTheme_Given_Shell>($"{mode}-{(slug.Length == 0 ? "home" : slug)}.png");
  }
}
