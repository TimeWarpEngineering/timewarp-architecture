## Session

2026-12-30 · Task 715 implementation.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T10:26:07Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6ee730e5-d06a-44cf-8cec-543ecf6c541e, max-turns 200, artifacts verdict.json — 2026-12-30T10:30:29Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T10:44:23Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T10:53:22Z

## Goal (implementer restatement)

Give every new account a generated name instead of Member

Give each account a readable name made from its principal id, in the way the
avatar already is. It holds no personal data, the customer can read it to us,
and they can change it in their profile whenever they like.

Steven, 2026-12-28: "I think we should generate a member name … so that
everything doesn't say member."

### Propagation

required

### What exists today (master, 2026-12-28)

- `ProfilePreferenceDefaults.DisplayName` is the constant "Member". The first `GetProfile` creates the profile with it.
- The avatar comes from the principal id (`MultiavatarGenerator.Generate(principalId)` in `get-profile-handler-application.cs`). Nothing in the TimeWarp repos makes a name from an id.
- An account whose profile was never opened has no profile row, and the admin list shows "—" for it.
- An account created with Microsoft 365 stores the person's name on `Principal.DisplayName`, but its profile still starts as "Member".
- Merging two accounts decides whether a name was chosen by comparing it with the text "Member" (`profile-merge-step-application.cs`).

### Decisions

- **Order of names:** the name the person chose, then the name Microsoft 365 gave, then the generated name.
- **Same id, same name**, every time and on every machine, like the avatar.
- **Shape:** two plain words and a short number, for example "Amber Falcon 4821". Easy to say on the phone and to spell. The number makes two equal names unlikely, not impossible, so the id stays the only real key.
- **No personal data,** and the id cannot be worked out from the name.
- **It is an ordinary display name** once given: editable, with the same length limit. Clearing it in the profile brings the generated one back.

### Requirements

- An administrator can search and sort by the generated name. That is the point of it, so it must work for the stored data and not only on screen.
- Accounts that already exist and still say "Member", and accounts with no profile yet, get their generated name too. A name someone chose is never changed, not even if they chose "Member". If the stored data cannot tell those apart, treat "Member" as not chosen and say so in the results.
- Account merge keeps a chosen name over a generated one, without comparing with a fixed text.
- The word lists are short, neutral and reviewed: no words that are rude, or become rude in a pair, and none about people, religion, nationality or politics. Words that are hard to tell apart when spoken are left out.
- The person sees the name in their profile, with a line that says they can change it and can give it to support.
- Agent accounts: check what they show today, and keep the name they registered with if they have one.

### Open question

Where the generator lives: in this repo, or beside the avatar generator in
timewarp-multiavatar so that other apps can use it. Default if nobody decides:
here, in the profile feature, with no new package.

### Checklist

- Generator with fixed examples in the tests, so that a change of the word lists is noticed
- New accounts get the right name for passkey and Microsoft 365
- Existing "Member" accounts and accounts with no profile
- Admin list and account page show, search and sort by it
- Merge no longer compares with "Member"
- Profile page text
- Documentation that names the "Member" default

### Resume note

2026-12-30

```text
Launch note, 2026-12-30. Steven asked for this now, so it is no longer backlog work.

- The open question is settled by its default: the generator lives in this repository, in the profile feature, with no new package.
- An account that was merged into another one stays in the admin list as a record, often with no profile, and shows "—" today. It gets its generated name in the list too, beside "Merged into …". Merging never copies a generated name over the name of the account that stays.
- Merged since the card was written: 674 (several Microsoft 365 accounts for one person), 719 (Directory sync as an app page), 720 (card rule for page sections, in the `tw-blazor` skill), 721 (organization labels). Directory sync also shows and creates people: a person it creates has the name from Microsoft 365, not a generated one.
- An app built from this template takes this change right after it merges, with accounts that already exist. Existing accounts must get their names without a manual step.
- Evidence: a `covers` clause may name only UI files this task changed. One other name voids it.
```

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9
- Round 2: Blocked — open M10, M11
- Round 3: Done
## Notes

- Fix pass 3 covers M10 and M11. Document the registered or generated owner name in both feedback contracts and remove the obsolete SearchAsync stub from UnavailableProfiles.

- Fix pass 2 addressed M1 through M9. Required principal stores now supply registered names on first read, avatar upload and merge. The backfill follows directory snapshot ids through successive merges. The preview labels only chosen names as personal.
- Admin and feedback queries share fallback names, including for survivors. Removed the obsolete search API and its CA1862 suppression. Updated the profile hint and admin documentation, and removed the empty-profile messages.
- Replaced Fox and Robin with Zebra and Toucan before release and updated both pinned examples.

- The profile feature hashes the principal's UUID bytes in network order with SHA-256. Fixed examples exercise every position in both 16-word lists. Reviewed the color and animal combinations for neutral, speakable pairs. Names may collide. Only the principal id is a key.
- Agent registration previously kept a nickname on the credential while the admin profile could be absent. New agents retain the nickname on their principal too. For existing agents, the first agent key's current nickname is the available registration evidence.
- Generated applications maintain their own schema migrations. After the normal schema upgrade, the server runs the data backfill at startup before serving requests. Newly registered and newly retired accounts without a profile resolve from stored principal data immediately in the authorized admin query. Reading an admin page leaves storage unchanged.
- The default Aspire ports were already in use. Launched the same AppHost with `aspire run --isolated` and used Playwright CLI against its local HTTPS ingress with a virtual authenticator. The browser context accepted the local development certificate.

