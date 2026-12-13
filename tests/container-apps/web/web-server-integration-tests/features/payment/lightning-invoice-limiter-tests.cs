#region Purpose
// LightningInvoiceLimiter caps make_invoice on unpaid 402s: the window and the in-flight cap each skip the wallet, a full cap answers without waiting, Enabled=false lifts both, and web-server registers the limiter as the lightning method.
#endregion

#region Design
// Task 609. Host-free: a real LightningChargeMethod over CountingNwcWallet, which counts
// make_invoice calls and can hold them open on a gate, as a slow Alby Hub does. The wallet then
// fails with NwcException, so an issued call returns null too; the wallet call count is what
// tells a skipped call from an issued one. No HttpContext, so every call is in the "unknown"
// partition. The Information log names the reason and never the NWC connection secret.
// The HTTP proof (a 402 keeps x402 and evm, a paying retry never counts, discovery unchanged) is
// SubmitTipLightningCap_Given_ in the tip slice's submit-tip-lightning-tests.cs runfile.
// Property names are compared ordinal-ignore-case. This class runs in the web-server integration
// process, and a live FastEndpoints host sets ValidatorOptions.Global.PropertyNameResolver to
// camelCase for that whole process (ValidatorOptionsGuard restores it only after the last host
// exits). A standalone run of this file sees PascalCase. Both name the same members.
#endregion

namespace LightningInvoiceLimit_;

internal sealed class CountingNwcWallet : INwcClient
{
  private int Calls;

  public TaskCompletionSource EnteredTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public TaskCompletionSource? GateTaskCompletionSource { get; set; }

  public int CallCount => Volatile.Read(ref Calls);

  public async Task<NwcInvoice> MakeInvoiceAsync(NwcConnection nwcConnection, NwcMakeInvoiceRequest nwcMakeInvoiceRequest, CancellationToken cancellationToken = default)
  {
    Interlocked.Increment(ref Calls);
    EnteredTaskCompletionSource.TrySetResult();
    if (GateTaskCompletionSource is not null)
    {
      await GateTaskCompletionSource.Task.WaitAsync(cancellationToken);
    }

    throw new NwcException(NwcException.RelayUnavailable, "fake wallet issues no invoice", fromWallet: false);
  }

  public Task<NwcInvoiceLookup> LookupInvoiceAsync(NwcConnection nwcConnection, string paymentHash, CancellationToken cancellationToken = default) =>
    Task.FromResult(new NwcInvoiceLookup(paymentHash, null, null, "pending", null, null, null));
}

internal class Limiter_Given_
{
  private const string Secret = "2222222222222222222222222222222222222222222222222222222222222222";

  private const string NwcConnectionString =
    "nostr+walletconnect://79be667ef9dcbbac55a06295ce870b07029bfcdb2dce28d959f2815b16f81798?relay=wss%3A%2F%2Frelay.example.test&secret=" + Secret;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Limiter_Given_>();

  public static async Task Window_Exhausted_Should_Skip_The_Wallet_And_Log_The_Reason()
  {
    CountingNwcWallet countingNwcWallet = new();
    FakeLogger<LightningInvoiceLimiter> fakeLogger = new();
    using LightningInvoiceLimiter lightningInvoiceLimiter = Create(countingNwcWallet, fakeLogger, permitLimit: 2, concurrencyLimit: 4);

    (await IssueAsync(lightningInvoiceLimiter)).ShouldBeNull();
    (await IssueAsync(lightningInvoiceLimiter)).ShouldBeNull();
    countingNwcWallet.CallCount.ShouldBe(2);

    (await IssueAsync(lightningInvoiceLimiter)).ShouldBeNull();

    countingNwcWallet.CallCount.ShouldBe(2);
    FakeLogRecord fakeLogRecord = fakeLogger.Collector.GetSnapshot().Single();
    fakeLogRecord.Level.ShouldBe(LogLevel.Information);
    fakeLogRecord.Message.ShouldContain(LightningInvoiceLimiter.WindowReason);
    fakeLogRecord.Message.ShouldNotContain(Secret);
  }

