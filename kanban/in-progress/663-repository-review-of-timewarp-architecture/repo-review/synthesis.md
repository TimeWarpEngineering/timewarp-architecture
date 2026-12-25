# Synthesis

- Written by: claude-opus-5-6 / 21106e6e-b757-42ab-90f6-0e2bae3d23af, 2026-12-24
- Snapshot: 030c91b60 as re-recorded by drift 1. The source checkout was clean at `HEAD` bc91c56f2, and line numbers are from there.
- Input: all 12 boundary files, `architecture.md`, `coverage.md`, and `disposition-drift-1.md`
- Independence: this session raised none of the boundary findings, but it runs the same model that raised all of them. Agreement
  between boundary files is therefore not independent confirmation. The challenge round supplies that.

`W` means `source/container-apps/web`, and `S` means `W/projects/web-spa`.

## Summary

The 12 boundary reviews raised 143 findings. Four were duplicates and are merged, and nine cross-boundary findings are new, so the index
has 152 rows: 143 open and waiting for a challenge, 4 merged, and 5 already settled in drift pass 1.

The access checks and the package structure held up. No forbidden project reference or cycle was found, permission checks fail closed,
and no way to sign in as someone else was found in the files read. The serious problems are elsewhere:

1. **Payments.** A standard x402 buyer cannot pay the USDC offer (RR-payment-01), and a payment can be taken with nothing given in return
   (RR-payment-02).
2. **Losing the last administrator.** Merging two accounts can strand the administrator role on the retired one, and the check that
   should prevent a lockout counts that retired account (RR-identity-01, RR-authz-01).
3. **Work repeated or reported wrongly after a network fault.** HTTP clients resend failed writes (RR-hosts-01), and database retries
   report saved changes as failed (RR-slices-02, RR-x-02).
4. **Data going where the person did not choose.** Chats can go to the site's provider (RR-authz-02), and a screenshot can show an API
   key (RR-spa-core-03).
5. **Failures nobody is told about.** An expired session drops an action without a message (RR-spa-core-01), and an agent is told that a
   refused action completed (RR-spa-app-06). The shared cause is RR-x-01.
6. **A generated app that does not work as shipped.** `dev db init` fails (RR-template-01), browser gRPC calls fail once deployed to
   Compose or Kubernetes (RR-hosts-02), and the app publishes this template's license as its own (RR-template-02).

Many findings share a small number of causes, so far fewer changes than findings are needed. See **Fix together**.

## Checks run

Read-only. No build, test, audit, or hook was run, and the one permitted targeted command was not used. The source files behind each
merge and each `RR-x` finding were read again here. Where a claim rests on a boundary file instead, the text says so.

## Merged findings

| Merged | Into | Why they are one finding |
|--------|------|--------------------------|
| RR-spa-features-13 | RR-identity-03 | the same check, copied into the SPA, with the same gap |
| RR-authz-05 | RR-identity-06 | the same parsing mistake and the same one-line fix, in two parsers |
| RR-spa-features-06 | RR-spa-app-08 | the same two `NavigateTo` calls; one reviewer found the agent's trigger, the other a person's |
| RR-spa-features-10 | RR-spa-features-02 | both come from how `Section` handles loading |

The four sections below give the combined claim for each surviving ID. A challenger should test this text, not the boundary text.

### RR-identity-03

**Violation, constructed. Two copies of the return-URL check accept a tab, so a prepared link can send a person to another site after
sign-in.**

- Location: `W/platform/identity-host/local-return-url-server.cs:23-41`;
  `S/features/identity/pages/login-page/LoginPage.razor:36-48`
