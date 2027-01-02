#region Purpose
// SPA client for the first-party WebAuthn passkey register/authenticate/session ceremonies.
#endregion

#region Design
// Task 104-016: both the product Login page and the technical Passkeys demo need the same
// options → browser credential → complete → session flow. Centralising it here keeps the
// ceremony payload mapping (JSON field names ↔ Complete* command shapes) and error formatting
// in one place rather than duplicating across razor code-behinds.
// Injects IWebServerApiService (real BFF or mock fallback) and IJSRuntime. Task 200: passkey
// browser calls go through WebAuthnJsModule (IJSRuntime import of ./js/features/web-authn.js
// named exports) so Login does not require window.Spa. Mock mode has no GetMockResponseFactory
// on ceremony contracts, so MockWebApiService falls through to a 501 SharedProblemDetails —
// callers report that SharedProblemDetails through NotificationState.ReportProblem (task 247:
// no page-local formatting or bars).
// Cookie session is set by the server on complete; this client only reads IsAuthenticated via
// GetCurrentSession. No profile fields are collected or required.
// Task 350: every completion that ISSUES the session (CompletePasskeyRegistration,
// CompletePasskeyAuthentication, CompleteEntraBootstrapExisting, CompleteEntraBootstrapCreate) goes
// out through the browser — HttpApiService over BrowserFetchHttpMessageHandler (web-authn.js
// SendJson, credentials: "include"), the origin root as BaseAddress in both render modes so tenant paths stay out of API requests.
// Under InteractiveServer, IWebServerApiService is web-server's own self-call HttpClient, so the
// session Set-Cookie landed server-side and the user was never signed in. One path for both modes
// keeps a single tested route; WASM just trades HttpClient's fetch for the module's fetch. Start
// calls and GetCurrentSession stay on IWebServerApiService (they issue nothing; the challenge is
// server-side). The circuit's auth state is fixed for its lifetime, so the action handlers finish a
// successful completion with NavigateTo(..., forceLoad: true): the next request carries the cookie.
// Option A (one-time ticket redeemed by a browser-protocol endpoint) was rejected: more machinery
// plus replay/expiry rules for the same outcome. The ceremony still runs through the mediator
// handler behind the contract route; nothing is duplicated server-side.
// By default, successful completion notifies IdentitySessionAuthenticationStateProvider.
// StayOnPage passes notifySession: false. CeremonyCompletedHandler notifies the provider
// after action tracking ends so a principal change can safely reset the store.
// Task 165: AuthenticateAsync/RegisterAsync accept preferHybrid — when true, the JS bridge sets
// WebAuthn hints to ["hybrid"] so Chrome prioritizes nearby-device / QR UI (server options already
// include client-device+hybrid soft hints for the default path).
// Task 169: credential management HTTP (GetCredentials / AddPasskey / RevokeCredential) lives on
// CredentialsState ActionSets — not this client. Settings must not call ApiService via ceremony.
// Task 551: browser ceremony failures return PasskeyCeremonyFailure as the third OneOf branch so
// every state action maps DOMException.name to notifications and telemetry in one place.
// [SideEffectService] (task 265): components never call this directly — TWA0026; action handlers do.
// Task 629: a "Host not allowed" problem (PasskeyHostDefaults.HostNotAllowedProblemType) is
// rewritten here, the one place every ceremony's problem passes, into a message that names the
// host this page is on (NavigationManager.BaseUri, the browser's host, so the public name a proxy
// served). The server never echoes the host. In Development (the problem's development flag) the
// message also prints the Ingress:PublicUrl user-secrets command; elsewhere it names no setting.
// CompleteInBrowserAsync: Settings credential list/add/revoke HTTP lives on CredentialsState. This
// client is the WebAuthn ceremony helper for Login / Passkeys demo only. Session-issuing
// completions: the browser sends the request so it receives the Set-Cookie.
#endregion

namespace TimeWarp.Architecture.Services;

[SideEffectService]
public sealed class PasskeyCeremonyClient
{
  private readonly IWebServerApiService ApiServiceWebServerApiService;
  private readonly IJSRuntime JsRuntime;
  private readonly AuthenticationStateProvider AuthenticationStateProvider;
  private readonly NavigationManager NavigationManager;
  private readonly JsonSerializerOptions JsonSerializerOptions;

  public PasskeyCeremonyClient
  (
    IWebServerApiService webServerApiService,
    IJSRuntime jsRuntime,
    AuthenticationStateProvider authenticationStateProvider,
    NavigationManager navigationManager,
    IOptions<JsonSerializerOptions> jsonSerializerOptions
  )
  {
    ApiServiceWebServerApiService = webServerApiService;
    JsRuntime = jsRuntime;
    AuthenticationStateProvider = authenticationStateProvider;
    NavigationManager = navigationManager;
    JsonSerializerOptions = jsonSerializerOptions.Value;
  }

