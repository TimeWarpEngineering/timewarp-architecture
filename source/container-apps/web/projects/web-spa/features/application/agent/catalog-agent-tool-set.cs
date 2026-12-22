#region Purpose
// Chooses the tools an agent may call on one page for one principal.
#endregion

#region Design
// The list is the Ctrl-K commands, the current page's own actions, one Prefill tool per
// edit-form submit, navigate, and site_map.
// CommandPaletteRoster stays the filter for commands; this type only reads it.
// A palette command becomes a tool when its visibility includes Agent. Human-only commands stay
// in the palette and never become tools. Page-bound commands (PageAgentScope, derived from
// [Page(AgentActions = ...)]) are executable on their page and, off that page, are still listed:
// invoking one returns a navigate offer and does not run. A page-bound command whose pages all
// have parameterized routes has no page to offer, so it is not listed off them. Actions that are
// not palette commands stay executable only on their page, and only for a signed-in principal,
// matching the palette's sign-in rule for commands, so an anonymous visitor gets navigate and
// site_map alone.
// A suggestion catalog action is not a tool. FormPrefill lists Prefill.<Action> for each
// edit-form submit the principal may run. On the page it asks only in Ask before editing.
// Off the page it is a navigate offer and does not ask. The submit action itself is unchanged.
// navigate and site_map share AgentSiteMap.DestinationsAsync: the menu's destinations for this
// principal (Sign in included while signed out), permitted static action pages that are not menu
// rows (task 537), and Ctrl-K's deep links last. Both answer and move across the whole app
// from every page, including Home (task 300). site_map is read-only and never needs approval.
// navigate needs approval in Ask before editing and runs at once in Automatically edit.
// FindOfferedAsync re-checks permission for the principal at call time. A global tool survives
// navigation. A page-only tool does not. A page-bound palette tool survives as a discovery offer.
// Edit mode changes only the approval bit of tools that will actually run. The conversation
// credential is not a selection filter; both drivers enforce it at invoke time.
// FindOfferedAsync: The named tool if it is offered now, for this principal on this path; otherwise null.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class CatalogAgentToolSet
{
  public static async Task<IReadOnlyList<CatalogAgentTool>> SelectAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<ActionCatalogEntry> entries,
    string? path,
    CancellationToken cancellationToken
  )
  {
    return await SelectAsync(
      userClaimsPrincipal,
      authorizationService,
      entries,
      path,
      AgentEditMode.AskBeforeEditing,
      cancellationToken);
  }

  public static async Task<IReadOnlyList<CatalogAgentTool>> SelectAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<ActionCatalogEntry> entries,
    string? path,
    AgentEditMode agentEditMode,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(userClaimsPrincipal);
    ArgumentNullException.ThrowIfNull(authorizationService);
    ArgumentNullException.ThrowIfNull(entries);
    cancellationToken.ThrowIfCancellationRequested();

    string normalized = PageAgentScope.Normalize(path);
    List<ActionCatalogEntry> entryList = [.. entries];
    HashSet<Type> suggestionTypes = FormPrefill.SuggestionTypes(entryList);
    IReadOnlyList<CommandPaletteRow> rows = await CommandPaletteRoster.BuildAsync
    (
      userClaimsPrincipal,
      authorizationService,
      PageRegistry.All,
      entryList,
      normalized
    );

    Dictionary<string, ActionCatalogEntry> byName = [];
    foreach (ActionCatalogEntry actionCatalogEntry in entryList)
    {
      byName[actionCatalogEntry.Name] = actionCatalogEntry;
    }

    List<CatalogAgentTool> tools = [];
    HashSet<string> seen = [];
    foreach (CommandPaletteRow commandPaletteRow in rows)
    {
      if (commandPaletteRow.CommandPaletteRowKind != CommandPaletteRowKind.Command)
      {
        continue;
      }

      if (!byName.TryGetValue(commandPaletteRow.Target, out ActionCatalogEntry? entryActionCatalogEntry))
      {
        continue;
      }

      if (!entryActionCatalogEntry.Visibility.HasFlag(ActionVisibility.Agent) || suggestionTypes.Contains(entryActionCatalogEntry.ActionType)
        || !seen.Add(entryActionCatalogEntry.Name))
      {
        continue;
      }

      string? offPage = null;
      if (!PageAgentScope.Serves(normalized, entryActionCatalogEntry.ActionType))
      {
        offPage = PageAgentScope.PrimaryPage(entryActionCatalogEntry.ActionType);
        if (offPage is null)
        {
          continue;
        }
      }

      tools.Add(ToTool(entryActionCatalogEntry, agentEditMode, offPage));
    }

    IReadOnlyList<Type> pageActions = userClaimsPrincipal.Identity?.IsAuthenticated == true
      ? PageAgentScope.ActionTypesFor(normalized)
      : [];
    foreach (Type actionType in pageActions)
    {
      if (suggestionTypes.Contains(actionType))
      {
        continue;
      }

      ActionCatalogEntry? otherActionCatalogEntry = entryList.Find(actionCatalogEntry => actionCatalogEntry.ActionType == actionType);
      if (otherActionCatalogEntry is null || !seen.Add(otherActionCatalogEntry.Name))
      {
        continue;
      }

      if (!otherActionCatalogEntry.Visibility.HasFlag(ActionVisibility.Agent))
      {
        continue;
      }

      if (!await CommandPaletteRoster.IsPermittedAsync(userClaimsPrincipal, authorizationService, otherActionCatalogEntry))
      {
        continue;
      }

      tools.Add(ToTool(otherActionCatalogEntry, agentEditMode, offPageRoute: null));
    }

    foreach (CatalogAgentTool prefillCatalogAgentTool in await FormPrefill.SelectAsync
    (
      userClaimsPrincipal,
      authorizationService,
      entryList,
      normalized,
      agentEditMode,
      cancellationToken
    ))
    {
      if (seen.Add(prefillCatalogAgentTool.Name))
      {
        tools.Add(prefillCatalogAgentTool);
      }
    }

    IReadOnlyList<AgentSiteMap.Destination> destinations =
      await AgentSiteMap.DestinationsAsync(userClaimsPrincipal, authorizationService, normalized);
    if (destinations.Count > 0)
    {
      tools.Add(AgentNavigate.Create(destinations, agentEditMode));
    }

    tools.Add(AgentSiteMap.Create());
    return tools;
  }

  public static async Task<CatalogAgentTool?> FindOfferedAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<ActionCatalogEntry> entries,
    string? path,
    string name,
    CancellationToken cancellationToken
  )
  {
    return await FindOfferedAsync(
      userClaimsPrincipal,
      authorizationService,
      entries,
      path,
      name,
      AgentEditMode.AskBeforeEditing,
      cancellationToken);
  }

  public static async Task<CatalogAgentTool?> FindOfferedAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<ActionCatalogEntry> entries,
    string? path,
    string name,
    AgentEditMode agentEditMode,
    CancellationToken cancellationToken
  )
  {
    IReadOnlyList<CatalogAgentTool> tools = await SelectAsync
    (
      userClaimsPrincipal,
      authorizationService,
      entries,
      path,
      agentEditMode,
      cancellationToken
    );
    foreach (CatalogAgentTool catalogAgentTool in tools)
    {
      if (string.Equals(catalogAgentTool.Name, name, StringComparison.Ordinal))
      {
        return catalogAgentTool;
      }
    }

    return null;
  }

  private static CatalogAgentTool ToTool(ActionCatalogEntry actionCatalogEntry, AgentEditMode agentEditMode, string? offPageRoute)
  {
    string description = string.IsNullOrWhiteSpace(actionCatalogEntry.Description)
      ? actionCatalogEntry.DisplayName ?? actionCatalogEntry.Name
      : actionCatalogEntry.Description;
    if (offPageRoute is not null)
    {
      description += " It runs only on " + offPageRoute
        + ". From any other page it does not run and returns a navigate offer.";
    }

    bool approval = offPageRoute is null && CatalogAgentApproval.RequiresApproval(actionCatalogEntry, agentEditMode);
    return new CatalogAgentTool
    (
      actionCatalogEntry.Name,
      description,
      CatalogAgentSchema.For(actionCatalogEntry),
      approval,
      actionCatalogEntry,
      offPageRoute
    );
  }
}
