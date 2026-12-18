# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** 6c1df77f2..095b1b600 (branch `task/640-fix-master-unused-entities-global-using-after-the` vs master merge base)
**Rubric:** `tw-review-standards` Evidence policy and Review rubric

## Summary

The change removes `global using TimeWarp.Foundation.Entities;` from
`source/container-apps/web/projects/web-domain/global-usings.cs`. That fixes the IDE0005
failure master hit after 636-001 and 636-006 were merged. It also adds
`tests/container-apps/web/web-domain-tests/domain-model/feedback-*-model-definition-tests.cs`
to the `(!postgres)` exclude block in `.template.config/template.json`, next to the existing
Feedback feature and Feedback test excludes. The glob matches exactly
`feedback-items-model-definition-tests.cs` and `feedback-attachments-model-definition-tests.cs`.
The only other Feedback mentions in web-domain-tests are scope strings in `role-tests.cs`, and
they do not reference Feedback models. `web-infrastructure/global-usings.cs:54` still imports
`TimeWarp.Foundation.Entities`. The implementer's Notes give the reason: `EntityVersion.Next`
in the principal and site-settings stores. That covers requirement 2.

The implementer restatement matches the task, so there is no misread. The `## Results` /
`### How to validate` record covers every gate the task names: `dev build` 0/0, `dev
template-smoke --matrix` (8/8 after the no-Postgres fix), and `ganda repo audit` (47 checks,
0 warnings). The template.json exclusion is a real template-output fix found by the matrix
run. It is not a weakened check: the tests are left out only where the models they test are
also left out. Risk is low. I ran no gates and no targeted command.

## Issues

None.
