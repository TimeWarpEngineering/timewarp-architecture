#region Purpose
// Resolve a customer's primary domain to an Entra tenant id via OpenID discovery.
#endregion

#region Design
// GET https://login.microsoftonline.com/{domain}/v2.0/.well-known/openid-configuration.
// The unversioned address returns a v1 sts.windows.net issuer that EntraIssuer rejects.
// The issuer field is https://login.microsoftonline.com/{tenant-id}/v2.0. EntraIssuer reads
// that GUID. A successful lookup proves the domain belongs to a real Entra tenant.
// Microsoft's unknown-tenant response is usually HTTP 400 with error invalid_tenant
// (AADSTS90002), not 404. Both are NotFound. Any other 400 is UnexpectedStatus so a generic
// client error stays distinct. Other non-success statuses are UnexpectedStatus.
// A 200 whose issuer is missing, not JSON, or not a v2 tenant issuer is UnexpectedIssuer.
// Invalid domains never leave the process and are not cached.
// Found and NotFound are cached in memory for CacheDuration, keyed by the normalized domain.
// Network failure, timeout, unexpected status, and unexpected issuer are logged at Warning
// and are not cached. A cancelled caller token is rethrown. Any other exception is
// NetworkFailure, including a resilience timeout or a broken circuit. Register drops host
// resilience handlers from the named client, and that client's Timeout is Infinite, so
// LookupTimeout is the only deadline.
// A cache entry sets Size so a host SizeLimit does not throw. The web server hosts the query;
// this type owns the Microsoft call. Register wires the named client, the memory cache, and
// the singleton. The five-argument constructor is for tests that need a short timeout; DI
// uses the three-argument constructor.
// LookupAsync: Resilience handlers throw types this assembly does not reference. Caller
// cancellation is excluded by the filter.
// RemoveResilienceHandlers: Aspire AddStandardResilienceHandler adds ResilienceHandler through
// ConfigureHttpClientDefaults. This library does not reference
// Microsoft.Extensions.Http.Resilience, so the type is matched by name.
#endregion

namespace TimeWarp.Identity;

public sealed class EntraTenantResolver
{
  public const string HttpClientName = "entra-tenant-discovery";

  public static readonly TimeSpan DefaultLookupTimeout = TimeSpan.FromSeconds(10);

  public static readonly TimeSpan DefaultCacheDuration = TimeSpan.FromMinutes(10);

  private const int UnknownTenantErrorCode = 90002;

  private static readonly Action<ILogger, string, Exception?> LogNetworkFailure =
    LoggerMessage.Define<string>(
      LogLevel.Warning,
      new EventId(1, nameof(LogNetworkFailure)),
      "Entra tenant lookup for {Domain} failed because the network request did not complete.");

  private static readonly Action<ILogger, string, Exception?> LogTimedOut =
    LoggerMessage.Define<string>(
      LogLevel.Warning,
      new EventId(2, nameof(LogTimedOut)),
      "Entra tenant lookup for {Domain} timed out.");

  private static readonly Action<ILogger, string, int, Exception?> LogUnexpectedStatus =
    LoggerMessage.Define<string, int>(
      LogLevel.Warning,
      new EventId(3, nameof(LogUnexpectedStatus)),
      "Entra tenant lookup for {Domain} returned unexpected HTTP status {StatusCode}.");

  private static readonly Action<ILogger, string, EntraIssuerParseFailure, Exception?> LogUnexpectedIssuer =
    LoggerMessage.Define<string, EntraIssuerParseFailure>(
      LogLevel.Warning,
      new EventId(4, nameof(LogUnexpectedIssuer)),
      "Entra tenant lookup for {Domain} returned an unexpected issuer ({Failure}).");

  private readonly IHttpClientFactory HttpClientFactory;
  private readonly IMemoryCache CacheMemoryCache;
  private readonly ILogger<EntraTenantResolver> Logger;
  private readonly TimeSpan LookupTimeout;
  private readonly TimeSpan CacheDuration;

  public EntraTenantResolver(
    IHttpClientFactory httpClientFactory,
    IMemoryCache memoryCache,
    ILogger<EntraTenantResolver> logger)
    : this(httpClientFactory, memoryCache, logger, DefaultLookupTimeout, DefaultCacheDuration)
  {
  }

  public EntraTenantResolver(
    IHttpClientFactory httpClientFactory,
    IMemoryCache memoryCache,
    ILogger<EntraTenantResolver> logger,
    TimeSpan lookupTimeout,
    TimeSpan cacheDuration)
  {
    ArgumentNullException.ThrowIfNull(httpClientFactory);
    ArgumentNullException.ThrowIfNull(memoryCache);
    ArgumentNullException.ThrowIfNull(logger);
    HttpClientFactory = httpClientFactory;
    CacheMemoryCache = memoryCache;
    Logger = logger;
    LookupTimeout = lookupTimeout;
    CacheDuration = cacheDuration;
  }

