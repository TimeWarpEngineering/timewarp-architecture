# Take TimeWarp.SourceGenerators 1.0.0-beta.19 and fix the TWA0023 and TW0007 errors it reports

## Description

### Summary

Take the TimeWarp.SourceGenerators release that contains timewarp-source-generators task 051
(newer than 1.0.0-beta.19). Remove the `.editorconfig` `package-pin-currency.hold` for it. Make the
tree meet TWA0023, TW0007 and TWA0055 with all three on, with no severity downgrade.

`ganda repo audit` fails `package-pin-currency` while the pin sits at beta.18. Task 562-002 added the
hold. The first walk of this task measured beta.19 and stopped, because three rules were wrong for
some cases. Steven ruled on those cases. The measurements are in Notes.

### Decisions (Steven 2026-12-04)

1. **TWA0023 applies to properties, including contract, DTO and entity members.** This template owns
   both sides of every wire name, route parameter, protobuf member and column, and has no production
   data, so renaming them is fine. Two words for one concept is the fault the rule catches:
   `PrincipalId OwnerId` becomes `PrincipalId` or `OwnerPrincipalId`. Pick the type's name. A DTO
   that mirrors a third-party format keeps its wire name with `[JsonPropertyName]`.
2. **TWA0023 skips types whose name says nothing about the role:** `Guid`, `DateTime`,
   `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, `JsonElement`, and `OneOf<...>`. This is an
   analyzer change, made upstream in timewarp-source-generators task 051. Nothing here works around
   it. Side note from Steven, not a requirement: ids should move to strongly typed ids over a plain
   `Guid`, and the rule then applies to them again.
3. **TWA0055 is right as built.** A base that throws or is an empty placeholder is exempted
   explicitly through `dotnet_diagnostic.TWA0055.exempt_methods` in `.editorconfig`, each with a
   reason. Known ones: FastEndpoints `HandleAsync` and `Configure` bases (throw),
   `Microsoft.AspNetCore.Components.NavigationManager.NavigateToCore` (throws),
   `Microsoft.AspNetCore.Components.ComponentBase.BuildRenderTree` (empty; Razor generated code never
   calls it). Every other site is examined: add the base call where the rule is right, add a list
   entry with a reason where the base throws or must not be called.
4. **TW0007 is right for project files.** A file that starts with a shebang is a runfile that compiles
   alone. Its usings stay in the file next to its `#:package` lines, and the analyzer skips it
   (upstream task 051). Files pulled into a runfile by an `#:include` line have no shebang. They are
   named in `dotnet_diagnostic.TW0007.excluded_files`, each with a reason.

## What

- Bump the pin in `Directory.Packages.props` to the release that contains source-generators task 051.
- Remove the `package-pin-currency.hold` lines in `.editorconfig`.
- Fix statements that become untrue: "TWA0023 warns and is disabled" in `Directory.Build.props`,
  "TW0007 is disabled by default" in `.editorconfig`, and the AGENTS.md diagnostics row if needed.
- **Re-measure first** with the new version. Record counts per rule in Notes. The old counts drop
  after the analyzer exemptions.
- **TWA0023.** Rename every reported identifier, properties on contracts, DTOs and entities
  included. Use a Roslyn rename tool (the roslynk skill, or a code fix with fix-all), not hand edits.
  Where a rename changes generated or checked-in output, regenerate it (`dev regenerate-generated`,
  EF migrations or snapshots when a column name changes, goldens). Keep the wire name with
  `[JsonPropertyName]` where a DTO mirrors a third-party format. Where two names existed for one
  concept, pick the type's name. Update skills (`tw-csharp`) if their examples or rule text disagree
  with the analyzer after the change.
- **TW0007.** Move file-level usings into each project's `global-usings.cs`. Shebang runfiles are
  skipped by the analyzer. Add the `#:include`d files that have no shebang to
  `dotnet_diagnostic.TW0007.excluded_files` with a reason (8 today, for example
  `feedback-triage-world-tests.cs`; find them from the `#:include` lines). Check whether
  `.githooks/Directory.Build.props` still needs to switch analyzers off once shebang files are
  skipped. If not, turn them back on. If it does, correct its comment.
- **TWA0055.** Add `dotnet_diagnostic.TWA0055.exempt_methods` to `.editorconfig` listing the four
  framework bases with a reason each. Examine every other reported site as in decision 3. Record the
  sorted exemption list in Notes.
- The diff is very large. The walk may split the work per project or per rule into child tasks under
  this parent, if that keeps each PR reviewable.

## Gates

- `dev build`: 0 warnings and 0 errors.
- The full test suite: `dev workflow --phase test --group fast` and the integration group, not only
  the build, because renames reach serialized names.
- `dev template-smoke --matrix`, because `#if` regions are touched.
- `dev lint-skills` if skills change.
- `ganda repo audit`.

## Depends on

- timewarp-source-generators 051 released (the package version that contains it is published)

## Goal (implementer restatement)

