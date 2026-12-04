#region Purpose
// Server-side handler for MarkAuthenticationSetupIntended: store the item id while its condition holds.
#endregion

#region Design
// GetAsync through SeedOnReadSiteSettingsStore seeds an empty store. A null read means the table
// is not migrated yet (Unavailable 503). The id must be a catalog row whose condition is true;
// otherwise the answer is 400 and the row is unchanged. The write also drops any stored id whose
// condition is now false. Version CAS matches the other site-settings writes. The response lists
// only the rows still showing. Does not reference Identity.Application beyond SignInOptions,
// which says whether Microsoft 365 is listed (CrossSliceReference).
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using static TimeWarp.Architecture.Features.Settings.MarkAuthenticationSetupIntended;

public sealed class MarkAuthenticationSetupIntended
{
  [CrossSliceReference(
    typeof(SignInOptions),
    "The configured-but-not-offered checklist row reads whether SignInOptions lists Microsoft365.")]
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ISiteSettingsStore SiteSettingsStore;
    private readonly IOptions<SignInOptions> SignInOptions;

    public Handler(ISiteSettingsStore siteSettingsStore, IOptions<SignInOptions> signInOptions)
    {
      SiteSettingsStore = siteSettingsStore;
      SignInOptions = signInOptions;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command command,
      CancellationToken cancellationToken)
    {
      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      if (siteSettings is null)
      {
        return SiteSettingsProblems.Unavailable();
      }

      bool microsoft365Configured = SignInOptions.Value.Lists(SignInMethod.Microsoft365);
      if (!AuthenticationSetupChecklist.ConditionHolds(command.ItemId, siteSettings, microsoft365Configured))
      {
        return SiteSettingsProblems.NotOnChecklist();
      }

      siteSettings.ReplaceAuthenticationSetupIntended(
        AuthenticationSetupChecklist.IntendedStillInEffect(
          [.. siteSettings.AuthenticationSetupIntendedItemIds, command.ItemId],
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
      SiteSettings currentSiteSettings = storedSiteSettings ?? siteSettings;
      return new Response(
        currentSiteSettings.Version,
        AuthenticationSetupChecklist.Visible(currentSiteSettings, microsoft365Configured));
    }
  }
}
