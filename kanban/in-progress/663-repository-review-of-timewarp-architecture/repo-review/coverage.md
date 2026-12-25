# Coverage

Boundary paths are in `scope.md`. Each boundary unit adds its own rows. A boundary with no row here has not been
reviewed.

- Missing boundaries: none. All 12 were reviewed.
- Coverage: partial. Most areas were sampled, and 67 corrected findings are unverified.

| Area | Boundary | Status | Reason |
|------|----------|--------|--------|
| Project and package references in all 60 `*.csproj` | inventory | examined | extracted by script; edges, internals access, and sibling packages only |
| `tests/architecture/architecture-conformance-tests/` | inventory | examined | read every C# file and the csproj; not run |
| `.template.config/template.json` | inventory | sampled | drift pass 1: read in full at the new snapshot; every excluded path exists. Conditions not reviewed for correctness |
| `timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj` | inventory | sampled | drift pass 1: read in full at the new snapshot. Pack rules not reviewed for correctness |
| HTTP, page, and CLI surface | inventory | sampled | text search only |
| Analyzer and generator rules | inventory | sampled | rule lists read; implementations not read |
| Claims taken from `AGENTS.md` | inventory | unverified | documentation, not checked against code |
| `source/libraries/timewarp-identity/ceremonies/` (30 files) | identity | examined | 12 read: all WebAuthn and agent-key verification, the shared challenge store core. The other 18 (options, result, enum, and wrapper types, AAGUID data) skipped, reason `budget` |
| `source/libraries/timewarp-identity/tokens/` (12) | identity | examined | 4 read: DPoP, JWK, token store, replay store. 8 small types and ports skipped, reason `budget` |
| `source/libraries/timewarp-identity/persistence/`, `principals/`, `credentials/`, `settings/` (40) | identity | sampled | 7 read: principal port and in-memory store, principal, credential, usage recorder, tenant resolver, site settings (from line 60). 33 skipped, reason `budget` |
| `source/libraries/timewarp-identity/timewarp-identity.csproj` | identity | examined | manifest; internals access and profile copy |
| `source/libraries/timewarp-identity/clients/` (9), `overview.md`, `global-usings.cs` | identity | skipped | budget |
| `source/container-apps/web/features/identity/` handlers, stores, and Entra flow (109) | identity | sampled | 29 read: sign-in, registration, merge, revoke, token issuance, Entra link and bootstrap, EF store and mappings. 80 skipped, reason `budget`: contracts, validators, start handlers, rename, add agent key, reads, site-settings seed, co-located tests |
| `source/container-apps/web/platform/identity-host/` (24) | identity | sampled | 7 read: session service, caller resolution, host selection, return URL, hosted auth state, cookie forwarding. 17 skipped, reason `budget` |
| `source/container-apps/web/platform/web-bot-auth/` (8) | identity | sampled | 2 read: signature and key. 6 skipped, reason `budget`: directory, signing handler, key source, options, validator, extensions |
| `source/container-apps/api/platform/identity-host/` (6) | identity | sampled | 2 read: token handler and store module. 4 skipped, reason `budget` |
| `source/container-apps/api/features/agent-bearer-sample/` (3) | identity | skipped | budget |
| `tools/agent-identity-cli/` (22) | identity | skipped | budget; includes key custody and the OS key store, which deserve a later look |
| Identity tests under `tests/` | identity | skipped | searched for named cases only; `tests` boundary owns them |
| `source/container-apps/web/platform/authorization/` (30) | authz | examined | 12 read: every evaluator, guard, seed, and policy file, and the EF scope store. The other 18 (7 test files, ports, the in-memory store, small types) skipped, reason `budget` |
| `source/container-apps/web/features/authorization/` (4) | authz | examined | 2 read: delegation rules and permission ids. The requirement type and one test file skipped, reason `budget` |
| `source/container-apps/web/features/admin/principals/` (26) | authz | sampled | 11 read: resolver, both role stores, role claims, the four handlers, one contract. 15 skipped, reason `budget` |
| `source/container-apps/web/features/admin/roles/` (36) | authz | sampled | 13 read: domain, catalog, both role stores, the EF read stores, five of seven handlers. 23 skipped, reason `budget`: get and update handlers, contracts, model, tests |
| `source/container-apps/web/features/agent-links/` (31) | authz | sampled | 14 read: domain, both stores, delegation source, all seven handlers, grant contract. 17 skipped, reason `budget` |
| `source/container-apps/web/features/agent-chat/` (70) | authz | sampled | 20 read, 3 of them in part: stored keys, resolver, outbound guard, probe, relay, client cache, admission. 50 skipped, reason `budget`: site target handlers, configuration read, mapping, failure and scope helpers, most contracts and tests |
| `source/container-apps/web/platform/agent-discovery/` (22) | authz | sampled | 6 read, 1 of them in part: MCP endpoint and tools, search, markdown negotiation. 16 skipped, reason `budget`: catalogs, skills, robots, server card, links, tests |
| Authorization tests under `tests/` | authz | skipped | searched for named cases only; `tests` boundary owns them |
| `source/libraries/timewarp-402/` (71) | payment | sampled | 34 read: both gates, facilitator client, funding, in-memory ledger and reference store, MPP core with the EVM and Lightning methods, x402 Lightning, NWC client and ciphers, challenge builder, options evaluator. 37 skipped, reason `budget`: small types and ports, Bazaar discovery, address checks, csproj, `overview.md` |
| `source/container-apps/web/features/agentic-checkout/` (30) | payment | sampled | 11 read, 2 of them in part: service, session, session store, options and validator, catalog, UCP and ACP adapters. 19 skipped, reason `budget`: thin handlers, most contracts, validators, tests |
| `source/container-apps/web/features/tip/` (10) | payment | sampled | 4 read: handler, options, environment, discovery alias. 6 skipped, reason `budget`: contract, validator, tests |
| `source/container-apps/web/features/metered-capability/` (5) | payment | sampled | 2 read: handler and options. 3 skipped, reason `budget`: contract, validator, test |
| `source/container-apps/web/platform/payment/` (12) | payment | sampled | 4 read: HTTP payment context, MPP and Lightning settings, MPP options validator. 8 skipped, reason `budget`, including the two OpenAPI payment documents (682 lines), which deserve a later look |
| `source/container-apps/web/platform/abuse/` (5) | payment | examined | 3 read: limiter module, invoice limiter, options. The validator and one test file skipped, reason `budget` |
| `source/container-apps/api/platform/metering/` (7) | payment | sampled | 1 read: the pipeline behavior. 6 skipped, reason `budget` |
| Payment tests under `tests/` | payment | skipped | searched for named cases only, one file read; `tests` boundary owns them |
| `source/container-apps/web/projects/web-server/` | hosts | sampled | 16 read, 1 of them in part: startup, sign-in, HTTP clients, settings, brand and WebMCP endpoints, App.razor. The rest skipped, reason `budget`: small option types and validators, WebMcpPageLoad.razor, launch settings |
| `source/container-apps/web/projects/web-server/entra-provisioning.cs`, `entra-provisioning-endpoints.cs` (new in drift 1) | hosts | skipped | outside the drift pass; the endpoint file was read for its access check only. Handles Microsoft Graph tokens, so it deserves a later look |
| `source/container-apps/web/projects/dev-tools-host/` | hosts | examined | 2 of 4 read: both logic files. Skipped, reason `budget`: the other 2 |
| `source/container-apps/api/`, the part no earlier boundary owns | hosts | sampled | 7 read: startup, pipeline behaviors, settings, the domain and infrastructure projects. Skipped, reason `budget`: weather-forecast feature and its tests, contracts and application project files, msbuild files |
| `source/container-apps/grpc/` | hosts | sampled | 8 read: startup, superhero service, code generation service, settings, the domain and infrastructure projects. Greeter and hello were searched only. Skipped, reason `budget`: contracts, msbuild files, protos |
| `source/container-apps/yarp/` | hosts | examined | 6 of 8 read: startup, trusted-proxy handling, all three settings files, csproj |
| `source/container-apps/aspire/projects/aspire-app-host/` | hosts | examined | 13 of 16 read, 1 of them in part (secondary-otlp-export.cs). Skipped, reason `budget`: signoz-dashboard-link.cs, global usings, launch settings |
| `source/container-apps/aspire/projects/aspire-service-defaults/` | hosts | examined | 7 of 8 read; csproj skipped |
| `source/foundation/foundation-server/` | hosts | sampled | 15 read, 1 of them in part (open-api-discovery-coverage.cs). Skipped, reason `budget`: the other OpenAPI files, including operation security, which deserves a later look |
| `source/foundation/foundation-contracts/` | hosts | sampled | 7 read: API client, validation behavior, request extensions, JSON defaults, ingress paths. The rest skipped, reason `budget`: types, attributes, file upload, options |
| `source/foundation/foundation-domain/`, `foundation-application/`, `foundation-infrastructure/` | hosts | sampled | 8 read: enumeration and its converters, entity, invariants guard, aggregate context and version convention, clock. The rest skipped, reason `budget` |
| `source/libraries/timewarp-modules/` | hosts | examined | 2 of 3 read; the remaining file skipped |
| Published deployment on Compose, Kubernetes, and Azure | hosts | unverified | read from AppHost code and settings; nothing was deployed |
| Host tests under `tests/` | hosts | skipped | searched for named cases only, one file read; `tests` boundary owns them |
| `source/analyzers/timewarp-architecture-analyzers/` (41) | analyzers | sampled | 30 read, 2 of them in part: the endpoint, page, ingress, typed-id, contract-state, domain-model, and EF mapping generators. 11 skipped, reason `budget`: state access, action roster, mock responses, resource registry, page navigation, TWA0001, small models |
| `source/analyzers/timewarp-architecture-convention-analyzers/` (36) | analyzers | sampled | 14 read, 1 of them in part: route grammar, endpoint coverage and posture, policy agreement, slice isolation, contract agreement, nullability, aggregates, template flags, mock sign-in, release lists. 22 skipped, reason `budget`: Fluent UI, Razor, Aspire name, id, and filename rules; agent-id-reference was searched only |
| `source/analyzers/shared/` (4) and `source/analyzers/Directory.Build.props` | analyzers | examined | 4 of 5 read; `referenceable-resource-shape.cs` searched only |
| `source/analyzers/timewarp-architecture-attributes/` (19) | analyzers | sampled | 2 read: the two endpoint authentication attributes. 17 skipped, reason `budget` |
| `source/foundation/foundation-contracts-generators/` (11) | analyzers | examined | 8 read. 3 skipped, reason `budget`: details-copy generator and model, global usings |
| `goldens/` (34) | analyzers | sampled | 7 read: ingress and six domain-model files (roles, feedback item). 27 skipped, reason `budget`; `ci (fast)` compares them with generator output |
| Behavior of the generators on real builds | analyzers | unverified | the built DLLs were run on small contracts in a scratch program; the repository was not built |
| Analyzer tests under `tests/analyzers/` | analyzers | skipped | searched for named cases only; `tests` boundary owns them |
| `source/container-apps/web/features/feedback/` (81) | slices | sampled | about 42 read: domain, all four stores, mail, mapping, and all handlers except two. The rest skipped, reason `budget`: get-feedback-for-admin, part of set-severity, most contracts; tests searched only |
| `source/container-apps/web/features/profile/` (36) | slices | examined | 19 read: domain, model, both EF stores, both in-memory stores, all handlers, endpoints. 17 skipped, reason `budget`: most contracts and tests |
| `source/container-apps/web/features/settings/` (47) | slices | sampled | 13 read: EF store and mapping, checklist, wiring, seven of ten handlers. 34 skipped, reason `budget`: three single-field handlers, most contracts, tests |
| `source/container-apps/web/features/analytics/` (2) | slices | examined | read every file |
| `source/container-apps/web/features/browser-logs/` (6) | slices | examined | 5 of 6 read |
| `source/container-apps/web/features/chat/` (7) | slices | examined | read every file |
| `source/container-apps/web/features/todo-items/` (8) | slices | sampled | 2 read in part; the rest searched for callers |
| `source/container-apps/web/features/hello/` (3) | slices | skipped | budget |
| `source/container-apps/web/platform/postgres/` without migrations (19) | slices | examined | 12 read: context, retry policy, module, options, secrets, migrations probe, design-time factory, ledger, reference store. The rest skipped, reason `budget` |
| `source/container-apps/web/platform/postgres/migrations/` (79) | slices | sampled | 6 of 39 migrations read in full. The other 33, all Designer files, and the snapshot skipped, reason `budget`. First snapshot only: these migrations were deleted before drift 1 |
| `source/container-apps/web/platform/postgres/migrations/` after drift 1 (4) | slices | sampled | drift pass 1: the seed, index, and rollback part read. The create part, Designer file, and snapshot skipped, reason: outside the drift pass |
| `source/container-apps/web/platform/mail/` (8), `platform/versioning/` (2), `platform/protected-secrets/` (2) | slices | examined | read every file |
| `source/container-apps/web/platform/domain-model/` (1), `platform/persistence/` (1), `platform/profile/` (3) | slices | skipped | budget |
| `source/container-apps/web/projects/` web-domain, web-application, web-contracts, web-ids, web-infrastructure (13) | slices | sampled | 3 project files read: web-domain, web-ids, web-infrastructure. 10 skipped, reason `budget` |
| Behavior on a running Postgres | slices | unverified | retry replays, races, and query cost were read from code; no database was run |
| Slice tests, co-located and under `tests/` | slices | skipped | searched for named cases only; `tests` boundary owns those under `tests/` |
| `.template.config/`, `timewarp-templates/` (project and build files) | template | examined | template definition, package project, and tree build files read. Exclusions compared with tracked files by script; no app was generated |
| Root build and config files, `msbuild/` | template | examined | build, package, SDK, editor, tool, and agent configuration read; `.gitignore` and `.editorconfig` comments in part |
| `source/Directory.Build.props` and shared props and targets under `source/container-apps/` | template | sampled | most read, one of them in part |
| `.github/`, `.githooks/` | template | examined | both workflows, the setup action, and all six hooks read. Repository settings and Actions history not checked |
| `skills/` | template | sampled | `tw-architecture-start`, `tw-dev-cli`, and one deploy reference read in full, about ten others in part. Skipped, reason `budget`: `tw-blazor`, `tw-blazor-css-strategy`, `tw-blazor-layout`, `tw-csharp`, most deploy and contract references, skill evals, `analysis/` folders |
| `documentation/` | template | sampled | five guides read, two of them in part. Skipped, reason `budget`: the baseline scripts and SQL, feedback attachments, WebMCP testing, Entra provisioning |
| `evals/`, `assets/`, `timewarp-templates/assets/` | template | sampled | `evals/readme.md` read; images searched by name only; eval fixtures skipped, reason `budget` |
| `.agents/`, `.claude/`, `.idea/`, `.tools/timewarp/ganda/` | template | skipped | budget; the first two were compared with each other and are identical |
| Behavior of a generated app | template | unverified | no app was generated, built, or run; RR-template-01 rests on the code and one command in an empty folder |
| `source/container-apps/web/projects/web-spa/features/application/agent/` | spa-app | sampled | about 40 of 63 files read: both callers, tool selection, approval, relay client, prefill, navigation, conversation, publishing, schema, diagnostics. The resource reference types and several small types skipped, reason `budget` |
| `source/container-apps/web/projects/web-spa/features/application/` state folders | spa-app | sampled | agent surface, application, palette, form draft, form suggestion, and unsaved-changes states read, except two small agent surface actions. Parts of the tag, reference, and screenshot states skipped, reason `budget` |
| `source/container-apps/web/projects/web-spa/features/application/command-palette/`, `components/`, `navigation/` | spa-app | sampled | all but five small files read: row type, `nav-group`, `site-map-groups`, and styles skipped, reason `budget` |
| `source/container-apps/web/projects/web-spa/features/application/modals/` | spa-app | sampled | the main Ask panel, answer bar, turn footer, settings menu, and command palette read. About ten smaller Ask components, the version dialog, and all styles skipped, reason `budget` |
| `source/container-apps/web/projects/web-spa/features/application/pages/` | spa-app | sampled | Settings read; Home, Site map, Forbidden, and Not found skipped, reason `budget` |
| Ask and WebMCP in a running browser with a real provider | spa-app | unverified | read from code and decompiled libraries; nothing was run |
| `source/container-apps/web/projects/web-spa/features/base/`, `features/notification/`, `pipeline/` | spa-core | examined | read every file |
| `source/container-apps/web/projects/web-spa/services/`, `hubs/` | spa-core | sampled | API, sign-in, passkey, mock, clipboard, screenshot, and drawer services read, a few in part. Several script wrappers skipped, reason `budget` |
| `source/container-apps/web/projects/web-spa/configuration/` and root files | spa-core | examined | configuration, `program.cs`, `web-spa.csproj`, `tsconfig.json`, and the mediator and JSON registrations read, some in part |
| `source/container-apps/web/projects/web-spa/components/` | spa-core | sampled | shell, markdown, chat target, drawer, chart, permission tree, form field, filter, and tab components read. Most small display components, breadcrumbs, and all CSS skipped, reason `budget` |
| `source/container-apps/web/projects/web-spa/source/` (TypeScript) | spa-core | sampled | all modules read except the ask composer, focus return, and design system page modules and the type declarations, reason `budget` |
| `source/container-apps/web/projects/web-spa/wwwroot/` | spa-core | sampled | service workers and settings read; agent text files read in part and not compared with the API; CSS and images skipped, reason `budget` |
| Shell, drawer, page walk, and screenshots in a running browser | spa-core | unverified | read from code, decompiled libraries, and the Fluent UI script bundle; nothing was run in a browser |
| `source/container-apps/web/projects/web-spa/features/admin/`, `identity/`, `profiles/`, `settings/`, `feedback/`, `agent-links/` | spa-features | examined | every C# and Razor file read; CSS and import files skipped, reason `budget` |
| `source/container-apps/web/projects/web-spa/features/analytics/`, `authorization/`, `chat/`, `counter/`, `debugger/`, `developer/`, `superhero/`, `to-do/`, `weather-forecast/` | spa-features | examined | every C# and Razor file read; CSS and import files skipped, reason `budget` |
| `source/container-apps/web/projects/web-spa/features/design-system/` | spa-features | sampled | page, catalog, state, and samples read as extracted text, some with long lines cut; most of the parts list read. CSS skipped, reason `budget` |
| Forms, paste, chat, and session changes in a running browser | spa-features | unverified | read from code; nothing was run |
| `tools/dev-cli/services/deploy/`, `deploy-*.cs`, and the deploy, migrate, and deprovision commands | dev-cli | sampled | all read except `deploy-smoke.cs` and `deploy-browser.cs`, reason `budget` |
| `tools/dev-cli/` release, CI, and test commands with their services | dev-cli | sampled | `workflow`, `test`, path classes, CI pass markers, and release packages read; `build-command.cs`, `regenerate-generated-command.cs`, and small record types skipped, reason `budget` |
| `tools/dev-cli/` database, run, and publish commands | dev-cli | sampled | nuke, init, add-migration, run, and publish services read; the smaller database commands, `db-app-host.cs`, and the Aspire CLI version checks skipped, reason `budget` |
| `tools/dev-cli/services/entra/` and `entra-*` | dev-cli | sampled | setup, secrets, redirect, and lookup code read; status and disable commands and tenant code skipped, reason `budget` |
| `tools/dev-cli/services/template-smoke/` | dev-cli | sampled | only the runner read; the rest skipped, reason `budget` |
| `tools/dev-cli/` scans, generators, and other commands, `tools/fix-analyzer-debug.reg` | dev-cli | skipped | budget: analyzer exception inventory, feature filename generator, client name, CSS token, and skill lint scans, open, lint-skills, verify-samples, template install, template publish smoke |
| Real deploys, releases, and Entra setup | dev-cli | unverified | read from code; nothing was deployed, released, or set up |
| `tests/common/` | tests | sampled | all of the shared test library read except most principal store case files; its own tests read in part, reason `budget` |
| `tests/architecture/` | tests | sampled | conformance tests read, package model in part, reason `budget`; the inventory unit read every file |
| `tests/container-apps/web/web-server-integration-tests/` | tests | sampled | about 15 of 149 files read: settings boot, roles, agent links, data protection, analytics, hello, API document security. Most identity, API document, and agent chat tests skipped, reason `budget` |
| `tests/container-apps/web/web-infrastructure-tests/` | tests | sampled | principal, role, payment, and migration probe tests read, some in part; the rest skipped, reason `budget` |
| `tests/container-apps/web/web-spa-integration-tests/`, `web-spa-playwright-tests/` | tests | sampled | shared setup files and two Playwright files read; most tests skipped, reason `budget` |
| `tests/container-apps/web/web-contracts-tests/`, `web-domain-tests/` | tests | skipped | budget |
| `tests/container-apps/aspire/`, `yarp/`, `api/` | tests | sampled | ingress, proxy, host guard, and logging tests read, some in part; publish and model tests skipped, reason `budget` |
| `tests/analyzers/`, `tests/foundation/`, `tests/libraries/` | tests | skipped | budget: only project files read |
| `tests/tools/` | tests | sampled | sandbox test read, one file in part; dev CLI, agent identity CLI, and architecture start test bodies skipped, reason `budget` |
| Shape of every test file: registration, `void` tests, missing assertions, fixed waits | tests | sampled | checked by script only; the skipped files above were not read |
| Test results, durations, and test output folders | tests | unverified | nothing was built or run; RR-tests-03 rests on the code and a recorded note |
| Code behind the 4 merges and the 9 cross-boundary findings | synthesis | sampled | the cited source was read again; claims that rest on a boundary file are marked in `synthesis.md`. No new area was covered |
| Corrected claims of the 67 findings that round 1 revised | challenge | unverified | round 2 covered only RR-authz-03; the IDs are listed in `disposition.md` |
