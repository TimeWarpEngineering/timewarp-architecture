# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 6a8487abc4dd057745c35fc05c7f84ecf4ec6428..8d1d905f9c02273416dfcf7d45753f0d1be5ef3e
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-feature-placement/SKILL.md:4

Opportunity. Five sibling skills (tw-aggregate-pattern, tw-deploy, tw-dotnet-diagnostics, tw-feature-placement, tw-mock-response-factory) kept the `when-to-use` header key that CodeAlta 5.4.1 rejects. Trigger (produced): the checked-in files carried the field. Impact: they ship in generated apps and would be rejected in a CodeAlta skill folder. Fix: rename the key to `when_to_use` in those five headers and record the wider scope. Resolved in 221d357d4: each file has exactly that one-key change, no `when-to-use` remains outside kanban/, all 17 headers parse, and work.md Results records the scope and the repeated gates. Recurrence: a frontmatter field check in `dev lint-skills` remains a possible follow-up and is not needed to close this finding.

## Reviewer summary

M1 is fixed and I found no new issues, so the review is clean.

The fix pass (221d357d4) renamed `when-to-use` to `when_to_use` in the five remaining skills: tw-aggregate-pattern, tw-deploy, tw-dotnet-diagnostics, tw-feature-placement and tw-mock-response-factory. Only that key changed in each file. No file outside `kanban/` contains the old spelling any more, and all 17 skill headers parse as YAML, with only `name`, `description` and, in eight of them, `when_to_use`.

`work.md` records the wider scope and says the build, skill lint and audit passed again after the fix. I did not rerun those gates. It also states that the CodeAlta desktop check covered only the three skills the task names, not the five added ones. That is acceptable because the five got the same key change.

`dev lint-skills` passed before the fix as well as after it, so it would not catch the old key if someone reintroduced it. A header field check there is a possible follow-up; none has been filed.

I added a review disposition section to the Results in `work.md` and left it unstaged for the host. I changed no product files.
