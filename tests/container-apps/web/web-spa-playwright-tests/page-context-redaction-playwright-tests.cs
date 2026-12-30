#region Purpose
// Browser proof that the page_context walk honors data-agent-hidden and data-agent-secret, and that
// the passkey fingerprint, the chat key suffixes (Admin → AI and Profile), and a principal's email
// (list and detail) never reach page_context.
#endregion

#region Design
// Walk test: the real page-surface.js module from the running app summarizes a detached fixture
// with nested, inherited, and shadow-root markers; no sign-in is needed.
// page_context test: an init script installs a document.modelContext that keeps each registered
// tool by name (and drops it when its signal aborts), so the test calls the same page_context
// execute an external agent would. The host swaps in MemoryProtectedSecretStore so Admin → AI can
// save a key, and AcceptingChatTargetProbe so Profile can save a personal key without calling the provider.
// The first passkey account is Administrator, which can open Admin → AI, the principals list,
// and its own principal page. Each check waits for the secret on screen first, then asks
// page_context. page_context caps its summary at 2000 characters, and on Profile the language list
// fills that before the chat target section, so the test also runs the real walk over the rendered section
// (SummarizeAsync) and asserts the sentence is there with the suffix redacted.
// Settings can return just the Passkeys heading before the credential row reaches the summary.
// Wait for the public Created text on that row and reject fingerprint leaks even during loading.
// A full-page screenshot of each page goes to the test bin output (PlaywrightScreenshot.PathFor).
#endregion

namespace PageContextRedactionPlaywright_;

