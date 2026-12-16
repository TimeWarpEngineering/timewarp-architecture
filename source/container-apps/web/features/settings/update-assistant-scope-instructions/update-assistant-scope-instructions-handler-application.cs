#region Purpose
// Server-side handler for UpdateAssistantScopeInstructions: optimistic concurrency, then the scope text only.
#endregion

#region Design
// GetAsync through the registered SeedOnReadSiteSettingsStore seeds an empty store; a null read
// means the table is not migrated yet (Unavailable 503). Compare Command.Version to the stored
// Version, 409 on mismatch. On match, SetScopeInstructions (trimmed) then UpdateAsync. The handler does not touch
// the scope mode, the assistant name, the key mode, or authentication policy. A concurrent
// Update throws ConcurrencyConflictException, the same 409.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using static TimeWarp.Architecture.Features.Settings.UpdateAssistantScopeInstructions;

public sealed class UpdateAssistantScopeInstructions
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

      siteSettings.SetScopeInstructions(command.ScopeInstructions);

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
      return new Response(currentSiteSettings.ScopeInstructions, currentSiteSettings.Version);
    }
  }
}
