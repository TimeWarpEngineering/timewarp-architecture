#region Purpose
// Runs a WebMCP tool call through the same page, permission, approval, and store path as the ask UI.
#endregion

#region Design
// The browser agent is not trusted. InvokeTool selects the tools again for the current principal
// and route, so a stale registration cannot call an action the person can no longer run.
// page_context, site_map and navigate are not catalog actions. page_context walks the page body
// again (PageSurfaceJsModule) so the text matches the page on screen when the tool is called,
// returns the page facts, and does not ask for approval. site_map returns the menu's destinations
// for the principal and does not ask for approval. navigate takes the approval gate when the edit
// mode asks before editing (task 300); a missing or unknown url is refused before the prompt. It
// keeps waiting across navigation like any tool that is not page-bound, then rebuilds the
// destinations on the path now showing and calls RouteState.ChangeRoute. A page-bound palette
// tool invoked off its page returns the navigate offer and does not bind or execute. A page-only
// tool is refused off its page.
// The route is the shell's PageAgentRoute when one has been observed.
// Arguments are parsed and bound before anything is shown: a call that cannot bind returns
// {action, error} without a prompt, and the banner shows the canonical rendering of the bound
// values (CatalogAgentArguments.Render). Execute receives exactly that bound array.
// A Prefill tool validates the draft first, prompts only when it requires approval, and executes
// the suggestion action. It does not bind or save the submit action.
// Mutating tools take the single WebMcpApprovalGate slot. A second mutating call while one waits
// is refused with an error instead of replacing the call on screen. While a page-bound call waits,
// the dispatcher listens to LocationChanged and cancels that call, which also covers focused pages
// that do not host the banner. A tool that is not page-bound keeps waiting across navigation.
// After the wait it clears its banner (ResolveApproval with its own id is a no-op if already
// answered). A page-bound tool then refuses with PageChangedError if any navigation happened
// while waiting (even one that returns to the same path, such as a query-only change), and it
// re-selects on the path the call started on. The page-changed refusal is distinct from a person
// rejecting the prompt.
// A tool that is not page-bound is not refused only because the path changed; it re-selects on
// the path now showing. Only page-bound tools carry an OffPageRoute, so it cannot become an offer.
// Published names are wire aliases (task 614). InvokeTool resolves the incoming name once through
// CatalogToolName.Resolver over the whole catalog: an exact catalog name first, otherwise the one
// catalog name whose alias matches. Unknown or ambiguous names are refused before any prompt or
// execution. From then on the canonical name is the only name used: approval (PendingToolName),
// the prefill path, every FindOfferedAsync recheck, and the action field of every result.
// page_context lists the wire names actually offered.
// Result JSON uses the contract seam options. Execute failures are not mapped: handlers report
// their own outcomes on NotificationState.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[SideEffectService]
public sealed partial class WebMcpDispatcher
{
  public const string BusyError = "Another action is waiting for confirmation.";
  public const string UnavailableError = "The action is not available on this page.";
  public const string PageChangedError = "The page changed before the action ran.";

  private readonly IStore Store;
  private readonly IActionCatalog CatalogActionCatalog;
  private readonly IAuthorizationService AuthorizationService;
  private readonly AuthenticationStateProvider AuthenticationStateProvider;
  private readonly NavigationManager NavigationManager;
  private readonly PageAgentRoute PageAgentRoute;
  private readonly WebMcpApprovalGate WebMcpApprovalGate;
  private readonly AgentCallOutcome AgentCallOutcome;
  private readonly IJSRuntime JsRuntime;
  private CatalogToolName.Resolver? NameResolver;

