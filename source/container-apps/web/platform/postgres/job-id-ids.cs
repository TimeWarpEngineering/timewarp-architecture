#region Purpose
// Identify a durable job independently of the worker and its current lease token.
#endregion

namespace TimeWarp.Architecture.Persistence;

[TypedId]
public readonly partial record struct JobId;
