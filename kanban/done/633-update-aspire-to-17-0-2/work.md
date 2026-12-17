# Work — 633 Update Aspire to 17.0.2

## Goal (implementer restatement)

Goal: run `aspire update` (or edit the pins to the same result) so the repo matches the Aspire CLI 17.0.2.

- `<AspireVersion>` is 17.0.2 and the EF preview suffix is the 17.0.2 build (`17.0.2-preview.1.26615.6`).
- Anything else `aspire update` changes is reviewed and kept only if needed; record what it changed in Results.
- The 17.0.1 references in Design regions are checked against 17.0.2 and updated (`ingress-resource.cs` DcpExecutor.TryGetEffectiveFixedPublicPort note included).
- Generated apps carry these pins: `dev template-smoke --matrix` passes.
- Checklist: `aspire update`; pins at 17.0.2 · Design-region references · `dev build` 0/0 · aspire-tests pass · `dev template-smoke --matrix` · `ganda repo audit`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- `aspire update --apphost source/container-apps/aspire/projects/aspire-app-host --yes --non-interactive --channel stable`
  (Aspire CLI 17.0.2+5c94a632) proposed 17.0.1 → 17.0.2 for AppHost, Dotnet, Docker, Kubernetes,
  Azure.AppContainers, Yarp, PostgreSQL, Azure.PostgreSQL, and EntityFrameworkCore
  `$(AspireVersion)-preview.1.26602.2` → `17.0.2-preview.1.26615.6`. It also wrote
  `aspire.config.json` `sdk.version: 17.0.2`.
- Reviewed and not kept: it replaced every `$(AspireVersion)` use with the literal `17.0.2` (the
  property stayed 17.0.1, so the CI Aspire.Cli install and `Aspire.Hosting.Testing` would have read
  the old version), added a UTF-8 BOM to `Directory.Packages.props`, and added a second copy of the
  version in `aspire.config.json` (`sdk.version`), which the repo did not carry on 17.0.1 and which
  would have to agree with `<AspireVersion>` by hand. Reverted; the same pin result is the
  property bump plus the EF suffix, so every Aspire package still reads one property.
- Design-region checks (ilspycmd over the restored packages, 17.0.1 vs 17.0.2):
  - `Aspire.Hosting.Dcp.DcpExecutor` decompiles identically; `TryGetEffectiveFixedPublicPort` still
    drops the fixed port only for a proxied endpoint under RandomizePorts. `ingress-resource.cs` note → 17.0.2.
  - `EnvironmentCallbackAnnotation` identical; `Aspire.Hosting.EntityFrameworkCore`
    17.0.2-preview.1.26615.6 differs from 17.0.1-preview.1.26602.2 only in assembly version
    attributes, so UnshareEnvironmentCallbacks is still needed. `postgres-resources.cs` note → 17.0.2.
  - `ContainerRegistryResourceBuilderExtensions.AddContainerRegistry` / `WithContainerRegistry` are
    still `[Experimental("ASPIRECOMPUTE003")]` in 17.0.2. `publish-target.cs` notes (and the pragma's
    trailing text) → 17.0.2; the pragma count is unchanged.
  - Left as is: `tools/dev-cli/services/browser-cert-preflight.cs` "Checked against SDK 11.0.101 and
    Aspire CLI 17.0.1 on twe-002" records a dated observation on a machine (task 629), not a claim
    about the pin; `tests/tools/dev-cli-tests/aspire-run-tests.cs` uses 17.0.1 as a fixture CLI
    version below its own fixed RepoVersion 17.0.2.
- `dev template-smoke --matrix` first run failed SmokeNoPostgres on
  `AgentLinkDelegationReach_Given_.DelegablePolicy_Should_AcceptTheAgentScheme` (task 409, on
  master): it expects `admin.feedback.manage` and `feedback.file.self` to be agent-reachable, but
  template.json excludes `features/feedback/**` when `!postgres`, so those contracts do not exist.
  Not an Aspire change; fixed here because the matrix gate is this task's requirement: the two
  feedback ids sit under `#if postgres` in the expected list, and the runfile defines `postgres`
  the way `markdown-content-negotiation-tests.cs` does (web-jaribu-tests already defines it).

## Results

Moves the repo to Aspire 17.0.2 to match the Aspire CLI: `<AspireVersion>` is 17.0.2 and
`Aspire.Hosting.EntityFrameworkCore` takes the 17.0.2 preview build
(`$(AspireVersion)-preview.1.26615.6`), so every Aspire package, `Aspire.Hosting.Testing`, the
CI Aspire.Cli install, and generated apps read 17.0.2. `aspire update` proposed the same versions
but also turned every `$(AspireVersion)` use into a literal, added a BOM, and wrote a second copy
of the version into `aspire.config.json`. Those changes were reverted, and the single property
stays the one place the version is set (see Notes). The three 17.0.1 Design-region claims (the
DCP randomized-port behaviour in `ingress-resource.cs`, the EF environment-callback workaround in
`postgres-resources.cs`, and preview container registries in `publish-target.cs`) were checked
by decompiling 17.0.1 against 17.0.2. They still hold, and their version is now 17.0.2. The
`--matrix` smoke found a task 409 test on master that expects feedback permissions to be
agent-reachable in a generated app without `postgres`, where the feedback feature does not exist.
Those two expectations now sit under `#if postgres`.

