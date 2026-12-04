#region Purpose
// Renders /brand.css from BrandOptions so the shell tokens can change without a component style tag.
#endregion

#region Design
// A linked stylesheet, not a <style> element and not an inline style (task 290, tw-blazor-css-strategy).
// Only role custom properties and the logo height are emitted in :root, and the three dark text
// steps in body[data-theme="dark"] (the same selector tokens.css uses; this sheet links after it,
// so it wins). Hue palette keys are never emitted: component CSS reads roles only (task 513).
// tokens.css remains the fallback and the home of neutrals, type, and spacing. Hex values are
// trimmed; anything else throws so a skipped validator cannot inject a declaration.
// Respond hashes the sheet into a strong ETag. Cache-Control is no-cache. If-None-Match uses
// weak comparison (RFC 9110 §13.1.2): "*" matches, and a listed tag matches after a leading
// "W/" is removed. A match is status 304 with no body, so a proxy that weakens the tag on
// the way back still revalidates instead of painting a stale brand.
// CacheControl: Browser must revalidate. The sheet is not a fingerprinted static asset.
// Matches: RFC 9110 entity-tag: optional case-sensitive "W/" immediately before the quoted tag. "*"
// is matched above so a non-tag such as W/* does not become a wildcard.
#endregion

namespace TimeWarp.Architecture.Configuration;

public static class BrandStylesheet
{
  public const string Path = "/brand.css";

  public const string DarkSelector = "body[data-theme=\"dark\"]";

  public readonly record struct Response
  (
    int StatusCode,
    string? Body,
    string EntityTag
  )
  {
    public const string CacheControl = "no-cache";
  }

  public static string Render(BrandOptions brandOptions)
  {
    ArgumentNullException.ThrowIfNull(brandOptions);
    ArgumentNullException.ThrowIfNull(brandOptions.BrandTokenOptions);
    if (brandOptions.LogoHeight is < 1 or > 512)
    {
      throw new InvalidOperationException("Logo height is outside 1..512.");
    }

    BrandTokenOptions brandTokenOptions = brandOptions.BrandTokenOptions;
    StringBuilder cssStringBuilder = new();
    cssStringBuilder.AppendLine(":root {");
    Declaration(cssStringBuilder, "--twe-primary", brandTokenOptions.Primary);
    Declaration(cssStringBuilder, "--twe-primary-hover", brandTokenOptions.PrimaryHover);
    Declaration(cssStringBuilder, "--twe-primary-active", brandTokenOptions.PrimaryActive);
    Declaration(cssStringBuilder, "--twe-primary-soft", brandTokenOptions.PrimarySoft);
    Declaration(cssStringBuilder, "--twe-on-primary", brandTokenOptions.OnPrimary);
    Declaration(cssStringBuilder, "--twe-secondary", brandTokenOptions.Secondary);
    Declaration(cssStringBuilder, "--twe-secondary-hover", brandTokenOptions.SecondaryHover);
    Declaration(cssStringBuilder, "--twe-secondary-active", brandTokenOptions.SecondaryActive);
    Declaration(cssStringBuilder, "--twe-secondary-bright", brandTokenOptions.SecondaryBright);
    Declaration(cssStringBuilder, "--twe-highlight", brandTokenOptions.Highlight);
    Declaration(cssStringBuilder, "--twe-highlight-soft", brandTokenOptions.HighlightSoft);
    Declaration(cssStringBuilder, "--twe-info", brandTokenOptions.Info);
    cssStringBuilder.Append("  --twe-logo-height: ");
    cssStringBuilder.Append(brandOptions.LogoHeight.ToString(CultureInfo.InvariantCulture));
    cssStringBuilder.AppendLine("px;");
    cssStringBuilder.AppendLine("}");
    cssStringBuilder.AppendLine(DarkSelector + " {");
    Declaration(cssStringBuilder, "--twe-primary-text", brandTokenOptions.PrimaryDark);
    Declaration(cssStringBuilder, "--twe-secondary-text", brandTokenOptions.SecondaryDark);
    Declaration(cssStringBuilder, "--twe-highlight-text", brandTokenOptions.HighlightDark);
    cssStringBuilder.AppendLine("}");
    return cssStringBuilder.ToString();
  }

  public static Response Respond(BrandOptions brandOptions, string? ifNoneMatch) =>
    Revalidate(Render(brandOptions), ifNoneMatch);

  public static Response Revalidate(string body, string? ifNoneMatch)
  {
    string entityTag = EntityTag(body);
    if (Matches(ifNoneMatch, entityTag))
    {
      return new Response(304, Body: null, entityTag);
    }

    return new Response(200, body, entityTag);
  }

  public static string EntityTag(string body)
  {
    ArgumentException.ThrowIfNullOrEmpty(body);
    byte[] hash = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(body));
    return "\"" + Convert.ToHexString(hash) + "\"";
  }

  private static bool Matches(string? ifNoneMatch, string entityTag)
  {
    if (string.IsNullOrEmpty(ifNoneMatch))
    {
      return false;
    }

    foreach (string part in ifNoneMatch.Split(','))
    {
      string token = part.Trim();
      if (token == "*")
      {
        return true;
      }

      if (token.StartsWith("W/\"", StringComparison.Ordinal))
      {
        token = token[2..];
      }

      if (string.Equals(token, entityTag, StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }

  private static void Declaration(StringBuilder cssStringBuilder, string name, string value)
  {
    if (!BrandOptions.IsHexColor(value))
    {
      throw new InvalidOperationException(name + " is not a hex color.");
    }

    cssStringBuilder.Append("  ");
    cssStringBuilder.Append(name);
    cssStringBuilder.Append(": ");
    cssStringBuilder.Append(value.Trim());
    cssStringBuilder.AppendLine(";");
  }
}
