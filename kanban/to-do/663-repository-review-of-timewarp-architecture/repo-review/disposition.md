# Disposition

- Written by: claude-opus-5-6 / dd1b402f-ef67-41dd-b223-514df428a3ab, for every row
- Independence: this session raised and challenged none of these findings. It runs the same model that raised them
  (claude-opus-5-6). The challenger was grok-4.7, a different model, so every accepted finding was checked by a different model.
- Basis: the host's `Verified` lines in `state.md`. Each one was matched to its file under `challenge/`, and all agree.
- Snapshot: the source checkout is at 7a373c91b. Since bc91c56f2, the revision some of the challenge files name, only `kanban/` has changed.
- Checked again in the source: the three rejections. Other rows rest on the challenge. No build, test, or audit was run.

## Result

| Verdict | Count | Meaning |
|---------|-------|---------|
| Accept | 73 | 43 Violations and 30 Opportunities, upheld as written; ready for recommendations |
| Reject | 3 | refuted from the source |
| Escalate, **unverified** | 67 | the challenger corrected the claim, and nobody has challenged the correction |
| Settled in drift pass 1 | 5 | see `disposition-drift-1.md`: 2 accepted, 1 revised, 1 escalated, 1 rejected |
| Merged | 4 | follow the finding they were merged into |

These add up to the 152 rows in `findings.md`.

**Unverified does not mean wrong.** For most of these findings the challenger confirmed the problem and changed its trigger, size, or
fix. They stay out of accepted tasks because round 2, which checks such corrections, covered only RR-authz-03.

## Accepted

The accepted text is the finding under **Evidence** in `findings.md`, read with the limits below. For RR-identity-03 and RR-identity-06
it is the combined text in `synthesis.md`. The challenge is `challenge/round-1/<id>.md` (the finding ID in lowercase) (Uphold) for every row. "Constructed" means that
no repository or machine in the organisation produces the trigger today; those findings should not block other work.

