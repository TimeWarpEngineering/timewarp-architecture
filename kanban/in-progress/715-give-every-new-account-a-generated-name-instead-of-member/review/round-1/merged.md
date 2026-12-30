# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 35c4ab4d801727f5a85cf2f081b8aaad4eba5b4c..0892daf6ab38fa3db50383f93a555a8ba968495e
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 5 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/profile/get-profile/get-profile-tests.cs:442

Violation: missing required coverage, and the recorded results do not cover the change. The checklist ticks 'New accounts get the right name for passkey and Microsoft 365', but no test passes a principal store to GetProfile.Handler, UploadProfileAvatar.Handler or ProfileMergeStep. Every test takes the null default, so the Principal.DisplayName lookup never runs in them. Also untested: an agent's nickname copied to Principal.DisplayName (complete-agent-key-registration-handler-application.cs:63), the backfill's match against directory snapshot JSON (ef-profile-store-infrastructure.cs:180-186), and the backfill's rule that a merged account gets its generated name. Results lists 11 test selections, but not directory-sync-tests.cs, the agent registration tests or the upload-avatar tests, although directory-accounts.cs, directory-endpoints.cs and both handlers changed. Trigger (produced): any regression in those paths. Impact: Microsoft 365 or agent accounts could silently get generated names, or synced names could be classified wrongly, with no failing test. Fix: add GetProfile and merge tests with an InMemoryPrincipalStore holding a display name (including a merge whose source has no profile), an agent registration assertion on the principal's name, and backfill cases for a directory-managed name, a personally chosen name and a merged principal with a Microsoft 365 name. Run those plus the directory-sync, agent-registration and upload-avatar tests, and record them in Results. Recurrence: these tests, together with M5.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/profile/ef-profile-store-infrastructure.cs:184

