#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008
#:property UseArchitectureAttributesNamespace=true

#region Purpose
// Jaribu runfile: availability toggle, restricted list refuses an unlisted tid, the configured home tenant is accepted without a stored entry, any-tenant allows a different tid.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Identity.EntraSignInPolicyTests
{

  using System;
  using System.Threading.Tasks;
  using Microsoft.Extensions.Options;
  using Shouldly;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Application")]
  internal class SiteSettingsEntraSignInPolicy_Given_
  {
    private static readonly Guid Trusted = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Home = Guid.Parse("00000000-0000-0000-0000-0000000000a0");
    private static readonly Guid Untrusted = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SiteSettingsEntraSignInPolicy_Given_>();

    public static async Task Every_Mode_When_Disabled_Should_Refuse_Sign_In_Disabled()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(enabled: false, allowBootstrap: true, Trusted);
      foreach (EntraSignInMode entraSignInMode in Enum.GetValues<EntraSignInMode>())
      {
        EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(entraSignInMode, entraSignInMode == EntraSignInMode.Challenge ? null : Trusted);
        entraSignInDecision.Allowed.ShouldBeFalse();
        entraSignInDecision.SharedProblemDetails.ShouldNotBeNull();
        entraSignInDecision.SharedProblemDetails!.Title.ShouldBe("Sign-in disabled");
        entraSignInDecision.SharedProblemDetails.Status.ShouldBe(403);
      }
    }

    public static async Task Bootstrap_Disabled_Should_Refuse()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(enabled: true, allowBootstrap: false, Trusted);
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.BootstrapCreate, Trusted);
      entraSignInDecision.Allowed.ShouldBeFalse();
      entraSignInDecision.SharedProblemDetails.ShouldNotBeNull();
      entraSignInDecision.SharedProblemDetails!.Title.ShouldBe("Bootstrap not allowed");
    }

    public static async Task Untrusted_Tenant_Should_Refuse()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(enabled: true, allowBootstrap: true, Trusted);
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.BootstrapCreate, Untrusted);
      entraSignInDecision.Allowed.ShouldBeFalse();
      entraSignInDecision.SharedProblemDetails.ShouldNotBeNull();
      entraSignInDecision.SharedProblemDetails!.Title.ShouldBe("Untrusted tenant");
    }

    public static async Task Empty_Restricted_List_Should_Refuse()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(
        enabled: true,
        allowBootstrap: true,
        EntraTenantAcceptanceMode.Restricted,
        []);
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.BootstrapCreate, Trusted);
      entraSignInDecision.Allowed.ShouldBeFalse();
      entraSignInDecision.SharedProblemDetails!.Title.ShouldBe("Untrusted tenant");
    }

    public static async Task Any_Tenant_Should_Allow_A_Different_Tid()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(
        enabled: true,
        allowBootstrap: true,
        EntraTenantAcceptanceMode.Any,
        [Trusted]);
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.Link, Untrusted);
      entraSignInDecision.Allowed.ShouldBeTrue();
      entraSignInDecision.SharedProblemDetails.ShouldBeNull();
    }

    public static async Task Empty_Guid_Should_Refuse_Even_When_Any()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(
        enabled: true,
        allowBootstrap: true,
        EntraTenantAcceptanceMode.Any,
        []);
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, Guid.Empty);
      entraSignInDecision.Allowed.ShouldBeFalse();
      entraSignInDecision.SharedProblemDetails!.Title.ShouldBe("Untrusted tenant");
    }

    public static async Task Allowed_Bootstrap_Should_Allow()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(enabled: true, allowBootstrap: true, Trusted);
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.BootstrapCreate, Trusted);
      entraSignInDecision.Allowed.ShouldBeTrue();
      entraSignInDecision.SharedProblemDetails.ShouldBeNull();
    }

    public static async Task Sync_Hit_Should_Allow_When_Trusted_Even_If_Bootstrap_Disabled()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(enabled: true, allowBootstrap: false, Trusted);
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, Trusted);
      entraSignInDecision.Allowed.ShouldBeTrue();
    }

    public static async Task Link_Foreign_Tid_Should_Refuse()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(enabled: true, allowBootstrap: true, Trusted);
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.Link, Untrusted);
      entraSignInDecision.Allowed.ShouldBeFalse();
      entraSignInDecision.SharedProblemDetails!.Title.ShouldBe("Untrusted tenant");
    }

    public static async Task Challenge_Enabled_Should_Allow_Without_Tenant()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(enabled: true, allowBootstrap: false, Trusted);
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.Challenge, null);
      entraSignInDecision.Allowed.ShouldBeTrue();
    }

    public static async Task Home_Tenant_Should_Be_Accepted_With_An_Empty_Restricted_List()
    {
      foreach (EntraSignInMode entraSignInMode in new[] { EntraSignInMode.SyncHit, EntraSignInMode.Link, EntraSignInMode.BootstrapCreate })
      {
        SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(
          enabled: true,
          allowBootstrap: true,
          EntraTenantAcceptanceMode.Restricted,
          [],
          Home.ToString("D"));
        EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(entraSignInMode, Home);
        entraSignInDecision.Allowed.ShouldBeTrue();
      }
    }

    public static async Task Home_Tenant_Bootstrap_Should_Still_Need_Allow_Bootstrap()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(
        enabled: true,
        allowBootstrap: false,
        EntraTenantAcceptanceMode.Restricted,
        [],
        Home.ToString("D"));
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.BootstrapCreate, Home);
      entraSignInDecision.Allowed.ShouldBeFalse();
      entraSignInDecision.SharedProblemDetails!.Title.ShouldBe("Bootstrap not allowed");
    }

    public static async Task Other_Tenant_Should_Be_Refused_Beside_A_Home_Tenant()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(
        enabled: true,
        allowBootstrap: true,
        EntraTenantAcceptanceMode.Restricted,
        [],
        Home.ToString("D"));
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, Untrusted);
      entraSignInDecision.Allowed.ShouldBeFalse();
      entraSignInDecision.SharedProblemDetails!.Title.ShouldBe("Untrusted tenant");
    }

    public static async Task Organizations_Should_Retain_Home_And_Restrict_Other_Tenants()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(
        true, true, EntraTenantAcceptanceMode.Restricted, [Trusted], "organizations", Home);
      (await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, Home)).Allowed.ShouldBeTrue();
      (await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, Trusted)).Allowed.ShouldBeTrue();
      (await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, Untrusted)).Allowed.ShouldBeFalse();
    }

    public static Task Conflicting_Home_Should_Fail_Validation()
    {
      EntraAuthenticationOptions entraAuthenticationOptions = new()
      {
        ClientId = Guid.NewGuid().ToString("D"),
        TenantId = Home.ToString("D"),
        RegistrationHomeTenantId = Untrusted
      };
      EntraAuthenticationOptionsValidator entraAuthenticationOptionsValidator = new();
      entraAuthenticationOptionsValidator.Validate(entraAuthenticationOptions).IsValid.ShouldBeFalse();
      entraAuthenticationOptions.RegistrationHomeTenantId = Home;
      entraAuthenticationOptionsValidator.Validate(entraAuthenticationOptions).IsValid.ShouldBeTrue();
      entraAuthenticationOptions.TenantId = "organizations";
      entraAuthenticationOptionsValidator.Validate(entraAuthenticationOptions).IsValid.ShouldBeTrue();
      entraAuthenticationOptions.RegistrationHomeTenantId = Guid.Empty;
      entraAuthenticationOptionsValidator.Validate(entraAuthenticationOptions).IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task Confirmation_Is_Specific_To_The_Registration_And_Preserves_Legacy_Authorities()
    {
      SiteSettings siteSettings = SiteSettings.Create(entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any);
      siteSettings.ConfirmWorkAccountRegistration("first");
      EntraAuthenticationOptions entraAuthenticationOptions = new() { ClientId = "replacement", TenantId = Home.ToString("D") };
      entraAuthenticationOptions.UseOrganizations(siteSettings).ShouldBeFalse();
      entraAuthenticationOptions.ClientId = "first";
      entraAuthenticationOptions.UseOrganizations(siteSettings).ShouldBeTrue();
      foreach (string authority in new[] { "organizations", "common" })
      {
        entraAuthenticationOptions.TenantId = authority;
        entraAuthenticationOptions.RegistrationHomeTenantId = Home;
        entraAuthenticationOptions.UseOrganizations(siteSettings).ShouldBeFalse();
        entraAuthenticationOptions.HomeTenantId.ShouldBe(Home);
      }

      return Task.CompletedTask;
    }

    public static async Task Organizations_Tenant_Id_Should_Give_No_Home_Tenant()
    {
      SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = await PolicyAsync(
        enabled: true,
        allowBootstrap: true,
        EntraTenantAcceptanceMode.Restricted,
        [],
        "organizations");
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, Home);
      entraSignInDecision.Allowed.ShouldBeFalse();
      entraSignInDecision.SharedProblemDetails!.Title.ShouldBe("Untrusted tenant");
    }

    private static Task<SiteSettingsEntraSignInPolicy> PolicyAsync(
      bool enabled,
      bool allowBootstrap,
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid acceptedTenant)
    {
      return PolicyAsync(enabled, allowBootstrap, EntraTenantAcceptanceMode.Restricted, [acceptedTenant]);
    }

    private static async Task<SiteSettingsEntraSignInPolicy> PolicyAsync(
      bool enabled,
      bool allowBootstrap,
      EntraTenantAcceptanceMode entraTenantAcceptanceMode,
      [ExternalId("Microsoft Entra mints the tenant ids.")] Guid[] acceptedTenantIds,
      string tenantId = "organizations",
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid? registrationHomeTenantId = null)
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(
        SiteSettings.Create(
          enabled,
          allowBootstrap,
          PasskeyPromptMode.Soft,
          entraTenantAcceptanceMode: entraTenantAcceptanceMode,
          entraAcceptedTenants: acceptedTenantIds.Select(EntraAcceptedTenant.IdOnly).ToArray()));
      return new SiteSettingsEntraSignInPolicy(
        inMemorySiteSettingsStore,
        Options.Create(new EntraAuthenticationOptions { TenantId = tenantId, RegistrationHomeTenantId = registrationHomeTenantId }));
    }
  }
}