| Finding | Kind | Why, and what the fix must respect |
|---------|------|------|
| RR-identity-01 | Violation | Neither `MergePrincipalAsync` reads the role store, and a retired administrator row still blocks a new claim. Fix: both callers refuse the merge when the source holds a stored role the caller lacks. Limit: a site with a bootstrap id, or a target that is already an administrator, is not locked out. |
| RR-identity-02 | Violation | `complete-add-existing-passkey-handler-application.cs:132-137` never reads credential types. Fix: return `Microsoft365AlreadyLinked` only when both accounts have an active Microsoft 365 credential. Refusing whenever the source has one would block a valid merge. |
| RR-identity-03 | Violation | Constructed. Both copies pass a slash, a tab, and a slash, and browsers drop the tab. Fix: one check that refuses control characters, called by both. The server keeps its extra refusals (challenge path, choose page). |
| RR-identity-04 | Violation | Constructed. `agent-public-key.cs:107` reads `Oid.Value` on a curve with no name. Fix: treat an unnamed curve as not P-256 before reading `Oid`. |
| RR-identity-05 | Violation | Constructed. `ReadInt32` throws `OverflowException`, which the filter at `cose-key.cs:146` does not list. Fix: add it. The undisposed `RSA` near line 179 is separate and is not fixed by that change. |
| RR-identity-06 | Violation | Constructed. `JsonNode.Parse` accepts a repeated member and the first read throws outside the catch. Fix: `AllowDuplicateProperties = false` on both `JsonNode.Parse` calls (DPoP and MCP). |
| RR-identity-14 | Opportunity | Three decoders exist and two Design sentences are false. Fix: make the library helper public and delete the other two copies. Keep its rule that empty input returns false; the DPoP copy differs there today. |
| RR-authz-06 | Opportunity | One query per account in `list-principals-handler-application.cs:84-89` and `set-principal-roles-handler-application.cs:107-125`. Fix: a batch read on `IEffectiveRolesResolver` that takes the principals already loaded. The time cost is unmeasured. |
| RR-authz-07 | Opportunity | Only `CompleteAgentChat` takes a lease from `AgentChatAdmission`; the four key check and model list paths do not. Fix: take a lease in those four operations. `IChatTargetProbe` has no principal argument, so it cannot go there as is. |
| RR-authz-09 | Opportunity | `SimulateEffectiveRoles` and `EffectiveRolesResolver` hold the same rule and agree today. Fix: one pure function of stored roles, kind, and bootstrap ids, called by both. |
| RR-authz-10 | Opportunity | Only a test and a fake use `DeleteForPrincipalAsync`; the merge save already deletes the row. Fix: delete the member, its test, the fake member, and the two sentences about it. |
| RR-authz-11 | Opportunity | `markdown-content-negotiation-server.cs:105` returns before `Vary: Accept` is added. Fix: register the existing callback for every GET or HEAD on a twin path, HTML included. No deployed response was checked. |
| RR-authz-12 | Opportunity | Drift. `McpTools.All` has four entries and three sentences say three. Fix: remove the number from the sentences. |
| RR-payment-01 | Violation | The USDC offer has no `amount`, `asset`, `maxTimeoutSeconds`, or token name and version, all of which x402 v2 needs. Fix: fill them from `EvmNetworks.DefaultUsdc` and `ToBaseUnits`, stop sending `price`, and answer 503 for a network with no known token. |
| RR-payment-02 | Violation | Settling and crediting are separate steps on the request's token, and a spent reference cannot be credited later. Fix: stop using the request's token once settling starts, and save the spent reference and the credit in one transaction. A replay of a reference spent without a credit must finish the credit. The tip path is not affected. |
| RR-payment-03 | Violation | One facilitator client is built at startup from the tip's address, with no auth headers. Fix: use each surface's own address, and report ready only when a header factory was really given to the client. |
| RR-payment-07 | Violation | Constructed. The limiter compares paths exactly and routing ignores case. Fix: compare with `OrdinalIgnoreCase`, or read the endpoint routing already chose. The Lightning invoice cap is not bypassed. |
| RR-payment-08 | Violation | `MapSettled` recognises Lightning only by the x402 network id, which MPP does not use. Fix: carry the verified amount, currency, and network on `MppRailSettled` and use those. Copying only the network name does not fix it. |
| RR-payment-10 | Violation | Constructed. Three parsers named `Try…` throw on an unreadable string, a wrong JSON type, or a huge expiry. Fix: a reader that returns null for those, and an expiry limit that fits `TimeSpan` and `DateTimeOffset`. |
| RR-payment-11 | Opportunity | Evidence gap. No source says whether someone other than the payer may present a transfer. `evm-charge-method.cs:190-250` never compares the payer. The owner's answer picks the fix (see Open decisions). |
| RR-payment-13 | Opportunity | Dead guards in `SettlementFundingService`, and two constructors and one overload only tests call. Fix: delete them. Leave `GetSupportedAsync`, because open task 646 plans to use it. |
| RR-hosts-01 | Violation | `AddStandardResilienceHandler()` retries every method. Fix: `DisableForUnsafeHttpMethods()`, with the `EXTEXP0001` warning suppressed at that call. Keep the chat and Entra opt-outs, which exist for the time limit. |
| RR-hosts-02 | Violation | The published ingress sends HTTP/1.1 to a server that accepts only HTTP/2. Fix: exact HTTP/2 on that cluster, or `Http1AndHttp2` on the server. Azure Container Apps is not covered by this finding. |
| RR-hosts-03 | Violation | Only `ingress-resource.cs:327-334` reads the passkey domain, and an app without the ingress does not have that file. Fix: read it in `web-server-resource.cs`. Keep the two list positions apart so neither host overwrites the other. |
| RR-hosts-04 | Violation | No path stores the current time after construction. The only caller is a test. Fix: delete `DateTimeService`, `IDateTimeService`, and that test. |
| RR-hosts-08 | Opportunity | `http-api-service.cs:62-89` reports its own timeout as a user cancel and lets connection failures escape. Fix: return a problem for a connection failure, tell a timeout from a cancel, and set the token on each request. The kept-token part is constructed. |
| RR-analyzers-01 | Violation | Constructed. The server route keeps `:string`, which ASP.NET does not know, and every routed request then fails. Fix: drop `:string` in `ServerTemplate`, or reject it in TWA0051. `route-grammar.md:35` must change with it. |
| RR-analyzers-02 | Violation | `agent-id-reference-analyzer.cs:35` and the pinned `TimeWarp.SourceGenerators` package both use TWA0055. Fix: renumber this repository's rule to TWA0058, the next free id. |
| RR-analyzers-04 | Violation | Constructed. The file name uses only the class name, and one failure ends the loop. Fix: put the namespace in the name and move the `catch` into the loop. The typed-id converter needs its type name changed, not its file name. |
| RR-analyzers-06 | Violation | Constructed. TWE003 compares raw route text. Fix: group by shape key and verb. Keep the verb, or a GET and a POST would be reported as a conflict. Pages need the same check across pages. |
| RR-analyzers-07 | Violation | Constructed. TWA0002 stops at `NotEmpty` and never reads a later `When` or `Unless`. Fix: skip a chain that has either. A `When` block around the rule is a further gap this does not cover. |
| RR-analyzers-11 | Opportunity | The rule walks every referenced assembly to find `PermissionIds`. Fix: use `GetPairedContractAssemblies`, which the same rule already uses. The build time saved is unmeasured. |
| RR-slices-01 | Violation | The remove check and the delete are separate, so a submit between them loses a filed file. Fix: one conditional delete on id, owner, and no item, and delete the bytes only when a row went. The form cannot cause this alone; an agent call can. |
| RR-slices-02 | Violation | The retry policy replays a save whose reply was lost, and the callers report a failure. Fix: treat this call's own stored row or entry as success. The Design sentence that a single save needs nothing must change. Read from code; no connection was dropped. |
| RR-slices-03 | Violation | `ef-profile-store-infrastructure.cs:98-125` does not catch `DbUpdateConcurrencyException`. Fix: reload and save once more, or return 409 as settings do. Two avatar deletes at once fail the same way. |
| RR-slices-04 | Violation | Constructed. Both mail steps let `OperationCanceledException` out, which is also what an `HttpClient` timeout throws. Fix: remove the filter at both sites. No sender that can time out ships today. |
| RR-slices-06 | Opportunity | Constructed. The endpoint is anonymous and accepts any non-empty name. Fix: a length limit and a name pattern that still accepts the names the SPA sends, plus a rate limit. The metrics library stops at 2000 series; the logs have no limit. |
| RR-template-01 | Violation | The pack has no `.config/dotnet-tools.json`, so `dev db init` cannot find `dotnet-ef`, and `dev run`, publish, and deploy then refuse. Fix: pack a manifest that pins `dotnet-ef`, and run the smoke app where this repository's manifest cannot be found. |
| RR-template-02 | Violation | `source/Directory.Build.props:24-29` ships this repository's URLs, author, and license, and generated apps publish them. Fix: template parameters for the URLs and the license, named in `tw-architecture-start`. Keep the failure on a missing URL. |
| RR-template-03 | Opportunity | Pull request 885 changed a shipped file and ran no template smoke. Fix: complete the two trigger lists and delete the six excludes that match nothing packed. Skill-only and kanban-only changes must stay out. |
| RR-template-04 | Opportunity | Drift. Shipped skills name files and commands that the template removes. Fix: mark or move those passages. `goldens/ingress/` does ship, so the miss is `goldens/domain-model/`. `tw-dev-cli` is corrected in timewarp-flow first. |
| RR-template-06 | Opportunity | Twenty pins and six outdated comments ship to every app. Fix: put the pins in a `templateRepository` region and remove version numbers from the comments. Keep the limits the comments explain. |
| RR-template-08 | Opportunity | Drift. Four documents name a wrong path, a weekly run nobody starts, one class model where 13 exist, and an old version. Fix: edit the documents. |
| RR-spa-app-01 | Violation | `relay-chat-client.cs:226-235` keeps only the last tool result. Fix: send one tool turn per result. The contract does not change. How a provider reacts to the bad request was not run. |
| RR-spa-app-03 | Violation | Two handlers close the panel without resetting the edit mode, and WebMCP still reads that mode. Fix: one shared close method that does all four resets. |
| RR-spa-app-04 | Violation | `AskAnswerBar.razor:64-80` takes the first text block, not the last. Fix: walk the blocks from the end. |
| RR-spa-app-06 | Opportunity | `DefaultApiHandler.HandleError` shows a message bar, and both agent callers still report `Completed: true`. Fix: record the problem for that call and return `Completed: false` with its text. An empty result does not mean refusal. Also return the reason when Ask cannot bind arguments. |
| RR-spa-app-07 | Opportunity | The credential only copies rights the live checks already enforce, and it expires at midnight UTC. Fix: delete it with its issuer, checks, and status. A smaller choice is to keep only an expiry for Ask. |
| RR-spa-app-09 | Opportunity | Five members have only test callers or none. Fix: delete them, pass the edit mode from the tests, and call `FormDirtyFlip` from `FormPrefillScope`. |
| RR-spa-core-02 | Violation | `page-surface.ts:78,91` reads native buttons and inputs, and the pages use Fluent ones. Fix: treat `FLUENT-BUTTON` as a button, and read field names from the Fluent input hosts. |
| RR-spa-core-04 | Violation | `Drawer.razor:92-116` can bind twice while the script loads. Fix: keep one bind task that later renders await, and clear it if it fails. |
| RR-spa-core-05 | Violation | Constructed. Markdig throws at 128 nested levels and nothing catches it. Fix: catch it in `SafeMarkdownPolicy.Parse` and return one plain paragraph. |
| RR-spa-core-09 | Opportunity | Two methods in `passkey-ceremony-client.cs:135-251` read the same five fields. Fix: one private method. Keep the two completing commands separate. |
| RR-spa-features-04 | Violation | `ProfilePage.razor` copies the profile only on load, Cancel, and Save. Fix: replace a clean form when the stored profile changes, as the Authentication and AI pages do. |
| RR-spa-features-05 | Violation | `role-state.update-role.cs:74-80` stores the snapshot of a different role. Fix: leave the snapshot alone when the ids differ. |
| RR-spa-features-07 | Violation | The page disposes a connection that lives for the whole session. Fix: disconnect on leave, or let the page own its connection. It closes without a fix if the developer chat is removed. |
| RR-spa-features-08 | Violation | Save and Send reply stay enabled, and the second request is sent after the first. Fix: disable both while their action runs, as `RoleDetailPage` does. |
| RR-dev-cli-01 | Violation | `entra-setup-secrets-step.cs:138-157` stores the client id before the secret. Fix: store the secret first and the client id last, so an interrupted run is retried. |
| RR-dev-cli-05 | Opportunity | The 74 calls repeat the library's default. Fix: delete them. Nine more files outside `tools/dev-cli` have the same call. |
| RR-dev-cli-06 | Opportunity | Four parsers read the same text, and one does not trim. Fix: one reader over `dotnet user-secrets list --json`. No wrong result was shown for a current secret. |
| RR-dev-cli-10 | Opportunity | The name `TimeWarp Architecture Dev` survives generation, so two apps in one tenant share a registration. Fix: build the default from `TimeWarp.Architecture`, and drop the old name from the generated app's lookup only. |
| RR-tests-02 | Violation | `DockerUnavailableException` is not in the filter, and a printed `[SKIP]` counts as passed. Fix: delete the return-as-success branches so a missing database fails with a clear message. Jaribu has no result for a skip decided inside a test. |
| RR-tests-05 | Opportunity | 61 files start the Api server and none uses it. Fix: call `CreateWebAsync`. Keep `CreateWebWithApiAsync` for the factory test. The time saved is unmeasured. |
| RR-tests-07 | Opportunity | Only the principal store runs one case list on both stores. Fix: the same shape for links and roles first, where the stores already differ (RR-authz-03). |
| RR-tests-08 | Opportunity | Four copies of the session cookie steps, and many copied fakes. Fix: use `CredentialCeremonyHelpers`, and add one SPA service builder and one virtual authenticator helper. |
| RR-tests-09 | Opportunity | One test asserts `true`, one success test never uses HTTP, and three `AzureAd` sections have no reader. Fix: delete them and make the success test call the endpoint. Keep `Handle_Emits`. Search for the section, because `thefreezeteam` is also a live link. |
| RR-tests-10 | Opportunity | No gate compiles or runs the sandbox runfile. Fix: move what only it proves into `template-smoke` or `architecture-start-tests` and delete it, or compile it in `dev build` and run it on a schedule. |
| RR-tests-12 | Opportunity | Drift. CI does trust the certificate, and the shared client always sends `dummy-token`. Fix: correct the three notes and make the default token null. |
| RR-x-02 | Violation | The same replay as RR-slices-02 in the account, role, link, and settings stores. A lost reply on the first passkey can also leave the site with no administrator. Fix: one helper shared with RR-slices-02. |
| RR-x-06 | Violation | Constructed. Nothing refuses a NUL in feedback, role, or profile text, and Postgres does. Fix: one shared rule on the free-text contracts, so the caller gets a 400. |
| RR-x-07 | Violation | Constructed. The route generator does not encode text values. Fix: emit `Uri.EscapeDataString` around string values only. |
| RR-x-08 | Violation | Constructed. `page-collector.cs:105` drops a page whose first route is a constant, with no message. Fix: report TWE011 and return a failed model. |
| RR-x-09 | Opportunity | Constructed. `superhero-service-server.cs:60-74` loops as many times as the caller asks. Fix: cap the count and test the cap, or delete the sample. |

