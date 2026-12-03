#region Purpose
// Browser proof for task 290: the server-prerendered shell is styled on first paint and matches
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
// Brand primary is --twe-primary (#55409c), the same value App.razor puts in data-theme-color.
// GET /brand.css sends Cache-Control: no-cache and a strong ETag. A repeat with that tag,
// and a repeat with the same tag weakened by a leading W/, are both 304.
#endregion

namespace FirstPaintPlaywright_;

using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using TimeWarp.Architecture.Configuration;

internal partial class FirstPaint_Given_PrerenderedShell
{
  private const string MockPrincipalId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
  private const string BrandPurple = "rgb(85, 64, 156)";
  private const string Paper = "rgb(255, 255, 255)";
  private const string FluentWebBlue = "#0f6cbd";
  // --twe-appbar-height (70px) minus FluentLayoutItem's 8px top and bottom padding.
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

      // Razor comments may name the banned pattern; only markup counts.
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

  public static async Task FirstPaint_Should_MatchTheSettledShell()
  {
    await using HostGraph graph = await HostGraphFactory.CreateWebAsync(services =>
      services.AddSingleton<IOptions<BlazorSettings>>(Options.Create(new BlazorSettings
      {
        RenderMode = TimeWarp.Architecture.Configuration.RenderMode.InteractiveAuto,
        Prerender = true,
      })));

    PlaywrightBrowserSession session = await PlaywrightBrowserSession.GetAsync();
    string html = await FetchPrerenderedHtmlAsync(session.Playwright);
    await File.WriteAllTextAsync(ScreenshotPath("prerendered.html"), html);
    AssertStyleElementsAreNotEncoded(html);
    html.ShouldContain("data-theme-color=\"#55409c\"");
    html.ShouldContain("href=\"brand.css\"");
    html.ShouldContain("images/timewarp-horizontal.svg");

    IBrowser browser = session.Inner;

    ShellMetrics jsOff = await MeasureAsync(browser, javaScriptEnabled: false, blockBlazor: false, "first-paint-js-off.png");
    ShellMetrics preInteractive = await MeasureAsync(browser, javaScriptEnabled: true, blockBlazor: true, "first-paint-pre-interactive.png");
    ShellMetrics settled = await MeasureAsync(browser, javaScriptEnabled: true, blockBlazor: false, "settled-interactive.png");

    foreach ((string name, ShellMetrics metrics) in new[] { ("js-off", jsOff), ("pre-interactive", preInteractive), ("settled", settled) })
    {
      // Logged so the CI run shows the measured boxes next to the screenshots.
      Console.WriteLine($"[290 first paint] {name}: {metrics}");
      AssertShellLayout(name, metrics);
    }

    // First paint must not move when Blazor goes interactive. The search input is compared, not
    // its wrapper: once upgraded, fluent-field adds a 4px label row around the 32px input.
    foreach ((string name, ShellMetrics early) in new[] { ("js-off", jsOff), ("pre-interactive", preInteractive) })
    {
      early.AppBar.ShouldBe(settled.AppBar, $"{name}: app bar moved when the page went interactive");
      early.Logo.ShouldBe(settled.Logo, $"{name}: logo moved when the page went interactive");
      early.SearchInput.ShouldBe(settled.SearchInput, $"{name}: search input moved when the page went interactive");
      early.HeaderBackground.ShouldBe(settled.HeaderBackground, $"{name}: header frame color changed");
    }

    settled.RenderMode.ShouldNotBe("Static", "the settled pass never went interactive");
    settled.FluentBrand.ShouldNotBeNullOrWhiteSpace("Fluent brand tokens were not applied");
    settled.FluentBrand.ShouldNotBe(FluentWebBlue, "Fluent fell back to its default blue theme");
    // MainLayout no longer applies a theme, so a purple ramp here came from <body data-theme-color>
    // at Fluent's script start. Purple: red and blue both above green (Fluent blue fails this).
    int red = Convert.ToInt32(settled.FluentBrand[1..3], 16);
    int green = Convert.ToInt32(settled.FluentBrand[3..5], 16);
    int blue = Convert.ToInt32(settled.FluentBrand[5..7], 16);
    (red > green && blue > green).ShouldBeTrue($"--colorBrandBackground {settled.FluentBrand} is not a purple brand ramp");
  }

