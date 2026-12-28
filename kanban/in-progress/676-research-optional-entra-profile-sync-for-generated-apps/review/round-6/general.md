# Review round 6 — general

Written by the host from review/round-6/verdict.json.

- Scope reviewed: 2f1195703836a0c60ffa1b5df8e7c67f0bf13268..90c1d70976ed64db7110f07d143060e842a1c29a
- Round: 6
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-accounts.cs:50

Violation. A current employee who unlinked Microsoft 365 was offered for locking, already ticked. Fixed in round 2: the lock reason comes only from absence or the inclusion rule, and a revoked or removed credential on an included person gives a Skipped row. Not touched since round 5.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:59

Violation. IDirectoryProfiles.FindAsync lost a person's directory data after an account merge. Fixed in round 2: stored account ids are resolved to their survivor through ResolveSuccessorsAsync. The round 5 fix changed only blank lines elsewhere in this file.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-sync.cs:77

Violation. DirectoryProfile.Included stayed true for people who had left unless the sync itself locked them. Fixed in round 2: Apply records Included=false for every missing or excluded synced person, separately from the lock. Not touched since round 5.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:315

Violation. The Directory sync menu entry did not follow the Microsoft 365 setting until a reload. Fixed in round 2: a successful save dispatches FetchOfferedSignInMethods. Not touched since round 5.

### M5 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:68

Violation. Coverage was missing for PostgreSQL and the endpoint. Fixed in round 2 with a migrated PostgreSQL test and an endpoint test. The round 5 fix moved one blank line in this file and changed no test.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:73

Opportunity. Failures were discarded without a trace. Fixed in round 2: the exception type, HTTP status and SQLSTATE are logged without the message, and only DirectoryBusyException gives 409. Not touched since round 5.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:115

Opportunity. The preview did not say what would change. Fixed in round 2: Changed rows show old and new values and label a first match. Not touched since round 5.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/directory-profiles-application.cs:10

Opportunity. The product seam sat where application handlers could not use it. Fixed in round 2: IDirectoryProfiles, IDirectoryInclusion and their records are in an identity -application.cs file, and the guide says so. Not touched since round 5.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-reader.cs:63

Opportunity. One user with a null userType blocked the sync for the whole organization. Fixed in round 2: null counts as unclassified, and a missing property still fails the read. Not touched since round 5.

### M10 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:125

Violation. On a first match, the preview announced a name or email change that Apply does not make. Fixed in round 3: DirectoryAccounts.ProfileValues holds the replace-or-keep rule for both the preview and Apply, with a regression test. Not touched since round 5.

### M11 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/676-research-optional-entra-profile-sync-for-generated-apps/evidence/readme.md:14

Opportunity. The Authentication page evidence showed the page from before task 714. Fixed in round 5: admin-authentication.png shows the reorganized page with Organizations, Passkeys and the Directory sync menu entry, and the readme line describes it. Viewed again this round and still accurate.

### M12 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:77

Violation. The default generated app did not build: removing the `#if postgres` lines left a closing brace directly above the next `if`, which breaks IDE2003. Fixed in ee32ce16c: a blank line now precedes `#if postgres`, and the separator after the if block sits inside the region, so both variants keep exactly one blank line. The same commit moves the separator in directory-sync-tests.cs inside its region, which removes a double blank line (IDE2000) without PostgreSQL. I checked both files by stripping the directives for each variant with a small awk script. work.md records template-smoke passing for SmokeDefault and SmokeNoPostgres. CI has not yet run on the fix commit; its template-smoke job is the remaining confirmation and already guards against a repeat.

## Reviewer notes

Reviewed the delta since round 5 (2f1195703..90c1d7097). Outside the task folder it contains one commit, ee32ce16c, which moves blank lines in directory-store.cs and directory-sync-tests.cs. No statement, test or assertion changed, and no check was suppressed or weakened.

M12: I ran one targeted text check, an awk script that strips the #if postgres lines from both files, once keeping and once dropping the region, and looks for a missing or doubled blank line. The reason was to confirm the suspected IDE2003 and IDE2000 faults are gone. It found none in either variant. The recorded results now cover the default template-smoke and SmokeNoPostgres, which closes the record gap named in round 5. M12 is fixed.

CI: PR 922 has no checks for ee32ce16c. In the last finished run, on fe2552a1c, template-smoke is the only failed job, which matches M12. GitHub reports the PR as conflicting. A local trial merge shows the conflict between the pushed head and master is only in this task's work.md, and that 90c1d7097 merges cleanly with master at ea32dd3a9. This is the host's kitchen bookkeeping, not a fault in the change, so it is not a finding.

Pages: neither screenshot changed in this delta. nav-menu.png shows the Principals page with a title that matches its content and Directory sync directly below Authentication in the Admin group. admin-authentication.png shows the Authentication page with matching title, breadcrumb and selected menu entry, clear Microsoft 365 and Passkeys sections, and the Directory sync entry in the same place. The Save button touches the divider above it, which round 5 traced to task 714's layout and not to this task.

The restated goal matches the task. No new finding.
