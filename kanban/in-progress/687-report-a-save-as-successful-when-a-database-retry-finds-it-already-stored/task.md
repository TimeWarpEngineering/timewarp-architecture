# Report a save as successful when a database retry finds it already stored

## Description

When a database connection drops just after a save was stored, the save is retried automatically. The retry finds the row already there, and the user is told the save failed. People then submit again and create duplicates. If it happens during the first passkey registration, the site can be left with no administrator.

Findings: RR-slices-02, RR-x-02, from the repository review in task 663 (candidate T3).

## Propagation

required

## Depends on

- 686

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `source/container-apps/web/platform/postgres/postgres-retry-policy-infrastructure.cs:18-21` turns on retries and says a single save needs nothing else. That sentence is wrong.
- An insert that is retried hits its own primary key and is reported as "already exists":
  - `source/container-apps/web/features/feedback/ef-feedback-store-infrastructure.cs:42`
  - `source/container-apps/web/features/feedback/ef-feedback-attachment-store-infrastructure.cs:37`
  - `source/container-apps/web/features/admin/roles/ef-role-store-infrastructure.cs:81`
  - `source/container-apps/web/features/agent-links/ef-agent-human-link-store-infrastructure.cs:59`
  - `source/container-apps/web/features/identity/ef-principal-store-infrastructure.cs:63` and `:176-190`
- An update that is retried no longer matches the old version and is reported as a conflict or a server error:
  - `source/container-apps/web/features/feedback/ef-feedback-store-infrastructure.cs:192`
  - `source/container-apps/web/features/profile/ef-profile-store-infrastructure.cs:125`
  - `source/container-apps/web/features/settings/ef-site-settings-store-infrastructure.cs:93`
  - the role, link and account stores
- For an attachment, the handler then deletes the file while its row stays.
- `source/container-apps/web/platform/postgres/ef-payment-reference-store-infrastructure.cs:21-31` already solves this for payments. Use it as the model.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-slices-02.md`, `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-x-02.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- One shared helper decides whether the row or version found after a retry was written by this same call. If so, the save is a success.
- Use it in the feedback, attachment, profile, account, credential, role, link and settings stores.
- A row or version written by someone else is still reported as a duplicate or a conflict. Never treat a real conflict as success.
- After a retried first registration, the account becomes administrator as usual.
- Correct the sentence in the retry policy's Design region.

## Checklist

- [ ] First write a test that throws one transient error after the commit, and confirm the problem. The review read the code and did not drop a connection.
- [ ] Run that test for an insert and an update in every Postgres store listed above.
- [ ] Test that a real duplicate and a real conflict are still refused.
- [ ] Test that first registration with a lost reply still creates the administrator.
- [ ] Test that an uploaded attachment keeps its file.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- A later change may refuse saves based on an old copy (RR-authz-03, RR-slices-03). It depends on this one, because a retry must recognise its own save first. Do not add it here.
- `EfPrincipalRoleStore` and `EfCreditLedger` already handle a retry. Check them, and change them only if the helper makes them simpler.

## Session

- Created: 3401192 (2026-12-25)
