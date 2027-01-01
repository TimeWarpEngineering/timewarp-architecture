#region Purpose
// Verify the mail startup gate after PostgreSQL has selected both stores and the protection ring.
#endregion

namespace MailRegistration_;

internal class MailRegistration_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MailRegistration_Given_>();

  public static async Task Postgres_Should_Enable_Unrestricted_Delivery()
  {
    await using ServiceProvider serviceProvider = Build("Host=localhost;Database=never-opened;Username=u;Password=p");
    await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
    IServiceProvider scopedServiceProvider = asyncServiceScope.ServiceProvider;
    scopedServiceProvider.GetRequiredService<IEmailSuppressionStore>().IsDurable.ShouldBeTrue();
    scopedServiceProvider.GetRequiredService<IEmailOptOutStore>().IsDurable.ShouldBeTrue();
    scopedServiceProvider.GetRequiredService<IUnsubscribeEndpoint>().HasDurableKeyRing.ShouldBeTrue();
    MailEndpoints.Validate(serviceProvider);
  }

  public static async Task No_Connection_Should_Refuse_Unrestricted_Delivery()
  {
    await using ServiceProvider serviceProvider = Build(null);
    serviceProvider.GetRequiredService<IEmailSuppressionStore>().ShouldBeOfType<InMemoryEmailSuppressionStore>();
    serviceProvider.GetRequiredService<IEmailOptOutStore>().ShouldBeOfType<InMemoryEmailOptOutStore>();
    serviceProvider.GetRequiredService<IUnsubscribeEndpoint>().HasDurableKeyRing.ShouldBeFalse();
    Should.Throw<InvalidOperationException>(() => MailEndpoints.Validate(serviceProvider)).Message.ShouldContain("Unrestricted");
  }

  private static ServiceProvider Build(string? postgres)
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?> { ["PostgresDbOptions:ConnectionString"] = postgres, ["Mail:Delivery"] = "Unrestricted" })
      .Build();
    ServiceCollection serviceCollection = new();
    serviceCollection.AddLogging();
    serviceCollection.AddSingleton<IHostEnvironment>(
      new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = Environments.Development });
    serviceCollection.AddSingleton(configuration);
    serviceCollection.AddSingleton(System.TimeProvider.System);
    serviceCollection.AddDataProtection();
    MailModule.ConfigureServices(serviceCollection, configuration);
    serviceCollection.AddSingleton<IUnsubscribeEndpoint, UnsubscribeEndpoint>();
    PostgresDbModule.ConfigureServices(serviceCollection, configuration);
    return serviceCollection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
  }
}
