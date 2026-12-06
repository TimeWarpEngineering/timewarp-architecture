#region Purpose
// Server-side handler for MarkAuthenticationSetupIntended: store the item id while its condition holds.
#endregion

#region Design
// GetAsync through SeedOnReadSiteSettingsStore seeds an empty store. A null read means the table
// is not migrated yet (Unavailable 503). The id must be a catalog row whose condition is true;
// otherwise the answer is 400 and the row is unchanged. The write also drops any stored id whose
// condition is now false. Version CAS matches the other site-settings writes. The response lists
// only the rows still showing. Does not reference Identity.Application beyond
// EntraAuthenticationOptions, projected through AuthenticationWiring (whether Microsoft 365 is
// wired, and the home tenant).
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using static TimeWarp.Architecture.Features.Settings.MarkAuthenticationSetupIntended;

public sealed class MarkAuthenticationSetupIntended
{
  [CrossSliceReference(
    typeof(EntraAuthenticationOptions),
    "The Microsoft 365 checklist rows read whether Microsoft 365 is wired and the home tenant.")]
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ISiteSettingsStore SiteSettingsStore;
    private readonly IOptions<EntraAuthenticationOptions> EntraAuthenticationOptions;

    public Handler(ISiteSettingsStore siteSettingsStore, IOptions<EntraAuthenticationOptions> entraAuthenticationOptions)
    {
      SiteSettingsStore = siteSettingsStore;
      EntraAuthenticationOptions = entraAuthenticationOptions;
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

      var authenticationWiring = AuthenticationWiring.From(EntraAuthenticationOptions.Value);
      if (!AuthenticationSetupChecklist.ConditionHolds(command.ItemId, siteSettings, authenticationWiring))
      {
        return SiteSettingsProblems.NotOnChecklist();
      }

      siteSettings.ReplaceAuthenticationSetupIntended(
        AuthenticationSetupChecklist.IntendedStillInEffect(
          [.. siteSettings.AuthenticationSetupIntendedItemIds, command.ItemId],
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
      SiteSettings currentSiteSettings = storedSiteSettings ?? siteSettings;
      return new Response(
        currentSiteSettings.Version,
        AuthenticationSetupChecklist.Visible(currentSiteSettings, authenticationWiring));
    }
  }
}
