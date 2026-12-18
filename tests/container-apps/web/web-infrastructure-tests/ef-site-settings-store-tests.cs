#region Purpose
// EF ISiteSettingsStore get/update/concurrency against ephemeral Postgres.
#endregion

namespace SiteSettingsStore_.Ef;

file sealed class EfSiteSettingsStoreFactory
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_site_settings_store_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  public static bool IsAvailable
  {
    get
    {
      PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
      if (postgresTestAvailability.AdminConnectionString is not null)
      {
        return true;
      }

      if (PostgresTestAvailability.IsCiEnvironment())
      {
        throw new InvalidOperationException(
          "EfSiteSettingsStore tests require a connection string or Docker under CI. " +
          (postgresTestAvailability.SkipReason ?? "no connection"));
      }

      Console.WriteLine($"[SKIP] SiteSettingsStore_.Ef: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return false;
    }
  }

  public static ISiteSettingsStore CreateStore()
  {
    PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
    if (postgresTestAvailability.AdminConnectionString is null)
    {
      throw new InvalidOperationException(
        postgresTestAvailability.SkipReason ?? "Postgres is not available for EfSiteSettingsStore tests.");
    }

    string databaseName = "ef_settings_" + Guid.NewGuid().ToString("N");
    CreateDatabase(postgresTestAvailability.AdminConnectionString, databaseName);
    string connectionString = new NpgsqlConnectionStringBuilder(postgresTestAvailability.AdminConnectionString)
    {
      Database = databaseName
    }.ConnectionString;

    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .Options;
    PostgresDbContext postgresDbContext = new(dbContextOptions);
    postgresDbContext.Database.Migrate();
    return new EfSiteSettingsStore(postgresDbContext);
  }

  private static void CreateDatabase(string adminConnectionString, string databaseName)
  {
    if (databaseName.Length != 44
        || !databaseName.StartsWith("ef_settings_", StringComparison.Ordinal)
        || !databaseName.AsSpan(12).ToString().All(static c => char.IsAsciiHexDigitLower(c)))
    {
      throw new ArgumentException("Database name must be the CreateStore-minted form.", nameof(databaseName));
    }

    using NpgsqlConnection npgsqlConnection = new(adminConnectionString);
    npgsqlConnection.Open();
    using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
#pragma warning disable CA2100
    npgsqlCommand.CommandText = $"CREATE DATABASE \"{databaseName}\"";
#pragma warning restore CA2100
    npgsqlCommand.ExecuteNonQuery();
  }
}

internal class Round_Trip
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Round_Trip>();

  public static async Task Add_get_update_concurrency()
  {
    if (!EfSiteSettingsStoreFactory.IsAvailable)
    {
      return;
    }

    ISiteSettingsStore siteSettingsStore = EfSiteSettingsStoreFactory.CreateStore();
    await siteSettingsStore.AddAsync(
      SiteSettings.Create(true, true, PasskeyPromptMode.Soft));

    SiteSettings? foundSiteSettings = await siteSettingsStore.GetAsync();
    foundSiteSettings.ShouldNotBeNull();
    foundSiteSettings!.EntraSignInEnabled.ShouldBeTrue();
    foundSiteSettings.Version.ShouldBe(0);

    SiteSettings? siteSettings = await siteSettingsStore.GetAsync();
    SiteSettings? bSiteSettings = await siteSettingsStore.GetAsync();
    Guid accepted = Guid.Parse("00000000-0000-0000-0000-000000000001");
    siteSettings!.ReplacePolicy(false, false, PasskeyPromptMode.Required);
    siteSettings.ReplaceEntraTenantAcceptance(EntraTenantAcceptanceMode.Any, [EntraAcceptedTenant.IdOnly(accepted)]);
    await siteSettingsStore.UpdateAsync(siteSettings);
    SiteSettings? afterSiteSettings = await siteSettingsStore.GetAsync();
    afterSiteSettings!.Version.ShouldBe(EntityVersion.Next(0));
    afterSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
    afterSiteSettings.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Any);
    afterSiteSettings.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(accepted)]);
    afterSiteSettings.AcceptsEntraTenant(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"), homeTenantId: null).ShouldBeTrue();

    bSiteSettings!.ReplacePolicy(true, true, PasskeyPromptMode.Soft);
    await Should.ThrowAsync<ConcurrencyConflictException>(() => siteSettingsStore.UpdateAsync(bSiteSettings));
  }

  public static async Task Add_administrators_only_passkey_audience_reads_back()
  {
    if (!EfSiteSettingsStoreFactory.IsAvailable)
    {
      return;
    }

    ISiteSettingsStore siteSettingsStore = EfSiteSettingsStoreFactory.CreateStore();
    await siteSettingsStore.AddAsync(SiteSettings.Create(passkeyAudience: PasskeyAudience.AdministratorsOnly));

    SiteSettings? foundSiteSettings = await siteSettingsStore.GetAsync();
    foundSiteSettings.ShouldNotBeNull();
    foundSiteSettings!.PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
  }

  public static async Task Answer_scope_defaults_and_updates_read_back()
  {
    if (!EfSiteSettingsStoreFactory.IsAvailable)
    {
      return;
    }

    ISiteSettingsStore siteSettingsStore = EfSiteSettingsStoreFactory.CreateStore();
    await siteSettingsStore.AddAsync(SiteSettings.Create());

    SiteSettings? foundSiteSettings = await siteSettingsStore.GetAsync();
    foundSiteSettings.ShouldNotBeNull();
    foundSiteSettings!.AssistantScopeMode.ShouldBe(AssistantScopeMode.InstructionsOnly);
    foundSiteSettings.ScopeInstructions.ShouldBe("");

    foundSiteSettings.SetScopeMode(AssistantScopeMode.Off);
    foundSiteSettings.SetScopeInstructions(new string('a', ScopeInstructionsRules.MaxLength));
    await siteSettingsStore.UpdateAsync(foundSiteSettings);
    SiteSettings? afterSiteSettings = await siteSettingsStore.GetAsync();
    afterSiteSettings!.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
    afterSiteSettings.ScopeInstructions.Length.ShouldBe(ScopeInstructionsRules.MaxLength);
  }

  public static async Task Assistant_enabled_defaults_on_and_a_false_insert_and_update_read_back()
  {
    if (!EfSiteSettingsStoreFactory.IsAvailable)
    {
      return;
    }

    ISiteSettingsStore siteSettingsStore = EfSiteSettingsStoreFactory.CreateStore();
    await siteSettingsStore.AddAsync(SiteSettings.Create(assistantEnabled: false));

    SiteSettings? foundSiteSettings = await siteSettingsStore.GetAsync();
    foundSiteSettings.ShouldNotBeNull();
    foundSiteSettings!.AssistantEnabled.ShouldBeFalse();

    foundSiteSettings.SetAssistantEnabled(true);
    await siteSettingsStore.UpdateAsync(foundSiteSettings);
    SiteSettings? afterSiteSettings = await siteSettingsStore.GetAsync();
    afterSiteSettings!.AssistantEnabled.ShouldBeTrue();
  }
}
