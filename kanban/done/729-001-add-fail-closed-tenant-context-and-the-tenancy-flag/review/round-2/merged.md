# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c78920d61e168d2e246b06d6eb3de5fe93091268..3db70460e99beaab7a8c9c9312f9d51fadf7068c
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 2 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/web-server-authentication.cs:106

Violation, now fixed. The identity-session and antiforgery cookies took the tenant PathBase as their path. Both now set Cookie.Path to "/". The new integration test registers a passkey through /o/alpha, asserts path=/ on both cookies, reads the session at the root, signs out at the root, and then gets a login challenge on the tenant page.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/fast-endpoint-emitter.cs:62

Violation, now fixed. Generated contract endpoints could not carry the tenant marker. [EndpointTenant] is now read into EndpointEmitModel (equality and hash included), and the emitter writes Description(d => d.WithMetadata(new TenantEndpointAttribute())). Targeted check: `ilspycmd -t FastEndpoints.EndpointDefinition` on FastEndpoints 9.0.0, run because a replacing Description call would silently drop the marker on tagged endpoints. It combines delegates, so the marker and WithTags both apply. The type name resolves from the enclosing TimeWarp.Architecture namespace. The generator test covers marked and unmarked contracts, and the HTTP test covers 403 and 200 on generated endpoints, with the marker added by the test host.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.sign-in-with-passkey.cs:81

Opportunity, partly fixed. NavMenu, RouteLink, the ChangeRoute pipeline and the server login challenge now keep /o/{slug}/. Code that navigates without ChangeRoute still leaves it, although Results says tenant links and login redirects keep the document base. Trigger (produced once a directory resolves a slug): open /o/alpha/, choose Sign in on Home, which opens /o/alpha/Login with no returnUrl, then sign in with a passkey. GetSafeReturnUrl gives "/", and NavigateTo("/", forceLoad: true) loads the platform home page. Remaining sites: (1) sign-in-state.sign-in-with-passkey.cs:81. (2) sign-in-state.create-account-with-passkey.cs:88, including the /Settings default. (3) sign-in-state.redirect-to-login.cs:33. RedirectToLogin.razor strips the base from the return path, and the handler then loads the bare /Login, so an interactive NotAuthorized loses the tenant twice. (4) The Microsoft 365 return paths: the sign-in handler, and ReturnPath in credentials-state.link-microsoft-365.cs. (5) role-state.open-new-role.cs:33, where ToAbsoluteUri on a root path drops the base. (6) web-mcp-page-load.ts, where new URL("/Settings", document.baseURI) drops the base. (7) The sign-out fallback in profile-state.sign-out.cs:128. A return path built by stripping the base (command palette Sign in row, Ask panel sign-in) also ends at a platform path through sites 1 and 2. Impact: the user signs in from a tenant page and lands on the platform shell, with the platform brand, theme behavior and draft keys, and no message. Fix: pass the final app path through NavigationMatch.AppPath at each NavigateTo, and apply it to the return path given to ChallengeEntra.GetRoute, not to the /api route itself. Do the same base join in web-mcp-page-load.ts. AppPath already leaves a prefixed path alone. If sign-out is meant to end at the platform /Login, say so in Results. Recurrence: handler tests with base http://localhost/o/alpha/ for passkey sign-in with no returnUrl, account creation, RedirectToLogin and OpenNewRole. An analyzer that flags NavigateTo on a root-absolute path outside one helper would prevent repeats.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/tenancy-tests.cs:132

Opportunity, now fixed. No test reached the grant wiring in the two agent-token handlers. GeneratedEndpoints_Should_UseValidatedAgentGrantOnEachHost now sends real DPoP proofs to the web and api hosts. It asserts 200 with the bound organization, 403 for an unbound grant even with a header the membership stub accepts, and 403 for a conflicting header. Removing BindGrant from either handler would fail it.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: AGENTS.md:52

Opportunity (documentation drift), now fixed. The AGENTS.md row points to tw-tenancy for the template flag and implementation status instead of saying the flag has not landed. The merge with origin/master kept this row and master's new audit trail row.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/configuration/brand-theme-script.cs:9

Opportunity, now fixed. The Design text is now two clear sentences: platform pages merge color, exact and base without writing mode, and tenant pages read the stored mode and write nothing to localStorage.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/729-001-add-fail-closed-tenant-context-and-the-tenancy-flag/work.md

Opportunity. The recorded template smoke does not cover the fix pass. Results says the nine-variant `dev template-smoke --matrix` run belongs to the initial implementation, before this fix pass. The fix pass then changed template output: web-spa navigation, web-server authentication, test global usings, and about 165 lines in tenancy-tests.cs with new #if (api) branches. It also changed the endpoint generator and added EndpointTenantAttribute to the attributes project. AGENTS.md asks for template smoke when template output changes, and --matrix for #if flag changes. Trigger (produced): generate an app with --tenancy true from this commit. tenancy-tests.cs ships only in that variant, and the pull request gate builds only SmokeDefault and SmokeNoPostgres. Impact: a break in the generated tenancy app, or an import problem in a variant without tenancy, would first show in the nightly run after merge. The first implementation pass already hit one such import problem. Fix: after the M3 changes, rerun `./bin/dev template-smoke --matrix` and record the result for the fixed commit under How to validate. Recurrence: none needed beyond the existing rule; adding SmokeTenancy to the pull request gate would enforce it.

## Evidence

- app.png
- nav-menu.png

## Reviewer summary

Round 2 review of task 729-001 at 3db70460e. I read the fix commit 9fad78d2e, the conflict merge 2db487662 (hand-resolved only in AGENTS.md and work.md), and the recorded Results.

Five of the six round 1 findings are fixed: M1 (cookie paths), M2 (tenant marker on generated contracts), M4 (agent-token handler tests), M5 (AGENTS.md row) and M6 (Design comment).

Two suggestions are open, so the walk needs another fix pass:
- M3 is partly fixed. Menu links, RouteLink, ChangeRoute and the server login challenge now keep /o/{slug}/. Handlers that call NavigateTo directly do not. The ordinary case is Home, Sign in, passkey: the user lands on the platform home page instead of the tenant page.
- M7 is new. The recorded template smoke ran before the fix pass, which then changed template output, including the tests that ship only with tenancy on. The pull request gate does not generate the tenancy variant, so nothing recorded covers it.

I did not run the build, tests, audit or template smoke. I ran one targeted check for M2: `ilspycmd -t FastEndpoints.EndpointDefinition` on the FastEndpoints 9.0.0 dll. I needed to know whether a second Description call drops the first. It does not; the calls are combined, so the tenant marker survives on tagged endpoints.

Both screenshots look right as product pages. They show only the platform shell, because no tenant directory exists yet.

The implementer restatement matches the task, so there is no misread to record. I added a round 2 line under Results in work.md.

Known limit, unchanged from round 1: grpc-server registers no authentication, so every marked gRPC endpoint is denied for now.

## Reviewer detail

fix pass needed for open findings M3, M7
