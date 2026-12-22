#region Purpose
// Shared private helpers and nested test doubles (probes, PaletteSpa) for the CommandPalette_Should_ partial class.
#endregion

namespace CommandPalette_;

[TestTag("Unit")]
internal partial class CommandPalette_Should_
{

  private static async Task<string> RenderShellModalsAsync(IServiceProvider serviceProvider, string? activeModalId)
  {
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    return await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      ParameterView parameterView = ParameterView.FromDictionary(new Dictionary<string, object?>
      {
        [nameof(ModalController.ActiveModalId)] = activeModalId,
        [nameof(ModalController.ModalContainers)] = (RenderFragment)(renderTreeBuilder =>
        {
          renderTreeBuilder.OpenComponent<CommandPalette>(0);
          renderTreeBuilder.CloseComponent();
        }),
      });
      return (await htmlRenderer.RenderComponentAsync<ModalController>(parameterView)).ToHtmlString();
    });
  }

  private static ActionRosterEntry Probe(string name, Type actionType) =>
    new(name, typeof(CounterState), actionType, 0, null, static (_, _) => Task.CompletedTask);

  private static ActionCatalogEntry Metadata(string name, Type actionType, string? displayName, ActionVisibility actionVisibility = ActionVisibility.Human) =>
    new
    (
      name,
      "Run the probe.",
      [],
      actionVisibility,
      typeof(CounterState),
      actionType,
      [],
      "{}",
      static (_, _, _) => Task.CompletedTask,
      displayName
    );

  private sealed class ProbeOnce;

  private sealed class ProbeTwice;

  private sealed class AskOverride : IActionDisplayOverride
  {
    public ActionDisplay? Find(ActionRosterEntry actionRosterEntry) =>
      actionRosterEntry.Name == "AgentSurface.OpenAskPanel" ? new ActionDisplay("Ask Akili", "Open the docked assistant panel.") : null;
  }

  private static CommandPaletteRow Row(string name, string description) =>
    new(name, description, CommandPaletteRowKind.Page, "/" + name);

  private sealed class PaletteSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public ClaimsPrincipal UserClaimsPrincipal { get; }

    public PaletteSpa(string[]? permissions)
    {
      UserClaimsPrincipal = permissions is null
        ? new ClaimsPrincipal(new ClaimsIdentity())
        : new ClaimsPrincipal(new ClaimsIdentity(
          [
            new Claim("sub", Guid.NewGuid().ToString()),
            .. permissions.Select(static permission => new Claim(PermissionIds.ClaimType, permission)),
          ],
          authenticationType: "test"));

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
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new FixedAuthenticationStateProvider(UserClaimsPrincipal));
      serviceCollection.AddScoped(_ => A.Fake<IJSRuntime>());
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

  private sealed class FixedAuthenticationStateProvider(ClaimsPrincipal userClaimsPrincipal) : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(userClaimsPrincipal));
  }
}