- Trigger (constructed): a sign-in link whose return address is a slash, a tab, and another slash with a host name. Both copies refuse
  only `//` and `/\`. The server copy covers the Microsoft 365 redirect. The SPA copy covers passkey sign-in and account creation.
- Impact: browsers remove the tab, so the address points to another site. The person lands there straight after signing in.
- Fix: one function that also refuses control characters, used by the server and the SPA. The server keeps its extra refused paths.
- Recurrence: a test of that function with one case per way around it.

### RR-identity-06

**Violation, constructed. A repeated JSON member throws in the DPoP proof parser and the MCP endpoint instead of failing cleanly.**

- Location: `source/libraries/timewarp-identity/tokens/dpop-proof.cs:253-289`; `W/platform/agent-discovery/mcp-endpoint-server.cs:115-133`
- Trigger (constructed): a DPoP header with two `typ` members, or an anonymous MCP message with two `id` members. The parse succeeds. The
  first member read then throws `ArgumentException`, outside the `catch` for `JsonException`. The `authz` reviewer confirmed the throw
  with a scratch program.
- Impact: a server error where the code promises a 401 or a 400. No data is exposed.
- Fix: set `AllowDuplicateProperties = false` in both parses. The existing `catch` then applies.
- Recurrence: RR-x-04.

### RR-spa-app-08

**Violation. Two feedback actions navigate by themselves. They pull a person back to Feedback after leaving it, and agents run them as
read-only.** The kind was Opportunity. It is a Violation now because an ordinary click triggers it.

- Location: `S/features/feedback/feedback-state.list-my-feedback.cs:66-69`; `S/features/feedback/feedback-state.open-feedback.cs:73-78`;
  `S/features/application/agent/catalog-agent-approval.cs:24`
- Trigger (produced), either of:
  - A person opens Feedback on a slow connection and clicks another menu entry. When the list arrives, the app jumps back.
  - In "Ask before editing", an agent lists feedback while the person reads another page. The page changes without approval.
- Impact: the person is moved to a page they left or did not ask for. The unsaved-changes prompt still protects dirty forms.
- Fix: take `NavigateTo` out of both handlers. The palette command that needs it can navigate itself.
- Recurrence: a test that runs each allow-listed action and expects the address not to change.

### RR-spa-features-02

**Violation. `Section` removes its content while an action runs. This breaks screenshot paste after the first submit and replaces the
feedback search box while a person types.**

- Location: `S/components/composites/Section.razor:45-51`, `:81-86`; `S/features/feedback/pages/FeedbackListPage.razor:80`, `:426`;
  `S/features/admin/feedback/pages/FeedbackAdminListPage.razor:138`
- Evidence: while loading, `Section` renders a spinner in place of its child content, then creates that content again. The paste listener
  is attached once, to an element that is gone after the first submit. The filter section reloads on every search.
- Trigger (produced): submit feedback and paste an image into the next report, or pause while typing in the review page's search box.
- Impact: the pasted image is ignored without a message. In the search box, focus and some typed keys are lost.
- Fix: keep the content on the page while loading, disabled and with the spinner beside it. Fourteen Razor files pass a loading action,
  so check the ones that should still hide old data.
- Recurrence: one component test that an element inside `Section` survives a loading cycle.

## Cross-boundary findings

### RR-x-01

**Opportunity. A page or an agent that runs an action is not told whether it worked.**

- Location: `S/features/base/api-handler.cs:57-97`; `S/features/base/default-api-handler.cs:37-38`;
  `S/features/application/agent/web-mcp-dispatcher.cs:252-254`; `S/features/application/agent/catalog-agent-functions.cs:277-281`
- Evidence:
  - The generated action method returns a plain `Task`. A refusal from the server is published as a notification and goes nowhere else.
  - `Handle` also returns early without a result in four cases: not signed in (line 59), the person answered No (61), the lock was not
    taken (69), and there was nothing to send (72).
  - Both agent callers report `Completed: true` when the method returns.
  - Pages that need the answer add their own flags. Seven state classes hold 20 members such as `SaveFailed`, `LastReplySucceeded`, and
    `LoadError`. Pages without one get it wrong.
- Trigger (produced): a refused save, a failed load, or an expired session.
- Impact: this is the shared cause of RR-spa-app-06 (the agent is told that a refused action completed), RR-spa-features-03 (forms
  discard what was typed), and RR-spa-features-11 (a failed list looks empty). RR-spa-core-01 needs its own fix, but a result would have
  exposed it.
- Fix: have the handler base record one closed result per call: succeeded, refused with its text, declined, or skipped. The holder must
  belong to the call, not the circuit, which also fixes RR-spa-app-05. Returning the result from the generated method is better and needs
  a change in TimeWarp.State, whose `Execute` returns nothing today (`agent-call-outcome.cs`, Design).
- Recurrence: with a result type, a page that ignores a failure can be found by an analyzer.

### RR-x-02

**Violation. A database retry after a lost reply also reports saved accounts, roles, links, and settings as failed.** RR-slices-02
describes the cause for feedback and profiles. These are the other callers of the same policy.

- Location: `W/platform/postgres/postgres-retry-policy-infrastructure.cs:18-21`;
  `W/features/identity/ef-principal-store-infrastructure.cs:63`, `:176`;
  `W/features/admin/roles/ef-role-store-infrastructure.cs:81`, `:100`;
  `W/features/agent-links/ef-agent-human-link-store-infrastructure.cs:59`, `:117`;
  `W/features/settings/ef-site-settings-store-infrastructure.cs:93`
- Cause: the policy repeats a `SaveChanges` whose reply was lost, although the database had committed it. An insert then finds its own row,
  and an update finds its own new version. The policy's Design says a single `SaveChanges` needs "nothing".
- Trigger (produced): Postgres restarts or fails over between the commit and its reply. The policy exists for those events.
- Impact, read from the handlers:
  - **Passkey registration:** the account and passkey are stored, but the person is told that the passkey is already registered. The
    handler returns before the step that makes the first account an administrator. On a new site, the first person then has no
    administrator role, and the next new account gets it.
  - **New role:** a server error for a role that was created. Trying again creates a second one.
  - **Role or link change:** a server error for a change that was saved.
  - **Link request:** "already linked" for a request that was just stored.
  - **Site settings:** a conflict for settings that were saved. A reload clears it.
- Not verified: no connection was dropped in a test. This is from reading the stores, the handlers, and the policy.
- Fix: solve it once, together with RR-slices-02. A shared save helper checks after a retry whether this call's row or version is already
  stored, and treats that as success. `W/platform/postgres/ef-payment-reference-store-infrastructure.cs` already handles the case.
- Recurrence: a store contract test that fails once after the commit, run for every Postgres store.

### RR-x-03

**Opportunity. Rate limits are a hand-kept list of paths, and several costly routes are not on it.**

- Location: `W/platform/abuse/abuse-rate-limiting-module-server.cs:57-76`, `:113`
- Evidence: the limiter compares the request path with seven fixed strings and leaves every other path unlimited. Five findings are gaps in
  that list:

  | Route | Finding |
  |-------|---------|
  | Checkout create and complete, in three protocol forms | RR-payment-06 |
  | Any listed path in a different letter case | RR-payment-07 |
  | Analytics events | RR-slices-06 |
  | Feedback submit and upload | RR-slices-08 |
  | Chat key check and model list | RR-authz-07 |

  The anonymous `/mcp` endpoint is not listed either. Its `list_api_operations` tool asks for the whole API document on each call. Whether
  that document is cached was not checked, so its cost is a hypothesis. Timing repeated calls would settle it.
- Trigger (produced): every new route starts with no limit unless someone remembers this file. Checkout was added that way.
- Impact: open-ended storage, outbound calls, and log volume from one client.
- Two limits on the obvious fixes:
  - The limiter runs before authentication (`W/projects/web-server/program.cs:318`, `:322`). It can count by address, not by account.
    RR-slices-08 and RR-authz-07 therefore need a second check after sign-in, such as `AgentChatAdmission`, not an entry in this list.
  - The file's Design rejects `RequireRateLimiting` because FastEndpoints' metadata was found unreliable. The proposal below reads the
    matched endpoint inside the existing limiter, so confirm first that a contract's own marker reaches it.
- Fix: declare the limit, or a stated exemption, where the route is declared. Let the limiter read it from the matched endpoint.
- Recurrence: a test that walks the running host's endpoints and fails on an anonymous write with neither. The same test can fail on a
  hand-mapped route with no stated access rule, which is what RR-hosts-05 asks for.

### RR-x-04

**Opportunity. No check enforces the rule that parsers of untrusted input never throw.**

- Location: `source/libraries/timewarp-identity/ceremonies/agent-key/agent-public-key.cs:107`;
  `source/libraries/timewarp-identity/tokens/dpop-proof.cs:253`; `source/libraries/timewarp-402/mpp/mpp-credential.cs:47`;
  `W/platform/agent-discovery/mcp-endpoint-server.cs:115`
- Evidence: several Design regions promise that a parser never throws on bad input. Three reviewers found places that do:
  RR-identity-04, RR-identity-05, RR-identity-06, and RR-payment-10.
- Trigger (constructed for each case): crafted input on a route that is mostly open to anyone.
- Impact: server errors and error-log noise. No data exposure was found.
- Fix: fix the four findings, then add one strict JSON reader that refuses repeated members, wrong types, and unreadable strings.
  `timewarp-402` already references `timewarp-identity`, so the reader can live in the identity library for all three callers.
- Recurrence: one test per library that runs mutated and random input through every `Try` parser and fails on any exception.

### RR-x-05

**Opportunity. No check finds this template's own names and settings left in a generated app.**

- Location: `tools/dev-cli/services/template-smoke/template-smoke-brand-surfaces.cs:12-16`
- Evidence: the smoke test does search for the template's brand, but only under the SPA's `wwwroot` and in `App.razor`. Four leaks sit
  outside that search:

  | What survives | Where | Finding |
  |---------------|-------|---------|
  | Repository URL, author, and license | `source/Directory.Build.props:24` | RR-template-02 |
  | Microsoft 365 app name | `tools/dev-cli/services/entra/entra-setup.cs:20` | RR-dev-cli-10 |
  | An old tenant's name and client id | two test `appsettings.json` files | RR-tests-09 |
  | "TimeWarp Architecture" in passkey prompts | `W/features/identity/web-authn-options-application.cs:109`; `W/projects/web-server/appsettings.json:78` | none; `skills/tw-brand/SKILL.md:119` lists it as a manual step |

- Cause: the template replaces `TimeWarp.Architecture` and `timewarp-architecture`, but not the form with a space.
- Trigger (produced): every generated app.
- Impact: a customer's app shows another company's name, license, or app registration.
- Fix: correct each source. The passkey name can default to the app's `ProductName`.
- Recurrence: widen the smoke search to every text file in the generated app, with a short list of allowed package names.

### RR-x-06

**Violation, constructed. A NUL character in saved text becomes a server error.** This answers a question the `slices` review left open.

- Location: `W/features/feedback/feedback-item-details-contracts.cs:38-39`; `W/features/admin/roles/role-details-contracts.cs:26-27`;
  `W/features/profile/profile-domain.cs:81-87`
- Evidence: the validators check only for empty text and length. A search of `source/` found control-character checks for page paths, file
  names, brand values, and hosts, but not for titles, bodies, or display names. Postgres text columns refuse a NUL.
- Trigger (constructed): a request with `\u0000` in a feedback title.
- Impact: a server error where the contract promises a validation problem. Nothing is saved.
- Not verified: no request was sent.
- Fix: one shared validator rule for free text.
- Recurrence: a test that sends the character through each free-text contract.

### RR-x-07

**Violation, constructed. Generated routes do not encode text values.**

- Location: `source/foundation/foundation-contracts-generators/contracts-emitter.cs:83`; `contracts-collector.cs:249` in the same folder
- Evidence: the generator writes each value straight into the address. A search found no encoding call in either generator project. Typed ids,
  numbers, and dates are safe. Text is not.
- Trigger (constructed): a contract with a free-text route value that holds a slash, `?`, or `#`. The one text value today is the setup
  checklist's `ItemId`, which comes from a fixed list.
