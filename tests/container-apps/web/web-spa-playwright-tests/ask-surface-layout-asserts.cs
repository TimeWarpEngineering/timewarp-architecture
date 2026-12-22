#region Purpose
// Layout assertions for the Ask surface Playwright proof: send button, composer, @ picker, docked panel
// geometry and icon buttons, plus the screenshot path shared by the Ask surface helpers.
#endregion

#region Design
// AssertAtPickerWithNoTypesAsync: The SPA is signed out here (the mock principal header authenticates API calls only), so the picker opens with no types. AskSignInReprobe_Given_Wasm proves the signed-in flow.
// AssertDockedPanelAsync: Close the @ picker if it is still open, so the state shots show the docked panel.
#endregion

namespace AskSurfacePlaywright_;

using static AskSurfacePlaywright_.AskSurfaceInteractionAsserts;

internal static class AskSurfaceLayoutAsserts
{
  internal static string ScreenshotPath(string fileName) =>
    PlaywrightScreenshot.PathFor<AskSurface_Given_Wasm>(fileName);

  internal static async Task AssertSendMutedThenSolidAsync(IPage page, ILocator inputLocator, string prompt)
  {
    const string sendSelector = ".twe-agent-ask .sc-ai-input__send";
    ILocator sendLocator = page.Locator(sendSelector);
    (await sendLocator.GetAttributeAsync("aria-label")).ShouldBe("Send message");
    (await sendLocator.Locator("svg").EvaluateAsync<string>("svg => getComputedStyle(svg).visibility")).ShouldBe("hidden");
    await page.Locator(".twe-agent-ask [data-qa=AskSendGlyph]").WaitForAsync();
    LocatorBoundingBoxResult sendLocatorBoundingBoxResult = await BoxAsync(page, sendSelector);
    LocatorBoundingBoxResult glyphLocatorBoundingBoxResult = await BoxAsync(page, ".twe-agent-ask [data-qa=AskSendGlyph]");
    Math.Abs(glyphLocatorBoundingBoxResult.X - sendLocatorBoundingBoxResult.X).ShouldBeLessThanOrEqualTo(1);
    Math.Abs(glyphLocatorBoundingBoxResult.Y - sendLocatorBoundingBoxResult.Y).ShouldBeLessThanOrEqualTo(1);
    (await inputLocator.InputValueAsync()).ShouldBeEmpty();

    const string isPrimary = """
      ([selector, wanted]) => {
        const send = document.querySelector(selector);
        const probe = document.createElement('span');
        probe.style.color = 'var(--twe-primary)';
        send.parentElement.appendChild(probe);
        const primary = getComputedStyle(probe).color;
        probe.remove();
        return (getComputedStyle(send).backgroundColor === primary) === wanted;
      }
      """;
    await page.WaitForFunctionAsync(isPrimary, new object[] { sendSelector, false });
    await page.Locator(".twe-agent-ask").ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = ScreenshotPath("ask-send-muted.png"),
    });
    await inputLocator.FillAsync(prompt);
    await page.WaitForFunctionAsync(isPrimary, new object[] { sendSelector, true });
    (await sendLocator.IsEnabledAsync()).ShouldBeTrue();
    await page.Locator(".twe-agent-ask .sc-ai-input").ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = ScreenshotPath("ask-send-solid.png"),
    });
  }

  internal static async Task AssertComposerLayoutAsync(IPage page)
  {
    const string areaSelector = "textarea.sc-ai-input__textarea";
    const string composerSelector = ".twe-agent-ask .sc-ai-input";
    ILocator textareaLocator = page.Locator(areaSelector);
    ILocator composerLocator = page.Locator(composerSelector);
    string? placeholder = await textareaLocator.GetAttributeAsync("placeholder");
    placeholder.ShouldNotBeNull();
    placeholder.ShouldContain("Type @ to reference a resource");
    (await page.Locator("[data-qa=AskTagResource]").CountAsync()).ShouldBe(0);

    LocatorBoundingBoxResult composerLocatorBoundingBoxResult = await BoxAsync(page, composerSelector);
    LocatorBoundingBoxResult areaLocatorBoundingBoxResult = await BoxAsync(page, areaSelector);
    LocatorBoundingBoxResult sendLocatorBoundingBoxResult = await BoxAsync(page, ".twe-agent-ask .sc-ai-input__send");
    double inset = areaLocatorBoundingBoxResult.X - composerLocatorBoundingBoxResult.X;
    inset.ShouldBeGreaterThanOrEqualTo(4);
    inset.ShouldBeLessThanOrEqualTo(20);
    ((double)areaLocatorBoundingBoxResult.Width).ShouldBeGreaterThanOrEqualTo(composerLocatorBoundingBoxResult.Width * 0.9);
    ((double)sendLocatorBoundingBoxResult.Y).ShouldBeGreaterThanOrEqualTo(areaLocatorBoundingBoxResult.Y + areaLocatorBoundingBoxResult.Height - 2);
    double sendInset = composerLocatorBoundingBoxResult.X + composerLocatorBoundingBoxResult.Width - (sendLocatorBoundingBoxResult.X + sendLocatorBoundingBoxResult.Width);
    sendInset.ShouldBeGreaterThanOrEqualTo(0);
    sendInset.ShouldBeLessThanOrEqualTo(24);
    LocatorBoundingBoxResult tagLocatorBoundingBoxResult = await BoxAsync(page, ".twe-agent-ask [data-qa=AskTag]");
    ((double)tagLocatorBoundingBoxResult.Y).ShouldBeGreaterThanOrEqualTo(areaLocatorBoundingBoxResult.Y + areaLocatorBoundingBoxResult.Height - 2);
    ((double)tagLocatorBoundingBoxResult.X).ShouldBeLessThan(sendLocatorBoundingBoxResult.X);

    await composerLocator.ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = ScreenshotPath("ask-composer-before.png"),
    });

    double before = areaLocatorBoundingBoxResult.Height;
    await textareaLocator.ClickAsync();
    await textareaLocator.PressSequentiallyAsync("one");
    await textareaLocator.PressAsync("Shift+Enter");
    await textareaLocator.PressSequentiallyAsync("two");
    await textareaLocator.PressAsync("Shift+Enter");
    await textareaLocator.PressSequentiallyAsync("three");
    string draft = await textareaLocator.InputValueAsync();
    draft.ShouldContain("one");
    draft.ShouldContain("\n");
    draft.ShouldContain("three");
    LocatorBoundingBoxResult grownLocatorBoundingBoxResult = await WaitForBoxAsync(
      page,
      areaSelector,
      locatorBoundingBoxResult => locatorBoundingBoxResult.Height >= before + 8);
    ((double)grownLocatorBoundingBoxResult.Height).ShouldBeGreaterThan(before);
    await composerLocator.ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = ScreenshotPath("ask-composer-after.png"),
    });

    await textareaLocator.PressAsync("Enter");
    await page.Locator(".sc-ai-message--user").GetByText("one").WaitForAsync(new LocatorWaitForOptions
    {
      Timeout = 30_000,
    });
    await page.Locator(".sc-ai-root").GetByText("page_context:").WaitForAsync(new LocatorWaitForOptions
    {
      Timeout = 60_000,
    });
    await WaitUntilInputEnabledAsync(page);
  }

  internal static async Task AssertAtPickerWithNoTypesAsync(IPage page)
  {
    ILocator textareaLocator = page.Locator("textarea.sc-ai-input__textarea");
    await textareaLocator.ClickAsync();
    await textareaLocator.PressSequentiallyAsync("@");
    ILocator pickerLocator = page.Locator("[data-qa=AskReferencePicker]");
    await pickerLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    await page.Locator("[data-qa=AskReferenceNoTypes]").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    (await page.EvaluateAsync<string?>("() => document.activeElement?.getAttribute('data-qa')"))
      .ShouldBe("AskReferenceInput");
    await page.Keyboard.PressAsync("Escape");
    await pickerLocator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 30_000 });
    (await textareaLocator.InputValueAsync()).ShouldBe("@");
    await page.WaitForFunctionAsync(
      "() => document.activeElement?.classList.contains('sc-ai-input__textarea') === true",
      null,
      new PageWaitForFunctionOptions { Timeout = 10_000 });

    await textareaLocator.FillAsync("");
    await textareaLocator.PressSequentiallyAsync("ada@example.com");
    (await textareaLocator.InputValueAsync()).ShouldBe("ada@example.com");
    (await pickerLocator.IsVisibleAsync()).ShouldBeFalse();
    await textareaLocator.FillAsync("");
  }

  internal static async Task WaitUntilInputEnabledAsync(IPage page)
  {
    ILocator textareaLocator = page.Locator("textarea.sc-ai-input__textarea");
    for (int attempt = 0; attempt < 100; attempt++)
    {
      if (await textareaLocator.GetAttributeAsync("disabled") is null)
      {
        return;
      }

      await Task.Delay(100);
    }

    throw new TimeoutException("Ask textarea stayed disabled after Enter");
  }

  internal static async Task AssertDockedPanelAsync(IPage page)
  {
    ILocator pickerLocator = page.Locator("[data-qa=AskReferencePicker]");
    if (await pickerLocator.CountAsync() > 0 && await pickerLocator.IsVisibleAsync())
    {
      await page.Locator("[data-qa=AskReferenceClose]").ClickAsync();
      await pickerLocator.WaitForAsync(new LocatorWaitForOptions
      {
        State = WaitForSelectorState.Hidden,
        Timeout = 30_000,
      });
    }

    await page.SetViewportSizeAsync(1280, 800);
    await AssertIconButtonAsync(page, "AskNewConversation", "New conversation");
    await AssertIconButtonAsync(page, "AskExpand", "Expand");
    await AssertIconButtonAsync(page, "AgentAskClose", "Close");
    await AssertHeaderActionsSitBesideTheTitleAsync(page);
    await AssertEditModePillBesideTagAsync(page);

    double width = page.ViewportSize!.Width;
    LocatorBoundingBoxResult panelLocatorBoundingBoxResult = await WaitForBoxAsync(page, "[data-qa=AgentAsk]", locatorBoundingBoxResult =>
      Math.Abs(locatorBoundingBoxResult.X - (width - 450)) <= 8
      && Math.Abs(locatorBoundingBoxResult.X + locatorBoundingBoxResult.Width - width) <= 2
      && Math.Abs(locatorBoundingBoxResult.Width - 450) <= 2);
    LocatorBoundingBoxResult layoutLocatorBoundingBoxResult = await BoxAsync(page, ".twe-shell__layout");
    LocatorBoundingBoxResult contentLocatorBoundingBoxResult = await BoxAsync(page, ".fluent-layout-item[area=content]");
    layoutLocatorBoundingBoxResult.Width.ShouldBeGreaterThan(800);
    contentLocatorBoundingBoxResult.Width.ShouldBeGreaterThan(400);
    (await page.Locator(".fluent-layout").GetAttributeAsync("mobile")).ShouldBeNull();
    ((double)panelLocatorBoundingBoxResult.X).ShouldBe(width - 450, 8);
    ((double)(panelLocatorBoundingBoxResult.X + panelLocatorBoundingBoxResult.Width)).ShouldBe(width, 2);
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("ask-docked-1280.png") });

    await page.Locator("[data-qa=AskExpand]").ClickAsync();
    await AssertIconButtonAsync(page, "AskExpand", "Collapse");
    double height = page.ViewportSize!.Height;
    LocatorBoundingBoxResult expandedLocatorBoundingBoxResult = await WaitForBoxAsync(page, "[data-qa=AgentAsk]", locatorBoundingBoxResult =>
      locatorBoundingBoxResult.X <= 2
      && locatorBoundingBoxResult.Y <= 2
      && Math.Abs(locatorBoundingBoxResult.Width - width) <= 2
      && Math.Abs(locatorBoundingBoxResult.Height - height) <= 2);
    ((double)expandedLocatorBoundingBoxResult.Width).ShouldBe(width, 2);
    ((double)expandedLocatorBoundingBoxResult.Height).ShouldBe(height, 2);
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("ask-expanded-1280.png") });

    await page.Locator("[data-qa=AskExpand]").ClickAsync();
    await AssertIconButtonAsync(page, "AskExpand", "Expand");
    await WaitForBoxAsync(page, "[data-qa=AgentAsk]", locatorBoundingBoxResult => Math.Abs(locatorBoundingBoxResult.X - (width - 450)) <= 8);

    await page.SetViewportSizeAsync(800, 700);
    LocatorBoundingBoxResult narrowLocatorBoundingBoxResult = await WaitForBoxAsync(page, "[data-qa=AgentAsk]", locatorBoundingBoxResult =>
      locatorBoundingBoxResult.X <= 2
      && locatorBoundingBoxResult.Y <= 2
      && Math.Abs(locatorBoundingBoxResult.Width - 800) <= 2
      && Math.Abs(locatorBoundingBoxResult.Height - 700) <= 2);
    ((double)narrowLocatorBoundingBoxResult.Width).ShouldBe(800, 2);
    ((double)narrowLocatorBoundingBoxResult.Height).ShouldBe(700, 2);
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("ask-narrow-800.png") });

    await page.SetViewportSizeAsync(1280, 800);
    await page.Locator("[data-qa=AgentAskClose]").ClickAsync();
    await page.Locator("[data-qa=AgentAsk]").WaitForAsync(new LocatorWaitForOptions
    {
      State = WaitForSelectorState.Hidden,
      Timeout = 30_000,
    });
    LocatorBoundingBoxResult closedLocatorBoundingBoxResult = await WaitForBoxAsync(page, ".twe-shell__layout", locatorBoundingBoxResult =>
      locatorBoundingBoxResult.X <= 2 && Math.Abs(locatorBoundingBoxResult.Width - page.ViewportSize!.Width) <= 2);
    ((double)closedLocatorBoundingBoxResult.Width).ShouldBe(page.ViewportSize!.Width, 2);
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("ask-closed-1280.png") });

    await page.Locator("[data-qa=AskAiButton]").ClickAsync();
    await page.Locator("[data-qa=AgentAsk]").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    await WaitForBoxAsync(page, "[data-qa=AgentAsk]", locatorBoundingBoxResult =>
      Math.Abs(locatorBoundingBoxResult.X - (page.ViewportSize!.Width - 450)) <= 8);
  }

  internal static async Task AssertIconButtonAsync(IPage page, string qa, string accessibleName)
  {
    ILocator buttonLocator = page.Locator($"[data-qa={qa}]");
    (await buttonLocator.GetAttributeAsync("aria-label")).ShouldBe(accessibleName, qa);
    (await buttonLocator.GetAttributeAsync("title")).ShouldBe(accessibleName, qa);
    LocatorBoundingBoxResult? iconLocatorBoundingBoxResult = await buttonLocator.Locator("svg").First.BoundingBoxAsync();
    iconLocatorBoundingBoxResult.ShouldNotBeNull(qa);
    ((double)iconLocatorBoundingBoxResult.Width).ShouldBeGreaterThanOrEqualTo(16, qa);
    ((double)iconLocatorBoundingBoxResult.Height).ShouldBeGreaterThanOrEqualTo(16, qa);
  }

}
