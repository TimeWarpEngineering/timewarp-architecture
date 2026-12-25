# RR-analyzers-12 by grok-4.7 (reviewer-grok)

I'll judge only RR-analyzers-12 against the review standard, the finding's evidence, and the cited code.

The finding is an Opportunity about stale analyzer docs. I'll check the cited files in master against the trigger, impact, and proposed fix.

The finding lists six stale texts. I'll read each cited file and check whether a later rule or generator already contradicts it.

RR-analyzers-12 Revise

The stale descriptions, the dead TWA0001 link, and the two generator notes are real. The sentence that an empty Shipped file makes the release check blind to a change or a removal does not hold, and moving the beta rules into Shipped is the wrong fix.

Trigger, produced. `timewarp-architecture-convention-analyzers.csproj:6` still says `TWA0002–TWA0056`. `TemplateFlagConstantsAnalyzer.ParenthesesDiagnosticId` is `TWA0057` (`template-flag-constants-analyzer.cs:37`), and that id is the last row of that project's `AnalyzerReleases.Unshipped.md`. The same description names only `TWA0004`, `TWA0023`, and `TWA0038` as reported elsewhere. The Unshipped header says `TimeWarp.SourceGenerators` also reports `TWA0053` and `TWA0054`, and those ids are absent from this project's rule table. `timewarp-architecture-analyzers.csproj:6` names FastEndpoint, Page, StateAccess, ActionRoster, ContractState, the mock-factory registry, TypedId, and ingress prefixes. `DomainModelSourceGenerator`, `EntityTypeConfigurationSourceGenerator`, and `ResourceReferenceRegistryGenerator` (`[Generator]` at `resource-reference-registry-generator.cs:20`) are in that assembly and are not named.

The `helpLinkUri` at `partial-class-declaration-analyzer.cs:43` and the same URL at `AnalyzerReleases.Unshipped.md:12` point at `Documentation/Analyzers/TWA0001.md`. That path is not in this tree. It is the only `helpLinkUri` under `source/analyzers`. `equatable-array.cs:8` says the contract-state generator is the only user. `DomainModelReader` constructs `EquatableArray`, and both domain and EF emitters read those models (`domain-model-model.cs:1-9`). `fast-endpoint-source-generator.md:53` shows `Get(GetWeatherForecasts.Query.RouteTemplate)` under Generated Endpoint. `fast-endpoint-emitter.cs:83` writes `{{HttpVerb}}("{{Route}}")`, and `Route` is `ApiRouteTemplate.ServerTemplate` of the attribute text (`endpoint-metadata.cs:201`). The contracts emitter still emits a `RouteTemplate` constant (`contracts-emitter.cs:77`), so that call would compile. It is the sample of a different shape than the endpoint generator emits.

Both `AnalyzerReleases.Shipped.md` files are the two header lines. The packages are packable at `2.0.0-beta.47` (`source/Directory.Build.props:24`, `source/analyzers/Directory.Build.props:9`). `Microsoft.CodeAnalysis.Analyzers` 5.13.0, referenced by both projects, adds `AnalyzerReleases.Shipped.md` and `AnalyzerReleases.Unshipped.md` as additional files when they exist (package `buildTransitive/Microsoft.CodeAnalysis.Analyzers.targets`, the two `ItemGroup`s at the end of the file). Every current id is in an Unshipped table. RS2001 requires the descriptor's category, default severity, and enabled-by-default to match that row, including a rule that exists only in Unshipped. RS2002 reports an Unshipped row whose diagnostic is gone. RS2003, the removed-shipped-rule check, applies to ids listed in Shipped. Release tracking covers category, severity, and enabled-by-default. Message text and help links stay outside it when Shipped has rows.

Counterexamples. A severity edit that leaves the Unshipped row stale is still RS2001. Deleting a rule and leaving its row is still RS2002. The endpoint sample is a wrong picture of generated `Configure`, and it is valid C# against the contract constant.

The stated impact matches the dead help link and the descriptions that omit live rules and generators. It leaves out the equatable-array note and the endpoint sample. The release-check sentence overstates what an empty Shipped file disables.

Dropping the id range and the generator list is the small fix: the next id or generator cannot leave the sentence behind. Remove both copies of the dead URL. Correct the Design line and the sample. Leave the rules in Unshipped while the version is a beta, and say that in the Shipped header. Moving them now would freeze category and severity for every later beta. A help-link test covers the one `helpLinkUri`. The deleted lists need no second copy.

Corrected claim: Opportunity. Drift: the two package descriptions, the TWA0001 help link, and two generator notes are out of date.

Trigger (produced). A new convention id or generator is added in this repo, and the NuGet descriptions are separate sentences. `TWA0057` is already in the convention analyzer and outside `TWA0002–TWA0056`. The domain-model, EF mapping, and resource-reference generators are already in the generators assembly and outside its description. The TWA0001 help link and the endpoint sample are already wrong in this tree.

Impact. The published descriptions omit live rules and generators. The TWA0001 help link opens a missing page. The equatable-array note and the endpoint sample describe a shape the generators do not emit. Release tracking still checks each Unshipped row. An empty Shipped file means a same-edit row update, or deleting a rule and its row together, leaves no versioned Changed or Removed record.

Fix. Drop the id range and the generator list from the two descriptions. Remove the `helpLinkUri` and the Unshipped copy of that URL. Say in `equatable-array.cs` that the domain-model and EF mapping generators use it as well. Show the generated `Configure` call as the verb and the quoted route. In each Shipped header, say the rules stay in Unshipped for this beta.

Recurrence. One test that every `helpLinkUri` path exists in the repository.

Status: complete