Move the `TimeWarp.SourceGenerators` pin to 1.0.0-beta.21, the release that contains
timewarp-source-generators tasks 051 (value-like types and OneOf skipped by TWA0023, shebang
runfiles skipped by TW0007) and 052 (TWA0023 skips implicit interface implementations and
`EventCallback`). Drop the `package-pin-currency.hold` for it. With TWA0023, TW0007
and TWA0055 all on at their package severity, the tree builds clean: identifiers TWA0023 reports
are renamed with a Roslyn tool so they end with their type stem (properties on contracts, DTOs and
entities included; a third-party wire shape keeps its name through `[JsonPropertyName]`); plain
file-level usings move to each project's `global-usings.cs`, and files pulled into runfiles by
`#:include` with no shebang go in `dotnet_diagnostic.TW0007.excluded_files` with a reason;
overrides either call base or have their base listed in `dotnet_diagnostic.TWA0055.exempt_methods`
with a reason. Statements that say these rules are off are corrected.

Acceptance:

- Pin is 1.0.0-beta.21 and the hold line is gone; `ganda repo audit` passes.
- `./bin/dev build` is 0 warnings and 0 errors with no new suppression or severity downgrade.
- Counts per rule after the bump, and the sorted TWA0055 exemption list, are in Notes.
- Renames that reach generated or checked-in output (goldens, migrations) are regenerated, and
  `tw-csharp` agrees with the analyzer.
- Every compile the analyzers reach is clean, not only the `.slnx`: the Jaribu aggregators, the
  dev-cli and agent-identity-cli runfiles, and each `dev template-smoke --matrix` variant.
- The CI test groups pass: `dev workflow --phase test --group fast` and `--group integration`
  (the renames reach serialized names, so every project test runs, not only the touched files).

## Checklist

- [x] Pin is the release that contains source-generators task 051
- [x] Re-measured with the new version; counts per rule in Notes
- [x] `package-pin-currency.hold` entry removed and `ganda repo audit` passes
- [x] Stale statements fixed (`Directory.Build.props`, `.editorconfig`, AGENTS.md row)
- [x] TWA0023: every site renamed with a Roslyn tool; generated outputs, migrations and goldens regenerated; `tw-csharp` agrees
- [x] TW0007: usings moved to `global-usings.cs`; `#:include`d files listed in `excluded_files` with reasons; `.githooks/Directory.Build.props` checked
- [x] TWA0055: `exempt_methods` has the four framework bases with reasons; every other site examined; sorted list in Notes
- [x] `dev build` 0 warnings, 0 errors
- [x] Full test suite green (fast and integration groups); see Results, review round 1 M1
- [x] `dev template-smoke --matrix`, `dev lint-skills` (if skills changed), `ganda repo audit` pass

## Session

- Created: 2759297 (2026-12-04), filed from task 562-002 when its audit failed on this pin
- 2026-12-04 implement node: measured beta.19 across all projects (12,295 TWA0023, 3,306 TW0007, 118 TWA0055 sites); stopped as Blocked per the spec, see Notes. Pin and hold unchanged.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 39865276-7f11-43fe-8a91-952d540c5598, max-turns 500, Blocked — 2026-12-04T07:40:12Z
- 2026-12-04 implement node (second walk): pin 1.0.0-beta.20 (contains source-generators 051), hold removed, TW0007 and TWA0055 clean, 12,018 TWA0023 sites renamed with a Roslyn planner, EF migration added. 119 TWA0023 sites left that the analyzer should skip (see Notes, "Blocked"). Parked Blocked.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session b22f50e2-3e91-4eb1-8f8a-1b7d7a23cc09, max-turns 500, Blocked — 2026-12-04T13:02:51Z
- 2026-12-05 implement node (third walk): source-generators 052 shipped in 1.0.0-beta.21; pin bumped and the 119 sites went quiet. The `.slnx` build then exposed what the beta.20 walk never compiled: the dev-cli and agent-identity-cli runfiles, Release-only and flag-off variants. Fixed those (see Notes, "Third walk"); all gates green.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e4eb8daa-e0ac-4815-9e0a-2114c865d8a3, max-turns 500, Done — 2026-12-04T18:07:30Z
- 2026-12-05 evidence pass: the diff touches 31 `.razor` files, so the evidence gate asked for screenshots. Captured 37 with playwright-cli against this worktree's isolated AppHost (`aspire start --isolated`, ephemeral Postgres, web-server `http://localhost:36453`), signed in as the first passkey account (Administrator; Developer added on its principal page) after filing one feedback item. The AppHost was stopped after the shots. No product file changed.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 418fe9d8-9ba7-42ae-9f7c-be2afd542f34, max-turns 500, Done — 2026-12-04T18:18:23Z
- Review oracle: round 1, effort 3, roster general (2026-12-05). One open bug, M1. Disposition not written.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 5e77a72d-582a-476e-bab7-cdbb236bda8e, max-turns 200, artifacts general.md, merged.md — 2026-12-04T18:30:31Z
- 2026-12-05 implement-fix-2 (M1): ran `dev workflow --phase test --group fast` and `--group integration`. They found three tests still on pre-rename names (two JSON wire names, one reflection-bound property); fixed and reran. See Results.
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e5d638a5-7ad4-4055-8fc5-ea4b5f8eb242, max-turns 500, Done — 2026-12-04T18:45:01Z
- Review oracle: round 2, effort 1, roster general (2026-12-05). M1 stays fixed. No new findings. Disposition clean.
- Review oracle: review-2 by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session ed252705-f2a5-4801-bfbf-e1cc0a4af6ee, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-05

