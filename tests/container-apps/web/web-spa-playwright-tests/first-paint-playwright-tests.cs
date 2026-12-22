#region Purpose
// Browser proof: the server-prerendered shell is styled on first paint and matches
// the settled interactive layout, so the page no longer flashes while Blazor starts.
#endregion

#region Design
// The host runs the app's real default: InteractiveAuto with prerender on. The test project's
// appsettings turn prerender off for the Ask test, so this class replaces IOptions<BlazorSettings>.
// First paint is measured two ways. A context with JavaScript disabled sees only the prerendered
// HTML and the stylesheets in <head>. A JavaScript context with blazor.web.js blocked sees the
// same markup in a real script-capable page that never goes interactive. The settled pass loads
// normally and waits until the footer render-mode slot's data-mode leaves "Static".
// The prerender bug was CSS written as a C# string inside <style>@(...)</style>. Prerender
// HTML-encoded it (&#xA;, &quot;) and browsers do not decode entities inside <style>, so every
// shell rule was dropped until interactive render rewrote the text. Two guards cover that:
// a source scan (no component under source/ authors a <style> element) and a prerendered-HTML
// scan (no <style> in the served page contains an HTML entity). FluentLayout emits its own
// container-query <style>; it is framework markup, so the HTML scan checks entities, not count.
// Screenshots go to test output (PlaywrightScreenshot). CI uploads that folder.
// The rail check uses a 1024x700 viewport: the nav is 68px, labels are clipped,
// and the pinned card does not overlap the menu. Widening past 1279px drops the
// link title, because that tooltip exists only in the rail.
// Theme color, logo source, logo height, header frame, and the Fluent ramp come from the
// BrandOptions the host is bound to. The header frame is the primary role. The ramp's hue
// follows the seed. A non-template section uses the same assertions.
// The measure script's keys are the ShellMetrics constructor parameter names. A type-stem
// rename of those parameters has to rename the keys with them, or the boxes deserialize as null.
// GET /brand.css sends Cache-Control: no-cache and a strong ETag. A repeat with that tag,
// and a repeat with the same tag weakened by a leading W/, are both 304.
// FirstPaint_Should_MatchTheSettledShell: Logged so the CI run shows the measured boxes next to the screenshots.
// FirstPaint_Should_MatchTheSettledShell: First paint must not move when Blazor goes interactive. The search input is compared, not its wrapper: once upgraded, fluent-field adds a 4px label row around the 32px input.
// ReadShellMetricsAsync: a missing element is a null box, style, or search-end line count, never a throw from getComputedStyle or a null query.
// AssertShellLayout asserts each box and the search-end hint before the brand checks, so a missing box or hint is an assertion.
// MissingBox_Should_FailWithAnAssertion runs that script on a page with no app bar, so the failure is the missing-box assertion. MissingSearchEnd_Should_FailWithAnAssertion runs it on a page that has the boxes and no .search-end hint. Both pass a default BrandOptions and fail before any role check.
#endregion

namespace FirstPaintPlaywright_;

internal partial class FirstPaint_Given_PrerenderedShell
{
  private const string MockPrincipalId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
  private const string Paper = "rgb(255, 255, 255)";
  private const double AppBarHeight = 54;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FirstPaint_Given_PrerenderedShell>();

  public static Task Components_Should_AuthorNoStyleElements()
  {
    string root = RepoRoot();
    string source = Path.Combine(root, "source");
    List<string> offenders = [];
    foreach (string file in Directory.EnumerateFiles(source, "*.razor", SearchOption.AllDirectories))
    {
      if (IsBuildOutput(file))
      {
        continue;
      }

      string text = RazorComment().Replace(File.ReadAllText(file), string.Empty);
      if (StyleOpenTag().IsMatch(text))
      {
        offenders.Add(Path.GetRelativePath(root, file));
      }
    }

    offenders.ShouldBeEmpty(
      "Components must not author <style> elements; use Component.razor.css (skills/tw-blazor-css-strategy). "
      + "Offenders: " + string.Join(", ", offenders));
    return Task.CompletedTask;
  }

