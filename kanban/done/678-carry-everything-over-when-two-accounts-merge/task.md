# Carry everything over when two accounts merge

## Description

A person can prove that a second account is also theirs and merge it into the one they are using. Today only the sign-in credentials, the trust tier and a blank display name move. Roles, credits, feedback, agent links and the profile stay on the retired account, where nobody can reach them. If the retired account was the only administrator, the site has no administrator left.

After this task the surviving account gets everything both accounts had. The merge happens completely or not at all.

In this spec, A is the account that is retired and B is the account that survives.

Findings: RR-identity-01 (candidate T13) and RR-identity-07, from the repository review in task 663.

## Propagation

required

## Decided by Steven, 2026-12-25

- B gets the union of both accounts' roles. A missing role is never a reason to refuse the merge.
- History is not rewritten. Records of what A did keep naming A.
- What A owned moves to B, and the history says so.
- The merge is all or nothing. A notification that can be missed is not good enough for this.
- Only people's accounts can be merged. A merge that involves an agent account is refused, whichever side it is on. The code allows any mix today.
- A's personal chat key moves to B when B has none. Otherwise it is deleted. This replaces task 399's choice to always delete it.
- After a merge, an agent's grants stay limited to what they gave just before it. The person can widen them later.
- Accounts merged before this task are counted first. Whether to repair them is decided from that count, as separate work.

The rest is the proposed design. Steven has not reviewed its details.

## Evidence

The cited code was read on master at `5faa57ff5` (2026-12-25). The problems were not reproduced.

- `source/container-apps/web/features/identity/ef-principal-store-infrastructure.cs:280` and `source/libraries/timewarp-identity/persistence/in-memory-principal-store.cs:253` implement `MergePrincipalAsync`. The Postgres one also deletes A's personal chat key.
- The only product callers are `complete-add-existing-passkey-handler-application.cs:137` and `entra-account-linker-application.cs:166`, both under `source/container-apps/web/features/identity/`. Only the first writes a log line.
- Product code reads `MergedIntoPrincipalId` only to refuse a retired account. Nothing follows it to B.
- A keeps its Administrator row, so `TryClaimFirstAdministratorAsync` answers false for everyone. The last-administrator check in `set-principal-roles-handler-application.cs:102` lists every account, retired ones included, so it can count A as the remaining administrator.
- Neither caller checks the kind of either account. An agent with the `credential:manage` scope can add a passkey, so an agent can be A or B through the API.

## Proposed design

### One operation

- One merge operation in the web host is the only way to merge. Both callers use it.
- It runs one database transaction inside `CreateExecutionStrategy().ExecuteAsync`, as `EfPrincipalRoleStore.TryClaimFirstAdministratorAsync` does. It clears the change tracker before each repeat.
- It locks both `principals` rows with `FOR UPDATE`, in id order, then checks again that A is active and not merged, that B is active, and that both belong to people. A refusal for an agent account says so, and nothing changes.
- Each feature that owns account data registers a merge step, an explicit interface in platform code (TWA0009). The operation calls every step in the transaction. If one fails, nothing changes.
- `MergePrincipalAsync` keeps only identity's own data. The chat key deletion moves out of it into the agent-chat step.
- The merge id is created before the first attempt. If the reply to a commit is lost, the repeat finds its own merge record and reports success.

### The merge record

Add a table with the merge id, A, B, the time, and the id of the credential that proved A. It is written in the same transaction and never changed.

### Every table has a declared rule

- A test reads the EF model and fails when a table has no declaration. A declaration says "no account data", or gives a rule for each column that refers to an account: "moves" or "history, stays".
- Checking only columns of type `PrincipalId` is not enough. `profiles.Id` and `profile_avatars.ProfileId` are account ids under another type. `protected_secrets.Name` and `Purpose` contain one as text.
- The test also fails when a "moves" rule has no step that covers it.

### Writes that are in flight

RR-identity-07 is one case of a wider problem: a request that passed sign-in as A can write after the merge commits, and the row is stranded. The finding was judged real in `rr-identity-07.md` but not reproduced.

