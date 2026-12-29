; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md
; Retired / reserved — do not reuse: TWA0005 (MVC verb vs [ApiRoute]; FastEndpoints take the verb
; from the contract), TWA0029 TWA0030 TWA0031 (server-offers agreement; replaced by typed
; availability flags and page-scoped actions).
;
; Split test: a rule that checks an Architecture concept (contracts, endpoints, aggregates,
; slices, Aspire, the template, FluentUI page structure, a TimeWarp domain base type) stays
; here. A rule that checks only C# file or name shape belongs in TimeWarp.SourceGenerators.
; TimeWarp.SourceGenerators 1.0.0-beta.13 reports the generic style rules with the same IDs:
; TWA0004, TWA0023, and TWA0038. TimeWarp.SourceGenerators reports TWA0053 and TWA0054
; (comment rules, timewarp-source-generators task 048). Do not reuse those IDs here. IDs stay TWA*.
; TimeWarp.SourceGenerators owns TWA0055 (override calls base). Do not reuse it here.
; Next free id: TWA0060 (across this project and timewarp-architecture-analyzers).
; History: task 486. Task 489-001 took TWA0047–TWA0049. Task 506 took TWA0050. Task 458-010 took TWA0051. Task 550 took TWA0052. Task 562-001 reserved TWA0053 and TWA0054. Task 567 took TWA0055. Task 573 took TWA0056. Task 631 took TWA0057. Task 706 moved the agent id rule to TWA0058.

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
TWA0002 | Design | Warning | ContractNullabilityValidatorAnalyzer: nullable property has a NotEmpty()/NotNull() presence rule
TWA0003 | Design | Warning | ContractNullabilityValidatorAnalyzer: required property has a fabricated empty-string default
TWA0006 | Design | Warning | EndpointCoverageAnalyzer: routed contract has no server endpoint
TWA0007 | Design | Warning | AspireResourceNameAnalyzer: Aspire resource name is not a ServiceNames constant value
TWA0008 | Design | Warning | TemplateConditionalTokenAnalyzer: comment or string contains a template-conditional token
TWA0009 | Design | Warning | SliceIsolationAnalyzer: slice references another product slice
TWA0010 | Design | Warning | TemplateFlagConstantsAnalyzer: directive uses a template flag missing from DefineConstants
TWA0011 | Design | Warning | AggregateInvariantsAnalyzer: aggregate root has no nested Invariants validator
TWA0012 | Design | Warning | AggregateInvariantsAnalyzer: nested Invariants validator is not private
TWA0013 | Design | Warning | EndpointAuthPostureAnalyzer: [ApiEndpoint] contract has no [EndpointAuthorize]/[EndpointAllowAnonymous] marker
TWA0014 | Design | Warning | EndpointAuthPostureAnalyzer: contract's auth posture is contradictory (both markers, or [EndpointAllowAnonymous] with IAuthApiRequest)
TWA0015 | Naming | Warning | FeatureFilenameGrammarAnalyzer: registered function segment pairs with the wrong layer
TWA0016 | Naming | Warning | FeatureFilenameGrammarAnalyzer: unregistered or mis-spelled function segment used as archetype
TWA0020 | Design | Warning | EndpointAuthPostureAnalyzer: [ApiEndpoint] combined with [ClientOnlyContract] (outer or nested)
TWA0021 | Security | Warning | MockAuthenticationRegistrationAnalyzer: mock auth DI registration outside MockAuthenticationRegistration
TWA0022 | Design | Warning | SpaMediatorSendAnalyzer: direct mediator Send in SPA client code instead of a generated ActionSet method
TWA0024 | Design | Warning | EndpointAuthorizePolicyAgreementAnalyzer: [EndpointAuthorize] Policy is not registered by this server
TWA0025 | Design | Warning | PageLocalMessageBarAnalyzer: FluentMessageBar or shared MessageBar with Error/Success intent outside the shell MessageBars host
TWA0026 | Design | Warning | ComponentSideEffectAnalyzer: component calls navigation / JS / API / HttpClient / storage-write / [SideEffectService] directly instead of dispatching an action
TWA0027 | Design | Warning | ComponentSideEffectAnalyzer: [DirectComponentSideEffect] opt-out has an empty reason
TWA0028 | Design | Warning | EnumerationMemberShapeAnalyzer: Enumeration subclass member is not a public static readonly field
TWA0032 | Design | Warning | DirectFluentTextAreaAnalyzer: raw FluentTextArea outside the shared components/forms/TextArea.razor
TWA0033 | Design | Warning | ReferenceableResourceAnalyzer: [ReferenceableResource] contract lacks a Search query, a typed-id item id, or a string label
TWA0034 | Design | Warning | ReferenceableResourceAnalyzer: two [ReferenceableResource] contracts share an @ prefix
TWA0035 | Design | Warning | OperationAttributeAnalyzer: routed contract request has no [Operation] or its Description is missing (TimeWarp.Contracts)
TWA0036 | Design | Warning | IsoDateRenderingAnalyzer: date or time rendered as text in a non-ISO 8601 shape
TWA0037 | Design | Warning | DirectFluentMessageBarAnalyzer: raw FluentMessageBar outside the shared components/MessageBar.razor and the shell MessageBars host
TWA0039 | Design | Error | ContractAgreementAnalyzer: aggregate root lacks a member of its operation group's I*Details interface, or the type disagrees
TWA0040 | Design | Error | ContractAgreementAnalyzer: Set<Name> command with one list has no Set<Name>(collection) mutation on the aggregate root
TWA0041 | Design | Error | ContractAgreementAnalyzer: query response member does not project from an aggregate root member (exact name, compatible type) and is not [Computed]; child classes and a projection wrapped in a response's one non-computed member are walked too; a response may widen a root T to T?
TWA0042 | Design | Warning | ContractAgreementAnalyzer: command in a rooted operation group matches no agreement check and has no [NotAggregate] reason
TWA0043 | Design | Warning | ContractAgreementAnalyzer: operation group has operations in the slice namespace of more than one aggregate root
TWA0044 | Design | Warning | ContractSpaAgreementAnalyzer: [Destructive] request and the SPA handler's ConfirmAsync override disagree (either direction)
TWA0045 | Design | Warning | ContractSpaAgreementAnalyzer: [CatalogAction] Permissions lack the sent contract's [EndpointAuthorize] Policy
TWA0046 | Design | Warning | ContractSpaAgreementAnalyzer: SPA handler on IWebServerApiService (or [ContractState]) sends a contract with no GetMockResponseFactory() and no [NoMockResponse(reason)]
TWA0047 | Design | Error | DetailsCopyAnalyzer: mutable I*Details response Clone returns this, so a TimeWarp.State snapshot shares the instance
TWA0048 | Design | Error | DetailsCopyAnalyzer: I*Details command or mutable response (or a containing type) is not partial, so From or Clone cannot be generated
TWA0049 | Design | Error | DetailsCopyAnalyzer: partial I*Details command has no parameterless constructor, so From is not generated
TWA0050 | Design | Error | ComponentLinkAnalyzer: component markup link (Href / href / To, NavLink, <a href>) navigates without a TimeWarp.State action
TWA0051 | Design | Warning | ApiRouteGrammarAnalyzer: [ApiRoute] template does not start with `api/` or has a segment that is not lowercase kebab or one whole parameter token
TWA0052 | Design | Warning | FormFieldCheckboxAnalyzer: FormField wraps a lone FluentCheckbox instead of using CheckboxField
TWA0056 | Design | Warning | GuidIdAnalyzer: Guid property, field or parameter named Id/…Id (or Guid collection named …Ids) is not a [TypedId] type and not [ExternalId(reason)], or [ExternalId] has an empty reason
TWA0057 | Design | Warning | TemplateFlagConstantsAnalyzer: compound template-flag directive condition is not wrapped whole in one pair of parentheses
TWA0058 | Design | Warning | AgentIdReferenceAnalyzer: agent-visible [CatalogAction] takes a [TypedId] (parameter or command property) that no [ReferenceableResource] list query returns and that is not [HandlerStamped(reason)]
TWA0059 | Design | Error | ServerHtmlAnalyzer: whole HTML pages belong in web-spa
