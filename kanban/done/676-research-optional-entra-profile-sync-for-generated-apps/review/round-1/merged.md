# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: cb1e15247b108dc22e8235e0c1736d13d27e05ce..e1430f6a43ba7b8118412c27883cab1550f2400e
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 5 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-accounts.cs:50

Violation. A current employee who unlinks Microsoft 365 is offered for locking, already ticked. Trigger (produced): a synced person who also has a passkey uses Unlink on Settings. RevokeCredential soft-revokes the EntraAccount credential, so FindCredentialByHandleAsync returns it with IsRevoked true. CompareAsync sets reason to "Credential revoked", and lines 61-64 turn any non-null reason on a synced active account into a selected Lock. Impact: the next Apply locks an enabled, licensed person out of every sign-in method. The task offers locking only for someone disabled, deleted or no longer included. The sibling case "Credential removed" is already Skipped. Fix: evaluate missing and SkipReason first, so a departed person with a revoked credential can still be locked. If the person is still included and the credential is revoked, make the row Skipped with that reason. Recurrence: add tests for a revoked credential on an included person and on a departed person.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:65

Violation. IDirectoryProfiles.FindAsync loses a person's directory data after an account merge. Trigger (produced): a synced account is merged into another account. The snapshot still holds the retired PrincipalId, and FindAsync compares ids directly, so the surviving account returns null, which the guide defines as "no sync record". It stays null until an administrator reads and applies a Changed row for that person. Impact: a product treats a synced account as not synced, against the decision that a merged account resolves to the surviving one. Fix: add an IAccountMergeStep that moves the snapshot entry to the target account, as Profile, Feedback and AgentLink do, or resolve survivors inside FindAsync. Recurrence: assert FindAsync(survivor) straight after a merge and before the next Apply. The current test checks only the snapshot after another Apply.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-accounts.cs:63

Violation. DirectoryProfile.Included stays true for people who have left. It becomes false only when the sync itself applies a lock (line 124). Trigger (produced): someone leaves and an administrator locks the account by hand, as the page text suggests. The account is already quarantined, so the row is Skipped and the stored profile is never updated. The same happens when the lock is left unticked, or refused for the last administrator. Impact: the guide tells products that Included distinguishes current membership from retained data, but a product would list these leavers as current staff. Fix: on Apply, record Included=false for every synced person whose fresh row is missing or excluded, whether or not a lock is applied, and keep the lock decision separate. Recurrence: test FindAsync(...).Included after a manual lock plus Apply, and after an unticked lock.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/NavMenu.razor:176

Violation. The menu entry does not follow the Microsoft 365 setting. SignInState.DirectorySyncAvailable changes only through FetchOfferedSignInMethods, which runs on authentication changes and on the Login, Settings and Choose Microsoft 365 pages. Saving on the Authentication page (SiteSettingsState.UpdateSiteSettings) does not refresh it. Trigger (produced): an administrator turns on Microsoft 365 at /Admin/Authentication, the step the guide gives just before opening Directory sync, and no entry appears until a reload. After turning it off, the entry stays and leads to a 404. Impact: breaks the decision that the page and its menu entry appear only when Microsoft 365 is set up and on. Fix: dispatch FetchOfferedSignInMethods after a successful authentication settings save. Recurrence: a state or page test that saves the setting and checks DirectorySyncAvailable and the entry.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:68

Violation. Required coverage is missing for the two riskiest paths. (1) PostgreSQL: the only sync test uses in-memory stores, and work.md says the browser smoke did too. Nothing recorded runs RunDirectoryAsync, its advisory lock, the raw SQL upsert, the nested lock, principal and profile writes in one transaction, or the AddDirectorySync migration. The two-administrators requirement is therefore proven only for the in-process semaphore. (2) The endpoint: no test covers DirectoryPage.HandleAsync, so the SettingsWrite check, the antiforgery check, the 404 when Microsoft 365 is off and HTML encoding can regress unseen. Fix: add a Postgres test in web-infrastructure-tests or the web host lane, using PostgresTestAvailability like the profile and account-merge tests, that migrates, applies, locks, unlocks and runs two applies at once. Add endpoint tests for a caller without permission, a missing token, Microsoft 365 off, and an encoded display name. Also split the single test method, which covers about a dozen scenarios in sequence, so that a failure names the broken rule. Recurrence: these tests.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:72

