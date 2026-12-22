#region Purpose
// Shared private helpers and the ShellHost double for the TimeWarpPage_Should_ partial class.
#endregion

namespace TimeWarpPageRender_;

[TestTag("Unit")]
internal partial class TimeWarpPage_Should_
{

  private static void SetProperty(object target, string name, object? value)
  {
    PropertyInfo? propertyInfo = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    propertyInfo.ShouldNotBeNull(name);
    propertyInfo.SetValue(target, value);
  }

  private static RenderFragment Text(string value) => renderTreeBuilder => renderTreeBuilder.AddContent(0, value);

  private static RenderFragment Mark(string dataQa, string text) => renderTreeBuilder =>
  {
    renderTreeBuilder.OpenElement(0, "span");
    renderTreeBuilder.AddAttribute(1, "data-qa", dataQa);
    renderTreeBuilder.AddContent(2, text);
    renderTreeBuilder.CloseElement();
  };

  private static async Task<string> RenderAsync
  (
    Dictionary<string, object> parameters,
    BrandOptions? brandOptions = null,
    ClaimsPrincipal? userClaimsPrincipal = null
  )
  {
    await using ServiceProvider serviceProvider = StaticRenderHost.CreateServices(brandOptions ?? new BrandOptions(), userClaimsPrincipal).BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      Dictionary<string, object?> hostParameters = new()
      {
        ["PageParameters"] = parameters
      };
      return (await htmlRenderer.RenderComponentAsync<ShellHost>(ParameterView.FromDictionary(hostParameters))).ToHtmlString();
    });
    return WebUtility.HtmlDecode(html);
  }

  private static async Task<string> RenderFocusedAsync(BrandOptions brandOptions)
  {
    await using ServiceProvider serviceProvider = StaticRenderHost.CreateServices(brandOptions).BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
      (await htmlRenderer.RenderComponentAsync<TimeWarpFocusedPage>(ParameterView.Empty)).ToHtmlString());
    return WebUtility.HtmlDecode(html);
  }

  private static string UserCardTag(string html)
  {
    int classAt = html.IndexOf("twe-user-card", StringComparison.Ordinal);
    classAt.ShouldBeGreaterThan(-1, "shell rendered no user card");
    int start = html.LastIndexOf('<', classAt, StringComparison.Ordinal);
    int end = html.IndexOf('>', classAt, StringComparison.Ordinal);
    return html.Substring(start, end - start + 1);
  }

  private sealed class ShellHost : ComponentBase
  {
    [Parameter] public Dictionary<string, object> PageParameters { get; set; } = new();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<TimeWarpPage>(0);
        childRenderTreeBuilder.AddMultipleAttributes(1, PageParameters);
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }
}
