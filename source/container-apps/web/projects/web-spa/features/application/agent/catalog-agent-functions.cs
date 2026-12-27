#region Purpose
// Turns selected catalog tools into AIFunction instances the chat client can invoke.
#endregion

#region Design
// Mutating tools are ApprovalRequiredAIFunction. That type records the requirement; it does not
// enforce it. FunctionInvokingChatClient turns the call into a tool-approval request and waits
// for a matching response before InvokeCoreAsync runs. The function reads IStore,
// AuthenticationStateProvider, IAuthorizationService, NavigationManager, and IActionCatalog from
// the arguments' service provider, which the invoking client sets from the circuit scope.
// The route is PageAgentRoute when the shell has observed one, so a NavigationManager left at
// the base URI does not describe the site root while the page on screen is /Feedback.
// Selection happened when the panel built the functions; by invocation the person may have navigated, signed
// out, or lost a permission while the approval waited. InvokeCoreAsync therefore re-selects for
// the current principal and route and returns a failed result (not an exception, so the model
// sees why) when the tool is no longer offered. A global palette tool is still offered after
// navigation. A page-only tool is not. A page-bound palette tool offered off its page returns
// AgentNavigate.Offer and does not Execute. site_map and navigate are checked by name and call
// AgentSiteMap.InvokeAsync and AgentNavigate.InvokeAsync; navigate is wrapped for approval in Ask
// before editing like any edit (task 300). A catalog tool executes the re-selected entry.
// A Prefill tool does not bind that entry: it validates the draft and executes the suggestion action.
// The wrapper is chosen at Create from the edit mode then; each function remembers whether it was
// wrapped. If the re-selected tool now requires approval (the person switched back to Ask before
// editing mid-run) and this function was built unwrapped, it refuses with ApprovalRequiredError
// instead of running without a prompt. A wrapped function in Automatic mode still runs: the
// prompt it already showed is stricter than the mode.
// A function built as an off-page offer (Wrapped false, OffPageRoute set) can be invoked again
// after this same turn navigates onto its page. Re-selection then has no OffPageRoute and, in
// Ask before editing, RequiresApproval. That is not an edit-mode change: ArrivalNeedsApprovalError
// tells the model to finish the turn without calling the tool or navigate again. The idle rebuild
// wraps the tool, so the next turn can ask. In Automatically edit the re-selected tool does not
// require approval, so this same unwrapped function runs the prefill.
// Create always appends page_context with the same name, description, and empty schema WebMCP
// publishes, and it is never approval-wrapped. page_context walks the page body when it is
// called, like the WebMCP dispatcher, so its text matches the page on screen. The conversation credential is checked after the
// approval wrapper has already run, and before Execute. A null credential is allowed.
// The model never calls an HTTP endpoint itself. Store handlers keep [EndpointAuthorize].
// An outcome that holds a picture (IAgentImageOutcome, task 303-001) is returned without it; the
// picture rides on the call result's Image, which RelayChatClient sends as image content.
// The function's Name is CatalogAgentTool.WireName (task 614), so strict providers accept it and
// FunctionInvokingChatClient matches the model's call to it without a reverse map. Lookup,
// results and diagnostics keep the dotted catalog name. page_context lists the wire names.
// AskDiagnostics records a Development-only start and outcome for each InvokeCoreAsync return.
// A throw after the start writes tool-outcome with the exception type name and is rethrown.
// The line names the tool, route, and flags. It never includes draft JSON, destination lists, or
// the raw error text. The not-available sentence is WebMcpDispatcher.UnavailableError.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed class CatalogAgentFunctions : IDisposable
{
  public const string ApprovalRequiredError =
    "This action now needs approval. The edit mode changed to Ask before editing; ask again.";

  public const string ArrivalNeedsApprovalError =
    "You are on the page now. This action needs approval, and approval is available on the next turn. Tell the person you arrived and stop. Do not call this tool or navigate again in this turn.";

  private readonly List<JsonDocument> Documents;

  private CatalogAgentFunctions(IReadOnlyList<AITool> tools, List<JsonDocument> documents)
  {
    Tools = tools;
    Documents = documents;
  }

  public IReadOnlyList<AITool> Tools { get; }

  public static CatalogAgentFunctions Create(IReadOnlyList<CatalogAgentTool> tools)
  {
    ArgumentNullException.ThrowIfNull(tools);
    List<AITool> functions = [];
    List<JsonDocument> documents = [];
    foreach (CatalogAgentTool catalogAgentTool in tools)
    {
      var jsonDocument = JsonDocument.Parse(string.IsNullOrWhiteSpace(catalogAgentTool.InputSchema) ? "{}" : catalogAgentTool.InputSchema);
      documents.Add(jsonDocument);
      CatalogAgentFunction catalogAgentFunction = new(catalogAgentTool, jsonDocument, wrapped: catalogAgentTool.RequiresApproval);
      functions.Add(catalogAgentTool.RequiresApproval ? new ApprovalRequiredAIFunction(catalogAgentFunction) : catalogAgentFunction);
    }

    var pageContextSchemaJsonDocument = JsonDocument.Parse(PageAgentContext.EmptyInputSchema);
    documents.Add(pageContextSchemaJsonDocument);
    functions.Add(new PageContextFunction(pageContextSchemaJsonDocument));
    return new CatalogAgentFunctions(functions, documents);
  }

  public void Dispose()
  {
    foreach (JsonDocument jsonDocument in Documents)
    {
      jsonDocument.Dispose();
    }

    Documents.Clear();
  }

  private sealed class CatalogAgentFunction : AIFunction
  {
    private readonly CatalogAgentTool CatalogAgentTool;
    private readonly JsonDocument SchemaJsonDocument;
    private readonly bool Wrapped;

    public CatalogAgentFunction(CatalogAgentTool catalogAgentTool, JsonDocument schemaJsonDocument, bool wrapped)
    {
      CatalogAgentTool = catalogAgentTool;
      SchemaJsonDocument = schemaJsonDocument;
      Wrapped = wrapped;
    }

    public override string Name => CatalogAgentTool.WireName;

    public override string Description => CatalogAgentTool.Description;

    public override JsonElement JsonSchema => SchemaJsonDocument.RootElement;

    protected override async ValueTask<object?> InvokeCoreAsync
    (
      AIFunctionArguments arguments,
      CancellationToken cancellationToken
    )
    {
      IServiceProvider serviceProvider = arguments.Services
        ?? throw new InvalidOperationException($"Tool '{CatalogAgentTool.Name}' needs a service provider on the function arguments.");
      IStore store = serviceProvider.GetRequiredService<IStore>();
      AuthenticationStateProvider authenticationStateProvider =
        serviceProvider.GetRequiredService<AuthenticationStateProvider>();
      IAuthorizationService authorizationService = serviceProvider.GetRequiredService<IAuthorizationService>();
      NavigationManager navigationManager = serviceProvider.GetRequiredService<NavigationManager>();
      IActionCatalog actionCatalog = serviceProvider.GetRequiredService<IActionCatalog>();
      AgentCallOutcome agentCallOutcome = serviceProvider.GetRequiredService<AgentCallOutcome>();
      string route = PageAgentRoute.Current(serviceProvider, navigationManager);
      AskDiagnostics askDiagnostics = serviceProvider.GetService<AskDiagnostics>() ?? AskDiagnostics.DisabledAskDiagnostics;
      askDiagnostics.ToolStart(CatalogAgentTool.Name, route, Wrapped);
      CatalogAgentTool? currentCatalogAgentTool = null;
      try
      {

#pragma warning disable BL0013
        AuthenticationState authenticationState = await authenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013
        currentCatalogAgentTool = await CatalogAgentToolSet.FindOfferedAsync
        (
          authenticationState.User,
          authorizationService,
          actionCatalog.Entries,
          PageAgentRoute.Current(serviceProvider, navigationManager),
          CatalogAgentTool.Name,
          store.GetState<AgentSurfaceState>().AgentEditMode,
          cancellationToken
        );
        if (currentCatalogAgentTool is null)
        {
          return Trace(askDiagnostics, route, currentCatalogAgentTool: null, new CatalogAgentCallResult(CatalogAgentTool.Name, Completed: false, WebMcpDispatcher.UnavailableError));
        }

        if (string.Equals(currentCatalogAgentTool.Name, AgentSiteMap.ToolName, StringComparison.Ordinal))
        {
          return Trace(
            askDiagnostics,
            route,
            currentCatalogAgentTool,
            await AgentSiteMap.InvokeAsync
            (
              authenticationState.User,
              authorizationService,
              store,
              PageAgentRoute.Current(serviceProvider, navigationManager),
              cancellationToken
            ));
        }

        if (string.Equals(currentCatalogAgentTool.Name, AgentNavigate.ToolName, StringComparison.Ordinal))
        {
          CatalogAgentCallResult? navigateApprovalCatalogAgentCallResult = RefuseIfApprovalMissing(currentCatalogAgentTool);
          if (navigateApprovalCatalogAgentCallResult is not null)
          {
            return Trace(askDiagnostics, route, currentCatalogAgentTool, navigateApprovalCatalogAgentCallResult);
          }

          return Trace(
            askDiagnostics,
            route,
            currentCatalogAgentTool,
            await AgentNavigate.InvokeAsync
            (
              authenticationState.User,
              authorizationService,
              store,
              PageAgentRoute.Current(serviceProvider, navigationManager),
              arguments,
              cancellationToken
            ));
        }

        if (currentCatalogAgentTool.OffPageRoute is not null)
        {
          if (currentCatalogAgentTool.ActionCatalogEntry is null)
          {
            return Trace(askDiagnostics, route, currentCatalogAgentTool, new CatalogAgentCallResult(CatalogAgentTool.Name, Completed: false, WebMcpDispatcher.UnavailableError));
          }

          string? offerDenial = AgentConversationAuthority.Denial(
            store.GetState<AgentSurfaceState>().AgentConversationCredential,
            authenticationState.User,
            currentCatalogAgentTool.ActionCatalogEntry.Permissions);
          if (offerDenial is not null)
          {
            return Trace(askDiagnostics, route, currentCatalogAgentTool, new CatalogAgentCallResult(CatalogAgentTool.Name, Completed: false, offerDenial));
          }

          return Trace(askDiagnostics, route, currentCatalogAgentTool, AgentNavigate.OfferFor(currentCatalogAgentTool.ActionCatalogEntry, currentCatalogAgentTool.OffPageRoute));
        }

        if (currentCatalogAgentTool.ActionCatalogEntry is null)
        {
          return Trace(askDiagnostics, route, currentCatalogAgentTool, new CatalogAgentCallResult(CatalogAgentTool.Name, Completed: false, WebMcpDispatcher.UnavailableError));
        }

        if (currentCatalogAgentTool.Prefill)
        {
          CatalogAgentCallResult? prefillApprovalCatalogAgentCallResult = RefuseIfApprovalMissing(currentCatalogAgentTool);
          if (prefillApprovalCatalogAgentCallResult is not null)
          {
            return Trace(askDiagnostics, route, currentCatalogAgentTool, prefillApprovalCatalogAgentCallResult);
          }

          string? prefillDenial = AgentConversationAuthority.Denial(
            store.GetState<AgentSurfaceState>().AgentConversationCredential,
            authenticationState.User,
            currentCatalogAgentTool.ActionCatalogEntry.Permissions);
          if (prefillDenial is not null)
          {
            return Trace(askDiagnostics, route, currentCatalogAgentTool, new CatalogAgentCallResult(CatalogAgentTool.Name, Completed: false, prefillDenial));
          }

          Type? detailsType = FormPrefill.DetailsType(currentCatalogAgentTool.ActionCatalogEntry.ActionType);
          if (detailsType is null)
          {
            return Trace(askDiagnostics, route, currentCatalogAgentTool, new CatalogAgentCallResult(CatalogAgentTool.Name, Completed: false, WebMcpDispatcher.UnavailableError));
          }

          if (!FormPrefill.TryNormalize(detailsType, arguments, out string suggestionJson, out string? error, out IReadOnlyList<string> fields))
          {
            return Trace(askDiagnostics, route, currentCatalogAgentTool, new FormPrefill.Result(Drafted: false, error, fields));
          }

          return Trace(
            askDiagnostics,
            route,
            currentCatalogAgentTool,
            await FormPrefill.DispatchAsync(
              actionCatalog,
              store,
              currentCatalogAgentTool.ActionCatalogEntry,
              suggestionJson,
              fields,
              cancellationToken));
        }

        CatalogAgentCallResult? approvalCatalogAgentCallResult = RefuseIfApprovalMissing(currentCatalogAgentTool);
        if (approvalCatalogAgentCallResult is not null)
        {
          return Trace(askDiagnostics, route, currentCatalogAgentTool, approvalCatalogAgentCallResult);
        }

        object?[] bound = CatalogAgentArguments.Bind(currentCatalogAgentTool.ActionCatalogEntry, arguments);
        string? denial = AgentConversationAuthority.Denial(
          store.GetState<AgentSurfaceState>().AgentConversationCredential,
          authenticationState.User,
          currentCatalogAgentTool.ActionCatalogEntry.Permissions);
        if (denial is not null)
        {
          return Trace(askDiagnostics, route, currentCatalogAgentTool, new CatalogAgentCallResult(CatalogAgentTool.Name, Completed: false, denial));
        }

        object? payload = await agentCallOutcome.CaptureAsync(
          async () => await currentCatalogAgentTool.ActionCatalogEntry.Execute(store, bound, cancellationToken));
        return payload is IAgentImageOutcome agentImageOutcome
          ? Trace(askDiagnostics, route, currentCatalogAgentTool, new CatalogAgentCallResult(CatalogAgentTool.Name, Completed: true, Error: null, agentImageOutcome.WithoutImage(), agentImageOutcome.ToImage()))
          : Trace(askDiagnostics, route, currentCatalogAgentTool, new CatalogAgentCallResult(CatalogAgentTool.Name, Completed: true, Error: null, payload));
      }
      catch (Exception exception)
      {
        askDiagnostics.ToolOutcome(
          CatalogAgentTool.Name,
          route,
          Wrapped,
          currentFound: currentCatalogAgentTool is not null,
          requiresApproval: currentCatalogAgentTool?.RequiresApproval ?? false,
          offPageRoute: currentCatalogAgentTool?.OffPageRoute,
          prefill: currentCatalogAgentTool?.Prefill ?? false,
          completed: false,
          error: exception.GetType().Name,
          fieldNames: null);
        throw;
      }
    }

    private object? Trace(AskDiagnostics askDiagnostics, string route, CatalogAgentTool? currentCatalogAgentTool, object? result)
    {
      bool completed;
      string? error;
      IReadOnlyList<string>? fields = null;
      string? offPageRoute = currentCatalogAgentTool?.OffPageRoute;
      bool prefill = currentCatalogAgentTool?.Prefill ?? false;
      switch (result)
      {
        case CatalogAgentCallResult catalogAgentCallResult:
          completed = catalogAgentCallResult.Completed;
          error = catalogAgentCallResult.Error;
          break;
        case FormPrefill.Result draftResult:
          completed = draftResult.Drafted;
          error = draftResult.Error;
          fields = draftResult.Fields;
          prefill = true;
          break;
        case AgentNavigate.Offer offer:
          completed = offer.Executed;
          error = null;
          offPageRoute = offer.NavigateTo;
          break;
        case AgentNavigate.Result navigatedResult:
          completed = navigatedResult.Navigated;
          error = navigatedResult.Error;
          break;
        case AgentSiteMap.Result mapResult:
          completed = mapResult.Error is null;
          error = mapResult.Error;
          break;
        default:
          completed = false;
          error = "Failed";
          break;
      }

      askDiagnostics.ToolOutcome(
        CatalogAgentTool.Name,
        route,
        Wrapped,
        currentFound: currentCatalogAgentTool is not null,
        requiresApproval: currentCatalogAgentTool?.RequiresApproval ?? false,
        offPageRoute,
        prefill,
        completed,
        error,
        fields);
      return result;
    }

    private CatalogAgentCallResult? RefuseIfApprovalMissing(CatalogAgentTool currentCatalogAgentTool)
    {
      if (!currentCatalogAgentTool.RequiresApproval || Wrapped)
      {
        return null;
      }

      string error = CatalogAgentTool.OffPageRoute is not null && currentCatalogAgentTool.OffPageRoute is null
        ? ArrivalNeedsApprovalError
        : ApprovalRequiredError;
      return new CatalogAgentCallResult(CatalogAgentTool.Name, Completed: false, error);
    }
  }

  private sealed class PageContextFunction : AIFunction
  {
    private readonly JsonDocument SchemaJsonDocument;

    public PageContextFunction(JsonDocument schemaJsonDocument)
    {
      SchemaJsonDocument = schemaJsonDocument;
    }

    public override string Name => PageAgentContext.ToolName;

    public override string Description => PageAgentContext.ToolDescription;

    public override JsonElement JsonSchema => SchemaJsonDocument.RootElement;

    protected override async ValueTask<object?> InvokeCoreAsync
    (
      AIFunctionArguments arguments,
      CancellationToken cancellationToken
    )
    {
      IServiceProvider serviceProvider = arguments.Services
        ?? throw new InvalidOperationException("Tool 'page_context' needs a service provider on the function arguments.");
      IStore store = serviceProvider.GetRequiredService<IStore>();
      AuthenticationStateProvider authenticationStateProvider =
        serviceProvider.GetRequiredService<AuthenticationStateProvider>();
      IAuthorizationService authorizationService = serviceProvider.GetRequiredService<IAuthorizationService>();
      NavigationManager navigationManager = serviceProvider.GetRequiredService<NavigationManager>();
      IActionCatalog actionCatalog = serviceProvider.GetRequiredService<IActionCatalog>();
#pragma warning disable BL0013
      AuthenticationState authenticationState = await authenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013
      string? denial = AgentConversationAuthority.Denial(
        store.GetState<AgentSurfaceState>().AgentConversationCredential,
        authenticationState.User,
        []);
      if (denial is not null)
      {
        return new CatalogAgentCallResult(PageAgentContext.ToolName, Completed: false, denial);
      }

      string path = PageAgentRoute.Current(serviceProvider, navigationManager);
      IReadOnlyList<CatalogAgentTool> selected = await CatalogAgentToolSet.SelectAsync
      (
        authenticationState.User,
        authorizationService,
        actionCatalog.Entries,
        path,
        store.GetState<AgentSurfaceState>().AgentEditMode,
        cancellationToken
      );
      List<string> names = [];
      foreach (CatalogAgentTool catalogAgentTool in selected)
      {
        names.Add(catalogAgentTool.WireName);
      }

      names.Add(PageAgentContext.ToolName);
      string? surface = await PageSurfaceJsModule.TrySummarizeAsync(serviceProvider.GetService<IJSRuntime>(), cancellationToken);
      return PageAgentContext.Describe(store, path, names, surface, PageAgentContext.DocumentCap);
    }
  }

  private sealed record CatalogAgentCallResult(
    string Action,
    bool Completed,
    string? Error,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] object? Result = null,
    [property: JsonIgnore] DataContent? ImageDataContent = null) : IToolResultImage;
}