  public static async Task Rail_Should_KeepTheCardClearOfTheMenu()
  {
    await using HostGraph graph = await HostGraphFactory.CreateWebAsync(services =>
      services.AddSingleton<IOptions<BlazorSettings>>(Options.Create(new BlazorSettings
      {
        RenderMode = TimeWarp.Architecture.Configuration.RenderMode.InteractiveAuto,
        Prerender = true,
      })));

    PlaywrightBrowserSession session = await PlaywrightBrowserSession.GetAsync();
    await using IBrowserContext context = await session.Inner.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      Locale = "en-US",
      ViewportSize = new ViewportSize { Width = 1024, Height = 700 },
      ExtraHTTPHeaders = new Dictionary<string, string> { ["X-TimeWarp-Mock-Principal-Id"] = MockPrincipalId },
    });

    IPage page = await context.NewPageAsync();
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

    RailLayout rail = await ReadRailAsync(page);
    Console.WriteLine($"[379-015 rail] {rail}");
    ((double)rail.NavWidth).ShouldBe(68, 2, "rail nav width");
    rail.OverflowY.ShouldBe("auto");
    rail.LabelWidth.ShouldBeLessThanOrEqualTo(1);
    rail.Overlaps.ShouldBeFalse("the menu overlaps the user card");
    rail.MenuRight.ShouldBeLessThanOrEqualTo(rail.NavRight + 1);
    rail.GitHubTitle.ShouldBe("GitHub");
    rail.GitHubText.ShouldContain("GitHub");

    ILocator github = page.GetByRole(AriaRole.Link, new() { Name = "GitHub", Exact = true });
    (await github.CountAsync()).ShouldBe(1);

    await page.SetViewportSizeAsync(1400, 800);
    await page.WaitForFunctionAsync(
      "() => { const link = document.querySelector('a[href=\"https://github.com/TimeWarpEngineering/timewarp-architecture\"]'); const label = document.querySelector('.twe-nav__label'); return link && !link.getAttribute('title') && label && label.getBoundingClientRect().width > 8; }",
      null,
      new PageWaitForFunctionOptions { Timeout = 10_000 });
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("rail-widened.png") });
    RailLayout wide = await ReadRailAsync(page);
    Console.WriteLine($"[379-015 wide] {wide}");
    ((double)wide.NavWidth).ShouldBe(240, 2, "full nav width");
    wide.GitHubTitle.ShouldBeNull();
    wide.LabelWidth.ShouldBeGreaterThan(8);
    wide.Overlaps.ShouldBeFalse("the menu overlaps the user card");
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
    RailLayout? layout = raw.Deserialize<RailLayout>(JsonOptions);
    layout.ShouldNotBeNull();
    return layout;
  }

  private static void AssertShellLayout(string name, ShellMetrics metrics)
  {
    metrics.AppBarDisplay.ShouldBe("flex", $"{name}: .twe-appbar is not flex (shell CSS not applied)");
    metrics.AppBarBackground.ShouldBe(Paper, $"{name}: .twe-appbar background");
    metrics.HeaderBackground.ShouldBe(BrandPurple, $"{name}: header frame is not brand purple");
    ((double)metrics.AppBar.Height).ShouldBe(AppBarHeight, 1, $"{name}: app bar height");
    metrics.Logo.Y.ShouldBeGreaterThanOrEqualTo(0, $"{name}: logo clipped above the viewport");
    ((double)metrics.Logo.Height).ShouldBe(48, 1, $"{name}: logo height");
    metrics.Search.Width.ShouldBeGreaterThanOrEqualTo(400, $"{name}: search box is not full width");
    metrics.SearchEndLines.ShouldBe(1, $"{name}: \"Ctrl-K\" wrapped");
  }

  private static void AssertStyleElementsAreNotEncoded(string html)
  {
    MatchCollection styles = StyleElement().Matches(html);
    foreach (Match style in styles)
    {
      string text = style.Groups[1].Value;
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

  private static async Task<string> FetchPrerenderedHtmlAsync(IPlaywright playwright)
  {
    await using IAPIRequestContext request = await playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ExtraHTTPHeaders = new Dictionary<string, string> { ["X-TimeWarp-Mock-Principal-Id"] = MockPrincipalId },
    });
    IAPIResponse response = await request.GetAsync(InProcTestPorts.WebHostUrl);
    response.Ok.ShouldBeTrue($"GET / returned {response.Status}");
    string html = await response.TextAsync();
    html.ShouldContain("twe-appbar");

    IAPIResponse brandCss = await request.GetAsync(InProcTestPorts.WebHostUrl.TrimEnd('/') + "/brand.css");
    brandCss.Ok.ShouldBeTrue($"GET /brand.css returned {brandCss.Status}");
    string css = await brandCss.TextAsync();
    css.ShouldContain("--twe-primary: #55409c;");
    css.ShouldContain("--twe-logo-height: 48px;");
    css.ShouldNotContain("<");
    brandCss.Headers["cache-control"].ShouldBe("no-cache");
    string etag = brandCss.Headers["etag"];
    etag.ShouldStartWith("\"");
    etag.ShouldEndWith("\"");

    IAPIResponse revalidated = await request.GetAsync
    (
      InProcTestPorts.WebHostUrl.TrimEnd('/') + "/brand.css",
      new APIRequestContextOptions
      {
        Headers = new Dictionary<string, string> { ["If-None-Match"] = etag }
      }
    );
    revalidated.Status.ShouldBe(304);

    IAPIResponse weakened = await request.GetAsync
    (
      InProcTestPorts.WebHostUrl.TrimEnd('/') + "/brand.css",
      new APIRequestContextOptions
      {
        Headers = new Dictionary<string, string> { ["If-None-Match"] = "W/" + etag }
      }
    );
    weakened.Status.ShouldBe(304);
    return html;
  }

  private static async Task<ShellMetrics> MeasureAsync(IBrowser browser, bool javaScriptEnabled, bool blockBlazor, string screenshot)
  {
    await using IBrowserContext context = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      JavaScriptEnabled = javaScriptEnabled,
      Locale = "en-US",
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
      ExtraHTTPHeaders = new Dictionary<string, string> { ["X-TimeWarp-Mock-Principal-Id"] = MockPrincipalId },
    });
    if (blockBlazor)
    {
      await context.RouteAsync("**/_framework/blazor.web*.js", route => route.AbortAsync());
    }

    IPage page = await context.NewPageAsync();
    await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = 120_000 });
    ILocator mode = page.Locator(".twe-footer__mode");
    if (javaScriptEnabled && !blockBlazor)
    {
      await page.WaitForFunctionAsync(
        "() => { const e = document.querySelector('[data-qa=RenderMode]'); return e && e.dataset.mode !== 'Static'; }",
        null,
        new PageWaitForFunctionOptions { Timeout = 120_000 });
      // Let Fluent's web components upgrade and the theme settle before measuring.
      await page.WaitForTimeoutAsync(1_000);
    }

    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath(screenshot) });
    System.Text.Json.JsonElement raw = await page.EvaluateAsync<System.Text.Json.JsonElement>(
      """
      () => {
        const box = s => { const r = document.querySelector(s).getBoundingClientRect(); return { x: Math.round(r.x), y: Math.round(r.y), width: Math.round(r.width), height: Math.round(r.height) }; };
        const css = (s, p) => getComputedStyle(document.querySelector(s))[p];
        return {
          appBar: box('.twe-appbar'),
          logo: box('.twe-brand__logo'),
          search: box('.twe-appbar__search'),
          searchInput: box('.twe-appbar__search fluent-text-input'),
          appBarDisplay: css('.twe-appbar', 'display'),
          appBarBackground: css('.twe-appbar', 'backgroundColor'),
          headerBackground: css('.fluent-layout-item[area=header]', 'backgroundColor'),
          searchEndLines: document.querySelector('.search-end').getClientRects().length,
          renderMode: document.querySelector('[data-qa=RenderMode]').dataset.mode,
          fluentBrand: getComputedStyle(document.documentElement).getPropertyValue('--colorBrandBackground').trim(),
        };
      }
      """);
    ShellMetrics? metrics = raw.Deserialize<ShellMetrics>(JsonOptions);
    metrics.ShouldNotBeNull();
    (await mode.CountAsync()).ShouldBe(1);
    return metrics;
  }

  private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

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
  Box AppBar,
  Box Logo,
  Box Search,
  Box SearchInput,
  string AppBarDisplay,
  string AppBarBackground,
  string HeaderBackground,
  int SearchEndLines,
  string RenderMode,
  string FluentBrand);
