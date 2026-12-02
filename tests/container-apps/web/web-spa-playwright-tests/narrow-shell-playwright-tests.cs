#region Purpose
// Browser proof for tasks 552 and 556: below 880px the app shell shows a menu button that opens
// NavMenu in FluentUI v5's modal drawer and a 360px header that fits in one row with 44x44 touch
// targets, while 1280px keeps the full desktop sidebar and header unchanged; in both viewports
// NavMenu omits the Account-placement pages (Profile, Settings, Agent links, Feedback) and the
// Profile account menu renders those generated entries in declared Order above hand-written actions.
#endregion

#region Design
// Uses the in-process web host (HostGraphFactory.CreateWebAsync) with InteractiveWebAssembly and
// prerender on, matching shell-nav-playwright-tests.cs.
// At 360x800 (signed in): verifies zero horizontal overflow, single-row header with menu button,
// BrandOptions.Icon192Src logo mark, icon-only search button (no visible "Ctrl-K"), Ask button,
// and profile menu trigger — all inside 0..360 with >= 44x44 touch targets; verifies CommandPalette
// opens from the search button; opens the FluentLayoutHamburger drawer and checks wrapper
// aria-expanded (FluentUI v5.1.0 exposes aria-expanded on the outer wrapper div, not the inner
// fluent-button), focus entry, NavMenu + ShellUserCard visibility, absence of the four Account
// pages (Profile, Settings, Agent links, Feedback) from the drawer, twe.shellNav untouched, Escape
// close + focus return, backdrop tap close + focus return, and navigation close (/counter); opens
// the profile menu and verifies generated Account entries in Order (Profile, Settings, Agent links,
// plus Feedback when postgres is enabled) above Switch theme (and toggling dark mode) and Sign out.
// Also verifies signed-out 360x800 shows only hand-written Switch theme and Sign-in in the account menu.
// At 1280x800: verifies the 240px desktop sidebar (showing Home and omitting the four Account
// pages), full horizontal lockup, Ctrl-K search field, desktop ThemeToggle, hidden mobile controls,
// open account menu order (Profile, Settings, Agent links, plus Feedback when postgres is enabled,
// above Sign out with Switch theme hidden), outside-click dismissal of the desktop account menu,
// and navigation via RouteState.ChangeRoute when clicking Agent links.
// Screenshots go to test output via PlaywrightScreenshot.PathFor.
#endregion

namespace NarrowShellPlaywright_;

using System.Text.RegularExpressions;
using DesignSystemCatalogPlaywright_;
using FeedbackAttachmentPlaywright_;
using Microsoft.Extensions.Options;
using TimeWarp.Architecture.Configuration;
using static NarrowShellPlaywright_.NarrowShellLayoutMetrics;

public partial class NarrowShell_Given_PhoneAndDesktop
{
  [GeneratedRegex("/Counter$", RegexOptions.IgnoreCase)]
  private static partial Regex CounterRoute();

  [GeneratedRegex("/AgentLinks$", RegexOptions.IgnoreCase)]
  private static partial Regex AgentLinksRoute();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<NarrowShell_Given_PhoneAndDesktop>();

