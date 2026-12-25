# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3f03f6a2a26a6d3a91a05e68ee280d7d2c5806ac..ef19d0b6d350dffa2b7fdf7133cab8ba816394e4
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 4 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/admin/principals/effective-roles-resolver-application.cs:45

Violation. The task asks for a successor lookup that runs in one query for a list of ids. The resolver instead calls ListPrincipalsAsync, which loads and snapshots every principal row, on every GetEffectiveRoleIdsAsync call. Trigger (produced): Authentication:BootstrapAdministratorPrincipalIds holds any id, which is the documented break-glass setting. The claims transformation and the permission evaluator both call the resolver on human requests, so a request can read the whole table more than once. ListPrincipals and the last-administrator check in SetPrincipalRoles call it once per account, which makes them quadratic. Impact: authorization cost grows with the number of accounts, where it used to be a set lookup in memory. Fix: add a host port for the successor lookup that takes a list of ids and returns the survivors. Use one recursive query on Postgres and the dictionary walk in memory. Use it in the resolver, and resolve the configured ids once per scope. Recurrence: a resolver test whose principal store fails if ListPrincipalsAsync is called.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/feedback/ef-feedback-store-infrastructure.cs:179

Violation. UpdateAsync now runs inside the guard's retrying transaction, but its body cannot be replayed. PostgresRetryPolicy's Design requires a replayable body. AggregateDbContext.SaveChangesAsync writes Version + 1 onto the caller's detached FeedbackItem. If SaveChanges or the commit then fails with a transient error, the guard clears the tracker and runs the body again. Attach takes the already increased version as the original value, the UPDATE matches no row, and the method returns false. Trigger (produced): a connection drop, failover or deadlock during the save. Impact: the reply, note, status or severity change is not saved, and the user is told that the item changed. Before this change EF retried the single SaveChanges with its tracked original values and it succeeded. Fix: capture feedbackItem.Version before entering the guard and set the Version property's OriginalValue to it after each Attach. Recurrence: a Postgres test with an interceptor that fails the first save with a transient error and expects UpdateAsync to return true.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/program.cs:327

Violation. The task requires a late write to be refused with a clear problem, and two refusals are misleading. (1) The middleware turns every MergedAccountException into 'Sign in again to continue with the surviving account.' The guard checks the account that owns the row, which is often not the caller. Trigger (produced): an administrator opens a retired account in the admin pages and saves its roles, or staff reply to feedback whose owner was merged a moment earlier. The administrator is told to sign in again, which does not help. (2) add-passkey-handler-application.cs:135 and add-agent-key-handler-application.cs:93 return AccountNotMergeable when a credential add loses the race with a merge. The user sees 'Account cannot be merged. Only active human accounts can merge', although they asked to add a credential. The Microsoft 365 add path in EntraAccountLinker was not changed for this case. Fix: add one IdentityProblems entry for a write to a merged account, with wording that is true for any caller, such as 'This account was merged into another account. Use the surviving account.' Use it in the middleware and in all three credential add paths. Recurrence: an HTTP test that saves roles on a retired account and checks the status and text.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs:141

Violation. The table test does not enforce a rule for each column that refers to an account. Covered only looks at columns whose name ends in 'PrincipalId'. The task says that checking columns of type PrincipalId is already not enough, and this checks less than that. Trigger (produced by any later feature): a PrincipalId property named ApprovedBy or OwnerId on an already declared table, or a new ProfileId column, passes without a rule. The declared columns are never compared with the model either, so the entries for profiles.Id, profile_avatars.ProfileId, protected_secrets.Name and Purpose, and StorageKey can go stale without a failure. Impact: a later column can strand data on a retired account while the test stays green. Fix: select columns by the mapped CLR type (PrincipalId, nullable PrincipalId, ProfileId) through the column's property mappings, and require a declaration for each. Also require every declared column to exist in its table. Recurrence: add negative cases for an undeclared PrincipalId column with another name and for a declared column that does not exist.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs:112

Opportunity. Several merge rules have no test that would catch a regression. (1) Agent grants: the first test only asserts that GrantsAllPermissions is false, and the collision test grants one permission nobody holds and expects no grant. A step that cleared every grant would pass both. Assert the exact permission ids kept for a grant of all permissions and for a mix of held and unheld ones, on links of A and of B, after a merge that gives B a new role. (2) Profile: only 'B has no profile' is tested. Add cases where B keeps its own values, where B's default name, missing email and missing avatar are filled from A, and where A's avatar row is removed. (3) The write guard is tested for credentials and credits only. Add one refused late write each for a role, link, profile, avatar, feedback item, attachment and chat key. (4) Nothing tests the 409 mapping in program.cs.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/identity/in-memory-identity-stores-module-infrastructure.cs:49

