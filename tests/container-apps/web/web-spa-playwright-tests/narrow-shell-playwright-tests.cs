#region Purpose
// Browser proof: below 880px the app shell shows a menu button that
// opens NavMenu in FluentUI v5's modal drawer and a 360px header that fits in one row with 44x44
// touch targets, while 1280px keeps the full desktop sidebar and header unchanged; in both
// viewports NavMenu omits the Account-placement pages (Profile, Settings, Agent links, Feedback),
// the Profile account menu renders those generated entries in declared Order above hand-written
// actions, and the shell footer renders NavPlacement.Footer links (Feedback when signed in with
// permission, omitted when signed out) with no horizontal scroll or content overlap.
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
// Also verifies signed-out 360x800 shows only hand-written Switch theme and Sign-in in the account menu
// and renders every named footer icon while keeping the render mode badge in its left corner.
// At 1280x800: verifies the 240px desktop sidebar (showing Home and omitting the four Account
// pages), BrandOptions.LogoSrc, Ctrl-K search field, desktop ThemeToggle, hidden mobile controls,
// open account menu order (Profile, Settings, Agent links, plus Feedback when postgres is enabled,
// above Sign out with Switch theme hidden), outside-click dismissal of the desktop account menu,
// navigation via RouteState.ChangeRoute when clicking Agent links, and the footer
// NavPlacement.Footer link row (Feedback when signed in with postgres, omitted when signed out,
// clicking Feedback navigates via RouteState.ChangeRoute, render mode badge keeps its place,
// zero horizontal overflow and no overlap with page content at both 360px and 1280px).
// Screenshots go to test output via PlaywrightScreenshot.PathFor.
// Phone_360px_Header_Drawer_And_ProfileMenu_Should_Work: M2: Page title wraps instead of clipping past the right edge of the 360px viewport.
#endregion

namespace NarrowShellPlaywright_;

using static NarrowShellPlaywright_.NarrowShellLayoutMetrics;

internal partial class NarrowShell_Given_PhoneAndDesktop
{
  [GeneratedRegex("/Counter$", RegexOptions.IgnoreCase)]
  private static partial Regex CounterRoute();

  [GeneratedRegex("/AgentLinks$", RegexOptions.IgnoreCase)]
  private static partial Regex AgentLinksRoute();

  [GeneratedRegex("/Feedback$", RegexOptions.IgnoreCase)]
  private static partial Regex FeedbackRoute();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<NarrowShell_Given_PhoneAndDesktop>();

  public static Task Phone_360px_Header_Drawer_And_ProfileMenu_Should_Work() =>
    Phone_360px_Header_Drawer_And_ProfileMenu_Should_Work(configure: null);

