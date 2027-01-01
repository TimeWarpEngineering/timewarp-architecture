#region Purpose
// White-label brand bound from configuration: product name, logo, icon set, manifest colors,
// Fluent seed, and shell role tokens. Every brand surface of a generated app reads this type.
#endregion

#region Design
// Section name "BrandOptions" matches the type name: AddFluentValidatedOptions binds by type name.
// Defaults are the checked-in TimeWarp lockup, so a host with no section paints the same shell.
// One source (task 513): web-server configuration owns the section. It drives the prerendered
// HTML (title, icons, data-theme-color, logo), /brand.css, /manifest.json, and the link-preview
// image. The WebAssembly host has no copy: its Main reads GET /brand.json (BrandDocument) from
// the server before the container is built, so hydration paints the same mark.
// LogoAlt falls back to ProductName, ThemeColor to the seed, and BackgroundColor to the light
// --twe-background, so a rebrand that sets only the name and the seed is complete. The bound
// properties stay plain and the Effective* properties apply the fallback: the configuration
// binder reads a property before it binds it and writes that value back, so a fallback inside
// a bound getter would be frozen at bind time and miss a later ProductName or seed.
// Task 630: LogoSrcDark is the optional dark-theme logo. Empty means LogoSrc on both themes, so an
// app that never sets it renders what it rendered before. When set, each logo surface renders a
// second img and its isolated CSS shows one of the two by body[data-theme], which BrandThemeScript
// sets before body content parses and Fluent flips on the toggle. A <picture> media query would
// follow the OS only and miss a stored or toggled mode, so the choice is CSS, not markup.
// Shell colors stay in tokens.css; /brand.css overrides the role keys only. Fluent reads the seed
// from the body attribute (task 290). ExactRamp is not a body attribute in FluentUI 5, so
// BrandThemeScript writes it into Fluent's theme storage before blazor.web.js and leaves a stored
// light or dark mode in place (it also sets the initial body[data-theme] from that mode or the OS
// preference). The shell does not call SetThemeAsync.
// An absolute http(s) asset may carry a query or a fragment, so a cache-busted CDN URL is valid.
// A relative or root-relative asset stays a path: ? and # are rejected there.
// Task 729: this section stays the deployment brand. A tenant mark is a composed document
// over these inputs, not a second configuration section, and this type does not read a tenant.
// The settled rules are skills/tw-tenancy. They are not implemented here.
#endregion

namespace TimeWarp.Architecture.Configuration;

public sealed class BrandOptions
{
  public const string SectionName = "BrandOptions";

  public const string TokensKey = "Tokens";

  public const string DefaultProductName = "TimeWarp.Architecture";
  public const string DefaultLogoSrc = "images/timewarp-horizontal.svg";
  public const int DefaultLogoWidth = 201;
  public const int DefaultLogoHeight = 48;
  public const string DefaultSeedColor = "#55409c";
  public const string DefaultFaviconSrc = "favicon-32x32.png";
  public const string DefaultAppleTouchIconSrc = "apple-touch-icon.png";
  public const string DefaultIcon192Src = "icon-192.png";
  public const string DefaultIcon512Src = "icon-512.png";
  public const string DefaultOgImageSrc = "images/og-image.png";

  public const string DefaultBackgroundColor = "#fafafb";

  public const string FluentThemeStorageKey = "fluentui-blazor:theme-settings";

  public string ProductName { get; set; } = DefaultProductName;

  public string LogoSrc { get; set; } = DefaultLogoSrc;

  public string LogoSrcDark { get; set; } = "";

  public string LogoAlt { get; set; } = "";

  public int LogoWidth { get; set; } = DefaultLogoWidth;
  public int LogoHeight { get; set; } = DefaultLogoHeight;

  public string SeedColor { get; set; } = DefaultSeedColor;

  public bool ExactRamp { get; set; }

  public string FaviconSrc { get; set; } = DefaultFaviconSrc;

  public string AppleTouchIconSrc { get; set; } = DefaultAppleTouchIconSrc;

  public string Icon192Src { get; set; } = DefaultIcon192Src;

  public string Icon512Src { get; set; } = DefaultIcon512Src;

  public string OgImageSrc { get; set; } = DefaultOgImageSrc;

  public string ThemeColor { get; set; } = "";

  public string BackgroundColor { get; set; } = "";

  [ConfigurationKeyName(TokensKey)]
  public BrandTokenOptions BrandTokenOptions { get; set; } = new();

  public string NormalizedSeedColor => SeedColor.Trim();

  public bool HasDarkLogo => !string.IsNullOrWhiteSpace(LogoSrcDark);

  public string EffectiveLogoSrcDark => HasDarkLogo ? LogoSrcDark : LogoSrc;

  public string EffectiveLogoAlt => string.IsNullOrWhiteSpace(LogoAlt) ? ProductName : LogoAlt;

  public string EffectiveThemeColor => string.IsNullOrWhiteSpace(ThemeColor) ? NormalizedSeedColor : ThemeColor.Trim();

  public string EffectiveBackgroundColor =>
    string.IsNullOrWhiteSpace(BackgroundColor) ? DefaultBackgroundColor : BackgroundColor.Trim();

  public static bool IsHexColor(string? value)
  {
    if (string.IsNullOrWhiteSpace(value))
    {
      return false;
    }

    string color = value.Trim();
    if (color.Length is not (4 or 7) || color[0] != '#')
    {
      return false;
    }

    for (int index = 1; index < color.Length; index++)
    {
      if (!Uri.IsHexDigit(color[index]))
      {
        return false;
      }
    }

    return true;
  }

  public static bool IsAssetReference(string? value)
  {
    if (string.IsNullOrWhiteSpace(value) || value.Length > 2048)
    {
      return false;
    }

    if (value.Contains('\\', StringComparison.Ordinal)
      || value.Contains("..", StringComparison.Ordinal)
      || value.Contains(' ', StringComparison.Ordinal)
      || value.Contains('"', StringComparison.Ordinal)
      || value.Contains('\'', StringComparison.Ordinal)
      || value.Contains('<', StringComparison.Ordinal)
      || value.Contains('>', StringComparison.Ordinal))
    {
      return false;
    }

    if (value.StartsWith("//", StringComparison.Ordinal))
    {
      return false;
    }

    if (value.StartsWith('/', StringComparison.Ordinal))
    {
      return value.Length > 1
        && !value.Contains('?', StringComparison.Ordinal)
        && !value.Contains('#', StringComparison.Ordinal);
    }

    if (Uri.TryCreate(value, UriKind.Absolute, out Uri? absoluteUri))
    {
      return IsHttpScheme(absoluteUri.Scheme) && string.IsNullOrEmpty(absoluteUri.UserInfo);
    }

    if (value.Contains('?', StringComparison.Ordinal) || value.Contains('#', StringComparison.Ordinal))
    {
      return false;
    }

    return !value.Contains(':', StringComparison.Ordinal);
  }

  public static bool IsProductName(string? value)
  {
    if (string.IsNullOrWhiteSpace(value) || value.Length > 80)
    {
      return false;
    }

    foreach (char character in value)
    {
      if (char.IsControl(character) || character is '<' or '>' or '"' or '\'')
      {
        return false;
      }
    }

    return true;
  }

  private static bool IsHttpScheme(string scheme) =>
    string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
    || string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
}
