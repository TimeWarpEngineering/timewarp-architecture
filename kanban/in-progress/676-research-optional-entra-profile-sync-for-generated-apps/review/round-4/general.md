# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: e3ab13a1a9616329df42c43f3bd2619a2585408e..3e65b7eb04cbb285b9a64e70c40a94869972b9dc
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-accounts.cs:50

Violation. A current employee who unlinked Microsoft 365 was offered for locking, already ticked. Fixed in round 2: the lock reason comes only from absence or the inclusion rule, and a revoked or removed credential on an included person gives a Skipped row. The round 4 merge does not touch this.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-store.cs:59

Violation. IDirectoryProfiles.FindAsync lost a person's directory data after an account merge. Fixed in round 2: stored account ids are resolved to their survivor through ResolveSuccessorsAsync. The round 4 merge does not touch this.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-sync.cs:77

Violation. DirectoryProfile.Included stayed true for people who had left unless the sync itself locked them. Fixed in round 2: Apply records Included=false for every missing or excluded synced person, separately from the lock. The round 4 merge does not touch this.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:315

Violation. The Directory sync menu entry did not follow the Microsoft 365 setting until a reload. Fixed in round 2: a successful save dispatches FetchOfferedSignInMethods. Rechecked in round 4: the call survived the merge with the reorganized page, and Move_The_Form_To_The_Saved_Response still checks both the state and the menu link.

### M5 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs:68

Violation. Coverage was missing for PostgreSQL and the endpoint. Fixed in round 2 with a migrated PostgreSQL test and an endpoint test. The round 4 merge does not change this file.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:73

Opportunity. Failures were discarded without a trace. Fixed in round 2: the exception type, HTTP status and SQLSTATE are logged without the message, and only DirectoryBusyException gives 409.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:115

Opportunity. The preview did not say what would change. Fixed in round 2: Changed rows show old and new values and label a first match.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/directory-profiles-application.cs:10

Opportunity. The product seam sat where application handlers could not use it. Fixed in round 2: IDirectoryProfiles, IDirectoryInclusion and their records are in an identity -application.cs file, and the guide says so.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-reader.cs:63

Opportunity. One user with a null userType blocked the sync for the whole organization. Fixed in round 2: null counts as unclassified, and a missing property still fails the read.

### M10 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-page.cs:125

Violation. On a first match, the preview announced a name or email change that Apply does not make. Fixed in round 3: DirectoryAccounts.ProfileValues holds the replace-or-keep rule for both the preview and Apply, with a regression test. The round 4 merge does not touch this.

### M11 — Severity: suggestion — Status: open

- Location: kanban/in-progress/676-research-optional-entra-profile-sync-for-generated-apps/evidence/readme.md:14

Opportunity. The recorded evidence for the Authentication page shows a page this branch no longer has. Trigger (produced): merge fe2552a1c brought in task 714's reorganized AuthenticationPage.razor, but evidence/admin-authentication.png was last recorded in 171f82bb5, before that merge. It shows 'Accepted tenant list', 'Add tenant id' and a long tenant-id help paragraph, which are gone from source; the current page has 'Organizations', one 'Domain or organization ID' box and a 'Passkeys' section. Impact: evidence/readme.md says the image covers AuthenticationPage, and How to validate links it as the result of the save check, so the evidence misdescribes the page being merged. Nobody has recorded the reorganized page with the Directory sync entry; the post-merge 'smoke' in work.md is only the draft test. Fix: on the merged code, repeat the browser check (save Microsoft 365 sign-in off, then on, without reloading), replace admin-authentication.png with a capture that includes the page title and the Directory sync menu entry, and record the check under CI conflict resolution in work.md. No product code change is expected. Recurrence: an evidence check that flags an image older than the last change to a component it says it covers.

## Reviewer notes

Reviewed the delta since round 3 (8f0030ff1..3e65b7eb0): merge commit fe2552a1c, its conflict resolution, the updated work.md, and how the task's code sits on top of master at e3ab13a1a.

Merge: outside the kanban folder, only AuthenticationPage.razor and authentication-page-draft-tests.cs were changed on both sides. In the page, the task's one added line, NoSubSignInState.FetchOfferedSignInMethods() after a successful save, sits in the right place in the reorganized submit handler. In the tests, master had moved the helpers into authentication-draft-host.cs. The resolution takes master's version and adds the task's three needs there: the rendered NavMenu, the SettingsWrite claim and the scripted sign-in response. It keeps master's lookup error outcomes. The deleted authentication-scripted-web-server.cs has no remaining users, since other test classes have their own nested type. Master's 18 tests are all present, no assertion was loosened, and the two directory sync assertions remain. The directory sync code, its tests, the migration and the product seam are unchanged. The two newer commits on master only touch kanban files, and a trial merge is clean.

Pages: nav-menu.png shows Directory sync directly below Authentication in the Admin group, styled like its neighbours, on a Principals page whose title matches its content. It is still accurate. admin-authentication.png shows the menu entry, but the page content is the version from before task 714: the title is scrolled out of view and the labels no longer exist in source. I compared it with task 714's own screenshot of the reorganized page. I therefore cannot judge the merged Authentication page from this task's evidence, which is M11.

Recorded results after the merge cover the build, the affected test class and the audit. They do not include a browser check of the merged page. CI on PR 922 was still pending. I ran no gate and no targeted command. The restated goal matches the task.
