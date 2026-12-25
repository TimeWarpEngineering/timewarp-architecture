# Recommendations

- Written by: claude-opus-5-6 / e8c86670-2505-4b6f-ba56-5a26161904e1, 2026-12-25
- Built from: the 76 findings that `findings.md` marks `accepted` (75) or `revised` (1), as worded in `disposition.md` and
  `disposition-drift-1.md`
- Snapshot: 030c91b60 as re-recorded in `drift-1.md`. The source checkout is at 7a373c91b, where `disposition.md` was written.
- Coverage: partial. Most areas were sampled (`coverage.md`), so a missing finding does not mean an area is sound.

**This is a proposal. Nothing has been filed or fixed.** The 76 findings become 52 candidate tasks. Another 67 findings are
unverified and have no task; they are listed under **Unverified findings**.

`W` means `source/container-apps/web`, and `S` means `W/projects/web-spa`.

## Start with these

These tasks fix the worst accepted problems. None waits for a decision. Some need another task first, as shown.

| Task | Why it comes first |
|------|--------------------|
| T7 | A standard x402 buyer cannot pay the USDC offer. |
| T10 | A payment can be taken with nothing given in return. It needs T6 and T7. |
| T13 | Merging two accounts can leave a site with no administrator. |
| T18 | HTTP clients resend failed writes, so one request can take effect twice. |
| T3 | After a database fault, a saved change can be reported as failed. It needs T1 and T2. |
| T34 | Turning the assistant off can leave "Automatically edit" on. |
| T43 | `dev db init` fails in a default generated app, and `dev run` then refuses to start. It needs T42. |
| T44 | Generated apps publish this template's license and contact as their own. |

## Questions for the owner

| Question | Recommendation | What waits |
|----------|----------------|------------|
| Should the developer chat hub be closed or open? (RR-hosts-05) | closed, with the same access rule as its page | T23 |
| May someone other than the payer claim a public transfer? (RR-payment-11) | record the limit now; require the payer's signature before real money is taken this way | T12 |
| Split the assistant settings out of the identity package, or keep one row? (RR-slices-11) | keep one row | nothing; there is no task unless the answer is to split |

Two sample features could be removed instead of fixed. This is optional, and no task waits for it:

- Without the developer chat, T23 becomes a deletion.
- Without the gRPC superheroes, T21 becomes a deletion.

## Overlap with open tasks

| Open task | Overlap |
|-----------|---------|
| 674, multiple Microsoft 365 accounts for one person | It removes the rule that T14 enforces. If 674 is going ahead, skip T14 and give 674 the merge in RR-identity-02 as a test case. |
| 646, Cardano payments | Do T7, T8, and T10 first. It also plans to use `GetSupportedAsync`, which T6 must leave in place. |
| 673 and 675, Microsoft 365 setup | They change the same `dev entra setup` code as T47. Do T47 first or fold it in. |
| 662, checkout test files in a generated app | It extends the same template smoke as T43. |

## Candidate tasks

Tasks are listed so that each one comes after everything it depends on. "Decision" means an answer from the table above.
"Constructed" means that nothing in the organisation triggers the problem today, so the task should not block other work.

