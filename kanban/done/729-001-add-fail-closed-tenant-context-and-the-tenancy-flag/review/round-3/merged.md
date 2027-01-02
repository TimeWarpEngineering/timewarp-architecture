# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 3db70460e99beaab7a8c9c9312f9d51fadf7068c..1fa8736f3d6f7b3279b62fcb77ddc005d711c661
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/web-server-authentication.cs:106

Violation, fixed in round 2. The identity-session and antiforgery cookies took the tenant PathBase as their path. Both now set Cookie.Path to "/", and an integration test covers registration through /o/alpha, the session at the root, and sign-out. The round 3 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/fast-endpoint-emitter.cs:62

Violation, fixed in round 2. Generated contract endpoints could not carry the tenant marker. [EndpointTenant] now emits TenantEndpointAttribute metadata, with generator and HTTP tests. The round 3 delta does not touch this code.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.sign-in-with-passkey.cs:81

Opportunity, now fixed. Every site listed in round 2 joins the document base. Passkey sign-in, account creation (including the /Settings default), RedirectToLogin, both Microsoft 365 choice completions, OpenNewRole and the sign-out fallback pass the path through NavigationMatch.AppPath. The Microsoft 365 challenges apply it to the return path only, so the /api route stays at the origin. web-mcp-page-load.ts resolves a root path against the base and leaves a prefixed path alone. The fix also moved browser-sent passkey and Entra completion calls to the origin root. Handler tests with base http://localhost/o/alpha/ cover login redirect, passkey sign-in, account creation, both challenges and OpenNewRole. Results states that a successful sign-out ends at the platform /Login, and why.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/tenancy-tests.cs:132

Opportunity, fixed in round 2. Real DPoP proofs on the web and api hosts now test bound, unbound and conflicting grants. The round 3 delta does not weaken these tests.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: AGENTS.md:52

Opportunity (documentation drift), fixed in round 2. The AGENTS.md row points to tw-tenancy for the template flag and implementation status. Unchanged in round 3.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/configuration/brand-theme-script.cs:9

Opportunity, fixed in round 2. The Design text says plainly which pages write theme storage. Unchanged in round 3.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/729-001-add-fail-closed-tenant-context-and-the-tenancy-flag/work.md:58

Opportunity, now fixed. Results records a fix pass 3 run of `./bin/dev template-smoke --matrix` that passed all nine variants on the corrected tree. The first run failed with IDE0005 in seven variants without tenancy. The three imports in web-server-integration-tests/global-usings.cs are now inside #if (tenancy), and the project defines tenancy only in the template repository, so generated apps do not carry the symbol.

### M8 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:162

Opportunity. Two server-side refusal paths still leave the tenant base. (1) EntraTicketHttp.RedirectLinkFailure and the merge redirect at line 120 go to /Settings?link=..., even when the stored return path is /o/alpha/Settings. (2) AccountLockCircuitHandler (account-lock-circuit-handler-server.cs:31) navigates to /Login. Trigger: link Microsoft 365 from a tenant Settings page and get refused or asked to confirm a merge, or have the account locked while a tenant page is open. Impact: the user sees the message or sign-in form on the platform shell. The pages work, a confirmed merge returns to the tenant Settings page, and no tenant data is shown. Fix: build the link result URL from the sanitized return path, and pass /Login through NavigationMatch.AppPath in the circuit handler. Recurrence: an analyzer that flags NavigateTo on a root path outside AppPath would catch the second. Wontfix on this task: neither path can occur until a tenant directory resolves slugs, which this task does not add, and the effect is cosmetic. Follow up with 729-002 or 729-004. Recorded in review/disposition.md.

## Evidence

- app.png
- nav-menu.png
- web-mcp-page-load.png

## Reviewer summary

Round 3 review of task 729-001 at 1fa8736f3. I read the fix commit b19b368ba and the updated Results. No findings are open, so the review is done.

- M3 is fixed. Passkey sign-in, account creation, the login redirect, Microsoft 365 return paths, the new-role page, the sign-out fallback and the page-load navigate tool all stay under /o/{slug}/. Passkey completion calls go to the origin root. New tests cover the main sign-in cases and the new-role page.
- M7 is fixed. The nine-variant template smoke is recorded as rerun and passing on the corrected tree. Its first run caught unused imports in seven variants without tenancy, and the fix for that is in this commit.
- M8 is a new nit, marked wontfix. A refused or merge-pending Microsoft 365 link, and the redirect for a locked account, still end at the platform /Settings and /Login. Both pages work and show no tenant data. Neither path can occur until a tenant directory exists, which this task does not add. Nobody has filed it on another card; 729-002 or 729-004 is the natural place for it.

The disposition is accepted-exceptions. I wrote it to review/disposition.md and added a round 3 line to work.md.

I did not run the build, tests, audit or template smoke, and I ran no targeted checks. The screenshots look right as product pages, but they show only the platform shell because no tenant directory exists yet. The tenant behavior therefore rests on the integration tests and a simulated document base.

The implementer's restatement matches the task, so there is no misread to record. One known limit is unchanged: the gRPC server registers no authentication, so every marked gRPC endpoint is denied for now.
