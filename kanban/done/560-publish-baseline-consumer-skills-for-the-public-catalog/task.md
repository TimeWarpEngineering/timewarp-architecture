# Publish baseline consumer skills for the public catalog

## Description

`timewarp.software` aggregates `skills/*/SKILL.md` from catalog family repos. `timewarp-architecture` is already one of those repos (its 11 skills are on `https://timewarp.software/skills/`). Five baseline skills that generated apps and their analyzers rely on still live only in private `timewarp-flow`, so the catalog cannot see them and `skills add <name> https://timewarp.software/` cannot install them.

Copy those five skills into this repo's `skills/` directory, with the consumer-scope edits below, and add them to the template smoke list. The template packs `skills/**` (except `skills/**/analysis/**`), so generated apps ship the same files the site aggregates. That is the public home. Do not add this repo to `timewarp-software` `extraSkillRepos`. Do not edit `timewarp-flow` from this task.

Companion: `timewarp-flow` task 235. After this task is on `master`, that task deletes the private copies and retargets `ganda skills` sources. Until then, leave the flow copies in place.

Task 559 (in progress) may add `tw-architecture-start` to the same `requiredSkillFiles` array. Keep that row if it lands first. Do not drop it.

## Requirements

1. Copy these directories from `timewarp-flow` `master` `skills/` into this repo's `skills/`:
   - `tw-csharp` (`SKILL.md`)
   - `tw-agent-context-regions` (`SKILL.md`, `overview.md`)
   - `tw-dev-cli` (`SKILL.md`, `workflow.md`)
   - `tw-runfiles` (`SKILL.md`)
   - `tw-playwright` (`SKILL.md`)
2. Apply the consumer-scope edits in this file. Do not copy `tw-csharp-15`, `tw-dotnet-inspect`, or `tw-ilspy-decompile`.
3. Add the five `SKILL.md` paths to `requiredSkillFiles` in `tools/dev-cli/services/template-smoke/template-smoke-generated-content.cs`, in alphabetical order with the existing rows. The comment there says one entry per directory under `skills/`.
4. `./bin/dev lint-skills` passes (pinned vally `0.19.0`, `tools/dev-cli/vally-cli.version`). On flow, vally `0.19.0` already passes the other four. `tw-csharp` fails `valid-refs` until the ADR link below is removed.
5. If this repo's version check requires a bump because shipped template content changed, bump in this task. Do not invent a second skills repo.

## Consumer-scope edits

`why:` on each skill edit: `timewarp-flow task 235 (2026-12-02)`.

### `skills/tw-csharp/SKILL.md`

- Delete the markdown link to `../../documentation/developer/conceptual/architectural-decision-records/0013-adopt-kebab-case-file-naming-convention.md`. vally `valid-refs` fails it as `outside-skill-dir` (line 148 on the flow copy).
- Delete the bullet that points at Ganda `documentation/developer/standards/file-naming.md`. That file is not part of this public skill.
- Replace those two bullets with one line: this skill is the rule for kebab-case file names. No other document is required to apply it.
- In `### C# 15 and .NET 11`, do not name `tw-csharp-15` as required reading. That skill is 1031 lines and fails vally `spec-compliance` (limit 500), and it stays private. State that C# 15 feature notes are outside this skill, and that style for those features stays the style in this skill.

### `skills/tw-dev-cli/SKILL.md`

- `dev build-ganda` exists only in the `timewarp-ganda` repository. Other repositories do not have that command. The consumer loop is `dotnet run --file tools/dev-cli/dev.cs -- self-install`, then `./bin/dev build` and `./bin/dev test`.
- Keep `self-install` and `dotnet publish` of `PublishAot=true` projects on the deploy path.

### `skills/tw-dev-cli/workflow.md`

- `ganda repo audit` scaffolding of `.github/workflows/workflow.yml` is optional org tooling. Consumers keep the filename `workflow.yml` and the YAML in this skill. They do not need ganda. Do not tell them to use `ci-cd.yml`.
- The note that ganda runs `self-install` first applies only to the `timewarp-ganda` repository. Other repositories invoke the workflow step handlers in-process.

### Leave unchanged

`tw-runfiles` and `tw-playwright` passed vally `0.19.0` with no private-repo path and stay as copied. `tw-agent-context-regions` keeps its reference to this template's Purpose analyzer. Review round 1 corrected that id from `TWPA0004` to `TWA0004`, the id this template reports.

## Goal (implementer restatement)

Generated apps and the public catalog read `skills/` from this repository. Five skills those apps already follow — C# style and file names, Purpose and Design regions, the dev CLI, runfiles, and Playwright — exist only in private timewarp-flow, so the catalog cannot list them and `skills add` from timewarp.software cannot install them.

