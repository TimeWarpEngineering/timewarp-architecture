#region Purpose
// Register signed intake and independently drain committed Resend jobs on startup and on a timer.
#endregion

#region Design
// Hosts register InboundMailModule with PostgreSQL and issue replies through InboundInbox.IssueReply.
// Confirm sender addresses through PrincipalEmailVerification before expecting attribution.
// Hosts supply IResendInboxHandler to authorize named actions
// and apply effects idempotently. ProviderId must stay stable across restarts.
#endregion

namespace TimeWarp.Mail.Inbound.Resend;

public sealed class ResendInboundOptions
{
  public string ProviderId { get; set; } = "resend";
  public string? ApiKey { get; set; }
  public string? WebhookSecret { get; set; }
}

public sealed class ResendInboundModule : IModule
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(configuration);
    serviceCollection.Configure<ResendInboundOptions>(configuration.GetSection("ResendInbound"));
    serviceCollection.AddScoped<ResendInboundWebhook>();
    serviceCollection.AddHttpClient<ResendReceiver>(httpClient =>
    {
      httpClient.BaseAddress = new Uri("https://api.resend.com/");
      httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("TimeWarp.Mail.Inbound.Resend/1.0");
    }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
    serviceCollection.AddHostedService<ResendWorker>();
  }
}

internal sealed partial class ResendWorker(IServiceScopeFactory serviceScopeFactory, ILogger<ResendWorker> logger) : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    using PeriodicTimer periodicTimer = new(TimeSpan.FromSeconds(30));
    do
    {
      AsyncServiceScope asyncServiceScope = serviceScopeFactory.CreateAsyncScope();
      await using System.Runtime.CompilerServices.ConfiguredAsyncDisposable configuredAsyncDisposable = asyncServiceScope.ConfigureAwait(false);
      ResendReceiver resendReceiver = asyncServiceScope.ServiceProvider.GetRequiredService<ResendReceiver>();
      try
      {
        await resendReceiver.ReplayAsync(stoppingToken).ConfigureAwait(false);
      }
      catch (Exception exception) when (exception is AggregateException or System.Data.Common.DbException or TimeoutException)
      {
        RetryPending(logger, exception.GetType().Name);
      }
    }
    while (await periodicTimer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
  }

  [LoggerMessage(Level = LogLevel.Warning, Message = "Resend inbox replay failed ({Failure}). Pending work will retry.")]
  private static partial void RetryPending(ILogger logger, string failure);
}
