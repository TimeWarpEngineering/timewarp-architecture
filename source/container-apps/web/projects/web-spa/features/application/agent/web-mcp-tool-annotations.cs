#region Purpose
// The WebMCP annotations object published with one tool.
#endregion

#region Design
// Title, DestructiveHint, and OpenWorldHint are the contract's operation hints (task 391). Null is
// unset and the browser module omits it; MCP clients then apply their own default. ReadOnlyHint and
// UntrustedContentHint are published only when true, because false is the WebMCP default.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed record WebMcpToolAnnotations
(
  string? Title,
  bool ReadOnlyHint,
  bool? DestructiveHint,
  bool? OpenWorldHint,
  bool UntrustedContentHint
)
{
  public static WebMcpToolAnnotations EmptyWebMcpToolAnnotations { get; } = new(Title: null, ReadOnlyHint: false, DestructiveHint: null, OpenWorldHint: null, UntrustedContentHint: false);
}