- One shared guard protects every write to a "moves" column. In the write's own transaction it takes a share lock on the account row that conflicts with the merge's lock, and then checks whether the account was merged.
- The foreign key's own lock is not enough, because it does not look at `MergedIntoPrincipalId`.
- An added credential, role, link, profile or feedback row is refused with a clear problem. A credit is never refused, because the money was already taken. It goes to B, and so does the trust promotion that follows it.
- Do not raise the account's version on every credential add. The Design regions reject that.

### Notification

No server code needs an "accounts merged" notification today, so do not add one yet. The browser already refreshes from the response. When something needs one, publish it after the commit, and only for work that may be missed.

Nothing outside the database has to change with a merge, so no outbox is needed:

- Session cookies and agent tokens of A are refused because A is inactive. A linked agent asks for a new token.
- Attachment storage keys start with A's id, but the key is only a path. Leave it.
- Challenges, chat limits and drafts in the browser are short-lived.
- The configured `BootstrapAdministratorPrincipalIds` is covered under Roles.

If a later feature must change something outside the database, it needs an outbox.

## What moves and what stays

| Data | Rule |
|---|---|
| `identity.credentials`, active | Moves, as today. |
| `identity.credentials`, revoked | History, stays. The handle stays reserved. |
| `identity.principals` trust tier and display name | Highest tier. B's name, or A's when B's is blank. As today. |
| `identity.principals.MergedIntoPrincipalId` | History, stays. Older links to A are not rewritten. |
| `identity.principal_roles` | Moves. Union on B, and A's rows are removed. |
| `identity.principal_agent_scopes` | Belongs to agents, which cannot be merged. Never moves. |
| `payments.credit_balances` | Moves as a ledger transfer. |
| `payments.credit_receipts`, `credit_debits` | History, stays. The transfer adds one row to each. |
| `payments.consumed_payment_references` | No account data today. Task 684 may add some. |
| `feedback.feedback_items.OwnerPrincipalId` | Moves. |
| `feedback.feedback_items.FiledByAgentPrincipalId` | History, stays. |
| `feedback.feedback_activity` author and acting agent | History, stays. |
| `feedback.feedback_attachments.OwnerPrincipalId` | Moves, linked and unlinked. |
| `feedback.feedback_attachments.StorageKey`, `feedback_attachment_bytes` | Stays. It is a path. |
| `agent_links.agent_links.HumanPrincipalId`, pending or approved | Moves. See Agent links. |
| `agent_links.agent_links`, denied or revoked | History, stays. |
| `agent_links.agent_links.AgentPrincipalId` | Belongs to agents, which cannot be merged. Never moves. |
| `profiles.profiles`, `profile_avatars` | Moves into B's gaps. See Profile. |
| `secrets.protected_secrets`, personal chat key | Moves when B has none, otherwise deleted. See Personal chat key. |
| `secrets.protected_secrets.SetByPrincipalId` | History, stays. |
| `identity.roles`, `role_permissions`, `role_agent_scopes`, `site_settings`, `data_protection.keys` | No account data. |
| The new merge record | History, stays. |

### Roles

- A person with no stored roles is a Member by default, and that default disappears once any role is stored. If either account has no stored roles, store Member on B with the others. Otherwise B could gain a role and lose Member.
- If A is listed in `BootstrapAdministratorPrincipalIds`, treat the listed id as B when roles are resolved. Do not store it as a role, so removing it from configuration still works. Use the same rule in `EffectiveRolesResolver` and `AdminLockoutGuards`.
- The last-administrator check ignores merged accounts.

### Credits

- Under the locks, take A's whole balance, set it to zero and add it to B.
- Write one `credit_debits` row for A and one `credit_receipts` row for B. Both keys name the merge id. No table changes are needed, each account's rows still add up to its balance, and a repeat cannot apply twice.
- Write nothing when A's balance is zero.
- Today only agents are credited, because the metered route and checkout both use the agent's own id. The step is needed for any account that has a balance.

### Feedback

- `feedback-item-domain.cs:300` refuses to save an item when a filer reply was not written by the current owner. Moving an item with a reply from A would break every later save. `AddFilerReply` already checks the writer, so remove the check at save time.
- Moving an item does not change `LastActivityAt`.
- Without a database, feedback storage is unavailable and there is nothing to move.

### Agent links

