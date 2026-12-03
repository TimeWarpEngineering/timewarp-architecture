#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

// Host-free SiteSettingsSeeder coverage (task 219-006 / 225 / 227).
// Run standalone:  dotnet run source/container-apps/web/features/identity/site-settings-seeder-tests.cs

#region Purpose
// Jaribu runfile: seed-once from configuration; Microsoft365 list / AllowBootstrap drift warnings; Development-only reseed.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Identity.SiteSettingsSeederTests
{

  using System;
  using System.Collections.Generic;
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
  internal class SiteSettingsSeeder_Given_
  {
    private static readonly Guid Tenant = Guid.Parse("00000000-0000-0000-0000-000000000001");

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SiteSettingsSeeder_Given_>();

    public static async Task Empty_Store_Should_Seed_From_Configuration()
    {
      InMemorySiteSettingsStore store = new();
      SiteSettingsSeeder seeder = Create(store, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings seeded = await seeder.GetOrSeedAsync();
      seeded.EntraSignInEnabled.ShouldBeTrue();
      seeded.EntraAllowBootstrap.ShouldBeTrue();
      seeded.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
      seeded.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
      seeded.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(Tenant)]);
      seeded.EntraTenantAcceptanceInitialized.ShouldBeTrue();
    }

    public static async Task Organizations_Authority_Should_Seed_An_Empty_Restricted_List()
    {
      InMemorySiteSettingsStore store = new();
      SiteSettingsSeeder seeder = Create(
        store,
        enabled: true,
        allowBootstrap: true,
        tenant: Guid.Empty,
        tenantId: "organizations");
      SiteSettings seeded = await seeder.GetOrSeedAsync();
      seeded.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
      seeded.EntraAcceptedTenants.ShouldBeEmpty();
      seeded.EntraTenantAcceptanceInitialized.ShouldBeTrue();
    }

    public static async Task Uninitialized_Row_Should_Copy_The_Guid_Tenant_And_Keep_The_Prompt()
    {
      InMemorySiteSettingsStore store = new();
      await store.AddAsync(
        SiteSettings.Create(
          entraSignInEnabled: false,
          entraAllowBootstrap: false,
          passkeyPromptMode: PasskeyPromptMode.Required,
          assistantName: "Zawadi",
          entraTenantAcceptanceInitialized: false));
      SiteSettingsSeeder seeder = Create(store, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings after = await seeder.GetOrSeedAsync();
      after.EntraTenantAcceptanceInitialized.ShouldBeTrue();
      after.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
      after.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(Tenant)]);
      after.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      after.AssistantName.ShouldBe("Zawadi");
      after.EntraSignInEnabled.ShouldBeFalse();
    }

    public static async Task Empty_Get_Without_Insert_Should_Still_Allow_Config_Seed()
    {
      InMemorySiteSettingsStore store = new();
      SiteSettings? afterPretendGet = await store.GetAsync();
      afterPretendGet.ShouldBeNull();

      SiteSettingsSeeder seeder = Create(store, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings seeded = await seeder.GetOrSeedAsync();
      seeded.EntraSignInEnabled.ShouldBeTrue();
      seeded.EntraAllowBootstrap.ShouldBeTrue();
    }

    public static async Task Second_Call_Should_Not_Overwrite()
    {
      InMemorySiteSettingsStore store = new();
      SiteSettingsSeeder seeder = Create(store, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings first = await seeder.GetOrSeedAsync();
      first.ReplacePolicy(false, false, PasskeyPromptMode.Required);
      await store.UpdateAsync(first);

      SiteSettings second = await seeder.GetOrSeedAsync();
      second.EntraSignInEnabled.ShouldBeFalse();
      second.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      second.Version.ShouldBe(1);
    }

    public static async Task Enabled_Mismatch_Should_Warn()
    {
      InMemorySiteSettingsStore store = new();
      SiteSettingsSeeder first = Create(store, enabled: true, allowBootstrap: true, Tenant);
      await first.GetOrSeedAsync();

      CapturingLogger logger = new();
      SiteSettingsSeeder drifted = Create(
        store,
        enabled: false,
        allowBootstrap: true,
        Tenant,
        logger: logger);
      await drifted.GetOrSeedAsync();

      logger.Messages.ShouldContain(message =>
        message.Contains("EntraSignInEnabled", StringComparison.Ordinal)
        && message.Contains("/Admin/Authentication", StringComparison.Ordinal)
        && message.Contains("dev entra reseed", StringComparison.Ordinal));
      logger.Levels.ShouldContain(LogLevel.Warning);
    }

    public static async Task Reseed_Flag_In_Development_Should_Overwrite_Policy_Fields()
    {
      InMemorySiteSettingsStore store = new();
      SiteSettingsSeeder first = Create(store, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings seeded = await first.GetOrSeedAsync();
      Guid kept = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
      seeded.ReplacePolicy(false, false, PasskeyPromptMode.Required);
      seeded.ReplaceEntraTenantAcceptance(EntraTenantAcceptanceMode.Any, [EntraAcceptedTenant.IdOnly(kept)]);
      seeded.SetAllowNewPasskeyAccounts(false);
      await store.UpdateAsync(seeded);

      CapturingLogger logger = new();
      SiteSettingsSeeder reseed = Create(
        store,
        enabled: true,
        allowBootstrap: true,
        Tenant,
        reseedSiteSettings: true,
        logger: logger);
      SiteSettings after = await reseed.GetOrSeedAsync(isDevelopment: true);

      after.EntraSignInEnabled.ShouldBeTrue();
      after.EntraAllowBootstrap.ShouldBeTrue();
      after.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      after.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Any);
      after.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(kept)]);
      after.AllowNewPasskeyAccounts.ShouldBeFalse();
      logger.Messages.ShouldContain(message =>
        message.Contains("Overwrote EntraSignInEnabled", StringComparison.Ordinal));
    }

    public static async Task Reseed_Flag_Outside_Development_Should_Not_Overwrite()
    {
      InMemorySiteSettingsStore store = new();
      SiteSettingsSeeder first = Create(store, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings seeded = await first.GetOrSeedAsync();
      seeded.ReplacePolicy(false, false, PasskeyPromptMode.Required);
      await store.UpdateAsync(seeded);

      CapturingLogger logger = new();
      SiteSettingsSeeder reseed = Create(
        store,
        enabled: true,
        allowBootstrap: true,
        Tenant,
        reseedSiteSettings: true,
        logger: logger);
      SiteSettings after = await reseed.GetOrSeedAsync(isDevelopment: false);

      after.EntraSignInEnabled.ShouldBeFalse();
      after.EntraAllowBootstrap.ShouldBeFalse();
      after.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      logger.Messages.ShouldContain(message =>
        message.Contains("honoured only in Development", StringComparison.Ordinal));
    }

    private static SiteSettingsSeeder Create(
      ISiteSettingsStore store,
      bool enabled,
      bool allowBootstrap,
      Guid tenant,
      bool reseedSiteSettings = false,
      ILogger<SiteSettingsSeeder>? logger = null,
      string? tenantId = null)
    {
      IOptions<EntraAuthenticationOptions> options = Options.Create(
        new EntraAuthenticationOptions
        {
          AllowBootstrap = allowBootstrap,
          TenantId = tenantId ?? tenant.ToString("D"),
          ReseedSiteSettings = reseedSiteSettings
        });
      SignInOptions signIn = new()
      {
        Methods = enabled
          ? [SignInMethod.Passkey, SignInMethod.Microsoft365]
          : [SignInMethod.Passkey]
      };
      return new SiteSettingsSeeder(
        store,
        options,
        Options.Create(signIn),
        logger ?? NullLogger<SiteSettingsSeeder>.Instance);
    }

    private sealed class CapturingLogger : ILogger<SiteSettingsSeeder>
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
        Levels.Add(logLevel);
        Messages.Add(formatter(state, exception));
      }
    }
  }
}