  public static Task FirstPaint_Should_MatchTheSettledShell() =>
    FirstPaint_Should_MatchTheSettledShell(configure: null);

  internal static async Task FirstPaint_Should_MatchTheSettledShell(Action<IServiceCollection>? configure)
  {
    await using HostGraph hostGraph = await CreateHostAsync(configure);
    BrandOptions brandOptions = BoundBrand.Read(hostGraph);

    PlaywrightBrowserSession playwrightBrowserSession = await PlaywrightBrowserSession.GetAsync();
    string html = await FetchPrerenderedHtmlAsync(playwrightBrowserSession.Playwright, brandOptions);
    await File.WriteAllTextAsync(ScreenshotPath("prerendered.html"), html);
    AssertStyleElementsAreNotEncoded(html);
    html.ShouldContain(BoundBrand.ThemeColorAttribute(brandOptions));
    html.ShouldContain("href=\"brand.css\"");
    html.ShouldContain(brandOptions.LogoSrc);

    IBrowser browser = playwrightBrowserSession.Inner;

    ShellMetrics jsOffShellMetrics = await MeasureAsync(browser, javaScriptEnabled: false, blockBlazor: false, "first-paint-js-off.png");
    ShellMetrics preInteractiveShellMetrics = await MeasureAsync(browser, javaScriptEnabled: true, blockBlazor: true, "first-paint-pre-interactive.png");
    ShellMetrics settledShellMetrics = await MeasureAsync(browser, javaScriptEnabled: true, blockBlazor: false, "settled-interactive.png");

    foreach ((string name, ShellMetrics shellMetrics) in new[] { ("js-off", jsOffShellMetrics), ("pre-interactive", preInteractiveShellMetrics), ("settled", settledShellMetrics) })
    {
      Console.WriteLine($"[290 first paint] {name}: {shellMetrics}");
      AssertShellLayout(name, shellMetrics, brandOptions);
    }

    foreach ((string name, ShellMetrics earlyShellMetrics) in new[] { ("js-off", jsOffShellMetrics), ("pre-interactive", preInteractiveShellMetrics) })
    {
      earlyShellMetrics.AppBarBox.ShouldBe(settledShellMetrics.AppBarBox, $"{name}: app bar moved when the page went interactive");
      earlyShellMetrics.LogoBox.ShouldBe(settledShellMetrics.LogoBox, $"{name}: logo moved when the page went interactive");
      earlyShellMetrics.SearchInputBox.ShouldBe(settledShellMetrics.SearchInputBox, $"{name}: search input moved when the page went interactive");
      earlyShellMetrics.HeaderBackground.ShouldBe(settledShellMetrics.HeaderBackground, $"{name}: header frame color changed");
    }

    settledShellMetrics.RenderMode.ShouldNotBe("Static", "the settled pass never went interactive");
    settledShellMetrics.FluentBrand.ShouldNotBeNullOrWhiteSpace("Fluent brand tokens were not applied");
    BoundBrand.AssertRampFollowsSeed(settledShellMetrics.FluentBrand, brandOptions.NormalizedSeedColor);
  }

  public static async Task MissingBox_Should_FailWithAnAssertion()
  {
    PlaywrightBrowserSession playwrightBrowserSession = await PlaywrightBrowserSession.GetAsync();
    await using IBrowserContext browserContext = await playwrightBrowserSession.Inner.NewContextAsync();
    IPage page = await browserContext.NewPageAsync();
    await page.SetContentAsync(
      """
      <!DOCTYPE html>
      <html>
      <body>
        <img class="twe-brand__logo" alt="" />
        <div class="twe-appbar__search"><fluent-text-input></fluent-text-input></div>
        <div class="fluent-layout-item" area="header"></div>
        <div data-qa="RenderMode" data-mode="InteractiveAuto"></div>
      </body>
      </html>
      """);

    ShellMetrics shellMetrics = await ReadShellMetricsAsync(page);
    ShouldAssertException shouldAssertException = Should.Throw<ShouldAssertException>(
      () => AssertShellLayout("missing", shellMetrics, new BrandOptions()));
    shouldAssertException.Message.ShouldContain("app bar box is missing");
  }

