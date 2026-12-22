#region Purpose
// RoleForm (New Role) applies a Prefill.Role.CreateRole draft through the shared FormPrefillScope.
#endregion

#region Design
// The point is that a form other than Profile opts in by rendering FormPrefillScope
// alone: RoleForm has no apply, dirty, or badge code of its own. RoleForm loads nothing, so the
// test renders it on the shared InteractiveHtmlRenderer with no scripted API. StaticHtmlRenderer
// never runs OnAfterRenderAsync, so the test runs it on each FormPrefillScope, which a recording
// IComponentActivator keeps as the renderer creates components. The draft goes into
// FormSuggestionState under CreateRole's key, as the Prefill tool stores it. A scripted
// IConfirmationService records the replace question. The command is private, so the test reads
// it by name.
#endregion

namespace RoleFormPrefill_;

[TestTag("Unit")]
internal class RoleForm_Should_
{
  private const string Draft = """{"name":"Auditor"}""";

  private static readonly string Form = FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RoleForm_Should_>();

  public static async Task Apply_A_Draft_With_The_Agent_Badge()
  {
    using RoleSpa roleSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);

    FormView formView = await RenderAsync(roleSpa, spaTestScope, roleForm =>
    {
      ArgumentNullException.ThrowIfNull(roleForm);
      return Task.CompletedTask;
    });

    formView.Name.ShouldBe("Auditor");
    formView.Description.ShouldBeNull();
    formView.Confirmations.ShouldBe(0);
    formView.Html.ShouldContain("data-qa=\"AgentFilled\"");
    spaTestScope.Store.GetState<FormSuggestionState>().For(Form).ShouldBeNull();
  }

  public static async Task Ask_Before_Replacing_Typed_Values()
  {
    using RoleSpa roleSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(roleSpa);
    roleSpa.RecordingConfirmation.Answer = false;

    FormView formView = await RenderAsync(roleSpa, spaTestScope, roleForm =>
    {
      CommandOf(roleForm).Name = "Typed";
      return Task.CompletedTask;
    });

    formView.Name.ShouldBe("Typed");
    formView.Confirmations.ShouldBe(1);
    formView.Message.ShouldBe(
      "An agent drafted new role values. Applying them replaces unsaved changes on this form.");
    formView.Html.ShouldNotContain("data-qa=\"AgentFilled\"");
    spaTestScope.Store.GetState<FormSuggestionState>().For(Form).ShouldBeNull();
  }

  private static async Task<FormView> RenderAsync(RoleSpa roleSpa, SpaTestScope spaTestScope, Func<RoleForm, Task> beforeDraft)
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    FormCapture formCapture = new();
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    HtmlRootComponent htmlRootComponent = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
      interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(FormHost),
        ParameterView.FromDictionary(new Dictionary<string, object?>
        {
          [nameof(FormHost.FormCapture)] = formCapture,
        })));

    await htmlRootComponent.QuiescenceTask;
    RoleForm roleForm = formCapture.RoleForm ?? throw new InvalidOperationException("RoleForm did not render.");
    await AfterRenderAsync(roleSpa);
    await beforeDraft(roleForm);
    await spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(Form, Draft));
    await AfterRenderAsync(roleSpa);

    roleForm.ReRender();
    string html = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString()));
    CreateRole.Command command = CommandOf(roleForm);
    return new FormView(html, command.Name, command.Description, roleSpa.RecordingConfirmation.Calls, roleSpa.RecordingConfirmation.Message);
  }

  private static async Task AfterRenderAsync(RoleSpa roleSpa)
  {
    foreach (ComponentBase prefillScopeComponentBase in roleSpa.ScopeRecordingActivator.Scopes.ToArray())
    {
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(prefillScopeComponentBase);
    }
  }

  private static CreateRole.Command CommandOf(RoleForm roleForm)
  {
    PropertyInfo propertyInfo = typeof(RoleForm).GetProperty("Command", BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException("Command");
    return (CreateRole.Command?)propertyInfo.GetValue(roleForm) ?? throw new InvalidOperationException("Command");
  }

  private sealed record FormView(string Html, string? Name, string? Description, int Confirmations, string? Message);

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
    public RecordingConfirmation RecordingConfirmation { get; } = new();

    public ScopeRecordingActivator ScopeRecordingActivator { get; }

    public IServiceProvider ServiceProvider { get; }

    public RoleSpa()
    {
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "ada")], authenticationType: "test");
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity));
      serviceCollection.AddSingleton<IConfirmationService>(RecordingConfirmation);
      serviceCollection.AddSingleton<IComponentActivator>(providerServiceProvider => new ScopeRecordingActivator(providerServiceProvider));
      ServiceProvider = serviceCollection.BuildServiceProvider();
      ScopeRecordingActivator = (ScopeRecordingActivator)ServiceProvider.GetRequiredService<IComponentActivator>();
    }

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }

  private sealed class ScopeRecordingActivator(IServiceProvider serviceProvider) : IComponentActivator
  {
    public List<ComponentBase> Scopes { get; } = [];

    public IComponent CreateInstance(Type componentType)
    {
      ArgumentNullException.ThrowIfNull(componentType);
      var component = (IComponent)ActivatorUtilities.CreateInstance(serviceProvider, componentType);
      if (component is IAgentFilledFields and ComponentBase scopeComponentBase)
      {
        Scopes.Add(scopeComponentBase);
      }

      return component;
    }
  }

  private sealed class RecordingConfirmation : IConfirmationService
  {
    public bool Answer { get; set; } = true;

    public int Calls { get; private set; }

    public string? Message { get; private set; }

    public Task<bool> ConfirmAsync
    (
      string title,
      string message,
      string confirmLabel,
      string cancelLabel,
      CancellationToken cancellationToken
    )
    {
      cancellationToken.ThrowIfCancellationRequested();
      Calls++;
      Message = message;
      _ = title;
      _ = confirmLabel;
      _ = cancelLabel;
      return Task.FromResult(Answer);
    }
  }
}
