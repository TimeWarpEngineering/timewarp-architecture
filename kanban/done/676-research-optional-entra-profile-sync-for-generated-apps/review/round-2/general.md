# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e1430f6a43ba7b8118412c27883cab1550f2400e..59148c631b0e6a2fae9acb343efdb01940bcdfd0
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-accounts.cs:50

Violation. A current employee who unlinked Microsoft 365 was offered for locking, already ticked. Fixed: the reason now comes only from absence or the inclusion rule. A revoked or removed credential on an included person gives a Skipped row, and a departed person with a revoked credential is still offered for locking. Skip_Unlinked_Members_But_Offer_To_Lock_Leavers covers both cases.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:59

Violation. IDirectoryProfiles.FindAsync lost a person's directory data after an account merge. Fixed: FindAsync resolves every stored account id to its survivor through ResolveSuccessorsAsync, which EfPrincipalStore overrides with a set-based lookup, and returns the surviving id. Resolve_Survivor_Before_Another_Apply checks it straight after the merge.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-sync.cs:77

Violation. DirectoryProfile.Included stayed true for people who had left unless the sync itself locked them. Fixed: Apply records Included=false for every synced person who is missing or excluded in the fresh read, separately from the lock. Tests cover an unticked lock, a refused lock on the last administrator and a manual lock.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:427

Violation. The menu entry did not follow the Microsoft 365 setting until a reload. Fixed: a successful save now dispatches FetchOfferedSignInMethods. The page test renders NavMenu and checks the state and the link after a save, and work.md records a browser check in both directions.

### M5 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:68

Violation. Coverage was missing for PostgreSQL and the endpoint. Fixed: a test on a migrated PostgreSQL host covers two applies at once, profile writes, lock and unlock. An endpoint test covers missing permission, an invalid form token, Microsoft 365 off, name encoding, the busy response and a storage failure. The single long test is split by rule, and I found no loosened assertion. The recorded run passed 11 tests with none skipped.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:73

Opportunity. Failures were discarded without a trace. Fixed: the exception type, HTTP status and SQLSTATE are logged without the message. DirectoryBusyException alone gives 409, other failures give 500, and both render in the normal page.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:115

Opportunity. The preview did not say what would change. Fixed: Changed rows show old and new values and label a first match as an existing account. evidence/changed.png shows Ada River → Ada Vale. The wording for a first match with a personal name is a new defect, tracked as M10.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/directory-profiles-application.cs:10

Opportunity. The product seam sat where application handlers could not use it. Fixed: IDirectoryProfiles, IDirectoryInclusion and their records moved to an identity -application.cs file, and the guide now says to inject in an application handler.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-reader.cs:63

Opportunity. One user with a null userType blocked the sync for the whole organization. Fixed: UserType is nullable, null counts as unclassified, and a missing property still fails the read. Include_Unclassified_Licensed_Members covers the null value.

### M10 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:126

Violation. On a first match, the preview announces a name or email change that Apply does not make. Trigger (produced): someone who already has an account with a Microsoft 365 credential has set their own display name or email, and an administrator reads people for the first time. Lines 126-127 use LocalName and LocalEmail as the old value under the labels "Directory name" and "Directory email", so the row reads "Directory name · Steve → Steven Cramer". UpdateProfileAsync (directory-accounts.cs:161-171) replaces the name only when it is "Member" or equals the previous directory name, and the email only when it is empty or equals the previous directory email. With no previous record, "Steve" stays. Impact: this breaks the task decisions that Apply does what the preview shows and that a name or email the person set stays. An administrator may untick someone to protect a name that was never at risk. Fix: put the replace-or-keep rule in one method used by both Render and UpdateProfileAsync. On a first match, show old → new only when the account value will be replaced. Otherwise show the directory value and say that the personal name or email is kept. Recurrence: a render test for a first match whose profile has a personal name and email, then Apply, checking that the preview does not announce a replacement and that the profile is unchanged. The current first-match test has no stored profile.

## Reviewer notes

Reviewed the fix commit 171f82bb5 and the kitchen commits around it against round 1's findings, task.md and the restated goal. I read the five directory-sync files in full, the new application-layer seam, the PostgreSQL run method, the successor lookup, the Authentication page save, the guide text, the rewritten tests and the updated results.

M1 to M9 are fixed, and each fix sits at the cause. The departure decision no longer depends on credential state. Membership is recorded separately from locking. Survivor resolution uses the existing store method, which the database store overrides with a set-based lookup. The split tests keep the earlier checks on paging, retry, stale selections, personal edits, administrator locks, the last administrator and concurrent applies.

One new defect came from the M7 fix: on a first match, the preview presents a personal name or email as if it will be replaced, while Apply keeps it (M10).

One limit I did not raise as a finding: a leaver whom an administrator locked by hand and who later returns keeps Included=false until the account is unlocked and another run is applied. The account is locked during that time, and the next preview after unlocking shows the person as returning.

Pages: in nav-menu.png, Directory sync sits directly below Authentication in the Admin group, with a clear label and the same style as its neighbours. admin-authentication.png is scrolled down, so the page title is out of view. The highlighted menu item, the passkey section heading and the Save authentication settings button match the page, and Directory sync is present in the menu. changed.png shows the old and new name clearly and keeps the unticked person unticked.

The recorded results cover the build, both changed test classes, skill lint, the version check and audit after the fixes. The template smoke test without PostgreSQL is recorded only for the initial implementation. I ran no gate and no targeted command.
