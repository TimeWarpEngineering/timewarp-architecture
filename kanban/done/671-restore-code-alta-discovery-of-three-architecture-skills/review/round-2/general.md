# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 6a8487abc4dd057745c35fc05c7f84ecf4ec6428..8d1d905f9c02273416dfcf7d45753f0d1be5ef3e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: skills/tw-feature-placement/SKILL.md:4

Opportunity. Five sibling skills (tw-aggregate-pattern, tw-deploy, tw-dotnet-diagnostics, tw-feature-placement, tw-mock-response-factory) kept the `when-to-use` header key that CodeAlta 5.4.1 rejects. Trigger (produced): the checked-in files carried the field. Impact: they ship in generated apps and would be rejected in a CodeAlta skill folder. Fix: rename the key to `when_to_use` in those five headers and record the wider scope. Resolved in 221d357d4: each file has exactly that one-key change, no `when-to-use` remains outside kanban/, all 17 headers parse, and work.md Results records the scope and the repeated gates. Recurrence: a frontmatter field check in `dev lint-skills` remains a possible follow-up and is not needed to close this finding.

## Reviewer notes

Reviewed the delta since round 1: fix commit 221d357d4 and the work.md update. Each of the five skill files changes only the header key, with cue text, names, descriptions and bodies unchanged. A repo search found no `when-to-use` outside kanban/, and a read-only parse showed all 17 skill headers are valid YAML with only name, description and, in eight of them, when_to_use. work.md records the wider scope, the repeated build, skill lint and audit results, and that the desktop checks cover only the three managed skills. The restated goal matches the task, so there is no misread to record. M1 is fixed and there are no new findings. No gates were rerun.
