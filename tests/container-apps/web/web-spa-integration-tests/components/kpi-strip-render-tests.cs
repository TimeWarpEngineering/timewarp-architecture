#region Purpose
// Render KpiStrip with HtmlRenderer and pin child content and attribute passthrough.
#endregion

#region Design
// KpiStrip is a Tier-1 composite with no DI, so a bare ServiceCollection host is enough.
// The root is a native div. A caller class binds to Class; other unmatched attributes splat onto
// the root. Child content sits between the end of the root's opening tag and its closing div.
// The component authors no style element. The grid itself is CSS, not markup.
#endregion

namespace KpiStripRender_;

[TestTag("Unit")]
internal class KpiStrip_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<KpiStrip_Should_>();

  public static async Task Render_Child_Content_Inside_The_Strip()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["ChildContent"] = (RenderFragment)(renderTreeBuilder =>
      {
        renderTreeBuilder.OpenElement(0, "span");
        renderTreeBuilder.AddAttribute(1, "data-qa", "StripChild");
        renderTreeBuilder.AddContent(2, "12");
        renderTreeBuilder.CloseElement();
      })
    });

    string markup = html.TrimEnd();
    string root = RootTag(markup);
    root.ShouldContain("twe-kpi-strip");
    markup.ShouldEndWith("</div>");
    int openingEnd = markup.IndexOf(root, StringComparison.Ordinal) + root.Length;
    int closeAt = markup.IndexOf("</div>", openingEnd, StringComparison.Ordinal);
    closeAt.ShouldBe(markup.Length - "</div>".Length);
    markup[openingEnd..closeAt].ShouldContain("data-qa=\"StripChild\"");
    markup.ShouldContain("12");
    markup.ShouldNotContain("<style");
  }

  public static async Task Pass_Extra_Attributes_To_The_Root()
  {
    string html = await RenderAsync(new Dictionary<string, object?>
    {
      ["data-testid"] = "strip-mark",
      ["class"] = "caller-mark"
    });

    string root = RootTag(html);
    root.ShouldContain("twe-kpi-strip");
    root.ShouldContain("data-testid=\"strip-mark\"");
    root.ShouldContain("caller-mark");
  }

  private static async Task<string> RenderAsync(Dictionary<string, object?> parameters)
  {
    await using ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, NullLoggerFactory.Instance);
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
      (await htmlRenderer.RenderComponentAsync<KpiStrip>(ParameterView.FromDictionary(parameters))).ToHtmlString());
    return WebUtility.HtmlDecode(html);
  }

  private static string RootTag(string html)
  {
    int classAt = html.IndexOf("twe-kpi-strip", StringComparison.Ordinal);
    classAt.ShouldBeGreaterThan(-1, "kpi strip rendered no root");
    int start = html.LastIndexOf('<', classAt, StringComparison.Ordinal);
    int end = html.IndexOf('>', classAt, StringComparison.Ordinal);
    return html.Substring(start, end - start + 1);
  }
}
