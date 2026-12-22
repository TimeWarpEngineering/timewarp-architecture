#region Purpose
// Browser proof of the approval cards' keyboard default (task 616): Approve takes focus with a
// visible ring, Enter approves, Escape rejects, and a draft in the composer keeps its focus.
#endregion

#region Design
// Same host as AskSignInRenameNavigate_Given_Wasm: in-process Web.Server with the fake upstream,
// signed in with a new passkey (the first account, Administrator), Ask before editing.
// Ask: "Take a screenshot" (sent with Enter from the composer) makes the fake model call the
// approval-required capture tool. Approve is focused, its outline is solid, Escape rejects, and
// the card records Rejected. "Where can I add a passkey?" then "Take me there" asks for navigate:
// only the newest card has Approve, it is focused, and Enter lands on /Settings.
// WebMCP: an init script installs a document.modelContext that keeps each registered tool, as
// PageContextRedaction_Given_Wasm does, so the test calls navigate's execute the way an outside
// agent would. It waits for page_context first: that is the Blazor publish, which replaces the
// page-load navigate (that one asks with window.confirm, not the banner). On Home the banner focuses Approve with a solid outline and Escape rejects (the
// page stays on Home). With Ask open and a draft typed in the composer, a second call shows the
// banner while the composer keeps focus; Enter there sends the draft and the banner still waits.
// The template ships no destructive catalog action, so no-default focus is proven by the render
// tests (ask-approval-focus-tests.cs). Screenshots go to the test bin output (PlaywrightScreenshot).
#endregion

namespace AskSignInPlaywright_;

using static AskSignInPlaywright_.AskSignInTestFixture;

internal class AskApprovalFocus_Given_Wasm
{
  private const string ModelContextScript =
"""
(() => {
  const tools = new Map();
  const api = {
    registerTool(tool, options) {
      tools.set(tool.name, tool);
      const signal = options && options.signal;
      if (signal) {
        signal.addEventListener("abort", () => {
          if (tools.get(tool.name) === tool) {
            tools.delete(tool.name);
          }
        });
      }

      return Promise.resolve();
    },
  };
  Object.defineProperty(document, "modelContext", { configurable: true, get: () => api });
  globalThis.__focusTools = tools;
})();
""";

  private const string StartNavigateScript =
"""
() => {
  const tools = globalThis.__focusTools;
  const tool = tools && tools.has("page_context") ? tools.get("navigate") : undefined;
  if (!tool) {
    return false;
  }

  globalThis.__focusNavigate = tool.execute({ url: "/Settings" }).then(result => JSON.stringify(result));
  return true;
}
""";

  private const string OutlineScript = "element => getComputedStyle(element).outlineStyle";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskApprovalFocus_Given_Wasm>();

  private static string ScreenshotPath(string fileName) =>
    PlaywrightScreenshot.PathFor<AskApprovalFocus_Given_Wasm>(fileName);

  public static async Task Ask_Card_Should_Focus_Approve_Reject_On_Escape_And_Approve_On_Enter()
  {
    await using HostGraph hostGraph = await CreateHostAsync();
    await using Session session = await Session.StartAsync<AskApprovalFocus_Given_Wasm>();
    IPage page = session.Page;
    await SignInAndOpenAskAsync(session);

    ILocator inputLocator = page.Locator(".sc-ai-input__textarea");
    await Assertions.Expect(inputLocator).ToBeFocusedAsync(new LocatorAssertionsToBeFocusedOptions { Timeout = 30_000 });
    await page.Keyboard.TypeAsync("Take a screenshot");
    await page.Keyboard.PressAsync("Enter");
    ILocator captureApprovalLocator = page.Locator("[data-qa=AgentApproval]").Last;
    await captureApprovalLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    (await captureApprovalLocator.InnerTextAsync()).ShouldContain("Screenshot.CaptureScreenshot");
    ILocator captureApproveLocator = captureApprovalLocator.Locator("[data-qa=AgentApprove]");
    await Assertions.Expect(captureApproveLocator).ToBeFocusedAsync(new LocatorAssertionsToBeFocusedOptions { Timeout = 30_000 });
    (await captureApproveLocator.EvaluateAsync<string>(OutlineScript)).ShouldBe("solid", "Approve shows a focus ring");
    await page.Locator("[data-qa=AgentAsk]").ScreenshotAsync(new LocatorScreenshotOptions { Path = ScreenshotPath("ask-approval-focused.png") });

    await page.Keyboard.PressAsync("Escape");
    await Assertions.Expect(captureApprovalLocator.Locator("[data-qa=AgentApprovalStatus]"))
      .ToHaveTextAsync("Rejected", new LocatorAssertionsToHaveTextOptions { Timeout = 30_000 });
    await Assertions.Expect(captureApprovalLocator.Locator("[data-qa=AgentApprove]")).ToHaveCountAsync(0);

    await Assertions.Expect(inputLocator).ToBeEnabledAsync(new LocatorAssertionsToBeEnabledOptions { Timeout = 30_000 });
    await inputLocator.FillAsync("Where can I add a passkey?");
    await inputLocator.PressAsync("Enter");
    await page.Locator(".sc-ai-root").GetByText("You can do that on the").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    await Assertions.Expect(inputLocator).ToBeEnabledAsync(new LocatorAssertionsToBeEnabledOptions { Timeout = 30_000 });
    await inputLocator.FillAsync("Take me there");
    await inputLocator.PressAsync("Enter");
    ILocator navigateApprovalLocator = page.Locator("[data-qa=AgentApproval]").Filter(new LocatorFilterOptions { HasText = "navigate" }).Last;
    await navigateApprovalLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    (await page.Locator("[data-qa=AgentApprove]").CountAsync()).ShouldBe(1, "only the newest card is pending");
    await Assertions.Expect(navigateApprovalLocator.Locator("[data-qa=AgentApprove]"))
      .ToBeFocusedAsync(new LocatorAssertionsToBeFocusedOptions { Timeout = 30_000 });
    new Uri(page.Url).AbsolutePath.ShouldBe("/");
    await page.Locator("[data-qa=AgentAsk]").ScreenshotAsync(new LocatorScreenshotOptions { Path = ScreenshotPath("ask-navigate-approve-focused.png") });

    await page.Keyboard.PressAsync("Enter");
    await page.WaitForURLAsync("**/Settings", new PageWaitForURLOptions { Timeout = 60_000 });
    session.AssertNoWasmFailures();
  }

