#region Purpose
// In-proc SPA ServiceProvider for CredentialsState facts: TimeWarp.State + a scripted
// IWebServerApiService + a fixed signed-in AuthenticationStateProvider. No Aspire host.
#endregion

#region Design
// C-create (co-located Jaribu runfiles default): these facts substitute IWebServerApiService so
// GetCredentials can answer with a chosen credential mix (passkey + agent key, one active, …)
// and RevokeCredential can "remove" a row from the next snapshot — the closed-box
// AspireSpaTestApplication cannot script the server. FetchCredentials / RevokeCredential handlers
// take an AuthenticationStateProvider, and ApiHandler silently drops actions from anonymous
// users, so the provider must answer with an authenticated principal carrying a Guid "sub".
// TimeWarp.State.Plus is included so [TrackAction] can resolve ActionTrackingState (same as
// AspireSpaTestApplication). Scripted is a singleton so SpaTestScope sees the same instance
// the handlers resolve.
// CredentialsSpaTestApplication: Fully qualified: TimeWarp.Architecture.Services is a global using only when the api template flag is on; IWebServerApiService is the BFF client and exists without api.
#endregion

namespace TimeWarp.Architecture.Web.Spa.Integration.Tests.Features.Identity;

using static TimeWarp.Architecture.Features.Identity.GetCredentials;
using CredentialRules = TimeWarp.Architecture.Features.Identity.Application.CredentialRules;

internal sealed class CredentialsSpaTestApplication : ISpaTestApplication, IDisposable
{
  public IServiceProvider ServiceProvider { get; }
  public ScriptedCredentialsApiService ScriptedCredentialsApiService { get; }

  public CredentialsSpaTestApplication()
  {
    ScriptedCredentialsApiService = new ScriptedCredentialsApiService();
    ServiceCollection serviceCollection = new();

    serviceCollection.AddLogging();
    serviceCollection.AddWebSpaGeneratedMediator();
    serviceCollection.AddTimeWarpState
    (
      timeWarpStateOptions =>
      {
        timeWarpStateOptions.Assemblies =
        [
          typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
          typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
        ];
      }
    );
    serviceCollection.AddTimeWarpStateBlazor();

    serviceCollection.AddTimeWarpStatePersistence();

    serviceCollection.AddSingleton<TimeWarp.Architecture.Services.IWebServerApiService>(ScriptedCredentialsApiService);
    serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new SignedInAuthenticationStateProvider());

    IJSRuntime fakeJsRuntime = FakeItEasy.A.Fake<IJSRuntime>();
    serviceCollection.AddScoped(_ => fakeJsRuntime);

    ServiceProvider = serviceCollection.BuildServiceProvider();
  }

  public void Dispose()
  {
    if (ServiceProvider is IDisposable disposable)
    {
      disposable.Dispose();
    }
  }

  private sealed class SignedInAuthenticationStateProvider : AuthenticationStateProvider
  {
    private static readonly PrincipalId UserPrincipalId = PrincipalId.New();

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
      ClaimsIdentity claimsIdentity = new([new Claim("sub", UserPrincipalId.ToString())], authenticationType: "test");
      return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(claimsIdentity)));
    }
  }
}

internal sealed class ScriptedCredentialsApiService : TimeWarp.Architecture.Services.IWebServerApiService
{
  public List<CredentialSummary> Credentials { get; } = [];
  public List<IApiRequest> Requests { get; } = [];
  public bool? CanRevokeOverride { get; set; }
  public bool Microsoft365Offered { get; set; }
  public bool CanAddPasskey { get; set; } = true;

  public void Reset()
  {
    Credentials.Clear();
    Requests.Clear();
    CanRevokeOverride = null;
    Microsoft365Offered = false;
    CanAddPasskey = true;
  }

