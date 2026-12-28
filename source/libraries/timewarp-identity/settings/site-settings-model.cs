#region Purpose
// Define SiteSettings storage with two many-valued attributes and a store-owned version.
#endregion

namespace TimeWarp.Identity;

internal static class SiteSettingsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("site-settings")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("SiteSettings", static settingsClassBuilder => settingsClassBuilder
        .Apply(new DomainModel.DomainProfile.Entity(UseHolderNamespace: true, StoreOwnedVersion: true))
        .Attribute("Id", "SiteSettingsId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Id()))
        .Attribute("EntraSignInEnabled", "bool")
        .Attribute("EntraAllowBootstrap", "bool")
        .Attribute("PasskeyPromptMode", "PasskeyPromptMode")
        .Attribute("AssistantName", "string")
        .Attribute("EntraTenantAcceptanceMode", "EntraTenantAcceptanceMode")
        .Attribute("EntraAcceptedTenants", "EntraAcceptedTenant", "0..*")
        .Attribute("EntraTenantAcceptanceInitialized", "bool")
        .Attribute("AiByokMode", "AiByokMode")
        .Attribute("PasskeyAudience", "PasskeyAudience")
        .Attribute("AuthenticationSetupIntendedItemIds", "string", "0..*", static idsAttributeBuilder => idsAttributeBuilder
          .Apply(new DomainModel.DomainProfile.JsonbStringList("IntendedItemIdValueConverter", "IntendedItemIdValueComparer")))
        .Attribute("AssistantScopeMode", "AssistantScopeMode")
        .Attribute("ScopeInstructions", "string")
        .Attribute("AssistantEnabled", "bool")
        .Attribute("FooterLinks", "FooterLink", "0..*"))
      .Build();
}
