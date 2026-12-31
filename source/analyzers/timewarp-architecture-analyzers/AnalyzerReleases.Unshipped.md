; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md
; Retired / reserved — do not reuse: TWE001, TWE004 (declared, never reported), TWE012 TWE013
; TWE014 (server-offers generator; never shipped). See diagnostic-descriptors.cs.
; Not the style split (task 486): TWA0001 and TWA0017–TWA0019 stay in this generators package.
; Generic style ids TWA0004, TWA0023, and TWA0038 are reported by TimeWarp.SourceGenerators.

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
TWA0001 | Design | Warning | PartialClassDeclarationAnalyzer, [Documentation](https://github.com/TimeWarpEngineering/timewarp-architecture/blob/main/Documentation/Analyzers/TWA0001.md)
TWA0017 | Design | Warning | IngressRoutePrefixGenerator: a generated web ingress prefix shadows another server's route space (foreign contracts route or reserved prefix)
TWA0018 | Design | Warning | IngressRoutePrefixGenerator: a web-contracts route cannot be collapsed to a top-level ingress prefix (bare 'api' or parameterized second segment)
TWA0019 | Design | Warning | IngressRoutePrefixGenerator: a name in IngressWebContractAssemblies matches no marked referenced assembly (typo / renamed / missing [assembly: ApiEndpointsEmbedded]; silent-empty ingress generation)
TWE002 | ApiEndpoint | Error | Missing Query/Command class on [ApiEndpoint] contract
TWE003 | ApiEndpoint | Error | Route+verb conflict across [ApiEndpoint] contracts (all parties; none generated)
TWE005 | Page | Error | [Page] Policy must be a const field reference (not string literal or nameof)
TWE006 | TypedId | Error | [TypedId] target must be a readonly partial record struct
TWE007 | ApiEndpoint | Error | Unknown or unresolvable HttpVerb (fail-closed; never defaults to Get)
TWE008 | ApiEndpoint | Error | FastEndpointSourceGenerator: ApiEndpointContractAssemblies empty, mistyped, or unmarked (silent-empty endpoint generation)
TWE009 | Page | Error | [Page] Navigable = true requires a static route and a literal bool (else silently missing from PageRegistry)
TWE010 | Page | Error | [Page] routes of one page that are the same Blazor route (primary, additional, or hand-written [Route]); no page surface generated
TWE011 | Page | Error | Conflicting [Page] route declaration: stacked [Page], non-literal additional route, or token type disagreeing with the primary route
TWE015 | ContractState | Error | ContractStateSourceGenerator: a [ContractState] contract cannot become an action set (shape, name clash, DraftRequests, or missing web-spa infrastructure)
TWE016 | Page | Error | [Nav] on a [Page] that is not Navigable = true
TWE017 | Page | Error | [Nav] on a [Page] whose primary route has a parameter
TWE018 | Page | Error | Two [Page] classes declare the same [Nav] Order within one navigation group
TWE019 | Page | Error | One [Page] class declares the same [Nav] group more than once
TWE020 | Page | Error | [Nav] group or Order argument is invalid (group must be an enum member annotated with [NavGroupIn], Order must be a compile-time int constant)
TWE021 | DomainModel | Error | DomainModelSourceGenerator: a class model that applies the TimeWarpDomain profile uses a shape the domain and EF mapping generators do not emit (records on, Pre/Post/guarded operations, generalization, a non-composition association, a missing or untyped «Id», invalid cross-model references or key exports, a multi-valued attribute, and the other first-cut rules)
TWE022 | DomainModel | Error | DomainModelSourceGenerator: a strict TimeWarpDomain model breaks the ownership matrix (missing or ambiguous owner, cycle, invalid recursive ownership, invalid composition part, navigable cross-aggregate end, or a delete tag the matrix does not allow)
SG001 | SourceGenerator | Warning | Shared source-generator log (resilience backstop)
SG002 | SourceGenerator | Warning | EnableApiEndpointGeneration true but FastEndpoints / BaseFastEndpoint missing
SG010 | SourceGenerator | Warning | TypedId BCL surface generation failed (resilience backstop, names the type)
SG011 | SourceGenerator | Warning | TypedId EF converter generation failed (resilience backstop)