  internal static async Task Phone_360px_Header_Drawer_And_ProfileMenu_Should_Work(Action<IServiceCollection>? configure)
  {
    await using HostGraph hostGraph = await CreateHostAsync(configure);
    BrandOptions brandOptions = BoundBrand.Read(hostGraph);
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;

    await using IBrowserContext phoneBrowserContext = await NewContextAsync(browser, 360, 800);
    IPage page = await phoneBrowserContext.NewPageAsync();
    await FeedbackAttachmentTestFixture.SignInWithNewPasskeyAsync(page, phoneBrowserContext);
    await DesignSystemCatalog_Given_Wasm.GrantDeveloperAsync(hostGraph);
    await GotoAsync(page, "/");
    await WaitInteractiveAsync(page);
    await WaitMobileLayoutReadyAsync(page);
    await WaitProfileLoadedAsync(page);

    HeaderLayout headerLayout = await MeasurePhoneHeaderAsync(page);
    Console.WriteLine($"[552 phone-360] {headerLayout}");
    headerLayout.ScrollWidth.ShouldBeLessThanOrEqualTo(360, "360px page has horizontal overflow");
    headerLayout.MenuVisible.ShouldBeTrue("menu button should be visible at 360px");
    headerLayout.MenuLeft.ShouldBeGreaterThanOrEqualTo(0);
    headerLayout.MenuRight.ShouldBeLessThanOrEqualTo(360);
    headerLayout.MenuWidth.ShouldBeGreaterThanOrEqualTo(44, "menu touch target width");
    headerLayout.MenuHeight.ShouldBeGreaterThanOrEqualTo(44, "menu touch target height");

    headerLayout.LogoVisible.ShouldBeTrue("logo mark should be visible at 360px");
    headerLayout.LogoCurrentSrc.ShouldContain(brandOptions.Icon192Src, Case.Insensitive, "narrow header should swap to BrandOptions.Icon192Src");
    headerLayout.LogoWidth.ShouldBeLessThanOrEqualTo(40, "narrow header should use the compact icon mark");
    headerLayout.LogoRight.ShouldBeLessThanOrEqualTo(360);

    headerLayout.SearchFieldVisible.ShouldBeFalse("Ctrl-K search field should be hidden below 880px");
    headerLayout.SearchButtonVisible.ShouldBeTrue("search icon button should be visible at 360px");
    headerLayout.SearchButtonWidth.ShouldBeGreaterThanOrEqualTo(44, "search touch target width");
    headerLayout.SearchButtonHeight.ShouldBeGreaterThanOrEqualTo(44, "search touch target height");
    headerLayout.SearchButtonRight.ShouldBeLessThanOrEqualTo(360);
    headerLayout.VisibleHeaderText.ShouldNotContain("Ctrl-K");

    headerLayout.AskVisible.ShouldBeTrue("Ask button should be visible at 360px");
    headerLayout.AskWidth.ShouldBeGreaterThanOrEqualTo(44, "Ask touch target width");
    headerLayout.AskHeight.ShouldBeGreaterThanOrEqualTo(44, "Ask touch target height");
    headerLayout.AskRight.ShouldBeLessThanOrEqualTo(360);

    headerLayout.DesktopThemeVisible.ShouldBeFalse("desktop theme toggle should be hidden below 880px");

    headerLayout.ProfileVisible.ShouldBeTrue("profile menu trigger should be visible at 360px");
    headerLayout.ProfileWidth.ShouldBeGreaterThanOrEqualTo(44, "profile touch target width");
    headerLayout.ProfileHeight.ShouldBeGreaterThanOrEqualTo(44, "profile touch target height");
    headerLayout.ProfileRight.ShouldBeLessThanOrEqualTo(360);

    headerLayout.MenuTop.ShouldBeGreaterThanOrEqualTo(headerLayout.AppBarTop - 1);
    headerLayout.ProfileBottom.ShouldBeLessThanOrEqualTo(headerLayout.AppBarBottom + 1);

    bool titleFits = await page.EvaluateAsync<bool>(
      "() => { const h1 = document.querySelector('h1.twe-page__title'); if (!h1) return false; const r = h1.getBoundingClientRect(); return r.right <= 360 && h1.scrollWidth <= h1.clientWidth + 1; }");
    titleFits.ShouldBeTrue("360px page title should wrap inside the viewport without clipping");

    FooterLayout phoneFooterLayout = await MeasureFooterAsync(page);
    Console.WriteLine($"[557 phone-360 signed-in footer] {phoneFooterLayout}");
    phoneFooterLayout.DocumentScrollWidth.ShouldBeLessThanOrEqualTo(360, "360px page with footer links has horizontal overflow");
    phoneFooterLayout.FooterScrollWidth.ShouldBeLessThanOrEqualTo(phoneFooterLayout.FooterClientWidth + 1, "360px footer should not scroll sideways");
    phoneFooterLayout.ContentBottom.ShouldBeLessThanOrEqualTo(phoneFooterLayout.FooterTop + 1, "360px footer must not cover page content");
    phoneFooterLayout.ModeWidth.ShouldBeGreaterThan(0, "render mode badge should remain visible");
    phoneFooterLayout.HasNav.ShouldBeTrue("signed-in principal should see footer nav");
    phoneFooterLayout.NavFlexWrap.ShouldBe("wrap", "footer links should wrap cleanly on narrow screens");
#if postgres
    phoneFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Text).ShouldBe(["Feedback", "Site map"]);
    phoneFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Href).ShouldBe(["/Feedback", "/SiteMap"]);
#else
    phoneFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Text).ShouldBe(["Site map"]);
    phoneFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Href).ShouldBe(["/SiteMap"]);