| # | Task | Depends on | Finding |
|---|------|------------|---------|
| T1 | Make database tests fail clearly when Docker is not running | | RR-tests-02 |
| T2 | Run one list of store tests against both versions of the role and link stores | T1 | RR-tests-07 |
| T3 | Report a save as successful when a database retry finds it already stored | T2 | RR-slices-02, RR-x-02 |
| T4 | Refuse a role, link, or profile save that is based on an old copy | T3 | RR-authz-03, RR-slices-03 |
| T5 | Stop a removed attachment from deleting a file that was just filed | | RR-slices-01 |
| T6 | Delete unused code from the payment library | | RR-payment-13 |
| T7 | Send a complete USDC offer that a standard x402 buyer can pay | | RR-payment-01 |
| T8 | Use each payment surface's own facilitator address and keys | T7 | RR-payment-03 |
| T9 | Report the network and amount that a tip was really paid with | | RR-payment-08 |
| T10 | Never lose a payment between settling and crediting | T6, T7 | RR-payment-02 |
| T11 | Refuse malformed payment input without a server error (constructed) | | RR-payment-10 |
| T12 | State who may claim a public transfer | Decision | RR-payment-11 |
| T13 | Refuse an account merge that would lose a role | | RR-identity-01 |
| T14 | Refuse a merge that leaves two Microsoft 365 credentials on one account | T13; skip if 674 goes ahead | RR-identity-02 |
| T15 | Keep the effective-roles rule in one place and read roles in one query | | RR-authz-06, RR-authz-09 |
| T16 | Refuse malformed keys and tokens without a server error (mostly constructed) | | RR-identity-04, RR-identity-05, RR-identity-06, RR-identity-14 |
| T17 | Use one return-address check that also refuses control characters (constructed) | | RR-identity-03 |
| T18 | Stop HTTP clients from resending failed writes | | RR-hosts-01 |
| T19 | Return connection failures and timeouts as problems from `HttpApiService` | | RR-hosts-08 |
| T20 | Return a problem document for unexpected errors outside Development | | RR-hosts-06 |
| T21 | Make browser gRPC work through the published ingress, and cap the sample's count | | RR-hosts-02, RR-x-09 |
| T22 | Honor the custom passkey domain in an app without the ingress | | RR-hosts-03 |
| T23 | Give the chat hub an access rule and make the chat page work on a second visit | Decision | RR-hosts-05, RR-spa-features-07 |
| T24 | Close three gaps in the rate limits | | RR-authz-07, RR-payment-07, RR-slices-06 |
| T25 | Refuse a NUL character in free text (constructed) | | RR-x-06 |
| T26 | Keep a saved filing or reply successful when mail times out (constructed) | | RR-slices-04 |
| T27 | Delete two unused server types and members | | RR-authz-10, RR-hosts-04 |
| T28 | Correct the `Vary` header on the home page and the MCP tool count | | RR-authz-11, RR-authz-12 |
| T29 | Give the agent id rule its own diagnostic id | | RR-analyzers-02 |
| T30 | Handle route text correctly in the generators (constructed) | | RR-analyzers-01, RR-analyzers-06, RR-x-07, RR-x-08 |
| T31 | Generate endpoints for two contracts that share a class name (constructed) | | RR-analyzers-04 |
| T32 | Make two convention rules more accurate and cheaper | | RR-analyzers-07, RR-analyzers-11 |
| T33 | Send every tool result to the model, and copy the final answer | | RR-spa-app-01, RR-spa-app-04 |
| T34 | Reset the edit mode whenever the assistant panel closes | | RR-spa-app-03 |
| T35 | Delete the conversation credential | | RR-spa-app-07 |
| T36 | Tell the agent when the server refused its action | T19, T35 | RR-spa-app-06 |
| T37 | Delete agent code that only tests use | | RR-spa-app-09 |
| T38 | Include Fluent buttons and inputs in `page_context` | | RR-spa-core-02 |
| T39 | Bind each drawer once, and survive deeply nested markdown | | RR-spa-core-04, RR-spa-core-05 |
| T40 | Write the browser side of the passkey sign-in once | | RR-spa-core-09 |
| T41 | Fix three pages that show old data or send twice | | RR-spa-features-04, RR-spa-features-05, RR-spa-features-08 |
| T42 | Run the template smoke for every file that ships | | RR-template-03 |
| T43 | Ship the tool manifest so that `dev db init` works in a generated app | T42 | RR-template-01 |
| T44 | Ask for the app's own repository, contact, and license | | RR-template-02 |
| T45 | Stop shipping package pins and comments an app does not use | | RR-template-06 |
| T46 | Correct the skills and maintainer documents | | RR-template-04, RR-template-08 |
| T47 | Make `dev entra setup` safe to interrupt and name the app correctly | | RR-dev-cli-01, RR-dev-cli-10 |
| T48 | Delete calls that do nothing, and read user secrets in one place | | RR-dev-cli-05, RR-dev-cli-06 |
| T49 | Stop starting the Api server in web tests that never use it | | RR-tests-05 |
| T50 | Share the copied sign-in, fake service, and SPA setup in tests | | RR-tests-08 |
| T51 | Delete tests and settings that prove nothing, and correct three notes | | RR-tests-09, RR-tests-12 |
| T52 | Move the clean-sandbox checks into a test that CI runs | T43 | RR-tests-10 |

## Task details

Each entry gives the change, what must stay as it is, and the proof. Locations are in `findings.md`, and the full reasoning is in
the disposition files. Every task also needs the repository's normal gates.

### Stores and database

**T1. Database tests without Docker**
- Change: delete the branches that return as if the test had passed. A missing database then fails with a clear message.
- Keep in mind: Jaribu has no way to report a skip that is decided inside a test, so failing is the honest result.
- Proof: with Docker stopped, the affected suites fail and name the cause.

