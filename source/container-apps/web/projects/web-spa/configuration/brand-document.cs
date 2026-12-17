#region Purpose
// GET /brand.json: the server's BrandOptions section as a configuration document the
// WebAssembly host loads before it builds its container.
#endregion

#region Design
// Task 513: one BrandOptions source. web-server configuration owns the section; the SPA has no
// appsettings copy. Main calls LoadAsync, which reads this document from the origin that served
// the SPA and adds it as a JSON configuration source, so IOptions<BrandOptions> binds the same
// values the prerendered HTML used and hydration does not swap the mark. A failed read throws:
// the WebAssembly runtime cannot reach its own server, and a silent fallback would paint the
// template brand.
// The body is {"BrandOptions": {...}} written with Utf8JsonWriter (no reflection, trim-safe).
// Every bindable property is written as configured (an empty LogoAlt or LogoSrcDark stays empty, so the SPA
// applies the same fallback as the server). BrandOptions_Should_ binds a rendered document back and compares
// every property, so a new property that is not written here fails that test.
#endregion

namespace TimeWarp.Architecture.Configuration;

public static class BrandDocument
{
  public const string Path = "/brand.json";

  public static string Render(BrandOptions brandOptions)
  {
    ArgumentNullException.ThrowIfNull(brandOptions);
    ArgumentNullException.ThrowIfNull(brandOptions.BrandTokenOptions);
    using MemoryStream memoryStream = new();
    using (Utf8JsonWriter utf8JsonWriter = new(memoryStream))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteStartObject(BrandOptions.SectionName);
      utf8JsonWriter.WriteString(nameof(BrandOptions.ProductName), brandOptions.ProductName);
      utf8JsonWriter.WriteString(nameof(BrandOptions.LogoSrc), brandOptions.LogoSrc);
      utf8JsonWriter.WriteString(nameof(BrandOptions.LogoSrcDark), brandOptions.LogoSrcDark);
      utf8JsonWriter.WriteString(nameof(BrandOptions.LogoAlt), brandOptions.LogoAlt);
      utf8JsonWriter.WriteNumber(nameof(BrandOptions.LogoWidth), brandOptions.LogoWidth);
      utf8JsonWriter.WriteNumber(nameof(BrandOptions.LogoHeight), brandOptions.LogoHeight);
      utf8JsonWriter.WriteString(nameof(BrandOptions.SeedColor), brandOptions.SeedColor);
      utf8JsonWriter.WriteBoolean(nameof(BrandOptions.ExactRamp), brandOptions.ExactRamp);
      utf8JsonWriter.WriteString(nameof(BrandOptions.FaviconSrc), brandOptions.FaviconSrc);
      utf8JsonWriter.WriteString(nameof(BrandOptions.AppleTouchIconSrc), brandOptions.AppleTouchIconSrc);
      utf8JsonWriter.WriteString(nameof(BrandOptions.Icon192Src), brandOptions.Icon192Src);
      utf8JsonWriter.WriteString(nameof(BrandOptions.Icon512Src), brandOptions.Icon512Src);
      utf8JsonWriter.WriteString(nameof(BrandOptions.OgImageSrc), brandOptions.OgImageSrc);
      utf8JsonWriter.WriteString(nameof(BrandOptions.ThemeColor), brandOptions.ThemeColor);
      utf8JsonWriter.WriteString(nameof(BrandOptions.BackgroundColor), brandOptions.BackgroundColor);
      WriteTokens(utf8JsonWriter, brandOptions.BrandTokenOptions);
      utf8JsonWriter.WriteEndObject();
      utf8JsonWriter.WriteEndObject();
    }

    return Encoding.UTF8.GetString(memoryStream.ToArray());
  }

  public static async Task LoadAsync
  (
    IConfigurationBuilder configurationBuilder,
    Uri baseAddressUri,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(configurationBuilder);
    ArgumentNullException.ThrowIfNull(baseAddressUri);
    using HttpClient httpClient = new() { BaseAddress = baseAddressUri };
    byte[] body = await httpClient.GetByteArrayAsync(Path.TrimStart('/'), cancellationToken).ConfigureAwait(false);
    configurationBuilder.AddJsonStream(new MemoryStream(body, writable: false));
  }

  private static void WriteTokens(Utf8JsonWriter utf8JsonWriter, BrandTokenOptions brandTokenOptions)
  {
    utf8JsonWriter.WriteStartObject(BrandOptions.TokensKey);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.Primary), brandTokenOptions.Primary);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.PrimaryHover), brandTokenOptions.PrimaryHover);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.PrimaryActive), brandTokenOptions.PrimaryActive);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.PrimarySoft), brandTokenOptions.PrimarySoft);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.OnPrimary), brandTokenOptions.OnPrimary);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.Secondary), brandTokenOptions.Secondary);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.SecondaryHover), brandTokenOptions.SecondaryHover);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.SecondaryActive), brandTokenOptions.SecondaryActive);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.SecondaryBright), brandTokenOptions.SecondaryBright);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.Highlight), brandTokenOptions.Highlight);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.HighlightSoft), brandTokenOptions.HighlightSoft);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.Info), brandTokenOptions.Info);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.PrimaryDark), brandTokenOptions.PrimaryDark);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.SecondaryDark), brandTokenOptions.SecondaryDark);
    utf8JsonWriter.WriteString(nameof(BrandTokenOptions.HighlightDark), brandTokenOptions.HighlightDark);
    utf8JsonWriter.WriteEndObject();
  }
}