#endif
    phoneFooterLayout.Links.ShouldAllBe(static footerLinkBox => footerLinkBox.Left >= 0 && footerLinkBox.Right <= 360, "footer links must stay inside 360px");

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("footer-360-signed-in.png")
    });

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("time-warp-page.png")
    });

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("page-title-bar.png"),
      Clip = new Clip { X = 0, Y = 0, Width = 360, Height = 260 },
    });

    ILocator searchButtonLocator = page.GetByRole(AriaRole.Button, new() { Name = "Search pages and commands", Exact = true });
    await Assertions.Expect(searchButtonLocator).ToBeVisibleAsync();
    await searchButtonLocator.ClickAsync();
    ILocator paletteLocator = page.Locator("[data-qa=CommandPalette]");
    await Assertions.Expect(paletteLocator).ToBeVisibleAsync();
    await page.Keyboard.PressAsync("Escape");
    await Assertions.Expect(paletteLocator).ToBeHiddenAsync();

    ILocator hamburgerHostLocator = page.Locator("[data-qa=NavMenuButton]");
    ILocator menuButtonLocator = hamburgerHostLocator.GetByRole(AriaRole.Button, new() { Name = "Open navigation menu", Exact = true });
    await Assertions.Expect(hamburgerHostLocator).ToHaveAttributeAsync("aria-expanded", "false");
    await menuButtonLocator.ClickAsync();
    await WaitDrawerStateAsync(page, open: true);
    await Assertions.Expect(hamburgerHostLocator).ToHaveAttributeAsync("aria-expanded", "true");
    (await IsFocusInsideDrawerAsync(page)).ShouldBeTrue("focus should move into the drawer on open");
    (await page.EvaluateAsync<string?>("() => localStorage.getItem('twe.shellNav')")).ShouldBeNull("drawer must not touch twe.shellNav");

    ILocator drawerLocator = page.Locator("fluent-drawer[hamburger]");
    await Assertions.Expect(drawerLocator.GetByRole(AriaRole.Link, new() { Name = "Home", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(drawerLocator.GetByRole(AriaRole.Link, new() { Name = "Profile", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(drawerLocator.GetByRole(AriaRole.Link, new() { Name = "Settings", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(drawerLocator.GetByRole(AriaRole.Link, new() { Name = "Agent links", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(drawerLocator.GetByRole(AriaRole.Link, new() { Name = "Feedback", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(drawerLocator.Locator("[data-qa=ShellUserCard]")).ToBeVisibleAsync();
    ILocator demosCategoryLocator = drawerLocator.GetByRole(AriaRole.Button, new() { Name = "Demos", Exact = true });
    if (await demosCategoryLocator.CountAsync() > 0)
    {
      await demosCategoryLocator.ClickAsync();
    }

    await Assertions.Expect(drawerLocator.GetByRole(AriaRole.Link, new() { Name = "Counter", Exact = true })).ToBeVisibleAsync();

    await page.WaitForFunctionAsync(
      "() => { const d = document.querySelector('fluent-drawer[hamburger]'); return d && d.getAnimations({ subtree: true }).every(a => a.playState !== 'running'); }",
      null,
      new PageWaitForFunctionOptions { Timeout = 5_000 });

    DrawerHeaderMetrics drawerHeaderMetrics = await MeasureDrawerHeaderAsync(page);
    Console.WriteLine($"[552 drawer-header] {drawerHeaderMetrics}");
    drawerHeaderMetrics.DialogScrollLeft.ShouldBe(0, "drawer dialog should not scroll horizontally");
    Math.Abs(drawerHeaderMetrics.TitleLeft - drawerHeaderMetrics.HomeIconLeft).ShouldBeLessThanOrEqualTo(2, "drawer title should align with nav item icons");
    drawerHeaderMetrics.CloseRight.ShouldBeLessThanOrEqualTo(drawerHeaderMetrics.DialogRight, "close button should stay inside the drawer");

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("home-360-drawer.png")
    });

    await page.Keyboard.PressAsync("Escape");
    await WaitDrawerStateAsync(page, open: false);
    await Assertions.Expect(hamburgerHostLocator).ToHaveAttributeAsync("aria-expanded", "false");
    (await IsFocusOnHamburgerAsync(page)).ShouldBeTrue("focus should return to the menu button after Escape");

    await menuButtonLocator.ClickAsync();
    await WaitDrawerStateAsync(page, open: true);
    await page.Mouse.ClickAsync(340, 400);
    await WaitDrawerStateAsync(page, open: false);
    await Assertions.Expect(hamburgerHostLocator).ToHaveAttributeAsync("aria-expanded", "false");
    (await IsFocusOnHamburgerAsync(page)).ShouldBeTrue("focus should return to the menu button after backdrop tap");

    await menuButtonLocator.ClickAsync();
    await WaitDrawerStateAsync(page, open: true);
    ILocator counterLinkLocator = drawerLocator.GetByRole(AriaRole.Link, new() { Name = "Counter", Exact = true });
    if (!await counterLinkLocator.IsVisibleAsync())
    {
      await drawerLocator.GetByRole(AriaRole.Button, new() { Name = "Demos", Exact = true }).ClickAsync();
    }

    await counterLinkLocator.ClickAsync();
    await Assertions.Expect(page).ToHaveURLAsync(CounterRoute());
    await WaitInteractiveAsync(page);
    await WaitDrawerStateAsync(page, open: false);
    await Assertions.Expect(page.Locator("[data-qa=NavMenuButton]")).ToHaveAttributeAsync("aria-expanded", "false");

    ILocator profileTriggerLocator = page.Locator("[data-qa=ProfileMenuTrigger]");
    await profileTriggerLocator.ClickAsync();
    ILocator profileMenuListLocator = page.Locator(".twe-profile fluent-menu-list");
    await Assertions.Expect(profileMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Profile", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(profileMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Settings", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(profileMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Agent links", Exact = true })).ToBeVisibleAsync();
#if postgres
    await Assertions.Expect(profileMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Feedback", Exact = true })).ToBeVisibleAsync();
#endif
    await Assertions.Expect(profileMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Switch theme", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(profileMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Sign out", Exact = true })).ToBeVisibleAsync();

    string[] visiblePhoneItems = await VisibleMenuItemLabelsAsync(profileMenuListLocator);
#if postgres
    visiblePhoneItems.ShouldBe(["Profile", "Settings", "Agent links", "Feedback", "Switch theme", "Sign out"]);
#else
    visiblePhoneItems.ShouldBe(["Profile", "Settings", "Agent links", "Switch theme", "Sign out"]);
#endif

    double menuRight = await profileMenuListLocator.EvaluateAsync<double>("el => el.getBoundingClientRect().right");
    double menuLeft = await profileMenuListLocator.EvaluateAsync<double>("el => el.getBoundingClientRect().left");
    menuLeft.ShouldBeGreaterThanOrEqualTo(0, "profile menu clipped past left edge");
    menuRight.ShouldBeLessThanOrEqualTo(360, "profile menu clipped past right edge");

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("profile.png")
    });

    await profileMenuListLocator.Locator("[data-qa=ProfileThemeToggle]").ClickAsync();
    await page.WaitForFunctionAsync(
      "() => document.body.getAttribute('data-theme') === 'dark'",
      null,
      new PageWaitForFunctionOptions { Timeout = 15_000 });

    await using IBrowserContext signedOutBrowserContext = await NewContextAsync(browser, 360, 800);
    IPage signedOutPage = await signedOutBrowserContext.NewPageAsync();
    FooterIcon[] footerIcons = Enum.GetValues<FooterIcon>();
    GetFooterLinks.Response footerResponse = new([.. footerIcons.Select(footerIcon =>
      new FooterLink(footerIcon.ToString(), $"https://example.org/{footerIcon}", footerIcon))]);
    await signedOutPage.RouteAsync("**/api/settings/footer-links*", route => route.FulfillAsync(new()
    {
      ContentType = "application/json",
      Body = JsonSerializer.Serialize(footerResponse, ContractSerializationDefaults.JsonSerializerOptions)
    }));
    await GotoAsync(signedOutPage, "/");
    await WaitInteractiveAsync(signedOutPage);
    await WaitMobileLayoutReadyAsync(signedOutPage);
    foreach (FooterIcon footerIcon in footerIcons)
    {
      await Assertions.Expect(signedOutPage.Locator($".footer-icons a[aria-label='{footerIcon}'] svg")).ToBeVisibleAsync();
    }

    bool aligned = await signedOutPage.Locator(".twe-footer__version").EvaluateAsync<bool>(
      """
      version => {
        const box = version.getBoundingClientRect();
        const nav = document.querySelector('[data-qa=FooterNav]').getBoundingClientRect();
        const icons = document.querySelector('.footer-icons').getBoundingClientRect();
        return box.top < nav.bottom && box.bottom > nav.top && Math.abs(box.right - icons.right) <= 1 && icons.top >= box.bottom;
      }
      """);
    aligned.ShouldBeTrue("the version belongs at the right of the navigation row above the footer icons");
    FooterLayout signedOutPhoneFooterLayout = await MeasureFooterAsync(signedOutPage);
    Console.WriteLine($"[557 phone-360 signed-out footer] {signedOutPhoneFooterLayout}");
    signedOutPhoneFooterLayout.DocumentScrollWidth.ShouldBeLessThanOrEqualTo(360);
    signedOutPhoneFooterLayout.FooterScrollWidth.ShouldBeLessThanOrEqualTo(signedOutPhoneFooterLayout.FooterClientWidth + 1);
    signedOutPhoneFooterLayout.ContentBottom.ShouldBeLessThanOrEqualTo(signedOutPhoneFooterLayout.FooterTop + 1);
    signedOutPhoneFooterLayout.HasNav.ShouldBeTrue("signed-out principal should see public footer nav");
    signedOutPhoneFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Text).ShouldBe(["Site map"]);
    signedOutPhoneFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Href).ShouldBe(["/SiteMap"]);
    signedOutPhoneFooterLayout.ModeWidth.ShouldBeGreaterThan(0, "render mode badge keeps its place when signed out");
    Math.Abs(signedOutPhoneFooterLayout.ModeLeft - phoneFooterLayout.ModeLeft).ShouldBeLessThanOrEqualTo(2, "render mode badge keeps its horizontal position");

    await signedOutPage.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("footer-360-signed-out.png")
    });

    await signedOutPage.Locator("[data-qa=ProfileMenuTrigger]").ClickAsync();
    ILocator signedOutMenuLocator = signedOutPage.Locator(".twe-profile fluent-menu-list");
    await Assertions.Expect(signedOutMenuLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Sign-in", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(signedOutMenuLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Switch theme", Exact = true })).ToBeVisibleAsync();
    (await VisibleMenuItemLabelsAsync(signedOutMenuLocator)).ShouldBe(["Switch theme", "Sign-in"]);

    _ = hostGraph;
  }

  public static Task Desktop_1280px_Should_Keep_Full_Sidebar_And_Header_Unchanged() =>
    Desktop_1280px_Should_Keep_Full_Sidebar_And_Header_Unchanged(configure: null);

  internal static async Task Desktop_1280px_Should_Keep_Full_Sidebar_And_Header_Unchanged(Action<IServiceCollection>? configure)
  {
    await using HostGraph hostGraph = await CreateHostAsync(configure);
    BrandOptions brandOptions = BoundBrand.Read(hostGraph);
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;

    await using IBrowserContext desktopBrowserContext = await NewContextAsync(browser, 1280, 800);
    IPage page = await desktopBrowserContext.NewPageAsync();
    await FeedbackAttachmentTestFixture.SignInWithNewPasskeyAsync(page, desktopBrowserContext);
    await DesignSystemCatalog_Given_Wasm.GrantDeveloperAsync(hostGraph);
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
    logoSrc.ShouldContain(brandOptions.LogoSrc, Case.Insensitive, "desktop should render BrandOptions.LogoSrc");

    ILocator sidebarLocator = page.Locator(".fluent-layout-item[area=nav]");
    await Assertions.Expect(sidebarLocator.GetByRole(AriaRole.Link, new() { Name = "Home", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(sidebarLocator.GetByRole(AriaRole.Link, new() { Name = "Profile", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(sidebarLocator.GetByRole(AriaRole.Link, new() { Name = "Settings", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(sidebarLocator.GetByRole(AriaRole.Link, new() { Name = "Agent links", Exact = true })).ToHaveCountAsync(0);
    await Assertions.Expect(sidebarLocator.GetByRole(AriaRole.Link, new() { Name = "Feedback", Exact = true })).ToHaveCountAsync(0);

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("home-1280.png")
    });

    await WaitProfileLoadedAsync(page);

    FooterLayout desktopFooterLayout = await MeasureFooterAsync(page);
    Console.WriteLine($"[557 desktop-1280 signed-in footer] {desktopFooterLayout}");
    desktopFooterLayout.FooterScrollWidth.ShouldBeLessThanOrEqualTo(desktopFooterLayout.FooterClientWidth + 1);
    desktopFooterLayout.ContentBottom.ShouldBeLessThanOrEqualTo(desktopFooterLayout.FooterTop + 1);
    desktopFooterLayout.ModeWidth.ShouldBeGreaterThan(0);
    desktopFooterLayout.HasNav.ShouldBeTrue("signed-in principal should see footer nav");
#if postgres
    desktopFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Text).ShouldBe(["Feedback", "Site map"]);
    desktopFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Href).ShouldBe(["/Feedback", "/SiteMap"]);
#else
    desktopFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Text).ShouldBe(["Site map"]);
    desktopFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Href).ShouldBe(["/SiteMap"]);
#endif

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("footer-1280-signed-in.png")
    });

    await page.Locator("[data-qa=ProfileMenuTrigger]").ClickAsync();
    ILocator desktopMenuListLocator = page.Locator(".twe-profile fluent-menu-list");
    await Assertions.Expect(desktopMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Profile", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(desktopMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Settings", Exact = true })).ToBeVisibleAsync();
    await Assertions.Expect(desktopMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Agent links", Exact = true })).ToBeVisibleAsync();
#if postgres
    await Assertions.Expect(desktopMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Feedback", Exact = true })).ToBeVisibleAsync();
#endif
    await Assertions.Expect(page.Locator("[data-qa=ProfileThemeToggle]")).ToBeHiddenAsync();
    string[] visibleDesktopItems = await VisibleMenuItemLabelsAsync(desktopMenuListLocator);
#if postgres
    visibleDesktopItems.ShouldBe(["Profile", "Settings", "Agent links", "Feedback", "Sign out"]);
#else
    visibleDesktopItems.ShouldBe(["Profile", "Settings", "Agent links", "Sign out"]);
#endif

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("home-1280-account-menu.png")
    });

    await page.Locator("h1").ClickAsync();
    await Assertions.Expect(desktopMenuListLocator).ToBeHiddenAsync();

    await page.Locator("[data-qa=ProfileMenuTrigger]").ClickAsync();
    await Assertions.Expect(desktopMenuListLocator).ToBeVisibleAsync();
    await desktopMenuListLocator.GetByRole(AriaRole.Menuitem, new() { Name = "Agent links", Exact = true }).ClickAsync();
    await Assertions.Expect(page).ToHaveURLAsync(AgentLinksRoute());
    await WaitInteractiveAsync(page);

#if postgres
    ILocator footerFeedbackLinkLocator = page.Locator("[data-qa=FooterNav]").GetByRole(AriaRole.Link, new() { Name = "Feedback", Exact = true });
    await Assertions.Expect(footerFeedbackLinkLocator).ToBeVisibleAsync();
    await footerFeedbackLinkLocator.ClickAsync();
    await Assertions.Expect(page).ToHaveURLAsync(FeedbackRoute());
    await WaitInteractiveAsync(page);
    await WaitProfileLoadedAsync(page);
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("feedback-1280.png")
    });

#endif
    await using IBrowserContext desktopSignedOutBrowserContext = await NewContextAsync(browser, 1280, 800);
    IPage desktopSignedOutPage = await desktopSignedOutBrowserContext.NewPageAsync();
    await GotoAsync(desktopSignedOutPage, "/");
    await WaitInteractiveAsync(desktopSignedOutPage);
    FooterLayout signedOutDesktopFooterLayout = await MeasureFooterAsync(desktopSignedOutPage);
    Console.WriteLine($"[557 desktop-1280 signed-out footer] {signedOutDesktopFooterLayout}");
    signedOutDesktopFooterLayout.HasNav.ShouldBeTrue("signed-out desktop principal should see public footer nav");
    signedOutDesktopFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Text).ShouldBe(["Site map"]);
    signedOutDesktopFooterLayout.Links.Select(static footerLinkBox => footerLinkBox.Href).ShouldBe(["/SiteMap"]);
    signedOutDesktopFooterLayout.ModeWidth.ShouldBeGreaterThan(0);
    Math.Abs(signedOutDesktopFooterLayout.ModeLeft - desktopFooterLayout.ModeLeft).ShouldBeLessThanOrEqualTo(2, "render mode badge keeps its horizontal position");

    await desktopSignedOutPage.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<NarrowShell_Given_PhoneAndDesktop>("footer-1280-signed-out.png")
    });

    _ = hostGraph;
  }

  private static Task<HostGraph> CreateHostAsync(Action<IServiceCollection>? configure = null) =>
    HostGraphFactory.CreateWebAsync(serviceCollection =>
    {
      serviceCollection.AddSingleton<IOptions<BlazorSettings>>(Options.Create(new BlazorSettings
      {
        RenderMode = TimeWarp.Architecture.Configuration.RenderMode.InteractiveWebAssembly,
        Prerender = true,
      }));
      configure?.Invoke(serviceCollection);
    });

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
