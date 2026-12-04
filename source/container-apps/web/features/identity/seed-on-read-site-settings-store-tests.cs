#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: empty read seeds once, emptied store re-seeds, concurrent reads race to one row, 42P01 reads null, isDevelopment reaches reseed.
#endregion

#region Design
// ResettableSiteSettingsStore: Wraps InMemorySiteSettingsStore so a test can empty it (the `dev db
// reset` shape) or make reads fail like an unmigrated Postgres table.
// ConflictOnceUpdateSiteSettingsStore: First UpdateAsync throws ConcurrencyConflictException — the
// reseed losing to a concurrent seeder that already bumped the row — so the seeder's conflict catch
// runs deterministically.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Identity.SeedOnReadSiteSettingsStoreTests
{

  using System;
  using System.Collections.Generic;
  using System.Threading;
  using System.Threading.Tasks;
  using Microsoft.Extensions.Logging;
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using Shouldly;
  using TimeWarp.Architecture.Features.Identity;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Application")]
  internal class SeedOnReadSiteSettingsStore_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SeedOnReadSiteSettingsStore_Given_>();

    public static async Task Empty_Store_Read_Should_Seed_From_Configuration()
    {
      InMemorySiteSettingsStore innerInMemorySiteSettingsStore = new();
      SeedOnReadSiteSettingsStore seedOnReadSiteSettingsStore = Create(innerInMemorySiteSettingsStore, enabled: true, allowBootstrap: true);

      SiteSettings? readSiteSettings = await seedOnReadSiteSettingsStore.GetAsync();

      readSiteSettings.ShouldNotBeNull();
      readSiteSettings.EntraSignInEnabled.ShouldBeTrue();
      readSiteSettings.EntraAllowBootstrap.ShouldBeTrue();
      readSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
      (await innerInMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
    }

    public static async Task Existing_Row_Should_Be_Returned_Unchanged()
    {
      InMemorySiteSettingsStore innerInMemorySiteSettingsStore = new();
      await innerInMemorySiteSettingsStore.AddAsync(SiteSettings.Create(false, false, PasskeyPromptMode.Required));
      SeedOnReadSiteSettingsStore seedOnReadSiteSettingsStore = Create(innerInMemorySiteSettingsStore, enabled: true, allowBootstrap: true);

      SiteSettings? readSiteSettings = await seedOnReadSiteSettingsStore.GetAsync();

      readSiteSettings.ShouldNotBeNull();
      readSiteSettings.EntraSignInEnabled.ShouldBeFalse();
      readSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
    }

    public static async Task Emptied_Store_Should_Reseed_On_Next_Read()
    {
      ResettableSiteSettingsStore innerResettableSiteSettingsStore = new();
      await innerResettableSiteSettingsStore.AddAsync(SiteSettings.Create(false, false, PasskeyPromptMode.Required));
      SeedOnReadSiteSettingsStore seedOnReadSiteSettingsStore = Create(innerResettableSiteSettingsStore, enabled: true, allowBootstrap: false);

      innerResettableSiteSettingsStore.Clear();
      SiteSettings? readSiteSettings = await seedOnReadSiteSettingsStore.GetAsync();

      readSiteSettings.ShouldNotBeNull();
      readSiteSettings.EntraSignInEnabled.ShouldBeTrue();
      readSiteSettings.EntraAllowBootstrap.ShouldBeFalse();
      readSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
      readSiteSettings.Version.ShouldBe(0);
    }

    public static async Task Concurrent_Empty_Reads_Should_Produce_One_Row()
    {
      AddRaceSiteSettingsStore innerAddRaceSiteSettingsStore = new(expectedAdds: 2);
      SeedOnReadSiteSettingsStore firstSeedOnReadSiteSettingsStore = Create(innerAddRaceSiteSettingsStore, enabled: true, allowBootstrap: true);
      SeedOnReadSiteSettingsStore secondSeedOnReadSiteSettingsStore = Create(innerAddRaceSiteSettingsStore, enabled: true, allowBootstrap: true);

      SiteSettings?[] reads = await Task.WhenAll(
        Task.Run(() => firstSeedOnReadSiteSettingsStore.GetAsync()),
        Task.Run(() => secondSeedOnReadSiteSettingsStore.GetAsync()));

      innerAddRaceSiteSettingsStore.AddAttempts.ShouldBe(2);
      innerAddRaceSiteSettingsStore.RejectedAdds.ShouldBe(1);
      reads[0].ShouldNotBeNull();
      reads[1].ShouldNotBeNull();
      reads[0]!.Id.ShouldBe(reads[1]!.Id);
      reads[0]!.Version.ShouldBe(reads[1]!.Version);
      reads[0]!.EntraSignInEnabled.ShouldBeTrue();
      reads[1]!.EntraSignInEnabled.ShouldBeTrue();
    }

    public static async Task Concurrent_Empty_Reads_With_Development_Reseed_Should_Not_Conflict()
    {
      AddRaceSiteSettingsStore innerAddRaceSiteSettingsStore = new(expectedAdds: 2);
      SeedOnReadSiteSettingsStore firstSeedOnReadSiteSettingsStore = Create(
        innerAddRaceSiteSettingsStore, enabled: true, allowBootstrap: true, reseedSiteSettings: true, isDevelopment: true);
      SeedOnReadSiteSettingsStore secondSeedOnReadSiteSettingsStore = Create(
        innerAddRaceSiteSettingsStore, enabled: true, allowBootstrap: true, reseedSiteSettings: true, isDevelopment: true);

      SiteSettings?[] reads = await Task.WhenAll(
        Task.Run(() => firstSeedOnReadSiteSettingsStore.GetAsync()),
        Task.Run(() => secondSeedOnReadSiteSettingsStore.GetAsync()));

      reads[0].ShouldNotBeNull();
      reads[1].ShouldNotBeNull();
      reads[0]!.EntraSignInEnabled.ShouldBeTrue();
      reads[1]!.EntraAllowBootstrap.ShouldBeTrue();
      (await innerAddRaceSiteSettingsStore.GetAsync()).ShouldNotBeNull();
    }

    public static async Task Development_Reseed_Losing_Update_Race_Should_Reget_Instead_Of_Throwing()
    {
      ConflictOnceUpdateSiteSettingsStore innerConflictOnceUpdateSiteSettingsStore = new();
      SeedOnReadSiteSettingsStore seedOnReadSiteSettingsStore = Create(
        innerConflictOnceUpdateSiteSettingsStore, enabled: true, allowBootstrap: true, reseedSiteSettings: true, isDevelopment: true);

      SiteSettings? readSiteSettings = await seedOnReadSiteSettingsStore.GetAsync();

      innerConflictOnceUpdateSiteSettingsStore.Conflicts.ShouldBe(1);
      readSiteSettings.ShouldNotBeNull();
      readSiteSettings.EntraSignInEnabled.ShouldBeTrue();
      readSiteSettings.EntraAllowBootstrap.ShouldBeTrue();
    }

    public static async Task Undefined_Table_Should_Read_Null_And_Warn()
    {
      ResettableSiteSettingsStore innerResettableSiteSettingsStore = new() { ThrowUndefinedTable = true };
      CapturingLogger<SeedOnReadSiteSettingsStore> capturingLogger = new();
      SeedOnReadSiteSettingsStore seedOnReadSiteSettingsStore = Create(innerResettableSiteSettingsStore, enabled: true, allowBootstrap: true, storeLogger: capturingLogger);

      SiteSettings? readSiteSettings = await seedOnReadSiteSettingsStore.GetAsync();

      readSiteSettings.ShouldBeNull();
      capturingLogger.Levels.ShouldContain(LogLevel.Warning);
      capturingLogger.Messages.ShouldContain(message => message.Contains("identity.site_settings", StringComparison.Ordinal));
    }

    public static async Task Other_Failures_Should_Propagate()
    {
      ResettableSiteSettingsStore innerResettableSiteSettingsStore = new() { ThrowOther = true };
      SeedOnReadSiteSettingsStore seedOnReadSiteSettingsStore = Create(innerResettableSiteSettingsStore, enabled: true, allowBootstrap: true);

      await Should.ThrowAsync<InvalidOperationException>(() => seedOnReadSiteSettingsStore.GetAsync());
    }

    public static async Task Development_Reseed_Flag_Should_Reach_Lazy_Seed()
    {
      InMemorySiteSettingsStore innerInMemorySiteSettingsStore = new();
      CapturingLogger<SiteSettingsSeeder> seederCapturingLogger = new();
      SeedOnReadSiteSettingsStore seedOnReadSiteSettingsStore = Create(
        innerInMemorySiteSettingsStore,
        enabled: true,
        allowBootstrap: true,
        reseedSiteSettings: true,
        isDevelopment: true,
        seederLogger: seederCapturingLogger);

      SiteSettings? readSiteSettings = await seedOnReadSiteSettingsStore.GetAsync();

      readSiteSettings.ShouldNotBeNull();
      readSiteSettings.Version.ShouldBe(1);
      seederCapturingLogger.Messages.ShouldContain(message => message.Contains("Overwrote EntraSignInEnabled", StringComparison.Ordinal));
    }

    public static async Task Non_Development_Reseed_Flag_Should_Be_Ignored_On_Lazy_Seed()
    {
      InMemorySiteSettingsStore innerInMemorySiteSettingsStore = new();
      CapturingLogger<SiteSettingsSeeder> seederCapturingLogger = new();
      SeedOnReadSiteSettingsStore seedOnReadSiteSettingsStore = Create(
        innerInMemorySiteSettingsStore,
        enabled: true,
        allowBootstrap: true,
        reseedSiteSettings: true,
        isDevelopment: false,
        seederLogger: seederCapturingLogger);

      SiteSettings? readSiteSettings = await seedOnReadSiteSettingsStore.GetAsync();

      readSiteSettings.ShouldNotBeNull();
      readSiteSettings.Version.ShouldBe(0);
      seederCapturingLogger.Messages.ShouldContain(message => message.Contains("honoured only in Development", StringComparison.Ordinal));
    }

    public static async Task Update_Should_Pass_Through_To_Inner()
    {
      InMemorySiteSettingsStore innerInMemorySiteSettingsStore = new();
      SeedOnReadSiteSettingsStore seedOnReadSiteSettingsStore = Create(innerInMemorySiteSettingsStore, enabled: false, allowBootstrap: false);
      SiteSettings seededSiteSettings = (await seedOnReadSiteSettingsStore.GetAsync())!;

      seededSiteSettings.ReplacePolicy(true, true, PasskeyPromptMode.Required);
      await seedOnReadSiteSettingsStore.UpdateAsync(seededSiteSettings);

      SiteSettings? storedSiteSettings = await innerInMemorySiteSettingsStore.GetAsync();
      storedSiteSettings.ShouldNotBeNull();
      storedSiteSettings.EntraSignInEnabled.ShouldBeTrue();
      storedSiteSettings.Version.ShouldBe(1);
    }

    private static SeedOnReadSiteSettingsStore Create(
      ISiteSettingsStore innerSiteSettingsStore,
      bool enabled,
      bool allowBootstrap,
      bool reseedSiteSettings = false,
      bool isDevelopment = false,
      ILogger<SiteSettingsSeeder>? seederLogger = null,
      ILogger<SeedOnReadSiteSettingsStore>? storeLogger = null)
    {
      IOptions<EntraAuthenticationOptions> options = Options.Create(
        new EntraAuthenticationOptions
        {
          AllowBootstrap = allowBootstrap,
          ReseedSiteSettings = reseedSiteSettings
        });
      SignInOptions signInOptions = new()
      {
        Methods = enabled
          ? [SignInMethod.Passkey, SignInMethod.Microsoft365]
          : [SignInMethod.Passkey]
      };
      SiteSettingsSeeder siteSettingsSeeder = new(
        innerSiteSettingsStore,
        options,
        Options.Create(signInOptions),
        seederLogger ?? NullLogger<SiteSettingsSeeder>.Instance);
      return new SeedOnReadSiteSettingsStore(
        innerSiteSettingsStore,
        siteSettingsSeeder,
        isDevelopment,
        storeLogger ?? NullLogger<SeedOnReadSiteSettingsStore>.Instance);
    }
  }

  internal sealed class ResettableSiteSettingsStore : ISiteSettingsStore
  {
    private InMemorySiteSettingsStore CurrentInMemorySiteSettingsStore = new();

    public bool ThrowUndefinedTable { get; set; }
    public bool ThrowOther { get; set; }

    public void Clear() => CurrentInMemorySiteSettingsStore = new InMemorySiteSettingsStore();

    public Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default)
    {
      if (ThrowUndefinedTable)
      {
        throw new InvalidOperationException(
          "Npgsql.PostgresException: 42P01: relation \"identity.site_settings\" does not exist");
      }

      if (ThrowOther)
      {
        throw new InvalidOperationException("Connection refused.");
      }

      return CurrentInMemorySiteSettingsStore.GetAsync(cancellationToken);
    }

    public Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
      CurrentInMemorySiteSettingsStore.AddAsync(siteSettings, cancellationToken);

    public Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
      CurrentInMemorySiteSettingsStore.UpdateAsync(siteSettings, cancellationToken);
  }

  internal sealed class AddRaceSiteSettingsStore : ISiteSettingsStore
  {
    private readonly InMemorySiteSettingsStore InnerInMemorySiteSettingsStore = new();
    private readonly int ExpectedAdds;
    private readonly TaskCompletionSource AllArrivedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int Attempts;
    private int Rejected;

    public AddRaceSiteSettingsStore(int expectedAdds)
    {
      ExpectedAdds = expectedAdds;
    }

    public int AddAttempts => Volatile.Read(ref Attempts);
    public int RejectedAdds => Volatile.Read(ref Rejected);

    public Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default) =>
      InnerInMemorySiteSettingsStore.GetAsync(cancellationToken);

    public async Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default)
    {
      if (Interlocked.Increment(ref Attempts) >= ExpectedAdds)
      {
        AllArrivedTaskCompletionSource.TrySetResult();
      }

      await AllArrivedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
      try
      {
        await InnerInMemorySiteSettingsStore.AddAsync(siteSettings, cancellationToken);
      }
      catch (InvalidOperationException)
      {
        Interlocked.Increment(ref Rejected);
        throw;
      }
    }

    public Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
      InnerInMemorySiteSettingsStore.UpdateAsync(siteSettings, cancellationToken);
  }

  internal sealed class ConflictOnceUpdateSiteSettingsStore : ISiteSettingsStore
  {
    private readonly InMemorySiteSettingsStore InnerInMemorySiteSettingsStore = new();

    public int Conflicts { get; private set; }

    public Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default) =>
      InnerInMemorySiteSettingsStore.GetAsync(cancellationToken);

    public Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
      InnerInMemorySiteSettingsStore.AddAsync(siteSettings, cancellationToken);

    public Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default)
    {
      if (Conflicts == 0)
      {
        Conflicts++;
        throw new ConcurrencyConflictException(
          typeof(SiteSettings), siteSettings.Id.ToString(), siteSettings.Version, siteSettings.Version + 1);
      }

      return InnerInMemorySiteSettingsStore.UpdateAsync(siteSettings, cancellationToken);
    }
  }

  internal sealed class CapturingLogger<T> : ILogger<T>
  {
    public List<string> Messages { get; } = [];
    public List<LogLevel> Levels { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
      LogLevel logLevel,
      EventId eventId,
      TState state,
      Exception? exception,
      Func<TState, Exception?, string> formatter)
    {
      lock (Messages)
      {
        Levels.Add(logLevel);
        Messages.Add(formatter(state, exception));
      }
    }
  }
}
