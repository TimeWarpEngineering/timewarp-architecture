# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** branch `task/634-a-delegated-agent-cannot-raise-its-own-rights` vs `master`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

A delegated caller is refused, with 403 `delegated_self_escalation` and no store write, when it changes principal roles or direct agent scopes of the actor or the subject, or when it changes permissions, agent scopes, or deletes a role the actor holds among `IEffectiveRolesResolver` results. The rule sits on `DelegationRules` next to `NeverDelegable`. `DelegatedRightsGuard` is the one caller, registered scoped beside `CallerPermissionCheck`, and each affected handler calls it before any store read or write of its own. CreateRole and UpdateRole stay rights-neutral (a new role has no grants; update changes name and description only). The recorded gates cover build, the new runfile (9 tests), the neighboring delegation and set-role-permissions tests, template-smoke for every matrix variant, and `ganda repo audit`. The restatement matches the task. The subject agent-scope refusal is the documented spec correction in `work.md`, aligned with the decision that standing rights of either principal are blocked, and the tests lock the store. No product defect.

## Issues

<!-- None. -->