  public static void Register(IServiceCollection serviceCollection)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    serviceCollection.AddMemoryCache();
    serviceCollection
      .AddHttpClient(
        HttpClientName,
        static httpClient => httpClient.Timeout = Timeout.InfiniteTimeSpan)
      .ConfigureAdditionalHttpMessageHandlers(static (handlers, _) => RemoveResilienceHandlers(handlers));
    serviceCollection.AddSingleton<EntraTenantResolver>();
  }

  public async Task<EntraTenantLookupResult> ResolveAsync(string? domain, CancellationToken cancellationToken)
  {
    if (!EntraTenantIds.TryNormalizeDomain(domain, out string? normalized) || normalized is null)
    {
      return EntraTenantLookupResult.InvalidDomain(domain?.Trim());
    }

    if (CacheMemoryCache.TryGetValue(CacheKey(normalized), out EntraTenantLookupResult? cachedEntraTenantLookupResult) && cachedEntraTenantLookupResult is not null)
    {
      return cachedEntraTenantLookupResult;
    }

    EntraTenantLookupResult entraTenantLookupResult = await LookupAsync(normalized, cancellationToken).ConfigureAwait(false);
    if (entraTenantLookupResult.EntraTenantLookupOutcome is EntraTenantLookupOutcome.Found or EntraTenantLookupOutcome.NotFound)
    {
      MemoryCacheEntryOptions memoryCacheEntryOptions = new()
      {
        AbsoluteExpirationRelativeToNow = CacheDuration,
        Size = 1
      };
      CacheMemoryCache.Set(CacheKey(normalized), entraTenantLookupResult, memoryCacheEntryOptions);
    }

    return entraTenantLookupResult;
  }

  private async Task<EntraTenantLookupResult> LookupAsync(string domain, CancellationToken cancellationToken)
  {
    HttpClient httpClient = HttpClientFactory.CreateClient(HttpClientName);
    httpClient.Timeout = Timeout.InfiniteTimeSpan;
    Uri urlUri = new($"https://login.microsoftonline.com/{domain}/v2.0/.well-known/openid-configuration");
    using var timeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeoutCancellationTokenSource.CancelAfter(LookupTimeout);
    try
    {
      using HttpResponseMessage httpResponseMessage = await httpClient
        .GetAsync(urlUri, HttpCompletionOption.ResponseHeadersRead, timeoutCancellationTokenSource.Token)
        .ConfigureAwait(false);
      string body = await httpResponseMessage.Content.ReadAsStringAsync(timeoutCancellationTokenSource.Token).ConfigureAwait(false);
      int status = (int)httpResponseMessage.StatusCode;
      if (httpResponseMessage.IsSuccessStatusCode)
      {
        return ParseDiscovery(domain, body);
      }

      if (status == 404 || (status == 400 && IsUnknownTenant(body)))
      {
        return EntraTenantLookupResult.NotFound(domain);
      }

      LogUnexpectedStatus(Logger, domain, status, null);
      return EntraTenantLookupResult.UnexpectedStatus(domain, status);
    }
#pragma warning disable CA1031
    catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
    {
      if (exception is OperationCanceledException)
      {
        LogTimedOut(Logger, domain, exception);
        return EntraTenantLookupResult.TimedOut(domain);
      }

      LogNetworkFailure(Logger, domain, exception);
      return EntraTenantLookupResult.NetworkFailure(domain);
    }
  }

  private EntraTenantLookupResult ParseDiscovery(string domain, string body)
  {
    try
    {
      using var jsonDocument = JsonDocument.Parse(body);
      if (!jsonDocument.RootElement.TryGetProperty("issuer", out JsonElement issuerElement)
        || issuerElement.ValueKind != JsonValueKind.String)
      {
        LogUnexpectedIssuer(Logger, domain, EntraIssuerParseFailure.Missing, null);
        return EntraTenantLookupResult.UnexpectedIssuer(domain, EntraIssuerParseFailure.Missing);
      }

      if (!EntraIssuer.TryParse(issuerElement.GetString(), out Guid tenantId, out EntraIssuerParseFailure entraIssuerParseFailure))
      {
        LogUnexpectedIssuer(Logger, domain, entraIssuerParseFailure, null);
        return EntraTenantLookupResult.UnexpectedIssuer(domain, entraIssuerParseFailure);
      }

      return EntraTenantLookupResult.Found(tenantId, domain);
    }
    catch (JsonException jsonException)
    {
      LogUnexpectedIssuer(Logger, domain, EntraIssuerParseFailure.Malformed, jsonException);
      return EntraTenantLookupResult.UnexpectedIssuer(domain, EntraIssuerParseFailure.Malformed);
    }
  }

  private static bool IsUnknownTenant(string body)
  {
    if (body.Contains("AADSTS90002", StringComparison.Ordinal))
    {
      return true;
    }

    try
    {
      using var jsonDocument = JsonDocument.Parse(body);
      if (jsonDocument.RootElement.TryGetProperty("error", out JsonElement error)
        && error.ValueKind == JsonValueKind.String
        && string.Equals(error.GetString(), "invalid_tenant", StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }

      if (jsonDocument.RootElement.TryGetProperty("error_codes", out JsonElement codes)
        && codes.ValueKind == JsonValueKind.Array)
      {
        foreach (JsonElement code in codes.EnumerateArray())
        {
          if (code.ValueKind == JsonValueKind.Number
            && code.TryGetInt32(out int value)
            && value == UnknownTenantErrorCode)
          {
            return true;
          }
        }
      }
    }
    catch (JsonException)
    {
      return false;
    }

    return false;
  }

  private static string CacheKey(string domain) => "entra-tenant:" + domain;

  private static void RemoveResilienceHandlers(IList<DelegatingHandler> handlers)
  {
    for (int index = handlers.Count - 1; index >= 0; index--)
    {
      if (IsResilienceHandler(handlers[index]))
      {
        handlers.RemoveAt(index);
      }
    }
  }

  private static bool IsResilienceHandler(DelegatingHandler delegatingHandler)
  {
    for (Type? type = delegatingHandler.GetType(); type is not null; type = type.BaseType)
    {
      if (type.Name == "ResilienceHandler"
        && type.Namespace == "Microsoft.Extensions.Http.Resilience")
      {
        return true;
      }
    }

    return false;
  }
}
