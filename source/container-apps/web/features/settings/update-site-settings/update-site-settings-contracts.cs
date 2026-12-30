#region Purpose
// Authenticated write of the site-settings singleton with optimistic concurrency.
#endregion

#region Design
// ConfirmWorkAccountClient preserves confirmation when omitted or null and clears it when empty.
// Only the current client ID confirms multi-organization support. Reject stale IDs with 409
// so a replacement registration cannot inherit approval for a different application.
// SettingsWrite — granted to the bootstrap Administrator role, not self-service. Version is the
// concurrency token from GetSiteSettings; mismatch is 409. CopyBeyondDetails copies it from
// GetSiteSettings.Response or this Response. Validator composes
// SiteSettingsDetailsValidator. PUT of the same ISiteSettingsDetails shape the Get response
// implements so the Authentication form binds once. Task 306: EntraTenantAcceptanceMode and
// EntraAcceptedTenants are the trust policy on this command (id plus optional domain).
// The assistant name is UpdateAssistantName. The chat key mode is UpdateAiByokMode. This command
// accepts neither. The response still echoes the stored name and mode so a policy save refreshes
// the SPA copy. PasskeyAudience is on the command. Its zero value is Anyone so an omitted field
// leaves passkeys open. Saving AdministratorsOnly while Microsoft 365 sign-in is not offered is
// a 400 from the handler. The response also echoes SetupChecklist so a save that clears
// a sign-in state removes that row without a second read.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class UpdateSiteSettings
{
  public const string AdministratorsOnlyNeedsMicrosoft365ProblemType =
    "https://timewarp.software/problems/passkey-administrators-only-needs-microsoft-365";

  [ApiRoute("api/settings", HttpVerb.Put)]
  [Operation("site-settings.update", Description = "Update the site settings with optimistic concurrency.", Group = "settings")]
  public sealed partial class Command : IApiRequest, ISiteSettingsDetails, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    public bool EntraSignInEnabled { get; set; }
    public bool EntraAllowBootstrap { get; set; }
    public PasskeyPromptMode PasskeyPromptMode { get; set; }
    public EntraTenantAcceptanceMode EntraTenantAcceptanceMode { get; set; }
    public List<EntraAcceptedTenant> EntraAcceptedTenants { get; set; } = [];
    [Description("Who may hold and use a passkey. Omitted JSON stays Anyone. AdministratorsOnly needs Microsoft 365 sign-in offered.")]
    public PasskeyAudience PasskeyAudience { get; set; }
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; set; }

    [Description("Null keeps confirmation. An empty string clears it. Send the current RegistrationClient only after verifying that Microsoft accepts work accounts from any organization. Any other ID returns a conflict.")]
    public string? ConfirmWorkAccountClient { get; set; }

    static partial void CopyBeyondDetails(Command command, ISiteSettingsDetails sourceSiteSettingsDetails)
    {
      switch (sourceSiteSettingsDetails)
      {
        case GetSiteSettings.Response loadedResponse:
          command.Version = loadedResponse.Version;
          break;
        case Response savedResponse:
          command.Version = savedResponse.Version;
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
    [Description("True when an administrator confirmed that the current Microsoft registration accepts work accounts from any organization.")]
    public bool RegistrationConfirmed { get; init; }
    public string AssistantName { get; set; }
    public EntraTenantAcceptanceMode EntraTenantAcceptanceMode { get; set; }
    public List<EntraAcceptedTenant> EntraAcceptedTenants { get; set; } = [];
    public PasskeyAudience PasskeyAudience { get; set; }
    public AiByokMode AiByokMode { get; set; }
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; }

    [Description("Authentication setup rows still worth a decision after this save.")]
    public List<AuthenticationSetupChecklistItem> SetupChecklist { get; }

    public Response(
      bool entraSignInEnabled,
      bool entraAllowBootstrap,
      PasskeyPromptMode passkeyPromptMode,
      string assistantName,
      long version,
      EntraTenantAcceptanceMode entraTenantAcceptanceMode = EntraTenantAcceptanceMode.Restricted,
      List<EntraAcceptedTenant>? entraAcceptedTenants = null,
      AiByokMode aiByokMode = AiByokMode.Allow,
      PasskeyAudience passkeyAudience = PasskeyAudience.Anyone,
      List<AuthenticationSetupChecklistItem>? setupChecklist = null)
    {
      EntraSignInEnabled = entraSignInEnabled;
      EntraAllowBootstrap = entraAllowBootstrap;
      PasskeyPromptMode = passkeyPromptMode;
      AssistantName = assistantName;
      Version = version;
      EntraTenantAcceptanceMode = entraTenantAcceptanceMode;
      EntraAcceptedTenants = entraAcceptedTenants is null ? [] : [.. entraAcceptedTenants];
      AiByokMode = aiByokMode;
      PasskeyAudience = passkeyAudience;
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