- Impact: the call reaches a different route or loses part of the value. A generated app is where this would first appear.
- Fix: write `Uri.EscapeDataString` around text values.
- Recurrence: a generator test with a value that holds a slash.

### RR-x-08

**Violation, constructed. A page whose first route is a constant gets no route and no message.**

- Location: `source/analyzers/timewarp-architecture-analyzers/generators/page-collector.cs:105`
- Evidence: the collector returns nothing when the first argument of `[Page]` is not literal text. A few lines later, the same mistake in a
  second route is reported as an error.
- Trigger (constructed): `[Page(Routes.Home)]`. No page here does this.
- Impact: the page is unreachable, and the build does not say why.
- Fix: report the first route the same way as the others.
- Recurrence: a generator test for that case.

### RR-x-09

**Opportunity, constructed. One anonymous gRPC call can ask for any number of superheroes.**

- Location: `source/container-apps/grpc/features/superhero/superhero/superhero-service-server.cs:62`;
  `source/container-apps/grpc/projects/grpc-server/program.cs:59`
- Evidence: the service builds as many records in memory as the request asks for. The count has no upper limit, and the service is mapped
  with a CORS policy and no access rule.
- Trigger (constructed): one call that asks for two billion.
- Impact: the gRPC server can run out of memory. This is sample code, but it is reachable in every app generated with `grpc`.
- Fix: a maximum count, or remove the sample (see **Fix together**, samples).
- Recurrence: none beyond a test of the limit.

