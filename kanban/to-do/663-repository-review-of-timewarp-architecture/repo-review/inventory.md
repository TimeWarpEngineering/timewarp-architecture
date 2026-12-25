# Inventory

Snapshot: 030c91b60. Written by claude-opus-5-6 / 2b983df6-b8b7-4e04-bbc5-7dfce6f0c204 on 2026-12-23.

Facts come from manifests, source, and Purpose or Design regions. Counts come from `git ls-files` in the source
checkout. Nothing was built or run. `W` means `source/container-apps/web`.

## What this repository is

One repository with three products:

1. The `dotnet new timewarp-architecture` template. Its content is the root `source/`, `tests/`, `tools/dev-cli/`,
   `skills/`, and build files (`timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj`).
2. Eleven platform packages, consumed by generated apps (below).
3. A running reference app made of the web, api, grpc, yarp, and Aspire projects.

The repository builds the app against platform source. A generated app has no platform source and uses the packages
(`Directory.Build.props:9`). So each platform change has two consumers: this app and every generated app.

## Projects

60 `*.csproj` files: 33 under `source/`, 25 under `tests/`, the template project, and one eval fixture. Two solutions:
`timewarp-architecture.slnx` and `timewarp-templates/timewarp-templates.slnx`. SDK pin: 11.0.101 (`global.json`).
Versions are central in `Directory.Packages.props`. The two CLIs under `tools/` are runfiles without a csproj.

| Area | Projects | Owns |
|------|----------|------|
| `source/analyzers/` | timewarp-architecture-attributes, -analyzers (source generators plus TWA0001), -convention-analyzers; `shared/` linked files | marker attributes, code generation, architecture rules |
| `source/foundation/` | contracts, contracts-generators, domain, application, infrastructure, server | request and response base types, entity base, module hooks, OpenAPI and FastEndpoints plumbing |
| `source/libraries/` | timewarp-identity, timewarp-402, timewarp-modules | principals, passkeys, agent keys, tokens; x402, MPP and Lightning payment; module interface |
| `source/container-apps/web/` | web-ids, -contracts, -domain, -application, -infrastructure, -server, -spa, dev-tools-host | the main app; feature code lives in `features/` and `platform/`, not in the project folders |
| `source/container-apps/api/` | api-contracts, -domain, -application, -infrastructure, -server | weather and agent-bearer samples, metering |
| `source/container-apps/grpc/` | grpc-contracts, -domain, -application, -infrastructure, -server | superhero, hello and greeter samples |
| `source/container-apps/aspire/` | aspire-app-host, aspire-service-defaults | orchestration, publish targets, telemetry |
| `source/container-apps/yarp/` | yarp | reverse proxy |

### How feature files reach a project

A file under `features/` or `platform/` compiles into the project named by its filename suffix. The generated
`feature-filename-grammar.g.props` holds the globs and `feature-membership.targets` fails the build on a file with no
registered suffix. Suffixes: ids, contracts, application, domain, infrastructure, server, tests, and model.
`model` compiles into both web-domain and web-infrastructure. In `W/features` and `W/platform` there are 248
application, 147 contracts, 92 server, 81 tests, 36 infrastructure, 22 domain, 11 model, and 10 ids files, and 79 files
in the EF migrations folder.

### Size

| Area | Files | Lines (approx.) |
|------|-------|-----------------|
| `W/projects/web-spa` | 790 | 53k |
| `W/features` | 511 | 54k |
| `W/platform` | 216 | 34k (79 files are migrations) |
| `tools/dev-cli` | 161 | 21k |
| `source/analyzers` | 101 | 15k |
| `source/foundation` | 99 | 8k |
| `source/libraries` | 169 | 13k |
| api, grpc, yarp, aspire | 104 | 5k |
| `tests` | 802 | 127k |

## Public API surface

**Packages.** The 11 pinned platform packages:

| Package | Project | Public type declarations (text count) |
|---------|---------|---------------------------------------|
| TimeWarp.Foundation.Contracts (bundles the contracts generator) | foundation-contracts | 30 |
| TimeWarp.Foundation.Domain | foundation-domain | 6 |
| TimeWarp.Foundation.Application | foundation-application | 4 |
| TimeWarp.Foundation.Infrastructure | foundation-infrastructure | 2 |
| TimeWarp.Foundation.Server | foundation-server | 19 |
| TimeWarp.Modules | timewarp-modules | 1 |
| TimeWarp.Identity | timewarp-identity | 74 |
| TimeWarp.402 | timewarp-402 | 89 |
| Attributes, Generators and Analyzers (ids composed in `msbuild/timewarp-platform-packages.props`) | the three `source/analyzers` projects | 18, 16, 29 |

The template package is `TimeWarp.Architecture`. All packages take one version from `source/Directory.Build.props`.

**HTTP.** 86 distinct verb and route pairs carry `[ApiRoute]` in the web tree and 2 in the api tree (text count, tests
included). FastEndpoints are generated from them. Hand-mapped endpoints:

| Endpoint | File | Access |
|----------|------|--------|
| ACP checkout, 5 routes | `W/features/agentic-checkout/acp-checkout-adapter-server.cs:50-54` | anonymous |
| UCP checkout, 6 routes | `W/features/agentic-checkout/ucp-checkout-adapter-server.cs:72-77` | anonymous |
| agent search | `W/platform/agent-discovery/agent-search-endpoint-server.cs:29` | anonymous |
| MCP `/mcp` | `W/platform/agent-discovery/mcp-endpoint-server.cs:71`, `:82` | anonymous |
| Web Bot Auth directory | `W/platform/web-bot-auth/web-bot-auth-directory-server.cs:37` | anonymous |
| web MCP discovery catalog | `W/projects/web-server/web-mcp-discovery-endpoint.cs:19` | anonymous |
| chat hub (SignalR) | `W/projects/web-server/program.cs:358` | not read |
| health checks | `W/projects/web-server/program.cs:355`; `service-defaults-extensions.cs:132`, `:139` | web health is anonymous |
| OpenAPI document | `source/foundation/foundation-server/common-server-module.cs:204` | not read |

