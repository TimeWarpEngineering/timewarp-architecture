# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 59148c631b0e6a2fae9acb343efdb01940bcdfd0..8f0030ff187488615e63cba421f782ba52bb0da7
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 6 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-accounts.cs:50

Violation. A current employee who unlinked Microsoft 365 was offered for locking, already ticked. Fixed in round 2: the lock reason comes only from absence or the inclusion rule, and a revoked or removed credential on an included person gives a Skipped row. The round 3 delta does not touch this.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:59

Violation. IDirectoryProfiles.FindAsync lost a person's directory data after an account merge. Fixed in round 2: stored account ids are resolved to their survivor through ResolveSuccessorsAsync. The round 3 delta does not touch this.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-sync.cs:77

Violation. DirectoryProfile.Included stayed true for people who had left unless the sync itself locked them. Fixed in round 2: Apply records Included=false for every missing or excluded synced person, separately from the lock. The round 3 delta does not touch this.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:427

Violation. The Directory sync menu entry did not follow the Microsoft 365 setting until a reload. Fixed in round 2: a successful save dispatches FetchOfferedSignInMethods, covered by a page test and a recorded browser check. The round 3 delta does not touch this.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:68

Violation. Coverage was missing for PostgreSQL and the endpoint. Fixed in round 2 with a migrated PostgreSQL test and an endpoint test. Round 3 only moves the existing-account setup into a shared helper and adds one test; no assertion was loosened.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:73

Opportunity. Failures were discarded without a trace. Fixed in round 2: the exception type, HTTP status and SQLSTATE are logged without the message, and only DirectoryBusyException gives 409.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:115

Opportunity. The preview did not say what would change. Fixed in round 2: Changed rows show old and new values and label a first match. The first-match wording defect this introduced was M10, now fixed.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/directory-profiles-application.cs:10

Opportunity. The product seam sat where application handlers could not use it. Fixed in round 2: IDirectoryProfiles, IDirectoryInclusion and their records are in an identity -application.cs file, and the guide says so.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-reader.cs:63

Opportunity. One user with a null userType blocked the sync for the whole organization. Fixed in round 2: null counts as unclassified, and a missing property still fails the read.

### M10 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:125

Violation. On a first match, the preview announced a name or email change that Apply does not make. Fixed: the replace-or-keep rule is now in DirectoryAccounts.ProfileValues, called by both Render and UpdateProfileAsync with the conditions unchanged. A first match shows old → new only when the account value will be replaced; otherwise it shows the directory value with 'Personal name kept' or 'Personal email kept'. First_Match_Shows_And_Keeps_Personal_Name_And_Email checks the preview text, applies it, and confirms the saved name and email are unchanged. evidence/first-match.png shows the wording.

## Evidence

- nav-menu.png
- admin-authentication.png
- first-match.png

## Reviewer summary

Round 3 review of task 676 at commit 8f0030ff1. The one open finding, M10, is fixed. I found no new problems, so all ten findings (six bugs, four suggestions) are now fixed.

On a first match, the preview now uses the same name and email rule as Apply. If someone set their own name or email, the page shows the Microsoft 365 value and says the personal one is kept. It shows old → new only when Apply will really change the account. A new test starts with a personal name and email, checks the preview text, applies it, and confirms both values are unchanged.

I read the fix commit, the surrounding code, the recorded results and three screenshots. I ran no build, tests or audit, as the review rules require. The implementer's record for this fix shows a clean build, all 12 directory sync tests passing with none skipped, a browser check, and an audit with 0 failures and 4 warnings.

Two things to know before relying on this. The template smoke test without PostgreSQL is recorded only for the first implementation, not after the review fixes. The live check against a real organization is still Steven's to do once consent is given, as the task says.

The restated goal matches the task, so there is no misread to record. My only edit was adding the review disposition to Results in work.md, left unstaged.
