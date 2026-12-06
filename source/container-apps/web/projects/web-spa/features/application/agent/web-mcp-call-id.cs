#region Purpose
// Identity of one WebMCP tool call held by WebMcpApprovalGate until the person decides on it.
#endregion

#region Design
// The gate mints it (TryBegin) and the shell's approval banner hands it back (ResolveApproval),
// so a stale click can only match the call it was shown for. [TypedId] keeps it out of a
// conversation id or any other Guid slot. It lives only in the browser and never reaches the wire.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[TypedId]
public readonly partial record struct WebMcpCallId;
