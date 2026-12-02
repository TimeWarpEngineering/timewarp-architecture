#region Purpose
// Authenticated write of the site-settings singleton with optimistic concurrency.
#endregion

#region Design
// SettingsWrite — granted to the bootstrap Administrator role, not self-service. Version is the
// concurrency token from GetSiteSettings; mismatch is 409. CopyBeyondDetails copies it from
// GetSiteSettings.Response or this Response. Validator composes
// SiteSettingsDetailsValidator. PUT of the same ISiteSettingsDetails shape the Get response
// implements so the Authentication form binds once. Task 306: EntraTenantAcceptanceMode and
// EntraAcceptedTenants are the trust policy on this command (id plus optional domain).
// The assistant name is UpdateAssistantName. The xAI key mode is UpdateXaiByokMode. This command
// accepts neither. The response still echoes the stored name and mode so a policy save refreshes
// the SPA copy. AllowNewPasskeyAccounts is on the command. Its initializer is true so an omitted
// field leaves registration open. The response also echoes SetupChecklist so a save that clears
// a sign-in state removes that row without a second read.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

using TimeWarp.Identity;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class UpdateSiteSettings
{
  [ApiRoute("api/settings", HttpVerb.Put)]
  [Operation("site-settings.update", Description = "Update the site settings with optimistic concurrency.", Group = "settings")]
  public sealed partial class Command : IApiRequest, ISiteSettingsDetails, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    public bool EntraSignInEnabled { get; set; }
    public bool EntraAllowBootstrap { get; set; }
    public PasskeyPromptMode PasskeyPromptMode { get; set; }
    public EntraTenantAcceptanceMode EntraTenantAcceptanceMode { get; set; }
    public List<EntraAcceptedTenant> EntraAcceptedTenants { get; set; } = [];
    /// <summary>Whether a visitor may create a new account with a passkey. Omitted JSON stays true.</summary>
    public bool AllowNewPasskeyAccounts { get; set; } = true;
    /// <summary>Concurrency token; send back the value last read.</summary>
    public long Version { get; set; }

    static partial void CopyBeyondDetails(Command command, ISiteSettingsDetails source)
    {
      switch (source)
      {
        case GetSiteSettings.Response loaded:
          command.Version = loaded.Version;
          break;
        case Response saved:
          command.Version = saved.Version;
          break;
      }
    }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command).SetValidator(new SiteSettingsDetailsValidator());
      RuleFor(command => command.Version).GreaterThanOrEqualTo(0);
    }
  }

  public sealed partial class Response : ISiteSettingsDetails
  {
    public bool EntraSignInEnabled { get; set; }
    public bool EntraAllowBootstrap { get; set; }
    public PasskeyPromptMode PasskeyPromptMode { get; set; }
    public string AssistantName { get; set; }
    public EntraTenantAcceptanceMode EntraTenantAcceptanceMode { get; set; }
    public List<EntraAcceptedTenant> EntraAcceptedTenants { get; set; } = [];
    public bool AllowNewPasskeyAccounts { get; set; } = true;
    public XaiByokMode XaiByokMode { get; set; }
    /// <summary>Concurrency token; send back the value last read.</summary>
    public long Version { get; }

    /// <summary>Authentication setup rows still worth a decision after this save.</summary>
    public List<AuthenticationSetupChecklistItem> SetupChecklist { get; }

    public Response(
      bool entraSignInEnabled,
      bool entraAllowBootstrap,
      PasskeyPromptMode passkeyPromptMode,
      string assistantName,
      long version,
      EntraTenantAcceptanceMode entraTenantAcceptanceMode = EntraTenantAcceptanceMode.Restricted,
      List<EntraAcceptedTenant>? entraAcceptedTenants = null,
      XaiByokMode xaiByokMode = XaiByokMode.Allow,
      bool allowNewPasskeyAccounts = true,
      List<AuthenticationSetupChecklistItem>? setupChecklist = null)
    {
      EntraSignInEnabled = entraSignInEnabled;
      EntraAllowBootstrap = entraAllowBootstrap;
      PasskeyPromptMode = passkeyPromptMode;
      AssistantName = assistantName;
      Version = version;
      EntraTenantAcceptanceMode = entraTenantAcceptanceMode;
      EntraAcceptedTenants = entraAcceptedTenants is null ? [] : [.. entraAcceptedTenants];
      XaiByokMode = xaiByokMode;
      AllowNewPasskeyAccounts = allowNewPasskeyAccounts;
      SetupChecklist = setupChecklist is null ? [] : [.. setupChecklist];
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(
      entraSignInEnabled: false,
      entraAllowBootstrap: false,
      passkeyPromptMode: PasskeyPromptMode.Soft,
      assistantName: AssistantNameRules.Default,
      version: 1);
  }
}
