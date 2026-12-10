#region Purpose
// Agent-readiness suite: fetches every discovery surface on the real web-server host and checks
// what the isitagentready scanner checks (status, media type, Link headers, CORS, RFC 9727, ARD).
#endregion

#region Design
// One host graph for the class (C-create). Each request uses its own HttpClient on the server's
// base address, so no cookie jar is shared and the Host header is the test server's authority.
// The expected origin is that base address: the documents must build absolute URLs from the
// request, so a run on any port proves no deployment host is baked in. The forwarded-origin test
// sends X-Forwarded-Proto and X-Forwarded-Host and expects them in every href.
// Free discovery routes must answer 200, never 402. Skill digests are recomputed from the bytes
// the host serves, so an edited SKILL.md without an index.json update fails here.
// The production hostname check covers every body this suite reads. HEAD is checked on the
// generated documents (RFC 9727 section 2 for the API Catalog; robots.txt answered HEAD as a
// static file before it was generated; poppy.json answers HEAD the same way). Search HEAD is
// checked with q, because a missing q is 400.
// Search queries that only an OpenAPI operation (agent-chat) or an anonymous page description
// (grouped by section, /SiteMap) matches prove those parts of the index load; the static files
// never contain them. Admin, principals, claims, and roles prove no /Admin, /Developer, or admin
// API path reaches a result.
// HEAD of the Web Bot Auth directory is in HeadPaths. The JWKS body and its signature are
// asserted by SignedDirectory_.
#endregion

namespace AgentReadiness_;

[TestTag("AgentDiscovery")]
internal class WebServer_Given_
{
  private const string ProductionHost = "arch.timewarp.work";
  private const string ForwardedHost = "agents.example.test";

  private static readonly string[] HeadPaths =
  [
    "/.well-known/api-catalog",
    "/.well-known/ai-catalog.json",
    "/robots.txt",
    "/.well-known/poppy.json",
    "/.well-known/http-message-signatures-directory",
  ];

  private static readonly string[] AiCatalogEntryPaths =
  [
    "/openapi/v1.json",
    "/.well-known/agent-skills/index.json",
    "/.well-known/agent-card.json",
    "/.well-known/webmcp.json",
  ];

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  private static Uri BaseAddressUri => WebTestServerApplication.HttpClient.BaseAddress!;

