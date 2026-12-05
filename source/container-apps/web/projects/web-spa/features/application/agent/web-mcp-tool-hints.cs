#region Purpose
// Decides the WebMCP annotations for each published tool.
#endregion

#region Design
// readOnlyHint: page_context, site_map, and the catalog actions on CatalogAgentApproval's read-only
// allow-list. That allow-list is the one read-only source, so the hint and the approval bit agree.
// navigate moves the page and Prefill stores a draft, so neither is read-only.
// untrustedContentHint: page_context (the page body summary is user-authored text) and catalog
// actions marked [UntrustedAgentResult].
// title, destructiveHint, openWorldHint: the contract's operation hints (CatalogAgentContractHints)
// for the action's request. A Prefill tool's entry is the submit action, but the tool only stores a
// draft, so it publishes no contract hints. An off-page offer keeps its action's hints: the name is
// the same tool once the person is on its page.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class WebMcpToolHints
{
  public static WebMcpToolAnnotations PageContextWebMcpToolAnnotations { get; } =
    WebMcpToolAnnotations.EmptyWebMcpToolAnnotations with { ReadOnlyHint = true, UntrustedContentHint = true };

  public static WebMcpToolAnnotations SiteMapWebMcpToolAnnotations { get; } =
    WebMcpToolAnnotations.EmptyWebMcpToolAnnotations with { ReadOnlyHint = true };

  public static WebMcpToolAnnotations For(CatalogAgentTool catalogAgentTool)
  {
    ArgumentNullException.ThrowIfNull(catalogAgentTool);
    if (string.Equals(catalogAgentTool.Name, AgentSiteMap.ToolName, StringComparison.Ordinal))
    {
      return SiteMapWebMcpToolAnnotations;
    }

    ActionCatalogEntry? actionCatalogEntry = catalogAgentTool.ActionCatalogEntry;
    if (actionCatalogEntry is null || catalogAgentTool.Prefill)
    {
      return WebMcpToolAnnotations.EmptyWebMcpToolAnnotations;
    }

    CatalogAgentContractHints.Hints? hints = CatalogAgentContractHints.For(actionCatalogEntry.ActionType);
    return new WebMcpToolAnnotations
    (
      hints?.Title,
      ReadOnlyHint: CatalogAgentApproval.IsReadOnly(actionCatalogEntry),
      hints?.DestructiveHint,
      hints?.OpenWorldHint,
      UntrustedContentHint: actionCatalogEntry.ActionType.IsDefined(typeof(UntrustedAgentResultAttribute), inherit: false)
    );
  }
}
