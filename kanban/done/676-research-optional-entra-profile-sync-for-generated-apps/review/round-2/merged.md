# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e1430f6a43ba7b8118412c27883cab1550f2400e..59148c631b0e6a2fae9acb343efdb01940bcdfd0
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 5 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-accounts.cs:50

Violation. A current employee who unlinked Microsoft 365 was offered for locking, already ticked. Fixed: the reason now comes only from absence or the inclusion rule. A revoked or removed credential on an included person gives a Skipped row, and a departed person with a revoked credential is still offered for locking. Skip_Unlinked_Members_But_Offer_To_Lock_Leavers covers both cases.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:59

Violation. IDirectoryProfiles.FindAsync lost a person's directory data after an account merge. Fixed: FindAsync resolves every stored account id to its survivor through ResolveSuccessorsAsync, which EfPrincipalStore overrides with a set-based lookup, and returns the surviving id. Resolve_Survivor_Before_Another_Apply checks it straight after the merge.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-sync.cs:77

Violation. DirectoryProfile.Included stayed true for people who had left unless the sync itself locked them. Fixed: Apply records Included=false for every synced person who is missing or excluded in the fresh read, separately from the lock. Tests cover an unticked lock, a refused lock on the last administrator and a manual lock.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:427

Violation. The menu entry did not follow the Microsoft 365 setting until a reload. Fixed: a successful save now dispatches FetchOfferedSignInMethods. The page test renders NavMenu and checks the state and the link after a save, and work.md records a browser check in both directions.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:68

Violation. Coverage was missing for PostgreSQL and the endpoint. Fixed: a test on a migrated PostgreSQL host covers two applies at once, profile writes, lock and unlock. An endpoint test covers missing permission, an invalid form token, Microsoft 365 off, name encoding, the busy response and a storage failure. The single long test is split by rule, and I found no loosened assertion. The recorded run passed 11 tests with none skipped.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:73

Opportunity. Failures were discarded without a trace. Fixed: the exception type, HTTP status and SQLSTATE are logged without the message. DirectoryBusyException alone gives 409, other failures give 500, and both render in the normal page.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:115

Opportunity. The preview did not say what would change. Fixed: Changed rows show old and new values and label a first match as an existing account. evidence/changed.png shows Ada River → Ada Vale. The wording for a first match with a personal name is a new defect, tracked as M10.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/directory-profiles-application.cs:10

Opportunity. The product seam sat where application handlers could not use it. Fixed: IDirectoryProfiles, IDirectoryInclusion and their records moved to an identity -application.cs file, and the guide now says to inject in an application handler.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-reader.cs:63

Opportunity. One user with a null userType blocked the sync for the whole organization. Fixed: UserType is nullable, null counts as unclassified, and a missing property still fails the read. Include_Unclassified_Licensed_Members covers the null value.

### M10 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:126

Violation. On a first match, the preview announces a name or email change that Apply does not make. Trigger (produced): someone who already has an account with a Microsoft 365 credential has set their own display name or email, and an administrator reads people for the first time. Lines 126-127 use LocalName and LocalEmail as the old value under the labels "Directory name" and "Directory email", so the row reads "Directory name · Steve → Steven Cramer". UpdateProfileAsync (directory-accounts.cs:161-171) replaces the name only when it is "Member" or equals the previous directory name, and the email only when it is empty or equals the previous directory email. With no previous record, "Steve" stays. Impact: this breaks the task decisions that Apply does what the preview shows and that a name or email the person set stays. An administrator may untick someone to protect a name that was never at risk. Fix: put the replace-or-keep rule in one method used by both Render and UpdateProfileAsync. On a first match, show old → new only when the account value will be replaced. Otherwise show the directory value and say that the personal name or email is kept. Recurrence: a render test for a first match whose profile has a personal name and email, then Apply, checking that the preview does not announce a replacement and that the profile is unchanged. The current first-match test has no stored profile.

## Evidence

- nav-menu.png
- admin-authentication.png
- changed.png

## Reviewer summary

I reviewed the round 1 fixes for task 676 at commit 59148c631. All nine earlier findings are fixed. One new bug, M10, is open, so this needs another fix pass.

M10: the new "what will change" text in the preview is wrong for some existing accounts. If someone already has an account and has set their own name or email, the first preview shows, for example, "Directory name · Steve → Steven Cramer". Apply correctly keeps "Steve". The administrator is therefore shown a change that will not happen, and may untick that person to protect their name. The data itself is safe.

What the fixes now do:
- Someone who only unlinks Microsoft 365 is no longer offered for locking.
- Directory data follows a merged account straight away.
- People who left are recorded as gone even when the lock is unticked, refused or was made by hand.
- The menu entry follows the Microsoft 365 setting after a save.
- Errors are logged by type and code only, and only an active run is reported as a conflict.
- New tests cover a migrated PostgreSQL database with two applies at once, and the page's permission, form-token, off-switch and encoding checks.

I read the fix commit, the code around it, the recorded results and three screenshots. I ran no build, tests or audit, as the review rules require. The implementer's record shows the build, both focused test classes (11 and 12 tests, none skipped), skill lint and audit passing after the fixes. The template smoke test without PostgreSQL is recorded only for the first implementation, not after these fixes. The live check against a real organization is still Steven's to do, as the task says. The restated goal matches the task, so there is no misread to record. I changed no files.

## Reviewer detail

fix pass needed for open findings M10
