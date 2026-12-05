#region Purpose
// The tool shape sent to the browser model context.
#endregion

#region Design
// RequiresApproval matches the in-app function wrapper for the same page, principal, and edit mode.
// The browser module reads name, description, inputSchemaJson, and webMcpToolAnnotations, which it
// registers as the tool's annotations. RequiresApproval is ignored there. Invoke recomputes the bit
// from the current edit mode; this value is the published list. WebMcpToolHints decides the hints.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed record WebMcpToolDescriptor(
  string Name,
  string Description,
  string InputSchemaJson,
  bool RequiresApproval,
  WebMcpToolAnnotations WebMcpToolAnnotations);
