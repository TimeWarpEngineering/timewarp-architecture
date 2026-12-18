# Work: a delegated agent cannot raise its own rights

## Goal (implementer restatement)

Goal: block a delegated agent from changing the rights of either principal in the delegation, the actor (self-escalation) and the subject (the human's own roles); the administrator still chooses whether an agent may manage other principals, agents and roles.

1. On a delegated request, refuse `set-principal-agent-scopes` where the target principal is the actor.
2. On a delegated request, refuse `set-principal-roles` where the target principal is the actor or the subject (any change, adding or removing).
3. On a delegated request, refuse `set-role-agent-scopes` and `set-role-permissions` where the actor's principal holds that role (directly or through any assignment `IEffectiveRolesResolver` counts).
4. Refuse any other admin write that changes what the actor's own principal may do (check `create-role`, `update-role`, `delete-role` and the principal features).
5. The refusal is 403 with a named problem (`delegated_self_escalation`), returned before anything is written.
6. The same request from the human's own session, or one that targets another principal or a role the actor doesn't hold, is unchanged.
7. The rule lives beside `DelegationRules` and its Design region names it with the never-delegable set; it is enforced in one place every affected handler uses.
8. Recurrence check like `AgentLinkDelegationReach_Given_`: a new admin write that changes a principal's or role's rights and doesn't apply the rule fails a test.
9. Tests: delegated agent on itself (403), on the subject's roles (403), on another principal (allowed), on a role it holds (403), on a role it doesn't hold (allowed), human session on the same targets (allowed).
10. Gates: `dev build` 0/0; affected tests; `dev template-smoke --matrix`; `ganda repo audit`.

## Review

- Round 1: Done

## Notes

- Enforcement point: `DelegatedRightsGuard` (`source/container-apps/web/platform/authorization/delegated-rights-guard-application.cs`), a scoped service registered beside `CallerPermissionCheck` in `web-server-authentication.cs`. Each rights-writing handler calls it as its first step, before any store read or write. It reads the caller from `ICurrentPrincipalAccessor.GetCurrentCallerAsync`. A caller that is not delegated (human session, ordinary agent token, no caller) gets `null`, so those requests are unchanged.
- I chose a guard that handlers call over a mediator pipeline behavior. A behavior would run for every request in the web-application mediator, and the generated mediator caches behavior instances. A guard keeps the dependencies scoped and follows the `CallerPermissionCheck` / `AdminLockoutGuards` pattern the handlers already use.
- The rule itself is in `DelegationRules` (`features/authorization/delegation-rules-contracts.cs`): `RightsManagement` (`admin.roles.manage`, `admin.principals.manage`), `IsDelegationPrincipal`, `IsActorRole`, `SelfEscalation` (403, Title `delegated_self_escalation`, the same Title-as-code shape as `unapproved_delegation`), and `SelfEscalationTitle`. Its Design region now names the self-escalation rule alongside `NeverDelegable`.
- Writes checked:
  - `set-principal-roles`: refused for the actor or the subject, whether roles are added or removed.
  - `set-principal-agent-scopes`: refused for the actor or the subject (see Spec corrections).
  - `set-role-permissions` and `set-role-agent-scopes`: refused when the role is one of the actor's effective roles.
  - `delete-role`: guarded on the actor's roles. Today only custom roles can be deleted, and `EffectiveRolesResolver` keeps only `RoleIds.All`, so no custom role is ever effective. The guard is there so that a future assignable custom role cannot skip the rule. It also answers 403 ahead of the product-role 409.
  - `create-role`: rights-neutral, because a new role has no holder, permissions, or scopes.
  - `update-role`: rights-neutral, because it changes name and description only.
  - No other contract uses a rights-manage policy. `get-principal` and `list-principals` are reads.
- Recurrence check: `DelegatedRightsReach_Given_` in `delegated-rights-guard-tests.cs`. Every contract whose `[EndpointAuthorize]` policy is in `DelegationRules.RightsManagement` must have a web-application handler that takes `DelegatedRightsGuard`, unless it is listed in `RightsNeutral` (CreateRole, UpdateRole). A stale `RightsNeutral` entry also fails.
- No HTTP-level test was added. Making a passkey human an administrator in the shared integration host would leak role state into other classes. The host-free runfile covers the real handlers, the real guard, and the real `EffectiveRolesResolver`. The delegated caller pair comes from the existing `RequestCallerResolver` (task 409).

## Spec corrections

- Requirement 1, original: "`set-principal-agent-scopes` where the target principal is the actor". Change: also refuse it when the target is the subject. Why: the Decision paragraph says "Blocked: changes to the rights of either principal in the delegation, the actor ... and the subject", and a human's direct agent-scope grants are standing rights of the subject. With this change, one principal rule (`IsDelegationPrincipal`) serves both principal writes. The task's goal is unchanged.

## Checklist additions

- [x] `delete-role` guarded on the actor's roles (rights write found by the walk; refusal answers ahead of the product-role 409)

## Results

A linked agent acting for its human can no longer change the standing rights of either principal in the delegation. On a delegated request:
- `set-principal-roles` and `set-principal-agent-scopes` are refused when the target is the agent itself or the human it acts for.
- `set-role-permissions`, `set-role-agent-scopes`, and `delete-role` are refused on a role the agent holds among its effective roles (stored, kind default, or bootstrap).

Each refusal is 403 `delegated_self_escalation` and is returned before anything is written. The same writes from the human's own session, on another principal, or on a role the agent does not hold are unchanged, so the administrator still chooses whether an agent manages other principals, agents, and roles.

The rule is in `DelegationRules`, next to `NeverDelegable`, and its Design region names both. A single scoped `DelegatedRightsGuard` applies it as the first step of each affected handler. A recurrence test fails when a new `admin.roles.manage` or `admin.principals.manage` write has a handler without the guard.

### How to validate

Smoke: `./bin/dev test source/container-apps/web/platform/authorization/delegated-rights-guard-tests.cs`
Expect: 9 tests pass. Seven `DelegatedRights_Given_` tests cover:
- the rule shape;
- the agent on itself (403, scopes and roles unchanged);
- the agent on the subject's roles, adding and removing (403);
- the agent on another principal (allowed);
- the agent on a role it holds: permissions, agent scopes, and delete of Operator (403 before the product-role 409);
- a role held through bootstrap (403);
- a role it does not hold (allowed);
- the human session on all the same targets (allowed).

`DelegatedRightsReach_Given_` passes: every rights-manage write has a guarded handler, and CreateRole and UpdateRole are the only rights-neutral ones.

Gates (this tree):
- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test source/container-apps/web/platform/authorization/delegated-rights-guard-tests.cs`: PASS, 9/9 (new file).
- `./bin/dev test source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs`: PASS (existing delegation rules, reach check).
- `./bin/dev test source/container-apps/web/features/admin/roles/set-role-permissions/set-role-permissions-tests.cs`: PASS (covers the edited SetRolePermissions slice and AdminLockoutGuards).
- The edited handlers have no other host-free handler tests. Their contract test files (`set-principal-roles-tests.cs`, `set-principal-agent-scopes-tests.cs`, `set-role-agent-scopes-tests.cs`, `delete-role-validator-tests.cs`) test contracts only and were not changed. CI runs the full suite.
- `dev template-smoke --matrix`, run one variant per call because of the 10-minute command limit: SmokeDefault PASS, SmokeNoPostgres PASS, SmokeNoApi PASS, SmokeNoWeb PASS, SmokeNoGrpc PASS, SmokeNoYarp PASS, SmokeNoApiNoGrpc PASS, SmokeWebOnly PASS.
- `ganda repo audit --fix`: pass, 47 passed, 0 failed, 0 warnings, no fixes applied.

### Review

- Round 1. Roster: general. Effort: 2 (Budget.ByDiff, 774 lines).
- Counts: bug 0, suggestion 0, nit 0. Open 0.
- Disposition: clean. No wontfix. No escalation.
- The implementer restatement matches the task. No misread.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 4a05750c-f8ec-4ac6-a235-9f2295dd6f1f, max-turns 500, Done — 2026-12-18T01:02:48Z
- Review oracle: general reviewer (Grok), session 01a286ad-ce90-7d43-a441-3225f246ff0d, effort 2, round 1, disposition clean — 2026-12-18
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a286ad-ce90-7d43-a441-3225f246ff0d, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-18T01:11:46Z
