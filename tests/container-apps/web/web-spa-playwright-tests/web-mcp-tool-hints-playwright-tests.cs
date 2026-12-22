#region Purpose
// Browser proof that the tools .NET publishes after Blazor starts reach registerTool with their WebMCP annotations.
#endregion

#region Design
// The page-load probe (PageLoad_Given_ModelContext.ProbeScript) is installed before page scripts
// and records every registerTool call with its annotations. The in-process web host runs
// InteractiveWebAssembly with prerender, as site-map-playwright-tests.cs does (no Aspire AppHost).
// An anonymous visitor on / gets navigate, site_map, and page_context from the Blazor publish. The
// wait is for page_context registered after window.Blazor exists. page_context carries readOnlyHint
// and untrustedContentHint, site_map carries readOnlyHint, and the published navigate carries no
// annotations object, because web-mcp.ts leaves out a false or null hint. The screenshot is the
// task's evidence of the page the list was published on.
#endregion

namespace WebMcpPageLoadPlaywright_;

using static NarrowShellPlaywright_.NarrowShellLayoutMetrics;

internal class WebMcpToolHints_Given_ModelContext
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<WebMcpToolHints_Given_ModelContext>();

  public static async Task Published_Tools_Should_Carry_Annotations()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(serviceCollection =>
      serviceCollection.AddSingleton<IOptions<BlazorSettings>>(Options.Create(new BlazorSettings
      {
        RenderMode = TimeWarp.Architecture.Configuration.RenderMode.InteractiveWebAssembly,
        Prerender = true,
      })));
    _ = hostGraph;
    PlaywrightBrowserSession playwrightBrowserSession = await PlaywrightBrowserSession.GetAsync();
    await using IBrowserContext browserContext = await playwrightBrowserSession.Inner.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
    });
    await browserContext.AddInitScriptAsync(PageLoad_Given_ModelContext.ProbeScript);
    IPage page = await browserContext.NewPageAsync();
    await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 60_000,
    });
    await WaitInteractiveAsync(page);
    await page.WaitForFunctionAsync
    (
      "() => (globalThis.__probeTools || []).some(t => t.name === 'page_context' && t.blazor !== 'undefined')",
      null,
      new PageWaitForFunctionOptions { Timeout = 60_000 }
    );

    string toolsJson = await page.EvaluateAsync<string>(
      "() => JSON.stringify((globalThis.__probeTools || []).filter(t => t.blazor !== 'undefined'))");
    Console.WriteLine($"WEBMCP-PROOF browser tools={toolsJson}");
    using JsonDocument jsonDocument = JsonDocument.Parse(toolsJson);
    Dictionary<string, JsonElement> published = [];
    foreach (JsonElement toolJsonElement in jsonDocument.RootElement.EnumerateArray())
    {
      published[toolJsonElement.GetProperty("name").GetString()!] = toolJsonElement.Clone();
    }

    JsonElement pageContextAnnotations = published["page_context"].GetProperty("annotations");
    pageContextAnnotations.GetProperty("readOnlyHint").GetBoolean().ShouldBeTrue();
    pageContextAnnotations.GetProperty("untrustedContentHint").GetBoolean().ShouldBeTrue();
    pageContextAnnotations.EnumerateObject().Count().ShouldBe(2);

    JsonElement siteMapAnnotations = published["site_map"].GetProperty("annotations");
    siteMapAnnotations.GetProperty("readOnlyHint").GetBoolean().ShouldBeTrue();
    siteMapAnnotations.EnumerateObject().Count().ShouldBe(1);

    published["navigate"].GetProperty("annotations").ValueKind.ShouldBe(JsonValueKind.Null);

    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = WebSpaPlaywright_.PlaywrightScreenshot.PathFor<WebMcpToolHints_Given_ModelContext>("home.png"),
      FullPage = true,
    });
  }
}