## Fix together

Findings that share a cause or edit the same code. The recommendations phase can use these groups as task boundaries.

| Group | Findings | What to know |
|-------|----------|--------------|
| Last administrator | RR-identity-01, RR-authz-01, RR-authz-06, RR-authz-09 | Fixing only one of the first two still allows a lockout. The query from RR-authz-06 is the one the check needs. |
| Database writes that report the wrong result | RR-authz-03, RR-slices-01, RR-slices-02, RR-slices-03, RR-x-02, RR-identity-07, RR-identity-11, RR-identity-12 | One shared save helper with typed outcomes. Shared store tests (RR-tests-07) come first and prove it. |
| Payment result handling | RR-payment-02, RR-payment-03, RR-payment-04, RR-payment-05, RR-payment-08, RR-payment-12 | RR-payment-01 comes first, because nothing on that path can be tested against a real service until it is fixed. Both come before open task 646. |
| Outcome of an SPA action | RR-x-01, RR-spa-app-05, RR-spa-app-06, RR-spa-core-01, RR-spa-features-03, RR-spa-features-11 | Start with RR-x-01. |
| Rate limits and access rules on routes | RR-x-03, RR-payment-06, RR-payment-07, RR-slices-06, RR-slices-08, RR-authz-07, RR-hosts-05 | One endpoint-walking test covers the group. |
| Untrusted input | RR-x-04, RR-identity-04, RR-identity-05, RR-identity-06, RR-payment-10 | RR-hosts-06 improves the reply for all of them but does not replace the fixes. |
| Route text in the generators | RR-analyzers-01, RR-analyzers-03, RR-analyzers-06, RR-analyzers-10, RR-x-07, RR-x-08 | One token parser. The shipped `route-grammar.md` must change with it. |
| Template names left in apps | RR-x-05, RR-template-02, RR-dev-cli-10, RR-tests-09 | `AzureAd` settings appear in both RR-tests-09 and RR-hosts-11. Delete them once. |
| What the template smoke misses | RR-template-01, RR-template-03, RR-hosts-02, RR-hosts-03 | The smoke app is generated inside this repository, and no pull request sends requests to a published or flag-off shape. |
| Test database | RR-tests-02, RR-tests-04, RR-tests-06 | One helper replaces the skip logic and offers the "one migration behind" start. |
| Passkey steps | RR-identity-08, RR-spa-core-09 | Server and browser halves of the same repetition. They can be done separately. |