  public WebMcpDispatcher
  (
    IStore store,
    IActionCatalog actionCatalog,
    IAuthorizationService authorizationService,
    AuthenticationStateProvider authenticationStateProvider,
    NavigationManager navigationManager,
    PageAgentRoute pageAgentRoute,
    WebMcpApprovalGate webMcpApprovalGate,
    AgentCallOutcome agentCallOutcome,
    IJSRuntime jsRuntime
  )
  {
    Store = store;
    CatalogActionCatalog = actionCatalog;
    AuthorizationService = authorizationService;
    AuthenticationStateProvider = authenticationStateProvider;
    NavigationManager = navigationManager;
    PageAgentRoute = pageAgentRoute;
    WebMcpApprovalGate = webMcpApprovalGate;
    AgentCallOutcome = agentCallOutcome;
    JsRuntime = jsRuntime;
  }

  [JSInvokable]
  public async Task<string> InvokeTool(string name, string? argumentsJson)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    string? canonicalName = CatalogToolNameResolver.Resolve(name);
    if (canonicalName is null)
    {
      return Error(name, UnavailableError);
    }

    name = canonicalName;
    string path = PageAgentRoute.PathOr(NavigationManager);
    if (string.Equals(name, PageAgentContext.ToolName, StringComparison.Ordinal))
    {
      string? pageDenial = await CredentialDenialAsync([]);
      if (pageDenial is not null)
      {
        return Error(name, pageDenial);
      }

      IReadOnlyList<string> offered = await OfferedNamesAsync(path);
      string? surface = await PageSurfaceJsModule.TrySummarizeAsync(JsRuntime, CancellationToken.None);
      return PageAgentContext.Describe(Store, path, offered, surface, PageAgentContext.DocumentCap);
    }

    if (string.Equals(name, AgentSiteMap.ToolName, StringComparison.Ordinal))
    {
      AuthenticationState authenticationState = await AuthenticationAsync();
      AgentSiteMap.Result mapResult = await AgentSiteMap.InvokeAsync
      (
        authenticationState.User,
        AuthorizationService,
        Store,
        path,
        CancellationToken.None
      );
      return Serialize(mapResult);
    }

    if (string.Equals(name, AgentNavigate.ToolName, StringComparison.Ordinal))
    {
      return await NavigateAsync(path, argumentsJson);
    }

    CatalogAgentTool? catalogAgentTool = await FindOfferedAsync(path, name);
    if (catalogAgentTool is null)
    {
      return Error(name, UnavailableError);
    }

    if (catalogAgentTool.OffPageRoute is not null)
    {
      if (catalogAgentTool.ActionCatalogEntry is null)
      {
        return Error(name, UnavailableError);
      }

      string? offerDenial = await CredentialDenialAsync(catalogAgentTool.ActionCatalogEntry.Permissions);
      if (offerDenial is not null)
      {
        return Error(name, offerDenial);
      }

      return Serialize(AgentNavigate.OfferFor(catalogAgentTool.ActionCatalogEntry, catalogAgentTool.OffPageRoute));
    }

    if (catalogAgentTool.ActionCatalogEntry is null)
    {
      return Error(name, UnavailableError);
    }

    if (catalogAgentTool.Prefill)
    {
      return await PrefillAsync(path, name, catalogAgentTool, argumentsJson);
    }

    object?[] bound;
    string rendered;
    try
    {
      bound = CatalogAgentArguments.Bind(catalogAgentTool.ActionCatalogEntry, ParseArguments(argumentsJson));
      rendered = CatalogAgentArguments.Render(catalogAgentTool.ActionCatalogEntry, bound);
    }
    catch (Exception exception) when
    (
      exception is ArgumentException or JsonException or NotSupportedException or InvalidOperationException
    )
    {
      return Error(name, exception.Message);
    }

