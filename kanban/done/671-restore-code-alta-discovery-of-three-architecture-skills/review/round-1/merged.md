# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ec41a9b294a65e9dec8ee6e496a2af182a7755de..6a8487abc4dd057745c35fc05c7f84ecf4ec6428
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-feature-placement/SKILL.md:4

Opportunity. The header key this change identifies as invalid remains in five sibling skills: skills/tw-aggregate-pattern/SKILL.md:4, skills/tw-deploy/SKILL.md:4, skills/tw-dotnet-diagnostics/SKILL.md:4, skills/tw-feature-placement/SKILL.md:4 and skills/tw-mock-response-factory/SKILL.md:4. work.md does not mention them. Trigger (produced): these checked-in files carry the same top-level `when-to-use` field for which work.md records CodeAlta 5.4.1 reporting `unknown-frontmatter-field` and isValid=false. Impact: they are not in timewarp-flow's shared/ganda-bootstrap.json, so no managed menu lacks them today. They ship in generated apps under skills/, and would be rejected the same way once added to the managed set or placed in a CodeAlta skill folder. The repo also now has two spellings of one field. Fix: rename `when-to-use` to `when_to_use` in those five headers, change nothing else in them, rerun `./bin/dev lint-skills`, and record the wider scope in work.md Results. Recurrence: `dev lint-skills` passes with either spelling, so a frontmatter field check there would prevent a repeat. That check is a possible follow-up and is not needed to close this finding.

## Reviewer summary

The change does what the task asks. In the three named skills, the unsupported `when-to-use` header key is now `when_to_use`, and nothing else in those files changed. CodeAlta 5.4.1's installed user guide (settings.md line 340) lists `when_to_use` as an accepted field. All 17 skill headers still parse as YAML, and nothing in the repo reads the old key.

The implementer's restated goal matches the task, so there is no misread. work.md records the CodeAlta diagnostic, the before and after discovery results, reproduction steps, and passing build, skill lint and audit runs. I did not rerun those gates or repeat the CodeAlta desktop check.

There is one open suggestion, M1. Five other skills in the same folder still use the rejected key, and work.md does not mention them. They are not in the Ganda-managed set, so they are not missing from anyone's menu today. They do ship in generated apps and would fail the same way once installed in a CodeAlta skill folder. The fix is one key per file.

I ran only read-only searches and a small script that parses the skill headers. No product or kitchen files were changed.

## Reviewer detail

fix pass needed for open findings M1
