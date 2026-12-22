#region Purpose
// RoleForm clears its dirty bit and replaces Command before ChangeRoute on a successful create.
#endregion

#region Design
// Bug B2. The create API is scripted. A successful response changes LastCreatedRoleId,
// so HandleValidSubmit replaces Command, awaits SetFormDirty(false), then ChangeRoute.
// The renderer and the listener share the SpaTestScope, so the dirty bit and the handler see
// one store. The listener is called directly: TestNavigationManager.NavigateToCore does not
// notify location-changing handlers. A failed create leaves the command and the dirty bit.
// The suite project is not a standalone Jaribu runfile.
#endregion

namespace RoleFormSave_;

[TestTag("Unit")]
internal class SaveThenNavigate_Should_
{
  private static readonly string Form =
    FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));

  private static readonly RoleId CreatedRoleId = RoleId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SaveThenNavigate_Should_>();

  public static async Task SuccessfulCreate_Should_ClearDirtyBeforeNavigation()
  {
    using RoleSpa roleSpa = new(succeed: true);
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);
    roleSpa.ComponentsCapturingActivator.ServicesServiceProvider = spaTestScope.ServiceProvider;
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = RendererFor(spaTestScope);
    (RoleForm roleForm, FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope) =
      await Render(interactiveHtmlRenderer, roleSpa);

    CommandOf(roleForm).Name = "Auditor";
    CommandOf(roleForm).Description = "Reviews";
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(formPrefillScope);
    spaTestScope.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();

    await Submit(interactiveHtmlRenderer, roleForm);

    CommandOf(roleForm).Name.ShouldBeNull();
    spaTestScope.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();
    spaTestScope.Store.GetState<RoleState>().LastCreatedRoleId.ShouldBe(CreatedRoleId);

    UnsavedChangesState.NavigationListener navigationListener =
      spaTestScope.ServiceProvider.GetRequiredService<UnsavedChangesState.NavigationListener>();
    LocationChangingContext locationChangingContext = new()
    {
      TargetLocation = "http://localhost/Admin/Roles/" + CreatedRoleId.Value,
      IsNavigationIntercepted = true
    };
    await navigationListener.HandleLocationChangingAsync(locationChangingContext);

    Prevented(locationChangingContext).ShouldBeFalse();
    spaTestScope.Store.GetState<UnsavedChangesState>().LeavePromptOpen.ShouldBeFalse();
  }

  public static async Task FailedCreate_Should_StayDirty()
  {
    using RoleSpa roleSpa = new(succeed: false);
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);
    roleSpa.ComponentsCapturingActivator.ServicesServiceProvider = spaTestScope.ServiceProvider;
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = RendererFor(spaTestScope);
    (RoleForm roleForm, FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope) =
      await Render(interactiveHtmlRenderer, roleSpa);

    CommandOf(roleForm).Name = "Auditor";
    CommandOf(roleForm).Description = "Reviews";
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(formPrefillScope);
    spaTestScope.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();

    await Submit(interactiveHtmlRenderer, roleForm);

    CommandOf(roleForm).Name.ShouldBe("Auditor");
    spaTestScope.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();
    spaTestScope.Store.GetState<RoleState>().LastCreatedRoleId.ShouldBeNull();
  }

  private static InteractiveHtmlRenderer RendererFor(SpaTestScope spaTestScope) =>
    new(spaTestScope.ServiceProvider, spaTestScope.ServiceProvider.GetRequiredService<ILoggerFactory>());

  private static bool Prevented(LocationChangingContext locationChangingContext)
  {
    PropertyInfo propertyInfo = typeof(LocationChangingContext).GetProperty
    (
      "DidPreventNavigation",
      BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("DidPreventNavigation");
    return (bool)(propertyInfo.GetValue(locationChangingContext) ?? false);
  }

  private static async Task Submit(InteractiveHtmlRenderer interactiveHtmlRenderer, RoleForm roleForm)
  {
    MethodInfo methodInfo = typeof(RoleForm).GetMethod
    (
      "HandleValidSubmit",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("HandleValidSubmit");

    await interactiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      Task task = (Task?)methodInfo.Invoke(roleForm, null)
        ?? throw new InvalidOperationException("HandleValidSubmit returned no task.");
      await task;
    });
  }

  private static async Task<(RoleForm Form, FormPrefillScope<RoleState.CreateRoleActionSet.Action> Prefill)> Render
  (
    InteractiveHtmlRenderer interactiveHtmlRenderer,
    RoleSpa roleSpa
  )
  {
    FormCapture formCapture = new();
    HtmlRootComponent htmlRootComponent = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
      interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(FormHost),
        ParameterView.FromDictionary(new Dictionary<string, object?>
        {
          [nameof(FormHost.FormCapture)] = formCapture
        })));
    await htmlRootComponent.QuiescenceTask;
    RoleForm roleForm = formCapture.RoleForm ?? throw new InvalidOperationException("RoleForm did not render.");
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope =
      roleSpa.ComponentsCapturingActivator.Scopes.Single();
    return (roleForm, formPrefillScope);
  }

  private static CreateRole.Command CommandOf(RoleForm roleForm)
  {
    PropertyInfo propertyInfo = typeof(RoleForm).GetProperty
    (
      "Command",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("Command");
    return (CreateRole.Command?)propertyInfo.GetValue(roleForm) ?? throw new InvalidOperationException("Command");
  }

  private sealed class FormCapture
  {
    public RoleForm? RoleForm { get; set; }
  }

  private sealed class FormHost : ComponentBase
  {
    [Parameter] public FormCapture? FormCapture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<RoleForm>(0);
        childRenderTreeBuilder.AddComponentReferenceCapture(1, instance =>
        {
          if (FormCapture is not null)
          {
            FormCapture.RoleForm = (RoleForm)instance;
          }
        });
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class RoleSpa : ISpaTestApplication, IDisposable
  {
    private readonly ServiceProvider ProviderServiceProvider;

    public RoleSpa(bool succeed)
    {
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "ada")], authenticationType: "test");
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity));
      serviceCollection.AddScoped<NavigationManager, LockingTestNavigationManager>();
      serviceCollection.AddSingleton<IWebServerApiService>(new ScriptedCreateRoleApi(succeed, CreatedRoleId));
      serviceCollection.AddScoped<UnsavedChangesState.NavigationListener>();
      ComponentsCapturingActivator = new CapturingActivator();
      serviceCollection.AddSingleton<IComponentActivator>(ComponentsCapturingActivator);
      ProviderServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public IServiceProvider ServiceProvider => ProviderServiceProvider;

    public CapturingActivator ComponentsCapturingActivator { get; }

    public void Dispose() => ProviderServiceProvider.Dispose();
  }

  private sealed class CapturingActivator : IComponentActivator
  {
    public IServiceProvider? ServicesServiceProvider { get; set; }

    public List<FormPrefillScope<RoleState.CreateRoleActionSet.Action>> Scopes { get; } = [];

    public IComponent CreateInstance(Type componentType)
    {
      ArgumentNullException.ThrowIfNull(componentType);
      IServiceProvider serviceProvider = ServicesServiceProvider ?? throw new InvalidOperationException("Component services are not set.");
      IComponent component = (IComponent)ActivatorUtilities.CreateInstance(serviceProvider, componentType);
      if (component is FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope)
      {
        Scopes.Add(formPrefillScope);
      }

      return component;
    }
  }

  private sealed class ScriptedCreateRoleApi(bool succeed, RoleId roleId) : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = apiRequest;
      _ = cancellationToken;
      if (!succeed)
      {
        SharedProblemDetails sharedProblemDetails = new()
        {
          Status = 400,
          Title = "Create failed"
        };
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(sharedProblemDetails);
      }

      CreateRole.Response createdResponse = new(roleId);
      if (createdResponse is TResponse response)
      {
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response);
      }

      SharedProblemDetails missingSharedProblemDetails = new()
      {
        Status = 500,
        Title = "No scripted response for " + typeof(TResponse).Name + "."
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(missingSharedProblemDetails);
    }
  }
}
