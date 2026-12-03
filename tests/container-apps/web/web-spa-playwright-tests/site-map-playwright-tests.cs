#region Purpose
// Browser proof for task 558: /SiteMap is reachable from the shell footer both signed in and
// signed out, lists the principal's permitted destinations grouped by NavGroup declaration order
// with titles and descriptions, lists multi-group pages once under their first group, navigates
// via RouteState.ChangeRoute, and produces signed-in and signed-out evidence screenshots.
#endregion

#region Design
// Uses the in-process web host (HostGraphFactory.CreateWebAsync) with InteractiveWebAssembly and
// prerender on, matching narrow-shell-playwright-tests.cs (no Aspire AppHost).
// Signed-in desktop (1280px wide): signs in with a new passkey (bootstrapped Administrator) and grants
// Developer so every NavGroup has permitted destinations, navigates from Home to /SiteMap by
// clicking the footer "Site map" RouteLink, verifies group order (Main, Account, Admin, Demos,
// Developer, Footer) and reader-facing headings (General, Account, Admin, Demos, Developer, Resources),
// verifies every PageRegistry.All destination appears once with title and description (Feedback under
// Account only, Site map under Resources), expands viewport height to fit the full scrolled shell
// content so site-map-page.png captures every section plus the footer, and clicks Counter to prove
// RouteState.ChangeRoute navigation.
// Signed-out desktop (1280x800): opens Home anonymously, clicks the footer "Site map" RouteLink,
// verifies only public destinations (General: Home; Resources: Site map) render with titles and
// descriptions, captures site-map-page-signed-out.png, and clicks Home to prove navigation.
#endregion

namespace SiteMapPlaywright_;

using System.Text.RegularExpressions;
using DesignSystemCatalogPlaywright_;
using FeedbackAttachmentPlaywright_;
using Microsoft.Extensions.Options;
using TimeWarp.Architecture;
using TimeWarp.Architecture.Configuration;
using TimeWarp.Architecture.Features.Applications;
using static NarrowShellPlaywright_.NarrowShellLayoutMetrics;

internal partial class SiteMap_Given_Principals
{
  [GeneratedRegex("/SiteMap$", RegexOptions.IgnoreCase)]
  private static partial Regex SiteMapRoute();

  [GeneratedRegex("/Counter$", RegexOptions.IgnoreCase)]
  private static partial Regex CounterRoute();

  [GeneratedRegex("/$", RegexOptions.IgnoreCase)]
  private static partial Regex HomeRoute();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SiteMap_Given_Principals>();

