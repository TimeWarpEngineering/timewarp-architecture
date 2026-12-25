# Refuse an account merge that would lose a role

## Description

Merging one account into another moves its sign-in credentials but not its roles. When the retiring account is the site's only administrator, the site is left with no administrator, and no later sign-in can claim the role.

Findings: RR-identity-01, from the repository review in task 663 (candidate T13).

## Propagation

required

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `source/container-apps/web/features/identity/ef-principal-store-infrastructure.cs:280` and `source/libraries/timewarp-identity/persistence/in-memory-principal-store.cs:253` implement `MergePrincipalAsync`. Neither reads the role store.
- `source/container-apps/web/features/identity/complete-add-existing-passkey/complete-add-existing-passkey-handler-application.cs:137` and `source/container-apps/web/features/identity/entra-account-linker-application.cs:166` are the only two product callers. Neither checks roles.
- The retired account keeps its Administrator row, so `TryClaimFirstAdministratorAsync` still answers false for everyone else.
- Produced path with default settings: register the first passkey (which becomes administrator), sign in with Microsoft 365 as a second account, then use "Add an existing passkey" there.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-identity-01.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- Both callers refuse the merge when the retiring account holds a stored role that the surviving account lacks. Nothing changes in either account.
- Both callers use one shared check, so the rule cannot differ between them.
- The person gets a specific problem that says the other account holds roles this account does not have and what to do next. Do not reuse the generic `AccountNotMergeable` text (`source/container-apps/web/features/identity/identity-problems-application.cs:259`).
- A merge still works when the surviving account already holds every role of the retiring account.
- Record the rule in the Design region of the shared check.

## Checklist

- [ ] Add the shared check and call it from the passkey and Microsoft 365 merge paths.
- [ ] Test each path with a retiring account that is the only administrator: the merge is refused, and that account can still sign in as administrator. Cover the in-memory and Postgres stores.
- [ ] Test that a merge succeeds when no role would be lost.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- This does not close every way to lose the last administrator. RR-authz-01 describes others and is not verified. Say so in the results.
- Task 674 changes the same link and merge code and asks to keep the merge safeguards. This check is one of them. Whichever lands second keeps it.
- A role granted between the check and the merge is a narrow race. Close it if that is cheap; otherwise state it in the Design region.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
