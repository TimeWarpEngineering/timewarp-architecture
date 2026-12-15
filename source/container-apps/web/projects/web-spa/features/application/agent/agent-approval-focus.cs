#region Purpose
// Decides whether a pending approval card gives Approve the keyboard default (task 616).
#endregion

#region Design
// The card's tool name is a wire alias (Ask) or a catalog name (the WebMCP banner). Both resolve
// through CatalogToolName.Resolver to the catalog name, and the catalog entry with that name gives
// the contract's operation hint (CatalogAgentContractHints). DestructiveHint true means no default:
// a reflex Enter must not approve a delete or a revoke. Every other tool focuses Approve: navigate,
// site_map and page_context (no contract), a Prefill tool (it only stores a draft, the same reason
// WebMcpToolHints publishes no hints for it), an action with no contract or no hint, and a name
// the catalog does not resolve. The hint is read once per catalog name.
// ApproveDefault and NoDefault are the card's data-approval-default values; approval-focus.ts
// reads that attribute to choose Approve or the card itself.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed class AgentApprovalFocus
{
  public const string ApproveDefault = "approve";
  public const string NoDefault = "none";

  private readonly CatalogToolName.Resolver NameResolver;
  private readonly Dictionary<string, ActionCatalogEntry> EntriesByName;
  private readonly Dictionary<string, bool> DestructiveByName = new(StringComparer.Ordinal);

  public AgentApprovalFocus(IEnumerable<ActionCatalogEntry> entries)
  {
    ArgumentNullException.ThrowIfNull(entries);
    List<ActionCatalogEntry> actionCatalogEntries = [.. entries];
    NameResolver = CatalogToolName.Resolver.For(actionCatalogEntries);
    EntriesByName = new Dictionary<string, ActionCatalogEntry>(StringComparer.Ordinal);
    foreach (ActionCatalogEntry actionCatalogEntry in actionCatalogEntries)
    {
      EntriesByName.TryAdd(actionCatalogEntry.Name, actionCatalogEntry);
    }
  }

  public bool IsDestructive(string? toolName)
  {
    string? catalogName = NameResolver.Resolve(toolName);
    if (catalogName is null)
    {
      return false;
    }

    if (DestructiveByName.TryGetValue(catalogName, out bool destructive))
    {
      return destructive;
    }

    destructive = EntriesByName.TryGetValue(catalogName, out ActionCatalogEntry? actionCatalogEntry)
      && CatalogAgentContractHints.For(actionCatalogEntry.ActionType)?.DestructiveHint == true;
    DestructiveByName[catalogName] = destructive;
    return destructive;
  }

  public string DefaultFor(string? toolName) => IsDestructive(toolName) ? NoDefault : ApproveDefault;
}
