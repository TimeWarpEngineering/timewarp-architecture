#region Purpose
// Entra issuer rules and a stubbed discovery client: found, not found, timeout, and cache.
#endregion

#region Design
// Microsoft's endpoint is an externality. These tests never open a socket. The handler records
// the request URI and returns a scripted status, a thrown exception, or a delay that honors the
// caller's token so a short LookupTimeout proves TimedOut. Found and NotFound stay in the memory
// cache, including when the cache has a SizeLimit. Network failure, timeout, unexpected status,
// and unexpected issuer do not, and each of those writes one Warning. An exception other than
// caller cancellation is NetworkFailure. Register removes handlers added by
// ConfigureHttpClientDefaults(AddStandardResilienceHandler), so HTTP 503 is UnexpectedStatus
// after one call. Discovery replies mirror Microsoft's versioned issuers so a v1 request
// cannot pass the v2 lookup tests.
#endregion

namespace EntraTenantResolver_;

internal class Issuer_Given_
{
  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid Tenant = Guid.Parse("11111111-2222-3333-4444-555555555555");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Issuer_Given_>();

  public static Task Valid_V2_Issuer_Should_Return_The_Guid()
  {
    string issuer = $"https://login.microsoftonline.com/{Tenant:D}/v2.0";
    EntraIssuer.TryParse(issuer, out Guid tenantId, out EntraIssuerParseFailure entraIssuerParseFailure).ShouldBeTrue();
    tenantId.ShouldBe(Tenant);
    entraIssuerParseFailure.ShouldBe(EntraIssuerParseFailure.None);
    return Task.CompletedTask;
  }

  public static Task V1_Issuer_Should_Be_Rejected()
  {
    EntraIssuer.TryParse($"https://sts.windows.net/{Tenant:D}/", out _, out _).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Blank_Issuer_Should_Be_Malformed()
  {
    EntraIssuer.TryParse("  ", out Guid tenantId, out EntraIssuerParseFailure entraIssuerParseFailure).ShouldBeFalse();
    tenantId.ShouldBe(Guid.Empty);
    entraIssuerParseFailure.ShouldBe(EntraIssuerParseFailure.Malformed);
    return Task.CompletedTask;
  }

  public static Task Non_Uri_Should_Be_Malformed()
  {
    EntraIssuer.TryParse("not a url", out _, out EntraIssuerParseFailure entraIssuerParseFailure).ShouldBeFalse();
    entraIssuerParseFailure.ShouldBe(EntraIssuerParseFailure.Malformed);
    return Task.CompletedTask;
  }

  public static Task Wrong_Host_Should_Be_WrongHost()
  {
    EntraIssuer.TryParse(
      $"https://login.microsoft.com/{Tenant:D}/v2.0",
      out _,
      out EntraIssuerParseFailure entraIssuerParseFailure).ShouldBeFalse();
    entraIssuerParseFailure.ShouldBe(EntraIssuerParseFailure.WrongHost);
    return Task.CompletedTask;
  }

  public static Task Non_Guid_Segment_Should_Be_NotAGuid()
  {
    EntraIssuer.TryParse(
      "https://login.microsoftonline.com/contoso/v2.0",
      out _,
      out EntraIssuerParseFailure entraIssuerParseFailure).ShouldBeFalse();
    entraIssuerParseFailure.ShouldBe(EntraIssuerParseFailure.NotAGuid);
    return Task.CompletedTask;
  }

  public static Task Empty_Guid_Should_Be_NotAGuid()
  {
    EntraIssuer.TryParse(
      "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/v2.0",
      out _,
      out EntraIssuerParseFailure entraIssuerParseFailure).ShouldBeFalse();
    entraIssuerParseFailure.ShouldBe(EntraIssuerParseFailure.NotAGuid);
    return Task.CompletedTask;
  }

  public static Task Query_String_Should_Be_Malformed()
  {
    EntraIssuer.TryParse(
      $"https://login.microsoftonline.com/{Tenant:D}/v2.0?x=1",
      out _,
      out EntraIssuerParseFailure entraIssuerParseFailure).ShouldBeFalse();
    entraIssuerParseFailure.ShouldBe(EntraIssuerParseFailure.Malformed);
    return Task.CompletedTask;
  }
}

internal class Lookup_Given_
{
  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid Tenant = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Lookup_Given_>();

