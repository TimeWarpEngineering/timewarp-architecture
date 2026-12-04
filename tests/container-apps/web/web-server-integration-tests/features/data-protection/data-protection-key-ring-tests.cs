#region Purpose
// Records that two file-system key rings cannot unprotect each other's payload, and that two web-server processes on one Postgres database can.
#endregion

#region Design
// The file-system case is the cold-start failure: a new container directory has none of the
// previous process's keys, so an auth-cookie stand-in fails to unprotect. Both providers use
// DataProtectionDefaults.ApplicationName, so the failure is the missing key, not a different
// discriminator. The Postgres case migrates a fresh database, protects on one host, disposes
// that host, and unprotects on a second host. Template-excluded when postgres is off.
// Postgres comes from PostgresTestAvailability (env connection string or Testcontainers).
#endregion

namespace DataProtectionKeyRing_;

[TestTag("DataProtection")]
internal class KeyRing_Given_
{
  private const string Purpose = "TimeWarp.Architecture.DataProtection.Restart";
  private const string Payload = "auth-cookie-stand-in";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<KeyRing_Given_>();

  public static Task Separate_Key_Directories_Should_Fail_Unprotect()
  {
    DirectoryInfo firstDirectoryInfo = Directory.CreateTempSubdirectory("dp-a-");
    DirectoryInfo secondDirectoryInfo = Directory.CreateTempSubdirectory("dp-b-");
    try
    {
      string protectedPayload = ProtectToDirectory(firstDirectoryInfo, Payload);
      Should.Throw<CryptographicException>(() => UnprotectFromDirectory(secondDirectoryInfo, protectedPayload));
    }
    finally
    {
      firstDirectoryInfo.Delete(recursive: true);
      secondDirectoryInfo.Delete(recursive: true);
    }

    return Task.CompletedTask;
  }

  public static async Task Second_Web_Server_Should_Unprotect_What_The_First_Protected()
  {
    PostgresTestAvailability postgresTestAvailability = await PostgresTestAvailability.ResolveAsync("timewarp_data_protection_key_ring_tests");
    if (postgresTestAvailability.AdminConnectionString is not { } adminConnectionString)
    {
      if (PostgresTestAvailability.IsCiEnvironment())
      {
        throw new InvalidOperationException("Data protection key-ring regression requires Postgres under CI. " + postgresTestAvailability.SkipReason);
      }

      Console.WriteLine($"[SKIP] DataProtectionKeyRing_: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return;
    }

    string connectionString = await CreateDatabaseAsync(adminConnectionString);
    await using (PostgresDbContext postgresDbContext = CreateContext(connectionString))
    {
      await postgresDbContext.Database.MigrateAsync();
    }

    Dictionary<string, string?> configuration = new(WebTestServerApplication.HttpsServiceEndpoints)
    {
      ["PostgresDbOptions:ConnectionString"] = connectionString,
    };

    string protectedPayload;
    await using (HostGraph firstHostGraph = await HostGraphFactory.CreateWebAsync(serviceEndpoints: configuration))
    {
      protectedPayload = Protect(firstHostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider, Payload);
    }

    await using HostGraph secondHostGraph = await HostGraphFactory.CreateWebAsync(serviceEndpoints: configuration);
    string plain = Unprotect(secondHostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider, protectedPayload);
    plain.ShouldBe(Payload);

    IOptions<DataProtectionOptions> options = secondHostGraph.WebTestServerApplication.WebApplicationHost.ServiceProvider
      .GetRequiredService<IOptions<DataProtectionOptions>>();
    options.Value.ApplicationDiscriminator.ShouldBe(DataProtectionDefaults.ApplicationName);

    await using AsyncServiceScope asyncServiceScope = secondHostGraph.WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    PostgresDbContext keysPostgresDbContext = asyncServiceScope.ServiceProvider.GetRequiredService<PostgresDbContext>();
    int count = await keysPostgresDbContext.DataProtectionKeys.CountAsync();
    count.ShouldBeGreaterThan(0);
  }

  private static string ProtectToDirectory(DirectoryInfo directoryInfo, string payload)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddDataProtection().PersistKeysToFileSystem(directoryInfo).SetApplicationName(DataProtectionDefaults.ApplicationName);
    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    return serviceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector(Purpose).Protect(payload);
  }

  private static string UnprotectFromDirectory(DirectoryInfo directoryInfo, string protectedPayload)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddDataProtection().PersistKeysToFileSystem(directoryInfo).SetApplicationName(DataProtectionDefaults.ApplicationName);
    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    return serviceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector(Purpose).Unprotect(protectedPayload);
  }

  private static string Protect(IServiceProvider serviceProvider, string payload) =>
    serviceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector(Purpose).Protect(payload);

  private static string Unprotect(IServiceProvider serviceProvider, string protectedPayload) =>
    serviceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector(Purpose).Unprotect(protectedPayload);

  private static async Task<string> CreateDatabaseAsync(string adminConnectionString)
  {
    string databaseName = "dp_" + Guid.NewGuid().ToString("N");
    await using NpgsqlConnection npgsqlConnection = new(adminConnectionString);
    await npgsqlConnection.OpenAsync();
    await using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
#pragma warning disable CA2100 // databaseName is minted above from a Guid, never caller input.
    npgsqlCommand.CommandText = $"CREATE DATABASE \"{databaseName}\"";
#pragma warning restore CA2100
    await npgsqlCommand.ExecuteNonQueryAsync();
    return new NpgsqlConnectionStringBuilder(adminConnectionString) { Database = databaseName }.ConnectionString;
  }

  private static PostgresDbContext CreateContext(string connectionString) =>
    new(new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql(connectionString).Options);
}
