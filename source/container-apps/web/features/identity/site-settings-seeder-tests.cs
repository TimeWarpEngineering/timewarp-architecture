#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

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
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettingsSeeder siteSettingsSeeder = Create(inMemorySiteSettingsStore, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings seededSiteSettings = await siteSettingsSeeder.GetOrSeedAsync();
      seededSiteSettings.EntraSignInEnabled.ShouldBeTrue();
      seededSiteSettings.EntraAllowBootstrap.ShouldBeTrue();
      seededSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
      seededSiteSettings.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
      seededSiteSettings.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(Tenant)]);
      seededSiteSettings.EntraTenantAcceptanceInitialized.ShouldBeTrue();
    }

    public static async Task Organizations_Authority_Should_Seed_An_Empty_Restricted_List()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettingsSeeder siteSettingsSeeder = Create(
        inMemorySiteSettingsStore,
        enabled: true,
        allowBootstrap: true,
        tenant: Guid.Empty,
        tenantId: "organizations");
      SiteSettings seededSiteSettings = await siteSettingsSeeder.GetOrSeedAsync();
      seededSiteSettings.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
      seededSiteSettings.EntraAcceptedTenants.ShouldBeEmpty();
      seededSiteSettings.EntraTenantAcceptanceInitialized.ShouldBeTrue();
    }

    public static async Task Uninitialized_Row_Should_Copy_The_Guid_Tenant_And_Keep_The_Prompt()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(
        SiteSettings.Create(
          entraSignInEnabled: false,
          entraAllowBootstrap: false,
          passkeyPromptMode: PasskeyPromptMode.Required,
          assistantName: "Zawadi",
          entraTenantAcceptanceInitialized: false));
      SiteSettingsSeeder siteSettingsSeeder = Create(inMemorySiteSettingsStore, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings afterSiteSettings = await siteSettingsSeeder.GetOrSeedAsync();
      afterSiteSettings.EntraTenantAcceptanceInitialized.ShouldBeTrue();
      afterSiteSettings.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
      afterSiteSettings.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(Tenant)]);
      afterSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      afterSiteSettings.AssistantName.ShouldBe("Zawadi");
      afterSiteSettings.EntraSignInEnabled.ShouldBeFalse();
    }

    public static async Task Empty_Get_Without_Insert_Should_Still_Allow_Config_Seed()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettings? afterPretendGetSiteSettings = await inMemorySiteSettingsStore.GetAsync();
      afterPretendGetSiteSettings.ShouldBeNull();

      SiteSettingsSeeder siteSettingsSeeder = Create(inMemorySiteSettingsStore, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings seededSiteSettings = await siteSettingsSeeder.GetOrSeedAsync();
      seededSiteSettings.EntraSignInEnabled.ShouldBeTrue();
      seededSiteSettings.EntraAllowBootstrap.ShouldBeTrue();
    }

    public static async Task Second_Call_Should_Not_Overwrite()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettingsSeeder siteSettingsSeeder = Create(inMemorySiteSettingsStore, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings firstSiteSettings = await siteSettingsSeeder.GetOrSeedAsync();
      firstSiteSettings.ReplacePolicy(false, false, PasskeyPromptMode.Required);
      await inMemorySiteSettingsStore.UpdateAsync(firstSiteSettings);

      SiteSettings secondSiteSettings = await siteSettingsSeeder.GetOrSeedAsync();
      secondSiteSettings.EntraSignInEnabled.ShouldBeFalse();
      secondSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      secondSiteSettings.Version.ShouldBe(1);
    }

    public static async Task Enabled_Mismatch_Should_Warn()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettingsSeeder firstSiteSettingsSeeder = Create(inMemorySiteSettingsStore, enabled: true, allowBootstrap: true, Tenant);
      await firstSiteSettingsSeeder.GetOrSeedAsync();

      CapturingLogger capturingLogger = new();
      SiteSettingsSeeder driftedSiteSettingsSeeder = Create(
        inMemorySiteSettingsStore,
        enabled: false,
        allowBootstrap: true,
        Tenant,
        logger: capturingLogger);
      await driftedSiteSettingsSeeder.GetOrSeedAsync();

      capturingLogger.Messages.ShouldContain(message =>
        message.Contains("EntraSignInEnabled", StringComparison.Ordinal)
        && message.Contains("/Admin/Authentication", StringComparison.Ordinal)
        && message.Contains("dev entra reseed", StringComparison.Ordinal));
      capturingLogger.Levels.ShouldContain(LogLevel.Warning);
    }

    public static async Task Reseed_Flag_In_Development_Should_Overwrite_Policy_Fields()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettingsSeeder firstSiteSettingsSeeder = Create(inMemorySiteSettingsStore, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings seededSiteSettings = await firstSiteSettingsSeeder.GetOrSeedAsync();
      Guid kept = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
      seededSiteSettings.ReplacePolicy(false, false, PasskeyPromptMode.Required);
      seededSiteSettings.ReplaceEntraTenantAcceptance(EntraTenantAcceptanceMode.Any, [EntraAcceptedTenant.IdOnly(kept)]);
      seededSiteSettings.SetPasskeyAudience(PasskeyAudience.AdministratorsOnly);
      await inMemorySiteSettingsStore.UpdateAsync(seededSiteSettings);

      CapturingLogger capturingLogger = new();
      SiteSettingsSeeder reseedSiteSettingsSeeder = Create(
        inMemorySiteSettingsStore,
        enabled: true,
        allowBootstrap: true,
        Tenant,
        reseedSiteSettings: true,
        logger: capturingLogger);
      SiteSettings afterSiteSettings = await reseedSiteSettingsSeeder.GetOrSeedAsync(isDevelopment: true);

      afterSiteSettings.EntraSignInEnabled.ShouldBeTrue();
      afterSiteSettings.EntraAllowBootstrap.ShouldBeTrue();
      afterSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      afterSiteSettings.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Any);
      afterSiteSettings.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(kept)]);
      afterSiteSettings.PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
      capturingLogger.Messages.ShouldContain(message =>
        message.Contains("Overwrote EntraSignInEnabled", StringComparison.Ordinal));
    }

    public static async Task Reseed_Flag_Outside_Development_Should_Not_Overwrite()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettingsSeeder firstSiteSettingsSeeder = Create(inMemorySiteSettingsStore, enabled: true, allowBootstrap: true, Tenant);
      SiteSettings seededSiteSettings = await firstSiteSettingsSeeder.GetOrSeedAsync();
      seededSiteSettings.ReplacePolicy(false, false, PasskeyPromptMode.Required);
      await inMemorySiteSettingsStore.UpdateAsync(seededSiteSettings);

      CapturingLogger capturingLogger = new();
      SiteSettingsSeeder reseedSiteSettingsSeeder = Create(
        inMemorySiteSettingsStore,
        enabled: true,
        allowBootstrap: true,
        Tenant,
        reseedSiteSettings: true,
        logger: capturingLogger);
      SiteSettings afterSiteSettings = await reseedSiteSettingsSeeder.GetOrSeedAsync(isDevelopment: false);

      afterSiteSettings.EntraSignInEnabled.ShouldBeFalse();
      afterSiteSettings.EntraAllowBootstrap.ShouldBeFalse();
      afterSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      capturingLogger.Messages.ShouldContain(message =>
        message.Contains("honoured only in Development", StringComparison.Ordinal));
    }

    private static SiteSettingsSeeder Create(
      ISiteSettingsStore siteSettingsStore,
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
      SignInOptions signInOptions = new()
      {
        Methods = enabled
          ? [SignInMethod.Passkey, SignInMethod.Microsoft365]
          : [SignInMethod.Passkey]
      };
      return new SiteSettingsSeeder(
        siteSettingsStore,
        options,
        Options.Create(signInOptions),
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
