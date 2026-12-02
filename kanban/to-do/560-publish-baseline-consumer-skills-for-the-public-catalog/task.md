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

`tw-agent-context-regions`, `tw-runfiles`, and `tw-playwright` passed vally `0.19.0` with no private-repo path. `tw-agent-context-regions` may mention the architecture template's Purpose analyzer (`TWPA0004`). That reference stays.

## Checklist

- [ ] Copy the five skill directories from timewarp-flow `master`
- [ ] Apply the consumer-scope edits and the `why:` notes
- [ ] Add the five rows to `requiredSkillFiles`
- [ ] `./bin/dev lint-skills` exits 0
- [ ] Version bump only if this repo's version check requires it

## Session

- Created: 360066 (2026-12-02)
- Filed from timewarp-flow task 235. The flow session did not implement this task.

## Notes

- Do not edit `source/data/catalog-overrides.json` in timewarp-software. Architecture is already scanned.
- Do not delete the flow copies. Flow task 235 does that after this merge, then points `~/.timewarp/skills/config.json` at `https://github.com/TimeWarpEngineering/timewarp-architecture/tree/master/skills/<name>` and runs `ganda skills sync` and `ganda skills audit`.
- Skills that stay private in timewarp-flow: `tw-git`, `tw-pr`, `tw-kanban`, `tw-mission`, `tw-herdr`, `tw-groom`, `tw-walk-retro`, `tw-correct`, `tw-t3`, `tw-release`, `tw-merge`, `tw-agent-collaboration`, and the other org workflow skills. Also `tw-csharp-15` (vally length), `tw-dotnet-inspect`, and `tw-ilspy-decompile` (not part of this baseline, and they would ship in every generated app).
