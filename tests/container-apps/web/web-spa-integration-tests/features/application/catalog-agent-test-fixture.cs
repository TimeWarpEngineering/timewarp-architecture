#region Purpose
// Shared private helpers for the CatalogAgent_Should partial class: page-context invoke, pending wait, scripted approval loop, expected names.
#endregion

namespace CatalogAgent_;

[TestTag("Integration")]
internal partial class CatalogAgent_Should
{
#if postgres
  private static async Task<string> InvokePageContextAsync(IServiceProvider serviceProvider)
  {
    PageContextEchoClient pageContextEchoClient = new();
    using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create([]);
    using FunctionInvokingChatClient functionInvokingChatClient = CatalogAgentSession.CreateInvokingClient(pageContextEchoClient, serviceProvider);
    ChatOptions chatOptions = new()
    {
      Tools = [.. catalogAgentFunctions.Tools],
    };
    await functionInvokingChatClient.GetResponseAsync
    (
      [new ChatMessage(ChatRole.User, "Explain this page")],
      chatOptions,
      CancellationToken.None
    );
    return pageContextEchoClient.ToolResult.ShouldNotBeNull();
  }

#endif
  private static string RepoFile(params string[] parts)
  {
    string? directory = AppContext.BaseDirectory;
    while (directory is not null && !File.Exists(Path.Combine(directory, "timewarp-architecture.slnx")))
    {
      directory = Path.GetDirectoryName(directory);
    }

    directory.ShouldNotBeNull();
    return Path.Combine([directory, .. parts]);
  }

  private static async Task<WebMcpCallId> WaitForPendingAsync(SpaTestScope spaTestScope, Task<string> invoke)
  {
    DateTime started = DateTime.UtcNow;
    while (spaTestScope.Store.GetState<AgentSurfaceState>().PendingWebMcpCallId is null)
    {
      if (invoke.IsCompleted)
      {
        throw new ShouldAssertException($"Invoke finished without waiting for approval: {await invoke}");
      }

      if (DateTime.UtcNow - started > Timeout)
      {
        throw new ShouldAssertException("No approval became pending.");
      }

      await Task.Delay(20);
    }

    return spaTestScope.Store.GetState<AgentSurfaceState>().PendingWebMcpCallId!.Value;
  }

  private static async Task<IReadOnlyList<CatalogAgentTool>> SelectForSessionAsync(SpaTestScope spaTestScope)
  {
    AuthenticationState authenticationState = await spaTestScope.ServiceProvider
      .GetRequiredService<AuthenticationStateProvider>()
      .GetAuthenticationStateAsync();
    return await CatalogAgentToolSet.SelectAsync
    (
      authenticationState.User,
      spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>(),
      spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>().Entries,
      PageAgentScope.FromNavigation(spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>()),
      CancellationToken.None
    );
  }

  private static async Task<string> RunAsync
  (
    IChatClient innerChatClient,
    IServiceProvider serviceProvider,
    ChatOptions chatOptions,
    Func<ToolApprovalRequestContent, bool> approve
  )
  {
    const int maximumApprovalRounds = 8;
    using FunctionInvokingChatClient functionInvokingChatClient = CatalogAgentSession.CreateInvokingClient(innerChatClient, serviceProvider);
    List<ChatMessage> history = [new ChatMessage(ChatRole.User, "Add 5 to the counter")];
    for (int round = 0; round < maximumApprovalRounds; round++)
    {
      ChatResponse chatResponse = await functionInvokingChatClient.GetResponseAsync(history, chatOptions, CancellationToken.None);
      history.AddRange(chatResponse.Messages);

      List<AIContent> decisions = [];
      foreach (ChatMessage chatMessage in chatResponse.Messages)
      {
        foreach (AIContent aiContent in chatMessage.Contents)
        {
          if (aiContent is ToolApprovalRequestContent toolApprovalRequestContent)
          {
            decisions.Add(toolApprovalRequestContent.CreateResponse(approve(toolApprovalRequestContent)));
          }
        }
      }

      if (decisions.Count == 0)
      {
        return chatResponse.Text ?? "";
      }

      history.Add(new ChatMessage(ChatRole.User, decisions));
    }

    throw new InvalidOperationException($"The catalog agent stopped after {maximumApprovalRounds} approval rounds.");
  }

