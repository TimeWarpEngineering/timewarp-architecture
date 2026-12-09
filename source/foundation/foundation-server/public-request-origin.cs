#region Purpose
// One forwarded public-origin rule for OpenAPI, mail, link previews, and the agent discovery
// documents (API Catalog, ARD catalog, robots.txt, search results, and poppy.json).
#endregion

#region Design
// Behind the YARP ingress, Request.Scheme and Request.Host are the internal hop. The browser
// origin arrives on X-Forwarded-Proto and X-Forwarded-Host ("X-Forwarded": "Set" on the web
// routes). The first header value, then the first comma-separated entry, is the candidate.
// Proto is honored only for http and https. A forwarded host that contains "/", "\", "@",
// "://", whitespace, or a control character is refused, and the method returns null instead of
// falling back to the listen host — a slash or user-info would otherwise become part of the
// URL. When no forwarded host is present, the request host is used. When no http(s) proto is
// present, the request scheme is used. Path base is included. OpenAPI replaces its servers
// entry only when a forwarded value was present; mail, link previews, and the discovery documents
// always call Resolve, so a direct request still yields the listening origin.
// Resolves the public origin. Null when the forwarded host is not a host, no host is available, or
// the values do not form an absolute http(s) URL.
#endregion

namespace TimeWarp.Foundation;

public static class PublicRequestOrigin
{
  public static Uri? Resolve(HttpRequest httpRequest)
  {
    ArgumentNullException.ThrowIfNull(httpRequest);
    string? url = BuildUrl(httpRequest);
    return url is null ? null : new Uri(url, UriKind.Absolute);
  }

  internal static string? ForwardedServerUrl(HttpRequest httpRequest)
  {
    ArgumentNullException.ThrowIfNull(httpRequest);
    return HasForwardedOrigin(httpRequest) ? BuildUrl(httpRequest) : null;
  }

  private static bool HasForwardedOrigin(HttpRequest httpRequest)
  {
    string? forwardedHost = FirstValue(httpRequest.Headers[ForwardedHeadersDefaults.XForwardedHostHeaderName]);
    string? forwardedProto = FirstValue(httpRequest.Headers[ForwardedHeadersDefaults.XForwardedProtoHeaderName]);
    return forwardedHost is not null || IsHttpScheme(forwardedProto);
  }

  private static string? BuildUrl(HttpRequest httpRequest)
  {
    string? forwardedHost = FirstValue(httpRequest.Headers[ForwardedHeadersDefaults.XForwardedHostHeaderName]);
    string? forwardedProto = FirstValue(httpRequest.Headers[ForwardedHeadersDefaults.XForwardedProtoHeaderName]);
    bool protoIsHttp = IsHttpScheme(forwardedProto);

    if (forwardedHost is not null && !IsHost(forwardedHost))
    {
      return null;
    }

    string scheme = protoIsHttp ? forwardedProto! : httpRequest.Scheme;
    if (!IsHttpScheme(scheme))
    {
      return null;
    }

    scheme = scheme.ToLowerInvariant();
    HostString hostString = forwardedHost is not null ? new HostString(forwardedHost) : httpRequest.Host;
    if (!hostString.HasValue)
    {
      return null;
    }

    string serverUrl = UriHelper.BuildAbsolute(scheme, hostString, httpRequest.PathBase);
    return Uri.TryCreate(serverUrl, UriKind.Absolute, out Uri? uri) && IsHttpScheme(uri.Scheme)
      ? serverUrl
      : null;
  }

  private static bool IsHttpScheme(string? scheme) =>
    scheme is not null
    && (string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
      || string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase));

  private static bool IsHost(string host)
  {
    if (host.Contains("://", StringComparison.Ordinal)
      || host.Contains('/', StringComparison.Ordinal)
      || host.Contains('\\', StringComparison.Ordinal)
      || host.Contains('@', StringComparison.Ordinal))
    {
      return false;
    }

    foreach (char character in host)
    {
      if (char.IsWhiteSpace(character) || char.IsControl(character))
      {
        return false;
      }
    }

    return true;
  }

  private static string? FirstValue(StringValues stringValues)
  {
    string? first = stringValues.FirstOrDefault()?.Split(',')[0].Trim();
    return string.IsNullOrEmpty(first) ? null : first;
  }
}
