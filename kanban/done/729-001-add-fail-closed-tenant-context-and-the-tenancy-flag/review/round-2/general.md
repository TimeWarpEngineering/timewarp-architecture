# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c78920d61e168d2e246b06d6eb3de5fe93091268..3db70460e99beaab7a8c9c9312f9d51fadf7068c
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/web-server-authentication.cs:106

Violation, now fixed. The identity-session and antiforgery cookies took the tenant PathBase as their path. Both now set Cookie.Path to "/". The new integration test registers a passkey through /o/alpha, asserts path=/ on both cookies, reads the session at the root, signs out at the root, and then gets a login challenge on the tenant page.

### M2 — Severity: bug — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/fast-endpoint-emitter.cs:62

Violation, now fixed. Generated contract endpoints could not carry the tenant marker. [EndpointTenant] is now read into EndpointEmitModel (equality and hash included), and the emitter writes Description(d => d.WithMetadata(new TenantEndpointAttribute())). Targeted check: `ilspycmd -t FastEndpoints.EndpointDefinition` on FastEndpoints 9.0.0, run because a replacing Description call would silently drop the marker on tagged endpoints. It combines delegates, so the marker and WithTags both apply. The type name resolves from the enclosing TimeWarp.Architecture namespace. The generator test covers marked and unmarked contracts, and the HTTP test covers 403 and 200 on generated endpoints, with the marker added by the test host.

### M3 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.sign-in-with-passkey.cs:81

Opportunity, partly fixed. NavMenu, RouteLink, the ChangeRoute pipeline and the server login challenge now keep /o/{slug}/. Code that navigates without ChangeRoute still leaves it, although Results says tenant links and login redirects keep the document base. Trigger (produced once a directory resolves a slug): open /o/alpha/, choose Sign in on Home, which opens /o/alpha/Login with no returnUrl, then sign in with a passkey. GetSafeReturnUrl gives "/", and NavigateTo("/", forceLoad: true) loads the platform home page. Remaining sites: (1) sign-in-state.sign-in-with-passkey.cs:81. (2) sign-in-state.create-account-with-passkey.cs:88, including the /Settings default. (3) sign-in-state.redirect-to-login.cs:33. RedirectToLogin.razor strips the base from the return path, and the handler then loads the bare /Login, so an interactive NotAuthorized loses the tenant twice. (4) The Microsoft 365 return paths: the sign-in handler, and ReturnPath in credentials-state.link-microsoft-365.cs. (5) role-state.open-new-role.cs:33, where ToAbsoluteUri on a root path drops the base. (6) web-mcp-page-load.ts, where new URL("/Settings", document.baseURI) drops the base. (7) The sign-out fallback in profile-state.sign-out.cs:128. A return path built by stripping the base (command palette Sign in row, Ask panel sign-in) also ends at a platform path through sites 1 and 2. Impact: the user signs in from a tenant page and lands on the platform shell, with the platform brand, theme behavior and draft keys, and no message. Fix: pass the final app path through NavigationMatch.AppPath at each NavigateTo, and apply it to the return path given to ChallengeEntra.GetRoute, not to the /api route itself. Do the same base join in web-mcp-page-load.ts. AppPath already leaves a prefixed path alone. If sign-out is meant to end at the platform /Login, say so in Results. Recurrence: handler tests with base http://localhost/o/alpha/ for passkey sign-in with no returnUrl, account creation, RedirectToLogin and OpenNewRole. An analyzer that flags NavigateTo on a root-absolute path outside one helper would prevent repeats.

### M4 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/tenancy-tests.cs:132

Opportunity, now fixed. No test reached the grant wiring in the two agent-token handlers. GeneratedEndpoints_Should_UseValidatedAgentGrantOnEachHost now sends real DPoP proofs to the web and api hosts. It asserts 200 with the bound organization, 403 for an unbound grant even with a header the membership stub accepts, and 403 for a conflicting header. Removing BindGrant from either handler would fail it.

### M5 — Severity: suggestion — Status: fixed

- Location: AGENTS.md:52

Opportunity (documentation drift), now fixed. The AGENTS.md row points to tw-tenancy for the template flag and implementation status instead of saying the flag has not landed. The merge with origin/master kept this row and master's new audit trail row.

### M6 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/configuration/brand-theme-script.cs:9

Opportunity, now fixed. The Design text is now two clear sentences: platform pages merge color, exact and base without writing mode, and tenant pages read the stored mode and write nothing to localStorage.

### M7 — Severity: suggestion — Status: open

- Location: kanban/in-progress/729-001-add-fail-closed-tenant-context-and-the-tenancy-flag/work.md

Opportunity. The recorded template smoke does not cover the fix pass. Results says the nine-variant `dev template-smoke --matrix` run belongs to the initial implementation, before this fix pass. The fix pass then changed template output: web-spa navigation, web-server authentication, test global usings, and about 165 lines in tenancy-tests.cs with new #if (api) branches. It also changed the endpoint generator and added EndpointTenantAttribute to the attributes project. AGENTS.md asks for template smoke when template output changes, and --matrix for #if flag changes. Trigger (produced): generate an app with --tenancy true from this commit. tenancy-tests.cs ships only in that variant, and the pull request gate builds only SmokeDefault and SmokeNoPostgres. Impact: a break in the generated tenancy app, or an import problem in a variant without tenancy, would first show in the nightly run after merge. The first implementation pass already hit one such import problem. Fix: after the M3 changes, rerun `./bin/dev template-smoke --matrix` and record the result for the fixed commit under How to validate. Recurrence: none needed beyond the existing rule; adding SmokeTenancy to the pull request gate would enforce it.

## Reviewer notes

Reviewed the delta since round 1: the fix commit 9fad78d2e, the conflict merge 2db487662, and the updated Results and validation record. Checked each earlier finding against the code and its new tests.

The security-relevant fixes hold. Session and antiforgery cookies cover the whole origin. [EndpointTenant] reaches the emitted endpoint metadata and is not lost when the endpoint also has tags. The real agent-token handlers on both hosts are tested for bound, unbound and conflicting grants.

For navigation, I searched the web app for every NavigateTo, href, redirect and location.assign. The shared link and ChangeRoute paths keep the tenant base, but the direct NavigateTo handlers do not, so M3 stays open with the remaining sites listed. The recorded template smoke predates the fix pass, which is M7.

The merge resolution kept both AGENTS.md rows. The goal restatement matches the task.

Screenshots: app.png shows the anonymous Home page with a matching title, breadcrumb, highlighted menu item and readable cards. nav-menu.png shows the Site map page with a matching title and subtitle, a correct breadcrumb, and Home and Site map links grouped by section. Placement and copy are fine on both. Neither shows a tenant page, which the record explains: the live directory is empty.