Opportunity. AgentLinkMergeStep must run before RoleMergeStep, because it freezes each grant using the roles held before the merge. Only the order of the DI registrations and a Design comment ensure that. Trigger: someone reorders or sorts the registrations. Impact: links on B are frozen against the combined roles, so agents silently gain permissions, and links on A are frozen after A's roles were removed. No test would fail, because the Postgres tests build their own step array. Fix: make the order explicit, for example with a phase on IAccountMergeStep that AccountMerger sorts by, or let AccountMerger compute the pre-merge permissions and pass them in MergeRequest. Recurrence: resolve the registered steps from the service collection in Tables_and_steps_are_complete and assert the order, and use the registered steps in the merge test.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/ef-merge-boundary-infrastructure.cs:25

Opportunity. RecordDelegatedUseAsync updates an agent link's version without taking the account guard. Trigger (produced): a linked agent makes a delegated request while its human merges, and the stamp commits between the merge step's read of the link and its save. The step then throws DbUpdateConcurrencyException. Neither caller catches it, since both catch only InvalidOperationException and ConcurrencyConflictException. Impact: the merge rolls back correctly, but the user gets an unhandled 500 after a used-up challenge instead of the existing 'too much contention' answer. Fix: translate DbUpdateConcurrencyException to ConcurrencyConflictException in EfMergeBoundary.RunAsync, as EfPrincipalStore already does for its own rows. Recurrence: a boundary test with a step that throws DbUpdateConcurrencyException.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: source/libraries/timewarp-402/funding/settlement-funding-service.cs:66

Opportunity. SettlementFundingService checks 'CreditLedger is InMemoryCreditLedger' to decide whether to follow the merge. That puts knowledge of one implementation in a shipped library, and any other ICreditLedger silently credits the retired account. The merge chain is also followed in three separate ways: FindSurvivorAsync here, the load of all merged principals in ef-credit-ledger-infrastructure.cs:76, and PrincipalSuccessors.Resolve. Fix: always resolve the survivor before crediting and delete the type check. The Postgres guard still covers the race after that read. Use the lookup from M1 in the EF ledger in place of loading every merged row.

### M9 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/ef-protected-secret-store-infrastructure.cs:62

Opportunity. Two facts are copied as literals. SetAsync finds the owner of a chat key with the numbers 54, 5 and 36, which repeat the format in UserChatTargetNames.NameFor. If that format changes, the code falls through to the unguarded write with no error, so a late chat key write can be stranded on A. Put a TryGetOwner method beside NameFor and test the round trip. In profile-merge-step-application.cs:33 the literal "Member" repeats ProfilePreferenceDefaults.DisplayName. Use the constant.

### M10 — Severity: nit — Status: open

- Axis: general
- Location: source/libraries/timewarp-identity/persistence/i-principal-store.cs:58

Violation of the checklist item that corrects merge text in the Design regions. The IPrincipalStore Design still lists only missing ids, a merged source, an inactive target and equal ids as merge refusals. The store now also refuses agent and service accounts and an inactive source, and AddCredentialAsync refuses a merged account. in-memory-principal-store.cs:50 omits the same rules. In effective-roles-resolver-application.cs:11 the edit left a broken sentence: 'wrap the same way, and when kind decides the Member default'. Fix: state the new refusals in both store Design regions and repair the resolver sentence.

## Reviewer summary

Round 1 review of task 678 at ef19d0b6d. The core merge is sound. One operation serves both callers. It locks both accounts in id order, rechecks the proof under lock, and commits the steps, the retirement and the merge record together. Agents are refused on either side. Credits follow the surviving account, and a replayed merge id is recognised.

Ten findings are open, so this needs a fix pass: 4 bugs, 4 suggestions and 2 nits.

Bugs:
- With a configured bootstrap administrator, every role lookup reads the whole accounts table.
- A feedback save that is retried after a dropped connection now reports a false conflict, because the retry reuses an already increased version.
- Some refusals say the wrong thing. An administrator editing a retired account is told to sign in again, and a refused credential add is described as a refused merge.
- The table-rule test matches column names ending in PrincipalId, so it does not enforce a rule for every account column as the task asks.

The suggestions cover missing tests, unenforced step order, an unhandled concurrency error, and duplicated successor lookups. The nits cover copied constants and outdated Design text.

I reviewed by reading the diff, the code it reaches and the recorded results. I ran no build, tests, audit or targeted command. The recorded gates cover the change: build, seven test files, default template smoke and audit. The postgres-off template variant was not smoked. From the exclusion list I found no new file that would break it. The implementer's restatement matches the task, so I recorded no misread. I changed no files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9, M10
