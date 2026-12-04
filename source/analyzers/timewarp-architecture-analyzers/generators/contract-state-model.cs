#region Purpose
// Equatable data the [ContractState] generator and the ActionRoster generator share: one state and its contracts.
#endregion

#region Design
// Plain strings, bools and EquatableArray, so the incremental pipeline caches across unrelated edits. Type names are
// fully qualified (global::) when they are written into source. Diagnostics carry their location as path and spans,
// not a Location, so the model stays a value.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal sealed record ContractStateModel
(
  string? Namespace,
  EquatableArray<string> TypeHeadersEquatableArray,
  string StateName,
  string StateType,
  string HintName,
  string ActionBaseType,
  string HandlerBaseType,
  string StoreType,
  string PublisherType,
  string ApiServiceType,
  string? ConfirmationServiceType,
  string? TrackActionType,
  EquatableArray<ContractActionModel> ActionsEquatableArray,
  EquatableArray<ContractStateDiagnostic> DiagnosticsEquatableArray
);

internal sealed record ContractActionModel
(
  string Name,
  string RequestType,
  string ResponseType,
  bool IsQuery,
  bool IsDraft,
  bool IsDestructive,
  bool RequestIsOptional,
  EquatableArray<string> CopiedMembersEquatableArray
)
{
  public string ActionSetName => Name + "ActionSet";
}

internal sealed record ContractStateDiagnostic(string Message, string FilePath, TextSpan TextSpan, LinePositionSpan LinePositionSpan)
{
  public Location ToLocation() => Location.Create(FilePath, TextSpan, LinePositionSpan);
}
