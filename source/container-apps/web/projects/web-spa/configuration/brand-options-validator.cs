#region Purpose
// Startup-time FluentValidation guard for BrandOptions.
#endregion

#region Design
// Wired through AddFluentValidatedOptions(...).ValidateOnStart() in the SPA ConfigureSettings,
// which the server host calls too, so a bad seed, logo, icon, or role color crashes the host at
// boot. Internal visibility keeps the validator out of AddValidatorsFromAssemblyContaining.
// Hex and asset rules are the same predicates /brand.css, /manifest.json, and the theme script
// trust. LogoAlt, ThemeColor, and BackgroundColor are validated as Effective* values, after their
// fallbacks, so an empty configured value is valid and a set one must be well formed.
// EffectiveLogoSrcDark takes the LogoSrc rule the same way: empty falls back to LogoSrc.
#endregion

namespace TimeWarp.Architecture.Configuration;

internal sealed class BrandOptionsValidator : AbstractValidator<BrandOptions>
{
  public BrandOptionsValidator()
  {
    RuleFor(brandOptions => brandOptions.ProductName).Must(BrandOptions.IsProductName);
    Asset(brandOptions => brandOptions.LogoSrc);
    Asset(brandOptions => brandOptions.EffectiveLogoSrcDark);
    Asset(brandOptions => brandOptions.FaviconSrc);
    Asset(brandOptions => brandOptions.AppleTouchIconSrc);
    Asset(brandOptions => brandOptions.Icon192Src);
    Asset(brandOptions => brandOptions.Icon512Src);
    Asset(brandOptions => brandOptions.OgImageSrc);
    RuleFor(brandOptions => brandOptions.EffectiveLogoAlt).Must(BrandOptions.IsProductName).MaximumLength(120);
    RuleFor(brandOptions => brandOptions.LogoWidth).InclusiveBetween(1, 512);
    RuleFor(brandOptions => brandOptions.LogoHeight).InclusiveBetween(1, 512);
    RuleFor(brandOptions => brandOptions.SeedColor).Must(BrandOptions.IsHexColor);
    Color(brandOptions => brandOptions.EffectiveThemeColor);
    Color(brandOptions => brandOptions.EffectiveBackgroundColor);
    RuleFor(brandOptions => brandOptions.BrandTokenOptions).NotNull();

    When
    (
      brandOptions => brandOptions.BrandTokenOptions is not null,
      () =>
      {
        Color(brandOptions => brandOptions.BrandTokenOptions.Primary);
        Color(brandOptions => brandOptions.BrandTokenOptions.PrimaryHover);
        Color(brandOptions => brandOptions.BrandTokenOptions.PrimaryActive);
        Color(brandOptions => brandOptions.BrandTokenOptions.PrimarySoft);
        Color(brandOptions => brandOptions.BrandTokenOptions.OnPrimary);
        Color(brandOptions => brandOptions.BrandTokenOptions.Secondary);
        Color(brandOptions => brandOptions.BrandTokenOptions.SecondaryHover);
        Color(brandOptions => brandOptions.BrandTokenOptions.SecondaryActive);
        Color(brandOptions => brandOptions.BrandTokenOptions.SecondaryBright);
        Color(brandOptions => brandOptions.BrandTokenOptions.Highlight);
        Color(brandOptions => brandOptions.BrandTokenOptions.HighlightSoft);
        Color(brandOptions => brandOptions.BrandTokenOptions.Info);
        Color(brandOptions => brandOptions.BrandTokenOptions.PrimaryDark);
        Color(brandOptions => brandOptions.BrandTokenOptions.SecondaryDark);
        Color(brandOptions => brandOptions.BrandTokenOptions.HighlightDark);
      }
    );
  }

  private void Asset(Expression<Func<BrandOptions, string>> assetExpression) =>
    RuleFor(assetExpression)
      .Must(BrandOptions.IsAssetReference)
      .WithMessage("{PropertyName} must be a relative path, a root-relative path, or an absolute http(s) URL.");

  private void Color(Expression<Func<BrandOptions, string>> colorExpression) =>
    RuleFor(colorExpression)
      .Must(BrandOptions.IsHexColor)
      .WithMessage("Brand color must be a #RGB or #RRGGBB hex value.");
}