**T2. Store tests on both implementations**
- Change: give the link and role stores the shape the account store already has: one case list, run on the in-memory and Postgres stores.
- Proof: a test that fails when a case is missing from either suite. Jaribu does not find shared cases by itself.
- Why early: T3 and T4 use these suites as their proof.

**T3. Retry after a lost reply**
- Change: one save helper. After a retry, it checks whether this call's own row or version is already stored and treats that as success. Use
  it for feedback, profile, account, role, link, and settings stores. Correct the Design sentence that says a single save needs nothing.
- Model: `W/platform/postgres/ef-payment-reference-store-infrastructure.cs` already handles this case.
- Proof: a store test that throws one transient error after the commit, for each Postgres store. No dropped connection was tested in this
  review, so write the test first to confirm the problem.

**T4. Saves from an old copy**
- Change: the role and link stores compare the caller's version with the stored one and throw `ConcurrencyConflictException` on a
  mismatch. The in-memory stores return copies that carry a version. The role and link handlers answer 409. The profile store reloads and
  saves once more, or answers 409; two avatar deletes at once need the same.
- Model: `W/features/settings/ef-site-settings-store-infrastructure.cs:74-107`.
- Why after T3: a retry must first recognise its own save, or T4 would report it as a conflict.
- Proof: "an update from a stale copy is refused", run for each store on both implementations.

**T5. Attachment removal**
- Change: one delete with the conditions id, owner, and not filed. Delete the stored bytes only when that removed a row.
- Proof: a Postgres test that removes a filed attachment and expects nothing to change.

### Payments

**T6. Unused payment code**
- Change: delete the dead guards in `SettlementFundingService`, two constructors, and one overload that only tests call.
- Keep: `GetSupportedAsync`, for task 646.

**T7. USDC offer**
- Change: fill `amount`, `asset`, `maxTimeoutSeconds`, and the token name and version from `EvmNetworks.DefaultUsdc` and `ToBaseUnits`.
  Stop sending `price`. Answer 503 for a network with no known token.
- Proof: make the new members required on `PaymentAccept`, compare the header with the specification's example, and record one
  settlement on Base Sepolia.

**T8. Facilitator settings**
- Change: each surface uses its own address. A surface reports ready only when its client really received the authentication headers.
- Proof: a host test with a different address on two surfaces that checks where each call goes.

**T9. Lightning tips over MPP**
- Change: `MppRailSettled` carries the verified amount, currency, and network, and the tip response uses them. Copying only the network
  name does not fix the response.
- Proof: check the amount and network in `submit-tip-lightning-tests.cs`.

**T10. Settle and credit**
- Change: stop using the request's token once settling starts. Save the spent reference and the credit in one transaction. When a
  reference was spent without a credit, presenting it again finishes the credit.
- Keep in mind: the metered route and checkout are affected; the tip path is not.
- Proof: a store test that fails the credit after the reference is spent, retries, and expects exactly one credit.

**T11. Payment parsers (constructed)**
- Change: a reader that returns nothing for an unreadable string or a wrong JSON type, and an expiry limit that fits `TimeSpan` and
  `DateTimeOffset`.
- Proof: a list of malformed inputs run through each of the three parsers.

**T12. Claiming a public transfer (waits for the owner)**
- If the limit is accepted: record it, with a price ceiling, in the Design region of `evm-charge-method.cs`.
- If not: require a signature from the paying address over the challenge id.
- Proof: a test that states the chosen answer.

### Accounts and access

**T13. Merge and roles**
- Change: both callers refuse the merge when the retiring account holds a stored role that the surviving account lacks.
- Limit: this does not close every way to lose the last administrator. RR-authz-01 describes others and is unverified. Say so in the task.
- Proof: a merge test whose retiring account is the only administrator, on both stores.

**T14. Two Microsoft 365 credentials (see task 674)**
- Change: return `Microsoft365AlreadyLinked` only when both accounts have an active Microsoft 365 credential.
- Keep: a merge where only the retiring account has one must still work.
- Proof: a case for both accounts holding one, and a case for only one of them.

**T15. Effective roles**
- Change: first, one pure function of stored roles, account kind, and bootstrap ids, used by `EffectiveRolesResolver` and
  `SimulateEffectiveRoles`. Then a batch read on `IEffectiveRolesResolver` that takes accounts already loaded, used by the account list and
  the role save.
- Proof: a test that counts queries for a list of accounts. The time saved was not measured.

