#region Purpose
// Startup-time FluentValidation guard for SiteMetadata configuration binding.
#endregion

#region Design
// Wired through AddFluentValidatedOptions(...).ValidateOnStart() in WebServerSettings.ConfigureServices,
// so a bad BaseUrl crashes the host at boot instead of emitting a crawler-hostile card. The image
// path is BrandOptions.OgImageSrc and BrandOptionsValidator checks it. SiteName, Title, and
// ImageAlt may be empty: they fall back to BrandOptions, whose validator requires the name.
// Internal visibility keeps the validator out of AddValidatorsFromAssemblyContaining (request validators).
#endregion

namespace TimeWarp.Architecture.Configuration;

internal sealed class SiteMetadataValidator : AbstractValidator<SiteMetadata>
{
  public SiteMetadataValidator()
  {
    RuleFor(siteMetadata => siteMetadata.Description).NotEmpty();
    RuleFor(siteMetadata => siteMetadata.ImageType).NotEmpty();
    RuleFor(siteMetadata => siteMetadata.ImageWidth).GreaterThan(0);
    RuleFor(siteMetadata => siteMetadata.ImageHeight).GreaterThan(0);
    RuleFor(siteMetadata => siteMetadata.BaseUrlUri)
      .Must(static urlUri => urlUri is null || IsPublicOrigin(urlUri))
      .WithMessage("BaseUrl must be an absolute http or https URL without user info.");
  }

  private static bool IsPublicOrigin(Uri urlUri) =>
    urlUri.IsAbsoluteUri && IsHttpScheme(urlUri.Scheme) && string.IsNullOrEmpty(urlUri.UserInfo);

  private static bool IsHttpScheme(string scheme) =>
    string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
    || string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
}
