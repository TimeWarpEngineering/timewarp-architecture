#region Purpose
// Registers ASP.NET Core rate limiting for principal-register + payment-challenge paths (path-partitioned).
#endregion

#region Design
// EDGE VS APP — see AbuseRateLimitOptions Design region. This module is the app ring only.
//
// Why ASP.NET RateLimiter GlobalLimiter (not FastEndpoints.Throttle, not endpoint RequireRateLimiting):
//   - Configurable sliding windows + per-IP partitions + one OnRejected that writes structured
//     application/problem+json (SharedProblemDetails shape + Retry-After) for agents.
//   - FastEndpoints owns its endpoint pipeline; endpoint metadata RequireRateLimiting is unreliable
//     across FE versions relative to UseRateLimiter. A path-classified GlobalLimiter runs in the
//     ASP.NET middleware pipeline (after UseRouting, before FE) and does not depend on FE metadata.
//   - FE Throttle is fixed-window header-key throttling without a problem+json envelope.
//
// Pipeline: UseRateLimiter after UseRouting so the request path is final (post markdown / tip-alias
// rewrites). Rejected requests never reach handlers or PaymentGate.
//
// Partition key = "{policy}:{RemoteIpAddress|unknown}". IOptions is resolved per request so test
// hosts can PostConfigure tight limits before the first partition is created.
// Enabled=false or non-covered paths → GetNoLimiter.
// ClientKey is shared with LightningInvoiceLimiter (task 609), which partitions its invoice window
// by the same remote-IP key at invoice time rather than at route time.
//
// Routes covered (task 104-015):
//   Principal registration: passkey register options/complete; agent-key register options/complete.
//   Payment challenge: /api/tip (GET|POST), /api/demo/metered-capability (GET).
// Authenticated credential-add paths (e.g. credentials/passkey) are intentionally out of scope —
// they require a session and are not mass-sybil mint surfaces.
// WriteStructured429Async: contentType overload: WriteAsJsonAsync would otherwise force application/json.
#endregion

namespace TimeWarp.Architecture.Abuse;

public sealed class AbuseRateLimitingModule : IModule
{
  public const string PrincipalRegistrationPolicy = "principal-registration";

  public const string PaymentChallengePolicy = "payment-challenge";

  public const string EntraTenantLookupPolicy = "entra-tenant-lookup";

  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    _ = configuration;