**Decide first whether these samples stay.** Removing one closes its findings without a fix:

| Sample or feature | Findings that close if it goes |
|-------------------|--------------------------------|
| Developer chat | RR-hosts-05, RR-spa-features-07, and the chat half of RR-tests-11 |
| To-do | RR-slices-12 (to-do half), RR-spa-features-17 (to-do half) |
| gRPC superheroes | RR-hosts-02, RR-x-09, and the gRPC halves of RR-hosts-11 and RR-tests-11 |
| Custom roles | RR-authz-04, and the role half of RR-spa-features-08 |

RR-tests-11 asks for a test per gRPC service. RR-hosts-11 shows that two of the three are never mapped, so those two should be deleted, not
tested.

## Questions for the owner

Two decisions are already open: the chat hub (RR-hosts-05) and the settings row (RR-slices-11). The findings below also turn on a choice,
not a fact. The disposition phase decides whether each needs a route.

- RR-authz-04: finish custom roles or remove them. Removal is recommended.
- RR-authz-08: may a linked agent edit a role its human holds?
- RR-identity-09: does the passkey audience setting apply when a person picks "I already have an account"?
- RR-payment-11: accept that a public transfer can be claimed by someone else, or require a signature?
- RR-slices-07: may the site send mail to an address nobody has verified?
- RR-hosts-07: publish the repository's own proxy project, against a recorded choice of the stock image?

## Notes closed without a finding

- **Session listener is `async void`** (`S/features/identity/AuthenticationStateListener.razor:49`). It was read here. No path was confirmed
  on which an exception escapes, so nothing is raised.
- **How an entity finds its root** (`aggregate-db-context.cs`, from `hosts`). The `slices` review found no model that goes wrong.
- **Slice isolation does not read Razor markup** (TWA0009). The rule's design says so.
- **Cancelled metering in the API server.** It is part of RR-payment-02.
- **Storage failures found by exception text.** The two chat target services do this too. Include them when fixing RR-identity-12.
- **Generated copies of dictionaries lose their comparer.** No contract has a dictionary.
- **`dev deploy` may migrate before Postgres accepts connections.** Still unsettled. It needs a real deploy.

## Ranking

Violations that happen in ordinary use come first, then Violations that need crafted input or an unusual setup, then Opportunities.
Within a group, the order is this session's judgment of the harm or of the code and risk removed. The titles are those in `findings.md`.

### Violations to fix first

Money, access, private data, lost work, or a shipped feature that does not work.

| Rank | Finding | Title |
|------|---------|-------|
| 1 | RR-payment-01 | x402 USDC offer leaves out required fields, so a standard buyer cannot pay |
| 2 | RR-payment-02 | A payment can be taken and lost when the request stops between settling and crediting |
| 3 | RR-identity-01 | Merging an account drops its roles; a site can lose its only administrator |
| 4 | RR-authz-01 | Last-administrator check counts retired accounts and agents, and is not atomic |
| 5 | RR-authz-02 | Chats go to the site's provider when a user's own key cannot be read |
| 6 | RR-spa-core-03 | An app screenshot shows a pasted API key while the field's eye button is on |
| 7 | RR-hosts-01 | Every factory HTTP client sends a failed POST, PUT, PATCH, or DELETE again |
| 8 | RR-slices-02 | A retry after a dropped connection can report a saved change as failed |
| 9 | RR-x-02 | A database retry after a lost reply also reports saved accounts, roles, links, and settings as failed |
| 10 | RR-spa-core-01 | When the session has expired or cannot be read, a person's action is dropped without a message |
| 11 | RR-spa-app-03 | Turning the assistant off can leave "Automatically edit" on |
| 12 | RR-spa-features-01 | A person can see one feedback item under another item's address and reply to the wrong one |
| 13 | RR-authz-03 | Saving a role or link from a stale copy overwrites or hides another change (revised in drift pass 1) |
| 14 | RR-template-01 | `dev db init` and `dev db add-migration` fail in a generated app because the tool manifest is not packed |
| 15 | RR-hosts-02 | Browser gRPC calls fail through the published ingress on Compose and Kubernetes |
| 16 | RR-template-02 | A generated app publishes the template's repository, contact, and license as its own |
| 17 | RR-spa-app-01 | When the model asks for two tools in one step, Ask sends back only the last result |
| 18 | RR-spa-app-02 | An Ask conversation stops working at the relay's limits, and Retry cannot recover it |
| 19 | RR-payment-03 | Metered and checkout facilitator settings are ignored; mainnet keys are never sent |
| 20 | RR-dev-cli-01 | An interrupted `dev entra setup` can leave the new client id with the old client secret, and later runs do not repair it |
| 21 | RR-dev-cli-02 | `dev deploy` ignores the Microsoft 365 client secret in user secrets for compose and kubernetes |
| 22 | RR-tests-01 | Two security tests never run, because they return `void` |
| 23 | RR-payment-05 | A facilitator outage becomes a server error; an unclear settle reply invites a second payment |
| 24 | RR-payment-06 | Closed checkout sessions count as open, and checkout has no rate limit |
| 25 | RR-spa-features-14 | Feedback, agent links, and admin data stay in memory when the signed-in person changes without the sign-out button |
| 26 | RR-slices-01 | Removing an attachment while it is being filed deletes the filed file |
| 27 | RR-identity-02 | Adding an existing passkey can leave two active Microsoft 365 credentials on one account |

