# RR-analyzers-10 by grok-4.7 (reviewer-grok)

I'll judge only RR-analyzers-10 against the review standard, the finding's evidence, and the cited code.

The finding claims four duplicated type questions. I'll read the cited copies and the review skill's challenge rules before judging.

RR-analyzers-10 Revise

The namespace walk is a real duplicate. Two of the other three rows are different questions, and the stated remedy would merge them.

Trigger. The copies are in the tree on every generators build and every convention-analyzer build. `HostedRouteDiscovery.GetAllTypes` (`source/analyzers/shared/hosted-route-discovery.cs:75-100`, nested walk at `:248-258`) is already compiled into both analyzer projects (`timewarp-architecture-analyzers.csproj:32-34`, `timewarp-architecture-convention-analyzers.csproj:24-26`). `TypedIdCollector.GetAllTypes` (`typed-id-collector.cs:158-187`) and `ContractAgreementAnalyzer.AllTypes` (`contract-agreement-analyzer.cs:412-432`) repeat it. The agreement walk yields direct types, then child namespaces; the shared walk follows `GetMembers` order. The agreement analyzer then groups and sorts, so the sets are the same and the diagnostic set does not depend on that order. `GetAllNamespaces` has no private copy left. The Design line at `hosted-route-discovery.cs:24` is only about those two walkers.

`ContractsCollector.IsTypedId` (`contracts-collector.cs:275-290`) matches `ReferenceableResourceShape.IsTypedId` (`referenceable-resource-shape.cs:306-325`): a value type with `[TypedId]` / `[TypedIdAttribute]`, or a `Guid` `Value` plus a static `From(Guid)`. The contracts Design at `contracts-collector.cs:9-13` states that same rule. `ReadBoolHint` (`endpoint-metadata.cs:344-358` and `contracts-collector.cs:188-200`) uses the same expression: no arguments means true, an explicit `false` means false, absent means null. For `TimeWarp.Contracts.DestructiveAttribute` and `OpenWorldAttribute`, `HasMetadataName` and `IsAttributeFullName` agree, including on a global-namespace attribute.

Counterexamples. `TypedIdCollector` does not ask that recognition question. A source declaration must be a non-generic readonly record struct (`typed-id-collector.cs:56-57`); a referenced assembly must be a non-generic struct with the attribute and the `Value`/`From` shape (`:145-149`). Its Design (`:9-13`) says `IsRecord` does not survive metadata, and `typed-id-source-generator.cs:21` reports any other shape as TWE006. `DomainModelReader` (`domain-model-reader.cs:366-367`) is true only for a struct whose attribute simple name is `TypedId` or `TypedIdAttribute`. `domain-model-model.cs:13-14` says that, and the emitters read the flag. `ReferenceableResourceShape.IsTypedId` is true for any value type that has the attribute or the shape, with no struct, record, or generic check. One shared predicate would accept a shape-only or non-record type as a domain typed id, and would stop TWE006 from rejecting a bad declaration.

`ResolveHttpVerbName` (`hosted-route-discovery.cs:185-207`) returns the enum field name, then a raw name only when it is `Get`, `Post`, `Put`, `Delete`, `Patch`, `Head`, or `Options`, otherwise null. Its Design (`:34-36`) and `endpoint-metadata.cs:18-20` say callers report TWE007 and skip, and that `Value.ToString()` would turn `Post` into `"1"`. `ContractsCollector.ResolveVerbName` (`contracts-collector.cs:292-303`) returns the field name and otherwise `Value?.ToString()` with no allow-list. `BuildRoute` (`:224-226`) drops the route part only when that result is null. The enum-field lookup matches. The failure policy is the opposite, on purpose.

The cited trigger does not describe these helpers. RR-analyzers-01 is a `{Name:string}` route that the contracts generator strips and `ServerTemplate` keeps, and no contract in this repository writes that token.

The contracts project links `api-route-template.cs` and `details-copy-classification.cs` only (`foundation-contracts-generators.csproj:28-29`). `referenceable-resource-shape.cs:70` calls `HostedRouteDiscovery`, and its Design says it is linked into the two analyzer packages. Linking that file into the contracts generator pulls in the route walker as well.

Corrected claim: Opportunity. The namespace walk still has two private copies, and the contracts generator repeats the typed-id recognition heuristic and the bool-hint read.

Trigger (produced). Generator and convention-analyzer compilations already include `HostedRouteDiscovery.GetAllTypes` and still walk with `TypedIdCollector.GetAllTypes` and `ContractAgreementAnalyzer.AllTypes`. Every `[ApiRoute]` typed-id lookup and every `[Operation]` destructive or open-world hint in the contracts generator uses a private copy of a predicate that already exists beside it.

Impact. A change to nesting, to the attribute-or-`Value`/`From` heuristic, or to the hint's true/false rule can land in one copy and leave the other stale. The generator's validity rules, the domain model's attribute-only flag, and the verb allow-list stay separate: folding them in would change TWE006, domain emission, or TWE007.

Fix. Delete the two private walks and call `HostedRouteDiscovery.GetAllTypes`. Move `IsTypedId` and `ReadBoolHint` onto `api-route-template.cs`, which all three projects already compile, and call that from the shape file, the endpoint model, and the contracts collector. Leave `IsValidTypedIdShape`, `IsValidMetadataTypedId`, the domain attribute check, and both verb methods as they are.

Recurrence. One remaining copy of the walk, one of the recognition heuristic, and one of the hint read.

Status: complete