## Rejected

### RR-authz-08

**Verdict: Reject.** Challenge: `challenge/round-1/rr-authz-08.md` (Refute).

The finding said that no source decides whether a linked agent may edit a role its human holds. A source does decide it. The Design
region in `source/container-apps/web/features/authorization/delegation-rules-contracts.cs` (task 634) lists what an agent can never
change: the rights of the actor or the subject, and "a role the actor holds". It also says that the administrator chooses whether a grant
includes role management. The human's roles are left out of that list. The behavior is therefore allowed, and the question for the owner
in `synthesis.md` is closed.

### RR-slices-05

**Verdict: Reject.** Challenge: `challenge/round-1/rr-slices-05.md` (Refute).

The finding needs a settings file in the migration tool's working folder. The factory
(`source/container-apps/web/platform/postgres/postgres-db-context-design-time-factory-infrastructure.cs:46-50`) sets no base path, so
.NET looks for the files beside the running tool and not in the working folder. The tool, `ef.dll` 11.0.1, contains no text that changes
that base folder. The committed settings files also hold no `ConnectionStrings:postgres-db` value. The tool was not run.

### RR-spa-features-12

**Verdict: Reject.** Challenge: `challenge/round-1/rr-spa-features-12.md` (Refute).

The finding needs a passkey prompt left open for more than 5 minutes. The server sets the prompt's time limit to 60 seconds
(`source/libraries/timewarp-identity/ceremonies/webauthn/webauthn-authentication.cs:51`). When the prompt ends, the page reports that the
passkey step failed and keeps both choices, so the "Session expired" text is not reached. The challenger puts Chrome's minimum at 3
minutes, still under 5. That browser limit was not tested here.