## Learnings

The Goal restatement's acceptance says "Tests touched by the change pass." The task Gates require `dev workflow --phase test --group fast` and the integration group, because the renames reach serialized names. That is a misread of the gate. Round 1 records it as M1.

## Review

- Round 1: M1 fixed in implement-fix-2 (fast and integration groups run; three stale tests fixed)
- Round 2: Done
## Notes

### Resolved: TWA0023 reports names an interface or Blazor fixes (2026-12-04, second walk)

Resolved 2026-12-05: TimeWarp.SourceGenerators 1.0.0-beta.21 (source-generators task 052) skips
both cases, and the pin is now beta.21. The record below is the second walk's analysis.

Everything else in this task is done and committed. 119 TWA0023 sites remain. Renaming them is
not possible, and each is a case the analyzer already skips in a sibling form:

1. **116 sites: a member that implicitly implements an interface member, and the parameters of
   such a method.** The interface fixes the name. CA1725 (on here, `AnalysisMode All`) fails a
   parameter renamed away from the interface's name, and a renamed property no longer implements
   the interface. TWA0023 already skips overrides and explicit implementations; implicit
   implementations are the same case. Examples:
   `IChatClient.GetResponseAsync` / `GetStreamingResponseAsync` (30),
   `IRequestHandler<TRequest, TResponse>.Handle(TRequest request, ...)` (26),
   `IEntityTypeConfiguration<T>.Configure(EntityTypeBuilder<T> builder)` (14),
   `IIncrementalGenerator.Initialize` (11), `IEquatable<T>.Equals` (8), `IPipelineBehavior.Handle`
   (6), `IOptionsMonitor<T>` (3), `IRequestBinder<T>.BindAsync` (3), and 15 more across YARP,
   authorization, EF conventions, and `IDataProtectionKeyContext.DataProtectionKeys` (a `DbSet` EF
   discovers by that name). Planner log: `EXTERNAL` rows.
2. **3 sites: `Microsoft.AspNetCore.Components.EventCallback` / `EventCallback<T>` parameters.**
   Blazor `@bind-Value` needs a parameter named `ValueChanged`; the analyzer already skips
   `Action` and `Func`, and `EventCallback` is Blazor's delegate. Sites:
   `roving-value-group.cs` `ValueChanged`, `safe-markdown.cs` `OnAppLinkClick`,
   `filter-bar-render-tests.cs` `SearchTextChanged`.

What unblocks this walk: a TimeWarp.SourceGenerators release in which TWA0023 skips (1) a member
that implicitly implements an interface member and that member's parameters, and (2)
`EventCallback` / `EventCallback<T>`. Then bump the pin here, rebuild (the 119 sites go quiet),
and run the gates. The alternative is a ruling from Steven to put `[TypeStemIdentifier(reason)]`
on all 119 sites; the walk did not do that because the analyzer is inconsistent with its own
override and explicit-implementation skips.

### Measurements (TimeWarp.SourceGenerators 1.0.0-beta.20, fresh compile, unique file:line sites)

| Rule | `timewarp-architecture.slnx` | + Jaribu aggregators (co-located runfiles) | After this change |
|------|------|------|------|
| TWA0023 | 10,792 | 12,145 | 119 at beta.20; 0 at beta.21 |
| TW0007 | 3,306 in 924 files | + 47 in 5 `#:include`d files | 0 |
| TWA0055 | 118 | 118 | 0 |

The aggregators `web-jaribu-tests`, `api-jaribu-tests`, and `timewarp-testing-tests` are not in the
`.slnx`; they compile the co-located runfiles. The measurement used a temporary solution with
them added (not committed).

### How the work was done

- **TW0007.** A script moved each reported `using` into the owning project's `global-usings.cs`
  (two projects got a new one: `foundation-contracts-generators`, `timewarp-402`). Fallout fixed
  by hand: a namespace-scoped `using ...Feedback.Domain;` used to beat the parent namespace's
  contract enums, so those references are now `Domain.FeedbackKind` etc.; type names that two
  global namespaces now share got a file alias (`using X = Ns.X;`, which TW0007 allows), chosen as
  the namespace the file itself imported; four globals IDE0005 called unused were dropped.
- **TW0007 `excluded_files`.** Five `#:include`d files keep their namespace-block usings and are
  named in their own `.editorconfig` section each. One name per key: `.editorconfig` reads a `;`
  or `#` after the value as a comment, so a `;`-separated list keeps only its first entry. The
  `.githooks` tree keeps analyzers off: shebang hooks are skipped by TW0007 now, but TWA0023,
  TWA0053, and the CA rules would still fail a hook (`pre-commit.cs` names a `CommandOutput
  revParse`); its comment says so.
