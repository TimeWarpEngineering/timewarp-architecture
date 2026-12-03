#region Purpose
// RoleForm clears its dirty bit and replaces Command before ChangeRoute on a successful create.
#endregion

#region Design
// Task 542 bug B2. The create API is scripted. A successful response changes LastCreatedRoleId,
// so HandleValidSubmit replaces Command, awaits SetFormDirty(false), then ChangeRoute.
// The renderer and the listener share the SpaTestScope, so the dirty bit and the handler see
// one store. The listener is called directly: TestNavigationManager.NavigateToCore does not
// notify location-changing handlers. A failed create leaves the command and the dirty bit.
// The suite project is not a standalone Jaribu runfile.
#endregion

namespace RoleFormSave_;

using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;
using TimeWarp.Architecture.Features.Admin.Roles;
using TimeWarp.Architecture.Features.Applications;
using TimeWarp.Architecture.Services;
using TimeWarp.Foundation.Features;

[TestTag("Unit")]
internal class SaveThenNavigate_Should_
{
  private static readonly string Form =
    FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));

  private static readonly Guid CreatedRoleId = Guid.Parse("11111111-1111-1111-1111-111111111111");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SaveThenNavigate_Should_>();

  public static async Task SuccessfulCreate_Should_ClearDirtyBeforeNavigation()
  {
    using RoleSpa spa = new(succeed: true);
    using SpaTestScope scope = SpaTestScope.Create(spa);
    spa.Components.Services = scope.ServiceProvider;
    await using InteractiveHtmlRenderer renderer = RendererFor(scope);
    (RoleForm form, FormPrefillScope<RoleState.CreateRoleActionSet.Action> prefill) =
      await Render(renderer, spa);

    CommandOf(form).Name = "Auditor";
    CommandOf(form).Description = "Reviews";
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(prefill);
    scope.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();

    await Submit(renderer, form);

    CommandOf(form).Name.ShouldBeNull();
    scope.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();
    scope.Store.GetState<RoleState>().LastCreatedRoleId.ShouldBe(CreatedRoleId);

    UnsavedChangesState.NavigationListener listener =
      scope.ServiceProvider.GetRequiredService<UnsavedChangesState.NavigationListener>();
    LocationChangingContext context = new()
    {
      TargetLocation = "http://localhost/Admin/Roles/" + CreatedRoleId,
      IsNavigationIntercepted = true
    };
    await listener.HandleLocationChangingAsync(context);

    Prevented(context).ShouldBeFalse();
    scope.Store.GetState<UnsavedChangesState>().LeavePromptOpen.ShouldBeFalse();
  }

  public static async Task FailedCreate_Should_StayDirty()
  {
    using RoleSpa spa = new(succeed: false);
    using SpaTestScope scope = SpaTestScope.Create(spa);
    spa.Components.Services = scope.ServiceProvider;
    await using InteractiveHtmlRenderer renderer = RendererFor(scope);
    (RoleForm form, FormPrefillScope<RoleState.CreateRoleActionSet.Action> prefill) =
      await Render(renderer, spa);

    CommandOf(form).Name = "Auditor";
    CommandOf(form).Description = "Reviews";
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(prefill);
    scope.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();

    await Submit(renderer, form);

    CommandOf(form).Name.ShouldBe("Auditor");
    scope.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();
    scope.Store.GetState<RoleState>().LastCreatedRoleId.ShouldBeNull();
  }

  private static InteractiveHtmlRenderer RendererFor(SpaTestScope scope) =>
    new(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ILoggerFactory>());

  private static bool Prevented(LocationChangingContext context)
  {
    PropertyInfo property = typeof(LocationChangingContext).GetProperty
    (
      "DidPreventNavigation",
      BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("DidPreventNavigation");
    return (bool)(property.GetValue(context) ?? false);
  }

  private static async Task Submit(InteractiveHtmlRenderer renderer, RoleForm form)
  {
    MethodInfo method = typeof(RoleForm).GetMethod
    (
      "HandleValidSubmit",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("HandleValidSubmit");

    await renderer.Dispatcher.InvokeAsync(async () =>
    {
      Task task = (Task?)method.Invoke(form, null)
        ?? throw new InvalidOperationException("HandleValidSubmit returned no task.");
      await task;
    });
  }

  private static async Task<(RoleForm Form, FormPrefillScope<RoleState.CreateRoleActionSet.Action> Prefill)> Render
  (
    InteractiveHtmlRenderer renderer,
    RoleSpa spa
  )
  {
    FormCapture capture = new();
    HtmlRootComponent root = await renderer.Dispatcher.InvokeAsync(() =>
      renderer.BeginRenderingComponent(
        typeof(FormHost),
        ParameterView.FromDictionary(new Dictionary<string, object?>
        {
          [nameof(FormHost.Capture)] = capture
        })));
    await root.QuiescenceTask;
    RoleForm form = capture.Form ?? throw new InvalidOperationException("RoleForm did not render.");
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> prefill =
      spa.Components.Scopes.Single();
    return (form, prefill);
  }

  private static CreateRole.Command CommandOf(RoleForm form)
  {
    PropertyInfo property = typeof(RoleForm).GetProperty
    (
      "Command",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("Command");
    return (CreateRole.Command?)property.GetValue(form) ?? throw new InvalidOperationException("Command");
  }

  private sealed class FormCapture
  {
    public RoleForm? Form { get; set; }
  }

  private sealed class FormHost : ComponentBase
  {
    [Parameter] public FormCapture? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(child =>
      {
        child.OpenComponent<RoleForm>(0);
        child.AddComponentReferenceCapture(1, instance =>
        {
          if (Capture is not null)
          {
            Capture.Form = (RoleForm)instance;
          }
        });
        child.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class RoleSpa : ISpaTestApplication, IDisposable
  {
    private readonly ServiceProvider Provider;

    public RoleSpa(bool succeed)
    {
      ClaimsIdentity identity = new([new Claim(ClaimTypes.Name, "ada")], authenticationType: "test");
      ServiceCollection services = StaticRenderHost.CreateServices(user: new ClaimsPrincipal(identity));
      services.AddScoped<NavigationManager, LockingTestNavigationManager>();
      services.AddSingleton<IWebServerApiService>(new ScriptedCreateRoleApi(succeed, CreatedRoleId));
      services.AddScoped<UnsavedChangesState.NavigationListener>();
      Components = new CapturingActivator();
      services.AddSingleton<IComponentActivator>(Components);
      Provider = services.BuildServiceProvider();
    }

    public IServiceProvider ServiceProvider => Provider;

    public CapturingActivator Components { get; }

    public void Dispose() => Provider.Dispose();
  }

  private sealed class CapturingActivator : IComponentActivator
  {
    public IServiceProvider? Services { get; set; }

    public List<FormPrefillScope<RoleState.CreateRoleActionSet.Action>> Scopes { get; } = [];

    public IComponent CreateInstance(Type componentType)
    {
      ArgumentNullException.ThrowIfNull(componentType);
      IServiceProvider services = Services ?? throw new InvalidOperationException("Component services are not set.");
      IComponent component = (IComponent)ActivatorUtilities.CreateInstance(services, componentType);
      if (component is FormPrefillScope<RoleState.CreateRoleActionSet.Action> scope)
      {
        Scopes.Add(scope);
      }

      return component;
    }
  }

  private sealed class ScriptedCreateRoleApi(bool succeed, Guid roleId) : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest request,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = request;
      _ = cancellationToken;
      if (!succeed)
      {
        SharedProblemDetails problem = new()
        {
          Status = 400,
          Title = "Create failed"
        };
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(problem);
      }

      CreateRole.Response created = new(roleId);
      if (created is TResponse response)
      {
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response);
      }

      SharedProblemDetails missing = new()
      {
        Status = 500,
        Title = "No scripted response for " + typeof(TResponse).Name + "."
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(missing);
    }
  }
}
