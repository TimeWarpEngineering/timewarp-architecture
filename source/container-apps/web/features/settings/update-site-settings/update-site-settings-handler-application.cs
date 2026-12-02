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

using TimeWarp.Architecture.Features.Identity.Application;
using TimeWarp.Foundation.Features;
using TimeWarp.Identity;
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
      SiteSettings? settings = await SiteSettingsStore.GetAsync(cancellationToken)
        .ConfigureAwait(false);
      if (settings is null)
      {
        return SiteSettingsProblems.Unavailable();
      }

      if (command.Version != settings.Version)
      {
        return SiteSettingsProblems.ConcurrencyConflict();
      }

      settings.ReplacePolicy(
        command.EntraSignInEnabled,
        command.EntraAllowBootstrap,
        command.PasskeyPromptMode);
      settings.ReplaceEntraTenantAcceptance(
        command.EntraTenantAcceptanceMode,
        command.EntraAcceptedTenants);
      settings.SetAllowNewPasskeyAccounts(command.AllowNewPasskeyAccounts);
      bool microsoft365Configured = SignInOptions.Lists(SignInMethod.Microsoft365);
      settings.ReplaceAuthenticationSetupIntended(
        AuthenticationSetupChecklist.IntendedStillInEffect(
          settings.AuthenticationSetupIntendedItemIds,
          settings,
          microsoft365Configured));

      try
      {
        await SiteSettingsStore.UpdateAsync(settings, cancellationToken).ConfigureAwait(false);
      }
      catch (ConcurrencyConflictException)
      {
        return SiteSettingsProblems.ConcurrencyConflict();
      }

      SiteSettings? stored = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      return ToResponse(stored ?? settings, SignInOptions.Lists(SignInMethod.Microsoft365));
    }
  }

  internal static Response ToResponse(SiteSettings settings, bool microsoft365Configured) =>
    new(
      entraSignInEnabled: settings.EntraSignInEnabled,
      entraAllowBootstrap: settings.EntraAllowBootstrap,
      passkeyPromptMode: settings.PasskeyPromptMode,
      assistantName: settings.AssistantName,
      version: settings.Version,
      entraTenantAcceptanceMode: settings.EntraTenantAcceptanceMode,
      entraAcceptedTenants: [.. settings.EntraAcceptedTenants],
      xaiByokMode: settings.XaiByokMode,
      allowNewPasskeyAccounts: settings.AllowNewPasskeyAccounts,
      setupChecklist: AuthenticationSetupChecklist.Visible(settings, microsoft365Configured));
}
