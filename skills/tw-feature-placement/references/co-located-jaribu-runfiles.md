# Co-located Jaribu runfile preamble (the `tests` layer)


This is the canonical in-repo home for the co-located Jaribu runfile authoring convention
(task 135) — the cross-repo `tw-jaribu` skill covers Jaribu itself (test attributes, naming,
assertions) but not this repo-specific preamble; updating it there is tracked as a follow-up, not
duplicated here. Reference implementations:
`source/container-apps/web/features/admin/roles/create-role/create-role-tests.cs` (host-free
contract round-trip) and
`source/container-apps/api/features/weather-forecast/get-weather-forecasts/get-weather-forecasts-tests.cs`
(real host via `HostGraphFactory` / `InProcTestPorts` — api is base+255; the base is derived
per checkout, override `TIMEWARP_TEST_PORT_BASE` — class-scoped `SetupOnce`/`CleanUpOnce` for host dispose —
requires `TimeWarp.Jaribu` ≥ 1.0.0-beta.14) — read one before writing a new co-located test.

**C-create host lifetime (epic 145 / task 143 §6):** when a test class needs ASP.NET hosts
(in-proc lane), **each class owns its own graph**:

- `SetupOnce` creates hosts via **`HostGraphFactory`** (`tests/common/timewarp-testing`,
  task **145-002**): `CreateApiAsync` / `CreateWebWithApiAsync` / `CreateWebApiYarpAsync` —
  explicit Api→Web→Yarp order; returns a **`HostGraph`** (`IAsyncDisposable`).
- `CleanUpOnce` **must** `await graph.DisposeAsync()` (reverse order) and null the static.
  Never leave in-proc hosts (web=base, web-http=base+1, api=base+255, yarp=base+1443/+1444)
  to process exit.
- **Never share** ASP.NET hosts across classes via process-static / `Lazy` / assembly singletons
  (that was the Fixie mental model; TimeWarp.Fixie actually rebuilt the provider **per class**
  anyway — see task 143). Ad hoc process-static sharing is never the answer — use **C-share**
  (below) when sharing is actually warranted.
- **Documented exception (no dispose required):** Testcontainers postgres process-static
  `Lazy` in foundation/infra tests — Ryuk reaps containers at process exit; do **not** cite that
  as precedent for sharing Kestrel hosts.

**C-share host lifetime (task 145-008 — Jaribu session-scoped fixtures, `TimeWarp.Jaribu` ≥
1.0.0-beta.15):** C-create (above) is still the **default** for any test class — one owned host
graph per class, disposed in `CleanUpOnce`. Reach for C-share only when a suite is genuinely
**expensive AND multi-class closed-box** (e.g. a full `Aspire.Hosting.Testing`
`DistributedApplication` boot shared by several test classes in the same suite — the SPA suite's
`SpaSessionFixture` is the shipped exemplar, `tests/container-apps/web/web-spa-integration-tests/infrastructure/spa-session-fixture.cs`).
Do not reach for it just because a fixture is mildly annoying to construct — C-create's per-class
in-proc `HostGraphFactory` boots are already cheap; session sharing is for the closed-box tax.

- **Base type:** `SessionHostFixture<TInner>` (`tests/common/timewarp-testing/session-host-fixture.cs`)
  — a suite declares ONE sealed subclass whose `CreateAsync()` delegates to the EXACT SAME
  factory function its C-create callers already use (no duplicated boot logic), so the
  per-class and session-scoped shapes never drift apart.
