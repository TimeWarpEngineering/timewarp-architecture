#region Purpose
// Caps Lightning invoice creation on unpaid 402s: the lightning MPP method behind a per-client sliding window and a process-wide in-flight cap.
#endregion

#region Design
// Task 609. Every unpaid call to a lightning-enabled paid route asks the operator's
// wallet (Alby Hub over NWC) for a fresh BOLT11 before the 402 goes out, and /api/tip is
// anonymous. The PaymentChallenge window (route time) was sized for a cheap 402. This decorator
// registers as the lightning IMppMethod and wraps LightningChargeMethod so the cap is enforced at
// invoice time: only IssueRequestAsync is limited, which the rail calls only while building the
// challenges of a 402. A paying retry carries a credential, is verified, and builds no challenge,
// so it never touches either limiter. Discovery (BuildChargeRequest through MppRail.GetOffers,
// x-payment-info) is not limited and still lists the lightning offer: the 402 is authoritative
// (draft-payment-discovery-01). Verify, replay key, and the issued-request match delegate as is.
//
// Order: the concurrency slot first (ConcurrencyLimiter, QueueLimit 0, so a full cap answers at
// once and nobody waits behind a slow wallet), then the window permit, so a call the concurrency
// cap turned away does not spend a window permit. Either denial returns null, the same degrade
// path as a wallet outage: the 402 goes out with x402 and evm and without lightning. Never a 429
// or 503. The slot is held until make_invoice returns or hits InvoiceTimeout.
//
// Partition: AbuseRateLimitingModule.ClientKey, the remote IP the abuse windows use. Behind a
// shared ingress without trusted forwarded headers every client has the ingress address, so all
// share one partition and the window acts as a global invoice cap. That is accepted (same posture
// as task 104-015): it bounds wallet load, and the 402 still offers the other rails.
//
// Singleton: the limiters are process-wide state, built once from AbuseRateLimitOptions when the
// first MppRail resolves (after host start, so a test host's PostConfigure applies). Enabled=false
// skips both limiters. The skip log is Information and names only the reason (window or
// concurrency), never the NWC connection or the client address.
#endregion

namespace TimeWarp.Architecture.Abuse;

public sealed partial class LightningInvoiceLimiter : IMppMethod, IDisposable
{
  public const string WindowReason = "window";

  public const string ConcurrencyReason = "concurrency";

  private readonly LightningChargeMethod LightningChargeMethod;
  private readonly IHttpContextAccessor HttpContextAccessor;
  private readonly ILogger<LightningInvoiceLimiter> Logger;
  private readonly bool Enabled;
  private readonly PartitionedRateLimiter<string> PartitionedRateLimiter;
  private readonly ConcurrencyLimiter ConcurrencyLimiter;

  public LightningInvoiceLimiter
  (
    LightningChargeMethod lightningChargeMethod,
    IHttpContextAccessor httpContextAccessor,
    IOptions<AbuseRateLimitOptions> abuseRateLimitOptions,
    ILogger<LightningInvoiceLimiter> logger
  )
  {
    LightningChargeMethod = lightningChargeMethod ?? throw new ArgumentNullException(nameof(lightningChargeMethod));
    HttpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
    ArgumentNullException.ThrowIfNull(abuseRateLimitOptions);
    Logger = logger ?? throw new ArgumentNullException(nameof(logger));

    AbuseRateLimitOptions currentAbuseRateLimitOptions = abuseRateLimitOptions.Value;
    LightningInvoiceLimitOptions lightningInvoiceLimitOptions = currentAbuseRateLimitOptions.LightningInvoiceLimitOptions;
    Enabled = currentAbuseRateLimitOptions.Enabled;
    PartitionedRateLimiter = System.Threading.RateLimiting.PartitionedRateLimiter.Create<string, string>(
      clientKey => RateLimitPartition.GetSlidingWindowLimiter(
        clientKey,
        _ => new SlidingWindowRateLimiterOptions
        {
          PermitLimit = lightningInvoiceLimitOptions.PermitLimit,
          Window = TimeSpan.FromSeconds(lightningInvoiceLimitOptions.WindowSeconds),
          SegmentsPerWindow = lightningInvoiceLimitOptions.SegmentsPerWindow,
          QueueLimit = 0,
          QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
        }));
    ConcurrencyLimiter = new ConcurrencyLimiter(new ConcurrencyLimiterOptions
    {
      PermitLimit = lightningInvoiceLimitOptions.ConcurrencyLimit,
      QueueLimit = 0,
      QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
    });
  }

  public string Name => LightningChargeMethod.Name;

  public MppChargeRequest? BuildChargeRequest(PaymentOptions paymentOptions, MppMethodOptions mppMethodOptions) =>
    LightningChargeMethod.BuildChargeRequest(paymentOptions, mppMethodOptions);

  public async Task<JsonObject?> IssueRequestAsync(
    MppChargeRequest mppChargeRequest,
    MppMethodOptions mppMethodOptions,
    DateTimeOffset issuedAt,
    DateTimeOffset expiresAt,
    CancellationToken cancellationToken = default)
  {
    if (!Enabled)
    {
      return await LightningChargeMethod
        .IssueRequestAsync(mppChargeRequest, mppMethodOptions, issuedAt, expiresAt, cancellationToken)
        .ConfigureAwait(false);
    }

    using RateLimitLease concurrencyRateLimitLease = ConcurrencyLimiter.AttemptAcquire();
    if (!concurrencyRateLimitLease.IsAcquired)
    {
      LogInvoiceSkipped(Logger, ConcurrencyReason);
      return null;
    }

    using RateLimitLease windowRateLimitLease = PartitionedRateLimiter.AttemptAcquire(
      AbuseRateLimitingModule.ClientKey(HttpContextAccessor.HttpContext));
    if (!windowRateLimitLease.IsAcquired)
    {
      LogInvoiceSkipped(Logger, WindowReason);
      return null;
    }

    return await LightningChargeMethod
      .IssueRequestAsync(mppChargeRequest, mppMethodOptions, issuedAt, expiresAt, cancellationToken)
      .ConfigureAwait(false);
  }

  public bool IsIssuedRequest(JsonObject issuedRequestJsonObject, MppChargeRequest mppChargeRequest) =>
    LightningChargeMethod.IsIssuedRequest(issuedRequestJsonObject, mppChargeRequest);

  public string? GetReplayKey(MppCredential mppCredential, MppMethodOptions mppMethodOptions) =>
    LightningChargeMethod.GetReplayKey(mppCredential, mppMethodOptions);

  public Task<MppMethodVerification> VerifyAsync(MppVerificationRequest mppVerificationRequest, CancellationToken cancellationToken = default) =>
    LightningChargeMethod.VerifyAsync(mppVerificationRequest, cancellationToken);

  public void Dispose()
  {
    PartitionedRateLimiter.Dispose();
    ConcurrencyLimiter.Dispose();
  }

  [LoggerMessage(EventId = 6090001, Level = LogLevel.Information, Message = "MPP lightning challenge left out: the Lightning invoice {Reason} limit is full")]
  private static partial void LogInvoiceSkipped(ILogger logger, string reason);
}
