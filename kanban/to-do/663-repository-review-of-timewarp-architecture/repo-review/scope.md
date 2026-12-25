# Repository review scope

- Trigger: ganda repo review (comprehensive), 2026-12-23
- Repository: TimeWarpEngineering/timewarp-architecture
- Source checkout: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-architecture/master (branch master)
- Host task: 663 (kanban/to-do/663-repository-review-of-timewarp-architecture)

## Snapshot identity

- Reviewed revision: 030c91b606a6370fdd48f77478556b1018b1db3f
- Local change identity: e69de29bb2d1d6434b8b29ae775ad8c2e48c5391
- Excluded host folder: kanban/to-do/663-repository-review-of-timewarp-architecture
- Host checkout (not the reviewed snapshot): /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-architecture/task-663-repository-review-of-timewarp-architecture at af31da6955a44634c2f292ed97e355c8248c3d1c

Identity and changed paths are the Flow 253 identity and per-path commands, run in the source
checkout with `<sha>` = the reviewed revision and `<host>` = the excluded host folder.

## Changed paths

- none

## Boundaries

Written by claude-opus-5-6 / 2b983df6-b8b7-4e04-bbc5-7dfce6f0c204 on 2026-12-23. The source checkout was clean.
Its `HEAD` had moved from the reviewed revision to af31da695; the only change was in the excluded host folder.

The list below is the unit list for the boundary-review phase, in risk order: public API and
correctness-critical code first. Each tracked file outside `kanban/` (3221 files) belongs to exactly one
boundary. When two paths match, the longer path wins. File counts include tests that sit beside the code.

`W` means `source/container-apps/web`.

| Order | Slug | Paths | Files | Lines | Why this order |
|-------|------|-------|-------|-------|----------------|
| 1 | `identity` | `source/libraries/timewarp-identity/`, `W/features/identity/`, `W/platform/identity-host/`, `W/platform/web-bot-auth/`, `source/container-apps/api/platform/identity-host/`, `source/container-apps/api/features/agent-bearer-sample/`, `tools/agent-identity-cli/` | 266 | 21k | hand-written WebAuthn, tokens, sessions; a published package |
| 2 | `authz` | `W/platform/authorization/`, `W/platform/agent-discovery/`, `W/features/agent-links/`, `W/features/agent-chat/`, `W/features/authorization/`, `W/features/admin/` | 219 | 25k | permissions, delegated agent rights, MCP endpoint, stored chat keys |
| 3 | `payment` | `source/libraries/timewarp-402/`, `W/features/agentic-checkout/`, `W/features/tip/`, `W/features/metered-capability/`, `W/platform/payment/`, `W/platform/abuse/`, `source/container-apps/api/platform/metering/` | 140 | 15k | money path, ledger, anonymous endpoints, rate limits; a published package |
| 4 | `hosts` | `W/projects/web-server/`, `W/projects/dev-tools-host/`, rest of `source/container-apps/api/`, `source/container-apps/grpc/`, `source/container-apps/yarp/`, `source/container-apps/aspire/`, `source/foundation/` except the generators, `source/libraries/timewarp-modules/` | 209 | 13k | pipeline order, ingress, deploy; 5 foundation packages and Modules |
| 5 | `analyzers` | `source/analyzers/`, `source/foundation/foundation-contracts-generators/`, `goldens/` | 146 | 18k | emitted code reaches every generated app; 3 packages |
| 6 | `slices` | rest of `W/features/` and `W/platform/`, and `W/projects/` web-domain, web-application, web-contracts, web-ids, web-infrastructure | 318 | 43k | persistence, uploads, settings, secrets; 79 files are EF migrations |
| 7 | `template` | `.template.config/`, `timewarp-templates/`, `msbuild/`, root build and config files, `source/Directory.Build.props` and the shared props and targets in `source/container-apps/` and `W/`, `.github/`, `.githooks/`, `skills/`, `evals/`, `documentation/`, `assets/`, all other root and dot folders | 168 | 25k | what a consumer receives; documentation drift |
| 8 | `spa-app` | `W/projects/web-spa/features/application/` | 209 | 17k | agent surface, command palette, app chrome |
| 9 | `spa-core` | `W/projects/web-spa/` outside `features/`, plus `features/base/` and `features/notification/` | 282 | 21k | API clients, state pipeline, components, TypeScript |
| 10 | `spa-features` | `W/projects/web-spa/features/` except application, base, notification | 299 | 17k | page slices |
| 11 | `dev-cli` | `tools/` except `agent-identity-cli/` | 163 | 21k | build, deploy, release, smoke; ships in apps |
| 12 | `tests` | `tests/` | 802 | 127k | test hosts, conformance model, coverage gaps |

Notes for reviewers:

- `kanban/` is out of scope as a review target. It is history, reached with `ganda why`.
- A finding on a file another boundary owns goes in as a cross-boundary note in the boundary file.
  Synthesis turns it into an `RR-x-NN` finding.
- Generated code to read: `goldens/`, and `artifacts/generated/<project>/` in the source checkout.
  `artifacts/` is git-ignored build output and may be older than the snapshot. Confirm against the generator.
- `state.md` names one boundary per unit. A reviewer model other than the previous one is preferred.

## Budgets

| Budget | Limit | Reason |
|--------|-------|--------|
| Boundary reviews | 12 | raised from the seeded 6; six boundaries would mix unrelated concerns or skip half the source |
| Files per boundary reviewer | 60 | raised from the seeded 40; most boundaries hold 140 to 320 files |
| Challenge rounds | 2 | seeded value; the reference caps it at 2 |
| Debate iterations each | 3 | seeded value |
| Launcher units per run | 24 | seeded value; the planned units are inventory, 12 boundaries, synthesis, up to 2 challenge rounds, disposition, and recommendations (18) |

At 60 files each, the 12 reviewers can read at most 720 of the 3221 files. Expect most areas to be
`sampled`, not `examined`. A reviewer reads the riskiest files first and records the rest as `skipped`, reason
`budget`, in `coverage.md`.

## Out of scope for this review

No build, restore, test run, or audit. Recorded results may be cited. No product edits, no tasks filed.

Status: complete