    if (catalogAgentTool.RequiresApproval)
    {
      if (!WebMcpApprovalGate.TryBegin(out WebMcpCallId webMcpCallId, out Task<bool> decision))
      {
        return Error(name, BusyError);
      }

      bool pageBound = PageAgentScope.IsPageBound(catalogAgentTool.ActionCatalogEntry.ActionType);
      (bool approved, bool navigated) = await WaitForApprovalAsync
      (
        webMcpCallId,
        decision,
        catalogAgentTool.Name,
        rendered,
        pageBound
      );
      if (pageBound && (navigated || !IsOnPath(path)))
      {
        return Error(name, PageChangedError);
      }

      if (!approved)
      {
        return Serialize(new WebMcpRejected(catalogAgentTool.Name, Approved: false));
      }

      if (pageBound)
      {
        catalogAgentTool = await FindOfferedAsync(path, name);
        if (catalogAgentTool?.ActionCatalogEntry is null || catalogAgentTool.OffPageRoute is not null)
        {
          return Error(name, UnavailableError);
        }

        if (!IsOnPath(path))
        {
          return Error(name, PageChangedError);
        }
      }
      else
      {
        string currentPath = PageAgentRoute.PathOr(NavigationManager);
        catalogAgentTool = await FindOfferedAsync(currentPath, name);
        if (catalogAgentTool?.ActionCatalogEntry is null)
        {
          return Error(name, UnavailableError);
        }
      }

      try
      {
        bound = CatalogAgentArguments.Bind(catalogAgentTool.ActionCatalogEntry, ParseArguments(argumentsJson));
      }
      catch (Exception exception) when
      (
        exception is ArgumentException or JsonException or NotSupportedException or InvalidOperationException
      )
      {
        return Error(name, exception.Message);
      }
    }

    if (catalogAgentTool.ActionCatalogEntry is null)
    {
      return Error(name, UnavailableError);
    }

    string? denial = await CredentialDenialAsync(catalogAgentTool.ActionCatalogEntry.Permissions);
    if (denial is not null)
    {
      return Error(name, denial);
    }