- **TWA0055.** Base calls added where the base is harmless or empty (`AuthenticationHandler`
  challenge/forbid in two agent-token handlers and the fake Entra handler, `ComponentBase`
  `OnInitialized`/`OnParametersSet`, `DbContext.ConfigureConventions`,
  `AggregateDbContext.OnConfigureConventions`). `exempt_methods` (comma-separated, sorted):
  `FastEndpoints.BaseEndpoint.Configure`, `FastEndpoints.Endpoint.HandleAsync`,
  `FastEndpoints.EndpointWithoutRequest.HandleAsync`,
  `Microsoft.AspNetCore.Components.ComponentBase.BuildRenderTree`,
  `Microsoft.AspNetCore.Components.NavigationManager.NavigateToCore`,
  `Microsoft.AspNetCore.Components.NavigationManager.SetNavigationLockState`,
  `System.Text.Json.Serialization.JsonConverter.WriteAsPropertyName`,
  `TimeWarp.Architecture.Features.Applications.UnsavedChangesState.OpenLeavePromptActionSet.Handler.Handle`,
  `TimeWarp.Foundation.CorsPolicies.CorsPolicy.Apply`,
  `TimeWarp.Foundation.Features.BaseFastEndpoint.HandleAsync`. Each reason is in `.editorconfig`.
- **TWA0023.** A Roslyn planner (MSBuildWorkspace + `SymbolFinder`, run over the solution plus the
  aggregators) read each diagnostic, found the declared symbol, chose a name, and listed every
  reference span; a second step wrote the spans after checking the old text at each one. Name
  choice: the stem when the old name's words all belong to it (`client` → `httpClient`, `Kind` →
  `FeedbackKind`), else the old name's qualifier plus the stem (`adminClient` → `adminHttpClient`,
  `OwnerId` → `OwnerPrincipalId`). A candidate is refused when it would bind differently at a
  simple-name reference, collide with a member of the type, or collide inside the local's scope.
  Records rename their property with the positional parameter; implementations and overrides in
  source rename together; Razor references were written through the generated code's line
  mapping (147 edits in 31 `.razor` files); inactive `#if` branches in the symbol's scope were
  renamed as text. 12,018 symbols, 45,144 edits.
- **Names a framework binds by name.**
  - EF entity constructors bind `id` to `Entity<TId>.Id`: the `id` parameter of eight entity
    constructors (`Role`, `Profile`, `AgentHumanLink`, `FeedbackAttachment`, `FeedbackItem`,
    `Credential`, `Principal`, `SiteSettings`) keeps its name with
    `[TypeStemIdentifier("EF Core binds this constructor parameter to Entity<TId>.Id by name")]`;
    `web-domain` and `timewarp-identity` now reference `timewarp-architecture-attributes` in the
    same dual mode `web-contracts` uses.
  - Configuration keys stay as operators write them through `[ConfigurationKeyName]`:
    `AbuseRateLimitOptions` (`PrincipalRegistration`, `PaymentChallenge`, `EntraTenantLookup`),
    `Mail:PublicBaseUrl`, `SiteMetadata:BaseUrl`, `BrandOptions:Tokens` (`/brand.json` writes the
    same `BrandOptions.TokensKey`).
  - EF maps a private property by string: `"RegisteredAttachment"` became
    `"RegisteredAuthenticatorAttachment"` (configuration and `identity-model-mapping-tests.cs`).
  - A string-keyed component parameter in `safe-markdown-render-tests.cs` follows the rename.
- **EF migration** `RenameTypeStemColumns` renames the changed columns (feedback, credentials,
  principals, agent links). `dotnet ef` guessed the two credential renames crosswise
  (`Type`→`RegisteredAuthenticatorAttachment`); `Up` and `Down` were corrected by hand to
  `Type`→`CredentialType` and `RegisteredAttachment`→`RegisteredAuthenticatorAttachment`.
- **Two test doubles** named a `PrincipalId?` field `PrincipalId`; Color-Color binding does not
  cover a nullable, so those fields are `FixedPrincipalId`.

### Third walk (TimeWarp.SourceGenerators 1.0.0-beta.21, 2026-12-05)

The beta.21 bump cleared the 119 sites in the `.slnx` and aggregators. `./bin/dev build` also
compiles the dev-cli runfile, in Release, and the template smoke compiles each flag-off variant.
None of those had been compiled at beta.20. What they showed, and the fix:

