#region Purpose
// Browser proof that the Agent links page shows a link's grant and opens its editor, and that the
// feedback item pages show a change a linked agent made for its human.
#endregion

#region Design
// Task 409. Postgres host (feedback has no in-memory store); template.json drops this file when
// postgres is off, with the other feedback Playwright proofs. The first passkey account is
// Administrator. The test reads that account's id from /AgentLinks, then seeds an approved link
// with a grant (feedback.file.self, expiring in 7 days, used an hour ago) and a feedback item the
// agent filed and replied to for that human, through the real stores and domain methods the
// delegated handlers call. The token and bearer path is proved in the web-server integration
// tests (AgentLinkDelegation_). Shots go to test output (PlaywrightScreenshot).
// OpenGrantEditorAsync clicks until the editor opens: the page is prerendered, and a click that
// lands before the WebAssembly runtime attaches does nothing (the OpenAskPanelAsync pattern).
// The editor shot scrolls Save into view first: the shell scrolls its content pane, so a
// full-page shot stops at the viewport.
#endregion

namespace AgentLinkGrantPlaywright_;

using static FeedbackAttachmentPlaywright_.FeedbackAttachmentTestFixture;

internal class AgentLinkGrant_Given_Wasm
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AgentLinkGrant_Given_Wasm>();

  private static string ScreenshotPath(string fileName) =>
    PlaywrightScreenshot.PathFor<AgentLinkGrant_Given_Wasm>(fileName);

  public static async Task Pages_Should_ShowTheGrant_And_TheLinkedAgent()
  {
    await using HostGraph hostGraph = await PostgresWebHost.CreateWebAsync();
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();
    ConcurrentQueue<string> consoleConcurrentQueue = new();
    page.Console += (_, consoleMessage) => consoleConcurrentQueue.Enqueue($"{consoleMessage.Type}: {consoleMessage.Text}");
    page.PageError += (_, error) => consoleConcurrentQueue.Enqueue(error);

    await SignInWithNewPasskeyAsync(page, browserContext);
    string origin = InProcTestPorts.WebHostUrl.TrimEnd('/');
    await GotoAsync(page, origin + "/AgentLinks");
    ILocator accountIdLocator = page.Locator("[data-qa=AccountId]");
    await accountIdLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    var humanPrincipalId = TimeWarp.Identity.PrincipalId.Parse((await accountIdLocator.InnerTextAsync()).Trim(), null);
    var agentPrincipalId = TimeWarp.Identity.PrincipalId.New();

    await using AsyncServiceScope asyncServiceScope = hostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IServiceProvider serviceProvider = asyncServiceScope.ServiceProvider;
    DateTimeOffset now = serviceProvider.GetRequiredService<TimeProvider>().GetUtcNow();

    var agentHumanLink = TimeWarp.Architecture.Features.AgentLinks.Domain.AgentHumanLink.Create(agentPrincipalId, humanPrincipalId);
    agentHumanLink.Approve();
    agentHumanLink.SetGrant(false, [PermissionIds.FeedbackFileSelf], now.AddDays(7), now);
    agentHumanLink.RecordDelegatedUse(now.AddHours(-1));
    await serviceProvider.GetRequiredService<TimeWarp.Architecture.Features.AgentLinks.Application.IAgentHumanLinkStore>().AddAsync(agentHumanLink);

    var feedbackItem = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackItem.File(
      humanPrincipalId,
      TimeWarp.Architecture.Features.Feedback.Domain.FeedbackKind.BugReport,
      "Filed by my linked agent",
      "The agent filed this for me.",
      now,
      filedByAgentPrincipalId: agentPrincipalId);
    feedbackItem.AddFilerReply(humanPrincipalId, "A follow-up the agent added for me.", now.AddMinutes(1), agentPrincipalId);
    await serviceProvider.GetRequiredService<TimeWarp.Architecture.Features.Feedback.Application.IFeedbackStore>().AddAsync(feedbackItem);

    await GotoAsync(page, origin + "/AgentLinks");
    ILocator grantTextLocator = page.Locator("[data-qa=AgentLinkGrantText]");
    await WaitOrExplainAsync(page, consoleConcurrentQueue, grantTextLocator, "agent-links-failed.png");
    (await grantTextLocator.InnerTextAsync()).ShouldContain(PermissionIds.FeedbackFileSelf);
    (await page.Locator("[data-qa=AgentLinkLastUse]").InnerTextAsync()).ShouldNotContain("Never");
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("agent-links.png"), FullPage = true });

    await OpenGrantEditorAsync(page);
    await page.Locator("[data-qa=AgentLinkGrantSave]").ScrollIntoViewIfNeededAsync();
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("agent-links-grant-editor.png"), FullPage = true });

    await GotoAsync(page, $"{origin}/Feedback/{feedbackItem.Id.Value:D}");
    await WaitOrExplainAsync(page, consoleConcurrentQueue, page.Locator("[data-qa=FeedbackViaAgent]").First, "feedback-item-failed.png");
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("feedback-item.png"), FullPage = true });

    await GotoAsync(page, $"{origin}/Admin/Feedback/{feedbackItem.Id.Value:D}");
    await WaitOrExplainAsync(page, consoleConcurrentQueue, page.Locator("[data-qa=AdminFeedbackFiledByAgentValue]"), "admin-feedback-item-failed.png");
    (await page.Locator("[data-qa=AdminFeedbackViaAgent]").First.InnerTextAsync()).ShouldContain(agentPrincipalId.ToString());
    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("admin-feedback-item.png"), FullPage = true });

    string log = string.Join('\n', consoleConcurrentQueue);
    log.ShouldNotContain("Unhandled exception rendering component");
  }

  private static async Task OpenGrantEditorAsync(IPage page)
  {
    ILocator editorLocator = page.Locator("[data-qa=AgentLinkGrantEditor]");
    for (int attempt = 0; attempt < 15; attempt++)
    {
      await page.Locator("[data-qa=EditAgentLinkGrant]").ClickAsync();
      try
      {
        await editorLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 4_000 });
        return;
      }
      catch (TimeoutException)
      {
      }
    }

    await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath("agent-links-editor-failed.png"), FullPage = true });
    throw new TimeoutException("Change grant did not open the grant editor.");
  }

  private static Task GotoAsync(IPage page, string url) =>
    page.GotoAsync(url, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 120_000 });

  private static async Task WaitOrExplainAsync(IPage page, ConcurrentQueue<string> consoleConcurrentQueue, ILocator locator, string failedShot)
  {
    try
    {
      await locator.WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    }
    catch (TimeoutException timeoutException)
    {
      await page.ScreenshotAsync(new PageScreenshotOptions { Path = ScreenshotPath(failedShot), FullPage = true });
      string text = await page.Locator("body").InnerTextAsync();
      string log = string.Join('\n', consoleConcurrentQueue);
      throw new TimeoutException($"{locator} did not appear at {page.Url}. Page:\n{text}\nConsole:\n{log}", timeoutException);
    }
  }
}