- **Explicit registration, once per suite:** call `RegisterSessionFixture<TFixture>()` from a
  single dedicated `[ModuleInitializer]` (its own file, separate from each class's own
  `RegisterTests<TClass>()` initializer — Jaribu's `Register` throws on double-registration).
- **Consuming classes:** `SetupOnce` calls `await SessionFixture.GetAsync<TFixture>()` instead of
  the per-class factory. `CleanUpOnce` must **not** dispose the fixture — the Jaribu session hook
  (MTP `CloseTestSessionAsync`, or the standalone/session-of-one wrap) disposes it exactly once
  when the outermost session ends; null the local static reference only.
- **Anti-pattern warning:** never reach for a process-static `Lazy<T>` or a bare static field to
  "share" a host across classes — that reintroduces the undisposed/refcounted bug class this
  design exists to avoid. If a fixture needs sharing, it goes through `RegisterSessionFixture` /
  `SessionFixture.GetAsync`, never ad hoc statics.
- **Lazy + skip-aware:** a class with no `SetupOnce` (e.g. an all-`[Skip]` class) never calls
  `GetAsync` and therefore never triggers the shared fixture's boot — preserve this when adding
  or un-quarantining tests in a session-shared suite (see the SPA suite's quarantined
  weather-forecast class).
- **Suite-shaped vs co-located coverage:** this composes cleanly for suite-shaped `tests/`
  projects (the whole assembly's module initializers always run together, so registration is
  never partial). For co-located single-file runfiles that might want session sharing while
  still working under bare `dotnet run <file>.cs`, the registering file and the consuming file(s)
  would need to be the same file (or the type simply isn't shared when run alone) — no co-located
  exemplar exists yet; treat this as an open follow-up if a co-located suite ever needs it.

## Host lanes

Two lanes. Do not move a DI-substitution test onto Aspire to "use the real host."

| Lane | Use for | Auth |
|------|---------|------|
| In-proc (`HostGraphFactory`, `WebApplicationHost`, timewarp-testing) | mediator, pipeline, BFF mocks, DI substitution. Ports live only in `InProcTestPorts`: `TIMEWARP_TEST_PORT_BASE` when set, else a base hashed from the checkout root (the directory holding the `.slnx`) into 20000–30500 on 1500 steps (every port below the Linux ephemeral range), so parallel worktrees get different ports. A taken port fails with the base and the override variable; it is never moved. `dev test` runs projects in parallel (`--max-parallel`, `--max-integration`) and gives each running project its own base: the checkout's base, then the next slots. Suites that boot an Aspire AppHost run one at a time. | `MockAccessTokenProvider` as a DI override, and real passkey-ceremony cookies. Register mock SPA auth only through `MockAuthenticationRegistration` (TWA0021). |
| Closed-box (`Aspire.Hosting.Testing`) | topology, ingress, multi-resource, process isolation (for example FastEndpoints discovery across an AppDomain) | No DI substitution across the process wall. Dynamic Aspire ports. `Authentication:UseMock` plus header `X-TimeWarp-Mock-Principal-Id` for authenticated ingress, and only in Development/Testing. Production never honors the flag (`tw-deploy`). |

```csharp
#!/usr/bin/env -S dotnet --
#:project <path-to-the-layer-project-this-test-needs, e.g. $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj>
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211

#region Purpose
// One honest line: what this runfile proves.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace Your.Slice.Namespace
{
  // Jaribu test classes — see the two exemplars above.
}
```

- `#:property PublishAot=false` — .NET 11 file-based apps default `PublishAot=true` (since .NET 10), which bakes
  in reflection-disabling runtime feature switches and breaks
  `ContractSerializationDefaults`-style reflection-based JSON.
- `#:property NoWarn=$(NoWarn);…` — **the `$(NoWarn);` prefix is required.** A bare
  `NoWarn=CA1707;…` literal *replaces* the property rather than appending to it, silently
  un-suppressing everything `Directory.Build.props` already accumulated (CA1052/CA1515/RCS1102
  are already ambient from `source/container-apps/Directory.Build.props` and don't need
  re-listing here; CA1707/CA1849/IDE0161/IDE0021/IDE0058/IDE0211 are the ones this runfile shape needs on
  top of that). IDE0211 ("convert to Program.Main") is a .NET 11 file-based-app false positive:
  these programs are top-level by design, and a Program.Main rewrite would not be a `dotnet run file.cs`.
  The classification of these ids, and of the extra ids some runfiles add (CA2000, IDE0005, IDE0007, IDE0008), is the one runfile block in `msbuild/analyzer-exception-inventory.txt`.
- The `#if !JARIBU_MULTI` / `return` / `#endif` block MUST stay wrapped in the `//-:cnd:noEmit` /
  `//+:cnd:noEmit` escape (TWA0008) — without it, `dotnet new`'s conditional processor strips the
  `#if`/`#endif` directive lines from the generated app's copy while keeping the `return`
  unconditional (task 134 finding M1), breaking the family `JARIBU_MULTI` aggregator build.
  `dev template-smoke` tier 1 regression-tests this for the two exemplars; tier 3 runs the
  generated aggregators via MTP.
- A runfile stays at 500 lines or fewer (TWA0038 fails the build above that). Split a long one
  by scenario into several runfiles. Put helpers that more than one of them needs in a support
  file in the same folder, and have each runfile pull it in with `#:include <support-file>.cs`
  after its other `#:` lines. The support file name ends in `-tests.cs`, so the family
  aggregator compiles it once. It has a Purpose
  region and the namespace block with helper types only: no shebang, no `#:` lines, no
  `JARIBU_MULTI` block, and no test classes. Every runfile and support file in a family compiles
  into one aggregator assembly, so each type name must be unique across the family. Example:
  `features/feedback/feedback-triage-world-tests.cs`, used by `feedback-triage-tests.cs`,
  `feedback-admin-tests.cs`, and `feedback-owner-name-tests.cs`.
- New runfiles that introduce additional `#:project` dependencies must extend the matching
  family aggregator's `ProjectReference` list (`web-jaribu-tests` / `api-jaribu-tests`).
- `dev template-smoke` tier 3 runs each family aggregator via MTP and asserts exit 0,
  `failed == 0`, `total > 0`, and `total == succeeded + skipped`. That guards silent
  zero-discovery (co-located files excluded by template config). New family aggregators
  still need a `JaribuFamilyAggregators` entry (`RequiredFamilies` + `RelativeProjectDir`).
- On PRs and pushes, `dev template-smoke` runs all three tiers on `SmokeDefault` and builds the
  `SmokeNoPostgres` solution with the same packages (why: task 722, a missing import escaped to release).
  `--matrix` runs all tiers on both and adds the remaining flag-off variants (`SmokeNoApi`, `SmokeNoWeb`,
  `SmokeNoGrpc`, `SmokeNoYarp`), `SmokeNoApiNoGrpc` (api and grpc off, yarp and web on;
  why: task 623, an instance keeps yarp and turns api and grpc off), and
  `SmokeWebOnly` (api, grpc and yarp off); run it locally when
  a change touches `#if flag` regions or template symbols. `--variant <name>` runs one of them.
  Flag-owned test projects and files outside the aggregators are listed in `FamilyTestArtifacts`;
  a new one needs an entry there. `--app-tests` also runs each generated app's test projects (aspire-tests,
  integration, Playwright) under the tier 3 gate, and the aspire-tests need Docker. CI runs
  `--matrix --app-tests` nightly from `master`. To run that nightly against a branch without
  waiting, dispatch it: `gh workflow run workflow.yml --ref <branch> -f mode=nightly`. A failed
  nightly emails the user who last changed the workflow's cron line; file a kanban task from it.
- `#region Purpose` is never suppressed (TWA0004) — write the real one-line reason, not a
  placeholder.

Adding or changing a function or layer means editing only the JSON — the change applies to every
family:

1. Add the entry (e.g. a new `"validator": "application"` pair, or a new `unroutedLayers` entry).
2. Build the analyzers project (or a full solution build) so both generated files regenerate.
3. **Do a full rebuild, not an incremental one.** Analyzer DLLs can go stale under incremental
   MSBuild — a registry change that doesn't get picked up will silently keep enforcing the old
   pairing. Treat every registry edit as `dev build --clean`-worthy.
4. A layer-suffix that would nest inside another registered suffix (dual-glob-match risk) is
   rejected at generation time — the generator fails the build rather than shipping an ambiguous
   registry. The nesting check covers `layers` **and** `unroutedLayers` together.

## Page tests without a browser

`web-spa-integration-tests` renders a page to HTML through
`InteractiveHtmlRenderer` (`tests/container-apps/web/web-spa-integration-tests/infrastructure/interactive-html-renderer.cs`).
It is a `StaticHtmlRenderer` that reports an interactive `RendererInfo`, so a page that fetches
only when interactive runs that fetch. Use it; do not declare another one in a test class.

`StaticHtmlRenderer` never calls `OnAfterRender` or `OnAfterRenderAsync`, even with that
`RendererInfo`. When the page under test does work in `OnAfterRenderAsync`, call
`await InteractiveHtmlRenderer.InvokeAfterRenderAsync(page)` after `QuiescenceTask` and after each
action the test sends, which is when a circuit would run it. `firstRender` defaults to `false`.
Example: `features/profiles/profile-page-prefill-tests.cs`.

## One test run for several classes

A suite that boots Aspire and Postgres (`web-spa-integration-tests`, `aspire-tests`) pays that boot
once per `dotnet test` process. Separate runs for each class pay it again each time. Select every
class you need in one run:

```bash
./bin/dev test --project web-spa-integration-tests --filter-class Draft_
./bin/dev test --project web-spa-integration-tests --filter-class ProfilePagePrefill_ --filter-method Draft
./bin/dev test --project web-spa-integration-tests
```

- `--filter-class` matches a substring of the class full name (namespace included) and
  `--filter-method` a substring of the method name, both ignore-case. Each takes one value;
  neither takes a list.
- To run several classes, give one substring they all share: a namespace segment, a class-name
  prefix, or a suffix. When the classes share none, run the whole project once with `--project`
  and no filter. One project run still costs one boot.
- Both options together keep the methods that match both.
- A filter that selects no test fails the project run (MTP exit code 8). Pair a filter with
  `--project`.
- From a project directory, the same run is `dotnet test -c Release -- --filter-class <substring>`.
  `./bin/dev test` is the usual form: it builds first and gives the run its own port base.
