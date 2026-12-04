# Endpoint and schema text come from [Operation] and [Description] only

## Description

### Summary

OpenAPI summaries and descriptions stop reading XML doc comments. Operation text comes from
`[Operation]`. Contract property text comes from `[Description]`.

### Why

> Decision, Steven 2026-12-02: in C#, a comment is allowed only inside a file's Purpose,
> Design or Open Questions region. The rule is absolute. `///` XML doc comments are not an
> exception, in packed libraries or anywhere else. Text that a tool consumes (OpenAPI, CLI
> help, MCP tool lists) lives in an attribute, so there is one source of truth. Steven:
> "We don't want two sources of truth, we only want one." "yes make it absolute".
> The reader we optimize for is an agent that has the source. Purpose and Design say what a
> file is for and why it is the way it is. A comment beside a line is checked by nothing and
> can only match the code or be wrong.


Today the summary has three sources, first non-empty wins: `[Operation(Description = ...)]`,
`///` on the request, `///` on the outer `[ApiEndpoint]` class. The description comes only from
`///`. Property text comes from `///` through `open-api-member-documentation.cs`, which reads
the assembly's `.xml` file. The generator also takes each contract assembly's `.xml` as an
AdditionalFile, because the compiler does not attach XML docs to referenced assemblies on a
command-line build.

### What

- Bump the `TimeWarp.Contracts` pin to the version that has the long-description property
  (timewarp-contracts task 015).
- **Generator.** `fast-endpoint-emitter.cs`, `fast-endpoint-source-generator.cs`,
  `endpoint-documentation-resolver.cs`, `contract-documentation.cs`: summary is
  `[Operation].Description`, description is the new property. Remove both XML fallbacks, the
  AdditionalFile `.xml` pass and the host wiring that supplies it. The generated class no
  longer gets a `///` block.
- **Properties.** Schema and parameter descriptions come from
  `System.ComponentModel.DescriptionAttribute` on the property, with the same fallback to the
  same-named property on an implemented `I*Details` interface that
  `open-api-member-documentation.cs` has today. Remove the XML reader. Check whether
  FastEndpoints.OpenApi still copies a `///` summary onto a schema by itself; if it does, turn
  that off or state in Design why it cannot produce a second source.
- **Move the text.** For every contract, move the request and outer-class `///` text into
  `[Operation]`, and property `///` text into `[Description]`. Compare the OpenAPI document
  before and after: operation summaries, descriptions and property descriptions are unchanged
  except where two sources disagreed, and each such case is listed in the task notes.
- **Analyzer.** TWA0035 suggests `[Operation]`. Add or extend a diagnostic so a routed
  contract with no `[Operation(Description = ...)]` is reported, since there is no XML
  fallback any more. Take the next free id from the header if a new id is needed.
- **Skill.** Update `skills/tw-web-api-contracts` to say where operation and property text
  goes. Run `dev lint-skills`.
- Removing the `///` lines themselves from contract files belongs here for the lines that were
  moved, so the text never exists in two places.

### Waits on (other repos)

- timewarp-contracts task 015, released, so the pin can move

## Goal (implementer restatement)

OpenAPI text has one source per piece. An operation's summary is `[Operation].Description`, and
its long description is the new `[Operation].Details` (TimeWarp.Contracts 2.0.0-beta.36, task 015).
A schema property's or parameter's description is `[Description]` on the property, else the
same-named property on an interface the type implements. Nothing reads `///` any more: the
generator's XML fallbacks, the `.xml` AdditionalFile pass, the host targets that feed it, and the
runtime XML reader are deleted, and FastEndpoints.OpenApi's own XML lookup has no `.xml` beside an
assembly to read.

Acceptance:
- Contracts pin is 2.0.0-beta.36; the generated endpoint has no `///` block; summary and
  description come only from `[Operation]`.
- Property text comes only from `[Description]` with the interface fallback; the contracts
  generator's route members carry `[Description]` instead of `///`.
- Every contract's request/outer `///` is in `[Operation]` and every OpenAPI-visible property or
  type `///` is in `[Description]`, with the `///` line removed; the web-server OpenAPI document is
  compared before and after, and every difference is listed here.
