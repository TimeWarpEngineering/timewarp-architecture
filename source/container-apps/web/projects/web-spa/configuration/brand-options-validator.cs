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
    RuleFor(brand => brand.ProductName).Must(BrandOptions.IsProductName);
    Asset(brand => brand.LogoSrc);
    Asset(brand => brand.EffectiveLogoSrcDark);
    Asset(brand => brand.FaviconSrc);
    Asset(brand => brand.AppleTouchIconSrc);
    Asset(brand => brand.Icon192Src);
    Asset(brand => brand.Icon512Src);
    Asset(brand => brand.OgImageSrc);
    RuleFor(brand => brand.EffectiveLogoAlt).Must(BrandOptions.IsProductName).MaximumLength(120);
    RuleFor(brand => brand.LogoWidth).InclusiveBetween(1, 512);
    RuleFor(brand => brand.LogoHeight).InclusiveBetween(1, 512);
    RuleFor(brand => brand.SeedColor).Must(BrandOptions.IsHexColor);
    Color(brand => brand.EffectiveThemeColor);
    Color(brand => brand.EffectiveBackgroundColor);
    RuleFor(brand => brand.BrandTokenOptions).NotNull();

    When
    (
      brand => brand.BrandTokenOptions is not null,
      () =>
      {
        Color(brand => brand.BrandTokenOptions.Primary);
        Color(brand => brand.BrandTokenOptions.PrimaryHover);
        Color(brand => brand.BrandTokenOptions.PrimaryActive);
        Color(brand => brand.BrandTokenOptions.PrimarySoft);
        Color(brand => brand.BrandTokenOptions.OnPrimary);
        Color(brand => brand.BrandTokenOptions.Secondary);
        Color(brand => brand.BrandTokenOptions.SecondaryHover);
        Color(brand => brand.BrandTokenOptions.SecondaryActive);
        Color(brand => brand.BrandTokenOptions.SecondaryBright);
        Color(brand => brand.BrandTokenOptions.Highlight);
        Color(brand => brand.BrandTokenOptions.HighlightSoft);
        Color(brand => brand.BrandTokenOptions.Info);
        Color(brand => brand.BrandTokenOptions.PrimaryDark);
        Color(brand => brand.BrandTokenOptions.SecondaryDark);
        Color(brand => brand.BrandTokenOptions.HighlightDark);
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
