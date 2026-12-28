#region Purpose
// Run Ramani's profile constraints and check the constructor EF binds for SiteSettings.
#endregion

namespace SiteSettingsModelDefinition_;

internal class Definition_Given_SiteSettingsModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_SiteSettingsModel>();

  public static Task SiteSettings_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = SiteSettingsModel.Definition();

    classModelDefinition.Name.ShouldBe("site-settings");
    classModelDefinition.RecordEmission.ShouldBe(global::TimeWarp.Ramani.Classes.RecordEmission.Off);
    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.ProfileApplications.ShouldHaveSingleItem().ProfileName.ShouldBe("TimeWarpDomain");
    classModelDefinition.Classes.Select(modelClass => modelClass.Name).ShouldBe(["SiteSettings"]);
    return Task.CompletedTask;
  }

  public static Task SiteSettings_Should_KeepPrivateConstruction()
  {
    System.Reflection.ConstructorInfo constructorInfo = typeof(SiteSettings).GetConstructors(
      System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
      .ShouldHaveSingleItem();

    constructorInfo.IsPrivate.ShouldBeTrue();
    constructorInfo.GetParameters().Select(parameterInfo => parameterInfo.Name).ShouldBe([
      "id", "entraSignInEnabled", "entraAllowBootstrap", "passkeyPromptMode", "assistantName",
      "entraTenantAcceptanceMode", "entraAcceptedTenants", "entraTenantAcceptanceInitialized",
      "aiByokMode", "passkeyAudience", "authenticationSetupIntendedItemIds", "assistantScopeMode",
      "scopeInstructions", "assistantEnabled", "footerLinks", "version"]);
    return Task.CompletedTask;
  }
}
