#!/usr/bin/env -S dotnet --
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);api;postgres

#region Purpose
// Streamable-HTTP MCP protocol proof for POST /mcp on the real web-server host, tool by tool.
#endregion

#region Design
// HTTP only, through HostGraphFactory, so the production pipeline (routing, auth, the Razor
// fallback) is what answers. Each call uses its own HttpClient (no shared cookie jar) and sends
// the Accept header a Streamable-HTTP client sends. tools/list is compared node for node with the
// served server card's tools, so the card and the server cannot drift. list_api_operations is
// compared with the served /openapi/v1.json: the same operation count, health anonymous, and the
// tip operation carrying the x402 marker. search_site is checked against the same passkey query
// the agent-readiness suite sends to /.well-known/search. No response is ever 402.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.AgentDiscovery
{

  using System.Net;
  using System.Net.Http;
  using System.Text;
  using System.Text.Json.Nodes;
  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("AgentDiscovery")]
  internal class McpEndpoint_Given_
  {
    private const string McpPath = "/mcp";
    private const string StreamableAccept = "application/json, text/event-stream";

    private static readonly string[] OperationMethods = ["get", "put", "post", "delete", "options", "head", "patch", "trace", "query"];

    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

    private static Uri BaseAddressUri => WebTestServerApplication.HttpClient.BaseAddress!;

    private static string Origin => BaseAddressUri.GetLeftPart(UriPartial.Authority) + "/";

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<McpEndpoint_Given_>();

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

    public static async Task Initialize_Should_Negotiate_The_Version_And_Name_The_Server()
    {
      (HttpResponseMessage httpResponseMessage, JsonNode? bodyJsonNode) = await PostAsync
      (
        """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"jaribu","version":"1.0"}}}"""
      );
      using (httpResponseMessage)
      {
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
        httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
        httpResponseMessage.Headers.Contains("Mcp-Session-Id").ShouldBeFalse();
      }

      JsonNode resultJsonNode = Result(bodyJsonNode, 1);
      resultJsonNode["protocolVersion"]!.GetValue<string>().ShouldBe("2025-06-18");
      (resultJsonNode["capabilities"]!["tools"] is JsonObject).ShouldBeTrue();
      resultJsonNode["serverInfo"]!["title"]!.GetValue<string>().ShouldBe(TimeWarp.Architecture.Configuration.BrandOptions.DefaultProductName);
      resultJsonNode["serverInfo"]!["name"]!.GetValue<string>().ShouldNotBeNullOrWhiteSpace();
      resultJsonNode["instructions"]!.GetValue<string>().ShouldContain("site_overview");

      (HttpResponseMessage unknownHttpResponseMessage, JsonNode? unknownJsonNode) = await PostAsync
      (
        """{"jsonrpc":"2.0","id":"init-2","method":"initialize","params":{"protocolVersion":"1999-01-01","capabilities":{}}}"""
      );
      unknownHttpResponseMessage.Dispose();
      Result(unknownJsonNode, "init-2")["protocolVersion"]!.GetValue<string>().ShouldBe("2025-06-18");
    }

    public static async Task Initialized_Notification_Should_Be_Accepted_Without_A_Body()
    {
      (HttpResponseMessage httpResponseMessage, JsonNode? bodyJsonNode) = await PostAsync
      (
        """{"jsonrpc":"2.0","method":"notifications/initialized"}"""
      );
      using (httpResponseMessage)
      {
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Accepted);
      }

      bodyJsonNode.ShouldBeNull();
    }

    public static async Task Ping_Should_Return_An_Empty_Result()
    {
      (HttpResponseMessage httpResponseMessage, JsonNode? bodyJsonNode) = await PostAsync("""{"jsonrpc":"2.0","id":7,"method":"ping"}""");
      httpResponseMessage.Dispose();

      Result(bodyJsonNode, 7).AsObject().Count.ShouldBe(0);
    }

    public static async Task ToolsList_Should_Match_The_Server_Card_Exactly()
    {
      (HttpResponseMessage httpResponseMessage, JsonNode? bodyJsonNode) = await PostAsync("""{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
      httpResponseMessage.Dispose();
      JsonArray toolsJsonArray = Result(bodyJsonNode, 2)["tools"]!.AsArray();

      string[] names = [.. toolsJsonArray.Select(static toolJsonNode => toolJsonNode!["name"]!.GetValue<string>())];
      names.ShouldBe(["site_overview", "list_api_operations", "search_site", "agent_authentication"]);
      foreach (JsonNode? toolJsonNode in toolsJsonArray)
      {
        toolJsonNode!["inputSchema"]!["type"]!.GetValue<string>().ShouldBe("object");
        toolJsonNode["annotations"]!["readOnlyHint"]!.GetValue<bool>().ShouldBeTrue();
      }

      toolsJsonArray[2]!["inputSchema"]!["required"]!.AsArray().Single()!.GetValue<string>().ShouldBe("query");

      using HttpClient httpClient = new() { BaseAddress = BaseAddressUri };
      foreach (string cardPath in (string[])["/.well-known/mcp/server-card.json", "/.well-known/mcp.json"])
      {
        string card = await httpClient.GetStringAsync(new Uri(cardPath, UriKind.Relative));
        JsonNode cardJsonNode = JsonNode.Parse(card)!;
        cardJsonNode["capabilities"]!["tools"]!.GetValue<bool>().ShouldBeTrue(cardPath);
        cardJsonNode["status"]!.GetValue<string>().ShouldBe("active", cardPath);
        cardJsonNode["transport"]!["endpoint"]!.GetValue<string>().ShouldBe(McpPath, cardPath);
        JsonNode.DeepEquals(cardJsonNode["tools"], toolsJsonArray).ShouldBeTrue(cardPath);
      }
    }

    public static async Task SiteOverview_Should_Return_Llms_And_Absolute_Discovery_Links()
    {
      JsonNode resultJsonNode = await CallToolAsync("site_overview", "{}");

      resultJsonNode["isError"]!.GetValue<bool>().ShouldBeFalse();
      string text = Text(resultJsonNode);
      text.ShouldStartWith("# Site overview");
      foreach (string path in (string[])
      [
        ".well-known/api-catalog",
        "openapi/v1.json",
        "auth.md",
        ".well-known/agent-skills/index.json",
        ".well-known/ai-catalog.json",
        ".well-known/webmcp.json",
      ])
      {
        text.ShouldContain("](" + Origin + path + ")", Case.Sensitive, path);
      }

      JsonNode structuredJsonNode = resultJsonNode["structuredContent"]!;
      structuredJsonNode["llmsTxt"]!.GetValue<string>().ShouldContain("/.well-known/webmcp.json");
      structuredJsonNode["links"]!.AsArray().Count.ShouldBeGreaterThanOrEqualTo(6);
    }

    public static async Task ListApiOperations_Should_Mirror_The_Live_OpenApi_Document()
    {
      JsonNode resultJsonNode = await CallToolAsync("list_api_operations", "{}");

      resultJsonNode["isError"]!.GetValue<bool>().ShouldBeFalse();
      JsonArray operationsJsonArray = resultJsonNode["structuredContent"]!["operations"]!.AsArray();

      using HttpClient httpClient = new() { BaseAddress = BaseAddressUri };
      JsonNode documentJsonNode = JsonNode.Parse(await httpClient.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative)))!;
      int documented = documentJsonNode["paths"]!.AsObject()
        .Sum(static pathKeyValuePair => pathKeyValuePair.Value!.AsObject().Count(static memberKeyValuePair => OperationMethods.Contains(memberKeyValuePair.Key)));
      operationsJsonArray.Count.ShouldBe(documented);

      JsonNode healthJsonNode = Operation(operationsJsonArray, "GET", "/api/health");
      healthJsonNode["anonymous"]!.GetValue<bool>().ShouldBeTrue();
      healthJsonNode["x402"]!.GetValue<bool>().ShouldBeFalse();

      Operation(operationsJsonArray, "GET", "/api/tip")["x402"]!.GetValue<bool>().ShouldBeTrue();
      operationsJsonArray.Any(static operationJsonNode => operationJsonNode!["security"]!.AsArray().Count > 0).ShouldBeTrue();
      Text(resultJsonNode).ShouldContain("`GET /api/health`");

      JsonNode filteredJsonNode = await CallToolAsync("list_api_operations", """{"filter":"HEALTH"}""");
      JsonArray filteredJsonArray = filteredJsonNode["structuredContent"]!["operations"]!.AsArray();
      filteredJsonArray.Count.ShouldBeGreaterThan(0);
      filteredJsonArray.Count.ShouldBeLessThan(operationsJsonArray.Count);
      Operation(filteredJsonArray, "GET", "/api/health")["anonymous"]!.GetValue<bool>().ShouldBeTrue();
    }

    public static async Task SearchSite_Should_Return_Ranked_Markdown_Hits()
    {
      JsonNode resultJsonNode = await CallToolAsync("search_site", """{"query":"passkey"}""");

      resultJsonNode["isError"]!.GetValue<bool>().ShouldBeFalse();
      string text = Text(resultJsonNode);
      text.ShouldStartWith("# Search results for: \"passkey\"\n");
      text.ShouldContain("](/");
      text.ShouldContain(Origin);
      JsonArray hitsJsonArray = resultJsonNode["structuredContent"]!["hits"]!.AsArray();
      hitsJsonArray.Count.ShouldBeGreaterThan(0);
      hitsJsonArray[0]!["url"]!.GetValue<string>().ShouldStartWith(Origin);

      JsonNode missingJsonNode = await CallToolAsync("search_site", "{}");
      missingJsonNode["isError"]!.GetValue<bool>().ShouldBeTrue();
      Text(missingJsonNode).ShouldContain("query");

      JsonNode extraJsonNode = await CallToolAsync("site_overview", """{"query":"x"}""");
      extraJsonNode["isError"]!.GetValue<bool>().ShouldBeTrue();
    }

    public static async Task AgentAuthentication_Should_Return_Absolute_Ceremony_Links_And_Dpop_Rule()
    {
      JsonNode resultJsonNode = await CallToolAsync("agent_authentication", "{}");

      resultJsonNode["isError"]!.GetValue<bool>().ShouldBeFalse();
      string text = Text(resultJsonNode);
      text.ShouldStartWith("# Agent authentication");
      foreach (string path in (string[])
      [
        "api/identity/agent/register/options",
        "api/identity/agent/register",
        "api/identity/agent/token/options",
        "api/identity/agent/token",
        ".well-known/agent-skills/timewarp-identity/SKILL.md",
        "auth.md",
        "openapi/v1.json",
      ])
      {
        text.ShouldContain("](" + Origin + path + ")", Case.Sensitive, path);
      }

      text.ShouldContain("DPoP");
      text.ShouldContain("not through MCP");
      JsonNode structuredJsonNode = resultJsonNode["structuredContent"]!;
      structuredJsonNode["register"]!.GetValue<string>().ShouldStartWith(Origin);
      structuredJsonNode["token"]!.GetValue<string>().ShouldStartWith(Origin);
      structuredJsonNode["skill"]!.GetValue<string>().ShouldContain("timewarp-identity");
      structuredJsonNode["proofHeader"]!.GetValue<string>().ShouldContain("DPoP");
      structuredJsonNode["authenticatedCalls"]!.GetValue<string>().ShouldContain("REST API");
    }

    public static async Task Protocol_Errors_Should_Be_Json_Rpc_Errors_And_Never_402()
    {
      await ShouldBeErrorAsync("""{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"no_such_tool"}}""", HttpStatusCode.OK, -32602);
      await ShouldBeErrorAsync("""{"jsonrpc":"2.0","id":4,"method":"resources/list"}""", HttpStatusCode.OK, -32601);
      await ShouldBeErrorAsync("""{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"search_site","arguments":"passkey"}}""", HttpStatusCode.OK, -32602);
      await ShouldBeErrorAsync("not json", HttpStatusCode.BadRequest, -32700);
      await ShouldBeErrorAsync("""[{"jsonrpc":"2.0","id":6,"method":"ping"}]""", HttpStatusCode.BadRequest, -32600);
      await ShouldBeErrorAsync("""{"id":8,"method":"ping"}""", HttpStatusCode.BadRequest, -32600);
      await ShouldBeErrorAsync("""{"jsonrpc":"2.0","id":9,"method":"ping"}""", HttpStatusCode.BadRequest, -32600, protocolVersion: "1999-01-01");

      (HttpResponseMessage okHttpResponseMessage, JsonNode? okJsonNode) =
        await PostAsync("""{"jsonrpc":"2.0","id":10,"method":"ping"}""", protocolVersion: "2025-06-18");
      okHttpResponseMessage.Dispose();
      Result(okJsonNode, 10).AsObject().Count.ShouldBe(0);
    }

    public static async Task Get_And_Delete_Should_Be_405_With_Allow_Post()
    {
      using HttpClient httpClient = new() { BaseAddress = BaseAddressUri };
      foreach (HttpMethod httpMethod in (HttpMethod[])[HttpMethod.Get, HttpMethod.Delete])
      {
        using HttpRequestMessage httpRequestMessage = new(httpMethod, McpPath);
        httpRequestMessage.Headers.Accept.ParseAdd("text/event-stream");
        using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed, httpMethod.Method);
        httpResponseMessage.Content.Headers.Allow.ShouldContain("POST", httpMethod.Method);
        (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldNotContain("<html", Case.Insensitive, httpMethod.Method);
      }
    }

    private static async Task ShouldBeErrorAsync(string body, HttpStatusCode expectedHttpStatusCode, int code, string? protocolVersion = null)
    {
      (HttpResponseMessage httpResponseMessage, JsonNode? bodyJsonNode) = await PostAsync(body, protocolVersion);
      using (httpResponseMessage)
      {
        httpResponseMessage.StatusCode.ShouldBe(expectedHttpStatusCode, body);
        ((int)httpResponseMessage.StatusCode).ShouldNotBe(402, body);
      }

      (bodyJsonNode is not null).ShouldBeTrue(body);
      bodyJsonNode!["jsonrpc"]!.GetValue<string>().ShouldBe("2.0", body);
      bodyJsonNode["error"]!["code"]!.GetValue<int>().ShouldBe(code, body);
      bodyJsonNode["error"]!["message"]!.GetValue<string>().ShouldNotBeNullOrWhiteSpace(body);
    }

    private static async Task<JsonNode> CallToolAsync(string name, string argumentsJson)
    {
      string body = "{\"jsonrpc\":\"2.0\",\"id\":\"call\",\"method\":\"tools/call\",\"params\":{\"name\":\"" + name + "\",\"arguments\":" + argumentsJson + "}}";
      (HttpResponseMessage httpResponseMessage, JsonNode? bodyJsonNode) = await PostAsync(body);
      using (httpResponseMessage)
      {
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, name);
      }

      JsonNode resultJsonNode = Result(bodyJsonNode, "call");
      resultJsonNode["content"]!.AsArray()[0]!["type"]!.GetValue<string>().ShouldBe("text", name);
      return resultJsonNode;
    }

    private static async Task<(HttpResponseMessage HttpResponseMessage, JsonNode? BodyJsonNode)> PostAsync(string body, string? protocolVersion = null)
    {
      using HttpClient httpClient = new() { BaseAddress = BaseAddressUri };
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, McpPath);
      httpRequestMessage.Headers.Accept.ParseAdd(StreamableAccept);
      if (protocolVersion is not null)
      {
        httpRequestMessage.Headers.Add("MCP-Protocol-Version", protocolVersion);
      }

      httpRequestMessage.Content = new StringContent(body, Encoding.UTF8, "application/json");
      HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
      string text = await httpResponseMessage.Content.ReadAsStringAsync();
      JsonNode? bodyJsonNode = text.Length == 0 ? null : JsonNode.Parse(text);
      return (httpResponseMessage, bodyJsonNode);
    }

    private static JsonNode Result(JsonNode? bodyJsonNode, object id)
    {
      (bodyJsonNode is not null).ShouldBeTrue();
      bodyJsonNode!["jsonrpc"]!.GetValue<string>().ShouldBe("2.0");
      bodyJsonNode["error"].ShouldBeNull(bodyJsonNode.ToJsonString());
      string expectedId = id is string text ? "\"" + text + "\"" : id.ToString()!;
      bodyJsonNode["id"]!.ToJsonString().ShouldBe(expectedId);
      JsonNode? resultJsonNode = bodyJsonNode["result"];
      (resultJsonNode is not null).ShouldBeTrue(bodyJsonNode.ToJsonString());
      return resultJsonNode!;
    }

    private static string Text(JsonNode resultJsonNode) =>
      resultJsonNode["content"]!.AsArray()[0]!["text"]!.GetValue<string>();

    private static JsonNode Operation(JsonArray operationsJsonArray, string method, string path) =>
      operationsJsonArray.Single
      (
        operationJsonNode => operationJsonNode!["method"]!.GetValue<string>() == method && operationJsonNode["path"]!.GetValue<string>() == path
      )!;
  }
}
