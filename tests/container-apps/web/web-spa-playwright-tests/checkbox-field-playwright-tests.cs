#region Purpose
// Browser proof that CheckboxField aligns the label beside the box, indents the hint under the
// label, toggles on label click, and renders cleanly on Profile, Admin/Authentication, Feedback,
// and DesignSystem/checkboxes.
#endregion

#region Design
// In-process Web.Server, shared Chromium, en-US, virtual passkey (first account is Administrator,
// then granted Developer for /DesignSystem). Saves screenshots via PlaywrightScreenshot.PathFor
// into the test bin output (never kanban/). Saving a profile email enables EmailCopyAvailable so
// /Feedback renders its "Email me a copy" CheckboxField too.
#endregion

namespace CheckboxFieldPlaywright_;

internal class CheckboxField_Given_Wasm
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CheckboxField_Given_Wasm>();

  public static async Task Checkbox_Label_Should_Align_Beside_Box_And_Toggle_On_Click()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(serviceEndpoints: new Dictionary<string, string?>(WebTestServerApplication.HttpsServiceEndpoints)
    {
      ["Authentication:Entra:ClientId"] = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
      ["Authentication:Entra:TenantId"] = "11111111-2222-3333-4444-555555555555"
    });
    hostGraph.WebTestServerApplication.ShouldNotBeNull();

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();

    await DrawerCloseAsserts.SignInWithNewPasskeyAsync(page, browserContext);
    await DesignSystemCatalog_Given_Wasm.GrantDeveloperAsync(hostGraph);

    await PlaywrightPageLoad.GotoAsync(page, "/Profile");
    await Assertions.Expect(page.Locator("[data-qa=ProfileDisplayName] input")).ToHaveValueAsync(
      ProfileEditPlaywright_.ProfileEdit_Given_Wasm.GeneratedName(),
      new LocatorAssertionsToHaveValueOptions { Timeout = 30_000 });

    ILocator profileNotificationsLocator = page.Locator("[data-ask-tag-label='Notifications']");
    await profileNotificationsLocator.ScrollIntoViewIfNeededAsync();
    await AssertLabelBesideBoxAsync(profileNotificationsLocator);

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("profile-page.png"),
      FullPage = true,
    });

    bool beforeProfile = await IsCheckedAsync(profileNotificationsLocator);
    await profileNotificationsLocator.Locator("label[slot='label']").ClickAsync();
    await ExpectCheckedAsync(profileNotificationsLocator, !beforeProfile);
    await profileNotificationsLocator.Locator("label[slot='label']").ClickAsync();
    await ExpectCheckedAsync(profileNotificationsLocator, beforeProfile);

    await page.Locator("[data-qa=ProfileDisplayName] input").FillAsync("Ada Lovelace");
    await page.Locator("[data-qa=ProfileEmail] input").FillAsync("ada@example.test");
    await page.Locator("[data-qa=ProfileSave]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=ShellUserCard]")).ToContainTextAsync(
      "Ada Lovelace",
      new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });

    await PlaywrightPageLoad.GotoAsync(page, "/Admin/Authentication");
    ILocator authSectionLocator = page.Locator("[data-qa=AuthenticationSettings]");
    await Assertions.Expect(authSectionLocator).ToHaveAttributeAsync(
      "data-entra-allow-bootstrap",
      "false",
      new LocatorAssertionsToHaveAttributeOptions { Timeout = 30_000 });
    await Assertions.Expect(page.Locator("[data-qa=AuthenticationSave]")).ToBeEnabledAsync(
      new LocatorAssertionsToBeEnabledOptions { Timeout = 30_000 });

    ILocator offerSignInLocator = page.Locator("[data-ask-tag-label='Offer Microsoft 365 sign-in']");
    ILocator allowBootstrapLocator = page.Locator("[data-ask-tag-label='Let new people create an account with Microsoft 365']");
    await AssertLabelBesideBoxAsync(offerSignInLocator);
    await AssertLabelBesideBoxAsync(allowBootstrapLocator);
    await offerSignInLocator.ScrollIntoViewIfNeededAsync();

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("authentication-page.png"),
      FullPage = true,
    });

    await allowBootstrapLocator.Locator("label[slot='label']").ClickAsync();
    await Assertions.Expect(authSectionLocator).ToHaveAttributeAsync(
      "data-entra-allow-bootstrap",
      "true",
      new LocatorAssertionsToHaveAttributeOptions { Timeout = 10_000 });
    await allowBootstrapLocator.Locator("label[slot='label']").ClickAsync();
    await Assertions.Expect(authSectionLocator).ToHaveAttributeAsync(
      "data-entra-allow-bootstrap",
      "false",
      new LocatorAssertionsToHaveAttributeOptions { Timeout = 10_000 });
