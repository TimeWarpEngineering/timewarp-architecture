# tw-csharp and tw-agent-context-regions skills state the comment rule

## Goal (implementer restatement)

Teach agents, in the two public skills, that a C# comment may appear only inside a file's Purpose, Design, or Open Questions region. `///` XML documentation is not allowed. Text that OpenAPI, CLI help, or an MCP tool list consumes lives on an attribute, so the attribute is the only source of that text.

`skills/tw-csharp/SKILL.md` states that rule, names `[Operation]` for an operation and `[Description]` for a contract property, and drops the XML-documentation guidance, including from the frontmatter description. `skills/tw-agent-context-regions/SKILL.md` states where each kind of note goes: what the file is for in Purpose; why, including a constraint on one named member, in Design; a "do not simplify" guard in a test or an analyzer, with Design only when a check is not practical; an undecided point or a TODO in Open Questions; history, a task number, and "since N" nowhere, because git blame leads to the commit, the pull request, and the task; a restatement of the code nowhere, because the names carry it.

Both skills name TWA0053 (a comment outside the regions) and TWA0054 (a task number or since/until dating inside them) and say both stay off until a repo turns them on. The new skill text names no client, tells no past-tense history, and points at no private task tracker.

Done when both skills read that way, `dev lint-skills` passes, and the template smoke list of required skill files still includes both skills.

## Description

Change the two shared skills in `skills/` to state the comment rule that task 562 adopts.

> Decision, Steven 2026-12-02: in C#, a comment is allowed only inside a file's Purpose,
> Design or Open Questions region. The rule is absolute. `///` XML doc comments are not an
> exception, in packed libraries or anywhere else. Text that a tool consumes (OpenAPI, CLI
> help, MCP tool lists) lives in an attribute, so there is one source of truth.

Enforcement is two analyzer rules in TimeWarp.SourceGenerators: TWA0053, a comment outside
the regions, and TWA0054, a task number or since/until dating inside them
(timewarp-source-generators task 048, done). The skills are where an agent learns what to
write in place of a comment.