  public async Task<OneOf<CompletePasskeyRegistration.Response, SharedProblemDetails, PasskeyCeremonyFailure>> RegisterAsync
  (
    CancellationToken cancellationToken,
    bool preferHybrid = false,
    bool notifySession = true
  )
  {
    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> startResult =
      await ApiServiceWebServerApiService.GetResponse<StartPasskeyRegistration.Response>
      (
        new StartPasskeyRegistration.Command(),
        cancellationToken
      );

    if (!startResult.IsT0)
    {
      return ToProblem(startResult);
    }

    OneOf<string, PasskeyCeremonyFailure> credentialResult =
      await WebAuthnJsModule.CreateCredentialAsync
      (
        JsRuntime,
        startResult.AsT0.OptionsJson,
        preferHybrid,
        cancellationToken
      );

    if (credentialResult.IsT1)
    {
      return credentialResult.AsT1 with { FallbackOrigin = startResult.AsT0.FallbackOrigin };
    }

    using var jsonDocument = JsonDocument.Parse(credentialResult.AsT0);
    JsonElement root = jsonDocument.RootElement;

    CompletePasskeyRegistration.Command completeCommand = new()
    {
      CredentialId = root.GetProperty("credentialId").GetString()!,
      ClientDataJson = root.GetProperty("clientDataJson").GetString()!,
      AttestationObject = root.GetProperty("attestationObject").GetString()!,
      AuthenticatorAttachment = ReadOptionalString(root, "authenticatorAttachment"),
      Transports = ReadOptionalStrings(root, "transports")
    };

    OneOf<CompletePasskeyRegistration.Response, FileResponse, SharedProblemDetails> completeResult =
      await CompleteInBrowserAsync<CompletePasskeyRegistration.Response>(completeCommand, cancellationToken);

    if (completeResult.IsT0)
    {
      if (notifySession)
      {
        NotifyIdentitySessionIfNeeded();
      }

      return completeResult.AsT0;
    }

    return ToProblem(completeResult);
  }

  public async Task<OneOf<CompletePasskeyAuthentication.Response, SharedProblemDetails, PasskeyCeremonyFailure>> AuthenticateAsync
  (
    CancellationToken cancellationToken,
    bool preferHybrid = false,
    bool notifySession = true
  )
  {
    OneOf<StartPasskeyAuthentication.Response, FileResponse, SharedProblemDetails> startResult =
      await ApiServiceWebServerApiService.GetResponse<StartPasskeyAuthentication.Response>
      (
        new StartPasskeyAuthentication.Command(),
        cancellationToken
      );

    if (!startResult.IsT0)
    {
      return ToProblem(startResult);
    }

    OneOf<string, PasskeyCeremonyFailure> assertionResult =
      await WebAuthnJsModule.GetCredentialAsync
      (
        JsRuntime,
        startResult.AsT0.OptionsJson,
        preferHybrid,
        cancellationToken
      );

    if (assertionResult.IsT1)
    {
      return assertionResult.AsT1 with { FallbackOrigin = startResult.AsT0.FallbackOrigin };
    }

    using var jsonDocument = JsonDocument.Parse(assertionResult.AsT0);
    JsonElement root = jsonDocument.RootElement;

    CompletePasskeyAuthentication.Command completeCommand = new()
    {
      CredentialId = root.GetProperty("credentialId").GetString()!,
      ClientDataJson = root.GetProperty("clientDataJson").GetString()!,
      AuthenticatorData = root.GetProperty("authenticatorData").GetString()!,
      Signature = root.GetProperty("signature").GetString()!,
      UserHandle = root.TryGetProperty("userHandle", out JsonElement userHandleElement)
        && userHandleElement.ValueKind == JsonValueKind.String
          ? userHandleElement.GetString()
          : null
    };

    OneOf<CompletePasskeyAuthentication.Response, FileResponse, SharedProblemDetails> completeResult =
      await CompleteInBrowserAsync<CompletePasskeyAuthentication.Response>(completeCommand, cancellationToken);

    if (completeResult.IsT0)
    {
      if (notifySession)
      {
        NotifyIdentitySessionIfNeeded();
      }

      return completeResult.AsT0;
    }

    return ToProblem(completeResult);
  }