  public static async Task Phone_360px_Header_Drawer_And_ProfileMenu_Should_Work()
  {
    await using HostGraph graph = await CreateHostAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;

    await using IBrowserContext phone = await NewContextAsync(browser, 360, 800);
    IPage page = await phone.NewPageAsync();
    await FeedbackAttachmentTestFixture.SignInWithNewPasskeyAsync(page, phone);
    await DesignSystemCatalog_Given_Wasm.GrantDeveloperAsync(graph);
    await GotoAsync(page, "/");
    await WaitInteractiveAsync(page);
    await WaitMobileLayoutReadyAsync(page);
    await WaitProfileLoadedAsync(page);

    HeaderLayout header = await MeasurePhoneHeaderAsync(page);
    Console.WriteLine($"[552 phone-360] {header}");
    header.ScrollWidth.ShouldBeLessThanOrEqualTo(360, "360px page has horizontal overflow");
    header.MenuVisible.ShouldBeTrue("menu button should be visible at 360px");
    header.MenuLeft.ShouldBeGreaterThanOrEqualTo(0);
    header.MenuRight.ShouldBeLessThanOrEqualTo(360);
    header.MenuWidth.ShouldBeGreaterThanOrEqualTo(44, "menu touch target width");
    header.MenuHeight.ShouldBeGreaterThanOrEqualTo(44, "menu touch target height");

    header.LogoVisible.ShouldBeTrue("logo mark should be visible at 360px");
    header.LogoCurrentSrc.ShouldContain("icon-192.png", Case.Insensitive, "narrow header should swap to BrandOptions.Icon192Src");
    header.LogoWidth.ShouldBeLessThanOrEqualTo(40, "narrow header should use the compact icon mark");
    header.LogoRight.ShouldBeLessThanOrEqualTo(360);

    header.SearchFieldVisible.ShouldBeFalse("Ctrl-K search field should be hidden below 880px");
    header.SearchButtonVisible.ShouldBeTrue("search icon button should be visible at 360px");
    header.SearchButtonWidth.ShouldBeGreaterThanOrEqualTo(44, "search touch target width");
    header.SearchButtonHeight.ShouldBeGreaterThanOrEqualTo(44, "search touch target height");
    header.SearchButtonRight.ShouldBeLessThanOrEqualTo(360);
    header.VisibleHeaderText.ShouldNotContain("Ctrl-K");

    header.AskVisible.ShouldBeTrue("Ask button should be visible at 360px");
    header.AskWidth.ShouldBeGreaterThanOrEqualTo(44, "Ask touch target width");
    header.AskHeight.ShouldBeGreaterThanOrEqualTo(44, "Ask touch target height");
    header.AskRight.ShouldBeLessThanOrEqualTo(360);

    header.DesktopThemeVisible.ShouldBeFalse("desktop theme toggle should be hidden below 880px");

    header.ProfileVisible.ShouldBeTrue("profile menu trigger should be visible at 360px");
    header.ProfileWidth.ShouldBeGreaterThanOrEqualTo(44, "profile touch target width");
    header.ProfileHeight.ShouldBeGreaterThanOrEqualTo(44, "profile touch target height");
    header.ProfileRight.ShouldBeLessThanOrEqualTo(360);

    // One row: every control's vertical centre sits inside the app bar.
    header.MenuTop.ShouldBeGreaterThanOrEqualTo(header.AppBarTop - 1);
    header.ProfileBottom.ShouldBeLessThanOrEqualTo(header.AppBarBottom + 1);

    // M2: Page title wraps instead of clipping past the right edge of the 360px viewport.
    bool titleFits = await page.EvaluateAsync<bool>(
      "() => { const h1 = document.querySelector('h1.twe-page__title'); if (!h1) return false; const r = h1.getBoundingClientRect(); return r.right <= 360 && h1.scrollWidth <= h1.clientWidth + 1; }");
    titleFits.ShouldBeTrue("360px page title should wrap inside the viewport without clipping");

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("time-warp-page.png")
    });

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("page-title-bar.png"),
      Clip = new Clip { X = 0, Y = 0, Width = 360, Height = 260 },
    });

    // Search icon button opens the command palette and Escape closes it.
    ILocator searchButton = page.GetByRole(AriaRole.Button, new() { Name = "Search pages and commands", Exact = true });
    await Assertions.Expect(searchButton).ToBeVisibleAsync();
    await searchButton.ClickAsync();
    ILocator palette = page.Locator("[data-qa=CommandPalette]");
    await Assertions.Expect(palette).ToBeVisibleAsync();
    await page.Keyboard.PressAsync("Escape");
    await Assertions.Expect(palette).ToBeHiddenAsync();

    // Open navigation drawer via the accessible menu button.
    // Upstream FluentUI v5.1.0 places aria-expanded on FluentLayoutHamburger's outer wrapper div
    // ([data-qa=NavMenuButton]) rather than the inner fluent-button.
    ILocator hamburgerHost = page.Locator("[data-qa=NavMenuButton]");
    ILocator menuButton = hamburgerHost.GetByRole(AriaRole.Button, new() { Name = "Open navigation menu", Exact = true });
    await Assertions.Expect(hamburgerHost).ToHaveAttributeAsync("aria-expanded", "false");
    await menuButton.ClickAsync();
    await WaitDrawerStateAsync(page, open: true);
    await Assertions.Expect(hamburgerHost).ToHaveAttributeAsync("aria-expanded", "true");
    (await IsFocusInsideDrawerAsync(page)).ShouldBeTrue("focus should move into the drawer on open");
    (await page.EvaluateAsync<string?>("() => localStorage.getItem('twe.shellNav')")).ShouldBeNull("drawer must not touch twe.shellNav");

    // Drawer shows the same NavMenu destinations (including Demos -> Counter) and the signed-in user card,
    // and omits the four Account pages (Profile, Settings, Agent links, Feedback).
    ILocator drawer = page.Locator("fluent-drawer[hamburger]");
    await Assertions.Expect(drawer.GetByRole(AriaRole.Link, new() { Name = "Home", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(drawer.GetByRole(AriaRole.Link, new() { Name = "Profile", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(drawer.GetByRole(AriaRole.Link, new() { Name = "Settings", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(drawer.GetByRole(AriaRole.Link, new() { Name = "Agent links", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(drawer.GetByRole(AriaRole.Link, new() { Name = "Feedback", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(drawer.Locator("[data-qa=ShellUserCard]")).ToBeVisibleAsync();
    // Expand Demos category if collapsed so Counter is visible, or use a top-level signed-in page.
    ILocator demosCategory = drawer.GetByRole(AriaRole.Button, new() { Name = "Demos", Exact = true });
    if (await demosCategory.CountAsync() > 0)
    {
      await demosCategory.ClickAsync();
    }

    await Assertions.Expect(drawer.GetByRole(AriaRole.Link, new() { Name = "Counter", Exact = true })).ToBeVisibleAsync();

    // Wait for drawer and category chevron transitions to settle before measuring and capturing.
    await page.WaitForFunctionAsync(
      "() => { const d = document.querySelector('fluent-drawer[hamburger]'); return d && d.getAnimations({ subtree: true }).every(a => a.playState !== 'running'); }",
      null,
      new PageWaitForFunctionOptions { Timeout = 5_000 });

    // M4: Drawer title aligns with nav item icons and stays inside the dialog without horizontal scroll.
    DrawerHeaderMetrics drawerMetrics = await MeasureDrawerHeaderAsync(page);
    Console.WriteLine($"[552 drawer-header] {drawerMetrics}");
    drawerMetrics.DialogScrollLeft.ShouldBe(0, "drawer dialog should not scroll horizontally");
    Math.Abs(drawerMetrics.TitleLeft - drawerMetrics.HomeIconLeft).ShouldBeLessThanOrEqualTo(2, "drawer title should align with nav item icons");
    drawerMetrics.CloseRight.ShouldBeLessThanOrEqualTo(drawerMetrics.DialogRight, "close button should stay inside the drawer");

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("home-360-drawer.png")
    });

    // Escape closes the drawer and returns focus to the menu button.
    await page.Keyboard.PressAsync("Escape");
    await WaitDrawerStateAsync(page, open: false);
    await Assertions.Expect(hamburgerHost).ToHaveAttributeAsync("aria-expanded", "false");
    (await IsFocusOnHamburgerAsync(page)).ShouldBeTrue("focus should return to the menu button after Escape");

    // Open again and tap outside (backdrop on the right strip of the 360px viewport).
    await menuButton.ClickAsync();
    await WaitDrawerStateAsync(page, open: true);
    await page.Mouse.ClickAsync(340, 400);
    await WaitDrawerStateAsync(page, open: false);
    await Assertions.Expect(hamburgerHost).ToHaveAttributeAsync("aria-expanded", "false");
    (await IsFocusOnHamburgerAsync(page)).ShouldBeTrue("focus should return to the menu button after backdrop tap");

    // Open again and choose a destination; route changes and drawer closes.
    await menuButton.ClickAsync();
    await WaitDrawerStateAsync(page, open: true);
    ILocator counterLink = drawer.GetByRole(AriaRole.Link, new() { Name = "Counter", Exact = true });
    if (!await counterLink.IsVisibleAsync())
    {
      await drawer.GetByRole(AriaRole.Button, new() { Name = "Demos", Exact = true }).ClickAsync();
    }

    await counterLink.ClickAsync();
    await Assertions.Expect(page).ToHaveURLAsync(CounterRoute());
    await WaitInteractiveAsync(page);
    await WaitDrawerStateAsync(page, open: false);
    await Assertions.Expect(page.Locator("[data-qa=NavMenuButton]")).ToHaveAttributeAsync("aria-expanded", "false");

    // Open the profile menu at 360px: generated Account pages (Profile, Settings, Agent links, Feedback)
    // appear in that order above Switch theme and Sign out.
    ILocator profileTrigger = page.Locator("[data-qa=ProfileMenuTrigger]");
    await profileTrigger.ClickAsync();
    ILocator profileMenuList = page.Locator(".twe-profile fluent-menu-list");
    await Assertions.Expect(profileMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Profile", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(profileMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Settings", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(profileMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Agent links", Exact = true })).ToBeVisibleAsync();
#if postgres
    await Assertions.Expect(profileMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Feedback", Exact = true })).ToBeVisibleAsync();
#endif
    await Assertions.Expect(profileMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Switch theme", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(profileMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Sign out", Exact = true })).ToBeVisibleAsync();

    string[] visiblePhoneItems = await VisibleMenuItemLabelsAsync(profileMenuList);
#if postgres
    visiblePhoneItems.ShouldBe(["Profile", "Settings", "Agent links", "Feedback", "Switch theme", "Sign out"]);
#else
    visiblePhoneItems.ShouldBe(["Profile", "Settings", "Agent links", "Switch theme", "Sign out"]);
#endif

    double menuRight = await profileMenuList.EvaluateAsync<double>("el => el.getBoundingClientRect().right");
    double menuLeft = await profileMenuList.EvaluateAsync<double>("el => el.getBoundingClientRect().left");
    menuLeft.ShouldBeGreaterThanOrEqualTo(0, "profile menu clipped past left edge");
    menuRight.ShouldBeLessThanOrEqualTo(360, "profile menu clipped past right edge");

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("profile.png")
    });

    // Theme toggle inside the profile menu switches dark mode on.
    await profileMenuList.Locator("[data-qa=ProfileThemeToggle]").ClickAsync();
    await page.WaitForFunctionAsync(
      "() => document.body.getAttribute('data-theme') === 'dark'",
      null,
      new PageWaitForFunctionOptions { Timeout = 15_000 });

    // Signed-out 360px context keeps only hand-written Switch theme and Sign-in in the account menu.
    await using IBrowserContext signedOut = await NewContextAsync(browser, 360, 800);
    IPage signedOutPage = await signedOut.NewPageAsync();
    await GotoAsync(signedOutPage, "/");
    await WaitInteractiveAsync(signedOutPage);
    await WaitMobileLayoutReadyAsync(signedOutPage);
    (await signedOutPage.EvaluateAsync<int>("() => document.documentElement.scrollWidth")).ShouldBeLessThanOrEqualTo(360);
    await signedOutPage.Locator("[data-qa=ProfileMenuTrigger]").ClickAsync();
    ILocator signedOutMenu = signedOutPage.Locator(".twe-profile fluent-menu-list");
    await Assertions.Expect(signedOutMenu.GetByRole(AriaRole.Menuitem, new() { Name = "Sign-in", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(signedOutMenu.GetByRole(AriaRole.Menuitem, new() { Name = "Switch theme", Exact = true })).ToBeVisibleAsync();
    (await VisibleMenuItemLabelsAsync(signedOutMenu)).ShouldBe(["Switch theme", "Sign-in"]);

    _ = graph;
  }

  public static async Task Desktop_1280px_Should_Keep_Full_Sidebar_And_Header_Unchanged()
  {
    await using HostGraph graph = await CreateHostAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;

    await using IBrowserContext desktop = await NewContextAsync(browser, 1280, 800);
    IPage page = await desktop.NewPageAsync();
    await FeedbackAttachmentTestFixture.SignInWithNewPasskeyAsync(page, desktop);
    await DesignSystemCatalog_Given_Wasm.GrantDeveloperAsync(graph);
    await GotoAsync(page, "/");
    await WaitInteractiveAsync(page);

    double navWidth = await page.EvaluateAsync<double>("() => document.querySelector('.fluent-layout-item[area=nav]').getBoundingClientRect().width");
    navWidth.ShouldBe(240, 2, "1280px desktop nav column width");
    await Assertions.Expect(page.Locator("[data-qa=NavMenuButton]")).ToBeHiddenAsync();
    await Assertions.Expect(page.Locator("[data-qa=SearchButton]")).ToBeHiddenAsync();
    await Assertions.Expect(page.Locator(".twe-appbar__search-field")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=ThemeToggle]")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=NavWidthToggle]")).ToBeVisibleAsync();
    await Assertions.Expect(page.Locator("[data-qa=ShellUserCard]")).ToBeVisibleAsync();

    string logoSrc = await page.EvaluateAsync<string>("() => document.querySelector('[data-qa=BrandLogo]').currentSrc");
    logoSrc.ShouldContain("timewarp-horizontal.svg", Case.Insensitive, "desktop should render the horizontal lockup");

    // Sidebar lists Home + sidebar categories and omits the four Account pages.
    ILocator sidebar = page.Locator(".fluent-layout-item[area=nav]");
    await Assertions.Expect(sidebar.GetByRole(AriaRole.Link, new() { Name = "Home", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(sidebar.GetByRole(AriaRole.Link, new() { Name = "Profile", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(sidebar.GetByRole(AriaRole.Link, new() { Name = "Settings", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(sidebar.GetByRole(AriaRole.Link, new() { Name = "Agent links", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(sidebar.GetByRole(AriaRole.Link, new() { Name = "Feedback", Exact = true })).ToHaveCountAsync(0);

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("home-1280.png")
    });

    // Profile menu at 1280px lists the generated Account pages in order above Sign out and hides Switch theme.
    await WaitProfileLoadedAsync(page);
    await page.Locator("[data-qa=ProfileMenuTrigger]").ClickAsync();
    ILocator desktopMenuList = page.Locator(".twe-profile fluent-menu-list");
    await Assertions.Expect(desktopMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Profile", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(desktopMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Settings", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(desktopMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Agent links", Exact = true })).ToBeVisibleAsync();
#if postgres
    await Assertions.Expect(desktopMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Feedback", Exact = true })).ToBeVisibleAsync();
#endif
    await Assertions.Expect(page.Locator("[data-qa=ProfileThemeToggle]")).ToBeHiddenAsync();
    string[] visibleDesktopItems = await VisibleMenuItemLabelsAsync(desktopMenuList);
#if postgres
    visibleDesktopItems.ShouldBe(["Profile", "Settings", "Agent links", "Feedback", "Sign out"]);
#else
    visibleDesktopItems.ShouldBe(["Profile", "Settings", "Agent links", "Sign out"]);
#endif

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("home-1280-account-menu.png")
    });

    // Outside click dismisses the desktop account menu.
    await page.Locator("h1").ClickAsync();
    await Assertions.Expect(desktopMenuList).ToBeHiddenAsync();

    // Reopen and click a generated Account menu entry; navigates via RouteState.ChangeRoute.
    await page.Locator("[data-qa=ProfileMenuTrigger]").ClickAsync();
    await Assertions.Expect(desktopMenuList).ToBeVisibleAsync();
    await desktopMenuList.GetByRole(AriaRole.Menuitem, new() { Name = "Agent links", Exact = true }).ClickAsync();
    await Assertions.Expect(page).ToHaveURLAsync(AgentLinksRoute());
    await WaitInteractiveAsync(page);

    _ = graph;
  }

  private static Task<string[]> VisibleMenuItemLabelsAsync(ILocator menuList) =>
    menuList.EvaluateAsync<string[]>(
      "el => Array.from(el.querySelectorAll('fluent-menu-item')).filter(i => getComputedStyle(i).display !== 'none').map(i => i.textContent.trim())");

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

  private static Task WaitInteractiveAsync(IPage page) =>
    page.WaitForFunctionAsync
    (
      "() => { const e = document.querySelector('[data-qa=RenderMode]'); return e && e.dataset.mode !== 'Static'; }",
      null,
      new PageWaitForFunctionOptions { Timeout = 120_000 }
    );

  private static Task WaitMobileLayoutReadyAsync(IPage page) =>
    page.WaitForFunctionAsync
    (
      "() => { const layout = document.querySelector('.fluent-layout'); const menu = document.querySelector('[data-qa=NavMenuButton]'); return layout && layout.hasAttribute('mobile') && menu && getComputedStyle(menu).display !== 'none'; }",
      null,
      new PageWaitForFunctionOptions { Timeout = 30_000 }
    );

  private static Task WaitProfileLoadedAsync(IPage page) =>
    page.WaitForFunctionAsync
    (
      "() => { const name = document.querySelector('.profile-persona__name'); const img = document.querySelector('[data-qa=ProfileMenuTrigger] fluent-avatar img'); return Boolean(name && name.textContent && name.textContent.trim().length > 0 && (!img || (img.complete && img.naturalWidth > 0))); }",
      null,
      new PageWaitForFunctionOptions { Timeout = 30_000 }
    );

  private static Task WaitDrawerStateAsync(IPage page, bool open) =>
    page.WaitForFunctionAsync
    (
      open
        ? "() => { const d = document.querySelector('fluent-drawer[hamburger]'); return d && d.shadowRoot && d.shadowRoot.querySelector('dialog[open]') !== null; }"
        : "() => { const d = document.querySelector('fluent-drawer[hamburger]'); return !d || !d.shadowRoot || d.shadowRoot.querySelector('dialog[open]') === null; }",
      null,
      new PageWaitForFunctionOptions { Timeout = 15_000 }
    );

  private static Task<bool> IsFocusInsideDrawerAsync(IPage page) =>
    page.EvaluateAsync<bool>(
      "() => { const d = document.querySelector('fluent-drawer[hamburger]'); const a = document.activeElement; return Boolean(d && a && (a === d || d.contains(a))); }");

  private static Task<bool> IsFocusOnHamburgerAsync(IPage page) =>
    page.EvaluateAsync<bool>(
      "() => { const h = document.querySelector('[data-qa=NavMenuButton]'); const a = document.activeElement; return Boolean(h && a && (a === h || h.contains(a))); }");
}