Opportunity. Every failure is discarded without a trace. Trigger (produced): any exception in Read or Apply, such as an unapplied migration, a constraint conflict with a first sign-in, or a code defect. The catch (Exception) returns a plain-text 409 saying to check for an active run or a storage error, and logs nothing. DirectorySync.cs:38 likewise turns InvalidOperationException, KeyNotFoundException and JsonException into "Microsoft did not return the complete directory" with no log. Impact: neither the administrator nor an operator can tell a concurrent run from a missing table. Fix: log the exception type and the HTTP status or SQLSTATE, without messages or people's data. Return the active-run message only for the busy case, through a dedicated result or exception, and render failures in the normal page with a way back. Recurrence: an endpoint test for the busy case and for a storage failure.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:109

Opportunity. The preview does not say what will change. Trigger (produced): any Changed row. evidence/changed.png shows "Ada Vale" with email and job details, but not that the name was Ada River. An existing account matched for the first time also appears only as "Changed", with no sign that a current account will be used. Impact: the administrator approves a ticked change without seeing it, although the guide says to review changed details. Fix: DirectoryRow already carries PreviousDirectoryProfile, LocalName and LocalEmail. Show old to new for each differing field, and label a first match as an existing account. Recurrence: a render test for a changed name and a first match.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:10

Opportunity. The product seam sits where product handlers cannot use it. IDirectoryProfiles, DirectoryProfile and IDirectoryInclusion are declared in the web-server project. Feature handlers (*-application.cs) compile into web-application, which web-server depends on and which has no reference back. Trigger (produced): a product such as CrunchIt writes an ordinary query handler for its staff page and cannot inject IDirectoryProfiles. tw-feature-placement also reserves projects/<artifact>/ for definitions and bootstrap. Impact: products must put staff queries in web-server or add their own port. Fix: move the interfaces and their records to an identity slice -application.cs file, keep the store implementation in the server or infrastructure layer, and update the guide's "In the web server, inject" text. Recurrence: a small application-layer consumer or test that injects IDirectoryProfiles.

### M9 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-reader.cs:73

Opportunity. One user without a userType blocks the sync for the whole organization. The reader throws JsonException when userType is null, so no preview appears, and the page says to try again later, which cannot help. Trigger: a directory account whose userType is null. I recall that Entra accounts created before the property was introduced in 2014 can have this, but I could not confirm it in Microsoft's documentation because web search was denied in this session. The code path itself is certain from reading it. Impact: a permanent failure with misleading advice. Fix: accept null as an unclassified user. LicensedMembers already treats anything other than Guest as included, so make UserType nullable or map null to an empty string. Keep rejecting a missing property as a partial row. Recurrence: a fake Graph row with a null userType.

## Evidence

- nav-menu.png
- admin-directory-sync.png
- applied.png
- changed.png
- denied.png
- locks.png
- preview-narrow.png

## Reviewer summary

I reviewed task 676, the manual Microsoft 365 directory sync, at commit e1430f6a4. The change follows the by-hand design. There is no schedule or background work. Every page is read before a preview appears, Apply reads again and leaves changed people untouched, and matching uses only tenant id and object id. The last-administrator and administrator-lock guards hold.

Nine findings are open: five bugs and four suggestions.
- M1 is the most serious. A synced person who unlinks Microsoft 365 but still works there is offered for locking, already ticked, so the next Apply locks them out.
- M2 and M3: the directory data offered to products is missing after an account merge, and still says a person is a member after an administrator locks a leaver by hand.
- M4: the menu entry does not appear or disappear when Microsoft 365 is switched on or off, until the page is reloaded.
- M5: neither the PostgreSQL path nor the page's permission and form checks have a test. The browser smoke test used in-memory stores.
- M6 to M9 are suggestions about lost error details, a preview that hides what changed, code placement, and one unclassified user blocking the whole read.

I read the diff, the surrounding stores and handlers, the recorded results and seven screenshots. I ran no builds, tests or audit, as the review rules require. The recorded build, targeted tests, template smoke test without PostgreSQL and audit all passed. I could not check the Microsoft documentation behind M9 because web search was denied; its text says so. The implementer's restated goal matches the task, so there is no misread to record. I changed no files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9