### Other Violations in ordinary use

Real, but narrower or easier to recover from.

| Rank | Finding | Title |
|------|---------|-------|
| 28 | RR-spa-features-03 | A failed or declined save throws away what the person typed |
| 29 | RR-spa-features-04 | After an agent saves the profile, the open form keeps the old values, and the next Save writes them back |
| 30 | RR-identity-07 | Credential added during a merge can be stranded on the retired account |
| 31 | RR-payment-04 | Two metered calls at once can end in a server error instead of a 402 |
| 32 | RR-spa-app-05 | Two agent calls that overlap can receive each other's result |
| 33 | RR-spa-features-09 | An expired agent grant is shown as in force, and the editor's default choice is always refused |
| 34 | RR-spa-features-11 | A list that failed to load is shown as an empty list |
| 35 | RR-spa-core-02 | `page_context` leaves out most buttons and text fields of the app's own pages |
| 36 | RR-spa-features-02 | `Section` removes its content while loading, which breaks screenshot paste and the feedback search box |
| 37 | RR-spa-features-08 | A double click creates two roles or sends two replies |
| 38 | RR-spa-app-08 | Two feedback actions navigate by themselves: they pull a person back to Feedback, and agents run them as read-only |
| 39 | RR-spa-app-04 | Copy and the thumbs buttons use the first text of an answer, not the answer |
| 40 | RR-slices-03 | Two saves of one profile at the same time can end in a server error |
| 41 | RR-hosts-03 | The custom passkey domain is ignored in an app generated without the ingress |
| 42 | RR-payment-08 | A tip paid by Lightning over MPP is reported as a USDC payment |
| 43 | RR-tests-02 | With Docker stopped, database tests fail instead of skipping, and a skipped one counts as passed |
| 44 | RR-tests-03 | The shared test host lets a server's base settings file override its development settings and the environment |
| 45 | RR-spa-features-05 | The role page says "Role not found." after an agent updates a different role |
| 46 | RR-spa-features-07 | The chat page works only on the first visit |
| 47 | RR-spa-features-12 | An expired passkey step is reported as an expired Microsoft 365 sign-in |
| 48 | RR-dev-cli-09 | A failed smoke can name an address the app does not have, and an unknown `--mode` runs the wrong pipeline |
| 49 | RR-analyzers-02 | Two rules in the same build use the id TWA0055 |
| 50 | RR-spa-core-04 | A drawer that renders twice while its script loads is bound twice |
| 51 | RR-spa-core-06 | The "Copied" tick or the "Couldn't copy" warning can be lost |
| 52 | RR-hosts-04 | `NextUtcNow()` does not follow the clock |

### Violations that need crafted input or an unusual setup

The trigger is constructed. None was seen in an org repository. The generator findings matter most in generated apps.