  public static async Task MissingSearchEnd_Should_FailWithAnAssertion()
  {
    PlaywrightBrowserSession playwrightBrowserSession = await PlaywrightBrowserSession.GetAsync();
    await using IBrowserContext browserContext = await playwrightBrowserSession.Inner.NewContextAsync();
    IPage page = await browserContext.NewPageAsync();
    await page.SetContentAsync(
      """
      <!DOCTYPE html>
      <html>
      <body>
        <header class="twe-appbar">
          <img class="twe-brand__logo" alt="" />
          <div class="twe-appbar__search"><fluent-text-input></fluent-text-input></div>
        </header>
      </body>
      </html>
      """);

    ShellMetrics shellMetrics = await ReadShellMetricsAsync(page);
    ShouldAssertException shouldAssertException = Should.Throw<ShouldAssertException>(
      () => AssertShellLayout("missing", shellMetrics, new BrandOptions()));
    shouldAssertException.Message.ShouldContain("search-end hint is missing");
  }

  public static Task Rail_Should_KeepTheCardClearOfTheMenu() =>
    Rail_Should_KeepTheCardClearOfTheMenu(configure: null);

  internal static async Task Rail_Should_KeepTheCardClearOfTheMenu(Action<IServiceCollection>? configure)
  {
    await using HostGraph hostGraph = await CreateHostAsync(configure);

    PlaywrightBrowserSession playwrightBrowserSession = await PlaywrightBrowserSession.GetAsync();
    await using IBrowserContext browserContext = await playwrightBrowserSession.Inner.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      Locale = "en-US",
      ViewportSize = new ViewportSize { Width = 1024, Height = 700 },
      ExtraHTTPHeaders = new Dictionary<string, string> { ["X-TimeWarp-Mock-Principal-Id"] = MockPrincipalId },
    });

    IPage page = await browserContext.NewPageAsync();
    await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = 120_000 });
    await page.WaitForFunctionAsync(
      "() => { const e = document.querySelector('[data-qa=RenderMode]'); return e && e.dataset.mode !== 'Static'; }",
      null,
      new PageWaitForFunctionOptions { Timeout = 120_000 });
    await page.WaitForTimeoutAsync(1_000);
    await page.WaitForFunctionAsync(
      "() => { const link = document.querySelector('a[href=\"https://github.com/TimeWarpEngineering/timewarp-architecture\"]'); return link && link.getAttribute('title') === 'GitHub'; }",
      null,
      new PageWaitForFunctionOptions { Timeout = 10_000 });
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("rail-1024.png") });

    RailLayout railLayout = await ReadRailAsync(page);
    Console.WriteLine($"[379-015 rail] {railLayout}");
    ((double)railLayout.NavWidth).ShouldBe(68, 2, "rail nav width");
    railLayout.OverflowY.ShouldBe("auto");
    railLayout.LabelWidth.ShouldBeLessThanOrEqualTo(1);
    railLayout.Overlaps.ShouldBeFalse("the menu overlaps the user card");
    railLayout.MenuRight.ShouldBeLessThanOrEqualTo(railLayout.NavRight + 1);
    railLayout.GitHubTitle.ShouldBe("GitHub");
    railLayout.GitHubText.ShouldContain("GitHub");

    ILocator githubLocator = page.GetByRole(AriaRole.Link, new() { Name = "GitHub", Exact = true });
    (await githubLocator.CountAsync()).ShouldBe(1);

    await page.SetViewportSizeAsync(1400, 800);
    await page.WaitForFunctionAsync(
      "() => { const link = document.querySelector('a[href=\"https://github.com/TimeWarpEngineering/timewarp-architecture\"]'); const label = document.querySelector('.twe-nav__label'); return link && !link.getAttribute('title') && label && label.getBoundingClientRect().width > 8; }",
      null,
      new PageWaitForFunctionOptions { Timeout = 10_000 });
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("rail-widened.png") });
    RailLayout wideRailLayout = await ReadRailAsync(page);
    Console.WriteLine($"[379-015 wide] {wideRailLayout}");
    ((double)wideRailLayout.NavWidth).ShouldBe(240, 2, "full nav width");
    wideRailLayout.GitHubTitle.ShouldBeNull();
    wideRailLayout.LabelWidth.ShouldBeGreaterThan(8);
    wideRailLayout.Overlaps.ShouldBeFalse("the menu overlaps the user card");
  }

  private static async Task<RailLayout> ReadRailAsync(IPage page)
  {
    System.Text.Json.JsonElement raw = await page.EvaluateAsync<System.Text.Json.JsonElement>(
      """
      () => {
        const nav = document.querySelector('.fluent-layout-item[area=nav]');
        const menu = document.querySelector('.twe-nav-menu');
        const card = document.querySelector('.twe-user-card');
        const label = document.querySelector('.twe-nav__label');
        const link = document.querySelector('a[href="https://github.com/TimeWarpEngineering/timewarp-architecture"]');
        const box = element => element.getBoundingClientRect();
        const navBox = box(nav);
        const menuBox = box(menu);
        const cardBox = card ? box(card) : null;
        const overlaps = cardBox !== null
          && menuBox.left < cardBox.right - 0.5
          && menuBox.right > cardBox.left + 0.5
          && menuBox.top < cardBox.bottom - 0.5
          && menuBox.bottom > cardBox.top + 0.5;
        return {
          navWidth: Math.round(navBox.width),
          navRight: Math.round(navBox.right),
          menuRight: Math.round(menuBox.right),
          labelWidth: label ? Math.round(label.getBoundingClientRect().width) : -1,
          overflowY: getComputedStyle(menu).overflowY,
          overlaps,
          gitHubTitle: link ? link.getAttribute('title') : '',
          gitHubText: link ? link.textContent : '',
        };
      }
      """);
    RailLayout? railLayout = raw.Deserialize<RailLayout>(JsonSerializerOptions);
    railLayout.ShouldNotBeNull();
    return railLayout;
  }

  private static void AssertShellLayout(string name, ShellMetrics shellMetrics, BrandOptions brandOptions)
  {
    RequireBoxes(name, shellMetrics);
    shellMetrics.SearchEndLines.ShouldNotBeNull($"{name}: search-end hint is missing");
    shellMetrics.AppBarDisplay.ShouldBe("flex", $"{name}: .twe-appbar is not flex (shell CSS not applied)");
    shellMetrics.AppBarBackground.ShouldBe(Paper, $"{name}: .twe-appbar background");
    shellMetrics.HeaderBackground.ShouldBe(BoundBrand.CssRgb(brandOptions.BrandTokenOptions.Primary), $"{name}: header frame is not the primary role");
    ((double)shellMetrics.AppBarBox.Height).ShouldBe(AppBarHeight, 1, $"{name}: app bar height");
    shellMetrics.LogoBox.Y.ShouldBeGreaterThanOrEqualTo(0, $"{name}: logo clipped above the viewport");
    ((double)shellMetrics.LogoBox.Height).ShouldBe(brandOptions.LogoHeight, 1, $"{name}: logo height");
    shellMetrics.SearchBox.Width.ShouldBeGreaterThanOrEqualTo(400, $"{name}: search box is not full width");
    shellMetrics.SearchEndLines.ShouldBe(1, $"{name}: \"Ctrl-K\" wrapped");
  }

  private static void RequireBoxes(string name, ShellMetrics shellMetrics)
  {
    shellMetrics.AppBarBox.ShouldNotBeNull($"{name}: app bar box is missing");
    shellMetrics.LogoBox.ShouldNotBeNull($"{name}: logo box is missing");
    shellMetrics.SearchBox.ShouldNotBeNull($"{name}: search box is missing");
    shellMetrics.SearchInputBox.ShouldNotBeNull($"{name}: search input box is missing");
  }

  private static void AssertStyleElementsAreNotEncoded(string html)
  {
    MatchCollection stylesMatchCollection = StyleElement().Matches(html);
    foreach (Match styleMatch in stylesMatchCollection)
    {
      string text = styleMatch.Groups[1].Value;
      text.ShouldNotContain("&#x", Case.Insensitive, "prerendered <style> is HTML-encoded: " + Excerpt(text));
      text.ShouldNotContain("&quot;", Case.Insensitive, "prerendered <style> is HTML-encoded: " + Excerpt(text));
      text.ShouldNotContain("&amp;", Case.Insensitive, "prerendered <style> is HTML-encoded: " + Excerpt(text));
    }
  }

  [GeneratedRegex(@"@\*.*?\*@", RegexOptions.Singleline)]
  private static partial Regex RazorComment();

  [GeneratedRegex(@"<style[\s>]", RegexOptions.IgnoreCase)]
  private static partial Regex StyleOpenTag();

  [GeneratedRegex("<style[^>]*>(.*?)</style>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
  private static partial Regex StyleElement();

  private static string Excerpt(string text) => text.Length <= 160 ? text : text[..160];

  private static Task<HostGraph> CreateHostAsync(Action<IServiceCollection>? configure) =>
    HostGraphFactory.CreateWebAsync(serviceCollection =>
    {
      serviceCollection.AddSingleton<IOptions<BlazorSettings>>(Options.Create(new BlazorSettings
      {
        RenderMode = TimeWarp.Architecture.Configuration.RenderMode.InteractiveAuto,
        Prerender = true,
      }));
      configure?.Invoke(serviceCollection);
    });

  private static async Task<string> FetchPrerenderedHtmlAsync(IPlaywright playwright, BrandOptions brandOptions)
  {
    await using IAPIRequestContext apiRequestContext = await playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ExtraHTTPHeaders = new Dictionary<string, string> { ["X-TimeWarp-Mock-Principal-Id"] = MockPrincipalId },
    });
    IAPIResponse apiResponse = await apiRequestContext.GetAsync(InProcTestPorts.WebHostUrl);
    apiResponse.Ok.ShouldBeTrue($"GET / returned {apiResponse.Status}");
    string html = await apiResponse.TextAsync();
    html.ShouldContain("twe-appbar");

    IAPIResponse brandCssAPIResponse = await apiRequestContext.GetAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/brand.css");
    brandCssAPIResponse.Ok.ShouldBeTrue($"GET /brand.css returned {brandCssAPIResponse.Status}");
    string css = await brandCssAPIResponse.TextAsync();
    css.ShouldContain(BoundBrand.PrimaryDeclaration(brandOptions));
    css.ShouldContain(BoundBrand.LogoHeightDeclaration(brandOptions));
    css.ShouldNotContain("<");
    brandCssAPIResponse.Headers["cache-control"].ShouldBe("no-cache");
    string etag = brandCssAPIResponse.Headers["etag"];
    etag.ShouldStartWith("\"");
    etag.ShouldEndWith("\"");

    IAPIResponse revalidatedAPIResponse = await apiRequestContext.GetAsync
    (
      InProcTestPorts.WebHostUrl.TrimEnd('/') + "/brand.css",
      new APIRequestContextOptions
      {
        Headers = new Dictionary<string, string> { ["If-None-Match"] = etag }
      }
    );
    revalidatedAPIResponse.Status.ShouldBe(304);

    IAPIResponse weakenedAPIResponse = await apiRequestContext.GetAsync
    (
      InProcTestPorts.WebHostUrl.TrimEnd('/') + "/brand.css",
      new APIRequestContextOptions
      {
        Headers = new Dictionary<string, string> { ["If-None-Match"] = "W/" + etag }
      }
    );
    weakenedAPIResponse.Status.ShouldBe(304);
    return html;
  }

  private static async Task<ShellMetrics> MeasureAsync(IBrowser browser, bool javaScriptEnabled, bool blockBlazor, string screenshot)
  {
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      JavaScriptEnabled = javaScriptEnabled,
      Locale = "en-US",
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
      ExtraHTTPHeaders = new Dictionary<string, string> { ["X-TimeWarp-Mock-Principal-Id"] = MockPrincipalId },
    });
    if (blockBlazor)
    {
      await browserContext.RouteAsync("**/_framework/blazor.web*.js", route => route.AbortAsync());
    }

    IPage page = await browserContext.NewPageAsync();
    await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = 120_000 });
    ILocator modeLocator = page.Locator(".twe-footer__mode");
    if (javaScriptEnabled && !blockBlazor)
    {
      await page.WaitForFunctionAsync(
        "() => { const e = document.querySelector('[data-qa=RenderMode]'); return e && e.dataset.mode !== 'Static'; }",
        null,
        new PageWaitForFunctionOptions { Timeout = 120_000 });
      await page.WaitForTimeoutAsync(1_000);
    }

    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath(screenshot) });
    ShellMetrics shellMetrics = await ReadShellMetricsAsync(page);
    (await modeLocator.CountAsync()).ShouldBe(1);
    return shellMetrics;
  }

  private static async Task<ShellMetrics> ReadShellMetricsAsync(IPage page)
  {
    System.Text.Json.JsonElement raw = await page.EvaluateAsync<System.Text.Json.JsonElement>(
      """
      () => {
        const box = selector => {
          const element = document.querySelector(selector);
          if (!element) return null;
          const rect = element.getBoundingClientRect();
          return { x: Math.round(rect.x), y: Math.round(rect.y), width: Math.round(rect.width), height: Math.round(rect.height) };
        };
        const css = (selector, propertyName) => {
          const element = document.querySelector(selector);
          if (!element) return null;
          return getComputedStyle(element)[propertyName];
        };
        const searchEnd = document.querySelector('.search-end');
        const renderModeElement = document.querySelector('[data-qa=RenderMode]');
        return {
          appBarBox: box('.twe-appbar'),
          logoBox: box('.twe-brand__logo'),
          searchBox: box('.twe-appbar__search'),
          searchInputBox: box('.twe-appbar__search fluent-text-input'),
          appBarDisplay: css('.twe-appbar', 'display'),
          appBarBackground: css('.twe-appbar', 'backgroundColor'),
          headerBackground: css('.fluent-layout-item[area=header]', 'backgroundColor'),
          searchEndLines: searchEnd ? searchEnd.getClientRects().length : null,
          renderMode: renderModeElement ? renderModeElement.dataset.mode : null,
          fluentBrand: getComputedStyle(document.documentElement).getPropertyValue('--colorBrandBackground').trim(),
        };
      }
      """);
    ShellMetrics? shellMetrics = raw.Deserialize<ShellMetrics>(JsonSerializerOptions);
    shellMetrics.ShouldNotBeNull();
    return shellMetrics;
  }

  private static readonly System.Text.Json.JsonSerializerOptions JsonSerializerOptions = new() { PropertyNameCaseInsensitive = true };

  private static bool IsBuildOutput(string path)
  {
    string separator = Path.DirectorySeparatorChar.ToString();
    return path.Contains($"{separator}bin{separator}", StringComparison.Ordinal)
      || path.Contains($"{separator}obj{separator}", StringComparison.Ordinal);
  }

  private static string RepoRoot()
  {
    string? directory = AppContext.BaseDirectory;
    while (directory is not null && !File.Exists(Path.Combine(directory, "timewarp-architecture.slnx")))
    {
      directory = Path.GetDirectoryName(directory);
    }

    directory.ShouldNotBeNull();
    return directory;
  }

  private static string ScreenshotPath(string fileName) =>
    PlaywrightScreenshot.PathFor<FirstPaint_Given_PrerenderedShell>(fileName);
}

internal sealed record Box(int X, int Y, int Width, int Height);

internal sealed record RailLayout(
  int NavWidth,
  int NavRight,
  int MenuRight,
  int LabelWidth,
  string OverflowY,
  bool Overlaps,
  string? GitHubTitle,
  string GitHubText);

internal sealed record ShellMetrics(
  Box AppBarBox,
  Box LogoBox,
  Box SearchBox,
  Box SearchInputBox,
  string AppBarDisplay,
  string AppBarBackground,
  string HeaderBackground,
  int? SearchEndLines,
  string RenderMode,
  string FluentBrand);
