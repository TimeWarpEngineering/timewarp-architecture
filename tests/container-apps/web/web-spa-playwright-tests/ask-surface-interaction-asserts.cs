#region Purpose
// Interaction assertions for the Ask surface Playwright proof: header actions, edit mode, settings
// menu, copy tooltip, clipboard and reference insertion.
#endregion

#region Design
// AssertReferenceInsertReplacesTypedAtAsync: One space follows the token unless whitespace already does.
#endregion

namespace AskSurfacePlaywright_;

using static AskSurfacePlaywright_.AskSurfaceLayoutAsserts;

internal static class AskSurfaceInteractionAsserts
{
  internal static async Task AssertHeaderActionsSitBesideTheTitleAsync(IPage page)
  {
    LocatorBoundingBoxResult titleLocatorBoundingBoxResult = await BoxAsync(page, ".twe-agent-ask__title");
    LocatorBoundingBoxResult actionsLocatorBoundingBoxResult = await BoxAsync(page, ".twe-agent-ask__header-actions");
    actionsLocatorBoundingBoxResult.X.ShouldBeGreaterThan(titleLocatorBoundingBoxResult.X + titleLocatorBoundingBoxResult.Width);
  }

  internal static async Task AssertEditModePillBesideTagAsync(IPage page)
  {
    LocatorBoundingBoxResult tagLocatorBoundingBoxResult = await BoxAsync(page, ".twe-agent-ask [data-qa=AskTag]");
    LocatorBoundingBoxResult pillLocatorBoundingBoxResult = await BoxAsync(page, ".twe-agent-ask [data-qa=AskEditMode]");
    ((double)pillLocatorBoundingBoxResult.Y).ShouldBe(tagLocatorBoundingBoxResult.Y, 4);
    pillLocatorBoundingBoxResult.X.ShouldBeGreaterThan(tagLocatorBoundingBoxResult.X + tagLocatorBoundingBoxResult.Width - 2);
  }

  internal static async Task AssertEditModeKeyboardAsync(IPage page)
  {
    ILocator pillLocator = page.Locator("[data-qa=AskEditMode]");
    (await pillLocator.GetAttributeAsync("aria-haspopup")).ShouldNotBeNull();
    (await pillLocator.GetAttributeAsync("aria-label")).ShouldBe("Edit mode: Ask before editing");

    await pillLocator.FocusAsync();
    await page.Keyboard.PressAsync("Enter");
    await AttributeShouldBeAsync(pillLocator, "aria-expanded", "true");
    await ActiveShouldBeAsync(page, "AskBeforeEditing");
    await page.Keyboard.PressAsync("ArrowDown");
    await ActiveShouldBeAsync(page, "AskAutomaticallyEdit");
    await page.Keyboard.PressAsync("Enter");
    await ModeShouldBeAsync(page, "AutomaticallyEdit");
    await AttributeShouldBeAsync(pillLocator, "aria-expanded", "false");
    await ActiveShouldBeAsync(page, "AskEditMode");
    (await pillLocator.GetAttributeAsync("aria-label")).ShouldBe("Edit mode: Automatically edit");

    await page.Keyboard.PressAsync("Enter");
    await AttributeShouldBeAsync(pillLocator, "aria-expanded", "true");
    await page.Keyboard.PressAsync("Escape");
    await AttributeShouldBeAsync(pillLocator, "aria-expanded", "false");
    await ActiveShouldBeAsync(page, "AskEditMode");
    await ModeShouldBeAsync(page, "AutomaticallyEdit");

    await page.Keyboard.PressAsync("Space");
    await AttributeShouldBeAsync(pillLocator, "aria-expanded", "true");
    await page.Keyboard.PressAsync("Escape");
    await AttributeShouldBeAsync(pillLocator, "aria-expanded", "false");
    await ActiveShouldBeAsync(page, "AskEditMode");

    await page.Keyboard.PressAsync("Enter");
    await AttributeShouldBeAsync(pillLocator, "aria-expanded", "true");
    await page.Keyboard.PressAsync("Home");
    await ActiveShouldBeAsync(page, "AskBeforeEditing");
    await page.Keyboard.PressAsync("Enter");
    await ModeShouldBeAsync(page, "AskBeforeEditing");
    await page.Locator("[data-qa=AgentAsk][data-built-mode=AskBeforeEditing]").WaitForAsync(new LocatorWaitForOptions
    {
      Timeout = 30_000,
    });
  }

