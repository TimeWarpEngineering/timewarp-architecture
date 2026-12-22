#region Purpose
// Wiring proofs for ask-diag lines from the real tool, form scope, and Ask panel.
#endregion

#region Design
// These proofs call CatalogAgentFunction, FormPrefillScope, and AgentAsk.OnAfterRenderAsync
// on an in-proc host with a recording IJSRuntime. Each breadcrumb is printed as "ASK-DIAG "
// plus the line, with no typed values. Clear is synchronous, so the already-handled proof
// puts the same draft id back and renders again. A counting model shows a disabled host
// does not take the dirty snapshot the report helper would. This file is a project test,
// not a standalone runfile: the integration project compiles it, and CI runs that project.
#endregion

namespace AskDiagnostics_;

internal partial class AskDiagnostics_Should_
{
  public static async Task Invoke_Writes_Tool_Lines_Without_Typed_Values()
  {
    using DiagnosticHost diagnosticHost = new(development: true);
    using IServiceScope serviceScope = diagnosticHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    using SelectedTool selectedTool = await SelectToolAsync(serviceProvider, "/Admin/Roles/New", "Prefill_Role_CreateRole")
      .ConfigureAwait(false);
    object? drafted = await selectedTool.AIFunction.InvokeAsync(Arguments(
      serviceProvider,
      new Dictionary<string, object?>
      {
        ["name"] = Person,
        ["description"] = Secret,
      })).ConfigureAwait(false);
    drafted.ShouldNotBeNull().ToString()!.ShouldContain("Drafted = True");
    List<string> lines = await LinesAsync(serviceProvider).ConfigureAwait(false);
    WriteLines(lines);
    string joined = string.Join('\n', lines);
    joined.ShouldContain("event=tool-start");
    joined.ShouldContain("toolName=Prefill.Role.CreateRole");
    joined.ShouldNotContain("Prefill_Role_CreateRole");
    joined.ShouldContain("event=tool-outcome");
    joined.ShouldContain("prefill=true");
    joined.ShouldContain("completed=true");
    joined.ShouldContain("fieldNames=name|description");
    joined.ShouldContain("error=-");
    AssertNoSecrets(joined);
  }

  public static async Task Thrown_Tool_Writes_The_Exception_Type_And_Rethrows()
  {
    using DiagnosticHost diagnosticHost = new(development: true);
    using IServiceScope serviceScope = diagnosticHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    using SelectedTool selectedTool = await SelectToolAsync(serviceProvider, "/Counter", "Counter_IncrementCounter")
      .ConfigureAwait(false);
    Exception? thrownException = null;
    try
    {
      await selectedTool.AIFunction.InvokeAsync(Arguments(serviceProvider, [])).ConfigureAwait(false);
    }
    catch (ArgumentException argumentException)
    {
      thrownException = argumentException;
    }

    thrownException.ShouldNotBeNull();
    List<string> lines = await LinesAsync(serviceProvider).ConfigureAwait(false);
    WriteLines(lines);
    string joined = string.Join('\n', lines);
    joined.ShouldContain("event=tool-start");
    joined.ShouldContain("toolName=Counter.IncrementCounter");
    joined.ShouldContain("event=tool-outcome");
    joined.ShouldContain("completed=false");
    joined.ShouldContain("error=ArgumentException");
    (thrownException is ArgumentException || thrownException.InnerException is ArgumentException).ShouldBeTrue(thrownException.ToString());
  }

