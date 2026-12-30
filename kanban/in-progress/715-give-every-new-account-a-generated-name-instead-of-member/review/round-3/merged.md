# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 946ed85cfd36d3795910d9fdd948fef42c8606ed..107ae72cef5a9d895f1d0c5144e1ea62f6599d9f
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 5 | 0 |
| nit | 0 | 3 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/profile/get-profile/get-profile-tests.cs:274

Violation: missing coverage for the Microsoft 365, agent, avatar-upload and backfill name paths. Fixed in round 2: tests cover a registered name on first read, a merge whose source has no profile, avatar upload, the agent nickname on the principal, and backfill of directory-managed, personally chosen and merged accounts. Results records those selections as passed.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/profile/ef-profile-store-infrastructure.cs:160

Violation: the backfill marked a directory-managed name as Chosen when the synced account was merged after its last sync. Fixed in round 2: a recursive query follows MergedIntoPrincipalId from each snapshot entry to the final survivor before comparing names, and a two-step merge test covers it.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs:142

Violation: the directory sync preview said 'Personal name kept' for a name the person never chose. Fixed in round 2: the note appears only when AutomaticName is false, and tests cover both cases.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/profile/admin-account-lookup-application.cs:56

Opportunity: one owner for the fallback name. Fixed in round 2: AdminAccountLookup.LoadAsync supplies the default for every requested known principal, survivors included, and FeedbackOwnerNames uses the same path.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/profile/profile-merge-step-application.cs:7

Opportunity: types over discipline. Fixed in round 2: IPrincipalStore is a required constructor parameter in ProfileMergeStep, GetProfile.Handler and UploadProfileAvatar.Handler, and the null branches are deleted.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/profile/i-profile-directory-application.cs:17

Opportunity: delete the obsolete search path. Fixed in round 2: SearchAsync is gone from IProfileDirectory, IProfileStore and their implementations, with its tests and the CA1862 suppression. The leftover test stub method was M11, now also removed.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:288

Opportunity: use the form field's own hint. Fixed in round 2: the support sentence is the FormField Hint. evidence/profile-page.png shows it in the grey helper style below the control.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/admin/principals/get-principal/get-principal-contracts.cs:8

Opportunity: stale Design text and an unreachable branch. Fixed in round 2: every region the finding named is updated and the 'No profile.' branch is removed.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/profile/profile-preference-defaults-application.cs:31

Opportunity: 'Fox' and 'Robin' worked against the rule that no words are about people. Fixed in round 2: replaced with Zebra and Toucan, and both pinned examples were updated.

### M10 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-admin-view-contracts.cs:13

Opportunity: two contract Design regions said OwnerDisplayName is null when the owner has no profile row. Fixed: feedback-admin-view-contracts.cs:13-15 and list-feedback-contracts.cs:15-17 now say that callers with admin.profiles.read see the name, and that an owner without a profile row gets the registered or generated name. This matches AdminAccountLookup and feedback-owner-name-tests.cs.

### M11 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:340

Opportunity: the UnavailableProfiles test double still declared SearchAsync, which IProfileStore no longer has. Fixed: the method is deleted, and a search of source and tests finds no profile SearchAsync left.

## Evidence

- evidence/feedback-owner-link.png
- evidence/principal-detail-page.png
- evidence/principals-page.png
- evidence/profile-page.png

## Reviewer summary

Round 3 review of task 715 at 107ae72c: the review is clean. M10 and M11, the two findings left from round 2, are fixed, and I found nothing new.

- M10: both feedback contract files now say that an owner without a profile row gets the registered name or, failing that, a generated one. They also say callers without admin.profiles.read get null. This matches the lookup code and the existing tests.
- M11: the leftover SearchAsync method is gone from the directory-sync test stub, and no profile search method remains in source or tests.

The product changes since round 2 are comments in two files and one deleted test line, so behaviour is unchanged. M1 to M9 stay fixed. The implementer's restatement matches the task, so I recorded no misread.

I opened all four screenshots. Titles match the content, and the same name, "Lemon Panda 7405", appears on Profile, Principals, the principal detail page and Feedback review.

I ran no build, test or audit. The recorded results for this pass show a clean build, both affected test selections passing and an audit with no failures. Two limits remain: template-smoke is recorded only for the first implementation pass, not after the fixes, and I did not check CI. CI should be green before merge.

I added a Review disposition section to the Results in work.md: clean after 3 rounds, with 3 bugs, 5 suggestions and 3 nits fixed. The file is unstaged for the host.