**T16. Keys and tokens**
- Change: treat a curve with no name as not P-256; catch `OverflowException` in the COSE parser; refuse repeated JSON members in both
  parses (DPoP and MCP); make the library's base64url helper public and delete the other two copies.
- Keep: the helper's rule that empty input returns false. The DPoP copy differs there today.
- Proof: a test case for each input. RR-identity-14 is ordinary cleanup, not a constructed case.

**T17. Return address (constructed)**
- Change: one function, used by the server and the sign-in page, that also refuses control characters.
- Keep: the server's extra refusals (challenge path and choose page).
- Proof: a test case for each way around the check.

### Hosts and API

**T18. HTTP retries**
- Change: `DisableForUnsafeHttpMethods()` on the standard handler, with `EXTEXP0001` suppressed at that call.
- Keep: the chat and Entra opt-outs. They exist for the time limit.
- Proof: a failing POST through a client with the service defaults is sent once.

**T19. `HttpApiService`**
- Change: return a problem for a connection failure, tell a timeout from a cancel, and set the token on each request.
- Proof: tests for a connection failure, a timeout, and a call with a token followed by one without.

**T20. Unexpected errors**
- Change: add problem details and `UseExceptionHandler()` in `CommonServerModule`, outside Development only. In Development it would replace
  the detailed error page.
- Keep in mind: a request that accepts only `text/html` still gets an empty 500.
- Proof: one test per host that throws in Production mode and reads the problem document.

**T21. gRPC**
- Change: exact HTTP/2 on the ingress cluster, or `Http1AndHttp2` on the server. Limit how many superheroes one call may ask for.
- Not covered: Azure Container Apps was not checked.
- Proof: one gRPC-Web request through an ingress with the published settings, and a test of the limit.

**T22. Passkey domain without the ingress**
- Change: read the setting in `web-server-resource.cs`, which exists with and without the ingress.
- Keep: separate list positions, so that neither host name overwrites the other.
- Proof: a publish test without the ingress that finds the domain in the web server's environment.

**T23. Developer chat (waits for the owner)**
- Change either way: a length limit, a fixed error text in place of `exception.Message`, and a connection that survives leaving the page.
- If closed: use the page's policy, take the sender's name from the signed-in user, and forward the session in `chat-hub-connection.cs`
  when the page runs on the server. Otherwise the hub refuses its own page.
- If open: state `AllowAnonymous` and the reason in the hub's Design region.
- Proof: a browser test that opens the page twice, and a test that fails on a hand-mapped endpoint with no stated access rule.

**T24. Rate limits**
- Change: match paths without regard to letter case, or read the endpoint that routing chose. Give analytics events a length limit, a name
  pattern that accepts the names the SPA sends, and a rate limit. Take an `AgentChatAdmission` lease in the four key check and model list
  operations.
- Keep in mind: `IChatTargetProbe` has no account argument, so the lease cannot go there as it is.
- Proof: a mixed-case path in `abuse-rate-limiting-tests.cs`, a validator test, and one test for each lease.

**T25. NUL in free text (constructed)**
- Change: one shared rule on the free-text contracts, so the caller gets a 400.
- Proof: send the character through each of those contracts. No such request was sent in this review.

**T26. Mail timeouts (constructed)**
- Change: remove the filter that lets `OperationCanceledException` out of both mail steps.
- Proof: a handler test with a sender that throws `TaskCanceledException`.

**T27. Unused server code**
- Change: delete `DateTimeService`, `IDateTimeService`, and their test. Delete `DeleteForPrincipalAsync`, its test, the fake's member, and the
  two sentences about it.
- Keep in mind: `DateTimeService` never follows the clock, so this deletion is also the fix.

**T28. Agent discovery**
- Change: add `Vary: Accept` to every GET and HEAD on a page that has a markdown twin, HTML included. Remove the number of tools from
  three sentences.
- Proof: a browser `Accept` header in `markdown-content-negotiation-tests.cs`.

### Analyzers and generators

**T29. TWA0055**
- Change: renumber this repository's rule to TWA0058, the next free id, in the code, release notes, and shipped skills.
- Keep: TWA0055 for the override rule in `TimeWarp.SourceGenerators`, which `.editorconfig` already configures.
- Proof: a test that fails when two loaded analyzers use one id with different titles.

**T30. Route text (constructed)**
- Change: drop `:string` from the server's route, or reject it in TWA0051, and update `route-grammar.md`. Compare routes by shape and verb in
  TWE003, and check pages the same way. Encode text values with `Uri.EscapeDataString`. Report TWE011 when a page's first route is a constant.
