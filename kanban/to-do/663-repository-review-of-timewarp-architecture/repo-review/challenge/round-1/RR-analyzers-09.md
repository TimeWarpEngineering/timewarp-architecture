# RR-analyzers-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-analyzers-09 against the review standard, the finding's evidence, and the cited code.

The finding claims unused operation fields on the endpoint model. I'll read that model, its tests, and who actually reads those fields.

RR-analyzers-09 Revise

The six stored fields are unread by emission. `FastEndpointEmitter.GenerateEndpointClass` reads `Summary`, `Description`, `Tags`, the route, the verb, and auth (`fast-endpoint-emitter.cs:52-166`). It never reads `OperationName`, `OperationDescription`, `OperationGroup`, `OperationTitle`, `OperationDestructive`, or `OperationOpenWorld`. The only other readers are `Equals`/`GetHashCode` (`endpoint-metadata.cs:112-149`) and `endpoint-operation-metadata-tests.cs` (381 lines). The Design text at `endpoint-metadata.cs:41-43` says the FastEndpoint template does not read those values. OpenAPI takes `OperationName` and `OperationDescription` from the contracts-generator constants (`open-api-operation-names.cs:106-107`). Catalog hints take `OperationTitle`, `OperationDestructive`, and `OperationOpenWorld` the same way (`catalog-agent-contract-hints.cs:35-40`).

The trigger does not hold as written. `FromSymbol` still has to read `[Operation]` after those fields are gone. `Summary` is `Description` trimmed (`endpoint-metadata.cs:275`). `Description` on the model is `Details` (`:276`), and the contracts generator does not copy `Details` (`contracts-collector.cs:140-157`). A whitespace name returns before either value is kept (`endpoint-metadata.cs:329-331`), so a blank name drops the emitted summary and description. `OperationDescription` is that named argument with surrounding spaces intact. `Summary` is the trimmed string. They differ when the text has leading or trailing spaces.

`Tags` is an `ImmutableArray<string>`. That is why the hand-written equality exists (`endpoint-metadata.cs:31-33`). `EquatableArray<string>` is already in this assembly. The emitter uses `Tags.Length` (`fast-endpoint-emitter.cs:52,56,129`); the wrapper exposes `Count`.

Corrected claim: **Opportunity.** Delete `OperationName`, `OperationDescription`, `OperationGroup`, `OperationTitle`, `OperationDestructive`, and `OperationOpenWorld`, plus `ReadBoolHint` and the tests that only assert those fields. Keep reading `Description` into `Summary` and `Details` into `Description`, including the whitespace-name return. Point any remaining blank-name check at `Summary` and `Description`. Store `Tags` in `EquatableArray<string>` and delete `Equals` and `GetHashCode`.

ORACLE_RESULT: Done

Status: complete
