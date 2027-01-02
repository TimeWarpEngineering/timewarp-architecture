#region Purpose
// Server-side handler for GetSiteSettings: return the singleton snapshot (seeded on first read).
#endregion

#region Design
// Application takes ISiteSettingsStore, not PostgresDbContext. The registered store is
// SeedOnReadSiteSettingsStore (task 254), so an empty store gets its default row on this read —
// no boot-ordering dependency, and nothing copied from configuration. A null read means the table
// is not migrated yet (42P01) and returns Unavailable, HTTP 503.
// Configuration tenant fields, ConfigurationHomeTenantId, and Microsoft365Wired come from the
// bound EntraAuthenticationOptions on every read, through AuthenticationWiring for the last two.
// CrossSliceReference on Handler.
// The same read evaluates the authentication setup checklist, including the refused passkey hosts
// (PasskeyHostSightings, task 629). A stored intended id whose
// condition is false is dropped on this read, and that write advances Version. The response
// lists only the rows still showing. AssistantHasChatTarget comes from IAssistantChatTargetCheck
// on the same read (task 635), and AssistantEnabled is on the response.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using static TimeWarp.Architecture.Features.Settings.GetSiteSettings;

public sealed class GetSiteSettings
{
  [CrossSliceReference(
    typeof(EntraAuthenticationOptions),
    "Projects bound Authentication:Entra tenant fields onto GetSiteSettings so Admin/Authentication can show the app-registration tenant without a second endpoint.")]
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly string? SiteOrigin;
    private readonly string? PublishTarget;
    private readonly bool Development;
    private readonly ISiteSettingsStore SiteSettingsStore;
    private readonly IOptions<EntraAuthenticationOptions> Options;
    private readonly PasskeyHostSightings PasskeyHostSightings;
    private readonly IAssistantChatTargetCheck AssistantChatTargetCheck;

    public Handler(
      ISiteSettingsStore siteSettingsStore,
      IOptions<EntraAuthenticationOptions> options,
      PasskeyHostSightings passkeyHostSightings,
      IAssistantChatTargetCheck assistantChatTargetCheck,
      Microsoft.Extensions.Configuration.IConfiguration? configuration = null,
      IHostEnvironment? hostEnvironment = null)
    {
      Development = hostEnvironment?.IsDevelopment() == true;
      PublishTarget = configuration?["Publish:Target"];
      SiteOrigin = configuration?["SiteMetadata:BaseUrl"];
      SiteSettingsStore = siteSettingsStore;
      Options = options;
      PasskeyHostSightings = passkeyHostSightings;
      AssistantChatTargetCheck = assistantChatTargetCheck;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
      CancellationToken cancellationToken)
    {
      _ = request;
      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken)
        .ConfigureAwait(false);
      if (siteSettings is null)
      {
        return SiteSettingsProblems.Unavailable();
      }

      AuthenticationWiring authenticationWiring = await AuthenticationWiring
        .FromAsync(Options.Value, PasskeyHostSightings, AssistantChatTargetCheck, cancellationToken)
        .ConfigureAwait(false);
      List<string> stillIntended = AuthenticationSetupChecklist.IntendedStillInEffect(
        siteSettings.AuthenticationSetupIntendedItemIds,
        siteSettings,
        authenticationWiring);
      if (!stillIntended.SequenceEqual(siteSettings.AuthenticationSetupIntendedItemIds))
      {
        siteSettings.ReplaceAuthenticationSetupIntended(stillIntended);
        try
        {
          await SiteSettingsStore.UpdateAsync(siteSettings, cancellationToken).ConfigureAwait(false);
        }
        catch (ConcurrencyConflictException)
        {
        }

        siteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false) ?? siteSettings;
      }

      return ToResponse(siteSettings, Options.Value, authenticationWiring);
    }

    private string? PublicOrigin(string? value) =>
      Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) && uri.Scheme == "https" && uri.UserInfo.Length == 0
      && (uri.IsLoopback ? Development : uri.HostNameType == UriHostNameType.Dns)
        ? uri.GetLeftPart(UriPartial.Authority) : null;

    private Response ToResponse(
      SiteSettings siteSettings,
      EntraAuthenticationOptions configuredEntraAuthenticationOptions,
      AuthenticationWiring authenticationWiring)
    {
      string? tenantId = string.IsNullOrWhiteSpace(configuredEntraAuthenticationOptions.TenantId) ? null : configuredEntraAuthenticationOptions.TenantId.Trim();
      string? displayName = string.IsNullOrWhiteSpace(configuredEntraAuthenticationOptions.TenantDisplayName)
        ? null
        : configuredEntraAuthenticationOptions.TenantDisplayName.Trim();
      string? domain = string.IsNullOrWhiteSpace(configuredEntraAuthenticationOptions.TenantDomain) ? null : configuredEntraAuthenticationOptions.TenantDomain.Trim();
      string? origin = PublicOrigin(configuredEntraAuthenticationOptions.PublicOrigin);
      string? site = PublicOrigin(SiteOrigin) ?? origin;
      return new(
        entraSignInEnabled: siteSettings.EntraSignInEnabled,
        entraAllowBootstrap: siteSettings.EntraAllowBootstrap,
        passkeyPromptMode: siteSettings.PasskeyPromptMode,
        assistantName: siteSettings.AssistantName,
        version: siteSettings.Version,
        configurationTenantId: tenantId,
        configurationTenantDisplayName: displayName,
        configurationTenantDomain: domain,
        configurationHomeTenantId: authenticationWiring.HomeTenantId,
        microsoft365Wired: authenticationWiring.Microsoft365Wired,
        entraTenantAcceptanceMode: siteSettings.EntraTenantAcceptanceMode,
        entraAcceptedTenants: [.. siteSettings.EntraAcceptedTenants],
        aiByokMode: siteSettings.AiByokMode,
        passkeyAudience: siteSettings.PasskeyAudience,
        setupChecklist: AuthenticationSetupChecklist.Visible(siteSettings, authenticationWiring),
        assistantScopeMode: siteSettings.AssistantScopeMode,
        scopeInstructions: siteSettings.ScopeInstructions,
        assistantEnabled: siteSettings.AssistantEnabled,
        footerLinks: [.. siteSettings.FooterLinks])
      {
        SetupSteps = AuthenticationSetupChecklist.Steps(siteSettings, authenticationWiring, configuredEntraAuthenticationOptions.DirectorySyncConfigured),
        SignInOrigin = origin ?? (Development ? "Localhost (automatic)" : null),
        MicrosoftInstructions = MicrosoftSetupInstructions.Create(authenticationWiring, site, origin, Development, PublishTarget),
        MicrosoftStatus = !authenticationWiring.Microsoft365Wired ? "Not configured" :
          !siteSettings.EntraSignInEnabled ? "Sign-in disabled in Authentication" :
          !configuredEntraAuthenticationOptions.DirectorySyncConfigured ? "Missing home organization or client secret" :
          origin is null && !Development ? "Missing public sign-in address" : site != origin ? "Sign-in address has changed" : "Configured for sign-in",
        RegistrationClient = configuredEntraAuthenticationOptions.ClientId,
        RegistrationConfirmed = configuredEntraAuthenticationOptions.RegistrationConfirmed(siteSettings)
      };
    }
  }
}
