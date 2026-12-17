# Task 632 work

## Goal (implementer restatement)

Move the 14 outdated pins in the task table (root `Directory.Packages.props`: MessagePack 3→4
major, Microsoft.CodeAnalysis.Analyzers 5.13, Roslynator 5.1, MSBuild Framework/StringTools
18.13.1, Playwright, NBitcoin.Secp256k1, OpenTelemetry exporter/hosting, Scalar, libphonenumber,
simple-icons) to their current stable releases. Aspire packages stay on `$(AspireVersion)`. The
four compiler-bound Roslyn pins (CSharp, CSharp.CodeStyle, CSharp.Workspaces, Workspaces.MSBuild)
stay on 5.12.0 per the spec correction Steven made in `task.md`.

Acceptance:

- each of the 14 pins is at the table's target or a later stable release;
- `dev build` is 0 warnings / 0 errors without any new suppression; new analyzer findings from
  Roslynator 5.1 / CodeAnalysis.Analyzers 5.13 are fixed in code (or a wrong rule is justified in
  Results before its severity changes);
- MessagePack 4 passes aspire-tests, and its pin comment names 4.x and task 632 (or the pin is
  removed with the reason);
- generated apps carry the pins: `dev template-smoke --matrix` passes;
- `ganda nuget outdated` lists none of the 14 (only the four Roslyn 5.12.0 pins may remain).

## Results

