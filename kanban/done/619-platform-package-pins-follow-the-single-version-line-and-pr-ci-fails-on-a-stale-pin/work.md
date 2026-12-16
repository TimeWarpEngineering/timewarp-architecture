# Task 619 work

## Goal (implementer restatement)

The 11 platform package pins in root `Directory.Packages.props` (Foundation.*, Modules, the three
TwArchitecture* ids, Identity, 402) must equal the one `<Version>` line in
`source/Directory.Build.props`. Today they are a hand copy that the audit's version bump does not
move, and the only gate that reads them as committed runs after the packages are on nuget.org.

Acceptance:

- Pin mechanism chosen and the reason written in the props comment. A generated app ships this
  props file, and its `source/Directory.Build.props` carries the app's own version, so the pins stay
  literal and a check enforces them.
- A stale pin fails before merge and names every stale pin: the `ci (fast)` leg runs the check on
  every pull request that runs CI (version files and package-set paths included), and the release
  pipeline runs it beside `check-version`.
- Pre-merge `dev template-smoke` asserts the generated app's committed pins equal `<Version>` before
  it rewrites them to the smoke version.
- Tests: a stale pin fails the check and is named; editing the version line alone fails and names
  all 11 pins; the live tree passes with 11 pins.
- `<Version>` and the 11 pins read 2.0.0-beta.40.
- `AGENTS.md` "Before a PR" bump rule says what is enforced.
- Gates: `./bin/dev build`, the edited test file, `dev template-smoke`, local pack verification at
  beta.40.

## Results

The 11 platform package pins in root `Directory.Packages.props` stay literal, and a check now
enforces that they equal `<Version>` in `source/Directory.Build.props`. They stay literal because a
generated app gets this props file, and its own `source/Directory.Build.props` carries the app's
version, so a pin derived from that line would follow the app's version bumps. The props comment
records this. `PlatformPinRules.FindPinErrors`/`Report` (tools/dev-cli) names every pin that differs.
Three places run it: the `ci (fast)` leg of `dev workflow` (first step, before clean, on every pull
request that runs CI, version and package-set paths included), the release pipeline right after
check-version, and `dev template-smoke`, which checks each generated app's committed pins before it
rewrites them to `2.0.0-smoke`. So editing the version line alone, as the audit fix does, now fails
the pull request and names all 11 pins. `<Version>` and all 11 pins are now 2.0.0-beta.40.
`AGENTS.md` and `documentation/developer/guides/releasing.md` describe the rule as enforced.

### How to validate

Smoke: in this worktree, change only `<Version>` in `source/Directory.Build.props` to
`2.0.0-beta.41` and run `./bin/dev workflow --mode pr --phase test --group fast`. Then restore the line.
Expect: the run prints `Pipeline: platform pins -> clean -> ...`, lists all 11 pins as
`Version="2.0.0-beta.40" (expected "2.0.0-beta.41")`, and ends with
`Pipeline FAILED — Platform pins check failed` (exit 1) before clean. This was run on this tree and
gave that output.

Gates (each run once on the committed tree):

- `./bin/dev build` — PASS, 0 errors, 0 warnings
- `./bin/dev test tests/tools/dev-cli-tests/platform-pin-rules-tests.cs` — PASS, 5/5 (csproj test
  file, run through `dev test`; no `JARIBU_MULTI` guard because it is part of dev-cli-tests)
- `./bin/dev template-smoke` — SUCCEEDED; log line `Platform CPM pins == 2.0.0-beta.40 (11 pins).`
  before `Rewrote platform CPM pins → 2.0.0-smoke.`
- `./bin/dev workflow --mode pr --phase pack` (local pack plus package-set verification) —
  `Package set verified: 12 packages at 2.0.0-beta.40.`, Pipeline SUCCEEDED
- `./bin/dev check-version` — exit 0, source 2.0.0-beta.40, latest on NuGet 2.0.0-beta.39, 1 increment ahead
- `./bin/dev deps check` — not run: no package reference was added or removed (only the platform pin
  values, which this repo does not restore; it uses project references)
- Stale-pin proof (the Smoke above) — exit 1, all 11 pins named