    serviceCollection.AddRateLimiter(static rateLimiterOptions =>
    {
      rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
      rateLimiterOptions.OnRejected = WriteStructured429Async;

      rateLimiterOptions.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
        static httpContext => CreatePartition(httpContext));
    });
  }

  internal static bool IsPrincipalRegistrationRoute(string normalizedRoute) =>
    normalizedRoute is
      "api/identity/passkey/register/options"
      or "api/identity/passkey/register"
      or "api/identity/agent/register/options"
      or "api/identity/agent/register";

  internal static bool IsPaymentChallengeRoute(string normalizedRoute) =>
    normalizedRoute is
      "api/tip"
      or "api/demo/metered-capability";

  internal static bool IsEntraTenantLookupRoute(string normalizedRoute) =>
    normalizedRoute == ResolveEntraTenant.Route;

  internal static string ClientKey(HttpContext? httpContext) =>
    httpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

  private static string NormalizePath(PathString pathString) =>
    pathString.Value?.Trim().TrimStart('/').TrimEnd('/') ?? string.Empty;

  private static RateLimitPartition<string> CreatePartition(HttpContext httpContext)
  {
    AbuseRateLimitOptions abuseRateLimitOptions = httpContext.RequestServices
      .GetRequiredService<IOptions<AbuseRateLimitOptions>>()
      .Value;

    if (!abuseRateLimitOptions.Enabled)
    {
      return RateLimitPartition.GetNoLimiter("disabled");
    }

    string normalizedPath = NormalizePath(httpContext.Request.Path);
    string clientKey = ClientKey(httpContext);

    if (IsPrincipalRegistrationRoute(normalizedPath))
    {
      return SlidingPartition(
        partitionKey: $"{PrincipalRegistrationPolicy}:{clientKey}",
        slidingWindowLimitOptions: abuseRateLimitOptions.PrincipalRegistrationSlidingWindowLimitOptions);
    }

    if (IsPaymentChallengeRoute(normalizedPath))
    {
      return SlidingPartition(
        partitionKey: $"{PaymentChallengePolicy}:{clientKey}",
        slidingWindowLimitOptions: abuseRateLimitOptions.PaymentChallengeSlidingWindowLimitOptions);
    }

    if (IsEntraTenantLookupRoute(normalizedPath))
    {
      return SlidingPartition(
        partitionKey: $"{EntraTenantLookupPolicy}:{clientKey}",
        slidingWindowLimitOptions: abuseRateLimitOptions.EntraTenantLookupSlidingWindowLimitOptions);
    }

    return RateLimitPartition.GetNoLimiter("exempt");
  }

  private static RateLimitPartition<string> SlidingPartition(
    string partitionKey,
    SlidingWindowLimitOptions slidingWindowLimitOptions) =>
    RateLimitPartition.GetSlidingWindowLimiter(
      partitionKey,
      _ => new SlidingWindowRateLimiterOptions
      {
        PermitLimit = slidingWindowLimitOptions.PermitLimit,
        Window = TimeSpan.FromSeconds(slidingWindowLimitOptions.WindowSeconds),
        SegmentsPerWindow = slidingWindowLimitOptions.SegmentsPerWindow,
        QueueLimit = 0,
        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
      });

  private static async ValueTask WriteStructured429Async(
    OnRejectedContext onRejectedContext,
    CancellationToken cancellationToken)
  {
    HttpContext httpContext = onRejectedContext.HttpContext;
    httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

    double? retryAfterSeconds = null;
    if (onRejectedContext.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
    {
      int retryAfterWholeSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
      retryAfterSeconds = retryAfterWholeSeconds;
      httpContext.Response.Headers.RetryAfter = retryAfterWholeSeconds.ToString(CultureInfo.InvariantCulture);
    }

    string normalizedPath = NormalizePath(httpContext.Request.Path);
    string? policyName =
      IsPrincipalRegistrationRoute(normalizedPath) ? PrincipalRegistrationPolicy
      : IsPaymentChallengeRoute(normalizedPath) ? PaymentChallengePolicy
      : IsEntraTenantLookupRoute(normalizedPath) ? EntraTenantLookupPolicy
      : null;

    string detail = policyName switch
    {
      PrincipalRegistrationPolicy =>
        "Rate limit exceeded for principal registration. Retry later.",
      PaymentChallengePolicy =>
        "Rate limit exceeded for payment challenge. Retry later.",
      EntraTenantLookupPolicy =>
        "Rate limit exceeded for Entra tenant lookup. Retry later.",
      _ => "Rate limit exceeded. Retry later.",
    };

    SharedProblemDetails sharedProblemDetails = new()
    {
      Type = "https://httpstatuses.io/429",
      Title = "Too Many Requests",
      Status = StatusCodes.Status429TooManyRequests,
      Detail = detail,
      Instance = httpContext.Request.Path.HasValue ? httpContext.Request.Path.Value : null,
    };

    if (!string.IsNullOrEmpty(policyName))
    {
      sharedProblemDetails.Extensions["policy"] = policyName;
    }

    if (retryAfterSeconds is not null)
    {
      sharedProblemDetails.Extensions["retryAfterSeconds"] = retryAfterSeconds.Value;
    }

    await httpContext.Response
      .WriteAsJsonAsync(
        sharedProblemDetails,
        ContractSerializationDefaults.JsonSerializerOptions,
        contentType: "application/problem+json; charset=utf-8",
        cancellationToken)
      .ConfigureAwait(false);
  }
}
