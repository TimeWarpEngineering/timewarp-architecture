#region Purpose
// Supply scripted settings, tenant and sign-in responses for authentication page tests.
#endregion

namespace AuthenticationPageDraft_;

internal sealed class ScriptedWebServer : IWebServerApiService
{
  public GetSiteSettings.Response? SettingsResponse { get; set; }

  public UpdateAssistantName.Response? RenamedResponse { get; set; }

  public UpdateSiteSettings.Response? SavedResponse { get; set; }

  public IReadOnlyList<ResolveEntraTenant.Response> Lookups { get; set; } = [];

  public int LookupCalls { get; private set; }

  public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
  (
    IApiRequest apiRequest,
    CancellationToken cancellationToken
  ) where TResponse : class
  {
    _ = apiRequest;
    _ = cancellationToken;
    object? outcome = null;
    if (typeof(TResponse) == typeof(GetSiteSettings.Response))
    {
      outcome = SettingsResponse;
    }
    else if (typeof(TResponse) == typeof(UpdateAssistantName.Response))
    {
      outcome = RenamedResponse;
    }
    else if (typeof(TResponse) == typeof(UpdateSiteSettings.Response))
    {
      outcome = SavedResponse;
    }
    else if (typeof(TResponse) == typeof(GetSignInMethods.Response))
    {
      outcome = new GetSignInMethods.Response([SignInMethod.Passkey], directorySyncAvailable: SavedResponse?.EntraSignInEnabled == true);
    }
    else if (typeof(TResponse) == typeof(ResolveEntraTenant.Response))
    {
      outcome = Lookups[LookupCalls];
      LookupCalls++;
    }

    OneOf<TResponse, FileResponse, SharedProblemDetails> result = outcome switch
    {
      TResponse response => response,
      _ => new SharedProblemDetails { Status = 500, Title = $"No scripted outcome for {typeof(TResponse).Name}." },
    };
    return Task.FromResult(result);
  }
}
