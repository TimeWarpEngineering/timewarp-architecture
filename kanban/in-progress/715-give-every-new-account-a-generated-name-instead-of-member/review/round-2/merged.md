# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0892daf6ab38fa3db50383f93a555a8ba968495e..946ed85cfd36d3795910d9fdd948fef42c8606ed
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 5 | 0 |
| nit | 2 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/profile/get-profile/get-profile-tests.cs:274

Violation: missing coverage for the Microsoft 365, agent, avatar-upload and backfill name paths. Fixed: tests now cover a registered name on first read, a merge whose source has no profile, the avatar upload path, the agent nickname on the principal, and backfill of directory-managed, personally chosen and merged accounts. Results records the get-profile, avatar, account-merge, persistence, agent-registration and directory-sync selections as passed.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/profile/ef-profile-store-infrastructure.cs:160

Violation: the backfill marked a directory-managed name as Chosen when the synced account was merged after its last sync. Fixed: a recursive CTE follows MergedIntoPrincipalId from each snapshot entry to the final survivor before comparing names. A two-step merge test covers it.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs:142

Violation: the directory sync preview said 'Personal name kept' for a name the person never chose. Fixed: that note now appears only when AutomaticName is false. An automatic name that already matches shows the directory name alone. New and existing tests cover both cases.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/profile/admin-account-lookup-application.cs:56

Opportunity: one owner for the fallback name. Fixed: AdminAccountLookup.LoadAsync supplies the default for every requested known principal, survivors included. FeedbackOwnerNames uses the same path, and the handler fallbacks and the '(no profile)' branch are gone. The feedback contract comments this left out of date are M10.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/profile/profile-merge-step-application.cs:7

Opportunity: types over discipline. Fixed: IPrincipalStore is a required constructor parameter in ProfileMergeStep, GetProfile.Handler and UploadProfileAvatar.Handler, and the null branches are deleted.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/profile/i-profile-directory-application.cs:17

Opportunity: delete the obsolete search path. Fixed: SearchAsync is gone from IProfileDirectory, ProfileDirectory, IProfileStore and both stores, along with its tests, Design text and the CA1862 suppression with its baseline entry. One leftover test stub method is M11.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:288

Opportunity: use the form field's own hint. Fixed: the sentence is now the FormField Hint and the raw small element is removed. evidence/profile-page.png shows it in the grey helper style below the control.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/admin/principals/get-principal/get-principal-contracts.cs:8

Opportunity: stale Design text and an unreachable branch. Fixed: every region the finding named is updated and the 'No profile.' branch is removed. Two feedback contracts the finding did not name became stale through the M4 fix; see M10.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/profile/profile-preference-defaults-application.cs:31

Opportunity: 'Fox' and 'Robin' worked against the rule that no words are about people. Fixed: replaced with Zebra and Toucan at the same list positions. Both pinned examples were updated, and the reason is recorded in the task notes.

### M10 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-admin-view-contracts.cs:14

Opportunity: two contract Design regions became false through the M4 fix. feedback-admin-view-contracts.cs:13-14 says OwnerDisplayName is set only when the caller holds admin.profiles.read 'and the filer has a profile row'. list-feedback-contracts.cs:15-16 says the same and adds '(null otherwise)'. Trigger (produced): any feedback owner who has not opened their profile. The server now returns the registered or generated name, and feedback-owner-name-tests.cs asserts that. Impact: Design regions are intent evidence in this repo, so a reader would expect null and could restore the old behaviour. Fix: in both files, say the name is set when the caller holds admin.profiles.read, and that an owner without a profile row gets the registered or generated name. Recurrence: none proposed; this is judgment.

### M11 — Severity: nit — Status: open

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:346

Opportunity: delete code the M6 fix made obsolete. The UnavailableProfiles test double still declares SearchAsync, which IProfileStore no longer has, so the method implements nothing and has no caller. Trigger (produced): anyone reading or copying this stub. Impact: it suggests the store still has a search method. Fix: delete line 346. Recurrence: an explicit interface implementation in test doubles would make the compiler reject a removed member.

## Evidence

- evidence/feedback-owner-link.png
- evidence/principal-detail-page.png
- evidence/principals-page.png
- evidence/profile-page.png

## Reviewer summary

Round 2 review of the fix pass for task 715, at 946ed85c. All nine round 1 findings (M1 to M9) are fixed. Two small leftovers from those fixes are open, so the walk needs one short, mechanical fix pass.

- M10 (nit): two feedback contract files still say the owner's name is null when the owner has no profile. The M4 fix changed that: the owner now gets a registered or generated name.
- M11 (nit): one directory-sync test stub still has the `SearchAsync` method that M6 removed from the interface.

I found no behaviour bug in the fix delta. The backfill now follows directory names through successive merges. The sync preview says "Personal name kept" only for names the person chose. Admin and feedback pages share one fallback name, and the principal store is a required dependency.

I opened all four screenshots. The same generated name, "Lemon Panda 7405", appears on Profile, Principals, the principal detail page and Feedback review. The support hint now uses the shared helper style. The implementer's restatement matches the task, so I recorded no misread.

I ran no build, test or audit. The recorded results cover the changed paths and report a clean build, passing test selections and an audit with no failures. Two limits on that record: template-smoke is recorded only for the first implementation pass, not after the fixes, and I did not check CI.

There is no review disposition yet because findings are open, so I left `work.md` unchanged.

## Reviewer detail

fix pass needed for open findings M10, M11
