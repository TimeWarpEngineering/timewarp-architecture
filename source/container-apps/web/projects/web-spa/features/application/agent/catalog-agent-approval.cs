#region Purpose
// Decides which catalog tools require a person to approve before they run.
#endregion

#region Design
// timewarp-state has no read-only flag. Until it does, read-only is an explicit allow-list of
// catalog names; every other tool is mutating and must be wrapped for approval. A name rule
// (Fetch/Get/List/Search prefixes) was rejected: a mutating action that happened to use one of
// those prefixes would silently skip approval. Adding an entry here is a reviewed decision that
// the action changes no state the person cares about. Permissions are a separate gate: an
// action the principal cannot run is not offered, and approval does not grant it.
// Automatically edit turns the bit off for every tool in that conversation. Read-only actions
// stay off in both modes. The bit is decided at selection; both drivers pass the same mode.
// IsReadOnly is the same allow-list; WebMcpToolHints publishes it as readOnlyHint.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class CatalogAgentApproval
{
  private static readonly HashSet<string> ReadOnlyActions =
  [
    "Credentials.FetchCredentials",
    "Feedback.ListMyFeedback",
    "Feedback.OpenFeedback",
  ];

  public static bool IsReadOnly(ActionCatalogEntry actionCatalogEntry)
  {
    ArgumentNullException.ThrowIfNull(actionCatalogEntry);
    return ReadOnlyActions.Contains(actionCatalogEntry.Name);
  }

  public static bool RequiresApproval(ActionCatalogEntry actionCatalogEntry) => !IsReadOnly(actionCatalogEntry);

  public static bool RequiresApproval(ActionCatalogEntry actionCatalogEntry, AgentEditMode agentEditMode)
  {
    ArgumentNullException.ThrowIfNull(actionCatalogEntry);
    if (agentEditMode == AgentEditMode.AutomaticallyEdit)
    {
      return false;
    }

    return RequiresApproval(actionCatalogEntry);
  }
}