  public static async Task Prefill_Scope_Reports_Seen_Applied_And_Already_Handled()
  {
    const string draft = """{"name":"Ada Lovelace","description":"super-secret-token-value"}""";
    using DiagnosticHost diagnosticHost = new(development: true);
    using IServiceScope serviceScope = diagnosticHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    string form = FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));
    RoleDraft modelRoleDraft = new();
    ComponentBase? prefillComponentBase = null;
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    HtmlRootComponent htmlRootComponent = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
      interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(ScopeHost),
        ParameterView.FromDictionary(new Dictionary<string, object?>
        {
          [nameof(ScopeHost.Model)] = modelRoleDraft,
          [nameof(ScopeHost.Capture)] = (Action<ComponentBase>)(componentBase => prefillComponentBase = componentBase),
        }))).ConfigureAwait(false);
    await htmlRootComponent.QuiescenceTask.ConfigureAwait(false);
    prefillComponentBase.ShouldNotBeNull();
    await serviceProvider.GetRequiredService<ISender<ClientPipeline>>()
      .Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(form, draft))
      .ConfigureAwait(false);
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(prefillComponentBase).ConfigureAwait(false);
    List<string> lines = await LinesAsync(serviceProvider).ConfigureAwait(false);
    WriteLines(lines);
    string joined = string.Join('\n', lines);
    joined.ShouldContain("event=prefill-seen");
    joined.ShouldContain("alreadyHandled=false");
    joined.ShouldContain("event=prefill-outcome");
    joined.ShouldContain("outcome=applied");
    joined.ShouldContain("fieldNames=name|description");
    joined.ShouldContain("outcome=cleared");
    AssertNoSecrets(joined);
    modelRoleDraft.Name.ShouldBe(Person);
    serviceProvider.GetRequiredService<IStore>().GetState<FormSuggestionState>().For(form).ShouldBeNull();

    string draftId = DraftId(lines);
    FormSuggestionState formSuggestionState = serviceProvider.GetRequiredService<IStore>().GetState<FormSuggestionState>();
    MethodInfo putMethodInfo = typeof(FormSuggestionState).GetMethod("Put", BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException("FormSuggestionState.Put is missing.");
    putMethodInfo.Invoke(formSuggestionState, [form, new FormSuggestion(draft, draftId, Accepted: false)]);
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(prefillComponentBase).ConfigureAwait(false);
    List<string> again = await LinesAsync(serviceProvider).ConfigureAwait(false);
    WriteLines(again);
    string second = string.Join('\n', again);
    second.ShouldContain("alreadyHandled=true");
    AssertNoSecrets(second);
    Count(again, "outcome=applied").ShouldBe(1);
    modelRoleDraft.Name.ShouldBe(Person);
  }

  public static async Task Report_Helpers_Skip_The_Snapshot_When_Diagnostics_Are_Off()
  {
    CountingModel disabledCountingModel = new();
    int disabledReads = await SnapshotReadsAsync(development: false, disabledCountingModel).ConfigureAwait(false);
    CountingModel enabledCountingModel = new();
    int enabledReads = await SnapshotReadsAsync(development: true, enabledCountingModel).ConfigureAwait(false);
    disabledReads.ShouldBeGreaterThan(0);
    enabledReads.ShouldBeGreaterThan(disabledReads);
  }

  public static async Task Agent_Ask_Reports_A_Deferred_Build()
  {
    using DiagnosticHost diagnosticHost = new(development: true);
    using IServiceScope serviceScope = diagnosticHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    AgentAsk? agentAsk = null;
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    HtmlRootComponent htmlRootComponent = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
      interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(AskHost),
        ParameterView.FromDictionary(new Dictionary<string, object?>
        {
          [nameof(AskHost.Capture)] = (Action<AgentAsk>)(componentAgentAsk => agentAsk = componentAgentAsk),
        }))).ConfigureAwait(false);
    await htmlRootComponent.QuiescenceTask.ConfigureAwait(false);
    agentAsk.ShouldNotBeNull();
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(agentAsk).ConfigureAwait(false);
    List<string> lines = await LinesAsync(serviceProvider).ConfigureAwait(false);
    WriteLines(lines);
    string joined = string.Join('\n', lines);
    joined.ShouldContain("event=agent-deferred");
    joined.ShouldContain("reason=Readiness");
    AssertNoSecrets(joined);
  }

  private sealed class RecordingRuntime : IJSRuntime
  {
    public List<JsCall> Calls { get; } = [];

    public Exception? FailureException { get; set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
      Calls.Add(new JsCall(identifier, args ?? []));
      if (FailureException is not null)
      {
        return ValueTask.FromException<TValue>(FailureException);
      }

      if (string.Equals(identifier, "import", StringComparison.Ordinal)
        && typeof(TValue).IsAssignableFrom(typeof(NoopModule)))
      {
        return ValueTask.FromResult((TValue)(object)new NoopModule());
      }

      return ValueTask.FromResult<TValue>(default!);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      _ = cancellationToken;
      Calls.Add(new JsCall(identifier, args ?? []));
      if (FailureException is not null)
      {
        return ValueTask.FromException<TValue>(FailureException);
      }

      if (string.Equals(identifier, "import", StringComparison.Ordinal)
        && typeof(TValue).IsAssignableFrom(typeof(NoopModule)))
      {
        return ValueTask.FromResult((TValue)(object)new NoopModule());
      }

      return ValueTask.FromResult<TValue>(default!);
    }
  }

  private sealed class NoopModule : IJSObjectReference
  {
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
      _ = identifier;
      _ = args;
      return ValueTask.FromResult(default(TValue)!);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      _ = identifier;
      _ = cancellationToken;
      _ = args;
      return ValueTask.FromResult(default(TValue)!);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
  }

  private sealed record JsCall(string Identifier, object?[] Arguments);

  private static async Task<SelectedTool> SelectToolAsync(IServiceProvider serviceProvider, string path, string toolName)
  {
    serviceProvider.GetRequiredService<NavigationManager>().NavigateTo(path);
    await serviceProvider.GetRequiredService<ISender<ClientPipeline>>()
      .Send(new AgentSurfaceState.SetEditModeActionSet.Action(AgentEditMode.AutomaticallyEdit))
      .ConfigureAwait(false);
    AuthenticationState authenticationState = await serviceProvider.GetRequiredService<AuthenticationStateProvider>()
      .GetAuthenticationStateAsync()
      .ConfigureAwait(false);
    IReadOnlyList<CatalogAgentTool> selected = await CatalogAgentToolSet.SelectAsync
    (
      authenticationState.User,
      serviceProvider.GetRequiredService<IAuthorizationService>(),
      serviceProvider.GetRequiredService<IActionCatalog>().Entries,
      PageAgentScope.FromNavigation(serviceProvider.GetRequiredService<NavigationManager>()),
      AgentEditMode.AutomaticallyEdit,
      CancellationToken.None
    ).ConfigureAwait(false);
    CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create(selected);
    AITool? foundAITool = null;
    foreach (AITool aiTool in catalogAgentFunctions.Tools)
    {
      if (aiTool.Name == toolName)
      {
        foundAITool = aiTool;
        break;
      }
    }

    if (foundAITool is null)
    {
      catalogAgentFunctions.Dispose();
      throw new InvalidOperationException("Tool was not offered: " + toolName);
    }

    return new SelectedTool(catalogAgentFunctions, foundAITool.ShouldBeAssignableTo<AIFunction>());
  }

  private static AIFunctionArguments Arguments(IServiceProvider serviceProvider, Dictionary<string, object?> values) =>
    new(values) { Services = serviceProvider };

  private static async Task<List<string>> LinesAsync(IServiceProvider serviceProvider)
  {
    AskDiagnostics askDiagnostics = serviceProvider.GetRequiredService<AskDiagnostics>();
    await askDiagnostics.FlushAsync().ConfigureAwait(false);
    List<string> lines = [];
    RecordingRuntime recordingRuntime = (RecordingRuntime)serviceProvider.GetRequiredService<IJSRuntime>();
    foreach (JsCall jsCall in recordingRuntime.Calls)
    {
      if (jsCall.Identifier == AskDiagnostics.HookName
        && jsCall.Arguments.Length == 2
        && jsCall.Arguments[1] is string message)
      {
        lines.Add(message);
      }
    }

    return lines;
  }

  private static void WriteLines(IReadOnlyList<string> lines)
  {
    foreach (string line in lines)
    {
      Console.WriteLine("ASK-DIAG " + line);
    }
  }

  private static string DraftId(IReadOnlyList<string> lines)
  {
    foreach (string line in lines)
    {
      const string marker = "draftId=";
      int start = line.IndexOf(marker, StringComparison.Ordinal);
      if (start < 0)
      {
        continue;
      }

      int from = start + marker.Length;
      int end = line.IndexOf(' ', from, StringComparison.Ordinal);
      return end < 0 ? line[from..] : line[from..end];
    }

    throw new InvalidOperationException("No draftId on an ask-diag line.");
  }

  private static int Count(IReadOnlyList<string> lines, string token)
  {
    int count = 0;
    foreach (string line in lines)
    {
      if (line.Contains(token, StringComparison.Ordinal))
      {
        count++;
      }
    }

    return count;
  }

  private static async Task<int> SnapshotReadsAsync(bool development, CountingModel countingModel)
  {
    using DiagnosticHost diagnosticHost = new(development);
    using IServiceScope serviceScope = diagnosticHost.CreateScope();
    IServiceProvider serviceProvider = serviceScope.ServiceProvider;
    string form = FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));
    await serviceProvider.GetRequiredService<ISender<ClientPipeline>>()
      .Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(form, """{"name":"kept"}"""))
      .ConfigureAwait(false);
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    HtmlRootComponent htmlRootComponent = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
      interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(ScopeHost),
        ParameterView.FromDictionary(new Dictionary<string, object?>
        {
          [nameof(ScopeHost.Model)] = countingModel,
        }))).ConfigureAwait(false);
    await htmlRootComponent.QuiescenceTask.ConfigureAwait(false);
    return countingModel.Reads;
  }

  private sealed class DiagnosticHost : IDisposable
  {
    private readonly ServiceProvider ServiceProvider;

    public RecordingRuntime RecordingRuntime { get; } = new();

    public DiagnosticHost(bool development)
    {
      ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity(
        [
          new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
          .. PermissionIds.All.Select(static permission => new Claim(PermissionIds.ClaimType, permission)),
        ],
        authenticationType: "test"));
      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
      serviceCollection.AddFluentUIComponents();
      serviceCollection.AddWebSpaGeneratedMediator();
      serviceCollection.AddTimeWarpState(timeWarpStateOptions =>
      {
        timeWarpStateOptions.Assemblies =
        [
          typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
          typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly,
        ];
      });
      serviceCollection.AddTimeWarpStateBlazor();
      serviceCollection.AddActionCatalog(typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly);
      serviceCollection.AddTimeWarpStatePersistence();
      serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new FixedAuthenticationStateProvider(userClaimsPrincipal));
      serviceCollection.AddScoped<IJSRuntime>(_ => RecordingRuntime);
      serviceCollection.AddScoped(_ => new AskDiagnostics(development, RecordingRuntime));
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();
      serviceCollection.AddScoped<PageAgentRoute>();
      serviceCollection.AddScoped<AgentCallOutcome>();
      serviceCollection.AddScoped<AskConversationThreads>();
      serviceCollection.AddScoped<AskAgentSession>();
      ServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public IServiceScope CreateScope() => ServiceProvider.CreateScope();

    public void Dispose() => ServiceProvider.Dispose();
  }

  private sealed class FixedAuthenticationStateProvider(ClaimsPrincipal userClaimsPrincipal) : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(userClaimsPrincipal));
  }

  private sealed record SelectedTool(CatalogAgentFunctions CatalogAgentFunctions, AIFunction AIFunction) : IDisposable
  {
    public void Dispose() => CatalogAgentFunctions.Dispose();
  }

  private sealed class RoleDraft
  {
    public string? Name { get; set; }

    public string? Description { get; set; }
  }

  private sealed class CountingModel
  {
    public int Reads { get; private set; }

    public string Name
    {
      get
      {
        Reads++;
        return "kept";
      }
    }
  }

  private sealed class ScopeHost : ComponentBase
  {
    [Parameter] public object? Model { get; set; }

    [Parameter] public Action<ComponentBase>? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent(0, typeof(FormPrefillScope<RoleState.CreateRoleActionSet.Action>));
      builder.AddAttribute(1, "Model", Model);
      builder.AddAttribute(2, "Noun", "role");
      builder.AddAttribute(3, "Ready", true);
      builder.AddComponentReferenceCapture(4, instance => Capture?.Invoke((ComponentBase)instance));
      builder.CloseComponent();
    }
  }

  private sealed class AskHost : ComponentBase
  {
    [Parameter] public Action<AgentAsk>? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<AgentAsk>(0);
      builder.AddComponentReferenceCapture(1, instance => Capture?.Invoke((AgentAsk)instance));
      builder.CloseComponent();
    }
  }
}