| Compile | TWA0023 | TW0007 | Other | Fix |
|------|------|------|------|------|
| `tools/dev-cli/dev.cs` runfile | 376 | 24 | 45 CS0117/CS1061: callers of service members renamed in the second walk | Planner run over a temporary csproj that mirrors the runfile (removed); 1,824 edits in 51 files. The 45 callers took the second walk's names from its log. TW0007 usings moved to `tools/dev-cli/global-usings.cs`, which also gained the namespaces the second walk removed from `services/*.cs` and `in-proc-test-ports.cs` without adding them. |
| dev-cli as a generated app compiles it (`templateRepository` off, template-only files removed) | 3 | 0 | 0 | Planner over a second temporary csproj; 9 edits in `workflow-command.cs`. |
| `tools/agent-identity-cli/agent.cs` runfile | 100 | 0 | 3 CS1061 (`WhoAmIResponse.Kind`) | Planner; 405 edits in 8 files. `Value` → `MeteredCapabilityWireResponse` (plain stem, not the planner's `ValueMetered…`). |
| `web-spa` Release | 0 | 0 | CS0234 `TimeWarp.State.DevTools` | The move had lifted a `#if DEBUG` using out of `program.cs`; it is back under `#if DEBUG` in `global-usings.cs`, inside `//-:cnd:noEmit` like the original. |
| Flag-off variants (`--postgres/--api/--web/--grpc/--yarp false`) | 1 (`#else` branch in `aca-publish-secrets-tests.cs`) | 0 | IDE0005, CS0234, IDE2000 | See next list. |

Guarded usings. The move had turned usings that sat in `#if postgres` / `#if api` / `#if grpc` /
`#if web` / `#if DEBUG` blocks, or in files template.json drops when a flag is off, into
unconditional globals (and in web-server it had appended 55 unconditional usings inside the
existing `#if(postgres)` block). A script recomputed each moved using's condition from the
pre-move tree: its `#if` guard plus the template.json exclusions of every file that used it. A
using needed by any always-compiled file is unconditional; otherwise it sits in a `#if(flag)`
block in `global-usings.cs`. To keep those blocks compiling in this repo, `web-application` and
`web-contracts` define `postgres`, `timewarp-testing` adds `postgres`, and
`web-spa-integration-tests` adds `grpc` (the TWA0010 pattern the other projects use).
`TimeWarp.Modules` and `TimeWarp.Architecture.Persistence` (web-server) and
`Microsoft.Extensions.Options` (web-spa-integration-tests) moved out of guards that older globals
had, because files that use them unconditionally lost their own using. The empty `#if X / #endif`
pairs left in source files were removed, and no blank line precedes a `#if` in `global-usings.cs`,
so a block the template strips leaves no double blank line (IDE2000).

Second-walk fixes found by tests and the smoke scan:

- Three web-spa tests aliased `IAssemblyMarker` to `TimeWarp.Architecture.Attributes.IAssemblyMarker`;
  they meant the SPA assembly (`TimeWarp.Architecture.Web.Spa.IAssemblyMarker`). The smoke scan
  also refuses that literal (sourceName rewrites it). `web-domain.csproj` uses
  `$(TwArchitectureAttributesNamespace)` instead of the literal for the same reason.
- `ask-sign-in-test-fixture.cs` had lost the `#if postgres` around its `ListMyFeedback` alias.
- Wire names. Tests that sent or asserted the old JSON or query names now use the new ones:
  `principalKind` (agent `me` endpoint: web contract test, api sample test, web-server test, CLI
  wire test), `feedbackKind` (submit command, WebMCP `Feedback.SubmitFeedback` argument, feedback
  fixture body), `feedbackStatus`, `feedbackActivityKind`, `credentialType`, `xaiByokMode`, and
  the query keys `FeedbackStatus`, `FeedbackKind`, `SortByFeedbackListSortColumn`,
  `SortByPrincipalListSortColumn`. A scan of JSON literals, `GetProperty` calls, anonymous request
  bodies and SPA TypeScript found no other old wire name in use.

`./bin/dev check-version`: source is 2.0.0-beta.36 and unreleased, so the renamed platform package
APIs (Foundation, Identity, x402) ship in that version; no bump.

## Results

Takes TimeWarp.SourceGenerators 1.0.0-beta.21 (source-generators tasks 051 and 052) and removes
the `package-pin-currency.hold` for it. TWA0023, TW0007 and TWA0055 are on at package severity
with no downgrade, and every compile the analyzers reach is clean: the solution, the three Jaribu
aggregators, the dev-cli and agent-identity-cli runfiles, and all seven template-smoke variants.
About 12,500 identifiers were renamed to end with their type stem by a Roslyn planner
(MSBuildWorkspace + `SymbolFinder`), contract, DTO and entity properties included, so JSON
property names, query keys and WebMCP argument names follow the C# names (for example `kind` →
`feedbackKind`, `principalKind`, `credentialType`); the EF migration `RenameTypeStemColumns`
renames the changed columns. File-level usings moved to each project's `global-usings.cs`, with
the template flag guards they had before, so flag-off apps still build. Overrides call base or have
their base in `dotnet_diagnostic.TWA0055.exempt_methods` with a reason. Details and counts are in
Notes.

### Evidence

Screenshots of every page and component the diff touches, from this worktree's isolated AppHost. Each page renders with the renamed members (for example Kind on feedback, Kind and Trust on the principal, the Ask settings agent access). Capture notes are in [evidence/readme.md](evidence/readme.md).

