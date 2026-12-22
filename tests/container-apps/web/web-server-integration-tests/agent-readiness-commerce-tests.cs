#region Purpose
// Agent-readiness checks for the agentic commerce documents: the UCP profile at /.well-known/ucp and the ACP discovery document at /.well-known/acp.json.
#endregion

#region Design
// The other half of the agent-readiness WebServer_Given_ partial class, so it shares that host
// graph. Each check is what the isitagentready UCP and ACP checks read: HTTP 200, application/json,
// never 402, and the required members, with every URL absolute on the request origin (the test
// server's base address, or the forwarded origin). UCP authority binding ties a dev.ucp.* schema to
// the ucp.dev origin, so the service and capability schemas must be the official ucp.dev URLs
// (fixed constants, checked by value; CI has no network). The session schema this host still
// serves as a plain document must answer 200. The ucp.dev spec URLs are checked by prefix. The end-to-end checkout through both adapters is agentic-checkout-tests.cs.
// MPP payment discovery (task 575-007, the checks.commerce.mpp scanner check): GET /openapi.json
// answers 200 application/json, never 402, with openapi, info.title, and paths, and the
// Development host (tip MPP on in appsettings.Development.json) lists an evm charge offer and a
// 402 on GET /api/tip. Task 612: that one-method offer is the single-offer shorthand the scanner
// reads (intent, method, and amount directly on x-payment-info). Every x-payment-info must match
// draft-payment-discovery-01 Appendix D: either one offer's members only, or offers alone. The
// payable paths come first, and x-service-info carries the Development categories.
#endregion

namespace AgentReadiness_;

internal partial class WebServer_Given_
{
  private const string LocalSessionSchemaPath = "/ucp/v1/schemas/checkout-session.json";

  public static async Task Ucp_Profile_Should_Publish_Services_Capabilities_And_Endpoints_On_The_Origin()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/.well-known/ucp");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    ((int)httpResponseMessage.StatusCode).ShouldNotBe(402);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldNotContain(ProductionHost);
    ShouldBeUcpProfile(json, Origin);

