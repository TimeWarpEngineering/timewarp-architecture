#region Purpose
// Registers the configured mail sender and in-memory stores.
#endregion

#region Design
// Outbound sender selection only. This module does not register an inbound adapter.
// Mail:Sender selects the sender. "Development" (set in appsettings.Development.json) registers
// DevelopmentEmailSender. Other ids select keyed ILiveEmailTransport registrations behind
// LiveEmailSender. An absent adapter preserves the unconfigured sender.
#endregion

namespace TimeWarp.Mail;

public sealed class MailModule : IModule
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(configuration);
    IConfigurationSection configurationSection = configuration.GetSection(MailOptions.SectionName);
    serviceCollection.Configure<MailOptions>(configurationSection);
    serviceCollection.AddSingleton<IEmailSuppressionStore, InMemoryEmailSuppressionStore>();
    serviceCollection.AddSingleton<IEmailOptOutStore, InMemoryEmailOptOutStore>();
    if (string.Equals(configurationSection[nameof(MailOptions.Sender)], MailOptions.DevelopmentSender, StringComparison.Ordinal))
    {
      serviceCollection.AddSingleton<IEmailSender, DevelopmentEmailSender>();
    }
    else
    {
      serviceCollection.AddSingleton<FeedbackMailLimit>();
      serviceCollection.AddScoped<IEmailSender>(serviceProvider =>
      {
        MailOptions mailOptions = serviceProvider.GetRequiredService<IOptions<MailOptions>>().Value;
        if (string.IsNullOrWhiteSpace(mailOptions.Sender) ||
            serviceProvider.GetKeyedService<ILiveEmailTransport>(mailOptions.Sender) is not { } liveEmailTransport)
        {
          return new UnconfiguredEmailSender();
        }

        return new LiveEmailSender(liveEmailTransport, mailOptions,
          serviceProvider.GetRequiredService<IEmailSuppressionStore>(),
          serviceProvider.GetRequiredService<IEmailOptOutStore>(),
          serviceProvider.GetRequiredService<IUnsubscribeEndpoint>(),
          serviceProvider.GetRequiredService<FeedbackMailLimit>());
      });
    }
  }
}
