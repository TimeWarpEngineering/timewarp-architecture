#region Purpose
// One catalog entry, or the navigate tool, shaped as a tool an in-app model or a WebMCP caller can be offered.
#endregion

#region Design
// Entry stays on a catalog tool so both drivers execute through ActionCatalogEntry.Execute.
// Navigate has no catalog entry. OffPageRoute is set when a palette command is page-bound and
// the person is not on that page: the tool is listed, and invoking it returns a navigate offer
// instead of running. RequiresApproval is the template's read-only rule, decided once when the
// tool is selected. An off-page offer is not an edit, so that bit is false.
// Prefill is a synthetic tool, like navigate. Its Entry is the submit action (the offer and the
// permission check). Invoke stores a draft by executing the suggestion action instead.
// Name is the catalog name (identity for lookup, approval and diagnostics). WireName is what a
// model or WebMCP caller sees, computed by CatalogToolName (task 614).
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed record CatalogAgentTool
(
  string Name,
  string Description,
  string InputSchema,
  bool RequiresApproval,
  ActionCatalogEntry? ActionCatalogEntry,
  string? OffPageRoute = null,
  bool Prefill = false
)
{
  public string WireName => CatalogToolName.ToWire(Name);
}
