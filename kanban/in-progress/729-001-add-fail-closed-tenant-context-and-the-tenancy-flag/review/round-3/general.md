# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 3db70460e99beaab7a8c9c9312f9d51fadf7068c..1fa8736f3d6f7b3279b62fcb77ddc005d711c661
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/web-server-authentication.cs:106

Violation, fixed in round 2. The identity-session and antiforgery cookies took the tenant PathBase as their path. Both now set Cookie.Path to "/", and an integration test covers registration through /o/alpha, the session at the root, and sign-out. The round 3 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/fast-endpoint-emitter.cs:62

Violation, fixed in round 2. Generated contract endpoints could not carry the tenant marker. [EndpointTenant] now emits TenantEndpointAttribute metadata, with generator and HTTP tests. The round 3 delta does not touch this code.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.sign-in-with-passkey.cs:81

Opportunity, now fixed. Every site listed in round 2 joins the document base. Passkey sign-in, account creation (including the /Settings default), RedirectToLogin, both Microsoft 365 choice completions, OpenNewRole and the sign-out fallback pass the path through NavigationMatch.AppPath. The Microsoft 365 challenges apply it to the return path only, so the /api route stays at the origin. web-mcp-page-load.ts resolves a root path against the base and leaves a prefixed path alone. The fix also moved browser-sent passkey and Entra completion calls to the origin root. Handler tests with base http://localhost/o/alpha/ cover login redirect, passkey sign-in, account creation, both challenges and OpenNewRole. Results states that a successful sign-out ends at the platform /Login, and why.

### M4 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/tenancy-tests.cs:132

Opportunity, fixed in round 2. Real DPoP proofs on the web and api hosts now test bound, unbound and conflicting grants. The round 3 delta does not weaken these tests.

### M5 — Severity: suggestion — Status: fixed

- Location: AGENTS.md:52

Opportunity (documentation drift), fixed in round 2. The AGENTS.md row points to tw-tenancy for the template flag and implementation status. Unchanged in round 3.

### M6 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/configuration/brand-theme-script.cs:9

Opportunity, fixed in round 2. The Design text says plainly which pages write theme storage. Unchanged in round 3.

### M7 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/729-001-add-fail-closed-tenant-context-and-the-tenancy-flag/work.md:58

Opportunity, now fixed. Results records a fix pass 3 run of `./bin/dev template-smoke --matrix` that passed all nine variants on the corrected tree. The first run failed with IDE0005 in seven variants without tenancy. The three imports in web-server-integration-tests/global-usings.cs are now inside #if (tenancy), and the project defines tenancy only in the template repository, so generated apps do not carry the symbol.

### M8 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:162

Opportunity. Two server-side refusal paths still leave the tenant base. (1) EntraTicketHttp.RedirectLinkFailure and the merge redirect at line 120 go to /Settings?link=..., even when the stored return path is /o/alpha/Settings. (2) AccountLockCircuitHandler (account-lock-circuit-handler-server.cs:31) navigates to /Login. Trigger: link Microsoft 365 from a tenant Settings page and get refused or asked to confirm a merge, or have the account locked while a tenant page is open. Impact: the user sees the message or sign-in form on the platform shell. The pages work, a confirmed merge returns to the tenant Settings page, and no tenant data is shown. Fix: build the link result URL from the sanitized return path, and pass /Login through NavigationMatch.AppPath in the circuit handler. Recurrence: an analyzer that flags NavigateTo on a root path outside AppPath would catch the second. Wontfix on this task: neither path can occur until a tenant directory resolves slugs, which this task does not add, and the effect is cosmetic. Follow up with 729-002 or 729-004. Recorded in review/disposition.md.

## Reviewer notes

Reviewed the delta since round 2: fix commit b19b368ba and the updated Results and validation record. Checked M3 and M7 against the code and the record, and confirmed the delta does not undo the earlier fixes.

For navigation, I searched the web app again for every NavigateTo, absolute-URI build, server redirect and root link. All the sites named in M3 now keep the document base, and API calls stay at the origin. AppPath leaves an already prefixed path alone, so Entra destinations are not prefixed twice. Two server-side refusal paths still end at platform pages; that is M8, a nit marked wontfix.

For template output, the tenancy-only imports are guarded, the constant is defined only in the template repository, and the nine-variant smoke is recorded after the fixes. The change to the recording navigation manager in the tests records each navigation before it returns, so it does not weaken any assertion.

The goal restatement matches the task.

Screenshots: app.png shows the anonymous Home page with a matching title, breadcrumb and highlighted menu item, and readable cards. nav-menu.png shows the Site map page with a fitting subtitle, a correct breadcrumb, and links grouped by section. web-mcp-page-load.png shows a centered sign-in card with a clear primary passkey button, Microsoft 365 second, and account creation below a divider. Titles, placement and copy are fine on all three. None shows a tenant page, because the live directory is empty.