- When only one account has an open link to an agent, B ends up with that link.
- When both do, an approved link beats a pending one. When both are approved or both are pending, B's link stays. The other is closed: revoked if approved, denied if pending. Close it before moving, because of the unique index on open links.
- Grants are never added together.
- A grant of "all permissions" follows the person's current permissions, so either account's agents would silently gain the other account's permissions. A selected permission that the person did not hold before would also start to work. At the merge, reduce each open grant to the permissions it really gave just before.

### Profile

- B's values stay. A fills only B's gaps: no email, no avatar, or the default display name "Member".
- Language, region, theme and notifications always have a value, so B's stay.
- If B has no profile, it gets A's.
- A's profile and avatar are then removed, so one person does not appear twice in a search. Values of A that B did not need are lost.

### Personal chat key

- The key is encrypted for A's id, so moving it means decrypting it and encrypting it again for B. The key never appears in a log or an error.
- A key that cannot be decrypted is deleted and does not stop the merge.

## Showing who did something

- Add one lookup that follows `MergedIntoPrincipalId` to the surviving account, through A to B to C, in one query for a list of ids. Credits and the configured administrators need it here.
- Task 693 uses the lookup to show the surviving account in the admin pages. Do not change those pages here.
- Future auditing records the account id at the time and resolves it the same way. Write this rule in the lookup's Design region.

## In-memory stores

They have separate locks and no shared transaction. The operation holds one merge lock, checks everything before the first change, and retires A last. If a step fails half way, earlier steps are not undone. State this in the Design region. These stores are for development and tests.

## Checklist

- [x] Add the operation, the step interface and the merge record. Add the migration with `dev db add-migration`. Do not edit `Initial`.
- [x] Move both callers to it, and correct the text about merging in the Design regions, `overview.md` and `auth.md`.
- [x] Add a step for each "moves" row in the table above.
- [x] Add the table test. Show that it fails for an undeclared table and for a "moves" rule without a step.
- [x] Test on Postgres that a failure in each step, one at a time, leaves both accounts unchanged.
- [x] Test roles through both callers: A is the only administrator, B becomes administrator, A holds no roles, and removing B's role is refused as the last administrator. Cover the Member default and a configured administrator.
- [x] Test credits on Postgres: a credit and a debit at the same time as the merge, a credit that arrives after it, and a repeat after a lost commit reply. No credit is lost or doubled.
- [x] Test RR-identity-07 on both account stores: an add after the merge is refused, and an add that overlaps the merge does not stay on A. First show that it fails without the guard.
- [x] Test two merges at once, A into B and B into A. One succeeds and nothing deadlocks.
- [x] Test a feedback item with a filer reply from A: B can open it and reply, and A's reply still names A.
- [x] Test every combination of open agent links, and that no agent gains a permission.
- [x] Test the lookup through two merges.
- [x] Test through both callers that a merge is refused when either account is an agent, and that nothing changes.
- [x] Test the chat key on Postgres: moved and readable by B, deleted when B has one, and unreadable.
- [x] Write a read-only query that counts accounts merged before this task, and how many of them still have roles, a credit balance, feedback, open links or a profile. Put the query and the counts in the results, with no ids or personal data. Name each database that was counted and any that was not. Repair nothing.
- [x] `dev build` has 0 warnings and 0 errors, the affected suites pass, `dev template-smoke` passes, and `ganda repo audit` passes.

## Notes

- **Task 674** changes the same link and merge code. Until it lands, linking a Microsoft 365 account still refuses a merge when B already has one, and a passkey merge can leave B with two (RR-identity-02). Leave both to 674. Candidate T14 proposed another refusal and does not fit Steven's decision.
- **Task 684** finishes a credit only for the account the payment was recorded for. After a merge that must include B. Any account column it adds needs a rule here: history, stays. Whichever task lands second does this.
- **Task 687** adds a shared way to recognise a save that already succeeded. The merge record does the same for a merge. If 687 lands first, use its helper where it fits. 687 also changes the stores that get the write guard.
- `timewarp-identity` and `timewarp-402` are shipped packages. Keep merge steps and tables in the web host.
- This does not close every way to lose the last administrator. RR-authz-01 describes others and is not verified.
- Undoing a merge is out of scope.

Read first, under `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/`: `rr-identity-01.md` and `rr-identity-07.md`.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
- Rewritten after Steven rejected the first design: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
