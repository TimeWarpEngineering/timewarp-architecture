#region Purpose
// The inbox works without outbound mail. Address verification requires a registered IEmailSender.
// Only a development host may add file intake.
#endregion

namespace TimeWarp.Mail.Inbound;

public sealed class InboundMailModule : IModule
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(configuration);
    serviceCollection.AddScoped(serviceProvider => new PrincipalEmailVerification(
      serviceProvider.GetRequiredService<InboundInbox>().InboxStore,
      serviceProvider.GetRequiredService<IEmailSender>(), TimeProvider.System));
#if postgres
    string? connectionString = configuration["PostgresDbOptions:ConnectionString"] ?? configuration.GetConnectionString("postgres-db");
    if (!string.IsNullOrWhiteSpace(connectionString))
    {
      serviceCollection.AddSingleton(_ => new InboundInbox(new PostgresInboxStore(connectionString)));
      return;
    }
#endif
    serviceCollection.AddSingleton<InboundInbox>();
  }

  public static void AddDevelopmentIntake(IServiceCollection serviceCollection, IHostEnvironment hostEnvironment)
  {
    if (hostEnvironment.IsDevelopment())
    {
      serviceCollection.AddSingleton<DevelopmentEmlIntake>();
    }
  }
}
