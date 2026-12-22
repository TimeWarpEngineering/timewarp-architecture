#region Purpose
// Render FormField and assert the hint, default span, and full-width host contract.
#endregion

#region Design
// HtmlRenderer is enough — FormField is a Tier-1 leaf with no DI. Fluent hosts are
// child-component roots that isolation never stamps (Wall A). moved the host
// stretch from an inline <style> (HTML-encoded by prerender) into FormField.razor.css as
// `.twe-form-field__control ::deep > fluent-…`, so the scope stays on the wrapper. The test
// asserts those rules, that no `> *` isolation selector came back, and that the rendered
// component carries no <style> element.
#endregion

namespace FormFieldRender_;

[TestTag("Unit")]
internal class FormField_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FormField_Should_>();

  public static async Task Render_Control_Full_Width_And_Hint()
  {
    string css = ReadFormFieldCss();
    css.ShouldContain(".twe-form-field__control");
    css.ShouldContain("width: 100%");
    css.ShouldContain(".twe-form-field__hint");
    css.ShouldContain(".twe-form-field__label");
    css.ShouldContain("display: flex");
    css.ShouldNotContain(".twe-form-field__control > *");

    css.ShouldContain(".twe-form-field__control ::deep > fluent-text-input");
    css.ShouldContain(".twe-form-field__control ::deep > fluent-dropdown");
    css.ShouldContain(".twe-form-field__control ::deep > fluent-field");

    string razor = ReadFormFieldRazor();
    razor.ShouldNotContain("<style");

    await using ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, NullLoggerFactory.Instance);

    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      ParameterView parameterView = ParameterView.FromDictionary(
        new Dictionary<string, object?>
        {
          ["Label"] = "Display name",
          ["Hint"] = "Shown under the control",
          ["ChildContent"] = (RenderFragment)(renderTreeBuilder =>
          {
            renderTreeBuilder.OpenElement(0, "input");
            renderTreeBuilder.AddAttribute(1, "data-qa", "FormFieldControl");
            renderTreeBuilder.CloseElement();
          })
        });
      return (await htmlRenderer.RenderComponentAsync<FormField>(parameterView)).ToHtmlString();
    });

    html.ShouldContain("Display name");
    html.ShouldContain("Shown under the control");
    html.ShouldContain("twe-form-field__hint");
    html.ShouldContain("twe-form-field__control");
    html.ShouldContain("twe-form-field--span-12");
    html.ShouldContain("data-qa=\"FormFieldControl\"");
    html.ShouldNotContain("<style");
    html.ShouldNotContain("data-qa=\"AgentFilled\"");
  }

  public static async Task Render_Agent_Filled_Badge()
  {
    await using ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, NullLoggerFactory.Instance);

    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      ParameterView parameterView = ParameterView.FromDictionary(
        new Dictionary<string, object?>
        {
          ["Label"] = "Display name",
          ["AgentFilled"] = true,
          ["ChildContent"] = (RenderFragment)(renderTreeBuilder =>
          {
            renderTreeBuilder.OpenElement(0, "input");
            renderTreeBuilder.CloseElement();
          })
        });
      return (await htmlRenderer.RenderComponentAsync<FormField>(parameterView)).ToHtmlString();
    });

    html.ShouldContain("Display name");
    html.ShouldContain("Agent");
    html.ShouldContain("twe-badge--info");
    html.ShouldContain("data-qa=\"AgentFilled\"");
    html.ShouldNotContain("<style");
  }

  private static string ReadFormFieldCss() => ReadFormFieldSource("FormField.razor.css");

  private static string ReadFormFieldRazor() => ReadFormFieldSource("FormField.razor");

  private static string ReadFormFieldSource(string fileName)
  {
    string repoRoot = FindRepoRoot();
    string path = Path.Combine(
      repoRoot,
      "source",
      "container-apps",
      "web",
      "projects",
      "web-spa",
      "components",
      "forms",
      fileName);
    File.Exists(path).ShouldBeTrue(path);
    return File.ReadAllText(path);
  }

  private static string FindRepoRoot()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null)
    {
      if (File.Exists(Path.Combine(directoryInfo.FullName, "source", "Directory.Build.props")))
      {
        return directoryInfo.FullName;
      }

      directoryInfo = directoryInfo.Parent;
    }

    throw new InvalidOperationException("Could not locate repo root from " + AppContext.BaseDirectory);
  }
}
