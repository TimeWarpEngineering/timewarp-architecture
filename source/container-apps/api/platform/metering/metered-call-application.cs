#region Purpose
// One metered agent-plane call as the metering seam reports it: the operation, the outcome, and the time it took.
#endregion

#region Design
// OperationName is the request's [Operation] name (TimeWarp.Contracts), the stable id contracts
// already carry for HTTP, CLI, and MCP, so a price table keys on it. Succeeded is false when the
// handler threw or answered with SharedProblemDetails (the failure side of the OneOf response).
#endregion

namespace TimeWarp.Architecture.Abstractions;

public sealed record MeteredCall(string OperationName, string RequestTypeName, bool Succeeded, TimeSpan Elapsed);
