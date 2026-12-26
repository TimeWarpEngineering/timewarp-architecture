#!/usr/bin/env -S dotnet --
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211
#:property DefineConstants=$(DefineConstants);api;postgres

#region Purpose
// Curl-verifiable proof that markdown twins and Accept: text/markdown negotiation work on the host.
#endregion

#region Design
// HTTP smoke only. HostGraphFactory brings the production pipeline, so Accept negotiation is
// proved on the host rather than by calling MarkdownContentNegotiation directly. Each call uses
// its own HttpClient (no shared cookie jar).
// RootWithAcceptHtml_Should_NotServeMarkdownBody: Blazor/HTML path — must not be the markdown twin content-type.
// The generated host-discovery skill names exactly the WebMCP route rows the host's catalog publishes
// (WebMcpDiscoveryCatalog.AgentToolRouteTemplates), so /Feedback appears only when the feedback
// feature ships (postgres on); /Settings ships in every variant (task 628).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.AgentDiscovery
{

  using System.Collections.Generic;
  using System.Net;
  using System.Net.Http;
  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("AgentDiscovery")]
  internal class MarkdownContentNegotiationHttp_Given_
  {
    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<MarkdownContentNegotiationHttp_Given_>();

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

    public static async Task IndexMdTwin_Should_ReturnMarkdown()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/index.md");

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.Content.Headers.ContentType.ShouldNotBeNull();
      httpResponseMessage.Content.Headers.ContentType!.MediaType.ShouldBe("text/markdown");
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      body.ShouldContain("TimeWarp.Architecture");
      body.ShouldContain("markdown twin");
    }

    public static async Task RootWithAcceptMarkdown_Should_ReturnMarkdownTwin()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "/");
      httpRequestMessage.Headers.Accept.ParseAdd("text/markdown");

      using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.Content.Headers.ContentType.ShouldNotBeNull();
      httpResponseMessage.Content.Headers.ContentType!.MediaType.ShouldBe("text/markdown");
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      body.ShouldContain("TimeWarp.Architecture");
      body.ShouldContain("markdown twin");
      httpResponseMessage.Headers.Vary.ShouldContain("Accept");
    }

    public static async Task RootWithAcceptHtml_Should_NotServeMarkdownBody()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "/");
      httpRequestMessage.Headers.Accept.ParseAdd("text/html");

      using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string? mediaType = httpResponseMessage.Content.Headers.ContentType?.MediaType;
      mediaType.ShouldNotBe("text/markdown");
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      body.ShouldNotContain("markdown twin");
    }

    public static async Task AuthMd_Should_StillServeMarkdown()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/auth.md");

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.Content.Headers.ContentType.ShouldNotBeNull();
      httpResponseMessage.Content.Headers.ContentType!.MediaType.ShouldBe("text/markdown");
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      body.ShouldContain("passkey");
    }

    public static async Task WebMcpDiscovery_Should_BeReadableWithoutJavaScript()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };

      string llms = await ReadOkAsync(httpClient, "/llms.txt");
      llms.ShouldContain("WebMCP");
      llms.ShouldContain("document.modelContext");
      llms.ShouldContain("typeof navigator.modelContext");
      llms.ShouldContain("MCP-B");
      llms.ShouldContain("Copy trace");
      llms.ShouldContain("navigate");
#if postgres
      llms.ShouldContain("/Feedback");
#else
      llms.ShouldNotContain("/Feedback");
#endif
      llms.ShouldContain("/Settings");
      llms.ShouldContain("/.well-known/webmcp.json");

      string auth = await ReadOkAsync(httpClient, "/auth.md");
      auth.ShouldContain("You are an agent");
      auth.ShouldContain("Agent registration");
      auth.ShouldContain("Supported methods");
      auth.ShouldContain("Credential use");
      auth.ShouldContain("/api/identity/agent/register");
      auth.ShouldContain("public key");
      auth.ShouldContain("no email form");
      auth.ShouldContain("WebMCP");
#if !postgres
      auth.ShouldNotContain("/Feedback");