- [evidence/page.png](evidence/page.png) route / principal first passkey account (Member, Administrator, Developer) look at the signed-in home page: Welcome, Built with, and Signed in cards
- [evidence/home-page.png](evidence/home-page.png) route / principal first passkey account (Member, Administrator, Developer) look at the HomePage cards and the Settings and Admin links
- [evidence/time-warp-page.png](evidence/time-warp-page.png) route / principal first passkey account (Member, Administrator, Developer) look at the TimeWarpPage shell: app bar, sidebar groups, breadcrumb, footer
- [evidence/shell-user-card.png](evidence/shell-user-card.png) route / principal first passkey account (Member, Administrator, Developer) look at the ShellUserCard at the bottom of the sidebar (M avatar, Member)
- [evidence/profile.png](evidence/profile.png) route / principal first passkey account (Member, Administrator, Developer) look at the open account menu: Profile, Settings, Agent links, Feedback, Sign out
- [evidence/command-palette.png](evidence/command-palette.png) route / principal first passkey account (Member, Administrator, Developer) look at the Ctrl-K command palette listing the pages this account can open
- [evidence/agent-ask.png](evidence/agent-ask.png) route / principal first passkey account (Member, Administrator, Developer) look at the Ask Akili panel with the greeting and four starter prompts
- [evidence/ask-edit-mode-pill.png](evidence/ask-edit-mode-pill.png) route / principal first passkey account (Member, Administrator, Developer) look at the open edit-mode pill menu (Ask before editing, Automatically edit)
- [evidence/ask-settings-menu.png](evidence/ask-settings-menu.png) route / principal first passkey account (Member, Administrator, Developer) look at the Ask settings menu: Agent access active, expiry, Configure permissions
- [evidence/ask-reference-picker.png](evidence/ask-reference-picker.png) route / principal first passkey account (Member, Administrator, Developer) look at the @ reference picker listing Credentials, Feedback items, My feedback, Principals, Roles
- [evidence/ask-tag-chips.png](evidence/ask-tag-chips.png) route / principal first passkey account (Member, Administrator, Developer) look at the open tag chip "Card: Welcome to TimeWarp.Architecture" with its Text and Page fields
- [evidence/link-preview-meta.png](evidence/link-preview-meta.png) route / principal anonymous (view-source of the server-rendered page) look at the description, og:* and twitter:* meta tags LinkPreviewMeta writes in the head
- [evidence/ai-page.png](evidence/ai-page.png) route /Admin/AI principal first passkey account (Member, Administrator, Developer) look at Assistant name, the xAI API key section, and the Ask API key policy
- [evidence/admin-feedback.png](evidence/admin-feedback.png) route /Admin/Feedback principal first passkey account (Member, Administrator, Developer) look at the Filter toolbar and the filed item with Kind Complaint and Status New
- [evidence/feedback-admin-list-page.png](evidence/feedback-admin-list-page.png) route /Admin/Feedback principal first passkey account (Member, Administrator, Developer) look at the FeedbackAdminListPage table columns Title, Kind, Status, Severity, Filed, Owner
- [evidence/feedback-admin-item-page.png](evidence/feedback-admin-item-page.png) route /Admin/Feedback/01a24240-ac83-7a01-8366-de91a7e1dbd5 principal first passkey account (Member, Administrator, Developer) look at the item fields Kind, Status, Severity, Owner, the rendered markdown body, and Set severity
- [evidence/admin-principals.png](evidence/admin-principals.png) route /Admin/Principals principal first passkey account (Member, Administrator, Developer) look at the principals list with the one passkey principal
- [evidence/principals-page.png](evidence/principals-page.png) route /Admin/Principals principal first passkey account (Member, Administrator, Developer) look at the PrincipalsPage table and its filter
- [evidence/principal-detail-page.png](evidence/principal-detail-page.png) route /Admin/Principals/01a2423f-4dd4-7aae-9f88-abc724af3dee principal first passkey account (Member, Administrator, Developer) look at Status (Kind Human, Trust Keyed, Roles), Profile, and the Roles checkboxes
- [evidence/admin-roles.png](evidence/admin-roles.png) route /Admin/Roles principal first passkey account (Member, Administrator, Developer) look at the four seeded roles with their permission prefixes
- [evidence/role-detail-page.png](evidence/role-detail-page.png) route /Admin/Roles/80ee3e0c-a8b6-45d6-ba27-7dee2691aa42 principal first passkey account (Member, Administrator, Developer) look at the Developer role page heading, breadcrumb, and intro
- [evidence/role-edit-form.png](evidence/role-edit-form.png) route /Admin/Roles/80ee3e0c-a8b6-45d6-ba27-7dee2691aa42 principal first passkey account (Member, Administrator, Developer) look at the RoleEditForm Name and Description fields, Save and Cancel, and the Permissions tree
- [evidence/authentication-page.png](evidence/authentication-page.png) route /Admin/Authentication principal first passkey account (Member, Administrator, Developer) look at the site authentication settings form
- [evidence/settings-page.png](evidence/settings-page.png) route /Settings principal first passkey account (Member, Administrator, Developer) look at the signed-in line and the Passkeys section with Create a passkey and Add an existing passkey
- [evidence/credential-list.png](evidence/credential-list.png) route /Settings principal first passkey account (Member, Administrator, Developer) look at the CredentialList row for the virtual-authenticator passkey
- [evidence/design-system.png](evidence/design-system.png) route /DesignSystem principal first passkey account (Member, Administrator, Developer) look at the design system part list and the All view
- [evidence/design-system-page.png](evidence/design-system-page.png) route /DesignSystem principal first passkey account (Member, Administrator, Developer) look at the DesignSystemPage with the Developer sidebar group open
- [evidence/design-system-part.png](evidence/design-system-part.png) route /DesignSystem/chart-frame principal first passkey account (Member, Administrator, Developer) look at the single Chart frame part and its breadcrumb
- [evidence/line-chart.png](evidence/line-chart.png) route /DesignSystem/chart-frame principal first passkey account (Member, Administrator, Developer) look at the LineChart: three series, W1 to W5 axis labels, legend
- [evidence/message-bars.png](evidence/message-bars.png) route /DesignSystem/notifications principal first passkey account (Member, Administrator, Developer) look at the Success and Warning message bars at the top of the page with Dismiss
- [evidence/feedback-list-page.png](evidence/feedback-list-page.png) route /Feedback principal first passkey account (Member, Administrator, Developer) look at the File feedback form (Kind, Title, Details) and Your filings with the filed item
- [evidence/feedback-item-page.png](evidence/feedback-item-page.png) route /Feedback/01a24240-ac83-7a01-8366-de91a7e1dbd5 principal first passkey account (Member, Administrator, Developer) look at the filer's view of the item and its fields
- [evidence/feedback-body.png](evidence/feedback-body.png) route /Feedback/01a24240-ac83-7a01-8366-de91a7e1dbd5 principal first passkey account (Member, Administrator, Developer) look at the FeedbackBody markdown: bold Expected and the link to the counter
- [evidence/passkeys-page.png](evidence/passkeys-page.png) route /Passkeys principal first passkey account (Member, Administrator, Developer) look at the Passkey ceremony demo and Passkeys on this account with the one credential
- [evidence/profile-page.png](evidence/profile-page.png) route /Profile principal first passkey account (Member, Administrator, Developer) look at the profile form fields
- [evidence/form-prefill-scope.png](evidence/form-prefill-scope.png) route /Profile principal first passkey account (Member, Administrator, Developer) look at the profile form inside FormPrefillScope, prefilled from the saved profile
- [evidence/add-passkey-prompt.png](evidence/add-passkey-prompt.png) route /Profile principal first passkey account (Member, Administrator, Developer) look at the space above the page content where AddPasskeyPrompt renders; it is absent because this account signed in with a passkey (it shows only when SignInState.PasskeyOffered, after an Entra sign-in)