## Escalated: unverified corrections

**Verdict: Escalate** for every row. Reason: `human`, a missing reviewer. The corrected claim has had no independent challenge.

- The corrected claim is in `challenge/round-1/<id>.md` (the finding ID in lowercase) (Revise). Use that text, not the original one.
- Settled by: a round 2 challenge of that text by a reviewer that neither raised nor corrected the finding.
- Effect now: no accepted task may rest on these findings. Recommendations may list them separately as unverified.

| Finding | Kind | What the challenger changed |
|---------|------|------|
| RR-identity-07 | Violation | The race needs an add already in flight and a merge started by the other account, not two sessions of the retired one. |
| RR-identity-08 | Opportunity | Two handlers share the full steps; the merge handler shares them only up to verification. |
| RR-identity-09 | Opportunity | Still an evidence gap, but it covers the passkey audience and the tenant check only. Turning sign-in off is a different switch. |
| RR-identity-10 | Opportunity | Four methods match. The authenticate step differs on purpose and must not be merged. |
| RR-identity-11 | Opportunity | A closed list of reasons for the refusals the stores make today. "Principal retired" waits for RR-identity-07. |
| RR-identity-12 | Opportunity | Nine stores use two different text searches. One helper should test the Postgres error code. |
| RR-identity-13 | Opportunity | The port is also closed by private constructors and by an assembly name a generated app must keep. |
| RR-authz-01 | Violation | The merge in RR-identity-01 does not itself trigger this check. It needs two administrators, an agent holding the role, or two requests at once. |
| RR-authz-02 | Violation | The unreadable key is the main case. A storage failure reaches the site key only when the later site read succeeds. |
| RR-authz-04 | Opportunity | Custom roles store grants that never apply. The challenger lists what removal and completion each need. |
| RR-payment-04 | Violation | The loser gets a 500 where the design wants 402 or 503. The debit after a settle can fail the same way. |
| RR-payment-05 | Violation | A connection failure and a settle reply with no verdict need separate outcomes. |
| RR-payment-06 | Violation | The cap counts every session held, finished ones included. The outside calls need a signature and checkout set to ready. |
| RR-payment-09 | Opportunity | The fix differs by store: accept a late but settled payment only where references are stored in the database. |
| RR-payment-12 | Opportunity | Three outcome records and one response helper. The three option sections stay separate. |
| RR-payment-14 | Opportunity | Only the Design region is wrong. The walkthrough is dropped from the finding. |
| RR-hosts-07 | Opportunity | The two ingress builders already share their prefixes. What is left is one dead route to delete. |
| RR-hosts-09 | Opportunity | The app's routes in the package are real; a stripped app is constructed. |
| RR-hosts-10 | Opportunity | One unused policy to delete. The id clash is constructed. |
| RR-hosts-11 | Opportunity | A longer list of deletions, with several items the raiser named that must stay. |
| RR-hosts-12 | Opportunity | Two sentences to edit. The converter must not be registered. |
| RR-analyzers-03 | Violation | Constructed. Calls fail only when the generated constraint cannot accept the value. |
| RR-analyzers-05 | Violation | Constructed. The fix is to emit both `Policies` and `Roles`, not to remove `Roles`. |
| RR-analyzers-08 | Violation | An Opportunity, not a Violation: report `NonBlank` outside a value object instead of enforcing it. |
| RR-analyzers-09 | Opportunity | A slightly different field list, and two fields that must still be read. |
| RR-analyzers-10 | Opportunity | Three copies to remove. The checks that look alike but differ stay separate. |
| RR-analyzers-12 | Opportunity | Five notes to correct, and one test that every help link exists. |
| RR-slices-07 | Opportunity | Task 273 already forbids a live mail provider until addresses are verified or sending is limited, so this is not a gap in intent. |
| RR-slices-08 | Opportunity | Needs a cap per account. The address-based limiter cannot supply the account. |
| RR-slices-09 | Opportunity | The lists read the body and the thread. The cost is a hypothesis. |
| RR-slices-10 | Opportunity | One shared apply method for the profile and one helper for five settings saves. Two profile races must stay separate. |
| RR-slices-12 | Opportunity | The to-do half stands. The attachment methods hold a rule the store does not keep, so deleting them loses it. |
| RR-template-05 | Opportunity | The deploy on release has no CI check. The fix applies to the release event only. |
| RR-template-07 | Opportunity | A shorter list. Several files the raiser named are in use. |
| RR-spa-app-02 | Violation | A committed transcript over the limit is stuck. An oversized tool result fails only its own turn. |
| RR-spa-app-05 | Violation | A feedback call and a screenshot call can mix. Two feedback calls cannot. |
| RR-spa-app-08 | Violation | Both triggers stand. The fix is to delete the two navigations. |
| RR-spa-core-01 | Violation | Limited to the browser-side session provider. |
| RR-spa-core-03 | Violation | Feedback gets the picture only through "Attach capture", not "Capture this page". |
| RR-spa-core-06 | Violation | Only another action on the same state causes it, not a published notification. |
| RR-spa-core-07 | Opportunity | The host name does not reach the bar. Some messages written for people must stay. |
| RR-spa-core-08 | Opportunity | The deletion list changed: `BaseAuthApiService` stays and more files go. |
| RR-spa-core-10 | Opportunity | A different set of sentences to correct. |
| RR-spa-features-01 | Violation | Copying the admin page's fix does not cover a thrown network error, which the admin page also has. |
| RR-spa-features-02 | Violation | The fix differs for each of the two forms. |
| RR-spa-features-03 | Violation | Four forms and the clear action are affected. The flag the raiser suggested does not cover every case. |
| RR-spa-features-09 | Violation | Adds a stored permission the person no longer holds. |
| RR-spa-features-11 | Violation | Applies when the list has never loaded. A loaded list must not be cleared. |
| RR-spa-features-14 | Violation | The only path found is the developer Passkeys page. |
| RR-spa-features-15 | Opportunity | The calls run one after another, so the cost is extra requests, not a race. |
| RR-spa-features-16 | Opportunity | Only the snapshot merge is shared. The chat target and settings copies differ on purpose. |
| RR-spa-features-17 | Opportunity | The weather page stays; the module that registers nothing goes. |
| RR-dev-cli-02 | Violation | The secret is dropped, but sign-in is not wired on any target today, so nothing fails yet. |
| RR-dev-cli-03 | Opportunity | Two separate stops: no vault role, and no resource group. |
| RR-dev-cli-04 | Opportunity | One running project from elsewhere is enough. It should be refused. |
| RR-dev-cli-07 | Opportunity | Four repeated facts and one CI prefix that matches nothing. |
| RR-dev-cli-08 | Violation | Constructed. `--no-renames` fixes the class check but not a push the path filter drops. |
| RR-dev-cli-09 | Violation | Limited to `aca` and `aca-neon` without the ingress. The `--mode` part is constructed. |
| RR-tests-01 | Violation | The two tests never run, but other tests already cover most of what they check. One check is unguarded. |
| RR-tests-03 | Violation | Which server's settings win was not established. |
| RR-tests-04 | Opportunity | The start state is an empty history table, not a fully empty database. |
| RR-tests-06 | Opportunity | About ten containers in one suite, not one per class everywhere. One helper must offer three start states. |
| RR-tests-11 | Opportunity | Delete the two unmapped services instead of testing them. |
| RR-x-01 | Opportunity | An Opportunity: one result per call. Page use needs a change in `TimeWarp.State`. |
| RR-x-03 | Opportunity | Adds a list of missing routes and separates limits by address from limits by account. |
| RR-x-04 | Opportunity | Not one JSON bug. Each parser is fixed in place and one test per library guards them. |
| RR-x-05 | Opportunity | A single search for "timewarp" would miss the author, the license, and `thefreezeteam`. |

