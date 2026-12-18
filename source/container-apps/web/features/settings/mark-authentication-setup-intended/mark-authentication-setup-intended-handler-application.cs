#region Purpose
// Server-side handler for MarkAuthenticationSetupIntended: store the item id while its condition holds.
#endregion

#region Design
// GetAsync through SeedOnReadSiteSettingsStore seeds an empty store. A null read means the table
// is not migrated yet (Unavailable 503). AuthenticationSetupChecklist.MarkIntended decides: the id
// must be a dismissable catalog row whose condition is true; otherwise the answer is 400
// (NotOnChecklist, or NotDismissable for a row that stays until it is fixed) and the row is
// unchanged. The write also drops any stored id whose condition is now false. Version CAS matches the other site-settings writes. The response lists
// only the rows still showing. Does not reference Identity.Application beyond
// EntraAuthenticationOptions, projected through AuthenticationWiring (whether Microsoft 365 is
// wired, and the home tenant). AssistantHasChatTarget comes from IAssistantChatTargetCheck (task
// 635); marking assistant-no-chat-target intended turns the assistant off (the entry's Intend).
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
    private readonly PasskeyHostSightings PasskeyHostSightings;
    private readonly IAssistantChatTargetCheck AssistantChatTargetCheck;

    public Handler(
      ISiteSettingsStore siteSettingsStore,
      IOptions<EntraAuthenticationOptions> entraAuthenticationOptions,
      PasskeyHostSightings passkeyHostSightings,
      IAssistantChatTargetCheck assistantChatTargetCheck)
    {
      SiteSettingsStore = siteSettingsStore;
      EntraAuthenticationOptions = entraAuthenticationOptions;
      PasskeyHostSightings = passkeyHostSightings;
      AssistantChatTargetCheck = assistantChatTargetCheck;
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

      AuthenticationWiring authenticationWiring = await AuthenticationWiring
        .FromAsync(EntraAuthenticationOptions.Value, PasskeyHostSightings, AssistantChatTargetCheck, cancellationToken)
        .ConfigureAwait(false);
      if (AuthenticationSetupChecklist.MarkIntended(command.ItemId, siteSettings, authenticationWiring) is { } refusedSharedProblemDetails)
      {
        return refusedSharedProblemDetails;
      }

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
        AuthenticationSetupChecklist.Visible(currentSiteSettings, authenticationWiring),
        currentSiteSettings.AssistantEnabled);
    }
  }
}
