# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 946ed85cfd36d3795910d9fdd948fef42c8606ed..107ae72cef5a9d895f1d0c5144e1ea62f6599d9f
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/profile/get-profile/get-profile-tests.cs:274

Violation: missing coverage for the Microsoft 365, agent, avatar-upload and backfill name paths. Fixed in round 2: tests cover a registered name on first read, a merge whose source has no profile, avatar upload, the agent nickname on the principal, and backfill of directory-managed, personally chosen and merged accounts. Results records those selections as passed.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/profile/ef-profile-store-infrastructure.cs:160

Violation: the backfill marked a directory-managed name as Chosen when the synced account was merged after its last sync. Fixed in round 2: a recursive query follows MergedIntoPrincipalId from each snapshot entry to the final survivor before comparing names, and a two-step merge test covers it.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs:142

Violation: the directory sync preview said 'Personal name kept' for a name the person never chose. Fixed in round 2: the note appears only when AutomaticName is false, and tests cover both cases.

### M4 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/profile/admin-account-lookup-application.cs:56

Opportunity: one owner for the fallback name. Fixed in round 2: AdminAccountLookup.LoadAsync supplies the default for every requested known principal, survivors included, and FeedbackOwnerNames uses the same path.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/profile/profile-merge-step-application.cs:7

Opportunity: types over discipline. Fixed in round 2: IPrincipalStore is a required constructor parameter in ProfileMergeStep, GetProfile.Handler and UploadProfileAvatar.Handler, and the null branches are deleted.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/profile/i-profile-directory-application.cs:17

Opportunity: delete the obsolete search path. Fixed in round 2: SearchAsync is gone from IProfileDirectory, IProfileStore and their implementations, with its tests and the CA1862 suppression. The leftover test stub method was M11, now also removed.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:288

Opportunity: use the form field's own hint. Fixed in round 2: the support sentence is the FormField Hint. evidence/profile-page.png shows it in the grey helper style below the control.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/admin/principals/get-principal/get-principal-contracts.cs:8

Opportunity: stale Design text and an unreachable branch. Fixed in round 2: every region the finding named is updated and the 'No profile.' branch is removed.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/profile/profile-preference-defaults-application.cs:31

Opportunity: 'Fox' and 'Robin' worked against the rule that no words are about people. Fixed in round 2: replaced with Zebra and Toucan, and both pinned examples were updated.

### M10 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/feedback/feedback-admin-view-contracts.cs:13

Opportunity: two contract Design regions said OwnerDisplayName is null when the owner has no profile row. Fixed: feedback-admin-view-contracts.cs:13-15 and list-feedback-contracts.cs:15-17 now say that callers with admin.profiles.read see the name, and that an owner without a profile row gets the registered or generated name. This matches AdminAccountLookup and feedback-owner-name-tests.cs.

### M11 — Severity: nit — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:340

Opportunity: the UnavailableProfiles test double still declared SearchAsync, which IProfileStore no longer has. Fixed: the method is deleted, and a search of source and tests finds no profile SearchAsync left.

## Reviewer notes

Reviewed the fix delta 946ed85c..107ae72c against M10 and M11, the task, the implementer restatement, the recorded Round 2 fixes results and the four screenshots.

Correctness: outside the kitchen, the delta is Design text in two feedback contracts and one deleted line in a test double, so runtime behaviour is unchanged. I compared the new text with AdminAccountLookup.LoadAsync, FeedbackOwnerNames and feedback-owner-name-tests.cs, and it is accurate for callers with and without admin.profiles.read. I searched source, tests, skills and documentation for other statements that an owner without a profile has no name, and for leftover profile search methods. I found none.

Recorded gates: Results shows a clean build, the feedback owner and directory-sync selections passing, and an audit with no failures. That covers this delta. Template-smoke is recorded only for the first implementation pass. I ran no build, test or audit and did not check CI.

Product pages: Profile, Principals, Principal and Feedback review have titles that match their content. The generated name is the same in the header, sidebar, list, detail page and owner link. The support hint sits directly below the display name field and reads clearly.

Conclusion: all eleven findings are fixed and there are no new ones. The disposition is clean and recorded under Results in work.md.
