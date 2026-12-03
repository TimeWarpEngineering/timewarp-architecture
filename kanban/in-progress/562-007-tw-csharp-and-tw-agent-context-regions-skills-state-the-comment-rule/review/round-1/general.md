# Round 1 — general
**Date:** 2026-12-03
**Scope reviewed:** same as framework (two skill files and the `Directory.Packages.props` pin bump)

## Summary

The change states the comment rule in `skills/tw-csharp/SKILL.md` and
`skills/tw-agent-context-regions/SKILL.md`. Each requirement in task.md is met. `tw-csharp`
drops the `## XML documentation` and `## Code Comments` sections and the "XML docs" frontmatter
wording. It adds `## Comments`, which allows a comment only in Purpose, Design, or Open
Questions, makes no exception for `///`, puts tool-consumed text in `[Operation]` and
`[Description]`, and names TWA0053 and TWA0054 as off until a repo turns them on.
`tw-agent-context-regions` adds a "Where a comment goes" table with all six placements from the
task. It names both rules and points tool text at `tw-csharp`. The implementer also took
explanatory `//` comments out of the `tw-csharp` code samples (the Allman example and the
"second vocabulary" sample), so the skill now follows its own rule. The new text names no
client and tells no history. The `why:` lines that pointed at the private tracker are gone from
both files. The `TimeWarp.Terminal` 2.0.0-beta.4 to 2.0.0-beta.5 bump came from
`ganda repo audit --fix`, which is the repo baseline, and the recorded `dev build` passed after
it. The risk is low.

Checked:

- TWA0053 and TWA0054 match the reservation header in
  `source/analyzers/timewarp-architecture-convention-analyzers/AnalyzerReleases.Unshipped.md`
  (TimeWarp.SourceGenerators reports both). The skills give the same owner.
- The Open Questions `(YYYY-MM-DD, author)` stamp is not since/until dating, so the existing
  format does not conflict with TWA0054.
- The lifecycle diagram's "Delete entirely (git has history)" agrees with the new "History …
  Nowhere" row.
- The recorded gates (`dev build`, `dev lint-skills`, `ganda repo audit`) cover a skills-only
  change and a pin bump. No test is needed for skill prose.

## Issues

None.

## Observations (not findings on this change)

- `skills/tw-web-api-contracts/references/neutral-operations.md:117-122` still says operation and
  property descriptions come from XML `<summary>` / `<remarks>`. It also says to give every
  public request and response member a `<summary>`. Today the generator reads property text from
  the XML file, not from `[Description]`. Until sibling task 562-002 lands, the two shipped
  skills disagree. 562-002 owns both the generator switch and the `tw-web-api-contracts` update
  (its Skill requirement and checklist), so it is not a finding here. TWA0053 stays off until
  562-003 through 562-006 turn it on, so no build breaks in the meantime.
- `skills/tw-csharp/SKILL.md` Enforcement says "Suppressions need justification", but it does not
  say where a justification goes now that a trailing `//` on a `#pragma` is outside the regions.
  Two candidates are the `Justification` argument of `[SuppressMessage]` and a Design line that
  names the member. Choosing one is a policy decision. It belongs to whichever of 562-003 through
  562-006 first meets a `#pragma` reason while turning TWA0053 on. This change does not make it.