## Results

Accounts now get a stable, editable display name from their principal id when no chosen or registered name is available. Administrators can find and sort unopened and merged accounts by name. The profile records where its name came from so merges and Microsoft 365 sync preserve personal choices. Legacy “Member” values cannot be distinguished from the old default and are treated as unchosen. An explicit “Member” saved after upgrade is preserved.

[Profile](evidence/profile-page.png) · [Principals](evidence/principals-page.png) · [Principal detail](evidence/principal-detail-page.png) · [Feedback owner](evidence/feedback-owner-link.png) · [Evidence notes](evidence/readme.md)

### Review disposition

- Disposition: clean after 3 rounds, effort 2, roster general.
- Final counts: 3 bugs, 5 suggestions and 3 nits fixed. None open, none wontfix.
- Records: `review/review-framework.md` and `review/round-3/merged.md`.

### How to validate

- Smoke — Register a passkey, open /Profile, save a personal name, clear it and save again. Search for the restored name under Principals and sort by display name. Check a merged record alongside its surviving account.
- Expect — The original two words and four digits return. The browser check restored “Violet Koala 7597” after saving “Member” and clearing the field. Directory names take precedence over generated names, personal choices take precedence over both, and the retired account keeps its own generated fallback.
- `./bin/dev regenerate-generated` refreshed the profile golden. `./bin/dev db add-migration AddProfileNames` scaffolded the integer name source and snapshot.
- `./bin/dev build` passed with 0 errors and 0 warnings after fixing generated regex and test naming diagnostics.
- `./bin/dev test <files below> --no-build` passed all 11 selections in one serial invocation. The project tests have no standalone JARIBU_MULTI guard and ran through the CLI's project filters.
  - `source/container-apps/web/features/admin/principals/get-principal/get-principal-tests.cs` passed.
  - `source/container-apps/web/features/admin/principals/list-principals/list-principals-tests.cs` passed.
  - `source/container-apps/web/features/profile/get-profile/get-profile-tests.cs` passed.
  - `source/container-apps/web/features/profile/update-profile/update-profile-tests.cs` passed.
  - `tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs` passed.
  - `tests/container-apps/web/web-infrastructure-tests/profile-postgres-persistence-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/profile/get-profile-session-tests.cs` passed.
  - `tests/container-apps/web/web-spa-playwright-tests/checkbox-field-playwright-tests.cs` passed.
  - `tests/container-apps/web/web-spa-playwright-tests/profile-avatar-playwright-tests.cs` passed.
  - `tests/container-apps/web/web-spa-playwright-tests/profile-edit-playwright-tests.cs` passed.
  - `source/container-apps/web/features/feedback/feedback-triage-tests.cs` passed including the shared fixture `feedback-triage-world-tests.cs`, which has no standalone guard.
- `./bin/dev template-smoke` passed for the default generated application, including its dev build and Jaribu tests. The initial packaging run was interrupted by SIGTERM.
- `ganda repo audit --fix` passed 50 checks with no failures. Four warnings covered build settings, gitignore scope, workflow settings and written paths.

#### Round 1 fixes

- Smoke — Launch `Postgres__UseDataVolume=false aspire run --isolated`, register the first passkey, check /Profile and the two Principals views, file feedback and open /Admin/Feedback.
- Expect — Playwright CLI showed “Lemon Panda 7405” in all four views and the support hint below the field. The feedback link pointed to the same principal.
- `./bin/dev build` passed with zero errors and warnings after a spacing fix and extraction of the Graph test fixture to stay within the file length limit.
- `./bin/dev test <files below> --no-build` ran the selections serially. The four project files have no standalone guard and ran by project filter. The feedback suites include the shared fixture `feedback-triage-world-tests.cs`, which has no standalone guard.
  - `source/container-apps/web/features/admin/principals/get-principal/get-principal-tests.cs` passed.
  - `source/container-apps/web/features/feedback/feedback-owner-name-tests.cs` passed.
  - `source/container-apps/web/features/profile/get-profile/get-profile-tests.cs` passed.
  - `source/container-apps/web/features/profile/profile-avatar-tests.cs` passed on an individual rerun with the same command after correcting IDE0007.
  - `tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs` passed.
  - `tests/container-apps/web/web-infrastructure-tests/profile-postgres-persistence-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-registration-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs` passed.
  - `source/container-apps/web/features/admin/principals/list-principals/list-principals-tests.cs` passed.
  - `source/container-apps/web/features/feedback/feedback-triage-tests.cs` passed.
- `ganda repo audit --fix` passed 50 checks with zero failures. Four warnings concerned build settings, gitignore scope, workflow settings and written paths.

#### Round 2 fixes

- Smoke — Run the feedback owner and directory sync selections together.
- Expect — Authorized readers see a registered or generated name for an owner without a profile. Directory sync still handles unavailable profile storage.
- `./bin/dev build` passed with zero errors and warnings.
- `./bin/dev test <files below> --no-build` passed both selections serially.
  - `source/container-apps/web/features/feedback/feedback-owner-name-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs` passed through the project filter. It has no standalone JARIBU_MULTI guard.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings covering build settings, gitignore scope, workflow settings and written paths.