  public static async Task Concurrency_Full_Should_Skip_The_Wallet_Without_Waiting()
  {
    CountingNwcWallet countingNwcWallet = new() { GateTaskCompletionSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously) };
    FakeLogger<LightningInvoiceLimiter> fakeLogger = new();
    LightningInvoiceLimiter lightningInvoiceLimiter = Create(countingNwcWallet, fakeLogger, permitLimit: 100, concurrencyLimit: 1);
    try
    {
      Task<JsonObject?> slowTask = IssueAsync(lightningInvoiceLimiter);
      await countingNwcWallet.EnteredTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));

      Task<JsonObject?> deniedTask = IssueAsync(lightningInvoiceLimiter);
      deniedTask.IsCompleted.ShouldBeTrue();
      (await deniedTask).ShouldBeNull();
      countingNwcWallet.CallCount.ShouldBe(1);
      fakeLogger.Collector.GetSnapshot().Single().Message.ShouldContain(LightningInvoiceLimiter.ConcurrencyReason);

      countingNwcWallet.GateTaskCompletionSource.SetResult();
      (await slowTask.WaitAsync(TimeSpan.FromSeconds(5))).ShouldBeNull();

      countingNwcWallet.GateTaskCompletionSource = null;
      (await IssueAsync(lightningInvoiceLimiter)).ShouldBeNull();
      countingNwcWallet.CallCount.ShouldBe(2);
    }
    finally
    {
      lightningInvoiceLimiter.Dispose();
    }
  }

  public static async Task Disabled_Should_Lift_The_Window_And_The_Concurrency_Cap()
  {
    CountingNwcWallet countingNwcWallet = new() { GateTaskCompletionSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously) };
    FakeLogger<LightningInvoiceLimiter> fakeLogger = new();
    LightningInvoiceLimiter lightningInvoiceLimiter = Create(countingNwcWallet, fakeLogger, permitLimit: 1, concurrencyLimit: 1, enabled: false);
    try
    {
      Task<JsonObject?> firstTask = IssueAsync(lightningInvoiceLimiter);
      Task<JsonObject?> secondTask = IssueAsync(lightningInvoiceLimiter);
      countingNwcWallet.CallCount.ShouldBe(2);
      countingNwcWallet.GateTaskCompletionSource.SetResult();
      await Task.WhenAll(firstTask, secondTask).WaitAsync(TimeSpan.FromSeconds(5));

      countingNwcWallet.GateTaskCompletionSource = null;
      (await IssueAsync(lightningInvoiceLimiter)).ShouldBeNull();
      countingNwcWallet.CallCount.ShouldBe(3);
      fakeLogger.Collector.GetSnapshot().ShouldBeEmpty();
    }
    finally
    {
      lightningInvoiceLimiter.Dispose();
    }
  }

  public static Task Defaults_Should_Be_Five_Per_Minute_And_Four_In_Flight_And_Validate()
  {
    AbuseRateLimitOptions abuseRateLimitOptions = new();
    LightningInvoiceLimitOptions lightningInvoiceLimitOptions = abuseRateLimitOptions.LightningInvoiceLimitOptions;
    lightningInvoiceLimitOptions.PermitLimit.ShouldBe(5);
    lightningInvoiceLimitOptions.WindowSeconds.ShouldBe(60);
    lightningInvoiceLimitOptions.ConcurrencyLimit.ShouldBe(4);
    AbuseRateLimitOptionsValidator abuseRateLimitOptionsValidator = new();
    abuseRateLimitOptionsValidator.Validate(abuseRateLimitOptions).IsValid.ShouldBeTrue();

    lightningInvoiceLimitOptions.ConcurrencyLimit = 0;
    lightningInvoiceLimitOptions.PermitLimit = 0;
    ValidationResult validationResult = abuseRateLimitOptionsValidator.Validate(abuseRateLimitOptions);
    string[] propertyNames = [.. validationResult.Errors.Select(static validationFailure => validationFailure.PropertyName)];
    propertyNames.Length.ShouldBe(2);
    propertyNames.ShouldContain(static propertyName => string.Equals(
      propertyName,
      $"{nameof(AbuseRateLimitOptions.LightningInvoiceLimitOptions)}.{nameof(LightningInvoiceLimitOptions.PermitLimit)}",
      StringComparison.OrdinalIgnoreCase));
    propertyNames.ShouldContain(static propertyName => string.Equals(
      propertyName,
      $"{nameof(AbuseRateLimitOptions.LightningInvoiceLimitOptions)}.{nameof(LightningInvoiceLimitOptions.ConcurrencyLimit)}",
      StringComparison.OrdinalIgnoreCase));
    return Task.CompletedTask;
  }

  public static async Task WebServer_Should_Register_The_Limiter_As_The_Lightning_Method()
  {
    ServiceCollection serviceCollection = new();
    IConfiguration configuration = new ConfigurationBuilder().Build();
    serviceCollection.AddLogging();
    serviceCollection.AddSingleton<IHostEnvironment>(
      new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = Environments.Development });
    serviceCollection.AddSingleton(configuration);
    serviceCollection.AddSingleton(System.TimeProvider.System);
    TimeWarp.Architecture.Web.Server.WebServerPaymentServices.ConfigureServices(serviceCollection, configuration);
    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

    IMppMethod lightningMppMethod = serviceProvider.GetServices<IMppMethod>()
      .Single(static mppMethod => mppMethod.Name == LightningChargeOptions.MethodName);

    lightningMppMethod.ShouldBeOfType<LightningInvoiceLimiter>();
  }

  private static LightningInvoiceLimiter Create(
    CountingNwcWallet countingNwcWallet,
    FakeLogger<LightningInvoiceLimiter> fakeLogger,
    int permitLimit,
    int concurrencyLimit,
    bool enabled = true)
  {
    AbuseRateLimitOptions abuseRateLimitOptions = new()
    {
      Enabled = enabled,
      LightningInvoiceLimitOptions = new LightningInvoiceLimitOptions
      {
        PermitLimit = permitLimit,
        WindowSeconds = 60,
        ConcurrencyLimit = concurrencyLimit,
      },
    };
    return new LightningInvoiceLimiter(
      new LightningChargeMethod(countingNwcWallet),
      new HttpContextAccessor(),
      Options.Create(abuseRateLimitOptions),
      fakeLogger);
  }

  private static Task<JsonObject?> IssueAsync(LightningInvoiceLimiter lightningInvoiceLimiter)
  {
    LightningChargeOptions lightningChargeOptions = new()
    {
      NwcConnection = NwcConnection.Parse(NwcConnectionString),
      AmountSats = 100,
    };
    MppChargeRequest mppChargeRequest = new(
      new JsonObject { ["amount"] = "100", ["currency"] = "sat", ["externalId"] = "/api/tip" },
      "100",
      "sat");
    DateTimeOffset issuedAt = DateTimeOffset.UtcNow;
    return lightningInvoiceLimiter.IssueRequestAsync(mppChargeRequest, lightningChargeOptions, issuedAt, issuedAt.AddMinutes(5));
  }
}
