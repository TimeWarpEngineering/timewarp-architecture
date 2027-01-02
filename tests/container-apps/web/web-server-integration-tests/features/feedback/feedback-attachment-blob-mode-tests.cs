#region Purpose
// Proves feedback attachment byte-store selection: explicit providers, conflicts and durable fallback.
#endregion

#region Design
// Runs the two modules in Program's order (FeedbackModule, then PostgresDbModule)
// against in-memory configuration and resolves IBlobStore from a scope.
// With neither connection string the port is
// UnavailableFeedbackStorage, which keeps nothing. Nothing connects: PostgresDbContext and BlobContainerClient are only
// constructed. Host-free — no HostGraph. Template-excluded when postgres is off, because
// PostgresDbModule and PostgresBlobStore are.
#endregion

namespace FeedbackAttachmentBlobMode_;

[TestTag("Feedback")]
internal class Selection_Given_
{
  private const string PostgresConnection = "Host=localhost;Database=never-opened;Username=u;Password=p";
  private const string AzureConnection = "UseDevelopmentStorage=true";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Selection_Given_>();

  public static Task NothingConfigured_Should_UseUnavailableStorage()
  {
    Resolve(postgres: null, azure: null).ShouldBeOfType<UnavailableFeedbackStorage>();
    return Task.CompletedTask;
  }

  public static Task PostgresOnly_Should_RegisterTheRowStores()
  {
    IConfiguration configuration = Configuration(PostgresConnection, azure: null);
    ServiceCollection serviceCollection = new();
    FeedbackModule.ConfigureServices(serviceCollection, configuration);
    PostgresDbModule.ConfigureServices(serviceCollection, configuration);

    serviceCollection.Count(serviceDescriptor => serviceDescriptor.ServiceType == typeof(IFeedbackStore)).ShouldBe(1);
    serviceCollection.Count(serviceDescriptor => serviceDescriptor.ServiceType == typeof(IFeedbackAttachmentStore)).ShouldBe(1);
    serviceCollection.Count(serviceDescriptor => serviceDescriptor.ServiceType == typeof(IBlobStore)).ShouldBe(1);
    return Task.CompletedTask;
  }

  public static Task PostgresOnly_Should_UsePostgres()
  {
    Resolve(PostgresConnection, azure: null).ShouldBeOfType<PostgresBlobStore>();
    return Task.CompletedTask;
  }

  public static Task AzureAndPostgres_Should_UseAzure()
  {
    Resolve(PostgresConnection, AzureConnection).ShouldBeOfType<AzureBlobStore>();
    return Task.CompletedTask;
  }

  public static Task AzureOnly_Should_UseAzure()
  {
    Resolve(postgres: null, AzureConnection).ShouldBeOfType<AzureBlobStore>();
    return Task.CompletedTask;
  }

  public static Task Configuration_Should_RequireOneCompatibleProvider()
  {
    Resolve(null, null, provider: "Memory").ShouldBeOfType<MemoryBlobStore>();
    Resolve(PostgresConnection, null, root: Path.GetTempPath()).ShouldBeOfType<FileBlobStore>();
    Resolve(PostgresConnection, null, connection: AzureConnection).ShouldBeOfType<AzureBlobStore>();
    Should.Throw<InvalidOperationException>(() => Resolve(PostgresConnection, null, provider: "Memory"));
    Should.Throw<InvalidOperationException>(() => Resolve(null, AzureConnection, root: Path.GetTempPath()));
    Should.Throw<InvalidOperationException>(() => Resolve(null, null, root: Path.GetTempPath(), provider: "Memory"));
    return Task.CompletedTask;
  }

  private static IBlobStore Resolve(string? postgres, string? azure, string? root = null, string? provider = null, string? connection = null)
  {
    IConfiguration configuration = Configuration(postgres, azure);
    configuration["BlobStore:Root"] = root;
    configuration["BlobStore:Provider"] = provider;
    configuration["BlobStore:ConnectionString"] = connection;
    ServiceCollection serviceCollection = new();
    serviceCollection.AddLogging();
    FeedbackModule.ConfigureServices(serviceCollection, configuration);
    PostgresDbModule.ConfigureServices(serviceCollection, configuration);

    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    serviceScope.ServiceProvider.GetService<IBlobStore>().ShouldBeNull();
    return serviceScope.ServiceProvider.GetRequiredKeyedService<IBlobStore>(FeedbackAttachmentContent.Slice);
  }

  private static IConfiguration Configuration(string? postgres, string? azure) =>
    new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["PostgresDbOptions:ConnectionString"] = postgres,
        ["FeedbackAttachments:ConnectionString"] = azure,
      })
      .Build();
}