  public static async Task Success_Should_Parse_The_Issuer_Guid()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(Discovery);

    EntraTenantLookupResult entraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("Contoso.COM", CancellationToken.None);

    entraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.Found);
    entraTenantLookupResult.TenantId.ShouldBe(Tenant);
    entraTenantLookupResult.Domain.ShouldBe("contoso.com");
    lookupHarness.ScriptedHandler.LastUri.ShouldBe(
      new Uri("https://login.microsoftonline.com/contoso.com/v2.0/.well-known/openid-configuration"));
    lookupHarness.CollectingLogger.Warnings.ShouldBeEmpty();
  }

  public static async Task Not_Found_Status_Should_Be_Distinct_And_Cached()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(_ => Json(HttpStatusCode.NotFound, """{"error":"not_found"}"""));

    EntraTenantLookupResult firstEntraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("missing.example", CancellationToken.None);
    EntraTenantLookupResult secondEntraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("missing.example", CancellationToken.None);

    firstEntraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.NotFound);
    secondEntraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.NotFound);
    lookupHarness.ScriptedHandler.Calls.ShouldBe(1);
    lookupHarness.CollectingLogger.Warnings.ShouldBeEmpty();
  }

  public static async Task Invalid_Tenant_Body_Should_Be_Not_Found()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(_ => Json(
      HttpStatusCode.BadRequest,
      """{"error":"invalid_tenant","error_codes":[90002]}"""));

    EntraTenantLookupResult entraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("unknown.example", CancellationToken.None);

    entraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.NotFound);
    lookupHarness.CollectingLogger.Warnings.ShouldBeEmpty();
  }

  public static async Task Other_Client_Error_Should_Be_Unexpected_Status_And_Logged()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(_ => Json(HttpStatusCode.BadRequest, """{"error":"temporarily_unavailable"}"""));

    EntraTenantLookupResult firstEntraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);
    EntraTenantLookupResult secondEntraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);

    firstEntraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.UnexpectedStatus);
    firstEntraTenantLookupResult.StatusCode.ShouldBe(400);
    secondEntraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.UnexpectedStatus);
    lookupHarness.ScriptedHandler.Calls.ShouldBe(2);
    lookupHarness.CollectingLogger.Warnings.Count.ShouldBe(2);
    lookupHarness.CollectingLogger.Warnings[0].ShouldContain("unexpected HTTP status");
  }

  public static async Task Missing_Issuer_Should_Be_Unexpected_Issuer()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(_ => Json(HttpStatusCode.OK, """{"authorization_endpoint":"https://example"}"""));

    EntraTenantLookupResult entraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);

    entraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.UnexpectedIssuer);
    entraTenantLookupResult.EntraIssuerParseFailure.ShouldBe(EntraIssuerParseFailure.Missing);
    lookupHarness.CollectingLogger.Warnings.ShouldContain(message => message.Contains("unexpected issuer", StringComparison.Ordinal));
  }

  public static async Task Malformed_Issuer_Should_Be_Logged()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(_ => Json(HttpStatusCode.OK, """{"issuer":"https://login.microsoft.com/not-a-guid/v2.0"}"""));

    EntraTenantLookupResult entraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);

    entraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.UnexpectedIssuer);
    entraTenantLookupResult.EntraIssuerParseFailure.ShouldBe(EntraIssuerParseFailure.WrongHost);
    lookupHarness.CollectingLogger.Warnings.Count.ShouldBe(1);
  }

  public static async Task Non_Json_Success_Should_Be_Malformed_Issuer()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(_ => Text(HttpStatusCode.OK, "not-json"));

    EntraTenantLookupResult entraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);

    entraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.UnexpectedIssuer);
    entraTenantLookupResult.EntraIssuerParseFailure.ShouldBe(EntraIssuerParseFailure.Malformed);
    lookupHarness.CollectingLogger.Warnings.Count.ShouldBe(1);
  }

  public static async Task Timeout_Should_Be_Distinct_Logged_And_Not_Cached()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(
      async (httpRequestMessage, cancellationToken) =>
      {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return Discovery(httpRequestMessage);
      },
      TimeSpan.FromMilliseconds(30));

    EntraTenantLookupResult firstEntraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);
    EntraTenantLookupResult secondEntraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);

    firstEntraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.Timeout);
    secondEntraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.Timeout);
    lookupHarness.ScriptedHandler.Calls.ShouldBe(2);
    lookupHarness.CollectingLogger.Warnings.ShouldAllBe(message => message.Contains("timed out", StringComparison.Ordinal));
  }

  public static async Task Network_Failure_Should_Be_Distinct_Logged_And_Not_Cached()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(_ => throw new HttpRequestException("down"));

    EntraTenantLookupResult firstEntraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);
    EntraTenantLookupResult secondEntraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);

    firstEntraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.NetworkFailure);
    secondEntraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.NetworkFailure);
    lookupHarness.ScriptedHandler.Calls.ShouldBe(2);
    lookupHarness.CollectingLogger.Warnings.ShouldAllBe(message => message.Contains("network request", StringComparison.Ordinal));
  }

  public static async Task Found_Result_Should_Be_Served_From_Cache()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(Discovery);

    await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);
    EntraTenantLookupResult secondEntraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);

    secondEntraTenantLookupResult.TenantId.ShouldBe(Tenant);
    lookupHarness.ScriptedHandler.Calls.ShouldBe(1);
  }

  public static async Task Invalid_Domain_Should_Not_Call_Microsoft()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(Discovery);

    EntraTenantLookupResult entraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("not a domain", CancellationToken.None);

    entraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.InvalidDomain);
    lookupHarness.ScriptedHandler.Calls.ShouldBe(0);
  }

  public static async Task Unexpected_Exception_Should_Be_Network_Failure()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(_ => throw new InvalidOperationException("circuit open"));

    EntraTenantLookupResult entraTenantLookupResult = await lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);

    entraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.NetworkFailure);
    lookupHarness.CollectingLogger.Warnings.ShouldContain(message => message.Contains("network request", StringComparison.Ordinal));
  }

  public static async Task Cache_Should_Accept_A_Size_Limit()
  {
    ScriptedHandler scriptedHandler = new((httpRequestMessage, _) => Task.FromResult(Discovery(httpRequestMessage)));
    using MemoryCache memoryCache = new(new MemoryCacheOptions { SizeLimit = 4 });
    EntraTenantResolver entraTenantResolver = new(
      new ScriptedFactory(scriptedHandler),
      memoryCache,
      new CollectingLogger(),
      TimeSpan.FromSeconds(2),
      TimeSpan.FromMinutes(10));

    EntraTenantLookupResult entraTenantLookupResult = await entraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);

    entraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.Found);
    scriptedHandler.Calls.ShouldBe(1);
  }

  public static async Task Standard_Resilience_Should_Report_503_After_One_Call()
  {
    ScriptedHandler scriptedHandler = new((_, _) => Task.FromResult(Json(HttpStatusCode.ServiceUnavailable, "unavailable")));
    ServiceCollection serviceCollection = new();
    serviceCollection.ConfigureHttpClientDefaults(static httpClientBuilder => httpClientBuilder.AddStandardResilienceHandler());
    EntraTenantResolver.Register(serviceCollection);
    serviceCollection
      .AddHttpClient(EntraTenantResolver.HttpClientName)
      .ConfigurePrimaryHttpMessageHandler(() => scriptedHandler);

    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    EntraTenantResolver entraTenantResolver = serviceProvider.GetRequiredService<EntraTenantResolver>();

    EntraTenantLookupResult entraTenantLookupResult = await entraTenantResolver.ResolveAsync("contoso.com", CancellationToken.None);

    entraTenantLookupResult.EntraTenantLookupOutcome.ShouldBe(EntraTenantLookupOutcome.UnexpectedStatus);
    entraTenantLookupResult.StatusCode.ShouldBe(503);
    scriptedHandler.Calls.ShouldBe(1);
  }

  public static async Task Caller_Cancellation_Should_Propagate()
  {
    using LookupHarness lookupHarness = LookupHarness.Script(
      async (httpRequestMessage, cancellationToken) =>
      {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return Discovery(httpRequestMessage);
      });
    using var cancelledCancellationTokenSource = new CancellationTokenSource();
    await cancelledCancellationTokenSource.CancelAsync();

    await Should.ThrowAsync<OperationCanceledException>(
      () => lookupHarness.EntraTenantResolver.ResolveAsync("contoso.com", cancelledCancellationTokenSource.Token));
  }

  private static HttpResponseMessage Discovery(HttpRequestMessage httpRequestMessage) =>
    httpRequestMessage.RequestUri?.AbsolutePath switch
    {
      "/contoso.com/v2.0/.well-known/openid-configuration" =>
        Json(HttpStatusCode.OK, $$"""{"issuer":"https://login.microsoftonline.com/{{Tenant:D}}/v2.0"}"""),
      "/contoso.com/.well-known/openid-configuration" =>
        Json(HttpStatusCode.OK, $$"""{"issuer":"https://sts.windows.net/{{Tenant:D}}/"}"""),
      _ => Json(HttpStatusCode.NotFound, "{}")
    };

  private static HttpResponseMessage Json(HttpStatusCode httpStatusCode, string body) =>
    new(httpStatusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

  private static HttpResponseMessage Text(HttpStatusCode httpStatusCode, string body) =>
    new(httpStatusCode) { Content = new StringContent(body, Encoding.UTF8, "text/plain") };

  private sealed class LookupHarness : IDisposable
  {
    public ScriptedHandler ScriptedHandler { get; }
    public CollectingLogger CollectingLogger { get; }
    public EntraTenantResolver EntraTenantResolver { get; }
    private readonly MemoryCache MemoryCache;

    private LookupHarness(ScriptedHandler scriptedHandler, TimeSpan timeout)
    {
      ScriptedHandler = scriptedHandler;
      CollectingLogger = new CollectingLogger();
      MemoryCache = new MemoryCache(new MemoryCacheOptions());
      EntraTenantResolver = new EntraTenantResolver(new ScriptedFactory(scriptedHandler), MemoryCache, CollectingLogger, timeout, TimeSpan.FromMinutes(10));
    }

    public static LookupHarness Script(
      Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond,
      TimeSpan? timeout = null)
    {
      var scriptedHandler = new ScriptedHandler(respond);
      return new LookupHarness(scriptedHandler, timeout ?? TimeSpan.FromSeconds(2));
    }

    public static LookupHarness Script(
      Func<HttpRequestMessage, HttpResponseMessage> respond,
      TimeSpan? timeout = null) =>
      Script((httpRequestMessage, _) => Task.FromResult(respond(httpRequestMessage)), timeout);

    public void Dispose() => MemoryCache.Dispose();
  }

  private sealed class ScriptedHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
    : HttpMessageHandler
  {
    public int Calls { get; private set; }
    public Uri? LastUri { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      Calls++;
      LastUri = request.RequestUri;
      return respond(request, cancellationToken);
    }
  }

  private sealed class ScriptedFactory(HttpMessageHandler httpMessageHandler) : IHttpClientFactory
  {
    public HttpClient CreateClient(string name) =>
      new(httpMessageHandler, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan };
  }

  private sealed class CollectingLogger : ILogger<EntraTenantResolver>
  {
    public List<string> Warnings { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
      LogLevel logLevel,
      EventId eventId,
      TState state,
      Exception? exception,
      Func<TState, Exception?, string> formatter)
    {
      if (logLevel >= LogLevel.Warning)
      {
        Warnings.Add(formatter(state, exception));
      }
    }
  }
}
