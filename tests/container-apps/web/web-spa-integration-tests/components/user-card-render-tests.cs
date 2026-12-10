#region Purpose
// Render UserCard with HtmlRenderer and pin the name, detail, button, and attributes.
#endregion

#region Design
// UserCard is a Tier-1 leaf. Avatar needs no services, so a bare ServiceCollection host is enough.
// OnClick makes the root a button. No OnClick makes the root a div.
// A blank Detail omits the detail line. Class and unmatched attributes land on that root. The component authors no style element.
// A missing or whitespace Image keeps the initials circle. A set Image is a decorative img and omits Avatar.
#endregion

namespace UserCardRender_;

[TestTag("Unit")]
internal class UserCard_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<UserCard_Should_>();

  public static async Task Render_The_Name_And_Initials()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Name"] = "Ada Lovelace"
    });

    RootTag(html).ShouldContain("twe-user-card");
    html.ShouldContain("twe-user-card__name");
    html.ShouldContain("Ada Lovelace");
    html.ShouldContain("AL");
    html.ShouldContain("twe-avatar");
    html.ShouldNotContain("twe-user-card__avatar");
    html.ShouldNotContain("twe-user-card__detail");
    html.ShouldNotContain("<style");
  }

  public static async Task Keep_The_Initials_When_Image_Is_Blank()
  {
    foreach (string image in new[] { "", "   ", "\t\n" })
    {
      string html = await RenderAsync(new Dictionary<string, object?>
      {
        ["Name"] = "Ada Lovelace",
        ["Image"] = image
      });

      html.ShouldContain("twe-avatar");
      html.ShouldContain("AL");
      html.ShouldNotContain("twe-user-card__avatar");
      html.ShouldNotContain("<img");
      html.ShouldNotContain("<style");
    }
  }

  public static async Task Render_A_Decorative_Image_When_Image_Is_Set()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Name"] = "Ada Lovelace",
      ["Detail"] = "ada@example.test",
      ["Image"] = "https://example.test/ada.png",
      ["OnClick"] = EventCallback.Factory.Create(new object(), static () => { })
    });

    string root = RootTag(html);
    root.ShouldStartWith("<button ");
    html.ShouldContain("class=\"twe-user-card__avatar\"");
    html.ShouldContain("src=\"https://example.test/ada.png\"");
    html.ShouldContain("alt=\"\"");
    html.ShouldContain("aria-hidden=\"true\"");
    html.ShouldNotContain("twe-avatar");
    html.ShouldNotContain(">AL<");
    html.ShouldContain("Ada Lovelace");
    html.ShouldContain("ada@example.test");
    html.ShouldNotContain("<style");
  }

  public static async Task Omit_A_Blank_Detail()
  {
    string blank = await RenderAsync(new Dictionary<string, object?>
    {
      ["Name"] = "Ada Lovelace",
      ["Detail"] = "   "
    });

    blank.ShouldNotContain("twe-user-card__detail");

    string shown = await RenderAsync(new Dictionary<string, object?>
    {
      ["Name"] = "Ada Lovelace",
      ["Detail"] = "ada@example.test"
    });

    shown.ShouldContain("twe-user-card__detail");
    shown.ShouldContain("ada@example.test");
  }

  public static async Task Render_A_Button_When_OnClick_Is_Set()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Name"] = "Ada Lovelace",
      ["OnClick"] = EventCallback.Factory.Create(new object(), static () => { })
    });

    string root = RootTag(html);
    root.ShouldStartWith("<button ");
    root.ShouldContain("type=\"button\"");
    root.ShouldContain("class=\"twe-user-card\"");
    root.ShouldNotContain("href");
  }

  public static async Task Render_A_Div_Without_OnClick()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Name"] = "Ada Lovelace"
    });

    string root = RootTag(html);
    root.ShouldStartWith("<div ");
    root.ShouldContain("class=\"twe-user-card\"");
    root.ShouldNotContain("href");
  }

  public static async Task Merge_Class_And_Extra_Attributes_Onto_The_Root()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["Name"] = "Ada Lovelace",
      ["Class"] = "is-sample",
      ["data-qa"] = "user-mark"
    });

    string root = RootTag(html);
    root.ShouldContain("twe-user-card");
    root.ShouldContain("is-sample");
    root.ShouldContain("data-qa=\"user-mark\"");
    html.ShouldNotContain("<style");
  }

  private static async Task<string> RenderAsync(Dictionary<string, object?> parameters)
  {
    await using ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, NullLoggerFactory.Instance);
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
      (await htmlRenderer.RenderComponentAsync<UserCard>(ParameterView.FromDictionary(parameters))).ToHtmlString());
    return WebUtility.HtmlDecode(html);
  }

  private static string RootTag(string html)
  {
    int classAt = html.IndexOf("twe-user-card", StringComparison.Ordinal);
    classAt.ShouldBeGreaterThan(-1, "user card rendered no root");
    int start = html.LastIndexOf('<', classAt, StringComparison.Ordinal);
    int end = html.IndexOf('>', classAt, StringComparison.Ordinal);
    return html.Substring(start, end - start + 1);
  }
}
