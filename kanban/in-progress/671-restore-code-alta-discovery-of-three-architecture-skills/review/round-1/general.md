# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ec41a9b294a65e9dec8ee6e496a2af182a7755de..6a8487abc4dd057745c35fc05c7f84ecf4ec6428
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: skills/tw-feature-placement/SKILL.md:4

Opportunity. The header key this change identifies as invalid remains in five sibling skills: skills/tw-aggregate-pattern/SKILL.md:4, skills/tw-deploy/SKILL.md:4, skills/tw-dotnet-diagnostics/SKILL.md:4, skills/tw-feature-placement/SKILL.md:4 and skills/tw-mock-response-factory/SKILL.md:4. work.md does not mention them. Trigger (produced): these checked-in files carry the same top-level `when-to-use` field for which work.md records CodeAlta 5.4.1 reporting `unknown-frontmatter-field` and isValid=false. Impact: they are not in timewarp-flow's shared/ganda-bootstrap.json, so no managed menu lacks them today. They ship in generated apps under skills/, and would be rejected the same way once added to the managed set or placed in a CodeAlta skill folder. The repo also now has two spellings of one field. Fix: rename `when-to-use` to `when_to_use` in those five headers, change nothing else in them, rerun `./bin/dev lint-skills`, and record the wider scope in work.md Results. Recurrence: `dev lint-skills` passes with either spelling, so a frontmatter field check there would prevent a repeat. That check is a possible follow-up and is not needed to close this finding.

## Reviewer notes

Reviewed the full diff from origin/master to HEAD, the task spec, the implementer's restated goal, and the recorded Results, How to validate and Gates sections. The three edits change only the header key; names, descriptions, cue text and bodies are the same. All 17 skill headers parse as YAML, and the three changed files expose name, description and when_to_use. CodeAlta 5.4.1's installed user guide lists when_to_use as an accepted field, which supports the chosen fix. A repo search found no code that reads the old key. The recorded validation covers every checklist item, and the restated goal matches the task. The one gap is that five sibling skills keep the rejected key without being mentioned (M1). They are outside the three files the task names and are not in the managed skill set, so this is a suggestion and not a bug. No gates were rerun and no targeted command was needed beyond read-only searches and a header parse.