This table comes from a text search for `Map…` calls and may miss other forms.

**Pages.** `[Page]` classes in web-spa: public pages, admin, settings, feedback, agent links, profile, and developer demos.

**CLI.** `tools/dev-cli` (Nuru): build, test, run, open, the `db`, `deploy`, `publish` and `entra` groups, workflow,
template-smoke, template-install, template-publish-smoke, lint-skills, regenerate-generated, check-client-names,
check-analyzer-exceptions, verify-samples. `tools/agent-identity-cli`: keygen, key-id, register, token, whoami, demo,
money-path. It does not ship in the template.

**Template symbols.** `api`, `grpc`, `web`, `yarp`, `postgres` (all default true), plus computed and derived symbols for
app name, solution file, ingress port, and `templateRepository` (`.template.config/template.json`).

## Generators, analyzers, and generated files

Thirteen incremental generators:

- In timewarp-architecture-analyzers: ActionRoster, ContractState, DomainModel, EntityTypeConfiguration, FastEndpoint,
  IngressRoutePrefix, MockResponseFactoryRegistry, Page, ResourceReferenceRegistry, StateAccess, TypedId.
- In foundation-contracts-generators: Contracts (`[ApiRoute]`) and DetailsCopy.

The unshipped rule lists hold 48 `TWA` rules and 20 `TWE` and `SG` rules across two packages. Both release files still
list every rule as new.

Checked-in generated files: `goldens/domain-model/` (13 models), `goldens/ingress/`, `feature-filename-grammar.g.cs`, and
three `feature-filename-grammar.g.props`. CI's fast job regenerates and fails on a diff (`AGENTS.md`, unverified).

Suppression inventory: 78 `analyzer-exception` lines (36 cleanup-debt, 41 deliberate-policy, 1 toolchain-workaround).
C# files under `source/` and `tools/` hold 84 lines with a pragma or `SuppressMessage`.

## Tests

| Location | Covers | CI group |
|----------|--------|----------|
| `tests/analyzers` (2 projects) | analyzers and generators | fast |
| `tests/architecture` | project edges against the package model | fast |
| `tests/foundation` (4), `tests/libraries` (2) | platform packages; no dedicated project for foundation-server or timewarp-modules | fast |
| `tests/tools` (3) | dev CLI, agent identity CLI, architecture-start | fast |
| `tests/common/timewarp-testing` and its tests | shared in-process test hosts | fast |
| `tests/container-apps/web` contracts and domain tests | web-contracts, web-domain | fast |
| other `tests/container-apps` integration and aggregator projects | web-server, web-spa, web-infrastructure, api, aspire, yarp | integration |
| `web-spa-playwright-tests` | browser proof | playwright, nightly only |
| `*-tests.cs` beside features | handlers and validators; compiled by `web-jaribu-tests` and `api-jaribu-tests` | integration |

Groups come from `tools/dev-cli/services/test-groups.cs`. No test project in `tests/` is dedicated to grpc.
Repo-wide there are 652 `*-tests.cs` files.

## Open work that touches this review

Open tasks at the snapshot: 645 (published web assets in Aspire demo mode), 646 (Cardano in 402), 657 (broad analyzer
exceptions), 661 (verify-samples and check-version in apps), 662 (402 reference in generated checkout runfiles).
Backlog: 118, 385, 407. A finding that repeats one of these should name the task.

## Leads

These are questions for boundary reviewers, not findings. They carry no ID and no verdict.

| Boundary | Lead |
|----------|------|
| `identity` | The TimeWarp.Identity package opens its internals to an app assembly named `web-infrastructure` (`timewarp-identity.csproj:114`), and `ef-principal-store-infrastructure.cs` uses the internal `Snapshot`. In a generated app that is app source bound to a package's internals. Is a public seam better? |
| `identity` | The library compiles a rewritten copy of a web app file (`timewarp-identity.csproj:38-50`). Is the web app the right home for the shared profile? |
| `hosts` | web-server compiles the AppHost's `constants.cs` (`web-server.csproj:109`). Does the shared fact belong in foundation-contracts with `ServiceNames`? |
| `hosts` | api-domain and grpc-domain hold only a csproj and `global-usings.cs`, with no `-domain.cs` file in either tree. Keep or delete? |
| `hosts`, `payment` | The ACP and UCP checkout routes are mapped by hand and anonymous. Which rule or test covers their auth posture, given that TWA0013 reads contracts? |
| `slices`, `spa-app` | `[CrossSliceReference]` clusters on `SiteSettingsState` and the Settings slice. Is site settings really a platform concern? |
| `analyzers` | Three projects link files from `source/analyzers/shared/`. Do the copies stay in step across packages? |
| `template` | `read-oracle-logs.txt` and `oracle-ci-fix-1-20261213t232402022z.prompt.md` are tracked at the root. They came in with 148ca4fa9 and look like walk leftovers. |
| `template` | `.agent/workspace/dependency-graph.md` names projects that no longer exist. `spikes/` and `samples/` hold no code. |
| `tests` | The package model covers no linked-source edge, and its layer edges rest on unanswered questions (architecture.md, G1 to G5). |

Status: complete
