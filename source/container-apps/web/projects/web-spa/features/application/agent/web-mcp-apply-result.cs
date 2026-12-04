#region Purpose
// Tells the caller whether a browser model context accepted a tool list.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public readonly record struct WebMcpApplyResult(bool Available, int Registered);