Copy those five directories into this repo's `skills/`, with the consumer edits in this file, and require their `SKILL.md` files in the template smoke list, in alphabetical order beside the skills already there. Keep a `tw-architecture-start` row if it is already in that list. Leave timewarp-flow and timewarp-software unchanged, and do not copy `tw-csharp-15`, `tw-dotnet-inspect`, or `tw-ilspy-decompile`.

The public C# skill stands alone for kebab-case file names, and it does not send readers to the private C# 15 skill. The public dev CLI skill's loop is self-install, then `./bin/dev build` and `./bin/dev test`. `build-ganda` stays a timewarp-ganda command. `self-install` and `dotnet publish` of `PublishAot=true` projects stay on the deploy path. Workflow scaffolding from ganda is optional; consumers keep `workflow.yml` and the YAML in the skill, and only timewarp-ganda runs `self-install` before its workflow handlers. Each of those edits carries `why: timewarp-flow task 235 (2026-12-02)`.

Done when `./bin/dev lint-skills` exits 0 and the version stays put unless `./bin/dev check-version` says the source version is already published.

Review round 1 is part of done. The public Purpose skill names **TWA0004**, and `AGENTS.md` no longer says that skill's id is wrong. The dev CLI skill says `workflow.yml` scaffolding from ganda is optional and consumers do not need ganda, matching `workflow.md`. The `why:` under Command implementation notes sits after the bullet list, and that list does not repeat the in-process sentence. The Related section does not point at a private tracker id.

## Checklist

- [x] Copy the five skill directories from timewarp-flow `master`
- [x] Apply the consumer-scope edits and the `why:` notes
- [x] Add the five rows to `requiredSkillFiles`
- [x] `./bin/dev lint-skills` exits 0
- [x] Version bump only if this repo's version check requires it
- [x] Review round 1: Purpose id is TWA0004, workflow.yml wording matches, the why sits under the bullet list, and the private task id is gone

## Session

- Created: 360066 (2026-12-02)
- Filed from timewarp-flow task 235. The flow session did not implement this task.
- Implementation (2026-12-02): copied the five skills, applied the consumer edits, and added the smoke rows. `tw-architecture-start` is not in `requiredSkillFiles` on this branch. `./bin/dev check-version` left the version at `2.0.0-beta.36` (published latest is `2.0.0-beta.34`). `ganda repo audit` reports `KitchenNotLanded` for task 559's live claim; this walk does not land that kitchen.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T14:45:20Z
- Review round 1 (2026-12-02): review oracle (claude, model claude-opus-5-5), effort 3, roster general. Session id not exposed to the oracle. Four open findings (M1 bug, M2 suggestion, M3 and M4 nits). Fix pass requested.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 13251085-d58c-4a97-a5cd-98ede259ab5a, max-turns 200, artifacts general.md, merged.md — 2026-12-02T14:47:31Z
- Fix pass (2026-12-02): M1 names TWA0004 in `tw-agent-context-regions` and `AGENTS.md` no longer calls that id wrong. M2 matches the workflow.yml wording in `workflow.md`. M3 moves the why under the command-notes list and drops the repeated in-process sentence. M4 drops the private task 097 bullet. `ganda repo audit` still fails `KitchenNotLanded` for task 559. That walk (pid 359000) is alive and owns the kitchen, so this id does not land it.
- Fix pass 2 (2026-12-02): M1–M4 are already on `ebc223e72`. No further product edit. Task 559 is unclaimed and its kitchen is in `done` on origin/master (walk pid 359000 is dead), so that park is clear. `kanban-landed` passes.
- Review round 2 (2026-12-02): review oracle (claude, model claude-opus-5-5), effort 2 (237 lines by diff), roster general, turn cap 120. Session id not exposed to the oracle. Reviewed the fix delta `7737ce39b..HEAD`. M1–M4 fixed, no new findings. Disposition: clean.

## Results

The five baseline skills now live in this repo's `skills/` and in the template smoke list, with the consumer edits on `tw-csharp` and `tw-dev-cli`. `tw-agent-context-regions`, `tw-runfiles`, and `tw-playwright` are the flow copies. The package version stays `2.0.0-beta.36` because that version is not on nuget.org yet.

### How to validate

Smoke: `./bin/dev lint-skills`, and `dotnet run --file tools/dev-cli/dev.cs -- template-smoke` through the generated-app skill assert.

Expect: vally `0.19.0` lints 16 skills with exit 0, including `tw-csharp` and `tw-dev-cli`. The smoke line is `Generated app contains skills/ (16 SKILL.md files; analysis/ excluded).` `tw-csharp` has no ADR link and does not name a private C# 15 skill. `tw-dev-cli` tells a consumer to self-install, then `./bin/dev build` and `./bin/dev test`, and says `workflow.yml` scaffolding from ganda is optional. `tw-agent-context-regions` names **TWA0004**. Confirmed on 2026-12-02.

