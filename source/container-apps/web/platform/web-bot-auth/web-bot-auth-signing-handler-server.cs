#region Purpose
// Signs one outbound HttpClient request with Web Bot Auth (RFC 9421, Ed25519).
#endregion

#region Design
// Opt in with AddWebBotAuthSigning. The built-in service-discovery clients do not.
// Signature-Agent is the configured AgentOrigin, otherwise the inbound request's public origin
// (LinkPreview.ResolveOrigin, scheme and authority only). A background call has no inbound
// request, so it needs AgentOrigin. The covered @authority is the outbound request URI, not that
// origin. Missing key, missing origin, or a relative RequestUri throws before SendAsync, so the
// request is not sent unsigned. Existing Signature, Signature-Input, and Signature-Agent values
// are replaced. TimeProvider supplies created, so a test can freeze it.
#endregion

namespace TimeWarp.Architecture.WebBotAuth;

public sealed class WebBotAuthSigningHandler : DelegatingHandler
{
  private readonly WebBotAuthKeySource WebBotAuthKeySource;
  private readonly IOptions<WebBotAuthOptions> WebBotAuthOptions;
  private readonly IOptions<SiteMetadata> SiteMetadataOptions;
  private readonly IHttpContextAccessor HttpContextAccessor;
  private readonly TimeProvider TimeProvider;

  public WebBotAuthSigningHandler(
    WebBotAuthKeySource webBotAuthKeySource,
    IOptions<WebBotAuthOptions> webBotAuthOptions,
    IOptions<SiteMetadata> siteMetadataOptions,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider timeProvider)
  {
    ArgumentNullException.ThrowIfNull(webBotAuthKeySource);
    ArgumentNullException.ThrowIfNull(webBotAuthOptions);
    ArgumentNullException.ThrowIfNull(siteMetadataOptions);
    ArgumentNullException.ThrowIfNull(httpContextAccessor);
    ArgumentNullException.ThrowIfNull(timeProvider);
    WebBotAuthKeySource = webBotAuthKeySource;
    WebBotAuthOptions = webBotAuthOptions;
    SiteMetadataOptions = siteMetadataOptions;
    HttpContextAccessor = httpContextAccessor;
    TimeProvider = timeProvider;
  }

  internal void Apply(HttpRequestMessage httpRequestMessage)
  {
    ArgumentNullException.ThrowIfNull(httpRequestMessage);
    WebBotAuthKey? webBotAuthKey = WebBotAuthKeySource.CurrentWebBotAuthKey;
    if (webBotAuthKey is null)
    {
      throw new InvalidOperationException(
        "Web Bot Auth has no signing key. Set WebBotAuthOptions:PrivateKeyPem, PrivateKeyPemPath, or PrivateKeyJwk.");
    }

    string? agentOrigin = WebBotAuthSignature.ResolveAgentOrigin(
      WebBotAuthOptions.Value,
      SiteMetadataOptions.Value,
      HttpContextAccessor.HttpContext);
    if (agentOrigin is null)
    {
      throw new InvalidOperationException(
        "Web Bot Auth has no agent origin. Set WebBotAuthOptions:AgentOrigin to the https origin that serves /.well-known/http-message-signatures-directory.");
    }

    if (httpRequestMessage.RequestUri is not { IsAbsoluteUri: true } requestUri)
    {
      throw new InvalidOperationException("Web Bot Auth can only sign a request with an absolute URI.");
    }

    WebBotAuthSignature.RequestComponents requestComponents = WebBotAuthSignature.SignRequest(
      webBotAuthKey,
      requestUri,
      agentOrigin,
      TimeProvider.GetUtcNow().ToUnixTimeSeconds());
    httpRequestMessage.Headers.Remove("Signature-Agent");
    httpRequestMessage.Headers.Remove("Signature-Input");
    httpRequestMessage.Headers.Remove("Signature");
    httpRequestMessage.Headers.TryAddWithoutValidation("Signature-Agent", requestComponents.SignatureAgent);
    httpRequestMessage.Headers.TryAddWithoutValidation("Signature-Input", requestComponents.SignatureInput);
    httpRequestMessage.Headers.TryAddWithoutValidation("Signature", requestComponents.Signature);
  }

  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    Apply(request);
    return base.SendAsync(request, cancellationToken);
  }
}
