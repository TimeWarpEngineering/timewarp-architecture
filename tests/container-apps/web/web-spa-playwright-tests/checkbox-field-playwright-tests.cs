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

using System.Text.Json;
using DesignSystemCatalogPlaywright_;
using DesignSystemDrawerPlaywright_;
using WebSpaPlaywright_;

internal class CheckboxField_Given_Wasm
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CheckboxField_Given_Wasm>();

  public static async Task Checkbox_Label_Should_Align_Beside_Box_And_Toggle_On_Click()
  {
    await using HostGraph graph = await HostGraphFactory.CreateWebAsync();
    graph.Web.ShouldNotBeNull();

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext context = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await context.NewPageAsync();

    await DrawerCloseAsserts.SignInWithNewPasskeyAsync(page, context);
    await DesignSystemCatalog_Given_Wasm.GrantDeveloperAsync(graph);

    // 1. /Profile — "Notifications" checkbox field.
    await PlaywrightPageLoad.GotoAsync(page, "/Profile");
    await Assertions.Expect(page.Locator("[data-qa=ProfileDisplayName] input")).ToHaveValueAsync(
      "Member",
      new LocatorAssertionsToHaveValueOptions { Timeout = 30_000 });

    ILocator profileNotifications = page.Locator("[data-ask-tag-label='Notifications']");
    await profileNotifications.ScrollIntoViewIfNeededAsync();
    await AssertLabelBesideBoxAsync(profileNotifications);

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("profile-page.png"),
      FullPage = true,
    });

    bool beforeProfile = await IsCheckedAsync(profileNotifications);
    await profileNotifications.Locator("label[slot='label']").ClickAsync();
    await ExpectCheckedAsync(profileNotifications, !beforeProfile);
    await profileNotifications.Locator("label[slot='label']").ClickAsync();
    await ExpectCheckedAsync(profileNotifications, beforeProfile);

    // Save an email on Profile so /Feedback shows "Email me a copy".
    await page.Locator("[data-qa=ProfileDisplayName] input").FillAsync("Ada Lovelace");
    await page.Locator("[data-qa=ProfileEmail] input").FillAsync("ada@example.test");
    await page.Locator("[data-qa=ProfileSave]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=ShellUserCard]")).ToContainTextAsync(
      "Ada Lovelace",
      new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });

    // 2. /Admin/Authentication — both Microsoft 365 checkboxes.
    await PlaywrightPageLoad.GotoAsync(page, "/Admin/Authentication");
    ILocator authSection = page.Locator("[data-qa=AuthenticationSettings]");
    await Assertions.Expect(authSection).ToHaveAttributeAsync(
      "data-entra-allow-bootstrap",
      "false",
      new LocatorAssertionsToHaveAttributeOptions { Timeout = 30_000 });
    await Assertions.Expect(page.Locator("[data-qa=AuthenticationSave]")).ToBeEnabledAsync(
      new LocatorAssertionsToBeEnabledOptions { Timeout = 30_000 });

    ILocator offerSignIn = page.Locator("[data-ask-tag-label='Offer Microsoft 365 sign-in']");
    ILocator allowBootstrap = page.Locator("[data-ask-tag-label='Allow first-time Microsoft 365 bootstrap']");
    await AssertLabelBesideBoxAsync(offerSignIn);
    await AssertLabelBesideBoxAsync(allowBootstrap);
    await offerSignIn.ScrollIntoViewIfNeededAsync();

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("authentication-page.png"),
      FullPage = true,
    });

    await allowBootstrap.Locator("label[slot='label']").ClickAsync();
    await Assertions.Expect(authSection).ToHaveAttributeAsync(
      "data-entra-allow-bootstrap",
      "true",
      new LocatorAssertionsToHaveAttributeOptions { Timeout = 10_000 });
    await allowBootstrap.Locator("label[slot='label']").ClickAsync();
    await Assertions.Expect(authSection).ToHaveAttributeAsync(
      "data-entra-allow-bootstrap",
      "false",
      new LocatorAssertionsToHaveAttributeOptions { Timeout = 10_000 });

    // 3. /Feedback — "Email me a copy" checkbox field.
    await PlaywrightPageLoad.GotoAsync(page, "/Feedback");
    ILocator emailCopy = page.Locator("[data-qa=FeedbackEmailCopy]");
    await AssertLabelBesideBoxAsync(emailCopy);
    await emailCopy.ScrollIntoViewIfNeededAsync();

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("feedback-list-page.png"),
      FullPage = true,
    });

    bool beforeEmailCopy = await IsCheckedAsync(emailCopy);
    await emailCopy.Locator("label[slot='label']").ClickAsync();
    await ExpectCheckedAsync(emailCopy, !beforeEmailCopy);
    await emailCopy.Locator("label[slot='label']").ClickAsync();
    await ExpectCheckedAsync(emailCopy, beforeEmailCopy);

    // 4. /DesignSystem/checkboxes — checked, unchecked, disabled, and hint rows.
    await PlaywrightPageLoad.GotoAsync(page, "/DesignSystem/checkboxes");
    ILocator checkedRow = page.Locator("[data-qa=DesignSystemCheckboxChecked]");
    ILocator uncheckedRow = page.Locator("[data-qa=DesignSystemCheckboxUnchecked]");
    ILocator disabledRow = page.Locator("[data-qa=DesignSystemCheckboxDisabled]");
    ILocator hintRow = page.Locator("[data-qa=DesignSystemCheckboxHint]");
    await hintRow.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

    await AssertLabelBesideBoxAsync(checkedRow);
    await AssertLabelBesideBoxAsync(uncheckedRow);
    await AssertLabelBesideBoxAsync(disabledRow);
    await AssertLabelBesideBoxAsync(hintRow, expectHint: true);

    (await IsCheckedAsync(checkedRow)).ShouldBeTrue();
    (await IsCheckedAsync(uncheckedRow)).ShouldBeFalse();
    (await IsCheckedAsync(disabledRow)).ShouldBeTrue();
    (await IsCheckedAsync(hintRow)).ShouldBeTrue();

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("checkboxes-sample.png"),
      FullPage = true,
    });

    await page.Locator(".ds-follow").ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<CheckboxField_Given_Wasm>("checkbox-field.png"),
    });

    await uncheckedRow.Locator("label[slot='label']").ClickAsync();
    await ExpectCheckedAsync(uncheckedRow, true);

    await disabledRow.Locator("label[slot='label']").ClickAsync(new LocatorClickOptions { Force = true });
    (await IsCheckedAsync(disabledRow)).ShouldBeTrue();

    // 5. /DesignSystem/forms — FormField reference view.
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

  private static async Task AssertLabelBesideBoxAsync(ILocator field, bool expectHint = false)
  {
    await Assertions.Expect(field.Locator("label[slot='label']")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
    await Assertions.Expect(field.Locator("fluent-checkbox")).ToBeVisibleAsync(
      new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

    string raw = "";
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (true)
    {
      raw = await field.EvaluateAsync<string>(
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

      using JsonDocument probe = JsonDocument.Parse(raw);
      JsonElement probeRoot = probe.RootElement;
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

    using JsonDocument doc = JsonDocument.Parse(raw);
    JsonElement root = doc.RootElement;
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

  private static Task<bool> IsCheckedAsync(ILocator field) =>
    field.Locator("fluent-checkbox").EvaluateAsync<bool>("el => Boolean(el.checked)");

  private static async Task ExpectCheckedAsync(ILocator field, bool expected)
  {
    string expectedLiteral = expected ? "true" : "false";
    await Assertions.Expect(field.Locator("fluent-checkbox")).ToHaveJSPropertyAsync(
      "checked",
      expected,
      new LocatorAssertionsToHaveJSPropertyOptions { Timeout = 10_000 });
    (await IsCheckedAsync(field)).ShouldBe(expected, $"expected checked={expectedLiteral}");
  }
}
