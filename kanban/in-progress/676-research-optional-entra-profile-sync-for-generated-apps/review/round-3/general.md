# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 59148c631b0e6a2fae9acb343efdb01940bcdfd0..8f0030ff187488615e63cba421f782ba52bb0da7
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-accounts.cs:50

Violation. A current employee who unlinked Microsoft 365 was offered for locking, already ticked. Fixed in round 2: the lock reason comes only from absence or the inclusion rule, and a revoked or removed credential on an included person gives a Skipped row. The round 3 delta does not touch this.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:59

Violation. IDirectoryProfiles.FindAsync lost a person's directory data after an account merge. Fixed in round 2: stored account ids are resolved to their survivor through ResolveSuccessorsAsync. The round 3 delta does not touch this.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-sync.cs:77

Violation. DirectoryProfile.Included stayed true for people who had left unless the sync itself locked them. Fixed in round 2: Apply records Included=false for every missing or excluded synced person, separately from the lock. The round 3 delta does not touch this.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:427

Violation. The Directory sync menu entry did not follow the Microsoft 365 setting until a reload. Fixed in round 2: a successful save dispatches FetchOfferedSignInMethods, covered by a page test and a recorded browser check. The round 3 delta does not touch this.

### M5 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:68

Violation. Coverage was missing for PostgreSQL and the endpoint. Fixed in round 2 with a migrated PostgreSQL test and an endpoint test. Round 3 only moves the existing-account setup into a shared helper and adds one test; no assertion was loosened.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:73

Opportunity. Failures were discarded without a trace. Fixed in round 2: the exception type, HTTP status and SQLSTATE are logged without the message, and only DirectoryBusyException gives 409.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:115

Opportunity. The preview did not say what would change. Fixed in round 2: Changed rows show old and new values and label a first match. The first-match wording defect this introduced was M10, now fixed.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/directory-profiles-application.cs:10

Opportunity. The product seam sat where application handlers could not use it. Fixed in round 2: IDirectoryProfiles, IDirectoryInclusion and their records are in an identity -application.cs file, and the guide says so.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-reader.cs:63

Opportunity. One user with a null userType blocked the sync for the whole organization. Fixed in round 2: null counts as unclassified, and a missing property still fails the read.

### M10 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:125

Violation. On a first match, the preview announced a name or email change that Apply does not make. Fixed: the replace-or-keep rule is now in DirectoryAccounts.ProfileValues, called by both Render and UpdateProfileAsync with the conditions unchanged. A first match shows old → new only when the account value will be replaced; otherwise it shows the directory value with 'Personal name kept' or 'Personal email kept'. First_Match_Shows_And_Keeps_Personal_Name_And_Email checks the preview text, applies it, and confirms the saved name and email are unchanged. evidence/first-match.png shows the wording.

## Reviewer notes

Reviewed the delta since round 2 (59148c631..8f0030ff1): directory-accounts.cs, directory-page.cs, directory-sync-tests.cs, the evidence and the updated work.md, against M10, task.md and the restated goal.

The fix sits at the cause. ProfileValues holds the one rule for replacing or keeping a name and email, and it has two callers: the preview and the profile update. The conditions moved unchanged, so Apply behaves as before. With no stored profile, Render starts from the same default name that UpdateProfileAsync uses when it creates one, so the two agree there too. For people already synced, the preview still compares the previous and current directory records, labelled as directory name and email, which is accurate. Values are still HTML-encoded.

The new test covers the exact trigger from M10. The other test change is a setup helper, with its assertions intact.

Pages: nav-menu.png shows Directory sync directly below Authentication in the Admin group, styled like its neighbours, on a Principals page whose title matches its content. admin-authentication.png is scrolled down, so the page title is out of view; the highlighted menu item, section headings and save button fit the page, and Directory sync is present in the menu. first-match.png has a clear title and says plainly that the personal name and email are kept, with arrows only on job title, department and office.

The recorded results cover the build, the changed test class, a browser check and the audit after this fix. The template smoke test without PostgreSQL is recorded only for the initial implementation. I ran no gate and no targeted command. No new findings.
