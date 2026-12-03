#region Purpose
// Render CheckboxField and assert its CSS isolation contract, Ask Tag mark, Agent badge, span, and label binding.
#endregion

#region Design
// HtmlRenderer over StaticRenderHost supplies FluentUI's LibraryConfiguration so FluentCheckbox
// renders <fluent-field label-position="after"> with <label slot="label" for="…"> and
// <fluent-checkbox id="…" slot="input">. The test checks isolated CSS rules (no <style>, no
// inline style, ::deep anchored on .twe-checkbox-field__row, :not(:defined) first-paint rule),
// AskTagMark.FieldKind, Span, Disabled, unmatched attributes (data-qa), and Agent badge both
// via AgentFilled and via cascaded IAgentFilledFields (FormPrefillScope).
#endregion

namespace CheckboxFieldRender_;

using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging.Abstractions;
using TimeWarp.Architecture.Components;

[TestTag("Unit")]
internal partial class CheckboxField_Should_
{
  [GeneratedRegex("<label[^>]*\\bfor=\"([^\"]+)\"", RegexOptions.CultureInvariant)]
  private static partial Regex LabelForRegex();

  [GeneratedRegex("<fluent-checkbox[^>]*\\bid=\"([^\"]+)\"", RegexOptions.CultureInvariant)]
  private static partial Regex CheckboxIdRegex();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CheckboxField_Should_>();

  public static async Task Render_Label_Beside_Box_With_Hint_And_Ask_Tag_Mark()
  {
    string css = ReadCheckboxFieldSource("CheckboxField.razor.css");
    css.ShouldContain(".twe-checkbox-field__row ::deep fluent-field");
    css.ShouldContain(".twe-checkbox-field__row ::deep fluent-checkbox");
    css.ShouldContain(".twe-checkbox-field__row ::deep fluent-field > label[slot=\"label\"]");
    css.ShouldContain(":not(:defined)");
    css.ShouldContain("var(--twe-space-2)");
    css.ShouldContain("var(--twe-text-body)");
    css.ShouldContain("var(--twe-ink)");
    css.ShouldContain("var(--twe-muted)");
    css.ShouldContain(".twe-checkbox-field__hint");

    string razor = ReadCheckboxFieldSource("CheckboxField.razor");
    razor.ShouldNotContain("<style");
    razor.ShouldNotContain("style=");

    await using ServiceProvider services = StaticRenderHost.CreateServices().BuildServiceProvider();
    await using HtmlRenderer renderer = new(services, NullLoggerFactory.Instance);

    string html = await renderer.Dispatcher.InvokeAsync(async () =>
    {
      ParameterView parameters = ParameterView.FromDictionary(
        new Dictionary<string, object?>
        {
          ["Value"] = true,
          ["Label"] = "Show on events page",
          ["Hint"] = "Make this event visible on your profile.",
          ["data-qa"] = "EventVisibility",
        });
      return (await renderer.RenderComponentAsync<CheckboxField>(parameters)).ToHtmlString();
    });

    html.ShouldContain("twe-checkbox-field--span-12");
    html.ShouldContain("data-ask-tag=\"field\"");
    html.ShouldContain("data-ask-tag-label=\"Show on events page\"");
    html.ShouldContain("data-qa=\"EventVisibility\"");
    html.ShouldContain("label-position=\"after\"");
    html.ShouldContain("Show on events page");
    html.ShouldContain("twe-checkbox-field__hint twe-type-helper");
    html.ShouldContain("Make this event visible on your profile.");
    html.ShouldContain("checked=\"true\"");
    html.ShouldNotContain("aria-label=");
    html.ShouldNotContain("<style");
    html.ShouldNotContain("data-qa=\"AgentFilled\"");

    Match labelFor = LabelForRegex().Match(html);
    Match inputId = CheckboxIdRegex().Match(html);
    labelFor.Success.ShouldBeTrue(html);
    inputId.Success.ShouldBeTrue(html);
    labelFor.Groups[1].Value.ShouldBe(inputId.Groups[1].Value);
  }

  public static async Task Render_Agent_Badge_Span_And_Disabled()
  {
    await using ServiceProvider services = StaticRenderHost.CreateServices().BuildServiceProvider();
    await using HtmlRenderer renderer = new(services, NullLoggerFactory.Instance);

    string html = await renderer.Dispatcher.InvokeAsync(async () =>
    {
      ParameterView parameters = ParameterView.FromDictionary(
        new Dictionary<string, object?>
        {
          ["Value"] = true,
          ["Label"] = "Notifications",
          ["Span"] = 6,
          ["Disabled"] = true,
          ["AgentFilled"] = true,
        });
      return (await renderer.RenderComponentAsync<CheckboxField>(parameters)).ToHtmlString();
    });

    html.ShouldContain("twe-checkbox-field--span-6");
    html.ShouldContain("disabled");
    html.ShouldContain("data-qa=\"AgentFilled\"");
    html.ShouldContain("twe-badge--info");
    html.ShouldContain("Agent");
    html.ShouldNotContain("<style");
  }

  public static async Task Show_Agent_Badge_From_Cascaded_Prefill_Scope()
  {
    await using ServiceProvider services = StaticRenderHost.CreateServices().BuildServiceProvider();
    await using HtmlRenderer renderer = new(services, NullLoggerFactory.Instance);

    string filledHtml = await RenderWithScopeAsync(renderer, new StubAgentFilledFields("Notifications"), "Notifications");
    filledHtml.ShouldContain("data-qa=\"AgentFilled\"");

    string untouchedHtml = await RenderWithScopeAsync(renderer, new StubAgentFilledFields("OtherField"), "Notifications");
    untouchedHtml.ShouldNotContain("data-qa=\"AgentFilled\"");
  }

  private static Task<string> RenderWithScopeAsync(HtmlRenderer renderer, IAgentFilledFields scope, string field) =>
    renderer.Dispatcher.InvokeAsync(async () =>
    {
      ParameterView parameters = ParameterView.FromDictionary(
        new Dictionary<string, object?>
        {
          [nameof(ScopeHost.Scope)] = scope,
          [nameof(ScopeHost.Field)] = field,
        });
      return (await renderer.RenderComponentAsync<ScopeHost>(parameters)).ToHtmlString();
    });

  private static string ReadCheckboxFieldSource(string fileName)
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
    DirectoryInfo? dir = new(AppContext.BaseDirectory);
    while (dir is not null)
    {
      if (File.Exists(Path.Combine(dir.FullName, "source", "Directory.Build.props")))
      {
        return dir.FullName;
      }

      dir = dir.Parent;
    }

    throw new InvalidOperationException("Could not locate repo root from " + AppContext.BaseDirectory);
  }

  private sealed class StubAgentFilledFields(string markedField) : IAgentFilledFields
  {
    public bool IsAgentFilled(string field) => string.Equals(field, markedField, StringComparison.Ordinal);
  }

  private sealed class ScopeHost : ComponentBase
  {
    [Parameter] public IAgentFilledFields? Scope { get; set; }
    [Parameter] public string Field { get; set; } = "";

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingValue<IAgentFilledFields>>(0);
      builder.AddComponentParameter(1, nameof(CascadingValue<>.Value), Scope);
      builder.AddComponentParameter(2, nameof(CascadingValue<>.ChildContent), (RenderFragment)(child =>
      {
        child.OpenComponent<CheckboxField>(0);
        child.AddComponentParameter(1, nameof(CheckboxField.Label), "Notifications");
        child.AddComponentParameter(2, nameof(CheckboxField.Field), Field);
        child.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }
}