- Keep: the verb in the comparison. Without it, a GET and a POST on one route would be reported.
- Proof: a generator test for each of the four cases.

**T31. Endpoint file names (constructed)**
- Change: include the namespace in the generated file name, and catch errors inside the loop. For the typed-id converter, change the type
  name, not the file name.
- Proof: a generator test with one contract name in two namespaces.

**T32. Two convention rules**
- Change: TWA0002 skips a rule chain that has `When` or `Unless`. The policy agreement rule uses `GetPairedContractAssemblies`.
- Not covered: a `When` block around the rule. The build time saved was not measured.
- Proof: a test for `When` and one for `Unless`.

### Assistant and pages

**T33. Ask answers**
- Change: send one tool turn for each result. Find the answer text by walking the blocks from the end.
- Proof: a relay test with two results in one message, and a component test with text, a tool call, and text.

**T34. Assistant off**
- Change: one close method that does all four resets, called by every handler that closes the panel.
- Proof: check the edit mode in the tests that turn the assistant off.

**T35. Conversation credential**
- Change: delete it with its issuer, checks, and status. The live checks already enforce the same rights.
- Smaller option: keep only an expiry for Ask.

**T36. Refused agent actions**
- Change: record the problem for that call, and return `Completed: false` with its text from both agent callers. Return the reason when Ask
  cannot read the arguments.
- Keep in mind: an empty result does not mean a refusal. A successful role save returns one too.
- Why after T19 and T35: T19 turns connection failures into problems this can record, and T35 removes code from the same dispatcher.
- Limit: the best place to store the result depends on RR-spa-app-05 and RR-x-01, which are unverified.
- Proof: one test, shared by both callers, in which the API returns a problem.

**T37. Test-only agent code**
- Change: delete five members, pass the edit mode from the tests, and call `FormDirtyFlip` from `FormPrefillScope`.

**T38. `page_context`**
- Change: treat `FLUENT-BUTTON` as a button, and read field names from the Fluent input hosts.
- Proof: run the page walk in a browser test on a real page with Fluent controls.

**T39. Drawer and markdown**
- Change: keep one bind task that later renders wait for, and clear it if it fails. Catch Markdig's nesting error in
  `SafeMarkdownPolicy.Parse` and return one plain paragraph.
- Proof: a drawer that renders twice before its script loads, and a text with 200 nested quotes. The markdown case is constructed.

**T40. Passkey client**
- Change: one private method for the two that read the same five fields.
- Keep: the two completing commands separate.

**T41. Three pages**
- Change: replace a clean profile form when the stored profile changes. Leave the role snapshot alone when the ids differ. Disable Save and
  Send reply while their action runs.
- Proof: a save from outside the profile form, an update to a role other than the open one, and a double click.

### Template and dev CLI

**T42. Files that ship**
- Change: complete the two trigger lists, and delete the six excludes that match nothing in the pack.
- Keep: changes that touch only skills or only `kanban/` still do not run the smoke.
- Proof: a test that reads the pack items and fails when a list misses one, apart from those two exceptions.

**T43. Tool manifest**
- Change: pack a `.config/dotnet-tools.json` that pins `dotnet-ef`. Run the smoke app where this repository's manifest cannot be found.
- Why after T42: the new file must be on the trigger lists.
- Proof: the smoke already runs `dev db init`. It passes today only because it finds this repository's manifest, so it must fail without the
  packed one.

**T44. Repository identity**
- Change: template parameters for the URLs and the license, named in `tw-architecture-start`.
- Keep: the build failure on a missing URL.
- Proof: a smoke check that no evaluated project property names this repository, apart from package references.

**T45. Package pins**
- Change: put the 20 pins in a `templateRepository` region, and remove version numbers from the six comments.
- Keep: the limits those comments explain.
- Proof: a smoke check that the generated app uses every pin it receives.

**T46. Documents**
- Change: mark or move the skill passages that name files and commands an app does not have. Correct the four maintainer documents.
- Keep in mind: `goldens/ingress/` does ship; the missing folder is `goldens/domain-model/`. Correct `tw-dev-cli` in timewarp-flow first.
- Proof: extend `dev lint-skills` to check that the named paths and `dev` commands exist in a generated app.

**T47. Microsoft 365 setup**
- Change: store the secret first and the client id last, so an interrupted run is retried. Build the default app name from
  `TimeWarp.Architecture`, so each app gets its own.