- A routed contract (hosted or hand-served, not client-only) with no `[Operation(Description = ...)]` is a diagnostic.
- `tw-web-api-contracts` says where operation and property text goes; `dev lint-skills` passes.
- `dev build` is 0 warnings; generator and OpenAPI tests that cover the change pass.

## Checklist

- [x] Summary and description come only from `[Operation]`
- [x] Property descriptions come only from `[Description]`, with the interface fallback
- [x] The XML reader, both XML fallbacks and the AdditionalFile pass are gone
- [x] Every contract's text is moved, and the before/after OpenAPI comparison is in the notes
- [x] A routed contract with no operation description is a diagnostic
- [x] `tw-web-api-contracts` states the rule; `dev lint-skills` passes
- [x] `dev build` 0 warnings; `dev template-smoke` passes

## Review

- Round 1: Done
- Round 2: Done
## Notes

### How the text was moved

- The "before" endpoint text was read from the generated `*Endpoint.g.cs` files (the resolver's
  output), so `[Operation(Details = ...)]` carries exactly the description OpenAPI published.
  Request and outer-class `///` blocks were removed (26 blocks, 19 contracts gained `Details`).
- 417 property `<summary>` blocks became `[Description("...")]` with the same normalization the
  old reader used (`<see cref>` reduced to the last name segment, `<c>` unwrapped, lines joined).
  17 `/// <inheritdoc/>` property lines were removed: the interface property's `[Description]` is
  the fallback.
- 10 type-level summaries that the document published as a component `description` (responses,
  DTOs, `SignInMethod`) became a type-level `[Description]`.
- `///` on methods, constants, validators, static holder classes, interfaces and enum members was
  not read by OpenAPI and is left for the comment-rule tasks (562-004).
- The one `<example>` (`RequestAgentHumanLink.Command.HumanPrincipalId`) became
  `[Example("...")]`, a new attribute in foundation-contracts that foundation-server's
  `OpenApiExample` writes onto the schema.
- api-contracts had no `///` text to move.

### FastEndpoints' own XML lookup

FastEndpoints.OpenApi 9 reads `<assembly>.xml` beside every loaded assembly (operation summary and
remarks from the endpoint type, property summaries and examples) and has no option to turn that off.
`Directory.Build.props` removes `.xml` from `AllowedReferenceRelatedFileExtensions` and sets
`PublishDocumentationFiles=false`, and `Directory.Build.targets` keeps a non-packable project's own
`.xml` in obj. Checked after the build: web-server, api-server and web-server-integration-tests bins
hold no `.xml`. A packable library keeps its own `.xml` in its bin, because pack reads it there
(the first template-smoke run failed with NU5026 when every project stopped copying it).

### OpenAPI document, before and after

Web-server document from the in-process OpenAPI host (`OperationNamesHost`, every web-server
endpoint plus the public web routes), captured before any edit and after the change: 939 text
values compared (every `summary`, `description` and `examples` in the document). All 80 operation
summaries and all 42 operation descriptions are unchanged. 930 values are identical, 3 differ in
whitespace only, and 6 differ:

| Where | Before | After | Why |
|-------|--------|-------|-----|
| `GetAgentChatConfiguration_Response.privacyUrl` | none | "Link to the privacy policy, when set." | The `///` sat after `[SuppressMessage]`, so the compiler never attached it. `[Description]` works in that place |
| `GetAgentChatConfiguration_Response.supportUrl` | none | "Link to support." | Same |
| `SetXaiApiKey_Command` schema | "The new key. It is not returned." | none | Request-class text moved to `[Operation(Details)]`, which is the operation description |
| `SetUserXaiApiKey_Command` schema | "The new key. It is not returned." | none | Same |
| `CompleteAgentKeyRegistration_Command` schema | "Completes agent key registration by returning the signed challenge." | none | Same; the text is still the start of the operation description |
| `CompleteAgentTokenIssuance_Command` schema | "Completes agent token issuance by returning the signed challenge." | none | Same |

Whitespace only (FastEndpoints kept the `///` line breaks; `[Description]` is one line):
`RequestAgentHumanLink_Command.humanPrincipalId`, `FeedbackActivityEntry.authorPrincipalId`,
`GetCurrentSession_Response.permissions`.

The api-server endpoints were compared on the generated `s.Summary`/`s.Description` lines (identical,
both contracts) because its document test needs the Aspire app host.

### Where two sources disagreed

