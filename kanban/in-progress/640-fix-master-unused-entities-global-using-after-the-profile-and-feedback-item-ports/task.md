# Fix master: unused Entities global using after the Profile and FeedbackItem ports

## Description

Master is red. The push run on the 636-006 merge (run 50258003350, PR #851) fails `ci (fast)`,
`ci (integration)`, `ci (publish)`, and `template-smoke` (SmokeDefault) with one error:

`source/container-apps/web/projects/web-domain/global-usings.cs(5,1): error IDE0005: Using directive is unnecessary.`

Line 5 is `global using TimeWarp.Foundation.Entities;`. 636-001 (PR #850) moved Profile and 636-006
(PR #851) moved FeedbackItem to generated partials. Each PR's CI passed on its own, because the
other aggregate still used the namespace from hand-written code. Merged together, nothing in
web-domain's hand-written code uses it, so the directive is unused and the build fails.

## Requirements

1. Remove the unused global using (or move it to the files that still need it), so `dev build` is
   0/0 on master's tree.
2. Check the other web projects' `global-usings.cs` for directives the 636 ports left unused, and
   fix them the same way.
3. `dev template-smoke --matrix`: the generated apps carry this file, and a flag-off variant may
   still need the directive.

## Checklist

- [x] Unused directive removed; `dev build` 0/0
- [x] Other global-usings files checked
- [x] `dev template-smoke --matrix`
- [x] `ganda repo audit`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-18), after master run 50258003350 failed on the 636-006 merge.