  public async Task<OneOf<CompleteEntraBootstrapExisting.Response, SharedProblemDetails, PasskeyCeremonyFailure>> CompleteEntraChoiceExistingAsync
  (
    CancellationToken cancellationToken,
    bool preferHybrid = false
  )
  {
    OneOf<StartPasskeyAuthentication.Response, FileResponse, SharedProblemDetails> startResult =
      await ApiServiceWebServerApiService.GetResponse<StartPasskeyAuthentication.Response>
      (
        new StartPasskeyAuthentication.Command(),
        cancellationToken
      );

    if (!startResult.IsT0)
    {
      return ToProblem(startResult);
    }

    OneOf<string, PasskeyCeremonyFailure> assertionResult =
      await WebAuthnJsModule.GetCredentialAsync
      (
        JsRuntime,
        startResult.AsT0.OptionsJson,
        preferHybrid,
        cancellationToken
      );

    if (assertionResult.IsT1)
    {
      return assertionResult.AsT1 with { FallbackOrigin = startResult.AsT0.FallbackOrigin };
    }

    using var jsonDocument = JsonDocument.Parse(assertionResult.AsT0);
    JsonElement root = jsonDocument.RootElement;

    CompleteEntraBootstrapExisting.Command completeCommand = new()
    {
      CredentialId = root.GetProperty("credentialId").GetString()!,
      ClientDataJson = root.GetProperty("clientDataJson").GetString()!,
      AuthenticatorData = root.GetProperty("authenticatorData").GetString()!,
      Signature = root.GetProperty("signature").GetString()!,
      UserHandle = root.TryGetProperty("userHandle", out JsonElement userHandleElement)
        && userHandleElement.ValueKind == JsonValueKind.String
          ? userHandleElement.GetString()
          : null
    };

    OneOf<CompleteEntraBootstrapExisting.Response, FileResponse, SharedProblemDetails> completeResult =
      await CompleteInBrowserAsync<CompleteEntraBootstrapExisting.Response>(completeCommand, cancellationToken);

    if (completeResult.IsT0)
    {
      NotifyIdentitySessionIfNeeded();
      return completeResult.AsT0;
    }

    return ToProblem(completeResult);
  }

  public async Task<OneOf<CompleteEntraBootstrapCreate.Response, SharedProblemDetails>> CompleteEntraChoiceCreateAsync(
    CancellationToken cancellationToken)
  {
    OneOf<CompleteEntraBootstrapCreate.Response, FileResponse, SharedProblemDetails> completeResult =
      await CompleteInBrowserAsync<CompleteEntraBootstrapCreate.Response>(
        new CompleteEntraBootstrapCreate.Command(),
        cancellationToken);

    if (completeResult.IsT0)
    {
      NotifyIdentitySessionIfNeeded();
      return completeResult.AsT0;
    }

    return ToProblem(completeResult);
  }

  public async Task<bool?> GetIsAuthenticatedAsync(CancellationToken cancellationToken)
  {
    OneOf<GetCurrentSession.Response, FileResponse, SharedProblemDetails> sessionResult =
      await ApiServiceWebServerApiService.GetResponse<GetCurrentSession.Response>(new GetCurrentSession.Query(), cancellationToken);

    return sessionResult.IsT0 ? sessionResult.AsT0.IsAuthenticated : null;
  }

  private async Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> CompleteInBrowserAsync<TResponse>(
    IApiRequest apiRequest,
    CancellationToken cancellationToken)
    where TResponse : class
  {
    using var browserFetchHttpMessageHandler = new BrowserFetchHttpMessageHandler(JsRuntime);
    using var httpClient = new HttpClient(browserFetchHttpMessageHandler, disposeHandler: false)
    {
      BaseAddress = NavigationManager.ToAbsoluteUri("/")
    };
    var browserHttpApiService = new HttpApiService(httpClient, JsonSerializerOptions);
    return await browserHttpApiService.GetResponse<TResponse>(apiRequest, cancellationToken);
  }

  private void NotifyIdentitySessionIfNeeded()
  {
    if (AuthenticationStateProvider is IdentitySessionAuthenticationStateProvider identitySessionAuthenticationStateProvider)
    {
      identitySessionAuthenticationStateProvider.NotifySessionChanged();
    }
  }

  private SharedProblemDetails ToProblem<TResponse>(
    OneOf<TResponse, FileResponse, SharedProblemDetails> result)
    where TResponse : class =>
    result.IsT2
      ? DescribeHostNotAllowed(result.AsT2)
      : new SharedProblemDetails
      {
        Status = 500,
        Title = "Unexpected response",
        Detail = "An unexpected response was received from the identity service."
      };

  private SharedProblemDetails DescribeHostNotAllowed(SharedProblemDetails sharedProblemDetails)
  {
    if (!PasskeyHostDefaults.IsHostNotAllowed(sharedProblemDetails))
    {
      return sharedProblemDetails;
    }

    string host = new Uri(NavigationManager.BaseUri).IdnHost;
    bool development = PasskeyHostDefaults.IsDevelopment(sharedProblemDetails);
    return new SharedProblemDetails
    {
      Type = sharedProblemDetails.Type,
      Status = sharedProblemDetails.Status,
      Title = PasskeyHostDefaults.NotAllowedTitle(host),
      Detail = PasskeyHostDefaults.NotAllowedBody(host, development)
    };
  }

  private static string? ReadOptionalString(JsonElement root, string propertyName) =>
    root.TryGetProperty(propertyName, out JsonElement element) && element.ValueKind == JsonValueKind.String
      ? element.GetString()
      : null;

  private static List<string>? ReadOptionalStrings(JsonElement root, string propertyName)
  {
    if (!root.TryGetProperty(propertyName, out JsonElement element) || element.ValueKind != JsonValueKind.Array)
    {
      return null;
    }

    List<string> values = [];
    foreach (JsonElement item in element.EnumerateArray())
    {
      if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } value)
      {
        values.Add(value);
      }
    }

    return values.Count == 0 ? null : values;
  }
}
