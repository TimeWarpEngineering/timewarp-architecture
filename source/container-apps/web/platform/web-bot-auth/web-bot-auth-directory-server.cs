#region Purpose
// Anonymous GET and HEAD /.well-known/http-message-signatures-directory, the Web Bot Auth public key.
#endregion

#region Design
// Mapped from Program.ConfigureEndpoints beside the other discovery documents. It is an endpoint,
// not middleware, and it is not a payment route, so it cannot answer 402. AllowAnonymous, so a
// fallback policy cannot hide it. HEAD is mapped with GET; Kestrel drops the body and keeps the
// signature headers.
// The signed "@authority";req is the authority of this request as the verifier sent it
// (HttpAppBaseUrlAccessor.GetRequestOrigin: first X-Forwarded-Host, else Host), not
// SiteMetadata:BaseUrl. A verifier fetches the directory at the Signature-Agent origin, which can
// be a different host from BaseUrl, and it checks the signature against its own request (review
// round 1 M1). No resolvable origin is 400, the same as the API Catalog. No signing key is 503 text/plain,
// never 500 and never 402. The body is a JWKS document of one public Ed25519 JWK. The private
// parameter d is not a property of that type.
// Content-Type is application/http-message-signatures-directory+json, the type scanners require.
// The response is signed over "@authority";req with tag="http-message-signatures-directory"
// so a verifier that ignores an unsigned directory key (Cloudflare) can still use it.
// Cache-Control is public, max-age=60 for a configured key, matching the signature lifetime, and
// no-store for an ephemeral key. Vary names the headers the authority comes from.
// JSON uses AgentDiscoveryJson so a '+' in a value stays literal.
#endregion

namespace TimeWarp.Architecture.WebBotAuth;

internal static class WebBotAuthDirectory
{
  internal const string Path = "/.well-known/http-message-signatures-directory";
  internal const string MediaType = "application/http-message-signatures-directory+json";

  private static readonly string[] GetAndHead = [HttpMethods.Get, HttpMethods.Head];

  internal static void Map(IEndpointRouteBuilder endpointRouteBuilder)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);
    endpointRouteBuilder.MapMethods(Path, GetAndHead, Serve).AllowAnonymous();
  }

  internal static IResult Serve(
    HttpContext httpContext,
    WebBotAuthKeySource webBotAuthKeySource,
    TimeProvider timeProvider)
  {
    ArgumentNullException.ThrowIfNull(httpContext);
    ArgumentNullException.ThrowIfNull(webBotAuthKeySource);
    ArgumentNullException.ThrowIfNull(timeProvider);
    return Render(httpContext, webBotAuthKeySource.CurrentWebBotAuthKey, timeProvider);
  }

  internal static IResult Render(HttpContext httpContext, WebBotAuthKey? webBotAuthKey, TimeProvider timeProvider)
  {
    Uri? originUri = HttpAppBaseUrlAccessor.GetRequestOrigin(httpContext.Request);
    if (originUri is null || !IsHttpScheme(originUri.Scheme))
    {
      return Results.Text(
        "No public origin could be resolved for this request.",
        MediaTypeNames.Text.Plain,
        statusCode: StatusCodes.Status400BadRequest);
    }

    if (webBotAuthKey is null)
    {
      httpContext.Response.Headers.CacheControl = "no-store";
      return Results.Text(
        "Web Bot Auth has no signing key.",
        MediaTypeNames.Text.Plain,
        statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    long created = timeProvider.GetUtcNow().ToUnixTimeSeconds();
    WebBotAuthSignature.DirectoryComponents directoryComponents = WebBotAuthSignature.SignDirectory(
      webBotAuthKey,
      WebBotAuthSignature.AuthorityOf(originUri),
      created);
    string json = JsonSerializer.Serialize(
      new WebBotAuthDirectoryBody([webBotAuthKey.ToPublicJwk()]),
      AgentDiscoveryJson.IndentedJsonSerializerOptions);

    IHeaderDictionary headerDictionary = httpContext.Response.Headers;
    headerDictionary.Vary = AgentDiscoveryEndpoints.VaryOriginHeaders;
    headerDictionary.CacheControl = webBotAuthKey.IsEphemeral ? "no-store" : "public, max-age=" + WebBotAuthSignature.LifetimeSeconds.ToString(CultureInfo.InvariantCulture);
    headerDictionary["Signature-Input"] = directoryComponents.SignatureInput;
    headerDictionary["Signature"] = directoryComponents.Signature;
    return Results.Text(json, MediaType, statusCode: StatusCodes.Status200OK);
  }

  private static bool IsHttpScheme(string scheme) =>
    string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
    || string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
}

internal sealed record WebBotAuthDirectoryBody(IReadOnlyList<WebBotAuthPublicJwk> keys);