  private static string Origin => BaseAddressUri.GetLeftPart(UriPartial.Authority) + "/";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<WebServer_Given_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Home_Html_Should_Send_Link_Headers_And_Link_The_Ai_Catalog()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/", "text/html");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("text/html");
    ShouldCarryHomeLinks(httpResponseMessage);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    html.ShouldContain("<link rel=\"ai-catalog\" href=\"/.well-known/ai-catalog.json\"");
    html.ShouldNotContain(ProductionHost);
    MetaContent(html, "agent:endpoint").ShouldBe(Origin + ".well-known/search?q={query}");
    MetaContent(html, "agent:method").ShouldBe("GET");
    MetaContent(html, "agent:instructions").ShouldContain("search API");
    MetaContent(html, "agent:documentation").ShouldBe("https://developers.cloudflare.com/ai-search/how-to/search-for-agents/");
  }

  public static async Task Home_Markdown_Should_Send_Link_Headers()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/", "text/markdown");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("text/markdown");
    ShouldCarryHomeLinks(httpResponseMessage);
    string markdown = await httpResponseMessage.Content.ReadAsStringAsync();
    markdown.ShouldContain("/.well-known/api-catalog");
    markdown.ShouldContain("/.well-known/ai-catalog.json");
    markdown.ShouldNotContain(ProductionHost);
    ShouldAdvertiseSearch(markdown);
  }

  public static async Task ApiCatalog_Should_Be_An_Rfc9727_Linkset_On_The_Request_Origin()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/.well-known/api-catalog");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/linkset+json");
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldNotContain(ProductionHost);
    ShouldBeApiCatalog(json, Origin);
  }

  public static async Task ApiCatalog_Should_Link_Itself_On_Get_And_Head()
  {
    using HttpResponseMessage getHttpResponseMessage = await SendAsync("/.well-known/api-catalog");
    using HttpResponseMessage headHttpResponseMessage = await SendAsync("/.well-known/api-catalog", httpMethod: HttpMethod.Head);

    foreach (HttpResponseMessage httpResponseMessage in new[] { getHttpResponseMessage, headHttpResponseMessage })
    {
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.Headers.TryGetValues("Link", out IEnumerable<string>? linkValues).ShouldBeTrue("Link header missing");
      string.Join(", ", linkValues!).ShouldContain("</.well-known/api-catalog>; rel=\"api-catalog\"");
    }
  }

  public static async Task Discovery_Documents_Should_Answer_Head()
  {
    foreach (string path in HeadPaths)
    {
      using HttpResponseMessage httpResponseMessage = await SendAsync(path, httpMethod: HttpMethod.Head);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, path);
      httpResponseMessage.Content.Headers.ContentType.ShouldNotBeNull(path);
      (await httpResponseMessage.Content.ReadAsByteArrayAsync()).Length.ShouldBe(0, path);
    }
  }

  public static async Task ApiCatalog_Should_Follow_The_Forwarded_Origin()
  {
    using HttpClient httpClient = new() { BaseAddress = BaseAddressUri };
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/.well-known/api-catalog");
    httpRequestMessage.Headers.Add("X-Forwarded-Proto", "https");
    httpRequestMessage.Headers.Add("X-Forwarded-Host", ForwardedHost);

    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    ShouldBeApiCatalog(await httpResponseMessage.Content.ReadAsStringAsync(), "https://" + ForwardedHost + "/");
  }

  public static async Task AiCatalog_Should_Be_An_Ard_Catalog_Of_Live_Surfaces()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/.well-known/ai-catalog.json");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
    httpResponseMessage.Headers.TryGetValues("Access-Control-Allow-Origin", out IEnumerable<string>? allowOriginValues).ShouldBeTrue();
    allowOriginValues!.ShouldContain("*");

    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldNotContain(ProductionHost);
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement root = jsonDocument.RootElement;
    root.GetProperty("specVersion").GetString().ShouldBe("1.0");

    JsonElement host = root.GetProperty("host");
    host.GetProperty("displayName").GetString().ShouldBe(BrandOptions.DefaultProductName);
    string expectedDid = BaseAddressUri.IsDefaultPort
      ? "did:web:" + BaseAddressUri.Host
      : "did:web:" + BaseAddressUri.Host + "%3A" + BaseAddressUri.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
    host.GetProperty("identifier").GetString().ShouldBe(expectedDid);

    JsonElement entries = root.GetProperty("entries");
    entries.GetArrayLength().ShouldBeGreaterThan(0);
    List<string> urls = [];
    foreach (JsonElement entry in entries.EnumerateArray())
    {
      string identifier = entry.GetProperty("identifier").GetString()!;
      identifier.ShouldStartWith("urn:air:" + BaseAddressUri.Host + ":");
      identifier.Split(':').Length.ShouldBeGreaterThanOrEqualTo(5, identifier);
      entry.GetProperty("displayName").GetString().ShouldNotBeNullOrWhiteSpace();
      string mediaType = entry.GetProperty("type").GetString()!;
      MediaTypeHeaderValue.TryParse(mediaType, out _).ShouldBeTrue(mediaType);
      bool hasUrl = entry.TryGetProperty("url", out JsonElement urlElement);
      bool hasData = entry.TryGetProperty("data", out _);
      (hasUrl ^ hasData).ShouldBeTrue(identifier + " must carry exactly one of url or data");
      int queries = entry.GetProperty("representativeQueries").GetArrayLength();
      queries.ShouldBeInRange(2, 5, identifier);
      if (hasUrl)
      {
        string url = urlElement.GetString()!;
        url.ShouldStartWith(Origin);
        urls.Add(url);
      }
    }

    foreach (string path in AiCatalogEntryPaths)
    {
      urls.ShouldContain(Origin + path.TrimStart('/'));
    }

    urls.ShouldNotContain(url => url.EndsWith("/mcp", StringComparison.Ordinal) || url.Contains("server-card", StringComparison.Ordinal));

    foreach (string url in urls)
    {
      using HttpResponseMessage targetHttpResponseMessage = await SendAsync(new Uri(url).PathAndQuery);
      targetHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, url);
    }
  }

  public static async Task Robots_Should_Keep_The_Policy_And_Use_Absolute_Discovery_Urls()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/robots.txt");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("text/plain");
    string robots = await httpResponseMessage.Content.ReadAsStringAsync();
    robots.ShouldNotContain(ProductionHost);
    string[] lines = robots.Split('\n', StringSplitOptions.TrimEntries);

    string[] userAgents = [.. lines.Where(static line => line.StartsWith("User-agent:", StringComparison.Ordinal))];
    userAgents.Length.ShouldBe(13);
    userAgents.ShouldContain("User-agent: GPTBot");
    userAgents.ShouldContain("User-agent: ClaudeBot");
    userAgents.ShouldContain("User-agent: CCBot");
    userAgents.ShouldContain("User-agent: *");
    lines.Count(static line => line == "Content-Signal: ai-train=yes, search=yes, ai-input=yes").ShouldBe(13);
    lines.ShouldContain("Sitemap: " + Origin + "sitemap.xml");
    lines.ShouldContain("Agentmap: " + Origin + ".well-known/ai-catalog.json");
  }

  public static async Task Sitemap_Should_List_The_Catalogs()
  {
    string sitemap = await ReadOkAsync("/sitemap.xml", "xml");

    sitemap.ShouldContain("<loc>/.well-known/api-catalog</loc>");
    sitemap.ShouldContain("<loc>/.well-known/ai-catalog.json</loc>");
    sitemap.ShouldContain("<loc>/.well-known/search</loc>");
    sitemap.ShouldContain("<loc>/.well-known/poppy.json</loc>");
  }

  public static async Task Text_Surfaces_Should_Be_Served()
  {
    string llms = await ReadOkAsync("/llms.txt", "text/plain");
    llms.ShouldContain("/.well-known/api-catalog");
    llms.ShouldContain("/.well-known/ai-catalog.json");
    llms.ShouldContain("/.well-known/http-message-signatures-directory");

    string auth = await ReadOkAsync("/auth.md", "text/markdown");
    auth.ShouldContain("passkey");
  }

  public static async Task Json_Cards_Should_Be_Served()
  {
    string serverCard = await ReadOkAsync("/.well-known/mcp/server-card.json", "application/json");
    serverCard.ShouldContain("\"status\": \"stub\"");

    string agentCard = await ReadOkAsync("/.well-known/agent-card.json", "application/json");
    using JsonDocument agentCardJsonDocument = JsonDocument.Parse(agentCard);
    agentCardJsonDocument.RootElement.ValueKind.ShouldBe(JsonValueKind.Object);

    string webMcp = await ReadOkAsync("/.well-known/webmcp.json", "application/json");
    webMcp.ShouldContain("\"transport\": \"webmcp\"");
  }

  public static async Task Agent_Skill_Digests_Should_Match_The_Served_Bytes()
  {
    string index = await ReadOkAsync("/.well-known/agent-skills/index.json", "application/json");
    using JsonDocument jsonDocument = JsonDocument.Parse(index);
    JsonElement skills = jsonDocument.RootElement.GetProperty("skills");
    skills.GetArrayLength().ShouldBeGreaterThan(0);

    using HttpClient httpClient = new() { BaseAddress = BaseAddressUri };
    foreach (JsonElement skill in skills.EnumerateArray())
    {
      string url = skill.GetProperty("url").GetString()!;
      string digest = skill.GetProperty("digest").GetString()!;
      digest.ShouldStartWith("sha256:");

      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(url);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, url);
      byte[] bytes = await httpResponseMessage.Content.ReadAsByteArrayAsync();
      string actual = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
      actual.ShouldBe(digest, url);
      Encoding.UTF8.GetString(bytes).ShouldNotContain(ProductionHost);
    }
  }

  public static async Task Search_Should_Return_Markdown_Hits_For_Passkey()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/.well-known/search?q=passkey");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("text/markdown");
    httpResponseMessage.Content.Headers.ContentType?.CharSet.ShouldBe("utf-8");
    string acceptQuery = string.Join(", ", httpResponseMessage.Headers.GetValues("Accept-Query"));
    acceptQuery.ShouldContain("text/plain");
    acceptQuery.ShouldContain("application/json");
    string markdown = await httpResponseMessage.Content.ReadAsStringAsync();
    markdown.ShouldStartWith("# Search results for: \"passkey\"\n");
    markdown.ShouldContain("passkey");
    markdown.ShouldContain("](/");
    markdown.ShouldContain(Origin);
    markdown.ShouldNotContain("<html");
    markdown.ShouldNotContain(ProductionHost);
    ((int)httpResponseMessage.StatusCode).ShouldNotBe(402);
  }

  public static async Task Search_Should_Index_A_Public_Operation()
  {
    string markdown = await SearchAsync("agent-chat");

    markdown.ShouldContain("](/api/agent-chat/");
  }

  public static async Task Search_Should_Index_An_Anonymous_Page()
  {
    string markdown = await SearchAsync("grouped by section");

    markdown.ShouldContain("](/SiteMap)");
  }

  public static async Task Search_Should_Keep_Admin_And_Developer_Paths_Out_Of_Results()
  {
    foreach (string query in (string[])["admin", "principals", "claims", "roles"])
    {
      string markdown = await SearchAsync(query);

      markdown.ShouldNotContain("](/api/admin", Case.Insensitive, query);
      markdown.ShouldNotContain("](/Admin/", Case.Insensitive, query);
      markdown.ShouldNotContain("](/Developer", Case.Insensitive, query);
      markdown.ShouldNotContain("](/api/developer", Case.Insensitive, query);
    }
  }

  public static async Task Search_Head_Should_Answer_Without_A_Body()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/.well-known/search?q=passkey", httpMethod: HttpMethod.Head);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("text/markdown");
    (await httpResponseMessage.Content.ReadAsByteArrayAsync()).Length.ShouldBe(0);
  }

  public static async Task Search_Should_Reject_A_Missing_Query_Without_Html()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/.well-known/search");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("text/plain");
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldContain("q");
    body.ShouldNotContain("<html");
    ((int)httpResponseMessage.StatusCode).ShouldNotBe(402);
  }

  public static async Task Index_Markdown_Should_Carry_The_Agent_Front_Matter()
  {
    string markdown = await ReadOkAsync("/index.md", "text/markdown");
    ShouldAdvertiseSearch(markdown);
    markdown.ShouldContain("TimeWarp.Architecture");
    markdown.ShouldContain("markdown twin");
  }

  public static async Task Poppy_Should_Be_Website_Only_On_The_Request_Host()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/.well-known/poppy.json");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
    ((int)httpResponseMessage.StatusCode).ShouldNotBe(402);
    ShouldBeWebsitePoppy(await httpResponseMessage.Content.ReadAsStringAsync(), BaseAddressUri.Host);
  }

  public static async Task Poppy_Should_Strip_A_Leading_Www_From_The_Forwarded_Host()
  {
    using HttpClient httpClient = new() { BaseAddress = BaseAddressUri };
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/.well-known/poppy.json");
    httpRequestMessage.Headers.Add("X-Forwarded-Proto", "https");
    httpRequestMessage.Headers.Add("X-Forwarded-Host", "www." + ForwardedHost);

    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    ShouldBeWebsitePoppy(await httpResponseMessage.Content.ReadAsStringAsync(), ForwardedHost);
  }

  private static void ShouldAdvertiseSearch(string markdown)
  {
    markdown.ShouldContain("agent:");
    markdown.ShouldContain("endpoint: \"" + Origin + ".well-known/search?q={query}\"");
    markdown.ShouldContain("method: GET");
    markdown.ShouldNotContain("%7Bquery%7D");
  }

  private static void ShouldBeWebsitePoppy(string json, string domain)
  {
    json.ShouldNotContain(ProductionHost);
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement root = jsonDocument.RootElement;
    root.GetProperty("protocol_version").GetString().ShouldBe("0.1");
    root.GetProperty("organization").GetProperty("name").GetString().ShouldBe(BrandOptions.DefaultProductName);
    root.GetProperty("organization").GetProperty("domain").GetString().ShouldBe(domain);
    root.GetProperty("web").ValueKind.ShouldBe(JsonValueKind.Object);
    root.TryGetProperty("auth", out _).ShouldBeFalse();
  }

  private static string MetaContent(string html, string name)
  {
    string marker = "<meta name=\"" + name + "\" content=\"";
    int start = html.IndexOf(marker, StringComparison.Ordinal);
    start.ShouldBeGreaterThanOrEqualTo(0, name);
    start += marker.Length;
    int end = html.IndexOf('"', start, StringComparison.Ordinal);
    end.ShouldBeGreaterThan(start, name);
    return html[start..end];
  }

  private static void ShouldCarryHomeLinks(HttpResponseMessage httpResponseMessage)
  {
    httpResponseMessage.Headers.TryGetValues("Link", out IEnumerable<string>? linkValues).ShouldBeTrue("Link header missing");
    string links = string.Join(", ", linkValues!);
    links.ShouldContain("</.well-known/api-catalog>; rel=\"api-catalog\"");
    links.ShouldContain("</openapi/v1.json>; rel=\"service-desc\"; type=\"application/openapi+json\"");
    links.ShouldContain("</llms.txt>; rel=\"service-doc\"; type=\"text/markdown\"");
    links.ShouldContain("</.well-known/agent-skills/index.json>; rel=\"describedby\"; type=\"application/json\"");
    links.ShouldContain("</.well-known/ai-catalog.json>; rel=\"ai-catalog\"; type=\"application/json\"");
  }

  private static void ShouldBeApiCatalog(string json, string origin)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement linkset = jsonDocument.RootElement.GetProperty("linkset");
    linkset.GetArrayLength().ShouldBe(1);
    JsonElement entry = linkset[0];
    entry.GetProperty("anchor").GetString().ShouldBe(origin + "api");

    ShouldLink(entry, "service-desc", origin + "openapi/v1.json", "application/openapi+json");
    ShouldLink(entry, "service-doc", origin + "scalar/v1", "text/html");
    ShouldLink(entry, "service-doc", origin + "llms.txt", "text/markdown");
    ShouldLink(entry, "status", origin + "api/health", "text/plain");
  }

  private static void ShouldLink(JsonElement entry, string relation, string href, string mediaType)
  {
    JsonElement targets = entry.GetProperty(relation);
    bool found = targets.EnumerateArray().Any
    (
      target => target.GetProperty("href").GetString() == href && target.GetProperty("type").GetString() == mediaType
    );
    found.ShouldBeTrue(relation + " → " + href + " (" + mediaType + ") in " + targets);
  }

  private static async Task<HttpResponseMessage> SendAsync(string path, string? accept = null, HttpMethod? httpMethod = null)
  {
    using HttpClient httpClient = new() { BaseAddress = BaseAddressUri };
    using HttpRequestMessage httpRequestMessage = new(httpMethod ?? HttpMethod.Get, path);
    if (accept is not null)
    {
      httpRequestMessage.Headers.Accept.ParseAdd(accept);
    }

    HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
    await httpResponseMessage.Content.LoadIntoBufferAsync();
    return httpResponseMessage;
  }

  private static Task<string> SearchAsync(string query) =>
    ReadOkAsync("/.well-known/search?q=" + Uri.EscapeDataString(query), "text/markdown");

  private static async Task<string> ReadOkAsync(string path, string mediaTypeFragment)
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync(path);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, path);
    string? mediaType = httpResponseMessage.Content.Headers.ContentType?.MediaType;
    mediaType.ShouldNotBeNull(path);
    mediaType.ShouldContain(mediaTypeFragment, Case.Insensitive, path);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldNotContain(ProductionHost);
    return body;
  }
}