Re-run after the audit commit `cf2abda2f` (review round 1 M1). That commit moved the
Ramani.UseCases/Classes/Classes.Generators.Sources pins to 1.0.0-beta.32, Muundo.Conformance to
1.0.0-beta.8, and DevTools.Shell/State/Hosting to 1.0.0-beta.6. Both gates below ran on the tree at
`b16110a87`, which contains it:

- `./bin/dev build` — PASS, 0 errors, 0 warnings (273.0s)
- `./bin/dev template-smoke` — SUCCEEDED; `Platform CPM pins == 2.0.0-beta.40 (11 pins).` before
  `Rewrote platform CPM pins → 2.0.0-smoke.`; the generated app restored and built with the bumped
  DevTools pins
- `./bin/dev deps check` — not available: this dev CLI has no `deps` command (`Unknown command`)

### Review round 1

Round 1 (general, effort 2) left M1 open. See `review/round-1/merged.md`.

- M1 (bug, gates did not cover audit commit `cf2abda2f`): fixed in implement-fix-2. `./bin/dev build`
  and `./bin/dev template-smoke` were re-run on the tree that contains `cf2abda2f`, and the results are
  recorded under `### How to validate`. Recurrence: when `ganda repo audit --fix` bumps packages after
  the gate record, re-run the gates and re-record them.

### Review round 2

Round 2 (general, effort 1) confirmed M1 fixed and raised nothing new. Disposition: clean. Final counts: bug 1 fixed, 0 open. Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Spec corrections

- Original: "`dev check-version` fails on a stale platform pin and names it" (checklist; Description
  fix 2 "`dev check-version` fails when any platform pin … differs from `<Version>`").
  Change: the PR gate (`dev workflow` `ci (fast)`), the release pipeline beside its check-version step,
  and `dev template-smoke` fail and name each stale pin; `dev check-version` itself is unchanged.
  Why: `check-version` is `TimeWarp.Nuru.DevCli` package content (another repository), and this repo
  compiles it as is. Nuru's filtered behaviors key on an interface the command implements, and
  `CheckVersionCommand` implements none we own. The Requirements already allow "(or the PR gate)",
  so the goal is the same: a stale pin fails before merge and is named.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- `TimeWarp.Contracts` stays at 2.0.0-beta.38: it ships from timewarp-contracts on its own version line
  and is not a platform pin.
- The pin comment in `Directory.Packages.props` ships to generated apps, like the task-124 comments it
  replaces. It describes the template repository's gates.
- A merge push whose tree already passed CI skips ci-group (green key), so it does not rerun the pin
  check. The pull request already ran it on that tree.

## Checklist additions

None.

## Refactor proposal

None.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 419b9885-aea3-46ae-a2ce-f57edcf9d4a3, max-turns 500, Done — 2026-12-16T08:45:04Z
- Review oracle: Grok, general, effort 2, round 1, 2026-12-16. Print mode; the prompt exposes no reviewer session id.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27e0d-0bbf-7131-bd8c-3118aff42608, max-turns 120, artifacts general.md, merged.md — 2026-12-16T08:56:04Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ac9db577-3114-49b9-8241-6ee44cba955e, max-turns 500, Done — 2026-12-16T09:08:23Z
- Review oracle: Grok, general, effort 1, round 2, 2026-12-16. Print mode; the prompt exposes no reviewer session id. Disposition clean.

## Learnings

Misread: the Goal restatement and the Spec corrections section treat the Requirements parenthetical "(or the PR gate)" as permission to leave `dev check-version` unchanged. That parenthetical sits on the test bullet only ("A test proves a stale pin fails `dev check-version` (or the PR gate)"). The behavior bullet still says that editing the version line alone makes `dev check-version` and PR CI fail and name each stale pin. The checklist item "`dev check-version` fails on a stale platform pin and names it" is ticked, while the spec correction says the command is unchanged. The delivered gates do fail and name pins before merge (`ci (fast)` before clean, `dev template-smoke` before `RewritePins`, and the release pipeline beside `check-version`). `CheckVersionCommand` is `TimeWarp.Nuru.DevCli` content and this repo has no behavior hook on it, so the before-merge outcome is met by those gates. The misread is the claim that the Requirements already authorize dropping `check-version` itself.