  private static async Task<string[]> ExpectedNamesAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IActionCatalog actionCatalog,
    string path
  )
  {
    string normalized = PageAgentScope.Normalize(path);
    IReadOnlyList<CommandPaletteRow> rows = await CommandPaletteRoster.BuildAsync
    (
      userClaimsPrincipal,
      authorizationService,
      PageRegistry.All,
      actionCatalog.Entries,
      normalized
    );
    Dictionary<string, ActionCatalogEntry> byName = [];
    foreach (ActionCatalogEntry actionCatalogEntry in actionCatalog.Entries)
    {
      byName[actionCatalogEntry.Name] = actionCatalogEntry;
    }

    List<string> names = [];
    HashSet<string> seen = [];
    foreach (CommandPaletteRow commandPaletteRow in rows)
    {
      if (commandPaletteRow.CommandPaletteRowKind != CommandPaletteRowKind.Command
        || !byName.TryGetValue(commandPaletteRow.Target, out ActionCatalogEntry? entryActionCatalogEntry)
        || !entryActionCatalogEntry.Visibility.HasFlag(ActionVisibility.Agent)
        || !seen.Add(entryActionCatalogEntry.Name))
      {
        continue;
      }

      names.Add(entryActionCatalogEntry.Name);
    }

    IReadOnlyList<Type> pageActions = userClaimsPrincipal.Identity?.IsAuthenticated == true
      ? PageAgentScope.ActionTypesFor(normalized)
      : [];
    foreach (Type actionType in pageActions)
    {
      ActionCatalogEntry? otherActionCatalogEntry = actionCatalog.Entries.FirstOrDefault(actionCatalogEntry => actionCatalogEntry.ActionType == actionType);
      if (otherActionCatalogEntry is null || !seen.Add(otherActionCatalogEntry.Name) || !otherActionCatalogEntry.Visibility.HasFlag(ActionVisibility.Agent))
      {
        continue;
      }

      if (await CommandPaletteRoster.IsPermittedAsync(userClaimsPrincipal, authorizationService, otherActionCatalogEntry))
      {
        names.Add(otherActionCatalogEntry.Name);
      }
    }

    foreach (CatalogAgentTool prefillCatalogAgentTool in await FormPrefill.SelectAsync
    (
      userClaimsPrincipal,
      authorizationService,
      actionCatalog.Entries,
      path,
      AgentEditMode.AskBeforeEditing,
      CancellationToken.None
    ))
    {
      if (seen.Add(prefillCatalogAgentTool.Name))
      {
        names.Add(prefillCatalogAgentTool.Name);
      }
    }

    names.Add(AgentNavigate.ToolName);
    names.Add(AgentSiteMap.ToolName);
    return [.. names];
  }

  private static async Task<string[]> ExpectedWebMcpNamesAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IActionCatalog actionCatalog,
    string path
  )
  {
    string[] names = await ExpectedNamesAsync(userClaimsPrincipal, authorizationService, actionCatalog, path);
    return [.. names.Select(CatalogToolName.ToWire), PageAgentContext.ToolName];
  }

  private static ClaimsPrincipal Principal(params string[] permissions)
  {
    List<Claim> claims = [new Claim(ClaimTypes.Name, "catalog-agent")];
    foreach (string permission in permissions)
    {
      claims.Add(new Claim(PermissionIds.ClaimType, permission));
    }

    return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Test"));
  }

  private static string[] Names(IReadOnlyList<CatalogAgentTool> tools)
  {
    string[] names = new string[tools.Count];
    for (int index = 0; index < tools.Count; index++)
    {
      names[index] = tools[index].Name;
    }

    return names;
  }

  private static string[] Names(IReadOnlyList<WebMcpToolDescriptor> tools)
  {
    string[] names = new string[tools.Count];
    for (int index = 0; index < tools.Count; index++)
    {
      names[index] = tools[index].Name;
    }

    return names;
  }
}