#endif
      auth.ShouldContain("typeof navigator.modelContext");

      string skill = await ReadOkAsync(httpClient, "/.well-known/agent-skills/host-discovery/SKILL.md");
      skill.ShouldContain("WebMCP");
      skill.ShouldContain("document.modelContext");
      skill.ShouldContain("typeof navigator.modelContext");
      skill.ShouldContain("MCP-B");
      skill.ShouldContain("Copy trace");
      TimeWarp.State.IActionCatalog actionCatalog =
        Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<TimeWarp.State.IActionCatalog>
        (
          WebTestServerApplication.WebApplicationHost.ServiceProvider
        );
      IReadOnlyList<string> routeScopedToolRoutes =
        TimeWarp.Architecture.Features.Applications.WebMcpDiscoveryCatalog.AgentToolRouteTemplates(actionCatalog.Entries);
      routeScopedToolRoutes.ShouldContain("/Settings");
      foreach (string route in routeScopedToolRoutes)
      {
        skill.ShouldContain("`" + route + "`", Case.Sensitive, route);
      }

      using HttpResponseMessage discoveryHttpResponseMessage = await httpClient.GetAsync("/.well-known/webmcp.json");
      discoveryHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      discoveryHttpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
      string webMcp = await discoveryHttpResponseMessage.Content.ReadAsStringAsync();
      webMcp.ShouldContain("\"transport\": \"webmcp\"");
      webMcp.ShouldContain("\"capabilitiesTools\": true");
      webMcp.ShouldContain("navigate");
      webMcp.ShouldContain("document.modelContext");
      webMcp.ShouldContain("typeof navigator.modelContext");
      webMcp.ShouldContain("MCP-B");
      webMcp.ShouldContain("Copy trace");
#if postgres
      webMcp.ShouldContain("/Feedback");
#endif
      webMcp.ShouldContain("/Settings");
      webMcp.ShouldContain("\"Credentials_AddPasskey\"");
      webMcp.ShouldNotContain("Credentials.AddPasskey");
      webMcp.ShouldNotContain("Credentials_AddExistingPasskey");
      webMcp.ShouldNotContain("Credentials_LinkMicrosoft365");

      string card = await ReadOkAsync(httpClient, "/.well-known/mcp/server-card.json");
      card.ShouldContain("\"tools\": true");
      card.ShouldContain("\"status\": \"active\"");
      card.ShouldContain("\"endpoint\": \"/mcp\"");
      card.ShouldContain("\"name\": \"site_overview\"");
      card.ShouldContain("\"name\": \"list_api_operations\"");
      card.ShouldContain("\"name\": \"search_site\"");
      card.ShouldContain("\"name\": \"agent_authentication\"");
      card.ShouldNotContain("stub");
      (await ReadOkAsync(httpClient, "/.well-known/mcp.json")).ShouldBe(card);

      string html = await ReadOkAsync(httpClient, "/");
      html.ShouldContain("id=\"timewarp-webmcp-page-load\"");
      html.ShouldContain("web-mcp-page-load.js");
      int pageLoad = html.IndexOf("web-mcp-page-load.js", StringComparison.Ordinal);
      int blazor = html.IndexOf("blazor.web.js", StringComparison.Ordinal);
      pageLoad.ShouldBeGreaterThanOrEqualTo(0);
      blazor.ShouldBeGreaterThan(pageLoad);

      using HttpResponseMessage scriptHttpResponseMessage = await httpClient.GetAsync("/js/features/web-mcp-page-load.js");
      scriptHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string source = await scriptHttpResponseMessage.Content.ReadAsStringAsync();
      source.ShouldContain("registerTool");
    }

    private static async Task<string> ReadOkAsync(HttpClient httpClient, string path)
    {
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(path);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, path);
      return await httpResponseMessage.Content.ReadAsStringAsync();
    }

    public static async Task BrowserLikeAccept_Should_NotServeMarkdownBody()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "/");
      httpRequestMessage.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");

      using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldNotBe("text/markdown");
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      body.ShouldNotContain("markdown twin");
    }
  }
}