internal class PageContextRedaction_Given_Wasm
{
  private const string KeySecret = "xai-redaction-5821";
  private const string KeySuffix = "5821";
  private const string PersonalKeySecret = "xai-personal-7342";
  private const string PersonalKeySuffix = "7342";
  private const string Email = "ada.redaction@example.test";
  private const string Redacted = "[redacted]";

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
  globalThis.__redactionTools = tools;
})();
""";

  private const string CallPageContextScript =
"""
async () => {
  const tool = globalThis.__redactionTools && globalThis.__redactionTools.get("page_context");
  if (!tool) {
    return "";
  }

  return JSON.stringify(await tool.execute({}));
}
""";

  private const string SummarizeScript =
"""
async (selector) => {
  const module = await import(new URL("./js/features/page-surface.js", document.baseURI).href);
  const root = document.querySelector(selector);
  return root ? module.summarize(root).summary : "";
}
""";

  private const string WalkFixtureScript =
"""
async () => {
  const module = await import(new URL("./js/features/page-surface.js", document.baseURI).href);
  const root = document.createElement("div");
  root.innerHTML = `
    <h1>Visible heading</h1>
    <h2 data-agent-secret>Secret heading 1234</h2>
    <section data-agent-hidden>
      <h2>Hidden heading</h2>
      <button>Hidden button</button>
      <ul><li id="hidden-item">Hidden item</li></ul>
      <form><input name="hiddenForm"></form>
    </section>
    <p>Key ends in <span data-agent-secret>9876</span>.</p>
    <button>Save</button>
    <button data-agent-secret>Token abcd</button>
    <ul>
      <li id="row-1">Row one</li>
      <li id="row-2" data-agent-secret>ada@example.test</li>
      <li id="row-3">Owner <span data-agent-hidden>hidden-owner</span>visible</li>
    </ul>
    <div data-agent-secret><ul><li id="row-4">nested-secret</li></ul></div>
    <form>
      <legend>Profile</legend>
      <input name="email">
      <span data-agent-hidden><input name="hiddenField"></span>
      <textarea name="note">draft text</textarea>
    </form>
    <div id="shadow-host"></div>
    <div id="secret-host" data-agent-secret></div>`;
  root.querySelector("#shadow-host").attachShadow({ mode: "open" }).innerHTML =
    "<h3>Shadow heading</h3><h3 data-agent-secret>Shadow secret</h3>";
  root.querySelector("#secret-host").attachShadow({ mode: "open" }).innerHTML =
    "<h4>Shadow inherited</h4>";

  const hiddenRoot = document.createElement("div");
  hiddenRoot.setAttribute("data-agent-hidden", "");
  hiddenRoot.innerHTML = "<h1>Hidden root</h1>";
  const secretRoot = document.createElement("div");
  secretRoot.setAttribute("data-agent-secret", "");
  secretRoot.innerHTML = "<h1>Secret root</h1>";
  return JSON.stringify({
    fixture: module.summarize(root),
    hidden: module.summarize(hiddenRoot),
    secret: module.summarize(secretRoot),
  });
}
""";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PageContextRedaction_Given_Wasm>();

  public static async Task Walk_Should_Skip_Hidden_And_Redact_Secret()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync();
    _ = hostGraph;
    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      Locale = "en-US",
    });
    IPage page = await browserContext.NewPageAsync();
    await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    await page.Locator(".twe-appbar").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });

    string json = await page.EvaluateAsync<string>(WalkFixtureScript);
    Console.WriteLine("PAGE-SURFACE-REDACTION " + json);
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement fixture = jsonDocument.RootElement.GetProperty("fixture");

    Strings(fixture.GetProperty("headings")).ShouldBe(
      ["Visible heading", Redacted, "Shadow heading", Redacted, Redacted]);
    Strings(fixture.GetProperty("buttons")).ShouldBe(["Save", Redacted]);

    List<string> items = [];
    foreach (JsonElement item in fixture.GetProperty("items").EnumerateArray())
    {
      items.Add(item.GetProperty("id").GetString() + "=" + item.GetProperty("text").GetString());
    }

    items.ShouldBe(["row-1=Row one", $"row-2={Redacted}", "row-3=Owner visible", $"row-4={Redacted}"]);

    JsonElement form = fixture.GetProperty("forms").EnumerateArray().ShouldHaveSingleItem();
    form.GetProperty("name").GetString().ShouldBe("Profile");
    Strings(form.GetProperty("fields")).ShouldBe(["email", "note"]);

    string summary = fixture.GetProperty("summary").GetString().ShouldNotBeNull();
    summary.ShouldContain("Visible heading");
    summary.ShouldContain($"Key ends in {Redacted} .");
    summary.ShouldContain("Owner visible");
    foreach (string leak in new[] { "1234", "Hidden", "9876", "abcd", "ada@example.test", "hidden-owner", "nested-secret", "draft text" })
    {
      summary.ShouldNotContain(leak);
    }

    JsonElement hidden = jsonDocument.RootElement.GetProperty("hidden");
    hidden.GetProperty("headings").GetArrayLength().ShouldBe(0);
    hidden.GetProperty("summary").GetString().ShouldBe("");

    JsonElement secret = jsonDocument.RootElement.GetProperty("secret");
    Strings(secret.GetProperty("headings")).ShouldBe([Redacted]);
    secret.GetProperty("summary").GetString().ShouldBe(Redacted);
  }

  public static async Task PageContext_Should_Redact_Fingerprint_Key_Suffix_And_Email()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(serviceCollection =>
    {
      serviceCollection.PostConfigure<AiChatOptions>(aiChatOptions => aiChatOptions.ApiKey = "");
      serviceCollection.RemoveAll<IProtectedSecretStore>();
      serviceCollection.AddSingleton<IProtectedSecretStore, MemoryProtectedSecretStore>();
      serviceCollection.RemoveAll<IChatTargetProbe>();
      serviceCollection.AddSingleton<IChatTargetProbe, AcceptingChatTargetProbe>();
    });

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
      Locale = "en-US",
    });
    await browserContext.AddInitScriptAsync(ModelContextScript);
    IPage page = await browserContext.NewPageAsync();
    await DrawerCloseAsserts.SignInWithNewPasskeyAsync(page, browserContext);

    ILocator fingerprintLocator = page.Locator("[data-qa=CredentialFingerprint]").First;
    await fingerprintLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    string fingerprint = (await fingerprintLocator.InnerTextAsync()).Trim();
    fingerprint.ShouldNotBeNullOrWhiteSpace();
    string settings = await PageContextAsync(page, "/Settings", fingerprint);
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<PageContextRedaction_Given_Wasm>("settings.png"),
      FullPage = true,
    });
    settings.ShouldNotContain(fingerprint);
    settings.ShouldContain(Redacted);

    await PlaywrightPageLoad.GotoAsync(page, "/Admin/AI");
    ILocator inputLocator = page.Locator("[data-qa=ChatApiKeyInput]");
    await inputLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    await inputLocator.Locator("input").FillAsync(KeySecret);
    await page.Locator("[data-qa=ChatApiKeySave]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=ChatTargetStatus]")).ToContainTextAsync(
      KeySuffix,
      new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });
    string ai = await PageContextAsync(page, "/Admin/AI");
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<PageContextRedaction_Given_Wasm>("admin-ai.png"),
      FullPage = true,
    });
    ai.ShouldNotContain(KeySuffix);
    ai.ShouldContain(Redacted);
    ai.ShouldContain("Chat target");
    await AssertChatTagAsync(page, KeySuffix);

    await PlaywrightPageLoad.GotoAsync(page, "/Profile");
    ILocator emailLocator = page.Locator("[data-qa=ProfileEmail] input");
    await emailLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    await page.Locator("[data-qa=ProfileDisplayName] input").FillAsync("Ada Redaction");
    await emailLocator.FillAsync(Email);
    await page.Locator("[data-qa=ProfileSave]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=ShellUserCard]")).ToContainTextAsync(
      "Ada Redaction",
      new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });

    ILocator personalKeyLocator = page.Locator("[data-qa=UserChatApiKeyInput]");
    await personalKeyLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
    await personalKeyLocator.Locator("input").FillAsync(PersonalKeySecret);
    await page.Locator("[data-qa=UserChatApiKeySave]").ClickAsync();
    await Assertions.Expect(page.Locator("[data-qa=UserChatTargetStatus]")).ToContainTextAsync(
      PersonalKeySuffix,
      new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });
    string profile = await PageContextAsync(page, "/Profile");
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<PageContextRedaction_Given_Wasm>("profile.png"),
      FullPage = true,
    });
    profile.ShouldNotContain(PersonalKeySuffix);
    string keySection = await SummarizeAsync(page, "[data-qa=UserChatTargetSettings]");
    keySection.ShouldContain($"ends in … {Redacted} .");
    keySection.ShouldNotContain(PersonalKeySuffix);
    await AssertChatTagAsync(page, PersonalKeySuffix);

    await PlaywrightPageLoad.GotoAsync(page, "/Admin/Principals");
    await Assertions.Expect(page.Locator("[data-qa=AdminPrincipalRowEmail]").First).ToContainTextAsync(
      Email,
      new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
    string principals = await PageContextAsync(page, "/Admin/Principals");
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<PageContextRedaction_Given_Wasm>("admin-principals.png"),
      FullPage = true,
    });
    principals.ShouldNotContain(Email);
    principals.ShouldContain(Redacted);

    PrincipalId principalId = await AdministratorIdAsync(hostGraph);
    string principalPath = $"/Admin/Principals/{principalId.Value:D}";
    await PlaywrightPageLoad.GotoAsync(page, principalPath);
    await Assertions.Expect(page.Locator("[data-qa=AdminPrincipalEmail]")).ToContainTextAsync(
      Email,
      new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
    string principal = await PageContextAsync(page, principalPath);
    await page.ScreenshotAsync(new PageScreenshotOptions
    {
      Path = PlaywrightScreenshot.PathFor<PageContextRedaction_Given_Wasm>("admin-principals-id.png"),
      FullPage = true,
    });
    principal.ShouldNotContain(Email);
    principal.ShouldContain("Email");
    principal.ShouldContain(Redacted);
  }

  private static async Task AssertChatTagAsync(IPage page, string suffix)
  {
    await page.EvaluateAsync(
"""
async () => {
  const tag = await import(new URL("./js/features/ask-tag.js", document.baseURI).href);
  if (!tag.Start("body", "redaction")) throw new Error("Tag pick did not start");
}
""");
    await page.GetByRole(AriaRole.Heading, new() { Name = "Chat target", Exact = true }).ClickAsync();
    string payload = await page.EvaluateAsync<string>(
"""
async () => {
  const tag = await import(new URL("./js/features/ask-tag.js", document.baseURI).href);
  return await tag.Answer("redaction");
}
""");
    payload.ShouldContain("Chat target");
    payload.ShouldContain(Redacted);
    payload.ShouldNotContain(suffix);
  }

  private static async Task<string> PageContextAsync(IPage page, string path, string? fingerprint = null)
  {
    string marker = $"\"path\":\"{path}\"";
    string last = "";
    for (int attempt = 0; attempt < 60; attempt++)
    {
      last = await page.EvaluateAsync<string>(CallPageContextScript);
      if (fingerprint is not null)
      {
        last.ShouldNotContain(fingerprint);
      }

      if ((fingerprint is null || last.Contains("Created ", StringComparison.Ordinal))
        && last.Contains(marker, StringComparison.Ordinal) && last.Contains("\"headings\":[\"", StringComparison.Ordinal))
      {
        Console.WriteLine($"PAGE-CONTEXT-REDACTION {path} {last}");
        return last;
      }

      await page.WaitForTimeoutAsync(500);
    }

    throw new InvalidOperationException($"page_context never described {path} with a page body. Last: {last}");
  }

  private static async Task<string> SummarizeAsync(IPage page, string selector)
  {
    string summary = await page.EvaluateAsync<string>(SummarizeScript, selector);
    Console.WriteLine($"PAGE-SURFACE-SECTION {selector} {summary}");
    return summary;
  }

  private static async Task<PrincipalId> AdministratorIdAsync(HostGraph hostGraph)
  {
    await using AsyncServiceScope asyncServiceScope =
      hostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    foreach (Principal principal in await principalStore.ListPrincipalsAsync())
    {
      IReadOnlyList<RoleId> roleIds = await principalRoleStore.GetRoleIdsAsync(principal.Id);
      if (roleIds.Contains(RoleIds.AdministratorRoleId))
      {
        return principal.Id;
      }
    }

    throw new InvalidOperationException("The first passkey account claims Administrator.");
  }

  private static List<string> Strings(JsonElement arrayJsonElement)
  {
    List<string> values = [];
    foreach (JsonElement element in arrayJsonElement.EnumerateArray())
    {
      values.Add(element.GetString() ?? "");
    }

    return values;
  }
}
