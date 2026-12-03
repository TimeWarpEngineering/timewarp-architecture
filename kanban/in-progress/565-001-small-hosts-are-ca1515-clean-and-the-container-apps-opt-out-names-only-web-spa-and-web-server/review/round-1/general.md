# Round 1 — general
**Date:** 2026-12-03
**Scope reviewed:** branch vs master, product files (commits 04dd4efab, d5cdc9c04) plus the
task.md `## Results` and `### How to validate` record.

## Summary

The change removes the tree-wide CA1515 silence from `source/container-apps/Directory.Build.props`
and the dev CLI `NoWarn`, makes the api-server, grpc-server, and dev CLI types that no other
assembly names internal (grpc types also sealed for CA1852), and keeps five files public with
`.editorconfig` path opt-outs that each name the caller. web-spa and web-server take project
opt-outs naming 565-003 / 565-002. The suppression baseline matches the moves. Risk is low and the
work matches the spec. One hand-off gap: the new co-located runfile opt-out names task 565-004,
but the 565-004 card does not know it exists.

## Verified

- Each kept-public type has an outside caller: `WebApplicationHost<Api.Server.Program>`
  (`tests/common/timewarp-testing/applications/api-test-server-application.cs:19`,
  `test-server-application.cs:86`), `WebApplicationHost<Yarp.Server.Program>`
  (`yarp-test-server-application.cs:57`). No test names `Grpc.Server.Program`, so making it
  internal is right.
- Each `.editorconfig` path section covers one file with one public top-level type (two in
  `in-proc-test-ports.cs`: `InProcTestPorts` and the nested `BaseSource`), so no other public
  type rides along on those opt-outs.
- `GenericPipelineBehavior<,>` is registered by `[assembly: MediatorBehavior(...)]` in the same
  assembly (`mediator-behaviors.cs:10`), not by public-type scanning, so internal does not drop it.
- Every subclass of the four Nuru route-group bases was already `internal sealed`, so no CS0060.
- Targeted command (suspected bug: Nuru's generator might drop the `[NuruRouteGroup]` prefix on an
  internal base): `./bin/dev db --help` with the self-installed binary (built after 04dd4efab).
  It prints the `db commands:` table with add-migration / drop / nuke / reset / status / update.
  Not a bug.
- `.timewarp/suppression-baseline.json`: CA1515 removed from the
  `source/container-apps/Directory.Build.props` and `tools/dev-cli/Directory.Build.props` entries;
  `.editorconfig` CA1515 = 5 matches the five new sections; web-spa and web-server csproj entries added.
- The `**/*-tests.cs` opt-out is a disclosed deviation from "web-spa and web-server only": the
  co-located Jaribu runfiles had been covered by the tree silence, and template-smoke failed
  without it. It is in the implementer restatement and in Results, and 565-004 covers that shape.
- The Ramani pin bump (beta.26 → beta.27) is a boy-scout fix for the attest `package-pin-currency`
  check, recorded in `## Session`.
- Recorded gates cover the change: self-install, `./bin/dev build` 0 warnings,
  `./bin/dev template-smoke` SUCCEEDED, one co-located runfile and the in-proc-ports test run,
  `ganda repo audit` exit 0.

## Issues

### Issue 1 — Severity: suggestion
- File: .editorconfig:429 (`[source/container-apps/**/*-tests.cs]`), with
  kanban/to-do/565-004-test-projects-prove-whether-jaribu-discovers-internal-test-classes-then-act-on-it/task.md
- Description: This change creates a new CA1515 opt-out for co-located runfiles and its reason
  names task 565-004. The 565-004 card still says the only opt-out to resolve is the one in
  `tests/Directory.Build.props` ("delete the opt-out from `tests/Directory.Build.props`" / "keep one
  tests-tree opt-out"). A 565-004 worker following the card can finish and leave this section
  behind: a stale path-wide silence under `source/container-apps`, the kind of opt-out this task
  family exists to remove. The card and the code need to agree.
- Suggestion: In this PR, add one line to the 565-004 card's `### What` saying that the co-located
  runfile shape is silenced by the `.editorconfig` section `[source/container-apps/**/*-tests.cs]`
  (added by 565-001), and that 565-004 removes it or rewrites its reason, together with the
  `tests/Directory.Build.props` line and its `.timewarp/suppression-baseline.json` entry.
- Status: open