  public static async Task WebMcp_Banner_Should_Focus_Approve_Reject_On_Escape_And_Leave_A_Draft_Alone()
  {
    await using HostGraph hostGraph = await CreateHostAsync();
    await using Session session = await Session.StartAsync<AskApprovalFocus_Given_Wasm>();
    IPage page = session.Page;
    await page.Context.AddInitScriptAsync(ModelContextScript);
    await session.GoHomeAsync();
    await session.WaitForConfigurationProbeAsync(0);
    int signedOutProbes = session.ConfigurationStatuses.Count;
    await session.SignInWithNewPasskeyAsync();
    await session.WaitForConfigurationProbeAsync(signedOutProbes);
    await session.GoHomeAsync();

    await StartNavigateAsync(page);
    ILocator bannerLocator = page.Locator("[data-qa=WebMcpApproval]");
    await bannerLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    ILocator approveLocator = page.Locator("[data-qa=WebMcpApprove]");
    await Assertions.Expect(approveLocator).ToBeFocusedAsync(new LocatorAssertionsToBeFocusedOptions { Timeout = 30_000 });
    (await approveLocator.EvaluateAsync<string>(OutlineScript)).ShouldBe("solid", "Approve shows a focus ring");
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("webmcp-approval-focused.png") });

    await page.Keyboard.PressAsync("Escape");
    await bannerLocator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 30_000 });
    string rejected = await page.EvaluateAsync<string>("() => globalThis.__focusNavigate");
    Console.WriteLine("WEBMCP-ESCAPE-PROOF " + rejected);
    new Uri(page.Url).AbsolutePath.ShouldBe("/");

    string state = await session.OpenAskAsync(signedIn: true);
    state.ShouldBe("Configured", $"Ask text: {await session.AskTextAsync()}");
    ILocator inputLocator = page.Locator(".sc-ai-input__textarea");
    await Assertions.Expect(inputLocator).ToBeFocusedAsync(new LocatorAssertionsToBeFocusedOptions { Timeout = 30_000 });
    await page.Keyboard.TypeAsync("Where can I add a passkey?");
    await StartNavigateAsync(page);
    await bannerLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
    await page.WaitForTimeoutAsync(1_000);
    await Assertions.Expect(inputLocator).ToBeFocusedAsync();
    await Assertions.Expect(approveLocator).Not.ToBeFocusedAsync();
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("webmcp-approval-draft-keeps-focus.png") });

    int completionsBefore = session.Completions.Count;
    await page.Keyboard.PressAsync("Enter");
    await page.Locator(".sc-ai-root").GetByText("You can do that on the").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    session.Completions.Count.ShouldBeGreaterThan(completionsBefore, "Enter sent the draft");
    await Assertions.Expect(bannerLocator).ToBeVisibleAsync();
    new Uri(page.Url).AbsolutePath.ShouldBe("/", "Enter in the composer did not approve");
    await page.Locator("[data-qa=WebMcpReject]").ClickAsync();
    await bannerLocator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 30_000 });
    session.AssertNoWasmFailures();
  }

  private static Task<HostGraph> CreateHostAsync() =>
    HostGraphFactory.CreateWebAsync(serviceCollection =>
      serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions =>
      {
        aiChatOptions.UseFakeUpstream = true;
        aiChatOptions.ApiKey = "playwright-placeholder-key";
        aiChatOptions.Endpoint = AiChatDefaults.DefaultEndpoint;
        aiChatOptions.Model = AiChatDefaults.DefaultModel;
      }));

  private static async Task SignInAndOpenAskAsync(Session session)
  {
    await session.GoHomeAsync();
    await session.WaitForConfigurationProbeAsync(0);
    int signedOutProbes = session.ConfigurationStatuses.Count;
    await session.SignInWithNewPasskeyAsync();
    await session.WaitForConfigurationProbeAsync(signedOutProbes);
    await session.GoHomeAsync();
    string state = await session.OpenAskAsync(signedIn: true);
    state.ShouldBe("Configured", $"Ask text: {await session.AskTextAsync()}");
  }

  private static async Task StartNavigateAsync(IPage page)
  {
    DateTime deadline = DateTime.UtcNow.AddSeconds(30);
    while (!await page.EvaluateAsync<bool>(StartNavigateScript))
    {
      DateTime.UtcNow.ShouldBeLessThan(deadline, "the Blazor navigate was never registered on the model context");
      await page.WaitForTimeoutAsync(200);
    }
  }
}