- `./bin/dev check-version` — exit 0. Source `2.0.0-beta.36` is two prerelease increments ahead of published `2.0.0-beta.34`. No version bump.
- `./bin/dev lint-skills` — exit 0. vally `0.19.0`, 16 skills passed, `skills/tw-web-api-contracts/evals/eval.yaml` valid.
- `./bin/dev build` — exit 0. Build completed successfully (112.1s), including the dev CLI runfile. Warnings are errors, so this is 0 warnings and 0 errors.
- No test file covers `TemplateSmokeGeneratedContent`. CI runs `dev template-smoke` on the pull request.
- `dotnet run --file tools/dev-cli/dev.cs -- template-smoke` — the skill assert passed (`16 SKILL.md files`). The command later exited 1 in the generated `timewarp-testing-tests` project with MSB3030 while the shared `2.0.0-smoke` NuGet cache was being replaced. A rebuild of that project afterward exited 0 (0 errors). The solution build inside the same smoke had already succeeded (`SmokeDefault OK`).
- Review round 1: effort 3, roster general. Counts: bug 1 open, suggestion 1 open, nit 2 open. No disposition yet; a fix pass on this id comes first. Files: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- `ganda repo audit` — exit 1. 42 passed, 1 error, 1 warning. The error is `kanban-landed` / `KitchenNotLanded` for task 559's claim worktree, not this diff. The warning is `vscode-window-icon` (gitignored `.vscode/settings.json` missing), the same warning origin/master already has. This walk does not land task 559.

Fix pass for review round 1 (2026-12-02). No test file was added or edited. The edits are skill markdown and `AGENTS.md`; no production type changed, so there is no covering test file to run. CI runs `dev template-smoke` on the pull request. The smoke list is unchanged, so this pass did not re-run template-smoke.

- `./bin/dev build` — exit 0. Build completed successfully (118.6s). Warnings are errors, so this is 0 warnings and 0 errors.
- `./bin/dev lint-skills` — exit 0. vally `0.19.0`, 16 skills passed, `skills/tw-web-api-contracts/evals/eval.yaml` valid.
- `ganda repo audit` — exit 1. 42 passed, 1 error, 1 warning. Same `KitchenNotLanded` for task 559 (`kanban/in-progress/559-add-url-to-app-agent-bootstrap-skill-ramani-use-case-model-and-sandbox-test/task.md`). Task 559's walk pid 359000 is alive, so this id does not reconcile that kitchen. `vscode-window-icon` remains the pre-existing warning.

Fix pass 2 for review round 1 (2026-12-02). No product change: M1–M4 are already in `ebc223e72` (the Purpose id is TWA0004, `workflow.yml` scaffolding from ganda is optional, the why sits under the command-notes list, and the private task 097 bullet is gone).

- `./bin/dev build` — exit 0. Build completed successfully (96.1s). Warnings are errors, so this is 0 warnings and 0 errors.
- No test file was added or edited. The committed fix is skill markdown and `AGENTS.md`. No production type changed, so there is no covering test file to run. CI runs `dev template-smoke` and `dev lint-skills` on the pull request. `./bin/dev lint-skills` already exited 0 on this commit (recorded above).
- `ganda repo audit` — exit 0. Reused the recorded pass for the tree and ran the kanban checks: 5 passed, 0 failed, 0 warnings, glossary-stale skipped. `kanban-landed` passed (live claim kitchens match origin-home).

Review disposition: **clean**. Two rounds, roster general (round 1 effort 3, round 2 effort 2). Final counts: bug 1 fixed, suggestion 1 fixed, nit 2 fixed; 0 open, 0 wontfix. Round 2 checked the fix delta and found no new defects. Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Review

- Round 1: open M1, M2, M3, M4. The first fix pass applied them on `ebc223e72`.
- Fix pass 2 confirmed those four findings are in that commit.
- Round 2: Done
## Notes

- Do not edit `source/data/catalog-overrides.json` in timewarp-software. Architecture is already scanned.
- Do not delete the flow copies. Flow task 235 does that after this merge, then points `~/.timewarp/skills/config.json` at `https://github.com/TimeWarpEngineering/timewarp-architecture/tree/master/skills/<name>` and runs `ganda skills sync` and `ganda skills audit`.
- Skills that stay private in timewarp-flow: `tw-git`, `tw-pr`, `tw-kanban`, `tw-mission`, `tw-herdr`, `tw-groom`, `tw-walk-retro`, `tw-correct`, `tw-t3`, `tw-release`, `tw-merge`, `tw-agent-collaboration`, and the other org workflow skills. Also `tw-csharp-15` (vally length), `tw-dotnet-inspect`, and `tw-ilspy-decompile` (not part of this baseline, and they would ship in every generated app).
