#region Purpose
// Browser proof that the shell breadcrumb is the page's location, and that the trail styles apply.
#endregion

#region Design
// Same host as the design-system catalog: in-process Web.Server, shared Chromium, en-US.
// The design system needs developer.access, so the first passkey account (Administrator) also
// receives Developer before any navigation. Ctrl-K lists each design-system part, so one case
// opens Color Tokens from the palette. Another opens Design System, then clicks Color Tokens.
// The trail must not keep Counter. A part-to-part click keeps one part crumb. The role editor
// crumb is the role name once the list has loaded. That case requires the Roles item to exist
// in the menu (not the Roles crumb, which uses the same href) and not be active, and the Admin
// group to be expanded. Computed color and margin read the isolated
// rules. The link color is the secondary role (--twe-link, which light mode resolves to
// --twe-secondary from the bound BrandOptions). The current crumb is --twe-ink-2, a neutral.
// The first crumb's focus ring must sit inside the trail list, which still ellipsizes.
#endregion

namespace BreadcrumbPlaywright_;

internal class Breadcrumb_Given_Wasm
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Breadcrumb_Given_Wasm>();

  public static Task Location_Trail_Should_Stay_The_Same_For_Every_Route_To_A_Page() =>
    Location_Trail_Should_Stay_The_Same_For_Every_Route_To_A_Page(configure: null);

  internal static async Task Location_Trail_Should_Stay_The_Same_For_Every_Route_To_A_Page(Action<IServiceCollection>? configure)
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(configure);
    BrandOptions brandOptions = BoundBrand.Read(hostGraph);
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();

    await SignInWithNewPasskeyAsync(page, browserContext);
    await GrantDeveloperAsync(hostGraph);

    await PlaywrightPageLoad.GotoAsync(page, "/DesignSystem/color-tokens");
    await ExpectTrailAsync(page, "Color Tokens", "Home", "Design System");
    await PlaywrightPageLoad.ReloadAsync(page);
    await ExpectTrailAsync(page, "Color Tokens", "Home", "Design System");
    await ExpectTrailStylesAsync(page, brandOptions);
    await ExpectFocusRingInsideTheTrailAsync(page);

    await page.Locator("[data-qa=DesignSystemPartLink][data-part=drawers]").ClickAsync();
    await page.WaitForURLAsync(
      static url => url.EndsWith("/DesignSystem/drawers", StringComparison.Ordinal),
      new PageWaitForURLOptions { Timeout = 30_000 });
    await ExpectTrailAsync(page, "Drawers", "Home", "Design System");

    await page.Locator("[data-qa=DesignSystemPartLink][data-part=color-tokens]").ClickAsync();
    await page.WaitForURLAsync(
      static url => url.EndsWith("/DesignSystem/color-tokens", StringComparison.Ordinal),
      new PageWaitForURLOptions { Timeout = 30_000 });
    await ExpectTrailAsync(page, "Color Tokens", "Home", "Design System");

    await PlaywrightPageLoad.GotoAsync(page, "/Counter");
    await OpenDesignSystemFromPaletteAsync(page);
    await ExpectTrailAsync(page, "Design System", "Home");
    await PlaywrightPageLoad.GotoAsync(page, "/Counter");
    await OpenPartFromPaletteAsync(page);
    await ExpectTrailAsync(page, "Color Tokens", "Home", "Design System");
    await page.Locator("[data-qa=DesignSystemPartLink][data-part=color-tokens]").ClickAsync();
    await page.WaitForURLAsync(
      static url => url.EndsWith("/DesignSystem/color-tokens", StringComparison.Ordinal),
      new PageWaitForURLOptions { Timeout = 30_000 });
    await ExpectTrailAsync(page, "Color Tokens", "Home", "Design System");
    (await page.Locator("[data-qa=Breadcrumb]").InnerTextAsync()).ShouldNotContain("Counter");

    await PlaywrightPageLoad.GotoAsync(page, "/Admin/Roles");
    ILocator administratorLocator = page.Locator("[data-qa=RoleDetail]").Filter(new LocatorFilterOptions { HasText = "Administrator" });
    await administratorLocator.ClickAsync();
    await page.WaitForURLAsync(
      static url => url.Contains("/Admin/Roles/", StringComparison.OrdinalIgnoreCase),
      new PageWaitForURLOptions { Timeout = 30_000 });
    await Assertions.Expect(page.Locator("[data-qa=BreadcrumbCurrent]")).ToHaveTextAsync
    (
      "Administrator",
      new LocatorAssertionsToHaveTextOptions { Timeout = 30_000 }
    );
    await ExpectTrailAsync(page, "Administrator", "Home", "Roles");
    ILocator rolesLinkLocator = page.Locator(".twe-nav-menu a[href='/Admin/Roles']");
    await Assertions.Expect(rolesLinkLocator).ToHaveCountAsync(1);
    string rolesClass = await rolesLinkLocator.GetAttributeAsync("class") ?? "";
    rolesClass.Split(' ', StringSplitOptions.RemoveEmptyEntries).ShouldNotContain("active");
    ILocator adminGroupLocator = page.Locator("button[aria-expanded='true']")
      .GetByText("Admin", new LocatorGetByTextOptions { Exact = true });
    await Assertions.Expect(adminGroupLocator).ToHaveCountAsync(1);
    await Assertions.Expect(adminGroupLocator).ToBeVisibleAsync();
  }

  private static async Task ExpectTrailAsync(IPage page, string current, params string[] links)
  {
    ILocator navLocator = page.Locator("[data-qa=Breadcrumb]");
    await Assertions.Expect(navLocator).ToHaveAttributeAsync("aria-label", "Breadcrumb");
    ILocator linkLocator = navLocator.Locator("[data-qa=BreadcrumbLink]");
    await Assertions.Expect(linkLocator).ToHaveCountAsync(links.Length);
    for (int index = 0; index < links.Length; index++)
    {
      await Assertions.Expect(linkLocator.Nth(index)).ToHaveTextAsync(links[index]);
    }

    ILocator currentLocator = navLocator.Locator("[data-qa=BreadcrumbCurrent]");
    await Assertions.Expect(currentLocator).ToHaveCountAsync(1);
    await Assertions.Expect(currentLocator).ToHaveTextAsync(current);
    await Assertions.Expect(currentLocator).ToHaveAttributeAsync("aria-current", "page");
  }

  private static async Task ExpectTrailStylesAsync(IPage page, BrandOptions brandOptions)
  {
    string linkColor = await page.EvaluateAsync<string>
    (
      "() => getComputedStyle(document.querySelector('[data-qa=Breadcrumb] a')).color"
    );
    linkColor.ShouldBe(BoundBrand.CssRgb(brandOptions.BrandTokenOptions.Secondary));

    string currentColor = await page.EvaluateAsync<string>
    (
      "() => getComputedStyle(document.querySelector('[data-qa=BreadcrumbCurrent]')).color"
    );
    currentColor.ShouldBe("rgb(59, 63, 77)");

    string marginBottom = await page.EvaluateAsync<string>
    (
      "() => getComputedStyle(document.querySelector('[data-qa=Breadcrumb]')).marginBottom"
    );
    marginBottom.ShouldBe("12px");
  }

  private static async Task ExpectFocusRingInsideTheTrailAsync(IPage page)
  {
    string within = await page.EvaluateAsync<string>(
      """
      () => {
        const link = document.querySelector('[data-qa=BreadcrumbLink]');
        link.focus({ focusVisible: true });
        const linkRect = link.getBoundingClientRect();
        const style = getComputedStyle(link);
        const width = parseFloat(style.outlineWidth) || 0;
        const offset = Math.max(parseFloat(style.outlineOffset) || 0, 0);
        const expand = width + offset;
        const list = link.closest('ol');
        const clip = list.getBoundingClientRect();
        const listStyle = getComputedStyle(list);
        const inside = linkRect.left - expand >= clip.left - 0.5
          && linkRect.top - expand >= clip.top - 0.5
          && linkRect.right + expand <= clip.right + 0.5
          && linkRect.bottom + expand <= clip.bottom + 0.5;
        return JSON.stringify({
          inside,
          overflow: listStyle.overflowX,
          textOverflow: listStyle.textOverflow,
          whiteSpace: listStyle.whiteSpace,
          outlineWidth: style.outlineWidth,
          outlineOffset: style.outlineOffset,
        });
      }
      """);
    using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(within);
    jsonDocument.RootElement.GetProperty("inside").GetBoolean().ShouldBeTrue(within);
    jsonDocument.RootElement.GetProperty("overflow").GetString().ShouldBe("hidden");
    jsonDocument.RootElement.GetProperty("textOverflow").GetString().ShouldBe("ellipsis");
    jsonDocument.RootElement.GetProperty("whiteSpace").GetString().ShouldBe("nowrap");
    jsonDocument.RootElement.GetProperty("outlineWidth").GetString().ShouldBe("2px");
    jsonDocument.RootElement.GetProperty("outlineOffset").GetString().ShouldBe("2px");
  }

  private static async Task OpenDesignSystemFromPaletteAsync(IPage page)
  {
    ILocator inputLocator = page.Locator("[data-qa=CommandPaletteInput]");
    bool opened = false;
    for (int attempt = 0; attempt < 20 && !opened; attempt++)
    {
      await page.Keyboard.PressAsync("Control+k");
      try
      {
        await inputLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 2_000, State = WaitForSelectorState.Visible });
        opened = true;
      }
      catch (TimeoutException)
      {
        await page.Keyboard.PressAsync("Escape");
      }
    }

    opened.ShouldBeTrue("Ctrl-K did not open the palette");
    await inputLocator.FillAsync("design system");
    ILocator activeLocator = page.Locator(".twe-palette__row--active");
    await Assertions.Expect(activeLocator.Locator(".twe-palette__kind")).ToHaveTextAsync
    (
      "Page",
      new LocatorAssertionsToHaveTextOptions { Timeout = 10_000 }
    );
    await Assertions.Expect(activeLocator.Locator(".twe-palette__name")).ToHaveTextAsync
    (
      "Design System",
      new LocatorAssertionsToHaveTextOptions { Timeout = 10_000 }
    );
    await inputLocator.PressAsync("Enter");
    await page.WaitForURLAsync(
      static url => url.EndsWith("/DesignSystem", StringComparison.Ordinal),
      new PageWaitForURLOptions { Timeout = 30_000 });
  }

  private static async Task OpenPartFromPaletteAsync(IPage page)
  {
    ILocator inputLocator = page.Locator("[data-qa=CommandPaletteInput]");
    bool opened = false;
    for (int attempt = 0; attempt < 20 && !opened; attempt++)
    {
      await page.Keyboard.PressAsync("Control+k");
      try
      {
        await inputLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 2_000, State = WaitForSelectorState.Visible });
        opened = true;
      }
      catch (TimeoutException)
      {
        await page.Keyboard.PressAsync("Escape");
      }
    }

    opened.ShouldBeTrue("Ctrl-K did not open the palette");
    await inputLocator.FillAsync("color tokens");
    ILocator activeLocator = page.Locator(".twe-palette__row--active");
    await Assertions.Expect(activeLocator.Locator(".twe-palette__name")).ToHaveTextAsync(
      "Design System: Color Tokens",
      new LocatorAssertionsToHaveTextOptions { Timeout = 10_000 });
    await inputLocator.PressAsync("Enter");
    await page.WaitForURLAsync(
      static url => url.EndsWith("/DesignSystem/color-tokens", StringComparison.Ordinal),
      new PageWaitForURLOptions { Timeout = 30_000 });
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