    AgentCallOutcome.Clear();
    await catalogAgentTool.ActionCatalogEntry.Execute(Store, bound, CancellationToken.None);
    return Serialize(new WebMcpCompleted(catalogAgentTool.Name, Completed: true, AgentCallOutcome.Result));
  }

  private async Task<string> NavigateAsync(string path, string? argumentsJson)
  {
    CatalogAgentTool? catalogAgentTool = await FindOfferedAsync(path, AgentNavigate.ToolName);
    if (catalogAgentTool is null)
    {
      return Error(AgentNavigate.ToolName, UnavailableError);
    }

    Dictionary<string, object?> arguments;
    try
    {
      arguments = ParseArguments(argumentsJson);
    }
    catch (JsonException jsonException)
    {
      return Error(AgentNavigate.ToolName, jsonException.Message);
    }

    if (catalogAgentTool.RequiresApproval)
    {
      string? destination = AgentNavigate.ReadDestination(arguments);
      if (string.IsNullOrWhiteSpace(destination))
      {
        return Serialize(new AgentNavigate.Result(Navigated: false, Destination: null, AgentNavigate.UrlRequired));
      }

      AuthenticationState askingAuthenticationState = await AuthenticationAsync();
      if (await AgentNavigate.FindAsync(askingAuthenticationState.User, AuthorizationService, path, destination) is null)
      {
        return Serialize(new AgentNavigate.Result(Navigated: false, Destination: null, AgentNavigate.Refusal));
      }

      if (!WebMcpApprovalGate.TryBegin(out WebMcpCallId webMcpCallId, out Task<bool> decision))
      {
        return Error(AgentNavigate.ToolName, BusyError);
      }

      string rendered = new System.Text.Json.Nodes.JsonObject { ["url"] = destination }.ToJsonString();
      (bool approved, _) = await WaitForApprovalAsync(webMcpCallId, decision, AgentNavigate.ToolName, rendered, pageBound: false);
      if (!approved)
      {
        return Serialize(new WebMcpRejected(AgentNavigate.ToolName, Approved: false));
      }

      path = PageAgentRoute.PathOr(NavigationManager);
    }

    AuthenticationState authenticationState = await AuthenticationAsync();
    AgentNavigate.Result navigatedResult = await AgentNavigate.InvokeAsync
    (
      authenticationState.User,
      AuthorizationService,
      Store,
      path,
      arguments,
      CancellationToken.None
    );
    return Serialize(navigatedResult);
  }

  private async Task<IReadOnlyList<string>> OfferedNamesAsync(string path)
  {
    AuthenticationState authenticationState = await AuthenticationAsync();
    IReadOnlyList<CatalogAgentTool> selected = await CatalogAgentToolSet.SelectAsync
    (
      authenticationState.User,
      AuthorizationService,
      CatalogActionCatalog.Entries,
      path,
      Store.GetState<AgentSurfaceState>().AgentEditMode,
      CancellationToken.None
    );
    List<string> names = [];
    foreach (CatalogAgentTool catalogAgentTool in selected)
    {
      names.Add(catalogAgentTool.WireName);
    }

    names.Add(PageAgentContext.ToolName);
    return names;
  }

  private CatalogToolName.Resolver CatalogToolNameResolver =>
    NameResolver ??= CatalogToolName.Resolver.For(CatalogActionCatalog.Entries);

  private async Task<AuthenticationState> AuthenticationAsync()
  {
#pragma warning disable BL0013
    return await AuthenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013
  }

  private bool IsOnPath(string path) =>
    string.Equals(PageAgentRoute.PathOr(NavigationManager), path, StringComparison.OrdinalIgnoreCase);

  private async Task<(bool Approved, bool Navigated)> WaitForApprovalAsync
  (
    WebMcpCallId webMcpCallId,
    Task<bool> decision,
    string toolName,
    string rendered,
    bool pageBound
  )
  {
    bool navigated = false;
    void Cancel(object? _, LocationChangedEventArgs locationChangedEventArgs)
    {
      if (!pageBound)
      {
        return;
      }

      navigated = true;
      WebMcpApprovalGate.Complete(webMcpCallId, approved: false);
    }

    NavigationManager.LocationChanged += Cancel;
    try
    {
      AgentSurfaceState agentSurfaceState = Store.GetState<AgentSurfaceState>();
      await agentSurfaceState.ShowApproval(webMcpCallId, toolName, rendered);
      bool approved = await decision;
      return (approved, navigated);
    }
    finally
    {
      NavigationManager.LocationChanged -= Cancel;
      WebMcpApprovalGate.Complete(webMcpCallId, approved: false);
      await Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: false);
    }
  }

  private async Task<CatalogAgentTool?> FindOfferedAsync(string path, string name)
  {
    AuthenticationState authenticationState = await AuthenticationAsync();
    return await CatalogAgentToolSet.FindOfferedAsync
    (
      authenticationState.User,
      AuthorizationService,
      CatalogActionCatalog.Entries,
      path,
      name,
      Store.GetState<AgentSurfaceState>().AgentEditMode,
      CancellationToken.None
    );
  }

  private async Task<string?> CredentialDenialAsync(IEnumerable<string> requiredPermissions)
  {
    AuthenticationState authenticationState = await AuthenticationAsync();
    return AgentConversationAuthority.Denial(
      Store.GetState<AgentSurfaceState>().AgentConversationCredential,
      authenticationState.User,
      requiredPermissions);
  }

  private static Dictionary<string, object?> ParseArguments(string? argumentsJson)
  {
    if (string.IsNullOrWhiteSpace(argumentsJson))
    {
      return [];
    }

    Dictionary<string, JsonElement>? parsed = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>
    (
      argumentsJson,
      ContractSerializationDefaults.JsonSerializerOptions
    );
    Dictionary<string, object?> arguments = [];
    if (parsed is null)
    {
      return arguments;
    }

    foreach (KeyValuePair<string, JsonElement> keyValuePair in parsed)
    {
      arguments[keyValuePair.Key] = keyValuePair.Value;
    }

    return arguments;
  }

  private static string Serialize<T>(T result) =>
    JsonSerializer.Serialize(result, ContractSerializationDefaults.JsonSerializerOptions);

  private static string Error(string action, string error) => Serialize(new WebMcpFailed(action, error));

  private sealed record WebMcpCompleted(
    string Action,
    bool Completed,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] object? Result = null);

  private sealed record WebMcpRejected(string Action, bool Approved);

  private sealed record WebMcpFailed(string Action, string Error);
}
