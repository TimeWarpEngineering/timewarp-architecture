#region Purpose
// Select the Resend transport behind MailModule's live sender and expose scoped webhook intake.
#endregion

#region Design
// The typed client inherits the host timeouts and circuit breaker. Service defaults disable
// retries for unsafe methods. Only this adapter can replay a POST with matching bytes and key.
#endregion

namespace TimeWarp.Mail.Resend;

public sealed class ResendOptions
{
  public string? ApiKey { get; set; }
  public string? WebhookSecret { get; set; }
}

public sealed class ResendModule : IModule
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(configuration);
    serviceCollection.Configure<ResendOptions>(configuration.GetSection("Resend"));
    serviceCollection.AddScoped<ResendWebhook>();
    serviceCollection.AddHttpClient<ResendTransport>(httpClient =>
    {
      httpClient.BaseAddress = new Uri("https://api.resend.com/");
      httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("TimeWarp.Mail.Resend/1.0");
    })
      .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
    serviceCollection.AddKeyedScoped<ILiveEmailTransport>("Resend",
      (serviceProvider, _) => serviceProvider.GetRequiredService<ResendTransport>());
  }
}