Violation. The backfill marks a name managed by directory sync as Chosen when the synced account was merged after its last sync. The match requires the snapshot's PrincipalId to equal the profile's id, but after a merge the snapshot still holds the retired account's id until the next sync rewrites it, while the old merge step copied the name onto the survivor. Trigger (produced): sync a person, merge that account into one still called 'Member', then upgrade before another sync. Impact: the survivor's name is stored as Chosen, so ProfileValues never updates it and later Microsoft 365 renames stop reaching the account. Before this change the name was still updated, because it was compared with the previous directory name through SurvivorAsync. Fix: resolve the snapshot principal through MergedIntoPrincipalId to its final survivor (a recursive CTE, or ResolveSuccessorsAsync in C#) before comparing. Recurrence: a backfill test with a synced, then merged, account. Found by reading the code; no command was run.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs:142

Violation. The directory sync preview says 'Personal name kept' for a name the person never chose. On a first directory match, the else branch runs whenever the resulting name equals the current one. An account created with Microsoft 365 now starts with the Microsoft 365 name (source Registered), so the two are equal by default. Trigger (produced): sign up with Microsoft 365 as 'Mira Lane', open the app, then preview directory sync; the row reads 'Mira Lane · Personal name kept'. Previously that profile was 'Member' and showed a normal name difference. Impact: the administrator is told the sync will leave the name alone, but AutomaticName is true and later syncs will overwrite it. Fix: show 'Personal name kept' only when directoryRow.AutomaticName is false; when the name is automatic and already equal, show the directory name without that note. Recurrence: a Project test for a Registered profile whose name equals the directory name.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/profile/admin-account-lookup-application.cs:27

Opportunity: one owner for the fallback name. ListPrincipals and GetPrincipal each add ProfileDirectory.DefaultFor themselves, while the shared AdminAccountLookup and FeedbackOwnerNames still return nothing for an account with no profile. Trigger (produced): an account registered after startup that has not yet loaded its profile. Its own row shows 'Violet Koala 7597', but 'Merged into …' shows only its id when it is the survivor, and FeedbackOwnerLink shows the raw id with '(no profile)'. Impact: the same account has a name on one admin page and an id on another, which is what this task set out to remove. Fix: apply the default inside AdminAccountLookup.LoadAsync for every requested id, including survivors, use the same path in FeedbackOwnerNames, and delete the two handler fallbacks. Then remove the '(no profile)' branch in FeedbackOwnerLink.razor and update feedback-owner-name-tests.cs:158. Recurrence: a lookup that always returns an entry for a known principal, so a caller cannot forget the fallback.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/profile/profile-merge-step-application.cs:7

Opportunity: types over discipline. IPrincipalStore is an optional constructor parameter defaulting to null in ProfileMergeStep, GetProfile.Handler (get-profile-handler-application.cs:52) and UploadProfileAvatar.Handler (upload-profile-avatar-handler-application.cs:31). The hosts always register a principal store, so the null path exists only for tests that omit it. Trigger (produced): the current tests construct all three without the store. Impact: a missing store silently gives a generated name instead of the Microsoft 365 or agent name, and ProfileMergeStep returns early, with no error. This is also why M1 went unnoticed. Fix: make the parameter required in all three, delete the null branches, and pass an InMemoryPrincipalStore in the tests. Recurrence: the compiler then rejects a construction without it.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/profile/i-profile-directory-application.cs:27

Opportunity: delete code this change made obsolete. ListPrincipals was the only production caller of IProfileDirectory.SearchAsync and now filters its own snapshot. A search of source and tests finds only test callers, the test wrapper in feedback-triage-world-tests.cs, and ProfileDirectory's own call to IProfileStore.SearchAsync. Impact: a second search path remains that does not find accounts without a profile, so a later caller could pick the one that misses them. Fix: remove SearchAsync from IProfileDirectory, ProfileDirectory, IProfileStore, InMemoryProfileStore and EfProfileStore, with its tests and the Design text describing it. Have the backfill test at profile-postgres-persistence-tests.cs:45 read the stored row with FindAsync instead. Recurrence: one search path leaves nothing to drift.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:290

Opportunity: use the form field's own hint. The support text is a raw <small> inside FormField, although FormField has a Hint parameter that renders the shared twe-type-helper style below the control, and its Design region says Ask's Tag reads only the label and hint. Trigger (produced): open /Profile; in evidence/profile-page.png the line is small dark text, unlike the grey helper text elsewhere on the page. Impact: inconsistent styling, and Ask's Tag cannot see the text. Fix: move the sentence to Hint="…" on the FormField, remove the <small>, and retake the screenshot. Recurrence: an analyzer in the style of TWA0052 could report a raw <small> inside FormField (proposed, not existing).

### M8 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/features/admin/principals/get-principal/get-principal-contracts.cs:8

Opportunity: stale Design text and an unreachable branch. These comments still say the name or profile is null when an account has no profile row: get-principal-contracts.cs:8-9, list-principals-contracts.cs:13-14, PrincipalsPage.razor.cs:15-16 and the header of get-principal-tests.cs. The site-settings-seed-hosted-service-server.cs Purpose and Design regions do not mention that it now also runs the profile name backfill. i-profile-directory-application.cs calls itself read-only but now also declares IProfileNameBackfill, which writes. PrincipalDetailPage.razor:417 shows 'No profile.' only when a caller with admin.profiles.read gets a null profile, which GetPrincipal no longer returns. Trigger (produced): anyone reading these regions. Impact: Design regions are intent evidence in this repo, so they now mislead. Fix: update the regions and remove the 'No profile.' branch. Recurrence: none proposed; this is judgment.

### M9 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/profile/profile-preference-defaults-application.cs:29

Opportunity: two word-list entries work against the requirement that no words are about people. 'Silver Fox' is common slang for an attractive older man. 'Robin' is a personal name, and after Amber, Jade, Olive or Violet it reads as a full human name, for example 'Olive Robin 4821'. Trigger (produced): the generator can assign any of the 256 pairs to an account. Impact: support or an administrator can take a generated name for a real person's name, and one pair is a remark about a person. Generated names are stored in rows and list order is part of the format, so changing the lists later leaves stored names that clearing or merging would no longer reproduce. Fix: replace Fox and Robin before release with neutral animals that are easy to spell, and update the pinned examples. Recurrence: the pinned examples in get-profile-tests.cs already flag any list change.

## Evidence

- evidence/profile-page.png

## Reviewer summary

Round 1 review of task 715 at 0892daf6. The core design holds up:
- Names come from a SHA-256 hash of the id, so they are stable.
- A stored name source (Legacy, Generated, Registered, Chosen) replaces the comparison with "Member" in merge.
- A startup backfill waits for all migrations, then fills old and missing rows. Conflict guards protect rows edited meanwhile.
- The admin list and account page show, search and sort by the resolved name.
- Clearing the field brings the generated name back.

The implementer restatement matches the task, so I recorded no misread.

Nine findings are open: three bugs, five suggestions and one nit.
- M1: the Microsoft 365, agent-nickname, avatar-upload and directory-sync name paths have no test for the new behaviour. The recorded runs leave out the directory-sync, agent-registration and avatar-upload suites, although that code changed.
- M2: the backfill marks a directory name as personally chosen when that account was merged after its last sync. Later Microsoft 365 renames then stop reaching it.
- M3: the directory sync preview says "Personal name kept" for a name that came from Microsoft 365, not from the person.
- M4 to M9: a fallback name repeated in two handlers but missing in others, optional store dependencies, search methods nothing calls any more, a raw hint element, two word-list entries, and stale comments with an unreachable "No profile" branch.

I opened the profile screenshot. The page reads well as a product page; its only issue is the hint styling in M7. This was a read of the diff, its call sites and the recorded results. I ran no build, test or audit. CI has not been checked.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9
