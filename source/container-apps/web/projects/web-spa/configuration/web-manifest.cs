#region Purpose
// GET /manifest.json: the PWA web app manifest built from BrandOptions.
#endregion

#region Design
// Task 513: the manifest is served, not a static wwwroot file, so its name, colors, and icons
// follow the configured brand. name and short_name are ProductName. theme_color and
// background_color are BrandOptions.EffectiveThemeColor and EffectiveBackgroundColor (seed and light background
// when unset). Icons are Icon512Src and Icon192Src; the type is named only for an extension
// this file knows (png, svg, webp), and left out otherwise so the browser sniffs it.
// Written with Utf8JsonWriter (no reflection). Values are validated at startup; the writer
// escapes them, so a value cannot break out of its string.
#endregion

namespace TimeWarp.Architecture.Configuration;

public static class WebManifest
{
  public const string Path = "/manifest.json";

  public const string ContentType = "application/manifest+json";

  public static string Render(BrandOptions brandOptions)
  {
    ArgumentNullException.ThrowIfNull(brandOptions);
    using MemoryStream memoryStream = new();
    using (Utf8JsonWriter utf8JsonWriter = new(memoryStream, new JsonWriterOptions { Indented = true }))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteString("name", brandOptions.ProductName);
      utf8JsonWriter.WriteString("short_name", brandOptions.ProductName);
      utf8JsonWriter.WriteString("start_url", "./");
      utf8JsonWriter.WriteString("display", "standalone");
      utf8JsonWriter.WriteString("background_color", brandOptions.EffectiveBackgroundColor);
      utf8JsonWriter.WriteString("theme_color", brandOptions.EffectiveThemeColor);
      utf8JsonWriter.WriteBoolean("prefer_related_applications", false);
      utf8JsonWriter.WriteStartArray("icons");
      Icon(utf8JsonWriter, brandOptions.Icon512Src, "512x512");
      Icon(utf8JsonWriter, brandOptions.Icon192Src, "192x192");
      utf8JsonWriter.WriteEndArray();
      utf8JsonWriter.WriteEndObject();
    }

    return Encoding.UTF8.GetString(memoryStream.ToArray());
  }

  private static void Icon(Utf8JsonWriter utf8JsonWriter, string src, string sizes)
  {
    utf8JsonWriter.WriteStartObject();
    utf8JsonWriter.WriteString("src", src);
    if (ImageType(src) is { } type)
    {
      utf8JsonWriter.WriteString("type", type);
    }

    utf8JsonWriter.WriteString("sizes", sizes);
    utf8JsonWriter.WriteEndObject();
  }

  private static string? ImageType(string src)
  {
    string path = src.Split('?', '#')[0];
    if (path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
    {
      return "image/png";
    }

    if (path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
    {
      return "image/svg+xml";
    }

    return path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) ? "image/webp" : null;
  }
}