  internal static async Task AssertSettingsMenuAsync(IPage page)
  {
    ILocator settingsLocator = page.Locator("[data-qa=AskSettings]");
    LocatorBoundingBoxResult buttonLocatorBoundingBoxResult = await BoxAsync(page, ".twe-agent-ask [data-qa=AskSettings]");
    LocatorBoundingBoxResult sendLocatorBoundingBoxResult = await BoxAsync(page, ".twe-agent-ask .sc-ai-input__send");
    (buttonLocatorBoundingBoxResult.X + buttonLocatorBoundingBoxResult.Width).ShouldBeLessThanOrEqualTo(sendLocatorBoundingBoxResult.X + 1);
    ((double)(buttonLocatorBoundingBoxResult.Y + (buttonLocatorBoundingBoxResult.Height / 2))).ShouldBe(sendLocatorBoundingBoxResult.Y + (sendLocatorBoundingBoxResult.Height / 2), 6);
    (await settingsLocator.GetAttributeAsync("aria-haspopup")).ShouldNotBeNull();
    (await settingsLocator.GetAttributeAsync("aria-label")).ShouldBe("Akili settings");
    (await settingsLocator.GetAttributeAsync("data-status")).ShouldBe("Absent");

    await settingsLocator.FocusAsync();
    await page.Keyboard.PressAsync("Enter");
    await AttributeShouldBeAsync(settingsLocator, "aria-expanded", "true");
    ILocator statusLocator = page.Locator("[data-qa=AskAgentAccessStatus]");
    await statusLocator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
    (await statusLocator.InnerTextAsync()).ShouldContain("No agent credential");
    ILocator configureLocator = page.Locator("[data-qa=AskConfigurePermissions]");
    (await configureLocator.IsVisibleAsync()).ShouldBeTrue();
    await ShowCopyTooltipMustKeepMenuOpenAsync(page, "AskConfigurePermissions");
    await page.Locator("[data-qa=AgentAsk]").ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = ScreenshotPath("ask-settings-menu.png"),
    });
    await page.Keyboard.PressAsync("Escape");
    await AttributeShouldBeAsync(settingsLocator, "aria-expanded", "false");
    await ActiveShouldBeAsync(page, "AskSettings");

    await settingsLocator.ClickAsync();
    await configureLocator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
    await configureLocator.ClickAsync();
    await page.Locator("[data-qa=AgentAsk]").WaitForAsync(new LocatorWaitForOptions
    {
      State = WaitForSelectorState.Detached,
      Timeout = 30_000,
    });
    await page.WaitForURLAsync(url => url.Contains("AgentLinks", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions
    {
      Timeout = 30_000,
    });
  }

  internal static async Task ShowCopyTooltipMustKeepMenuOpenAsync(IPage page, string menuItemQa)
  {
    string mode = await page.EvaluateAsync<string>(
      """
      (menuItemQa) => {
        const copy = document.querySelector("[data-qa=AskCopy]");
        const tooltip = [...document.querySelectorAll("fluent-tooltip")]
          .find((element) => element.getAttribute("anchor") === copy?.id);
        if (!(tooltip instanceof HTMLElement) || copy === null) return "missing";
        const item = document.querySelector(`[data-qa="${CSS.escape(menuItemQa)}"]`);
        const list = item?.closest("[popover]");
        if (!tooltip.matches(":popover-open")) tooltip.showPopover();
        const menuOpen = !!(list && list.matches(":popover-open"));
        if (tooltip.matches(":popover-open")) tooltip.hidePopover();
        const popover = tooltip.getAttribute("popover") ?? "";
        return menuOpen ? popover : popover + ":closed";
      }
      """,
      menuItemQa);
    mode.ShouldBe("hint");
    (await page.Locator($"[data-qa={menuItemQa}]").IsVisibleAsync()).ShouldBeTrue();
  }

  internal static async Task ActiveShouldBeAsync(IPage page, string qa)
  {
    const string script = "() => document.activeElement?.getAttribute('data-qa')";
    string? active = null;
    for (int attempt = 0; attempt < 50; attempt++)
    {
      active = await page.EvaluateAsync<string?>(script);
      if (active == qa)
      {
        return;
      }

      await Task.Delay(100);
    }

    active.ShouldBe(qa);
  }

  internal static async Task ModeShouldBeAsync(IPage page, string mode) =>
    await AttributeShouldBeAsync(page.Locator("[data-qa=AskEditMode]"), "data-mode", mode);

  internal static async Task<LocatorBoundingBoxResult> WaitForBoxAsync(
    IPage page,
    string selector,
    Func<LocatorBoundingBoxResult, bool> ready)
  {
    LocatorBoundingBoxResult? lastLocatorBoundingBoxResult = null;
    for (int attempt = 0; attempt < 50; attempt++)
    {
      lastLocatorBoundingBoxResult = await page.Locator(selector).BoundingBoxAsync();
      if (lastLocatorBoundingBoxResult is not null && ready(lastLocatorBoundingBoxResult))
      {
        return lastLocatorBoundingBoxResult;
      }

      await Task.Delay(100);
    }

    string detail = lastLocatorBoundingBoxResult is null
      ? "no box"
      : $"x={lastLocatorBoundingBoxResult.X} y={lastLocatorBoundingBoxResult.Y} width={lastLocatorBoundingBoxResult.Width} height={lastLocatorBoundingBoxResult.Height}";
    throw new TimeoutException($"{selector} did not reach the expected box ({detail})");
  }

  internal static async Task AttributeShouldBeAsync(ILocator elementLocator, string attribute, string expected)
  {
    for (int attempt = 0; attempt < 50; attempt++)
    {
      if (await elementLocator.GetAttributeAsync(attribute) == expected)
      {
        return;
      }

      await Task.Delay(100);
    }

    (await elementLocator.GetAttributeAsync(attribute)).ShouldBe(expected, attribute);
  }

  internal static async Task AssertCopyWritesTheLastAnswerAsync(IPage page)
  {
    await page.Locator("[data-qa=AskCopy]").ClickAsync();
    string copied = "";
    for (int attempt = 0; attempt < 50 && !copied.StartsWith("page_context:", StringComparison.Ordinal); attempt++)
    {
      copied = await page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
      await Task.Delay(100);
    }

    copied.ShouldStartWith("page_context:");
    copied.ShouldNotContain("Thumbs up");
    copied.ShouldNotContain("What is on this page?");
  }

  internal static async Task AssertCopyConversationWritesBothTurnsAsync(IPage page)
  {
    await page.EvaluateAsync("() => navigator.clipboard.writeText('')");
    await page.Locator("[data-qa=AskCopyConversation]").ClickAsync();
    string copied = "";
    for (int attempt = 0; attempt < 50 && !copied.StartsWith("You:", StringComparison.Ordinal); attempt++)
    {
      copied = await page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
      await Task.Delay(100);
    }

    copied.ShouldStartWith("You:\none\ntwo\nthree\n\n");
    int second = copied.IndexOf("\n\nYou:\nWhat is on this page?\n\n", StringComparison.Ordinal);
    second.ShouldBeGreaterThan(0, copied);
    (copied[..second].Split(":\npage_context:").Length - 1).ShouldBe(1, copied);
    (copied[second..].Split(":\npage_context:").Length - 1).ShouldBe(1, copied);
    copied.ShouldNotContain("Thumbs up");
  }

  internal static async Task AssertReferenceInsertReplacesTypedAtAsync(IPage page)
  {
    const string script = """
      async () => {
        const area = document.querySelector(".twe-agent-ask .sc-ai-input__textarea");
        area.value = "see @";
        area.selectionStart = area.value.length;
        area.selectionEnd = area.value.length;
        const module = await import(new URL("./js/features/ask-ai.js", document.baseURI).href);
        module.InsertReference("@profile:ada");
        const replaced = area.value;
        area.value = "see ";
        area.selectionStart = area.value.length;
        area.selectionEnd = area.value.length;
        module.InsertReference("@profile:ada");
        const appended = area.value;
        area.value = "see @ now";
        area.selectionStart = 5;
        area.selectionEnd = 5;
        module.InsertReference("@profile:ada");
        const beforeSpace = area.value;
        area.value = "";
        area.dispatchEvent(new Event("input", { bubbles: true }));
        return replaced + "|" + appended + "|" + beforeSpace;
      }
      """;
    string result = await page.EvaluateAsync<string>(script);
    result.ShouldBe("see @profile:ada |see @profile:ada |see @profile:ada now");
  }

  internal static async Task<LocatorBoundingBoxResult> BoxAsync(IPage page, string selector)
  {
    LocatorBoundingBoxResult? locatorBoundingBoxResult = await page.Locator(selector).BoundingBoxAsync();
    locatorBoundingBoxResult.ShouldNotBeNull(selector);
    return locatorBoundingBoxResult;
  }
}
