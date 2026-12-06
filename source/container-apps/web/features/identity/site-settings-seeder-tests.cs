#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: an empty store gets the default row; an existing row is returned untouched.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Identity.SiteSettingsSeederTests
{

  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Application")]
  internal class SiteSettingsSeeder_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SiteSettingsSeeder_Given_>();

    public static async Task Empty_Store_Should_Create_The_Default_Row()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettingsSeeder siteSettingsSeeder = new(inMemorySiteSettingsStore);

      SiteSettings seededSiteSettings = await siteSettingsSeeder.GetOrSeedAsync();

      seededSiteSettings.EntraSignInEnabled.ShouldBeTrue();
      seededSiteSettings.EntraAllowBootstrap.ShouldBeFalse();
      seededSiteSettings.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
      seededSiteSettings.EntraAcceptedTenants.ShouldBeEmpty();
      seededSiteSettings.PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);
      (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull();
    }

    public static async Task Existing_Row_Should_Be_Returned_Untouched()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(
        SiteSettings.Create(
          entraSignInEnabled: false,
          entraAllowBootstrap: false,
          passkeyPromptMode: PasskeyPromptMode.Required,
          assistantName: "Zawadi"));
      SiteSettingsSeeder siteSettingsSeeder = new(inMemorySiteSettingsStore);

      SiteSettings afterSiteSettings = await siteSettingsSeeder.GetOrSeedAsync();

      afterSiteSettings.EntraSignInEnabled.ShouldBeFalse();
      afterSiteSettings.EntraAllowBootstrap.ShouldBeFalse();
      afterSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      afterSiteSettings.AssistantName.ShouldBe("Zawadi");
      afterSiteSettings.EntraAcceptedTenants.ShouldBeEmpty();
      afterSiteSettings.Version.ShouldBe(0);
    }

    public static async Task Second_Call_Should_Not_Overwrite()
    {
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      SiteSettingsSeeder siteSettingsSeeder = new(inMemorySiteSettingsStore);
      SiteSettings firstSiteSettings = await siteSettingsSeeder.GetOrSeedAsync();
      firstSiteSettings.ReplacePolicy(false, false, PasskeyPromptMode.Required);
      await inMemorySiteSettingsStore.UpdateAsync(firstSiteSettings);

      SiteSettings secondSiteSettings = await siteSettingsSeeder.GetOrSeedAsync();

      secondSiteSettings.EntraSignInEnabled.ShouldBeFalse();
      secondSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
      secondSiteSettings.Version.ShouldBe(1);
    }
  }
}