| Rank | Finding | Title |
|------|---------|-------|
| 53 | RR-payment-07 | Changing the letter case of a path avoids the abuse limiter (constructed) |
| 54 | RR-identity-03 | Two copies of the return-URL check accept a tab: open redirect after sign-in (constructed) |
| 55 | RR-payment-10 | Crafted payment input makes parsers throw a server error (constructed) |
| 56 | RR-identity-04 | Public key with explicit curve parameters crashes agent-key registration (constructed) |
| 57 | RR-identity-05 | Oversized integer in a COSE key escapes the parser (constructed) |
| 58 | RR-identity-06 | A repeated JSON member throws in the DPoP proof parser and the MCP endpoint instead of failing cleanly (constructed) |
| 59 | RR-spa-core-05 | Deeply nested markdown breaks every page that shows it (constructed) |
| 60 | RR-analyzers-01 | A contract route with `{Name:string}` makes the whole server answer 500 |
| 61 | RR-analyzers-05 | `Roles` is dropped without a message when `Policy` is also set |
| 62 | RR-analyzers-04 | Two contracts with one class name stop endpoint generation part way |
| 63 | RR-analyzers-03 | Route tokens the generator cannot read compile without a message |
| 64 | RR-analyzers-06 | The route conflict check misses two routes that differ only in a token's name |
| 65 | RR-x-07 | Generated routes do not encode text values (constructed) |
| 66 | RR-slices-04 | A mail timeout turns a saved filing or reply into a server error (constructed) |
| 67 | RR-x-06 | A NUL character in saved text becomes a server error (constructed) |
| 68 | RR-slices-05 | The migration tool prefers a settings file over the connection string Aspire passes (constructed) |
| 69 | RR-analyzers-08 | `NonBlank` on an entity attribute is accepted and does nothing |
| 70 | RR-analyzers-07 | TWA0002 reports a rule that applies only sometimes |
| 71 | RR-x-08 | A page whose first route is a constant gets no route and no message (constructed) |
| 72 | RR-dev-cli-08 | On a push, a file moved out of a product folder is seen only at its new path, so CI can be skipped (constructed) |

### Opportunities that reduce risk

Missing checks, missing limits, and open questions.

| Rank | Finding | Title |
|------|---------|-------|
| 73 | RR-x-01 | A page or an agent that runs an action is not told whether it worked |
| 74 | RR-x-03 | Rate limits are a hand-kept list of paths, and several costly routes are not on it |
| 75 | RR-hosts-05 | Evidence gap: the chat page is for developers only, but the hub behind it is open to anyone (accepted in drift pass 1) |
| 76 | RR-dev-cli-04 | `dev deploy migrate --target compose` falls back to any single running Compose project, which can be another app |
| 77 | RR-template-05 | The app's production deploy does not check that CI passed |
| 78 | RR-hosts-06 | An unexpected error outside Development returns an empty 500 (accepted in drift pass 1) |
| 79 | RR-spa-app-06 | The agent is told that an action completed when the server refused it |
| 80 | RR-x-05 | No check finds this template's own names and settings left in a generated app |
| 81 | RR-identity-09 | Evidence gap: "I already have an account" skips two policy checks its siblings run |
| 82 | RR-authz-08 | Evidence gap: a linked agent can edit a role its human holds |
| 83 | RR-payment-11 | Evidence gap: anyone who sees an EVM transfer can claim it before the payer |
| 84 | RR-payment-09 | A Lightning payment made near the deadline is kept and refused |
| 85 | RR-slices-07 | Evidence gap: feedback mail goes to an address nobody has verified |
| 86 | RR-slices-06 | Anyone can write any text to the logs and metrics through the analytics endpoint |
| 87 | RR-slices-08 | Nothing limits how much feedback one account can store |
| 88 | RR-authz-07 | Chat key check and model list have no per-user limit |
| 89 | RR-x-09 | One anonymous gRPC call can ask for any number of superheroes (constructed) |
| 90 | RR-x-04 | No check enforces the rule that parsers of untrusted input never throw |
| 91 | RR-dev-cli-03 | A first `dev deploy --target aca` cannot finish, and what it lacks is found only after the deploy |
| 92 | RR-dev-cli-10 | Every generated app looks for the same Microsoft 365 app registration, named after this template |
| 93 | RR-hosts-08 | `HttpApiService` reports failure in two ways and keeps the token on a shared client |
| 94 | RR-hosts-07 | The ingress is written twice, and the two copies behave differently |
| 95 | RR-template-03 | The list of files that ship is kept by hand in several places, and the copies disagree |
| 96 | RR-tests-07 | Only the principal store is tested against both of its implementations |
| 97 | RR-tests-04 | The "one migration behind" regression tests now start from an empty database |
| 98 | RR-tests-11 | The gRPC server and the chat hub have no direct tests |
| 99 | RR-tests-10 | The clean-sandbox scenario test is not compiled or run by any gate |
| 100 | RR-spa-core-07 | The text of an unexpected exception is shown to people as the error title |
| 101 | RR-authz-11 | Home page HTML response lacks Vary: Accept |

### Opportunities that remove code or repetition

