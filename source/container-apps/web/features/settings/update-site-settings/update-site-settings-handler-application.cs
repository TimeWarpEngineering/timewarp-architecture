#region Purpose
// Server-side handler for UpdateSiteSettings: optimistic concurrency then persist policy fields.
#endregion

#region Design
// GetAsync through the registered SeedOnReadSiteSettingsStore (task 254) seeds an empty store, so
// an update after the row was deleted applies against the freshly seeded row; a null read means
// the table is not migrated yet (Unavailable 503). Compare Command.Version to stored Version, 409
// on mismatch. On match, ReplacePolicy and ReplaceEntraTenantAcceptance (task 306), then
// UpdateAsync. The assistant name is UpdateAssistantName and the xAI key mode is
// UpdateXaiByokMode; this handler leaves both stored. AllowNewPasskeyAccounts is
// SetAllowNewPasskeyAccounts on the same write. ReplacePolicy does not touch it, so reseed
// cannot clear an administrator's choice.
// The same write drops setup-checklist ids whose conditions are no longer true, so a state
// that goes away and later returns shows its row again. SignInOptions says whether Microsoft
// 365 is listed. The options are required: a missing registration is a host defect, and a
// default SignInOptions would drop the configured-not-offered mark with no error.
// Concurrent Update throws ConcurrencyConflictException → same 409.
// why: task 554, review round 1 M3
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using static TimeWarp.Architecture.Features.Settings.UpdateSiteSettings;

public sealed class UpdateSiteSettings
{
  [CrossSliceReference(
    typeof(SignInOptions),
    "The configured-but-not-offered checklist row reads whether SignInOptions lists Microsoft365.")]
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ISiteSettingsStore SiteSettingsStore;
    private readonly SignInOptions SignInOptions;

    public Handler(ISiteSettingsStore siteSettingsStore, IOptions<SignInOptions> signInOptions)
    {
      ArgumentNullException.ThrowIfNull(signInOptions);
      SiteSettingsStore = siteSettingsStore;
      SignInOptions = signInOptions.Value;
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

      if (command.Version != siteSettings.Version)
      {
        return SiteSettingsProblems.ConcurrencyConflict();
      }

      siteSettings.ReplacePolicy(
        command.EntraSignInEnabled,
        command.EntraAllowBootstrap,
        command.PasskeyPromptMode);
      siteSettings.ReplaceEntraTenantAcceptance(
        command.EntraTenantAcceptanceMode,
        command.EntraAcceptedTenants);
      siteSettings.SetAllowNewPasskeyAccounts(command.AllowNewPasskeyAccounts);
      bool microsoft365Configured = SignInOptions.Lists(SignInMethod.Microsoft365);
      siteSettings.ReplaceAuthenticationSetupIntended(
        AuthenticationSetupChecklist.IntendedStillInEffect(
          siteSettings.AuthenticationSetupIntendedItemIds,
          siteSettings,
          microsoft365Configured));

      try
      {
        await SiteSettingsStore.UpdateAsync(siteSettings, cancellationToken).ConfigureAwait(false);
      }
      catch (ConcurrencyConflictException)
      {
        return SiteSettingsProblems.ConcurrencyConflict();
      }

      SiteSettings? storedSiteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      return ToResponse(storedSiteSettings ?? siteSettings, SignInOptions.Lists(SignInMethod.Microsoft365));
    }
  }

  internal static Response ToResponse(SiteSettings siteSettings, bool microsoft365Configured) =>
    new(
      entraSignInEnabled: siteSettings.EntraSignInEnabled,
      entraAllowBootstrap: siteSettings.EntraAllowBootstrap,
      passkeyPromptMode: siteSettings.PasskeyPromptMode,
      assistantName: siteSettings.AssistantName,
      version: siteSettings.Version,
      entraTenantAcceptanceMode: siteSettings.EntraTenantAcceptanceMode,
      entraAcceptedTenants: [.. siteSettings.EntraAcceptedTenants],
      xaiByokMode: siteSettings.XaiByokMode,
      allowNewPasskeyAccounts: siteSettings.AllowNewPasskeyAccounts,
      setupChecklist: AuthenticationSetupChecklist.Visible(siteSettings, microsoft365Configured));
}
