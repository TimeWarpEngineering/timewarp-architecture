#region Purpose
// Resolves absolute Open Graph and canonical URLs for one inbound request.
#endregion

#region Design
// Origin order matches outbound mail: SiteMetadata.BaseUrl when it is an absolute http(s) URL,
// else HttpAppBaseUrlAccessor.GetRequestOrigin, which delegates to PublicRequestOrigin: first
// X-Forwarded-Proto (http/https only), first X-Forwarded-Host (port kept; a host that is not a
// host is refused), else Request.Scheme + Request.Host, plus PathBase. A configured BaseUrl
// already includes any public path prefix. YARP
// sets those headers with action Set. The ingress first applies X-Forwarded-Proto and
// X-Forwarded-Host from a trusted proxy only (task 305), so the Set value is the client-facing
// origin. Where web-server is reached directly, a client can forge them, the same posture as
// HttpAppBaseUrlAccessor.
// No resolvable origin (malformed forwarded host, no Host) returns null and the tags are omitted:
// link-preview metadata is optional and must never fail the page render.
// The page URL is that origin plus Request.Path. The query is omitted. The image is site-wide
// and is BrandOptions.OgImageSrc (task 513): an absolute http(s) URL is used as-is; a root-relative path is resolved against the origin,
// not against the page. A leading slash on the relative part would replace the origin path,
// so it is stripped before combining.
// ResolveOrigin is internal so the agent discovery documents (API Catalog, ARD, robots.txt,
// search results, and poppy.json) build absolute URLs on the same origin as the canonical tag
// (task 575-001, task 575-003). OriginUri on the values is that origin for the search advertisement.
#endregion

namespace TimeWarp.Architecture.Configuration;

internal static class LinkPreview
{
  internal static LinkPreviewValues? Resolve(SiteMetadata siteMetadata, BrandOptions brandOptions, HttpRequest? httpRequest)
  {
    ArgumentNullException.ThrowIfNull(siteMetadata);
    ArgumentNullException.ThrowIfNull(brandOptions);

    Uri? originUri = ResolveOrigin(siteMetadata, httpRequest);
    if (originUri is null)
    {
      return null;
    }

    Uri pageUrlUri = Combine(originUri, httpRequest?.Path.Value);
    Uri? absoluteImageUri = AbsoluteHttpOrNull(brandOptions.OgImageSrc);
    Uri imageUrlUri = absoluteImageUri ?? Combine(originUri, brandOptions.OgImageSrc);

    return new LinkPreviewValues
    {
      Description = siteMetadata.Description,
      OriginUri = originUri,
      SiteName = OrFallback(siteMetadata.SiteName, brandOptions.ProductName),
      Title = OrFallback(siteMetadata.Title, brandOptions.ProductName),
      PageUrlUri = pageUrlUri,
      ImageUrlUri = imageUrlUri,
      ImageAlt = OrFallback(siteMetadata.ImageAlt, brandOptions.EffectiveLogoAlt),
      ImageType = siteMetadata.ImageType,
      ImageWidth = siteMetadata.ImageWidth,
      ImageHeight = siteMetadata.ImageHeight,
    };
  }

  private static string OrFallback(string? value, string fallback) =>
    string.IsNullOrWhiteSpace(value) ? fallback : value;

  internal static Uri? ResolveOrigin(SiteMetadata siteMetadata, HttpRequest? httpRequest)
  {
    if (siteMetadata.BaseUrlUri is { IsAbsoluteUri: true } configuredUri && IsHttpScheme(configuredUri.Scheme))
    {
      return NormalizeOrigin(configuredUri);
    }

    Uri? fromRequestUri = httpRequest is null ? null : HttpAppBaseUrlAccessor.GetRequestOrigin(httpRequest);
    return fromRequestUri is not null && IsHttpScheme(fromRequestUri.Scheme) ? NormalizeOrigin(fromRequestUri) : null;
  }

  private static Uri NormalizeOrigin(Uri absoluteUri)
  {
    string prefix = absoluteUri.AbsolutePath.Trim('/');
    string text = string.IsNullOrEmpty(prefix)
      ? $"{absoluteUri.Scheme}://{absoluteUri.Authority}/"
      : $"{absoluteUri.Scheme}://{absoluteUri.Authority}/{prefix}/";
    return new Uri(text, UriKind.Absolute);
  }

  private static Uri Combine(Uri originUri, string? path)
  {
    if (string.IsNullOrEmpty(path) || path == "/")
    {
      return originUri;
    }

    return new Uri(originUri, path.TrimStart('/'));
  }

  private static Uri? AbsoluteHttpOrNull(string value)
  {
    if (Uri.TryCreate(value, UriKind.Absolute, out Uri? createdUri) && IsHttpScheme(createdUri.Scheme))
    {
      return createdUri;
    }

    return null;
  }

  private static bool IsHttpScheme(string scheme) =>
    string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
    || string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
}
