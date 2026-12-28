# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 169b7b3cba98dfbd51d1ff5cbdbe56f92a2c9602..b55e270d1423359da1d4e76593d0b3923605de13
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 3 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/identity-host/account-lock-circuit-handler-server.cs:19

Opportunity. The guard that ends an already open Interactive Server page has no automated test. Trigger (produced): any later change to AccountLockCircuitHandler, to its registration inside PreferHostedIdentitySessionState, or to how the circuit reads HttpContext. Impact: a locked person could keep using an open page while every suite stays green. The task names this case explicitly, the only proof is one manual browser run, and work.md records that the first pass already had a dispatcher defect here. Fix: add a test in web-server-integration-tests, which already has InternalsVisibleTo from web-server. Build the handler with a fake IHttpContextAccessor and a recording NavigationManager. Assert that an active account reaches next, that a locked account does not reach next and navigates to /Login with forceLoad, that it reaches next again after unlock, and that an anonymous circuit passes through. Also assert that the host registers the handler as a CircuitHandler. Recurrence: that test.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/admin/principals/set-account-lock/set-account-lock-contracts.cs:18

Opportunity. No automated test calls PUT api/admin/principals/{PrincipalId}/lock over HTTP, and the delegated-caller branches of the handler are untested. The permission test calls the handler directly with a fake permission set, and the integration tests lock through AccountLockService.SetFromSyncAsync, so the route, the endpoint policy, the required isLocked validation and the recorded human actor are proven only by a manual run. The 'Agent X for Y' actor text and the refusal when an agent targets itself or its human are not exercised for this command. Trigger (produced): a changed policy, route or actor expression. Impact: the API access rule or the audit record could break unnoticed. Fix: add cases beside principals-authorization-list-set-roles-tests.cs for anonymous 401, Member 403, principals-read-only 403, administrator 200 with the right actor in GetPrincipal history, missing isLocked 400, and sole administrator 409. Add SetAccountLock to the delegated cases in delegated-rights-guard-tests.cs: refused on the agent itself and on its human, allowed on another account with both ids recorded. Recurrence: those tests.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/admin/principals/account-lock-entry-domain.cs:8

Opportunity. AccountLockEntry.Actor is a formatted English string ('Principal <guid>', 'Agent <guid> for <guid>', 'Sync <name>') that is stored in the database and returned by the API. Trigger (produced): every lock change. Impact: the audit record mixes three kinds of actor in one text column, so the page cannot link to the administrator who acted or show a name. In the screenshot an administrator sees only 'Principal 01a2baaa-9eb8-...'. An API client would have to parse the sentence. Changing it after the migration ships means converting stored text. Fix: store typed facts, for example a nullable ActorPrincipalId, a nullable SubjectPrincipalId for a delegated agent, and a nullable SyncName, with factory methods so that exactly one kind of actor is set. Return the same fields in LockChangeDto and build the sentence on the page, linking an account actor to /Admin/Principals/{id}. If a display name is added, show it only when the caller holds admin.profiles.read, as the profile card does. Regenerate the unreleased AddAccountLocks migration. Recurrence: the typed shape prevents free-text actors.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:378

Violation of the rendered-dates rule, plus list presentation, seen in principal-detail-page.png. ChangedAt is formatted with zzz without UtcDateTime or ToLocalTime. The tw-blazor 'Rendered dates' section requires UtcDateTime with yyyy-MM-dd'T'HH:mm:ss'Z' for a UTC instant, and the other admin pages do that. The history is also a numbered list ordered newest first, so the latest change is number 1 and every number shifts with each new entry. It has no label and sits directly under the Confirm and Cancel buttons, so it reads as part of the confirmation. Trigger (produced): any account with lock history. Impact: inconsistent timestamps and a list that is easy to misread. Fix: use the UTC form, change the ol to a ul, and add a short 'Lock history' heading above it. Recurrence: TWA0036 accepts the current format, so the skill rule covers this. No new check is needed for one site.

### M5 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/features/identity/identity-problems-application.cs:96

Violation. The task asks for one word and a recorded choice. The refusal title is now 'Account locked', but its detail still says 'This account is currently restricted.' Someone who is locked out therefore sees two words for one state. The choice of 'lock' in the product over the identity library's 'quarantine' is recorded only in the task's work.md, while the code maps IsQuarantined to IsLocked with no explanation, and glossary.md asks for an entry when one meaning has two terms. Trigger (produced): any sign-in or token request for a locked account, and any reader of the handlers. Fix: change the detail to something like 'This account is locked. Contact an administrator.', state the mapping in the Design region of account-lock-service-application.cs, and add a 'locked account' row to glossary.md saying it is the library's IsQuarantined. Recurrence: the glossary row and the Design region.

### M6 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/features/admin/principals/set-account-lock/set-account-lock-contracts.cs:23

Opportunity. SetAccountLock.Command is an ICommand, but it sets a desired state, and the service's Design region says that repeating a state changes nothing and adds no history. tw-web-api-contracts (neutral-operations.md) assigns IIdempotentCommand to a write whose retry leaves the same state, and SetPrincipalAgentScopes beside it already uses that. Trigger (produced): any CLI or MCP projection of this contract. Impact: the operation is not advertised as safe to retry although it is. Fix: implement IIdempotentCommand<OneOf<Response, SharedProblemDetails>> and give the reason in a short Design region. Recurrence: none needed, because the choice of kind is a judgment the skill covers.

## Evidence

- principal-detail-page.png

## Reviewer summary

The lock and unlock feature works as the task describes, and I found no bugs. I'm asking for a fix pass on six smaller items: three suggestions and three nits.

I reviewed the branch at b55e270d1 against the task and the implementer's restatement. The restatement matches the task, so there is no misread to record.

**What holds up:**
- **Last administrator:** a lock checks for the last administrator under the same database lock that role assignments and role edits use. A PostgreSQL test shows that two simultaneous locks leave one administrator.
- **History:** the account flag and its history entry are saved in one transaction.
- **Ways in:** the session cookie, passkey, Microsoft 365, agent token and delegated agent paths all refuse a locked account and work again after unlock.
- **Merged accounts:** they cannot be locked or unlocked.

**What to fix:**
- **M1:** the check that ends an already open Interactive Server page has no automated test. The implementer's first browser pass already found a defect there.
- **M2:** the new endpoint has no HTTP test, and nothing tests a lock request from an agent acting for someone.
- **M3:** the history stores who acted as a line of English text, so the page can only show a raw id. This is cheapest to change before the migration ships.
- **M4 to M6 (nits):** history list layout and time format, leftover "restricted" wording plus a missing glossary entry, and the command not being marked as safe to retry.

**Page check:** I opened the one screenshot. The Account access card is well placed and its confirmation is clear. The history list is the weak part. The screenshot does not show a locked account.

**Checks:** I ran no build, tests, audit or hooks. The recorded results cover a clean build, the affected suites, template smoke with and without PostgreSQL, and an audit with no failures. After the merge from master, only the build, two test files and the audit were run again, so CI still needs to confirm the rest.

The implementer left out the optional reason for a lock and recorded that choice. I read the task as allowing a reason, not requiring one. If CrunchIt's directory sync needs it, add it before the migration ships.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6
