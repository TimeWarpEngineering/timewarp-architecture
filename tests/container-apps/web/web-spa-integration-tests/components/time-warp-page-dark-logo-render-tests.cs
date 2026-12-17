#region Purpose
// Render TimeWarpPage and TimeWarpFocusedPage with and without BrandOptions.LogoSrcDark and pin
// the dark-theme logo markup.
#endregion

#region Design
// Task 630: with no LogoSrcDark the app bar and the focused page render one logo with no theme
// modifier, so the dark theme draws LogoSrc. With LogoSrcDark set they render a light-modifier
// LogoSrc and a dark-modifier LogoSrcDark; the isolated CSS rule that picks one by body[data-theme]
// is checked in a browser by DarkTheme_Given_Shell. The render helpers are the shared
// TimeWarpPage_Should_ fixture.
#endregion

namespace TimeWarpPageRender_;

internal partial class TimeWarpPage_Should_
{
  public static async Task Render_The_Dark_Logo_Only_When_LogoSrcDark_Is_Set()
  {
    Dictionary<string, object> parameters = new()
    {
      ["Title"] = "Staff",
      ["ChildContent"] = Text("Page body")
    };
    BrandOptions unsetBrandOptions = new() { LogoSrc = "images/brand/logo.svg" };
    string unset = await RenderAsync(parameters, unsetBrandOptions);
    unset.ShouldNotContain("BrandLogoDark");
    unset.ShouldNotContain("twe-brand__picture--light");
    unset.ShouldNotContain("twe-brand__picture--dark");
    (unset.Split("class=\"twe-brand__logo\"").Length - 1).ShouldBe(1);
    string unsetFocused = await RenderFocusedAsync(unsetBrandOptions);
    unsetFocused.ShouldNotContain("BrandLogoDark");
    unsetFocused.ShouldNotContain("twe-focused__logo--");
    unsetFocused.ShouldContain("src=\"images/brand/logo.svg\"");

    BrandOptions darkBrandOptions = new()
    {
      LogoSrc = "images/brand/logo.svg",
      LogoSrcDark = "images/brand/logo-dark.svg",
      LogoAlt = "Sample Product",
      LogoWidth = 80,
      LogoHeight = 32
    };
    string dark = await RenderAsync(parameters, darkBrandOptions);
    dark.ShouldContain("twe-brand__picture twe-brand__picture--light");
    dark.ShouldContain("twe-brand__picture twe-brand__picture--dark");
    string darkImage = ImageTag(dark, "BrandLogoDark");
    darkImage.ShouldContain("src=\"images/brand/logo-dark.svg\"");
    darkImage.ShouldContain("alt=\"Sample Product\"");
    darkImage.ShouldContain("width=\"80\"");
    darkImage.ShouldContain("height=\"32\"");
    ImageTag(dark, "BrandLogo").ShouldContain("src=\"images/brand/logo.svg\"");
    dark.IndexOf("twe-brand__picture--light", StringComparison.Ordinal)
      .ShouldBeLessThan(dark.IndexOf("twe-brand__picture--dark", StringComparison.Ordinal));

    string darkFocused = await RenderFocusedAsync(darkBrandOptions);
    ImageTag(darkFocused, "BrandLogo").ShouldContain("twe-focused__logo twe-focused__logo--light");
    ImageTag(darkFocused, "BrandLogo").ShouldContain("src=\"images/brand/logo.svg\"");
    ImageTag(darkFocused, "BrandLogoDark").ShouldContain("twe-focused__logo twe-focused__logo--dark");
    ImageTag(darkFocused, "BrandLogoDark").ShouldContain("src=\"images/brand/logo-dark.svg\"");
  }

  private static string ImageTag(string html, string qa)
  {
    int qaAt = html.IndexOf("data-qa=\"" + qa + "\"", StringComparison.Ordinal);
    qaAt.ShouldBeGreaterThan(-1, qa + " was not rendered");
    int start = html.LastIndexOf("<img", qaAt, StringComparison.Ordinal);
    int end = html.IndexOf('>', qaAt, StringComparison.Ordinal);
    return html.Substring(start, end - start + 1);
  }
}
