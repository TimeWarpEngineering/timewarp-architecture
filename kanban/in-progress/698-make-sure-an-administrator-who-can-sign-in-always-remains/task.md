# Make sure an administrator who can sign in always remains

## Description

The check that protects the last administrator counts accounts that cannot administer anything, and it is not done together with the change it protects. Two administrators who demote each other at the same moment can leave none. A person can also be demoted when the only other administrator is an agent or an inactive account. After that nobody can manage accounts.

Findings: RR-authz-01, from the repository review in task 663.

## Propagation

required

## Depends on

- 678

## Evidence

The cited code was read on master on 2026-12-25. Nothing has been reproduced by running it.

- `CheckLastAdministratorAsync` in `source/container-apps/web/features/admin/principals/set-principal-roles/set-principal-roles-handler-application.cs:102-154` counts every account whose roles grant `admin.principals.manage`. It does not look at `IsActive` or the kind of account.
- The same handler writes the roles afterwards in a separate step (lines 91-93), so two requests can both see two administrators.
- An agent never gains role permissions, so an agent with the Administrator role cannot administer anything.

Read first, in `kanban/in-progress/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/`: `rr-authz-01.md`. They correct the original claims and list the counterexamples already ruled out.

## Requirements

- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- Only an active human counts, with a role that grants `admin.principals.manage`. Keep counting configured bootstrap administrators and other roles that grant the permission.
- The count and the write happen together, in the database store and in the in-memory store. Two simultaneous demotions cannot both succeed.
- Put the rule in one shared place (`AdminLockoutGuards` is the current home). 704 needs the same rule for locking an account.
- Do not change `TryClaimFirstAdministratorAsync`. Ignoring a retired administrator there would make the next person to register the administrator.

## Checklist

- [ ] Reproduce each finding and record the result.
- [ ] Test: an agent with the Administrator role beside one human. Demoting the human is refused.
- [ ] Test: an inactive human administrator beside one active one. Demoting the active one is refused.
- [ ] Test on both stores: two administrators demote each other at the same time. Exactly one succeeds.
- [ ] Check whether removing the permission from a role can cause the same lockout, and record the answer.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- 678 fixes the part about merged accounts and changes the same check, so it comes first.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