- Keep: this repository's lookup of the old name. Drop it only from the generated app.
- Proof: a test that stops after each write and expects the next run to create the secret again.

**T48. Dev CLI cleanup**
- Change: delete the 74 `.WithNoValidation()` calls, and the same call in nine files outside `tools/dev-cli`. Replace four parsers with one
  reader over `dotnet user-secrets list --json`.
- Keep in mind: no wrong value was found today, so this is cleanup.

### Tests

**T49. Web tests**
- Change: call `CreateWebAsync` in the 61 files.
- Keep: `CreateWebWithApiAsync` for the factory's own test.

**T50. Shared test setup**
- Change: use `CredentialCeremonyHelpers` in place of four copies. Add one SPA service builder and one virtual authenticator helper.

**T51. Tests that prove nothing**
- Change: delete the test that asserts `true` and the three unused `AzureAd` sections. Make the success test call the endpoint. Correct the
  three notes, and make the shared client's default token empty.
- Keep: `Handle_Emits`. Search for the `AzureAd` section, not for `thefreezeteam`, which is also a live link.

**T52. Clean sandbox**
- Change: move what only this file proves into `template-smoke` or `architecture-start-tests`, then delete it. If a scenario must stay, compile
  the file in `dev build` and run it on a schedule.
- Why after T43: both change where the smoke app is generated and what it checks.

## Unverified findings

These 67 findings have no task. In each case the challenger corrected the claim, and nobody has checked the correction. That does not
mean they are wrong: most of the problems were confirmed, with a different trigger, size, or fix. The corrected text is in
`challenge/round-1/<id>.md` (the finding ID in lowercase). A second challenge by another reviewer would settle each one.

| Boundary | Finding |
|----------|---------|
| identity | RR-identity-07, RR-identity-08, RR-identity-09, RR-identity-10, RR-identity-11, RR-identity-12, RR-identity-13 |
| authz | RR-authz-01, RR-authz-02, RR-authz-04 |
| payment | RR-payment-04, RR-payment-05, RR-payment-06, RR-payment-09, RR-payment-12, RR-payment-14 |
| hosts | RR-hosts-07, RR-hosts-09, RR-hosts-10, RR-hosts-11, RR-hosts-12 |
| analyzers | RR-analyzers-03, RR-analyzers-05, RR-analyzers-08, RR-analyzers-09, RR-analyzers-10, RR-analyzers-12 |
| slices | RR-slices-07, RR-slices-08, RR-slices-09, RR-slices-10, RR-slices-12 |
| template | RR-template-05, RR-template-07 |
| spa-app | RR-spa-app-02, RR-spa-app-05, RR-spa-app-08 |
| spa-core | RR-spa-core-01, RR-spa-core-03, RR-spa-core-06, RR-spa-core-07, RR-spa-core-08, RR-spa-core-10 |
| spa-features | RR-spa-features-01, RR-spa-features-02, RR-spa-features-03, RR-spa-features-09, RR-spa-features-11, RR-spa-features-14, RR-spa-features-15, RR-spa-features-16, RR-spa-features-17 |
| dev-cli | RR-dev-cli-02, RR-dev-cli-03, RR-dev-cli-04, RR-dev-cli-07, RR-dev-cli-08, RR-dev-cli-09 |
| tests | RR-tests-01, RR-tests-03, RR-tests-04, RR-tests-06, RR-tests-11 |
| cross-boundary | RR-x-01, RR-x-03, RR-x-04, RR-x-05 |

Challenge these six first, because they concern access, private data, or lost work:

- RR-authz-01: other ways to lose the last administrator
- RR-authz-02: chats sent to the site's provider when a user's own key cannot be read
- RR-spa-core-03: an API key visible in a screenshot
- RR-spa-core-01: actions dropped without a message after the session expires
- RR-spa-features-14: one person's data kept in memory for the next
- RR-spa-features-01: a reply that can go to the wrong feedback item

## Findings with no task

- Rejected: RR-authz-08, RR-slices-05, RR-slices-13, RR-spa-features-12.
- Escalated: RR-slices-11, until the owner chooses to split the settings.
- Merged into a finding that has a task: RR-authz-05 (RR-identity-06, T16) and RR-spa-features-13 (RR-identity-03, T17).
- Merged into an unverified finding: RR-spa-features-06 (RR-spa-app-08) and RR-spa-features-10 (RR-spa-features-02).

Status: complete
