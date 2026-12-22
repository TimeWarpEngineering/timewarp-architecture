#region Purpose
// The Ask composer's edit-mode pill shows the current mode and offers both modes as a
// radio menu, and choosing a mode is the existing SetEditMode action.
#endregion

#region Design
// C-create in-proc SPA ServiceProvider per test, the starter-prompt tests' container shape.
// AskEditModePill renders with HtmlRenderer, which has no fluent-menu web component, so opening the
// menu and the keyboard path are the Playwright Ask surface test. Here the rendered markup is pinned:
// the pill's label, accessible name and data-mode follow the state, and the checked radio item
// moves with it after the action is sent through the real pipeline.
#endregion

namespace AskEditModePill_;

[TestTag("Unit")]
internal partial class AskEditModePill_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskEditModePill_Should_>();

  public static async Task Show_Ask_First_By_Default_With_Both_Options()
  {
    using PillSpa pillSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(pillSpa);

    string html = await RenderAsync(spaTestScope);

    string pill = TagOf(html, "AskEditMode");
    pill.ShouldContain("aria-label=\"Edit mode: Ask before editing\"");
    pill.ShouldContain("data-mode=\"AskBeforeEditing\"");
    html.ShouldContain("Ask first");
    html.ShouldContain("Review and approve each change");
    html.ShouldContain("Always allow edits for this conversation");
    TagOf(html, "AskBeforeEditing").ShouldContain("role=\"menuitemradio\"");
    TagOf(html, "AskAutomaticallyEdit").ShouldContain("role=\"menuitemradio\"");
    IsChecked(html, "AskBeforeEditing").ShouldBeTrue();
    IsChecked(html, "AskAutomaticallyEdit").ShouldBeFalse();
  }

  public static async Task Reflect_The_Mode_SetEditMode_Chose()
  {
    using PillSpa pillSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(pillSpa);

    await spaTestScope.Send(new AgentSurfaceState.SetEditModeActionSet.Action(AgentEditMode.AutomaticallyEdit));
    string html = await RenderAsync(spaTestScope);

    spaTestScope.Store.GetState<AgentSurfaceState>().AgentEditMode.ShouldBe(AgentEditMode.AutomaticallyEdit);
    string pill = TagOf(html, "AskEditMode");
    pill.ShouldContain("aria-label=\"Edit mode: Automatically edit\"");
    pill.ShouldContain("data-mode=\"AutomaticallyEdit\"");
    html.ShouldContain("Auto-edit");
    html.ShouldNotContain(">Ask first<");
    IsChecked(html, "AskAutomaticallyEdit").ShouldBeTrue();
    IsChecked(html, "AskBeforeEditing").ShouldBeFalse();

    await spaTestScope.Send(new AgentSurfaceState.SetEditModeActionSet.Action(AgentEditMode.AskBeforeEditing));
    html = await RenderAsync(spaTestScope);
    TagOf(html, "AskEditMode").ShouldContain("data-mode=\"AskBeforeEditing\"");
    IsChecked(html, "AskBeforeEditing").ShouldBeTrue();
  }

  private static async Task<string> RenderAsync(SpaTestScope spaTestScope)
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    return await htmlRenderer.Dispatcher.InvokeAsync(async () => (await htmlRenderer.RenderComponentAsync<AskEditModePill>()).ToHtmlString());
  }

  private static string TagOf(string html, string dataQa)
  {
    string? tag = OpeningTag().Matches(html)
      .Select(static match => match.Value)
      .FirstOrDefault(value => value.Contains($"data-qa=\"{dataQa}\"", StringComparison.Ordinal));
    tag.ShouldNotBeNull(dataQa);
    return tag;
  }

  private static bool IsChecked(string html, string dataQa) =>
    CheckedAttribute().IsMatch(TagOf(html, dataQa));

  [GeneratedRegex("<[^>]+>")]
  private static partial Regex OpeningTag();

  [GeneratedRegex("\\schecked(\\s|=|>|/)")]
  private static partial Regex CheckedAttribute();

  private sealed class PillSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }

    public PillSpa()
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
      serviceCollection.AddFluentUIComponents();
      serviceCollection.AddWebSpaGeneratedMediator();
      serviceCollection.AddTimeWarpState
      (
        timeWarpStateOptions =>
        {
          timeWarpStateOptions.Assemblies =
          [
            typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
            typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
          ];
        }
      );
      serviceCollection.AddTimeWarpStateBlazor();
      serviceCollection.AddActionCatalog(typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly);
      serviceCollection.AddTimeWarpStatePersistence();
      serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new AnonymousAuthenticationStateProvider());
      serviceCollection.AddScoped<IJSRuntime, NoJsRuntime>();
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();

      ServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }

  private sealed class NoJsRuntime : IJSRuntime
  {
#pragma warning disable BL0016
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
      throw new NotSupportedException(identifier);
  }

  private sealed class AnonymousAuthenticationStateProvider : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
  }
}
