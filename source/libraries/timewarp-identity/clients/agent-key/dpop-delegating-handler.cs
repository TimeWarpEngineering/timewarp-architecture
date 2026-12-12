#region Purpose
// HttpMessageHandler that attaches an RFC 9449 DPoP header to each outbound request using the agent key.
#endregion

#region Design
// HttpClient has already combined BaseAddress with a relative RequestUri before this handler
// runs, so RequestUri is absolute and Htu can take it directly. The handler does not dispose
// AgentKeyPair unless OwnsAgentKeyPair is true (the BoundAgentHttp test helper owns a pair
// created from IntegrationSoftwareAgentKey). Authorization stays on the request; this only
// writes DPoP. The two-argument constructor sets no inner handler: the caller sets InnerHandler
// (or uses the overload that takes one), so no default HttpClientHandler is built and then
// dropped unowned.
#endregion

namespace TimeWarp.Identity;

public sealed class DPoPDelegatingHandler : DelegatingHandler
{
  private readonly AgentKeyPair AgentKeyPair;
  private readonly string AccessToken;
  private readonly bool OwnsAgentKeyPair;
  private readonly TimeProvider TimeProvider;

  public DPoPDelegatingHandler(
    AgentKeyPair agentKeyPair,
    string accessToken,
    bool ownsAgentKeyPair = false,
    TimeProvider? timeProvider = null)
  {
    ArgumentNullException.ThrowIfNull(agentKeyPair);
    ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
    AgentKeyPair = agentKeyPair;
    AccessToken = accessToken;
    OwnsAgentKeyPair = ownsAgentKeyPair;
    TimeProvider = timeProvider ?? TimeProvider.System;
  }

  public DPoPDelegatingHandler(
    AgentKeyPair agentKeyPair,
    string accessToken,
    HttpMessageHandler innerHttpMessageHandler,
    bool ownsAgentKeyPair = false,
    TimeProvider? timeProvider = null)
    : this(agentKeyPair, accessToken, ownsAgentKeyPair, timeProvider)
  {
    ArgumentNullException.ThrowIfNull(innerHttpMessageHandler);
    InnerHandler = innerHttpMessageHandler;
  }

  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(request);
    if (request.RequestUri?.IsAbsoluteUri != true)
    {
      throw new InvalidOperationException("DPoP requires an absolute request URI.");
    }

    string proof = DPoPProof.Create(
      AgentKeyPair,
      request.Method.Method,
      DPoPProof.Htu(request.RequestUri),
      AccessToken,
      TimeProvider);
    request.Headers.Remove(DPoPProof.HeaderName);
    request.Headers.TryAddWithoutValidation(DPoPProof.HeaderName, proof);
    return base.SendAsync(request, cancellationToken);
  }

  protected override void Dispose(bool disposing)
  {
    if (disposing && OwnsAgentKeyPair)
    {
      AgentKeyPair.Dispose();
    }

    base.Dispose(disposing);
  }
}