| Rank | Finding | Title |
|------|---------|-------|
| 102 | RR-payment-12 | Payment result mapping and rail settings are written three times |
| 103 | RR-identity-08 | Passkey assertion steps copied into three handlers; Design text says one consumer |
| 104 | RR-authz-04 | Custom roles can be created but nobody can hold one |
| 105 | RR-slices-10 | Profile creation, profile changes, and settings saves are each written several times |
| 106 | RR-spa-features-16 | The same state and form code is written two to five times |
| 107 | RR-spa-app-07 | The conversation credential adds refusals but no protection; delete it |
| 108 | RR-tests-05 | 61 web test files start the Api server and never use it |
| 109 | RR-tests-06 | Test database setup is written about 13 times, and each class starts its own Postgres container |
| 110 | RR-tests-08 | Sign-in steps, fake services, and SPA setup are copied between test files |
| 111 | RR-spa-core-08 | Code to delete: types, members, and files that nothing uses |
| 112 | RR-hosts-11 | Projects, types, and settings with no use |
| 113 | RR-slices-12 | Code with no product use: attachment link methods and the todo contracts |
| 114 | RR-spa-features-17 | Code to delete: an unused action, an empty module, and the to-do pages |
| 115 | RR-identity-11 | Principal store reports different outcomes with one exception type |
| 116 | RR-identity-12 | Nine stores detect a duplicate row by searching exception text |
| 117 | RR-identity-10 | Web and api bearer-token handlers are two hand-kept copies |
| 118 | RR-authz-06 | Principal list and role save run several queries for every account |
| 119 | RR-slices-09 | Feedback lists load every item's full text and thread to show a title and a status |
| 120 | RR-spa-features-15 | The profile is requested again on every page, and some pages load their data twice |
| 121 | RR-hosts-09 | The published server package contains this app's own routes |
| 122 | RR-hosts-10 | The CORS policy types are more than one policy needs, and two of them share an id |
| 123 | RR-analyzers-09 | Delete the endpoint model's operation fields that nothing reads |
| 124 | RR-analyzers-10 | The same questions about a type are answered by several private copies |
| 125 | RR-analyzers-11 | The policy agreement rule walks every type in every referenced assembly |
| 126 | RR-authz-09 | Effective-roles rule is written twice |
| 127 | RR-authz-10 | DeleteForPrincipalAsync has no caller in the product |
| 128 | RR-spa-core-09 | The browser side of the passkey sign-in is written twice |
| 129 | RR-identity-13 | A store outside this app cannot meet the published port contract (internal Snapshot) |
| 130 | RR-identity-14 | Base64url decoding exists three times; two Design regions justify it with stale claims |
| 131 | RR-slices-11 | Assistant and AI settings live in the published identity package (escalated in drift pass 1) |
| 132 | RR-payment-13 | Payment library code with no effect or no product caller |
| 133 | RR-dev-cli-05 | 74 calls to `.WithNoValidation()` do nothing and can be deleted |
| 134 | RR-dev-cli-06 | The text output of `dotnet user-secrets list` is parsed in four places, with different rules |
| 135 | RR-dev-cli-07 | Small facts are written twice in the deploy and database code |
| 136 | RR-tests-09 | Some tests prove nothing or repeat another test, and some test code and settings have no reader |
| 137 | RR-spa-app-09 | Code to delete: members only tests use, and one rule written twice |
| 138 | RR-template-06 | Every app receives package pins only this repository uses, and comments that no longer match the pins |
| 139 | RR-template-07 | Leftover files and settings to delete |

### Drift

Text that no longer matches the code.

| Rank | Finding | Title |
|------|---------|-------|
| 140 | RR-template-04 | Documentation drift: shipped skills send app developers to files and commands an app does not have |
| 141 | RR-spa-core-10 | Design text describes sign-in and visibility that the code no longer has |
| 142 | RR-payment-14 | Drift: a Design region and the x402 walkthrough describe behavior the code lacks |
| 143 | RR-hosts-12 | Drift: two Design regions disagree about the enumeration converter |
| 144 | RR-analyzers-12 | Drift: hand-kept lists and links about the rules are out of date |
| 145 | RR-template-08 | Documentation drift: four maintainer documents disagree with the tree |
| 146 | RR-authz-12 | Drift: MCP files say three tools, there are four |
| 147 | RR-tests-12 | Two notes in the shared test library no longer match the code |

RR-slices-13 was rejected in drift pass 1 and is not ranked.

## Coverage

All 12 boundaries were reviewed, so none is missing. Coverage is still partial: each reviewer had a budget of 60 files, and most areas are
`sampled` in `coverage.md`. The largest gaps are the bodies of most tests, the CSS, 33 of the 39 migrations that existed at the first
snapshot, most of the template smoke, and most contracts and validators. Nothing was built, deployed, or opened in a browser, and no
payment was made. A low number of findings in a sampled area says nothing about the part that was not read.

Status: complete