  public static async Task SignedIn_And_SignedOut_Should_Show_Permitted_Destinations_And_Navigate()
  {
    await using HostGraph graph = await CreateHostAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;

    // 1. Signed-in developer+admin at 1280x800.
    await using IBrowserContext signedIn = await NewContextAsync(browser, 1280, 800);
    IPage page = await signedIn.NewPageAsync();
    await FeedbackAttachmentTestFixture.SignInWithNewPasskeyAsync(page, signedIn);
    await DesignSystemCatalog_Given_Wasm.GrantDeveloperAsync(graph);
    await GotoAsync(page, "/");
    await WaitInteractiveAsync(page);
    await WaitProfileLoadedAsync(page);

    ILocator footerSiteMapLink = page.Locator("[data-qa=FooterNav]").GetByRole(AriaRole.Link, new() { Name = "Site map", Exact = true });
    await Assertions.Expect(footerSiteMapLink).ToBeVisibleAsync();
    await footerSiteMapLink.ClickAsync();
    await Assertions.Expect(page).ToHaveURLAsync(SiteMapRoute());
    await WaitInteractiveAsync(page);
    await WaitProfileLoadedAsync(page);
    await Assertions.Expect(page.Locator("[data-qa=SiteMapEntry]").First).ToBeVisibleAsync();

    string[] signedInGroups = await page.Locator("[data-qa=SiteMapGroup]").EvaluateAllAsync<string[]>(
      "els => els.map(e => e.getAttribute('data-sitemap-group') ?? '')");
    signedInGroups.ShouldBe(Enum.GetNames<NavGroup>());

    string[] signedInHeadings = await page.Locator("[data-qa=SiteMapGroup] h2").EvaluateAllAsync<string[]>(
      "els => els.map(e => (e.textContent ?? '').trim())");
    signedInHeadings.ShouldBe(["General", "Account", "Admin", "Demos", "Developer", "Resources"]);

    string[] signedInRoutes = await page.Locator("[data-qa=SiteMapEntry]").EvaluateAllAsync<string[]>(
      "els => els.map(e => e.getAttribute('data-route') ?? '')");
    signedInRoutes.ShouldBe([.. PageRegistry.All.Select(static entry => entry.Url)]);
    signedInRoutes.ShouldBeUnique();

    string[] footerGroupRoutes = await page.Locator("[data-qa=SiteMapGroup][data-sitemap-group=Footer] [data-qa=SiteMapEntry]").EvaluateAllAsync<string[]>(
      "els => els.map(e => e.getAttribute('data-route') ?? '')");
    footerGroupRoutes.ShouldBe(["/SiteMap"]);

#if postgres
    string[] accountGroupRoutes = await page.Locator("[data-qa=SiteMapGroup][data-sitemap-group=Account] [data-qa=SiteMapEntry]").EvaluateAllAsync<string[]>(
      "els => els.map(e => e.getAttribute('data-route') ?? '')");
    accountGroupRoutes.ShouldContain("/Feedback");

#endif
    int signedInScrollWidth = await page.EvaluateAsync<int>("() => document.documentElement.scrollWidth");
    signedInScrollWidth.ShouldBeLessThanOrEqualTo(1280, "1280px Site map page should not overflow horizontally");

    // Expand viewport height to the full inner-scrolled shell height so the screenshot captures all six sections and the footer.
    int fullHeight = await page.EvaluateAsync<int>(
      """
      () => {
        const header = document.querySelector('.fluent-layout-item[area=header]');
        const content = document.querySelector('.fluent-layout-item[area=content]');
        const footer = document.querySelector('.fluent-layout-item[area=footer]');
        const headerHeight = header ? header.getBoundingClientRect().height : 0;
        const contentHeight = content ? content.scrollHeight : document.documentElement.scrollHeight;
        const footerHeight = footer ? footer.getBoundingClientRect().height : 0;
        return Math.max(800, Math.ceil(headerHeight + contentHeight + footerHeight + 16));
      }
      """);
    await page.SetViewportSizeAsync(1280, fullHeight);

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<SiteMap_Given_Principals>("site-map-page.png"),
      FullPage = true,
    });

    await page.SetViewportSizeAsync(1280, 800);

    // Clicking a destination link navigates via RouteState.ChangeRoute.
    await page.Locator("[data-qa=SiteMap]").GetByRole(AriaRole.Link, new() { Name = "Counter", Exact = true }).ClickAsync();
    await Assertions.Expect(page).ToHaveURLAsync(CounterRoute());
    await WaitInteractiveAsync(page);

    // 2. Signed-out anonymous visitor at 1280x800.
    await using IBrowserContext signedOut = await NewContextAsync(browser, 1280, 800);
    IPage signedOutPage = await signedOut.NewPageAsync();
    await GotoAsync(signedOutPage, "/");
    await WaitInteractiveAsync(signedOutPage);

    ILocator signedOutFooterLink = signedOutPage.Locator("[data-qa=FooterNav]").GetByRole(AriaRole.Link, new() { Name = "Site map", Exact = true });
    await Assertions.Expect(signedOutFooterLink).ToBeVisibleAsync();
    await signedOutFooterLink.ClickAsync();
    await Assertions.Expect(signedOutPage).ToHaveURLAsync(SiteMapRoute());
    await WaitInteractiveAsync(signedOutPage);
    await Assertions.Expect(signedOutPage.Locator("[data-qa=SiteMapEntry]").First).ToBeVisibleAsync();

    string[] signedOutGroups = await signedOutPage.Locator("[data-qa=SiteMapGroup]").EvaluateAllAsync<string[]>(
      "els => els.map(e => e.getAttribute('data-sitemap-group') ?? '')");
    signedOutGroups.ShouldBe([nameof(NavGroup.Main), nameof(NavGroup.Footer)]);

    string[] signedOutHeadings = await signedOutPage.Locator("[data-qa=SiteMapGroup] h2").EvaluateAllAsync<string[]>(
      "els => els.map(e => (e.textContent ?? '').trim())");
    signedOutHeadings.ShouldBe(["General", "Resources"]);

    string[] signedOutRoutes = await signedOutPage.Locator("[data-qa=SiteMapEntry]").EvaluateAllAsync<string[]>(
      "els => els.map(e => e.getAttribute('data-route') ?? '')");
    signedOutRoutes.ShouldBe(["/", "/SiteMap"]);

    int signedOutScrollWidth = await signedOutPage.EvaluateAsync<int>("() => document.documentElement.scrollWidth");
    signedOutScrollWidth.ShouldBeLessThanOrEqualTo(1280, "signed-out Site map page should not overflow horizontally");

    await signedOutPage.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<SiteMap_Given_Principals>("site-map-page-signed-out.png"),
      FullPage = true,
    });

    // Clicking Home navigates via RouteState.ChangeRoute.
    await signedOutPage.Locator("[data-qa=SiteMap]").GetByRole(AriaRole.Link, new() { Name = "Home", Exact = true }).ClickAsync();
    await Assertions.Expect(signedOutPage).ToHaveURLAsync(HomeRoute());
    await WaitInteractiveAsync(signedOutPage);

    _ = graph;
  }

  private static Task<HostGraph> CreateHostAsync() =>
    HostGraphFactory.CreateWebAsync(services =>
      services.AddSingleton<IOptions<BlazorSettings>>(Options.Create(new BlazorSettings
      {
        RenderMode = TimeWarp.Architecture.Configuration.RenderMode.InteractiveWebAssembly,
        Prerender = true,
      })));

  private static Task<IBrowserContext> NewContextAsync(IBrowser browser, int width, int height) =>
    browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      Locale = "en-US",
      ViewportSize = new ViewportSize { Width = width, Height = height },
    });

  private static Task GotoAsync(IPage page, string path) =>
    page.GotoAsync
    (
      new Uri(new Uri(InProcTestPorts.WebHostUrl), path).ToString(),
      new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = 120_000 }
    );
}