    using HttpResponseMessage schemaHttpResponseMessage = await SendAsync(LocalSessionSchemaPath);
    schemaHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, LocalSessionSchemaPath);
    using JsonDocument schemaJsonDocument = JsonDocument.Parse(await schemaHttpResponseMessage.Content.ReadAsStringAsync());
    schemaJsonDocument.RootElement.GetProperty("$schema").GetString().ShouldStartWith("https://json-schema.org/");
  }

  public static async Task Ucp_Profile_Should_Follow_The_Forwarded_Origin()
  {
    string json = await ReadForwardedAsync("/.well-known/ucp");

    ShouldBeUcpProfile(json, "https://" + ForwardedHost + "/");
  }

  public static async Task OpenApi_Json_Should_Publish_Mpp_Payment_Discovery()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/openapi.json");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    ((int)httpResponseMessage.StatusCode).ShouldNotBe(402);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
    using JsonDocument jsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
    JsonElement rootJsonElement = jsonDocument.RootElement;
    rootJsonElement.GetProperty("openapi").GetString().ShouldStartWith("3.");
    rootJsonElement.GetProperty("info").GetProperty("title").GetString().ShouldNotBeNullOrWhiteSpace();
    JsonElement tipJsonElement = rootJsonElement.GetProperty("paths").GetProperty("/api/tip").GetProperty("get");
    tipJsonElement.GetProperty("responses").TryGetProperty("402", out _).ShouldBeTrue();
    JsonElement offerJsonElement = tipJsonElement.GetProperty("x-payment-info");
    offerJsonElement.TryGetProperty("offers", out _).ShouldBeFalse();
    offerJsonElement.GetProperty("intent").GetString().ShouldBe("charge");
    offerJsonElement.GetProperty("method").GetString().ShouldBe("evm");
    offerJsonElement.GetProperty("amount").GetString().ShouldBe("100000");

    List<string> pathNames = [.. rootJsonElement.GetProperty("paths").EnumerateObject().Select(static pathJsonProperty => pathJsonProperty.Name)];
    List<bool> payable = [];
    foreach (JsonProperty pathJsonProperty in rootJsonElement.GetProperty("paths").EnumerateObject())
    {
      bool pathPayable = false;
      foreach (JsonProperty operationJsonProperty in pathJsonProperty.Value.EnumerateObject())
      {
        if (operationJsonProperty.Value.ValueKind == JsonValueKind.Object && operationJsonProperty.Value.TryGetProperty("x-payment-info", out JsonElement paymentInfoJsonElement))
        {
          pathPayable = true;
          ShouldBeDraft01PaymentInfo(paymentInfoJsonElement, operationJsonProperty.Name + " " + pathJsonProperty.Name);
        }
      }

      payable.Add(pathPayable);
    }

    payable.ShouldContain(true);
    payable.SkipWhile(static pathPayable => pathPayable).ShouldNotContain(true, "payable paths come first: " + string.Join(", ", pathNames));
    rootJsonElement.GetProperty("x-service-info").GetProperty("categories").EnumerateArray()
      .Select(static category => category.GetString()).ShouldBe(["developer-tools"]);
  }

  private static readonly string[] OfferMembers = ["intent", "method", "amount", "currency", "description"];

  private static void ShouldBeDraft01PaymentInfo(JsonElement paymentInfoJsonElement, string operation)
  {
    paymentInfoJsonElement.ValueKind.ShouldBe(JsonValueKind.Object, operation);
    if (paymentInfoJsonElement.TryGetProperty("offers", out JsonElement offersJsonElement))
    {
      paymentInfoJsonElement.EnumerateObject().Select(static memberJsonProperty => memberJsonProperty.Name).ShouldBe(["offers"], operation);
      offersJsonElement.GetArrayLength().ShouldBeGreaterThan(1, operation);
      foreach (JsonElement offer in offersJsonElement.EnumerateArray())
      {
        ShouldBeDraft01Offer(offer, operation);
      }

      return;
    }

    ShouldBeDraft01Offer(paymentInfoJsonElement, operation);
  }

  private static void ShouldBeDraft01Offer(JsonElement offerJsonElement, string operation)
  {
    offerJsonElement.EnumerateObject().Select(static memberJsonProperty => memberJsonProperty.Name).ShouldBeSubsetOf(OfferMembers, operation);
    offerJsonElement.GetProperty("intent").GetString().ShouldBeOneOf(["charge", "session"], operation);
    offerJsonElement.GetProperty("method").GetString().ShouldNotBeNullOrWhiteSpace(operation);
    JsonElement amountJsonElement = offerJsonElement.GetProperty("amount");
    if (amountJsonElement.ValueKind != JsonValueKind.Null)
    {
      amountJsonElement.GetString()!.ShouldMatch("^(0|[1-9][0-9]*)$", operation);
    }
  }

  public static async Task Acp_Discovery_Should_Publish_Protocol_Base_Url_Transports_And_Services()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/.well-known/acp.json");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    ((int)httpResponseMessage.StatusCode).ShouldNotBe(402);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldNotContain(ProductionHost);
    ShouldBeAcpDiscovery(json, Origin);
  }

  public static async Task Acp_Discovery_Should_Follow_The_Forwarded_Origin()
  {
    string json = await ReadForwardedAsync("/.well-known/acp.json");

    ShouldBeAcpDiscovery(json, "https://" + ForwardedHost + "/");
  }

  private static void ShouldBeUcpProfile(string json, string origin)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement root = jsonDocument.RootElement;
    string version = root.GetProperty("protocol_version").GetString()!;
    version.ShouldMatch(@"^\d{4}-\d{2}-\d{2}$");
    root.GetProperty("ucp").GetProperty("version").GetString().ShouldBe(version);

    foreach (JsonElement scope in new[] { root, root.GetProperty("ucp") })
    {
      JsonElement service = scope.GetProperty("services").GetProperty("dev.ucp.shopping")[0];
      service.GetProperty("transport").GetString().ShouldBe("rest");
      service.GetProperty("endpoint").GetString().ShouldBe(origin + "ucp/v1");
      service.GetProperty("spec").GetString()!.ShouldStartWith("https://ucp.dev/specification/");
      service.GetProperty("schema").GetString().ShouldBe("https://ucp.dev/" + version + "/services/shopping/rest.openapi.json");
      new Uri(service.GetProperty("schema").GetString()!).Host.ShouldBe("ucp.dev");

      JsonElement capability = scope.GetProperty("capabilities").GetProperty("dev.ucp.shopping.checkout")[0];
      capability.GetProperty("version").GetString().ShouldBe(version);
      capability.GetProperty("spec").GetString()!.ShouldStartWith("https://ucp.dev/specification/");
      capability.GetProperty("schema").GetString().ShouldBe("https://ucp.dev/" + version + "/schemas/shopping/checkout.json");
      new Uri(capability.GetProperty("schema").GetString()!).Host.ShouldBe("ucp.dev");
    }

    JsonElement paymentHandlers = root.GetProperty("ucp").GetProperty("payment_handlers");
    paymentHandlers.EnumerateObject().Count().ShouldBeGreaterThan(0);
    foreach (JsonProperty paymentHandlerJsonProperty in paymentHandlers.EnumerateObject())
    {
      foreach (JsonElement paymentHandler in paymentHandlerJsonProperty.Value.EnumerateArray())
      {
        paymentHandler.GetProperty("version").GetString()!.ShouldMatch(@"^\d{4}-\d{2}-\d{2}$", paymentHandlerJsonProperty.Name);
      }
    }

    JsonElement endpoints = root.GetProperty("endpoints");
    endpoints.GetProperty("rest").GetString().ShouldBe(origin + "ucp/v1");
    endpoints.GetProperty("create_checkout").GetString().ShouldBe(origin + "ucp/v1/checkout-sessions");
    endpoints.GetProperty("complete_checkout").GetString().ShouldBe(origin + "ucp/v1/checkout-sessions/{id}/complete");
    foreach (JsonProperty endpointJsonProperty in endpoints.EnumerateObject())
    {
      endpointJsonProperty.Value.GetString()!.ShouldStartWith(origin, Case.Sensitive, endpointJsonProperty.Name);
    }
  }

  private static void ShouldBeAcpDiscovery(string json, string origin)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement root = jsonDocument.RootElement;
    JsonElement protocol = root.GetProperty("protocol");
    protocol.GetProperty("name").GetString().ShouldBe("acp");
    protocol.GetProperty("version").GetString()!.ShouldMatch(@"^\d{4}-\d{2}-\d{2}$");
    root.GetProperty("api_base_url").GetString().ShouldBe(origin + "acp/v1");
    Uri.TryCreate(root.GetProperty("api_base_url").GetString(), UriKind.Absolute, out Uri? apiBaseUri).ShouldBeTrue();
    (apiBaseUri!.Scheme is "http" or "https").ShouldBeTrue();
    root.GetProperty("transports").GetArrayLength().ShouldBeGreaterThan(0);
    root.GetProperty("capabilities").GetProperty("services").GetArrayLength().ShouldBeGreaterThan(0);
    root.GetProperty("capabilities").GetProperty("services").EnumerateArray().Select(static service => service.GetString()).ShouldContain("checkout");
  }

  private static async Task<string> ReadForwardedAsync(string path)
  {
    using HttpClient httpClient = new() { BaseAddress = BaseAddressUri };
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, path);
    httpRequestMessage.Headers.Add("X-Forwarded-Proto", "https");
    httpRequestMessage.Headers.Add("X-Forwarded-Host", ForwardedHost);

    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, path);
    return await httpResponseMessage.Content.ReadAsStringAsync();
  }
}
