#region Purpose
// Registers the configured mail sender and in-memory stores.
#endregion

#region Design
// Outbound sender selection only. This module does not register an inbound adapter.
// Mail:Sender selects the sender. "Development" (set in appsettings.Development.json) registers
// DevelopmentEmailSender; any other value or no value registers UnconfiguredEmailSender, which
// throws so a deployed app without a real provider reports EmailCopySent=false instead of claiming
// a delivery that never happened. A provider package replaces IEmailSender after this method
// returns. This method does not name a vendor. Tests that need a fake construct IEmailSender
// themselves and do not boot this module.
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
      serviceCollection.AddSingleton<IEmailSender, UnconfiguredEmailSender>();
    }
  }
}
