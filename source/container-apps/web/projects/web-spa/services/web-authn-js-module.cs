#region Purpose
// On-demand IJSRuntime import of web-authn.js named exports so passkey ceremonies do not require window.Spa.
#endregion

#region Design
// Task 200: Login and Settings used Spa.WebAuthn.* string identifiers. Blazor resolves those on
// window.Spa, which exists only when the host JS initializer list includes Web.Spa. A stale
// web-server.modules.json omitted that initializer and /Login threw "'Spa' was undefined" on both
// passkey buttons. import("./js/features/web-authn.js") loads the same named exports (CreateCredential /
// GetCredential) without the global. Specifier "./js/features/web-authn.js" resolves via
// <base href="/" /> to /js/features/web-authn.js on every route; MapStaticAssets serves
// the unfingerprinted path (and a fingerprinted twin). No <ImportMap /> in App.razor.
// The Counter demo's JS button (onclick → Spa.Counter.*) still uses the initializer; this helper
// is passkey-only.
// Task 350: SendJsonAsync is the browser fetch leg BrowserFetchHttpMessageHandler uses for
// session-issuing ceremony completions, so the Set-Cookie lands in the browser in every render mode.
// Task 551: CreateCredentialAsync and GetCredentialAsync deserialize the typed WebAuthnCeremonyResult
// from web-authn.ts and return OneOf<string, PasskeyCeremonyFailure> so every caller handles browser
// failures without catching raw JSException text. A JSException during module import or interop also
// maps to PasskeyCeremonyFailure rather than leaking raw browser strings to notifications.
// Dispose the module reference after each call — the ES module stays cached in the browser.
// [SideEffectService] (task 265): components never call this directly — TWA0026; action handlers do.
#endregion

namespace TimeWarp.Architecture.Services;

[SideEffectService]
internal static class WebAuthnJsModule
{
  internal const string Specifier = "./js/features/web-authn.js";

  internal sealed class BrowserCeremonyResult
  {
    public bool Ok { get; set; }
    public string? CredentialJson { get; set; }
    public string? Name { get; set; }
    public string? Message { get; set; }
  }

  internal static Task<OneOf<string, PasskeyCeremonyFailure>> CreateCredentialAsync
  (
    IJSRuntime jsRuntime,
    string optionsJson,
    bool preferHybrid,
    CancellationToken cancellationToken
  ) =>
    InvokeCeremonyAsync(jsRuntime, "CreateCredential", cancellationToken, optionsJson, preferHybrid);

  internal static Task<OneOf<string, PasskeyCeremonyFailure>> GetCredentialAsync
  (
    IJSRuntime jsRuntime,
    string optionsJson,
    bool preferHybrid,
    CancellationToken cancellationToken
  ) =>
    InvokeCeremonyAsync(jsRuntime, "GetCredential", cancellationToken, optionsJson, preferHybrid);

  internal static Task<string> SendJsonAsync
  (
    IJSRuntime jsRuntime,
    string method,
    string url,
    string? bodyJson,
    CancellationToken cancellationToken
  ) =>
    InvokeStringAsync(jsRuntime, "SendJson", cancellationToken, method, url, bodyJson);

  private static async Task<OneOf<string, PasskeyCeremonyFailure>> InvokeCeremonyAsync
  (
    IJSRuntime jsRuntime,
    string exportName,
    CancellationToken cancellationToken,
    params object?[] arguments
  )
  {
    IJSObjectReference? moduleJSObjectReference = null;
    try
    {
      moduleJSObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>
      (
        "import",
        cancellationToken,
        Specifier
      );
      BrowserCeremonyResult? browserCeremonyResult = await moduleJSObjectReference.InvokeAsync<BrowserCeremonyResult?>
      (
        exportName,
        cancellationToken,
        arguments
      );

      if (browserCeremonyResult is { Ok: true, CredentialJson: { Length: > 0 } credentialJson })
      {
        return credentialJson;
      }

      if (browserCeremonyResult is { Ok: false })
      {
        return PasskeyCeremonyFailure.Create(browserCeremonyResult.Name, browserCeremonyResult.Message);
      }

      return PasskeyCeremonyFailure.Create
      (
        PasskeyCeremonyFailure.UnknownErrorName,
        "The browser returned no passkey ceremony result."
      );
    }
    catch (JSException jsException)
    {
      return PasskeyCeremonyFailure.Create("JSException", jsException.Message);
    }
    catch (JSDisconnectedException jsDisconnectedException)
    {
      throw new InvalidOperationException("The browser circuit disconnected during the passkey ceremony.", jsDisconnectedException);
    }
    finally
    {
      if (moduleJSObjectReference is not null)
      {
        try
        {
          await moduleJSObjectReference.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
      }
    }
  }

  private static async Task<string> InvokeStringAsync
  (
    IJSRuntime jsRuntime,
    string exportName,
    CancellationToken cancellationToken,
    params object?[] arguments
  )
  {
    IJSObjectReference? moduleJSObjectReference = null;
    try
    {
      moduleJSObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>
      (
        "import",
        cancellationToken,
        Specifier
      );
      return await moduleJSObjectReference.InvokeAsync<string>
      (
        exportName,
        cancellationToken,
        arguments
      );
    }
    catch (JSDisconnectedException jsDisconnectedException)
    {
      throw new InvalidOperationException("The browser circuit disconnected during the passkey ceremony.", jsDisconnectedException);
    }
    finally
    {
      if (moduleJSObjectReference is not null)
      {
        try
        {
          await moduleJSObjectReference.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
      }
    }
  }
}
