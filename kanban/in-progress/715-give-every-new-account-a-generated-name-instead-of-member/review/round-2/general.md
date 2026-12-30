# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0892daf6ab38fa3db50383f93a555a8ba968495e..946ed85cfd36d3795910d9fdd948fef42c8606ed
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/profile/get-profile/get-profile-tests.cs:274

Violation: missing coverage for the Microsoft 365, agent, avatar-upload and backfill name paths. Fixed: tests now cover a registered name on first read, a merge whose source has no profile, the avatar upload path, the agent nickname on the principal, and backfill of directory-managed, personally chosen and merged accounts. Results records the get-profile, avatar, account-merge, persistence, agent-registration and directory-sync selections as passed.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/profile/ef-profile-store-infrastructure.cs:160

Violation: the backfill marked a directory-managed name as Chosen when the synced account was merged after its last sync. Fixed: a recursive CTE follows MergedIntoPrincipalId from each snapshot entry to the final survivor before comparing names. A two-step merge test covers it.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs:142

Violation: the directory sync preview said 'Personal name kept' for a name the person never chose. Fixed: that note now appears only when AutomaticName is false. An automatic name that already matches shows the directory name alone. New and existing tests cover both cases.

### M4 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/profile/admin-account-lookup-application.cs:56

Opportunity: one owner for the fallback name. Fixed: AdminAccountLookup.LoadAsync supplies the default for every requested known principal, survivors included. FeedbackOwnerNames uses the same path, and the handler fallbacks and the '(no profile)' branch are gone. The feedback contract comments this left out of date are M10.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/profile/profile-merge-step-application.cs:7

Opportunity: types over discipline. Fixed: IPrincipalStore is a required constructor parameter in ProfileMergeStep, GetProfile.Handler and UploadProfileAvatar.Handler, and the null branches are deleted.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/profile/i-profile-directory-application.cs:17

Opportunity: delete the obsolete search path. Fixed: SearchAsync is gone from IProfileDirectory, ProfileDirectory, IProfileStore and both stores, along with its tests, Design text and the CA1862 suppression with its baseline entry. One leftover test stub method is M11.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:288

Opportunity: use the form field's own hint. Fixed: the sentence is now the FormField Hint and the raw small element is removed. evidence/profile-page.png shows it in the grey helper style below the control.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/admin/principals/get-principal/get-principal-contracts.cs:8

Opportunity: stale Design text and an unreachable branch. Fixed: every region the finding named is updated and the 'No profile.' branch is removed. Two feedback contracts the finding did not name became stale through the M4 fix; see M10.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/profile/profile-preference-defaults-application.cs:31

Opportunity: 'Fox' and 'Robin' worked against the rule that no words are about people. Fixed: replaced with Zebra and Toucan at the same list positions. Both pinned examples were updated, and the reason is recorded in the task notes.

### M10 — Severity: nit — Status: open

- Location: source/container-apps/web/features/feedback/feedback-admin-view-contracts.cs:14

Opportunity: two contract Design regions became false through the M4 fix. feedback-admin-view-contracts.cs:13-14 says OwnerDisplayName is set only when the caller holds admin.profiles.read 'and the filer has a profile row'. list-feedback-contracts.cs:15-16 says the same and adds '(null otherwise)'. Trigger (produced): any feedback owner who has not opened their profile. The server now returns the registered or generated name, and feedback-owner-name-tests.cs asserts that. Impact: Design regions are intent evidence in this repo, so a reader would expect null and could restore the old behaviour. Fix: in both files, say the name is set when the caller holds admin.profiles.read, and that an owner without a profile row gets the registered or generated name. Recurrence: none proposed; this is judgment.

### M11 — Severity: nit — Status: open

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:346

Opportunity: delete code the M6 fix made obsolete. The UnavailableProfiles test double still declares SearchAsync, which IProfileStore no longer has, so the method implements nothing and has no caller. Trigger (produced): anyone reading or copying this stub. Impact: it suggests the store still has a search method. Fix: delete line 346. Recurrence: an explicit interface implementation in test doubles would make the compiler reject a removed member.

## Reviewer notes

Reviewed the fix delta 1eb34cc5e..946ed85cf against M1 to M9, the task, the implementer restatement, the recorded results and the four screenshots.

Correctness: I traced the recursive backfill query, the directory preview projection and its AutomaticName source, the shared fallback in AdminAccountLookup with all its callers (principal list, principal detail, feedback list and thread, chat target), and the required principal store in the two handlers and the merge step. ListPrincipals and GetPrincipal pass the principals they already loaded, so their direct dictionary lookups cannot miss. The recursive query uses UNION, so it ends even if the merge data held a cycle. I found no behaviour bug.

Tests: the new cases exercise the paths round 1 found untested, and no assertion was loosened. Changed expectations in the feedback tests follow the intended behaviour, and the removed search tests went with the removed API. The changed name examples have a stated reason.

Product pages: titles match content on all four pages. The generated name is consistent across the header, sidebar, list, detail page and feedback owner link. The support hint sits directly below the display name field and reads clearly.

Conclusion: M1 to M9 are fixed. Two nits remain from the fixes: stale contract comments (M10) and a dead test stub method (M11). This was a reading review; I ran no build, test or audit and did not check CI.
