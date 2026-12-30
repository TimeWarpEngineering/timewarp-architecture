#region Purpose
// Server-side handler for UpdateSiteSettings: optimistic concurrency then persist policy fields.
#endregion

#region Design
// GetAsync through the registered SeedOnReadSiteSettingsStore (task 254) creates the default row in
// an empty store, so an update after the row was deleted applies against that row; a null read
// means the table is not migrated yet (Unavailable 503). Compare Command.Version to stored
// Version, 409 on mismatch. On match, ReplacePolicy and ReplaceEntraTenantAcceptance (task 306),
// then UpdateAsync. The stored tenant list holds only additional tenants; the home tenant comes
// from configuration on every check and is never written here. The assistant name is
// UpdateAssistantName and the chat key mode is UpdateAiByokMode; this handler leaves both stored.
// PasskeyAudience is SetPasskeyAudience on the same write. AdministratorsOnly is refused with 400
// (AuthenticationPolicy) unless Microsoft 365 is offered by this save: wired
// (Authentication:Entra:ClientId set) and enabled with an accepted organization. The offer rule
// EntraSignInOffer applies. The check runs before the version check so a refused save writes
// nothing.
// The same write drops setup-checklist ids whose conditions are no longer true, so a state
// that goes away and later returns shows its row again. AuthenticationWiring says whether
// Microsoft 365 is wired and names the home tenant. The options are required: a missing
// registration is a host defect, and a default options object would drop the
// configured-not-offered mark with no error.
// AssistantHasChatTarget comes from IAssistantChatTargetCheck on each write (task 635), so the
// returned checklist keeps the assistant row while it still shows.
// Concurrent Update throws ConcurrencyConflictException → same 409.
// why: task 554, review round 1 M3
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using static TimeWarp.Architecture.Features.Settings.UpdateSiteSettings;

public sealed class UpdateSiteSettings
{
  [CrossSliceReference(
    typeof(EntraAuthenticationOptions),
    "Whether Microsoft 365 is wired and the home tenant decide the AdministratorsOnly refusal and the checklist rows.")]
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ISiteSettingsStore SiteSettingsStore;
    private readonly EntraAuthenticationOptions EntraAuthenticationOptions;
    private readonly PasskeyHostSightings PasskeyHostSightings;
    private readonly IAssistantChatTargetCheck AssistantChatTargetCheck;

    public Handler(
      ISiteSettingsStore siteSettingsStore,
      IOptions<EntraAuthenticationOptions> entraAuthenticationOptions,
      PasskeyHostSightings passkeyHostSightings,
      IAssistantChatTargetCheck assistantChatTargetCheck)
    {
      ArgumentNullException.ThrowIfNull(entraAuthenticationOptions);
      SiteSettingsStore = siteSettingsStore;
      EntraAuthenticationOptions = entraAuthenticationOptions.Value;
      PasskeyHostSightings = passkeyHostSightings;
      AssistantChatTargetCheck = assistantChatTargetCheck;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command command,
      CancellationToken cancellationToken)
    {
      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken)
        .ConfigureAwait(false);
      if (siteSettings is null)
      {
        return SiteSettingsProblems.Unavailable();
      }

      AuthenticationWiring authenticationWiring = await AuthenticationWiring
        .FromAsync(EntraAuthenticationOptions, PasskeyHostSightings, AssistantChatTargetCheck, cancellationToken)
        .ConfigureAwait(false);
      if (command.EvaluatePolicy(authenticationWiring.Microsoft365Wired, authenticationWiring.HomeTenantId.HasValue).Problem is { } problem)
      {
        return SiteSettingsProblems.AdministratorsOnlyNeedsMicrosoft365(problem);
      }

      if (command.Version != siteSettings.Version)
      {
        return SiteSettingsProblems.ConcurrencyConflict();
      }

      if (command.ConfirmWorkAccountClient is { } client)
      {
        if (client.Length > 0 && !string.Equals(client, EntraAuthenticationOptions.ClientId, StringComparison.OrdinalIgnoreCase))
        {
          return SiteSettingsProblems.ConcurrencyConflict();
        }

        siteSettings.ConfirmWorkAccountRegistration(client.Length == 0 ? null : client);
      }

      siteSettings.ReplacePolicy(
        command.EntraSignInEnabled,
        command.EntraAllowBootstrap,
        command.PasskeyPromptMode);
      siteSettings.ReplaceEntraTenantAcceptance(
        command.EntraTenantAcceptanceMode,
        command.EntraAcceptedTenants);
      siteSettings.SetPasskeyAudience(command.PasskeyAudience);
      siteSettings.ReplaceAuthenticationSetupIntended(
        AuthenticationSetupChecklist.IntendedStillInEffect(
          siteSettings.AuthenticationSetupIntendedItemIds,
          siteSettings,
          authenticationWiring));

      try
      {
        await SiteSettingsStore.UpdateAsync(siteSettings, cancellationToken).ConfigureAwait(false);
      }
      catch (ConcurrencyConflictException)
      {
        return SiteSettingsProblems.ConcurrencyConflict();
      }

      SiteSettings? storedSiteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      return ToResponse(storedSiteSettings ?? siteSettings, authenticationWiring,
        EntraAuthenticationOptions.RegistrationConfirmed(storedSiteSettings ?? siteSettings));
    }
  }

  internal static Response ToResponse(SiteSettings siteSettings, AuthenticationWiring authenticationWiring, bool confirmed = false) =>
    new(
      entraSignInEnabled: siteSettings.EntraSignInEnabled,
      entraAllowBootstrap: siteSettings.EntraAllowBootstrap,
      passkeyPromptMode: siteSettings.PasskeyPromptMode,
      assistantName: siteSettings.AssistantName,
      version: siteSettings.Version,
      entraTenantAcceptanceMode: siteSettings.EntraTenantAcceptanceMode,
      entraAcceptedTenants: [.. siteSettings.EntraAcceptedTenants],
      aiByokMode: siteSettings.AiByokMode,
      passkeyAudience: siteSettings.PasskeyAudience,
      setupChecklist: AuthenticationSetupChecklist.Visible(siteSettings, authenticationWiring)) { RegistrationConfirmed = confirmed };
}
