#region Purpose
// Verify the web host selects exactly one scoped lock and shares the caller's Postgres transaction.
#endregion

namespace AdvisoryLockRegistration_;

internal class ConfigurePersistence_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ConfigurePersistence_Given_>();
#if postgres

  public static async Task Connection_Should_Use_The_Scoped_Context()
  {
    await using ServiceProvider serviceProvider = Build("Host=localhost;Database=never-opened;Username=u;Password=p");
    await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
    IServiceProvider scopedServiceProvider = asyncServiceScope.ServiceProvider;
    scopedServiceProvider.GetServices<IAdvisoryLock>().Single().ShouldBeSameAs(scopedServiceProvider.GetRequiredService<PostgresDbContext>());
  }
#endif

  public static async Task No_Connection_Should_Use_A_Local_Lock()
  {
    await using ServiceProvider serviceProvider = Build(null);
    await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
    asyncServiceScope.ServiceProvider.GetServices<IAdvisoryLock>().Single().ShouldBeOfType<InMemoryAdvisoryLock>();
  }

  private static ServiceProvider Build(string? connectionString)
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?> { ["PostgresDbOptions:ConnectionString"] = connectionString })
      .Build();
    ServiceCollection serviceCollection = new();
    serviceCollection.AddLogging();
    serviceCollection.AddSingleton<IHostEnvironment>(
      new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = Environments.Development });
    serviceCollection.AddSingleton(configuration);
    serviceCollection.AddSingleton(System.TimeProvider.System);
    TimeWarp.Architecture.Web.Server.Program.ConfigurePersistence(serviceCollection, configuration);
    return serviceCollection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
  }
}
