#region Purpose
// RFC 9421 signature base and the Signature, Signature-Input, and Signature-Agent header values.
#endregion

#region Design
// Covered component lines each end with LF. The @signature-params line does not (RFC 9421 section 2.5).
// Outbound components are @authority (the target URI) and signature-agent (the raw header value, which
// is a quoted https origin). There is no sf parameter: Cloudflare rejects sf, bs, key, and req on a
// request component. Parameters follow the task order: created, expires, keyid, alg="ed25519",
// tag="web-bot-auth". The label is sig1. The signature is standard base64 inside an RFC 8941 byte
// sequence (:...:). Ed25519 signs the raw signature-base bytes with no prehash (RFC 9421 section 3.3.6).
// The directory response covers "@authority";req and tag="http-message-signatures-directory".
// It has no Signature-Agent header. keyid and the JWK kid are the same string. Nonce is omitted.
// Lifetime is 60 seconds. @authority is the lowercase host, with a non-default port, in punycode.
// keyid escapes \ and " for an RFC 8941 string. The base is ASCII because keyid is the base64url
// thumbprint.
// ResolveAgentOrigin order: WebBotAuthOptions:AgentOrigin, then SiteMetadata:BaseUrl (scheme and
// authority only), then the inbound request's public origin only when allowRequestOrigin is true.
// The handler passes true only in Development and Testing: the inbound Host and X-Forwarded-Host
// are client-controlled, and a forged Signature-Agent would reach a third party in a request this
// app's key signed (review round 1 M2).
#endregion

namespace TimeWarp.Architecture.WebBotAuth;

internal static class WebBotAuthSignature
{
  internal const string Label = "sig1";
  internal const string Algorithm = "ed25519";
  internal const string RequestTag = "web-bot-auth";
  internal const string DirectoryTag = "http-message-signatures-directory";
  internal const int LifetimeSeconds = 60;

  internal readonly record struct RequestComponents(string SignatureAgent, string SignatureInput, string Signature, string SignatureBase);

  internal readonly record struct DirectoryComponents(string SignatureInput, string Signature, string SignatureBase);

  internal static RequestComponents SignRequest(WebBotAuthKey webBotAuthKey, Uri requestUri, string agentOrigin, long createdUnixSeconds)
  {
    string signatureAgent = "\"" + agentOrigin + "\"";
    const string covered = "(\"@authority\" \"signature-agent\")";
    string parameters = Parameters(covered, createdUnixSeconds, webBotAuthKey.KeyId, RequestTag);
    string signatureBase = Base(
      "\"@authority\": " + AuthorityOf(requestUri),
      "\"signature-agent\": " + signatureAgent,
      parameters);
    return new RequestComponents(signatureAgent, Label + "=" + parameters, Encode(webBotAuthKey, signatureBase), signatureBase);
  }

  internal static DirectoryComponents SignDirectory(WebBotAuthKey webBotAuthKey, string authority, long createdUnixSeconds)
  {
    string parameters = Parameters("(\"@authority\";req)", createdUnixSeconds, webBotAuthKey.KeyId, DirectoryTag);
    string signatureBase = Base("\"@authority\";req: " + authority, parameters);
    return new DirectoryComponents(Label + "=" + parameters, Encode(webBotAuthKey, signatureBase), signatureBase);
  }

  internal static string? ResolveAgentOrigin(
    WebBotAuthOptions webBotAuthOptions,
    SiteMetadata siteMetadata,
    HttpContext? httpContext,
    bool allowRequestOrigin)
  {
    if (webBotAuthOptions.AgentOriginUri is { IsAbsoluteUri: true } configuredUri)
    {
      return OriginOf(configuredUri);
    }

    HttpRequest? httpRequest = allowRequestOrigin ? httpContext?.Request : null;
    Uri? originUri = LinkPreview.ResolveOrigin(siteMetadata, httpRequest);
    return originUri is null ? null : OriginOf(originUri);
  }

  internal static string AuthorityOf(Uri uri)
  {
    string host = uri.IdnHost.ToLowerInvariant();
    if (uri.IsDefaultPort)
    {
      return host;
    }

    return host + ":" + uri.Port.ToString(CultureInfo.InvariantCulture);
  }

  internal static string OriginOf(Uri uri) => uri.Scheme.ToLowerInvariant() + "://" + AuthorityOf(uri);

  private static string Encode(WebBotAuthKey webBotAuthKey, string signatureBase) =>
    Label + "=:" + Convert.ToBase64String(webBotAuthKey.Sign(Encoding.UTF8.GetBytes(signatureBase))) + ":";

  private static string Parameters(string covered, long createdUnixSeconds, string keyId, string tag) =>
    covered
    + ";created=" + createdUnixSeconds.ToString(CultureInfo.InvariantCulture)
    + ";expires=" + (createdUnixSeconds + LifetimeSeconds).ToString(CultureInfo.InvariantCulture)
    + ";keyid=" + SfString(keyId)
    + ";alg=\"" + Algorithm + "\""
    + ";tag=\"" + tag + "\"";

  private static string Base(string coveredLine, string parameters) =>
    coveredLine + "\n\"@signature-params\": " + parameters;

  private static string Base(string firstCoveredLine, string secondCoveredLine, string parameters) =>
    firstCoveredLine + "\n" + secondCoveredLine + "\n\"@signature-params\": " + parameters;

  private static string SfString(string value)
  {
    StringBuilder stringBuilder = new(value.Length + 2);
    stringBuilder.Append('"');
    foreach (char c in value)
    {
      if (c is '\\' or '"')
      {
        stringBuilder.Append('\\');
      }

      stringBuilder.Append(c);
    }

    stringBuilder.Append('"');
    return stringBuilder.ToString();
  }
}