## Settled in drift pass 1

`disposition-drift-1.md` stays in force for these five and is not repeated here.

| Finding | Verdict | Since then |
|---------|---------|------------|
| RR-authz-03 | Revise | Round 2 upheld the corrected text (`challenge/round-2/rr-authz-03.md`), so it is verified and ready for a task |
| RR-hosts-05 | Accept | the owner still has to choose open or closed |
| RR-hosts-06 | Accept | nothing new |
| RR-slices-11 | Escalate | still open; see below |
| RR-slices-13 | Reject | nothing new |

## Merged

RR-authz-05 follows RR-identity-06 (Accept). RR-spa-features-13 follows RR-identity-03 (Accept). RR-spa-features-06 follows
RR-spa-app-08 (unverified). RR-spa-features-10 follows RR-spa-features-02 (unverified).

## Open decisions

None of these stops the review. No debate or ballot was set up, because the host does not wait for one.

| Finding | Question for the owner | Recommendation | Effect until answered |
|---------|------------------------|----------------|-----------------------|
| RR-hosts-05 | Should the chat hub be closed or open? | closed, with the page's access rule | its task waits |
| RR-slices-11 | Split the assistant settings out of the identity package, or keep one row? | keep one row | no task |
| RR-payment-11 | May someone other than the payer claim a public transfer? | record the limit in the Design region now; require the payer's signature before real money is taken this way | its task waits |

