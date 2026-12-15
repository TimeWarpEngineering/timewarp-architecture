#region Purpose
// Builds the current page's WebMCP tool list and asks the browser to replace its previous one.
#endregion

#region Design
// The list is CatalogAgentToolSet for the route (palette agent commands, the page's own tools,
// navigate, and site_map over the menu's destinations) plus page_context, which is always present. Human-only actions never appear.
// A page-bound palette command stays on the list after navigation, as a discovery tool.
// Publishing is a store handler's job. The shell only dispatches SyncWebMcp.
// Each descriptor carries its WebMCP annotations from WebMcpToolHints (read-only, untrusted content,
// and the contract's title, destructive, and open-world hints).
// DescribeAsync takes the conversation edit mode so RequiresApproval matches the in-app list.
// PublishAsync reads that mode from AgentSurfaceState. The route is the shell's PageAgentRoute
// when one has been observed. The credential is not a list filter.
// PublishAsync(context, …) is the same publish against any model context; the parameterless form
// passes the JS context. Tests use it with a recording context to prove the store-read path.
// A descriptor's name is CatalogAgentTool.WireName (task 614); the dispatcher resolves it back.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed class WebMcpPublisher
{
  private readonly JsWebMcpModelContext JsWebMcpModelContext;
  private readonly IActionCatalog CatalogActionCatalog;
  private readonly IAuthorizationService AuthorizationService;
  private readonly AuthenticationStateProvider AuthenticationStateProvider;
  private readonly NavigationManager NavigationManager;
  private readonly PageAgentRoute PageAgentRoute;
  private readonly IStore Store;

  public WebMcpPublisher
  (
    JsWebMcpModelContext jsWebMcpModelContext,
    IActionCatalog actionCatalog,
    IAuthorizationService authorizationService,
    AuthenticationStateProvider authenticationStateProvider,
    NavigationManager navigationManager,
    PageAgentRoute pageAgentRoute,
    IStore store
  )
  {
    JsWebMcpModelContext = jsWebMcpModelContext;
    CatalogActionCatalog = actionCatalog;
    AuthorizationService = authorizationService;
    AuthenticationStateProvider = authenticationStateProvider;
    NavigationManager = navigationManager;
    PageAgentRoute = pageAgentRoute;
    Store = store;
  }

  public static async Task<IReadOnlyList<WebMcpToolDescriptor>> DescribeAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IActionCatalog actionCatalog,
    string? path,
    CancellationToken cancellationToken
  )
  {
    return await DescribeAsync(
      userClaimsPrincipal,
      authorizationService,
      actionCatalog,
      path,
      AgentEditMode.AskBeforeEditing,
      cancellationToken);
  }

  public static async Task<IReadOnlyList<WebMcpToolDescriptor>> DescribeAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IActionCatalog actionCatalog,
    string? path,
    AgentEditMode agentEditMode,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(actionCatalog);
    IReadOnlyList<CatalogAgentTool> selected = await CatalogAgentToolSet.SelectAsync
    (
      userClaimsPrincipal,
      authorizationService,
      actionCatalog.Entries,
      path,
      agentEditMode,
      cancellationToken
    );

    List<WebMcpToolDescriptor> tools = [];
    foreach (CatalogAgentTool catalogAgentTool in selected)
    {
      tools.Add
      (
        new WebMcpToolDescriptor
        (
          catalogAgentTool.WireName,
          catalogAgentTool.Description,
          catalogAgentTool.InputSchema,
          catalogAgentTool.RequiresApproval,
          WebMcpToolHints.For(catalogAgentTool)
        )
      );
    }

    tools.Add
    (
      new WebMcpToolDescriptor
      (
        PageAgentContext.ToolName,
        PageAgentContext.ToolDescription,
        PageAgentContext.EmptyInputSchema,
        RequiresApproval: false,
        WebMcpToolHints.PageContextWebMcpToolAnnotations
      )
    );
    return tools;
  }

  public Task PublishAsync(CancellationToken cancellationToken) => PublishAsync(JsWebMcpModelContext, cancellationToken);

  public async Task PublishAsync(IWebMcpModelContext? webMcpModelContext, CancellationToken cancellationToken)
  {
#pragma warning disable BL0013
    AuthenticationState authenticationState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013
    string path = PageAgentRoute.PathOr(NavigationManager);
    IReadOnlyList<WebMcpToolDescriptor> tools = await DescribeAsync
    (
      authenticationState.User,
      AuthorizationService,
      CatalogActionCatalog,
      path,
      Store.GetState<AgentSurfaceState>().AgentEditMode,
      cancellationToken
    );
    await WebMcpRegistration.ApplyAsync(webMcpModelContext, tools, cancellationToken);
  }
}
