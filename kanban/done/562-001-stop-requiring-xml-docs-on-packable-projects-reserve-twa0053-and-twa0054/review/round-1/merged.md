# Round 1 — merged findings
**Date:** 2026-12-03
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: .editorconfig:300
- Description: The XML documentation comment block still says CS1591 is a warning when
  `IsPackable=true` and that packable public surface carries real `///` summaries. After this
  change CS1591 is silenced on every project, so the text is false, and `.editorconfig` ships in
  generated apps. No 562 sibling edits this block.
- Suggestion: Rewrite lines 300–302: CS1591 is silenced on every project (task 562-001,
  `Directory.Build.targets`); drop the "packable public surface carries real /// summaries"
  claim. Keep the RCS1141/RCS1228/RCS1263 text.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: open
- File: Directory.Build.targets:6
- Description: The comment's reason for keeping the group in targets ("child props and csproj
  files set IsPackable") no longer applies, since the group does not read `IsPackable`. The label
  `PackableXmlDocs`, referenced from two `Directory.Build.props` comments, names a packable split
  that no longer exists.
- Suggestion: Either move `1591` into the root `NoWarn` list and delete the targets group, or keep
  it in targets with the real reason (targets run after every child props/csproj, so a child that
  resets `NoWarn` cannot drop 1591) and rename the label, updating the props references.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None.

## Notes

- Goal restatement matches the task; no misread.
- Recorded gates in `## Results` cover the change (dev build exit 0, CS1591/IDE0005 probe on
  `foundation-domain`, `ganda repo audit` exit 0). No gate was re-run in review.
- Out of scope (see `general.md`): redundant `1591` in `api-server.csproj` (pre-existing, 562-002
  area); `skills/tw-csharp/SKILL.md` "XML documentation" section has no owning 562 child.