In each of these, `[Operation].Description` was the summary and a differently worded `///` summary
was published as the description. The `///` text is now `Details`, word for word, so the document
does not change. These are worth a wording pass, since several only restate the summary:

| Contract | `[Operation].Description` (summary) | Old `///` text, now `Details` |
|----------|-----------------------------------|------------------------------|
| GetPrincipal | Open one principal with its roles, agent scopes, and profile. | Open one principal with its roles and (permission-gated) profile. |
| ListPrincipals | List principals, optionally filtered by a search term and sorted. | List principals for admin role assignment. |
| SetPrincipalAgentScopes | Replace agent scopes granted on a principal. | Replace agent scopes granted directly on a principal. |
| SetPrincipalRoles | Replace the stored roles of a principal. | Replace stored roles for a principal. |
| GetRole | Get one role with its stored permission ids. | Get a role by its unique identifier for possible editing. |
| GetRoles | List roles, optionally filtered by a name search. | Get a list of roles for display only. |
| SetRoleAgentScopes | Replace a role's agent scopes. | Replace stored agent scopes for a role. |
| SetRolePermissions | Replace a role's permission ids. | Replace stored permission ids for a role. |
| ClearUserXaiApiKey | Clear the current user's xAI API key. | No body. The caller is the authenticated user. |
| ClearXaiApiKey | Clear the stored site xAI API key. | No body. The caller is the authenticated admin. |
| GetUserXaiApiKeyStatus | Read whether the current user's xAI API key is configured. | No parameters. The caller is the authenticated user. |
| GetXaiApiKeyStatus | Read whether the site xAI API key is configured. | No parameters. The caller is the authenticated admin. |
| SetUserXaiApiKey | Set or replace the current user's xAI API key. | The new key. It is not returned. |
| SetXaiApiKey | Set or replace the site xAI API key. | The new key. It is not returned. |