14 of the 18 outdated pins in root `Directory.Packages.props` move to current releases:
MessagePack 4.1.1 (major), Microsoft.Build.Framework and Microsoft.NET.StringTools 18.13.1,
Microsoft.CodeAnalysis.Analyzers 5.13.0, Roslynator (three packages) 5.1.0, Microsoft.Playwright
1.66.0, NBitcoin.Secp256k1 4.0.5, OpenTelemetry.Exporter.OpenTelemetryProtocol and
OpenTelemetry.Extensions.Hosting 1.22.0, Scalar.AspNetCore 3.5.2, libphonenumber-csharp 9.0.45,
and timewarp-simple-icons 16.41.0. The four compiler-bound Roslyn pins
(Microsoft.CodeAnalysis.CSharp, CSharp.CodeStyle, CSharp.Workspaces, Workspaces.MSBuild) stay at
5.12.0. The newest .NET 11 SDK (11.0.101, the `global.json` pin; release metadata checked
2026-12-17) ships compiler 5.12, and 5.13.0 does not build: CodeStyle 5.13.0 is CS9057 ("references
version 5.13.0.0 of the compiler, which is newer than the currently running version 5.12.0.0"),
and the analyzer projects' CSharp reference sets the compiler version their shipped analyzers ask
for, so 5.13.0 there would be CS9057 in every generated app. The Workspaces pins move with CSharp
because their Common dependency is exact (NU1107 otherwise). A comment at the pins names this and
says to move all four when `global.json` takes an SDK whose compiler is 5.13. Roslynator 5.1.0 and
Microsoft.CodeAnalysis.Analyzers 5.13.0 raised no new diagnostics. MessagePack's pin is still
needed (StreamJsonRpc 2.25.29 floors it at 2.5.302, which carries GHSA-qhrr-8q5h-9q3h); its comment
now names 4.1.1 and task 632. MessagePack 4 is a rewrite: 13 types StreamJsonRpc's
MessagePackFormatter references are gone and MessagePack.Annotations leaves the graph (checked by
reading StreamJsonRpc.dll's type references against MessagePack 4.1.1's type table). Aspire.Hosting
builds its JsonRpc with SystemTextJsonFormatter, so those types never load, and aspire-tests pass on
4.1.1. The matrix smoke also surfaced a template bug from task 629: with `web` off,
`aspire-app-host/ingress-resource.cs` kept a blank line on both sides of the stripped `#if web`
region, which is IDE2000 in SmokeNoWeb. The blank line now sits inside the region.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev template-smoke --variant SmokeNoWeb`, then
`ganda nuget outdated`.
Expect: build 0 warnings 0 errors; SmokeNoWeb OK; `ganda nuget outdated` lists only the four
Roslyn 5.12.0 pins named above (Microsoft.CodeAnalysis.CSharp, CSharp.CodeStyle,
CSharp.Workspaces, Workspaces.MSBuild).

Gates run on this tree:

- `./bin/dev build`: PASS, 0 errors, 0 warnings (rerun after the ingress-resource.cs fix: PASS 0/0).
- `./bin/dev test --no-build <107 test class files>`: PASS 129 passed, 0 failed. No test file was
  added or edited; these are the classes registered in the projects the bumped packages reach:
  - tests/container-apps/aspire/aspire-tests (18 files): 15 classes passed (MessagePack 4, OpenTelemetry 1.22)
  - tests/architecture/architecture-conformance-tests (1 file): 2 classes passed (MSBuild 18.13.1 compile, SDK 18.12.4 runtime)
  - tests/analyzers/timewarp-architecture-analyzers-tests (33 files): 34 classes passed
  - tests/analyzers/timewarp-architecture-sourcegenerator-tests (26 files): 30 classes passed
  - tests/foundation/foundation-application-tests (1 file): 3 classes passed
  - tests/foundation/foundation-contracts-tests (5 files): 5 classes passed (libphonenumber 9.0.45)
  - tests/foundation/foundation-domain-tests (2 files): 15 classes passed
  - tests/foundation/foundation-infrastructure-tests (2 files): 3 classes passed
  - tests/libraries/timewarp-402-tests (19 files): 22 classes passed (NBitcoin.Secp256k1 4.0.5)
  - Not run: `contract-agreement-analyzer-tests.cs`, `endpoint-authorize-policy-agreement-analyzer-tests.cs`,
    and `foundation-domain-tests/entity-tests.cs`. `dev test` refuses them because one class name
    there is a substring of another (Jaribu `--filter-class`). CI runs them.
  - Not run: web-spa-playwright-tests (Playwright 1.66.0). CI runs the Playwright suite nightly.
- `./bin/dev template-smoke --matrix`: SmokeDefault, SmokeNoApi, SmokeNoGrpc, SmokeNoPostgres,
  SmokeNoYarp, SmokeNoApiNoGrpc, SmokeWebOnly OK; SmokeNoWeb FAILED on IDE2000 in
  ingress-resource.cs (pre-existing, task 629). After the fix:
  `./bin/dev template-smoke --variant SmokeNoWeb`: OK.
- `ganda repo audit --fix`: 47 passed, 0 failed, 0 warnings; no files changed.
- `ganda nuget outdated` (2026-12-17, resume pass): 4 outdated, exactly Microsoft.CodeAnalysis.CSharp,
  CSharp.CodeStyle, CSharp.Workspaces, Workspaces.MSBuild 5.12.0 -> 5.13.0 (out of scope per `task.md`).
  None of the 14 is listed.
- Resume pass after the spec correction: no product file changed since the gates above (only
  `task.md` and `work.md` under `kanban/`), so the build, test and smoke results above stand for
  this tree.
- `ganda repo audit --fix` (resume pass, this tree): 47 passed, 0 failed, 0 warnings; no files changed.

### Review disposition

Round 1, effort 1, roster general (grok review oracle, 2026-12-17). Counts: bug 0, suggestion 0, nit 0; open 0. Disposition: clean. No wontfix and no escalation. The goal restatement matches `task.md` (no misread). Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. Review did not re-run build, test, audit, or hooks.

## Spec corrections

- Applied: Steven made this change in `task.md` (commit 34fc1ea49, 2026-12-17); the walk resumed
  on the 14-pin scope.
- Original: "Every package in the table is at its target, or a later stable release at implement
  time." and checklist "Bump all 18 pins" / "`ganda nuget outdated` shows none of these 18 outdated".
- Proposed: 14 pins move; Microsoft.CodeAnalysis.CSharp, Microsoft.CodeAnalysis.CSharp.CodeStyle,
  Microsoft.CodeAnalysis.CSharp.Workspaces, and Microsoft.CodeAnalysis.Workspaces.MSBuild stay at
  5.12.0 until an SDK whose compiler is 5.13 ships (CS9057 on SDK 11.0.101). This changes what the
  task delivers, so the walk reports Blocked for a person to make the change in `task.md` (or to
  move it to a follow-up task for the SDK bump).
- Not taken: a `Microsoft.Net.Compilers.Toolset` 5.13 reference would let this repo build with
  CodeStyle 5.13, but the shipped analyzer packages compiled against CSharp 5.13 would then need
  the same toolset in every generated app.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a07fe40c-fbdf-41e7-80b2-aa9f7e1ecb74, max-turns 500, Blocked — 2026-12-17T12:56:27Z
- Installed ganda changed during this walk: was 12288 bytes 0aad474b7ebb09d28d62bef6650bdd830d9515209220841c83f1fd22ac545d37; now 12288 bytes cd1a235963488873b624c3cf8af0009c2672066bcdb7f89c54dad6ce161ad22e
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1de4a01d-95f5-4a05-a0dd-aca2877ac632, max-turns 500, Done — 2026-12-17T13:05:38Z
- Review oracle round 1: general (grok), effort 1, roster general, turn cap 80. Disposition clean, 0 open. — 2026-12-17
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2841c-cef2-7191-b727-21ae29015dd2, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-17T13:12:18Z

## Blocked

2026-12-17: A person must change `task.md` to drop Microsoft.CodeAnalysis.CSharp, CSharp.CodeStyle, CSharp.Workspaces and Workspaces.MSBuild 5.13.0 from this task (they stay on 5.12.0, or move to a follow-up task for the next SDK). The newest SDK, 11.0.101, ships compiler 5.12, and 5.13.0 fails with CS9057. The other 14 bumps are pushed and pass all gates.

## Learnings

The implementer restatement matches `task.md` after the spec correction: 14 pins move, and the four compiler-bound Roslyn packages stay on 5.12.0. No misread.

## Review

- Round 1: Done
