#region Purpose
// Browser proof that Ask sends wire tool aliases to the model and shows the dotted catalog name on the approval card.
#endregion

#region Design
// Task 614. Anthropic rejects a tool name with a dot, so every tool the model sees is the wire
// alias (Screenshot_CaptureScreenshot), while the panel shows the catalog name the person knows
// (Screenshot.CaptureScreenshot). Same host as the other AskSignIn classes: in-process Web.Server,
// fake upstream, a passkey account from a Chrome virtual authenticator. Sign-in lands on
// /Settings, where "screenshot" makes the fake call the capture tool it was offered by alias.
// The card is captured, rejected, and a later turn is sent. Every recorded completion body
// carries only wire names in tools and replayed tool calls, and the later turn replays the alias.
#endregion

namespace AskSignInPlaywright_;

using static AskSignInPlaywright_.AskSignInTestFixture;

internal class AskToolAlias_Given_Wasm
{
  private const string CaptureWireName = "Screenshot_CaptureScreenshot";
  private const string CaptureCatalogName = "Screenshot.CaptureScreenshot";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskToolAlias_Given_Wasm>();

  public static async Task Approval_Should_Show_The_Catalog_Name_While_The_Model_Gets_The_Alias()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(serviceCollection =>
      serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions =>
      {
        aiChatOptions.UseFakeUpstream = true;
        aiChatOptions.ApiKey = "playwright-placeholder-key";
        aiChatOptions.Endpoint = AiChatDefaults.DefaultEndpoint;
        aiChatOptions.Model = AiChatDefaults.DefaultModel;
      }));

    await using Session session = await Session.StartAsync<AskToolAlias_Given_Wasm>();
    IPage page = session.Page;
    await session.GoHomeAsync();
    await session.WaitForConfigurationProbeAsync(0);
    int signedOutProbes = session.ConfigurationStatuses.Count;
    await session.SignInWithNewPasskeyAsync();
    await session.WaitForConfigurationProbeAsync(signedOutProbes);
    (await session.OpenAskAsync(signedIn: true)).ShouldBe("Configured", await session.AskTextAsync());

    ILocator inputLocator = page.Locator(".twe-agent-ask .sc-ai-input__textarea");
    await inputLocator.FillAsync("screenshot of this page please");
    await inputLocator.PressAsync("Enter");

    ILocator approvalLocator = page.Locator("[data-qa=AgentApproval]").First;
    await approvalLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    string card = await approvalLocator.InnerTextAsync();
    card.ShouldContain($"Allow {CaptureCatalogName}?");
    card.ShouldNotContain(CaptureWireName);
    await page.Locator("[data-qa=AgentAsk]").ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = ScreenshotPath<AskToolAlias_Given_Wasm>("agent-ask.png"),
    });

    await approvalLocator.Locator("[data-qa=AgentReject]").ClickAsync();
    await Assertions.Expect(approvalLocator.Locator("[data-qa=AgentApprovalStatus]"))
      .ToHaveTextAsync("Rejected", new LocatorAssertionsToHaveTextOptions { Timeout = 30_000 });
    (await approvalLocator.InnerTextAsync()).ShouldContain(CaptureCatalogName);

    int sent = session.Completions.Count;
    await inputLocator.FillAsync("thanks");
    await inputLocator.PressAsync("Enter");
    DateTime deadline = DateTime.UtcNow.AddSeconds(30);
    while (session.Completions.Count <= sent && DateTime.UtcNow < deadline)
    {
      await page.WaitForTimeoutAsync(100);
    }

    List<string> bodies = session.Completions;
    bodies.Count.ShouldBeGreaterThan(sent, "the later turn did not post a completion");
    foreach (string body in bodies)
    {
      foreach (string name in ToolNames(body))
      {
        CatalogToolName.IsWireName(name).ShouldBeTrue(name);
      }
    }

    ToolNames(bodies[^1]).ShouldContain(CaptureWireName);
    CalledNames(bodies[^1]).ShouldContain(CaptureWireName, "the later turn replays the alias");
    CalledNames(bodies[^1]).ShouldNotContain(CaptureCatalogName);
    await page.Locator("[data-qa=AgentAsk]").ScreenshotAsync(new LocatorScreenshotOptions
    {
      Path = ScreenshotPath<AskToolAlias_Given_Wasm>("agent-ask-rejected.png"),
    });
    session.AssertNoWasmFailures();
  }

  private static List<string> ToolNames(string body)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(body);
    List<string> names = [];
    if (jsonDocument.RootElement.TryGetProperty("tools", out JsonElement tools))
    {
      foreach (JsonElement tool in tools.EnumerateArray())
      {
        names.Add(tool.GetProperty("name").GetString()!);
      }
    }

    names.AddRange(CalledNames(body));
    return names;
  }

  private static List<string> CalledNames(string body)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(body);
    List<string> names = [];
    foreach (JsonElement message in jsonDocument.RootElement.GetProperty("messages").EnumerateArray())
    {
      if (!message.TryGetProperty("toolCalls", out JsonElement toolCalls))
      {
        continue;
      }

      foreach (JsonElement toolCall in toolCalls.EnumerateArray())
      {
        names.Add(toolCall.GetProperty("name").GetString()!);
      }
    }

    return names;
  }
}
