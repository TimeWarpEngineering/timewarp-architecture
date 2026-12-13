#region Purpose
// Proves payment-state store selection: a Postgres connection gives the scoped EF credit ledger and consume-once store, none keeps the in-memory singletons.
#endregion

#region Design
// Task 608. Runs PostgresDbModule, then WebServerPaymentServices, in Program's order against
// in-memory configuration, and resolves from a scope with scope validation on (as Development
// does), so a singleton that captured a scoped EF store would throw here. Nothing connects:
// PostgresDbContext is only constructed. Host-free, no HostGraph. Template-excluded when postgres
// is off, because PostgresDbModule and the EF stores are.
#endregion

namespace PaymentStateRegistration_;

internal class Selection_Given_
{
  private const string PostgresConnection = "Host=localhost;Database=never-opened;Username=u;Password=p";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Selection_Given_>();

  public static async Task Postgres_Should_Register_The_Ef_Stores()
  {
    await using ServiceProvider serviceProvider = Build(PostgresConnection);
    await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
    asyncServiceScope.ServiceProvider.GetRequiredService<ICreditLedger>().ShouldBeOfType<EfCreditLedger>();
    asyncServiceScope.ServiceProvider.GetRequiredService<IPaymentReferenceStore>().ShouldBeOfType<EfPaymentReferenceStore>();
    asyncServiceScope.ServiceProvider.GetRequiredService<MppRail>().ShouldNotBeNull();
    asyncServiceScope.ServiceProvider.GetRequiredService<PaymentGate>().ShouldNotBeNull();
  }

  public static async Task No_Connection_Should_Keep_The_In_Memory_Stores()
  {
    await using ServiceProvider serviceProvider = Build(postgres: null);
    await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
    asyncServiceScope.ServiceProvider.GetRequiredService<ICreditLedger>().ShouldBeOfType<InMemoryCreditLedger>();
    asyncServiceScope.ServiceProvider.GetRequiredService<IPaymentReferenceStore>().ShouldBeOfType<InMemoryPaymentReferenceStore>();
    serviceProvider.GetRequiredService<ICreditLedger>().ShouldBeSameAs(asyncServiceScope.ServiceProvider.GetRequiredService<ICreditLedger>());
    asyncServiceScope.ServiceProvider.GetRequiredService<PaymentGate>().ShouldNotBeNull();
  }

  private static ServiceProvider Build(string? postgres)
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?> { ["PostgresDbOptions:ConnectionString"] = postgres })
      .Build();
    ServiceCollection serviceCollection = new();
    serviceCollection.AddLogging();
    serviceCollection.AddSingleton<IHostEnvironment>(
      new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = Environments.Development });
    serviceCollection.AddSingleton(configuration);
    serviceCollection.AddSingleton(System.TimeProvider.System);
    PostgresDbModule.ConfigureServices(serviceCollection, configuration);
    TimeWarp.Architecture.Web.Server.WebServerPaymentServices.ConfigureServices(serviceCollection, configuration);
    return serviceCollection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
  }
}