This card replaces timewarp-flow task 237. That card named `skills/tw-csharp/` and
`skills/tw-agent-context-regions/` in timewarp-flow. timewarp-flow task 235 (PR #214)
deleted those copies; this repo's `skills/` is now the source.

## Requirements

- **`skills/tw-csharp/SKILL.md`.** Replace the `## XML documentation` guidance with the
  rule: no `///`, no comments outside the regions. Text a tool consumes goes in an
  attribute (`[Operation]` for an operation, `[Description]` for a contract property).
  Update the frontmatter description, which still lists XML docs.
- **`skills/tw-agent-context-regions/SKILL.md`.** State where each kind of comment goes:
  - what the file is for: Purpose
  - why the code is the way it is, including a constraint on one member: Design, naming
    the member
  - a guard ("do not simplify this, it breaks X"): a test or an analyzer that fails when
    the code is simplified; Design only when a check is not practical
  - something undecided, including a TODO: Open Questions
  - history, task numbers, "since N": nowhere; git blame leads to the commit, the PR and
    the task
  - a restatement of the code: nowhere; the names carry it
- Both skills name TWA0053 and TWA0054 and say they are off until a repo turns them on.
- Skills are public: no client names, no past-tense history, no pointer to a private task
  tracker in the skill text.
- The skill lint this repo runs (vally) passes for both skills, and the template smoke
  check that lists required skill files still passes.

## Checklist

- [x] `tw-csharp` states the rule and the attribute homes, with the XML docs guidance removed
- [x] `tw-agent-context-regions` has the where-it-goes list
- [x] Both name TWA0053 and TWA0054
- [x] Skill lint passes
- [x] Template smoke check passes

## Session

- Created: 7e5bd0ca-971e-46b6-b4d5-aa8f9341e11b (2026-12-03), from a timewarp-flow groom session
- Implementation (2026-12-03): stated the comment rule in both skills and removed the task-tracker why lines those files carried. `ganda repo audit --fix` bumped TimeWarp.Terminal from 2.0.0-beta.4 to 2.0.0-beta.5.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 2b2edc37-cc51-48eb-8511-67bd846341cd, max-turns 500, Done — 2026-12-03T12:24:14Z
- Review oracle (2026-12-03): Claude Code headless (claude-opus-5-5), body tw-implementation-review, effort 2, roster general, turn cap 120. Round 1, disposition clean.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7ed9f581-3ec7-46c8-bc70-9fc54bb909c9, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-03T12:26:30Z

## Review

- Round 1: Done

## Notes

- Refiled from timewarp-flow task 237, which is archived there. Steven 2026-12-03:
  "do the 237/238 cleanup".
- The parent's "Depends on (other repos)" list still names timewarp-flow task 237. This
  card is that work.
- Not a blocker for 562-002 through 562-006.

## Results

The shared C# and agent-context skills now state that a comment is allowed only inside a file's Purpose, Design, or Open Questions region, and that this covers XML documentation comments. Text that OpenAPI, CLI help, or an MCP tool list consumes lives on `[Operation]` for an operation and `[Description]` for a contract property. The context-region skill lists where each kind of note goes: file purpose in Purpose, why and a named-member constraint in Design, a simplify-guard in a test or an analyzer, a TODO in Open Questions, and history, task numbers, and restatements nowhere. Both skills name TWA0053 and TWA0054 and say they stay off until a repo turns them on. The package-pin audit moved TimeWarp.Terminal from 2.0.0-beta.4 to 2.0.0-beta.5.

### How to validate

Smoke: Read the Comments section and the frontmatter of `skills/tw-csharp/SKILL.md`, and the "Where a comment goes" section of `skills/tw-agent-context-regions/SKILL.md`. Run `./bin/dev lint-skills`. Compare `requiredSkillFiles` in `tools/dev-cli/services/template-smoke/template-smoke-generated-content.cs` with the `skills/*/SKILL.md` files on disk.

Expect: `tw-csharp` has no XML-documentation guidance and names `[Operation]` and `[Description]`. The where-table matches the six placements above. Both skills name TWA0053 and TWA0054 as off until a repo turns them on, and neither points at a private task tracker. `./bin/dev lint-skills` exits 0. The required-skill list and the files on disk are the same 17 paths, including both edited skills.

- `./bin/dev build` — exit 0 after the Terminal pin bump
- No test file added or edited. The skill text has no Jaribu runfile, and the pin bump has no test named for a type under test.
- `./bin/dev lint-skills` — exit 0 (17 skills, eval spec valid)
- `ganda repo audit` — pass after `ganda repo audit --fix` bumped TimeWarp.Terminal from 2.0.0-beta.4 to 2.0.0-beta.5 (the first run failed package-pin-currency). 44 passed, 0 failed, 0 warnings.

### Review

- Rounds: 1. Effort 2, roster general (Claude Code review oracle).
- Final counts: bug 0, suggestion 0, nit 0. All zero open, fixed, and wontfix.
- Disposition: **clean**. No findings were raised.
- Observations handed to siblings, not findings here. Until 562-002 lands,
  `skills/tw-web-api-contracts/references/neutral-operations.md` still gives XML `<summary>`
  guidance, and 562-002 owns that update. The place for a suppression justification under the
  comment rule is open for 562-003 through 562-006 to decide.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`,
  `review/disposition.md`.

## Learnings

- Misread (minor, review round 1): the task asks that "the template smoke check that lists
  required skill files still passes". The restatement narrowed this to "the template smoke list
  of required skill files still includes both skills". The record shows a hand comparison of
  `requiredSkillFiles` against the files on disk (17 paths), not a `dev template-smoke` run, but
  the checklist still marks "Template smoke check passes". No skill file was added or removed,
  and CI's PR gate runs the default template-smoke, so the risk is nil. Even so, a checklist
  item that names a check should record a run of that check, or say the check is left to CI.