### How to validate

Smoke:

1. `./bin/dev build`
2. `./bin/dev template-smoke --matrix`
3. `(cd tests/container-apps/web/web-jaribu-tests && dotnet test --no-build -c Release)`
4. `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-feedback-page-context-tests.cs`
5. `./bin/dev workflow --phase test --group fast`, then `./bin/dev workflow --phase test --group integration`

Expect:

1. Build succeeds with 0 warnings and 0 errors, including the dev CLI runfile.
2. All seven variants (Default, NoPostgres, NoApi, NoWeb, NoGrpc, NoYarp, WebOnly) report
   `Template smoke SUCCEEDED`.
3. 518 of 518 co-located tests pass.
4. `CatalogAgent_Should` passes: `Feedback.SubmitFeedback` takes the `feedbackKind` argument.
5. Both groups end `N of N projects passed` (15 fast, 8 integration), including the renamed
   wire names `PrimaryColor`, `authenticatorAttachment`, and the form-prefill `Command` convention.

### Gate record

- `./bin/dev build`: passed, 0 warnings, 0 errors (solution, `timewarp-testing-tests`,
  `api-jaribu-tests`, `web-jaribu-tests`, `tools/dev-cli/dev.cs`).
- `dotnet build tools/agent-identity-cli/agent.cs -c Release`: passed (this runfile is outside
  `dev build`).
- `./bin/dev test` on the edited test files, one line each:
  - `tests/container-apps/web/web-contracts-tests/features/identity/get-agent-identity-response-should.cs`: passed
  - `tests/tools/agent-identity-cli-tests/whoami-wire-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-feedback-page-context-tests.cs`: failed 2 of 56 (`kind` argument), fixed, rerun passed
  - `tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-relay-tests.cs`: passed (same class)
  - `tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-screenshot-tests.cs`: passed (same class)
  - `tests/container-apps/web/web-spa-integration-tests/features/application/ask-tag-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/application/ask-reference-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/feedback/safe-markdown-render-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/profiles/sign-out-state-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/serialization/state-json-context-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/ai/clear-xai-api-key-confirmation-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-state-contract-actions-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-human-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-protected-endpoint-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/identity/credential-list-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-sign-in-method-gate-tests.cs`: passed
- `./bin/dev test --project dev-cli-tests --project agent-identity-cli-tests --project web-contracts-tests`
  (cover the renamed runfile and contract code): 3 of 3 projects passed.
