#region Purpose
// Reads the BrandOptions the Playwright host is bound to, and the shell derivations the suites assert.
#endregion

#region Design
// The suites used to spell the template seed, logo, and secondary blue. A generated app that only
// changes the web-server BrandOptions section then failed them. Each expected color, logo source,
// and logo size comes from IOptions<BrandOptions> on the host the test started.
// The header frame is the primary role (TimeWarpPage.razor.css). Breadcrumb links are the
// secondary role: --twe-link is --twe-secondary-text, and light mode sets that to --twe-secondary,
// which /brand.css overrides. The logo box and --twe-logo-height are LogoHeight.
// Fluent paints --colorBrandBackground from the seed. The check is that hue, not "purple":
// a harmonized ramp stays near the seed (the template pair #55409c and #6b55a9 is about 2°)
// and is not Fluent's default blue. 45° is the allowance for that harmonization.
#endregion

namespace WebSpaPlaywright_;

internal static class BoundBrand
{
  internal const string FluentDefaultBlue = "#0f6cbd";

  internal const double RampHueToleranceDegrees = 45;

  internal static BrandOptions Read(HostGraph hostGraph) =>
    hostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider
      .GetRequiredService<IOptions<BrandOptions>>().Value;

  internal static string ThemeColorAttribute(BrandOptions brandOptions) =>
    "data-theme-color=\"" + brandOptions.NormalizedSeedColor + "\"";

  internal static string PrimaryDeclaration(BrandOptions brandOptions) =>
    "--twe-primary: " + brandOptions.BrandTokenOptions.Primary.Trim() + ";";

  internal static string LogoHeightDeclaration(BrandOptions brandOptions) =>
    "--twe-logo-height: " + brandOptions.LogoHeight.ToString(System.Globalization.CultureInfo.InvariantCulture) + "px;";

  internal static string CssRgb(string hex)
  {
    (int red, int green, int blue) = Channels(hex);
    return "rgb(" + red.ToString(System.Globalization.CultureInfo.InvariantCulture)
      + ", " + green.ToString(System.Globalization.CultureInfo.InvariantCulture)
      + ", " + blue.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")";
  }

  internal static void AssertRampFollowsSeed(string fluentBrand, string seed)
  {
    string brand = fluentBrand.Trim();
    brand.ShouldNotBe(FluentDefaultBlue, "Fluent fell back to its default blue theme");
    (int seedRed, int seedGreen, int seedBlue) = Channels(seed);
    (int brandRed, int brandGreen, int brandBlue) = Channels(brand);
    double distance = HueDistance(HueDegrees(brandRed, brandGreen, brandBlue), HueDegrees(seedRed, seedGreen, seedBlue));
    distance.ShouldBeLessThanOrEqualTo
    (
      RampHueToleranceDegrees,
      "--colorBrandBackground " + brand + " is not the ramp of seed " + seed.Trim()
    );
  }

  private static (int Red, int Green, int Blue) Channels(string hex)
  {
    string color = hex.Trim();
    if (color.StartsWith('#', StringComparison.Ordinal))
    {
      color = color[1..];
    }

    if (color.Length == 3)
    {
      color = string.Concat(color[0], color[0], color[1], color[1], color[2], color[2]);
    }

    (color.Length == 6).ShouldBeTrue("not a hex color: " + hex);
    return
    (
      Convert.ToInt32(color[0..2], 16),
      Convert.ToInt32(color[2..4], 16),
      Convert.ToInt32(color[4..6], 16)
    );
  }

  private static double HueDegrees(int red, int green, int blue)
  {
    double redChannel = red / 255d;
    double greenChannel = green / 255d;
    double blueChannel = blue / 255d;
    double max = Math.Max(redChannel, Math.Max(greenChannel, blueChannel));
    double min = Math.Min(redChannel, Math.Min(greenChannel, blueChannel));
    double delta = max - min;
    if (delta == 0)
    {
      return 0;
    }

    double hue = max == redChannel
      ? (greenChannel - blueChannel) / delta % 6
      : max == greenChannel
        ? (blueChannel - redChannel) / delta + 2
        : (redChannel - greenChannel) / delta + 4;
    hue *= 60;
    if (hue < 0)
    {
      hue += 360;
    }

    return hue;
  }

  private static double HueDistance(double left, double right)
  {
    double delta = Math.Abs(left - right);
    return delta > 180 ? 360 - delta : delta;
  }
}
