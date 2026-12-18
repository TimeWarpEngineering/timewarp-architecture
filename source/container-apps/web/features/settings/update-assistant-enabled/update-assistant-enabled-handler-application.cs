#region Purpose
// Server-side handler for UpdateAssistantEnabled: optimistic concurrency, then the assistant switch only.
#endregion

#region Design
// GetAsync through the registered SeedOnReadSiteSettingsStore seeds an empty store; a null read
// means the table is not migrated yet (Unavailable 503). Compare Command.Version to the stored
// Version, 409 on mismatch. On match, SetAssistantEnabled then UpdateAsync. The handler does not
// touch the assistant name, the key mode, the answer scope, or authentication policy. A
// concurrent Update throws ConcurrencyConflictException, the same 409. Turning the assistant
// back on is what brings the assistant-no-chat-target Setup row back while no chat target is set:
// that row reads this field, not the intended store.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using static TimeWarp.Architecture.Features.Settings.UpdateAssistantEnabled;

public sealed class UpdateAssistantEnabled
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ISiteSettingsStore SiteSettingsStore;

    public Handler(ISiteSettingsStore siteSettingsStore)
    {
      SiteSettingsStore = siteSettingsStore;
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

      siteSettings.SetAssistantEnabled(command.AssistantEnabled);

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
      return new Response(currentSiteSettings.AssistantEnabled, currentSiteSettings.Version);
    }
  }
}