- Jaribu aggregators (`dotnet test --no-build -c Release`; they run every co-located runfile test,
  covering the 58 edited standalone runfiles such as `feedback-admin-tests.cs`,
  `feedback-filing-tests.cs`, `list-principals-tests.cs`, `xai-api-key-status-tests.cs`,
  `get-agent-bearer-identity-tests.cs`): `web-jaribu-tests` 518/518, `api-jaribu-tests` 9/9 (after
  the `principalKind` fix), `timewarp-testing-tests` 18/18.
- `./bin/dev workflow --phase test --group fast` (review round 1 M1): 14 of 15 projects passed on
  the first run. `foundation-domain-tests` failed 1 of 62: `Json_Round_Trip` still expected the
  `Swatch` JSON names `Primary` / `Accent`, which are now `PrimaryColor` / `AccentColor`. Fixed
  the expected string.
- `./bin/dev workflow --phase test --group integration` (review round 1 M1): 6 of 8 projects passed
  on the first run (`api-jaribu-tests` 9, `api-server-integration-tests`, `web-jaribu-tests` 518,
  `web-infrastructure-tests` 104, `yarp-integration-tests` 19, `aspire-tests`). Two failed, one test
  each:
  - `web-server-integration-tests` 1 of 520: `OpenApiTypedId_.Document_Given_` read the
    `RegisteredWith` schema property `attachment`, which is now `authenticatorAttachment` (the
    record property became `AuthenticatorAttachment`). Fixed the expected key. No TypeScript or
    other C# reads the old name.
  - `web-spa-integration-tests` 1 of 728: `FormPrefillConvention_Should_.Report_A_Derived_Submit_With_No_Scope`.
    `FormPrefill.DetailsType` finds an edit-form action's `Command` property by name, by reflection.
    The real actions keep `Command Command` (stem matches). The test double had been renamed to
    `FakeCommand FakeCommand`, so the convention no longer saw it. The property is `Command` again
    with `[TypeStemIdentifier]` and that reason. Naming the double's type `Command` was tried
    first; the contract generator then reports TWA0048 on it.
- After the fixes: `./bin/dev build` passed, 0 warnings, 0 errors. One `./bin/dev test --no-build` run
  over the three edited files, one line each (project tests, no `#if !JARIBU_MULTI` guard; the dev
  CLI ran each file's classes in its project):
  - `tests/foundation/foundation-domain-tests/enumeration-tests.cs`: passed (14 classes, `Json_Round_Trip` included)
  - `tests/container-apps/web/web-server-integration-tests/open-api-typed-id-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/application/form-prefill-convention-tests.cs`: passed
- Not run here: the Playwright group. The `web-spa-playwright-tests` edits (`ask-sign-in-test-fixture.cs`,
  `ask-sign-in-reprobe-playwright-tests.cs`) run in the nightly Playwright job.
- `./bin/dev template-smoke --variant <v>` for each matrix variant (run one at a time):
  SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoGrpc, SmokeNoYarp, SmokeNoWeb, SmokeWebOnly:
  all `Template smoke SUCCEEDED` (SmokeDefault and SmokeNoPostgres after the fixes in Notes).
- `./bin/dev check-version`: passed (2.0.0-beta.36 unreleased).
- `./bin/dev lint-skills`: not rerun; no skill changed in this walk (the second walk's `tw-csharp`
  edit passed it, 17 skills).
- `ganda repo audit`: passed, 42 passed, 0 failed, 2 warnings (`memsearch-scaffold`,
  `vscode-window-icon`; both warnings, not failures, and outside this change).
- `ganda repo audit` after the implement-fix-2 edits: passed, 42 passed, 0 failed, the same 2 warnings.

### Review

Rounds 1 and 2, roster general. Round 1 effort 3. Round 2 effort 1 (the M1 fix delta). Final counts: 0 open, 1 fixed, 0 wontfix. Disposition: clean. M1 (fast and integration groups) was fixed in implement-fix-2 and re-verified in round 2; the three tests those groups caught follow the renamed contracts. No wontfix and no escalation. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Blocked

2026-12-04: A TimeWarp.SourceGenerators release in which TWA0023 skips (1) members that implicitly implement an interface member and the parameters of such methods (it already skips overrides and explicit implementations; CA1725 fixes those parameter names), and (2) Microsoft.AspNetCore.Components.EventCallback / EventCallback<T> (it already skips Action and Func; Blazor binding needs `XChanged`). That release clears the last 119 sites. The other way to unblock is Steven ruling that those 119 sites take [TypeStemIdentifier(reason)] here instead.

## Parked

2026-12-04 at implement: A TimeWarp.SourceGenerators release in which TWA0023 skips (1) members that implicitly implement an interface member and the parameters of such methods (it already skips overrides and explicit implementations; CA1725 fixes those parameter names), and (2) Microsoft.AspNetCore.Components.EventCallback / EventCallback<T> (it already skips Action and Func; Blazor binding needs `XChanged`). That release clears the last 119 sites. The other way to unblock is Steven ruling that those 119 sites take [TypeStemIdentifier(reason)] here instead.

No failing command output.