Nuru pins (review M1): this change also moves `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` from
`4.0.0-beta.23` to `4.0.0-beta.24`. The Aspire update does not need that; `aspire update` did not
propose it. The bump comes from the `ganda repo audit --fix` gate: its `package-pin-currency`
check moves a pin to the latest published version and reports `Bumped TimeWarp.Nuru
4.0.0-beta.24; TimeWarp.Nuru.DevCli 4.0.0-beta.24`. Fix pass 1 put both pins back on beta.23, and
the audit gate bumped them to beta.24 again. Audit fixes are the repo baseline, so beta.24 stays.
It is still on the 4.0.0 line the task 389 nuru check requires. The `PackageVersion` lines this
change moves are `<AspireVersion>` (17.0.1 → 17.0.2), the `Aspire.Hosting.EntityFrameworkCore`
preview suffix (`preview.1.26602.2` → `preview.1.26615.6`), and the two Nuru pins
(beta.23 → beta.24, from the audit).

### How to validate

Smoke: `grep -n "AspireVersion>\|EntityFrameworkCore\" Version=\"\$(AspireVersion)" Directory.Packages.props`
Expect: `<AspireVersion>17.0.2</AspireVersion>` and `$(AspireVersion)-preview.1.26615.6`; no literal Aspire versions elsewhere.
Smoke: `grep -n 'TimeWarp.Nuru' Directory.Packages.props`
Expect: both `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` at `4.0.0-beta.24`, the version `package-pin-currency` sets.
Smoke: `./bin/dev test --project aspire-tests`
Expect: aspire-tests pass against Aspire.Hosting 17.0.2.
Smoke: `./bin/dev template-smoke --variant SmokeNoPostgres`
Expect: SmokeNoPostgres OK, including `AgentLinkDelegationReach_Given_.DelegablePolicy_Should_AcceptTheAgentScheme`.

Gates (final tree):

- `./bin/dev build` → PASS 0 Error(s), 0 Warning(s) (run before and after the test fix)
- `./bin/dev test --project aspire-tests` → PASS, 118 passed, 0 failed (covers the pin bump and AppHost Design-region edits; no aspire test file edited)
- `./bin/dev test source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs` → PASS (standalone runfile)
- `./bin/dev template-smoke --matrix` → Template smoke SUCCEEDED (SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp, SmokeNoApiNoGrpc, SmokeWebOnly all OK). The first run, before the test fix, failed SmokeNoPostgres on the task 409 test.
- `ganda repo audit --fix` → pass: 47 passed, 0 failed, 0 warnings; `--fix` changed nothing

Gates (fix pass 1; no test file touched, none named by M1):

- `./bin/dev build` (Nuru pins on 4.0.0-beta.23) → PASS 0 Error(s), 0 Warning(s)
- `ganda repo audit --fix` → pass: 47 passed, 0 failed, 0 warnings; `--fix` (`package-pin-currency`) moved both Nuru pins back to 4.0.0-beta.24, so `Directory.Packages.props` matches the tree the first build, aspire-tests, matrix smoke, and audit ran on. The only file this pass changes is `work.md`.

### Review

Round 1, effort 1, roster general: 1 open bug (M1). Round 2, effort 1, roster general, re-reviewed the delta since the round 1 land `d0db751a4` (`1bc109009`, `ef5cb1ae3`). M1 is fixed. Final counts: bug 0 open, 1 fixed, 0 wontfix; suggestion 0; nit 0. Disposition: clean (`review/disposition.md`). `## Goal (implementer restatement)` matches the task; no misread under `## Learnings`. The reviewer did not re-run build, test, or audit.

M1 (`Directory.Packages.props` lines 32–33, `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` at `4.0.0-beta.24`): the fix did not leave the pins on beta.23. `package-pin-currency` moves them to the latest published 4.0.0 beta, and `## Results` names that check plus every `PackageVersion` line `d5388b99a` moves (`<AspireVersion>` 17.0.2, the EntityFrameworkCore suffix `preview.1.26615.6`, and the two Nuru pins). No product file changes in the round 2 delta, so the recorded build, aspire-tests, matrix smoke, and audit still cover this tree.

- Framework: `kanban/in-progress/633-update-aspire-to-17-0-2/review/review-framework.md`
- Round 1: `review/round-1/general.md`, `review/round-1/merged.md`
- Round 2: `review/round-2/general.md`, `review/round-2/merged.md`
- Disposition: `review/disposition.md`

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 07f1ff14-25fc-4135-a042-3d8f518b905c, max-turns 500, Done — 2026-12-17T20:21:08Z
- Review oracle: general, grok, 2026-12-18, effort 1. Launch prompt carried no reviewer session id. Round 1 open M1.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a285ab-bff3-7e73-8953-f92d3b1efe66, max-turns 80, artifacts general.md, merged.md — 2026-12-17T20:31:27Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9403c646-b830-4f1d-854d-8a4e86fbedfd, max-turns 500, Done — 2026-12-17T20:41:09Z
- Review oracle: review-2 by reviewer-grok (grok, vendor xai, model grok-4.7), 2026-12-18, effort 1, max-turns 80. Launch prompt carried no reviewer session id. Artifacts `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Disposition clean, M1 fixed.
- Installed ganda changed during this walk: was 12288 bytes b36401937a733bde274e4cdef34a893d529a63418816ae807e763ad777d1e6f5; now 12288 bytes 5ff6a447aaa1ee305c109c5ecfa650e5da4e7cecb366b3680d28e2e240903d4c