The six xAI-key contracts also had an outer-class `///` summary ("Clears the signed-in user's xAI API
key.", and so on) that the resolver never published, because the request summary won. It restated
`[Operation].Description` and was dropped. The five contracts with `<summary>` plus `<remarks>`
(ListFeedback, Start/CompleteAgentKeyRegistration, Start/CompleteAgentTokenIssuance) did not
disagree: the summary paraphrased the operation and the remarks carried the detail, and both are in
`Details` as before.

### TWA0035

TWA0035 already reported a hosted contract with no `[Operation(Description = ...)]`. It now uses
the routed gate (`TryGetRoutedRequest`: `[ApiRoute]`, not client-only), so a contract that a server
serves with a hand-written endpoint (the feedback attachment upload and download) is covered too.
No new id was needed.

## Results

OpenAPI text now has one source per piece. The FastEndpoint generator takes the summary from
`[Operation].Description` and the description from the new `[Operation].Details`
(TimeWarp.Contracts pinned to 2.0.0-beta.36). The generated endpoint no longer carries a `///`
block. Schema and parameter text comes from `[Description]`, with the `I*Details` interface fallback
(`OpenApiMemberDescription` replaces the XML reader), and the contracts generator's route members
carry `[Description]`. The resolver, `ContractDocumentation`, the AdditionalFile targets and their
host imports are deleted. Every web contract's `///` text moved word for word: 19 `Details`, 417
property and 10 type `[Description]` attributes, and one `[Example]` (a new foundation-contracts
attribute with an `OpenApiExample` transformer). FastEndpoints.OpenApi reads any `<assembly>.xml`
beside an assembly, so no `.xml` reaches a host or test bin any more. TWA0035 now covers every
routed contract, and `tw-web-api-contracts` says where the text goes. The web-server document is
unchanged except for the six schema-level differences and three whitespace-only differences listed
under Notes; all 80 operation summaries and 42 descriptions are identical.

Boy-scout: the audit's `package-pin-currency` failed on the dev-only TimeWarp.SourceGenerators pin
(beta.18, beta.19 released 2026-12-03). Taking beta.19 adds 1600+ TWA0023/TW0007 build errors, so
that work is task 566. `.editorconfig` holds the pin at beta.18 with a reason and that task id.

### How to validate

Smoke: `./bin/dev build`, then
`./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-operation-names-tests.cs`
and the generator summary tests; open a generated `*Endpoint.g.cs` under `artifacts/generated/web-server`.

Expect: the build has 0 warnings. The generated endpoint has no `///` and its `s.Summary` and
`s.Description` equal the contract's `[Operation]` `Description` and `Details`. `/openapi/v1.json`
on the web server shows the same summaries, descriptions and property descriptions as before (for
example `roles.create` request `name` reads "The role's display name." from `IRoleDetails`, and
`agent-human-links.request` `humanPrincipalId` still has its uuid example). No `.xml` is in
`source/container-apps/web/projects/web-server/bin/Release/net11.0`. A routed contract without
`[Operation(Description = ...)]` fails the build with TWA0035.

### Gates

- `./bin/dev build`: passed, 0 warnings, 0 errors (rerun after the Directory.Build.targets fix below: passed).
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/operation-attribute-analyzer-tests.cs`: 11/11 passed.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/fast-endpoint-source-generator-summary-tests.cs`: 6/6 passed.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/fast-endpoint-source-generator-more-tests.cs`: passed (3 of 3 classes, 0 failed).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-request-agent-human-link-tests.cs`: 2/2 passed.
- Covering tests for unedited production code (OpenApiOperationNames, OpenApiDescription, ContractsEmitter), one `./bin/dev test` run: `contracts-generator-route-tests.cs` and the 20 `web-server-integration-tests/open-api-*-tests.cs` files (21 files, 24 classes): 24 of 24 passed.
- None of these test files is a standalone runfile (no `#if !JARIBU_MULTI` guard); each ran through `./bin/dev test <file>`.
- `./bin/dev lint-skills`: passed (17 skills).
- `./bin/dev check-version`: source 2.0.0-beta.36 is new, no bump needed.
- `./bin/dev template-smoke`: first run failed with NU5026 (pack needs a packable project's own `.xml` in its bin). Fixed by keeping `CopyDocumentationFileToOutputDirectory=false` for non-packable projects only (Directory.Build.targets); rerun: SUCCEEDED.
- `ganda repo audit`: 44 passed, 0 failed, 0 warnings (after the `package-pin-currency.hold` above).

### Review

Round 1, effort 3, roster general (one reviewer). Counts: bug 0, suggestion 0, nit 0; open 0, fixed 0, wontfix 0. Disposition: clean. The implementer restatement matches the task (no misread). Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

Round 2, effort 3, roster general (one reviewer). Counts: bug 0, suggestion 0, nit 0; open 0, fixed 0, wontfix 0. Disposition: clean. Re-checked the text path and the ContractsGenerator fixture fix; the implementer restatement still matches the task (no misread). Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

2026-12-04: CI fix pass. `ci (fast)` failed 2 of 178 sourcegenerator tests (CS0234/CS0012): the generated `[System.ComponentModel.Description]` needs `System.ComponentModel.Primitives` and the `System.Runtime` facade, which the ContractsGenerator test compilation did not reference. Fixture-only fix in `contracts-generator-test-fixture.cs`; sourcegenerator tests now 178/178.

2026-12-04: PR #756 reported no checks because it conflicted with master (kanban land commits on this task file). Merged `origin/master` (kanban-only changes), kept this branch's task file.

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-02)
- Implemented: ganda task work implement node (2026-12-04). Filed task 566 for the
  TimeWarp.SourceGenerators beta.19 adoption the audit asked for.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session bbfa786a-2beb-462b-aae0-465bf902b8d7, max-turns 500, Done — 2026-12-04T00:58:34Z
- Review: grok session 66b6398f-91a0-4798-91d1-cfd183fe7751 (ganda 2986472), 2026-12-04. Effort 3, roster general, round 1, disposition clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 66b6398f-91a0-4798-91d1-cfd183fe7751, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-04T01:11:31Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session eb2661e8-8e59-4529-9051-306705ae72c0, max-turns 500, Done — 2026-12-04T01:36:51Z
- Review: grok session 5e927e44-b927-469a-8890-082b31433bd0 (ganda 3110317), 2026-12-04. Effort 3, roster general, round 2, disposition clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 5e927e44-b927-469a-8890-082b31433bd0, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-04T01:41:33Z

## Parked

2026-12-04 at merge: PR #756 CI is red; refusing merge. check 'ci (fast)' (run 47242380132) concluded failure.

No failing command output.