  public Response List(bool includeRevoked)
  {
    CredentialSummary[] active = [.. Credentials.Where(static credentialSummary => credentialSummary.IsActive)];
    bool canRevoke = CanRevokeOverride ?? CredentialRules.CanRevoke(active.Length);
    IEnumerable<CredentialSummary> visible = includeRevoked ? Credentials : active;
    return new Response
    (
      [.. visible.Select(credentialSummary => WithFlags(credentialSummary, canRevoke: canRevoke && credentialSummary.IsActive, canRename: credentialSummary.IsActive))],
      CredentialRules.CanLinkMicrosoft365(Microsoft365Offered, active.Select(static credentialSummary => credentialSummary.CredentialType)),
      CanAddPasskey
    );
  }

  private static CredentialSummary WithFlags(CredentialSummary rowCredentialSummary, bool canRevoke, bool canRename) =>
    new(rowCredentialSummary.CredentialId, rowCredentialSummary.CredentialType, rowCredentialSummary.Label, rowCredentialSummary.Nickname, rowCredentialSummary.CreatedAt, rowCredentialSummary.RevokedAt, rowCredentialSummary.IsActive, rowCredentialSummary.RegisteredWith, rowCredentialSummary.Fingerprint, rowCredentialSummary.LastUsedAt, rowCredentialSummary.AccountHint, canRevoke, canRename);

  public static CredentialSummary Active(CredentialType credentialType, string label) =>
    new(CredentialId.New(), credentialType, label, nickname: null, DateTimeOffset.UtcNow.AddDays(-1), revokedAt: null, isActive: true, RegisteredWith.UnknownRegisteredWith, fingerprint: "0123abcd");

  public static CredentialSummary Revoked(CredentialType credentialType, string label) =>
    new(CredentialId.New(), credentialType, label, nickname: null, DateTimeOffset.UtcNow.AddDays(-2), revokedAt: DateTimeOffset.UtcNow.AddDays(-1), isActive: false, RegisteredWith.UnknownRegisteredWith, fingerprint: "0123abcd");

  public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
  (
    IApiRequest apiRequest,
    CancellationToken cancellationToken
  ) where TResponse : class
  {
    _ = cancellationToken;
    Requests.Add(apiRequest);

    switch (apiRequest)
    {
      case Query query:
        {
          if (List(query.IncludeRevoked) is TResponse listResponse)
          {
            return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(listResponse);
          }

          break;
        }

      case RevokeCredential.Command command:
        {
          int index = Credentials.FindIndex(credentialSummary => credentialSummary.CredentialId == command.CredentialId);
          if (index >= 0)
          {
            CredentialSummary rowCredentialSummary = Credentials[index];
            Credentials[index] = new CredentialSummary(rowCredentialSummary.CredentialId, rowCredentialSummary.CredentialType, rowCredentialSummary.Label, rowCredentialSummary.Nickname, rowCredentialSummary.CreatedAt, DateTimeOffset.UtcNow, isActive: false, rowCredentialSummary.RegisteredWith, rowCredentialSummary.Fingerprint, rowCredentialSummary.LastUsedAt);
          }

          if (new RevokeCredential.Response() is TResponse revokeResponse)
          {
            return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(revokeResponse);
          }

          break;
        }

      case RenameCredential.Command command:
        {
          int index = Credentials.FindIndex(credentialSummary => credentialSummary.CredentialId == command.CredentialId);
          if (index >= 0)
          {
            CredentialSummary credentialSummary = Credentials[index];
            Credentials[index] = new CredentialSummary(credentialSummary.CredentialId, credentialSummary.CredentialType, credentialSummary.Label, command.Nickname.Trim(), credentialSummary.CreatedAt, credentialSummary.RevokedAt, credentialSummary.IsActive, credentialSummary.RegisteredWith, credentialSummary.Fingerprint, credentialSummary.LastUsedAt);
          }

          if (new RenameCredential.Response() is TResponse renameResponse)
          {
            return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(renameResponse);
          }

          break;
        }

      default:
        break;
    }

    throw new InvalidOperationException($"No scripted response for {apiRequest.GetType()} → {typeof(TResponse)}.");
  }
}