RR-identity-09 and RR-authz-04 also hold a question for the owner. Both are unverified, so the question can wait until their claims are
checked. RR-hosts-07 and RR-slices-07 no longer hold one: the challenger found a recorded answer for each.

## Notes for recommendations

- **Last administrator.** RR-identity-01 is accepted and RR-authz-01 is not verified. A task for the first alone still leaves ways to
  lose the last administrator. Say so in the task.
- **Agent results.** RR-spa-app-06 can be fixed alone. Its best place to store the result comes from RR-spa-app-05 and RR-x-01, which are
  unverified.
- **Untrusted input.** RR-identity-04, RR-identity-05, RR-identity-06, and RR-payment-10 can each be fixed in place. The shared test
  comes from RR-x-04, which is unverified.
- **Rate limits.** RR-payment-07, RR-slices-06, and RR-authz-07 stand alone. The marker on each endpoint comes from RR-x-03, which is
  unverified.
- **Route text.** RR-analyzers-01, RR-analyzers-06, RR-x-07, and RR-x-08 have their own fixes. The single parser comes from
  RR-analyzers-03, which is unverified.
- **Store tests first.** RR-tests-07 should come before RR-authz-03, RR-slices-02, RR-slices-03, and RR-x-02, because it proves them.
- **Samples.** Removing the developer chat closes RR-hosts-05 and RR-spa-features-07. Removing the superhero sample closes RR-hosts-02
  and RR-x-09.

Status: complete
