#region Purpose
// Browser proof that Profile loads the server profile, Cancel restores it, and Save keeps the new name.
#endregion

#region Design
// In-process Web.Server, shared Chromium, en-US, a virtual passkey. The first account is
// Administrator and can open /Profile. Create-if-missing answers a generated name with en-US / US / system,
// so the form shows those values without the page inventing them. Cancel copies the snapshot
// back. Save writes the display name, the shell card updates, and a reload still shows it.
#endregion

namespace ProfileEditPlaywright_;

internal partial class ProfileEdit_Given_Wasm
{
  [System.Text.RegularExpressions.GeneratedRegex(@"^[A-Z][a-z]+ [A-Z][a-z]+ [0-9]{4}$")]
  internal static partial System.Text.RegularExpressions.Regex GeneratedName();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ProfileEdit_Given_Wasm>();

  public static async Task SaveAndCancel_Should_KeepTheServerSnapshot()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync();
    hostGraph.WebTestServerApplication.ShouldNotBeNull();

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();

    await DrawerCloseAsserts.SignInWithNewPasskeyAsync(page, browserContext);
    await PlaywrightPageLoad.GotoAsync(page, "/Profile");

    ILocator displayNameLocator = page.Locator("[data-qa=ProfileDisplayName] input");
    await Assertions.Expect(displayNameLocator).ToHaveValueAsync(
      ProfileEditPlaywright_.ProfileEdit_Given_Wasm.GeneratedName(),
      new LocatorAssertionsToHaveValueOptions { Timeout = 30_000 });
    await Assertions.Expect(page.Locator("[data-qa=ProfileEmail] input")).ToHaveValueAsync("");

    string language = await ControlTextAsync(page.Locator("[data-qa=ProfileLanguage]"));
    (language.Contains("en-US", StringComparison.Ordinal) ||
      language.Contains("English (United States)", StringComparison.Ordinal))
      .ShouldBeTrue(language);
    string region = await ControlTextAsync(page.Locator("[data-qa=ProfileRegion]"));
    (region.Contains("United States", StringComparison.Ordinal) ||
      region.Contains("US", StringComparison.Ordinal))
      .ShouldBeTrue(region);
    string theme = await ControlTextAsync(page.Locator("[data-qa=ProfileTheme]"));
    theme.ShouldContain("System");

    string originalName = await displayNameLocator.InputValueAsync();
    await displayNameLocator.FillAsync("Temporary");
    await page.Locator("[data-qa=ProfileCancel]").ClickAsync();
    await Assertions.Expect(displayNameLocator).ToHaveValueAsync(
      originalName,
      new LocatorAssertionsToHaveValueOptions { Timeout = 10_000 });

    await displayNameLocator.FillAsync("Ada Lovelace");
    await page.Locator("[data-qa=ProfileSave]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=ShellUserCard]")).ToContainTextAsync(
      "Ada Lovelace",
      new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });

    await PlaywrightPageLoad.ReloadAsync(page);
    await Assertions.Expect(displayNameLocator).ToHaveValueAsync(
      "Ada Lovelace",
      new LocatorAssertionsToHaveValueOptions { Timeout = 30_000 });
    await Assertions.Expect(page.Locator("[data-qa=ShellUserCard]")).ToContainTextAsync("Ada Lovelace");
  }

  private static async Task<string> ControlTextAsync(ILocator rootLocator)
  {
    await rootLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    ILocator inputLocator = rootLocator.Locator("input");
    string value = await inputLocator.CountAsync() > 0 ? await inputLocator.First.InputValueAsync() : "";
    string text = await rootLocator.InnerTextAsync();
    return value + "\n" + text;
  }
}
