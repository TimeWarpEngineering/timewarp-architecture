#region Purpose
// The generated OpenAPI document names how an agent obtains a token and how a reviewer marks feedback processed.
#endregion

#region Design
// The full web host, not the probe host beside this file. The probe host has no ceremony
// endpoints and does not bind AgentTokenOptions, so it cannot prove the lifetime or the
// list-feedback description. This host's appsettings sets a lifetime other than the C#
// default, and the assertion reads that configured value. Ceremony descriptions come from
// the contract remarks. The signing prefixes are read from AgentKeyProof so a copied
// string that drifts fails here. Each scheme step's method and path are read from the
// contract route, and that path must exist under paths in the same document. Each step's
// operationId is the contract's generated OperationName, quoted in backticks,
// and the operation at that path carries the same operationId.
// The list-feedback operation documents ActivityFrom and the LastActivityAt sort and
// field. The document is searched as text for the names, so the test does not pin how the
// generator lays out parameter and component schemas.
#endregion

namespace OpenApiAgentReviewerGuide_;

using CompleteAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.CompleteAgentKeyRegistration;
using CompleteAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.CompleteAgentTokenIssuance;
using StartAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.StartAgentKeyRegistration;
using StartAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.StartAgentTokenIssuance;

[TestTag("OpenApi")]
internal class Document_Given_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Document_Given_>();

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

  public static async Task Scheme_Should_NameIssuanceStepsAndTheConfiguredLifetime()
  {
    using JsonDocument jsonDocument = await DocumentAsync();
    string description = jsonDocument.RootElement
      .GetProperty("components")
      .GetProperty("securitySchemes")
      .GetProperty("JWTBearerAuth")
      .GetProperty("description")
      .GetString()!;

    JsonElement paths = jsonDocument.RootElement.GetProperty("paths");
    int at = -1;
    foreach ((string operationId, string method, string path) in new (string, string, string)[]
    {
      CeremonyStep<StartAgentKeyRegistration.Command>(StartAgentKeyRegistration.Command.OperationName),
      CeremonyStep<CompleteAgentKeyRegistration.Command>(CompleteAgentKeyRegistration.Command.OperationName),
      CeremonyStep<StartAgentTokenIssuance.Command>(StartAgentTokenIssuance.Command.OperationName),
      CeremonyStep<CompleteAgentTokenIssuance.Command>(CompleteAgentTokenIssuance.Command.OperationName),
    })
    {
      string token = "`" + operationId + "` (" + method + " " + path + ")";
      int next = description.IndexOf(token, StringComparison.Ordinal);
      next.ShouldBeGreaterThan(at);
      at = next;
      paths.TryGetProperty(path, out JsonElement pathItem).ShouldBeTrue(path);
      pathItem.TryGetProperty(method.ToLowerInvariant(), out JsonElement operation).ShouldBeTrue(method + " " + path);
      operation.GetProperty("operationId").GetString().ShouldBe(operationId);
    }

    int lifetimeMinutes = WebTestServerApplication.WebApplicationHost.ServiceProvider
      .GetRequiredService<IOptions<AgentTokenOptions>>()
      .Value
      .TokenLifetimeMinutes;
    description.ShouldContain($"{lifetimeMinutes} minutes");
    description.ShouldContain("no refresh token");
    description.ShouldContain("Reissue with the agent key before the token expires, or after a 401 invalid_token.");
    description.ShouldContain("identity:read is always allowed");
    description.ShouldContain("an unapproved scope returns 403 naming those scopes");
    description.ShouldContain("removing an approval applies at the next issuance");
  }

  public static async Task Issuance_Should_SayWhatTheClientSignsAndReturns()
  {
    using JsonDocument jsonDocument = await DocumentAsync();
    JsonElement paths = jsonDocument.RootElement.GetProperty("paths");
    string registration = AgentKeyProof.GetPrefix(AgentKeyCeremonyType.Registration);
    string issuance = AgentKeyProof.GetPrefix(AgentKeyCeremonyType.TokenIssuance);

    string startRegistration = Description(paths, "/api/identity/agent/register/options", "post");
    startRegistration.ShouldContain(registration);
    startRegistration.ShouldContain("ECDSA P-256");
    startRegistration.ShouldContain("sends back");

    string completeRegistration = Description(paths, "/api/identity/agent/register", "post");
    completeRegistration.ShouldContain(registration);
    completeRegistration.ShouldContain("PublicKey");
    completeRegistration.ShouldContain("Signature");
    completeRegistration.ShouldContain("KeyId");

    string startIssuance = Description(paths, "/api/identity/agent/token/options", "post");
    startIssuance.ShouldContain(issuance);
    startIssuance.ShouldContain("ECDSA P-256");
    startIssuance.ShouldContain("sends back");

    string completeIssuance = Description(paths, "/api/identity/agent/token", "post");
    completeIssuance.ShouldContain(issuance);
    completeIssuance.ShouldContain("Signature");
    completeIssuance.ShouldContain("AccessToken");
    completeIssuance.ShouldContain("no refresh token");
    completeIssuance.ShouldContain("identity:read is always allowed");
    completeIssuance.ShouldContain("An unapproved scope returns 403 naming those scopes");
    completeIssuance.ShouldContain("15 minutes by default");
    completeIssuance.ShouldContain("the change applies at the next issuance");
  }
#if postgres

  public static async Task ListFeedback_Should_NameNewAndTheProcessedMarker()
  {
    using JsonDocument jsonDocument = await DocumentAsync();
    string description = Description(jsonDocument.RootElement.GetProperty("paths"), "/api/admin/feedback", "get");
    description.ShouldContain("Status = New");
    description.ShouldContain("processed marker");
    description.ShouldContain("off New");
  }

  public static async Task ListFeedback_Should_DocumentLastActivity()
  {
    using JsonDocument jsonDocument = await DocumentAsync();
    JsonElement operation = jsonDocument.RootElement.GetProperty("paths").GetProperty("/api/admin/feedback").GetProperty("get");
    string description = operation.GetProperty("description").GetString()!;
    description.ShouldContain("ActivityFrom");
    description.ShouldContain("LastActivityAt");
    string[] parameters = [.. operation.GetProperty("parameters").EnumerateArray().Select(static p => p.GetProperty("name").GetString()!)];
    parameters.ShouldContain(name => string.Equals(name, nameof(TimeWarp.Architecture.Features.Feedback.ListFeedback.Query.ActivityFrom), StringComparison.OrdinalIgnoreCase));
    string json = jsonDocument.RootElement.GetRawText();
    json.ShouldContain($"\"{nameof(TimeWarp.Architecture.Features.Feedback.FeedbackListSortColumn.LastActivityAt)}\"");
    json.ShouldContain("\"lastActivityAt\"");
  }
#endif

  private static (string OperationId, string Method, string Path) CeremonyStep<TRequest>(string operationId)
    where TRequest : IApiRequest, new()
  {
    TRequest request = new();
    string method = request.GetHttpVerb().ToString().ToUpperInvariant();
    string route = request.GetRoute();
    string path = route.StartsWith('/', StringComparison.Ordinal) ? route : "/" + route;
    return (operationId, method, path);
  }

  private static string Description(JsonElement paths, string path, string method) =>
    paths.GetProperty(path).GetProperty(method).GetProperty("description").GetString()!;

  private static async Task<JsonDocument> DocumentAsync()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/openapi/v1.json");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    return JsonDocument.Parse(json);
  }
}