#if postgres

    await PlaywrightPageLoad.GotoAsync(page, "/Feedback");
    ILocator emailCopyLocator = page.Locator("[data-qa=FeedbackEmailCopy]");
    await AssertLabelBesideBoxAsync(emailCopyLocator);
    await emailCopyLocator.ScrollIntoViewIfNeededAsync();

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("feedback-list-page.png"),
      FullPage = true,
    });

    bool beforeEmailCopy = await IsCheckedAsync(emailCopyLocator);
    await emailCopyLocator.Locator("label[slot='label']").ClickAsync();
    await ExpectCheckedAsync(emailCopyLocator, !beforeEmailCopy);
    await emailCopyLocator.Locator("label[slot='label']").ClickAsync();
    await ExpectCheckedAsync(emailCopyLocator, beforeEmailCopy);
#endif

    await PlaywrightPageLoad.GotoAsync(page, "/DesignSystem/checkboxes");
    ILocator checkedRowLocator = page.Locator("[data-qa=DesignSystemCheckboxChecked]");
    ILocator uncheckedRowLocator = page.Locator("[data-qa=DesignSystemCheckboxUnchecked]");
    ILocator disabledRowLocator = page.Locator("[data-qa=DesignSystemCheckboxDisabled]");
    ILocator hintRowLocator = page.Locator("[data-qa=DesignSystemCheckboxHint]");
    await hintRowLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

    await AssertLabelBesideBoxAsync(checkedRowLocator);
    await AssertLabelBesideBoxAsync(uncheckedRowLocator);
    await AssertLabelBesideBoxAsync(disabledRowLocator);
    await AssertLabelBesideBoxAsync(hintRowLocator, expectHint: true);

    (await IsCheckedAsync(checkedRowLocator)).ShouldBeTrue();
    (await IsCheckedAsync(uncheckedRowLocator)).ShouldBeFalse();
    (await IsCheckedAsync(disabledRowLocator)).ShouldBeTrue();
    (await IsCheckedAsync(hintRowLocator)).ShouldBeTrue();

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("checkboxes-sample.png"),
      FullPage = true,
    });

    await page.Locator(".ds-follow").ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("checkbox-field.png"),
    });

    await uncheckedRowLocator.Locator("label[slot='label']").ClickAsync();
    await ExpectCheckedAsync(uncheckedRowLocator, true);

    await disabledRowLocator.Locator("label[slot='label']").ClickAsync(new LocatorClickOptions { Force = true });
    (await IsCheckedAsync(disabledRowLocator)).ShouldBeTrue();

    await PlaywrightPageLoad.GotoAsync(page, "/DesignSystem/forms");
    await Assertions.Expect(page.Locator("[data-qa=DesignSystemFormField] input")).ToHaveValueAsync(
      "Ada Lovelace",
      new LocatorAssertionsToHaveValueOptions { Timeout = 30_000 });

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("form-field.png"),
      FullPage = true,
    });
  }

  private static async Task AssertLabelBesideBoxAsync(ILocator fieldLocator, bool expectHint = false)
  {
    await Assertions.Expect(fieldLocator.Locator("label[slot='label']")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await Assertions.Expect(fieldLocator.Locator("fluent-checkbox")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

    string raw = "";
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (true)
    {
      raw = await fieldLocator.EvaluateAsync<string>(
        """
        el => {
          const box = el.querySelector('fluent-checkbox');
          const label = el.querySelector('label[slot="label"]');
          const hint = el.querySelector('.twe-checkbox-field__hint');
          const br = box ? box.getBoundingClientRect() : null;
          const lr = label ? label.getBoundingClientRect() : null;
          const hr = hint ? hint.getBoundingClientRect() : null;
          return JSON.stringify({
            connected: el.isConnected,
            boxWidth: br ? br.width : 0,
            boxLeft: br ? br.left : 0,
            boxRight: br ? br.right : 0,
            boxCenterY: br ? br.top + br.height / 2 : 0,
            labelWidth: lr ? lr.width : 0,
            labelLeft: lr ? lr.left : 0,
            labelBottom: lr ? lr.bottom : 0,
            labelCenterY: lr ? lr.top + lr.height / 2 : 0,
            ariaLabel: box ? box.getAttribute('aria-label') : null,
            ariaLabelledBy: box ? box.getAttribute('aria-labelledby') : null,
            labelId: label ? label.id : null,
            labelFor: label ? label.getAttribute('for') : null,
            boxId: box ? box.id : null,
            hintLeft: hr ? hr.left : null,
            hintTop: hr ? hr.top : null
          });
        }
        """);

      using JsonDocument probeJsonDocument = JsonDocument.Parse(raw);
      JsonElement probeRoot = probeJsonDocument.RootElement;
      if (probeRoot.GetProperty("boxWidth").GetDouble() > 0
        && probeRoot.GetProperty("labelWidth").GetDouble() > 0
        && !string.IsNullOrEmpty(probeRoot.GetProperty("ariaLabelledBy").GetString()))
      {
        break;
      }

      if (DateTime.UtcNow >= deadline)
      {
        break;
      }

      await Task.Delay(100);
    }

    using JsonDocument jsonDocument = JsonDocument.Parse(raw);
    JsonElement root = jsonDocument.RootElement;
    double boxRight = root.GetProperty("boxRight").GetDouble();
    double boxCenterY = root.GetProperty("boxCenterY").GetDouble();
    double labelLeft = root.GetProperty("labelLeft").GetDouble();
    double labelBottom = root.GetProperty("labelBottom").GetDouble();
    double labelCenterY = root.GetProperty("labelCenterY").GetDouble();

    labelLeft.ShouldBeGreaterThan(boxRight, raw);
    Math.Abs(labelCenterY - boxCenterY).ShouldBeLessThanOrEqualTo(4.0, raw);
    root.GetProperty("ariaLabel").ValueKind.ShouldBe(JsonValueKind.Null, raw);
    root.GetProperty("labelFor").GetString().ShouldBe(root.GetProperty("boxId").GetString(), raw);
    root.GetProperty("ariaLabelledBy").GetString().ShouldBe(root.GetProperty("labelId").GetString(), raw);

    if (expectHint)
    {
      double hintLeft = root.GetProperty("hintLeft").GetDouble();
      double hintTop = root.GetProperty("hintTop").GetDouble();
      hintTop.ShouldBeGreaterThanOrEqualTo(labelBottom, raw);
      hintLeft.ShouldBeGreaterThan(boxRight, raw);
      Math.Abs(hintLeft - labelLeft).ShouldBeLessThanOrEqualTo(1.5, raw);
    }
  }

  private static Task<bool> IsCheckedAsync(ILocator fieldLocator) =>
    fieldLocator.Locator("fluent-checkbox").EvaluateAsync<bool>("el => Boolean(el.checked)");

  private static async Task ExpectCheckedAsync(ILocator fieldLocator, bool expected)
  {
    string expectedLiteral = expected ? "true" : "false";
    await Assertions.Expect(fieldLocator.Locator("fluent-checkbox")).ToHaveJSPropertyAsync(
      "checked",
      expected,
      new LocatorAssertionsToHaveJSPropertyOptions { Timeout = 10_000 });
    (await IsCheckedAsync(fieldLocator)).ShouldBe(expected, $"expected checked={expectedLiteral}");
  }
}
