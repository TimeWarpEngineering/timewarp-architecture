#region Purpose
// Opt an HttpClient into outbound Web Bot Auth signatures.
#endregion

#region Design
// AddWebBotAuthSigning only attaches the handler. WebServerSettings already registers
// WebBotAuthOptions, the validator, and WebBotAuthKeySource, so the directory works even when
// no client opts in. The built-in service-discovery clients in WebServerHttpClients do not call
// this. A feature that sends agent or webhook calls does:
// services.AddHttpClient("webhook").AddWebBotAuthSigning().
// The handler is transient, matching IdentitySessionCookieForwardingHandler.
#endregion

namespace TimeWarp.Architecture.WebBotAuth;

public static class WebBotAuthSigningExtensions
{
  public static IHttpClientBuilder AddWebBotAuthSigning(this IHttpClientBuilder httpClientBuilder)
  {
    ArgumentNullException.ThrowIfNull(httpClientBuilder);
    httpClientBuilder.Services.TryAddTransient<WebBotAuthSigningHandler>();
    return httpClientBuilder.AddHttpMessageHandler<WebBotAuthSigningHandler>();
  }
}
