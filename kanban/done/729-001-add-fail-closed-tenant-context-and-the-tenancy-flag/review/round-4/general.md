# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 6a86364bb2e6c837031cff4b79e9051dcf0023f1..528f20eed267b3772b1123c3e017de4cd6a99498
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/web-server-authentication.cs:106

Violation, fixed in round 2. The identity-session and antiforgery cookies took the tenant PathBase as their path. Both now set Cookie.Path to "/", with an integration test. The round 4 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/fast-endpoint-emitter.cs:62

Violation, fixed in round 2. Generated contract endpoints could not carry the tenant marker. [EndpointTenant] now emits TenantEndpointAttribute metadata, with generator and HTTP tests. The round 4 delta does not touch this code.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.sign-in-with-passkey.cs:81

Opportunity, fixed in round 3. Direct navigation after sign-in, account creation, login redirect, Microsoft 365 returns, the new-role page, the sign-out fallback and the page-load navigate tool keep the document base, and API calls stay at the origin. The round 4 delta does not touch this code.

### M4 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/tenancy-tests.cs:132

Opportunity, fixed in round 2. Real DPoP proofs on the web and api hosts test bound, unbound and conflicting grants. The round 4 delta does not touch these tests.

### M5 — Severity: suggestion — Status: fixed

- Location: AGENTS.md:52

Opportunity (documentation drift), fixed in round 2. The AGENTS.md row points to tw-tenancy for the template flag and implementation status. Unchanged in round 4.

### M6 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/configuration/brand-theme-script.cs:9

Opportunity, fixed in round 2. The Design text says plainly which pages write theme storage. Unchanged in round 4.

### M7 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/729-001-add-fail-closed-tenant-context-and-the-tenancy-flag/work.md:75

Opportunity, fixed in round 3. Results records a nine-variant template smoke that passed after fix pass 3. Fix pass 4 changes template.json only by adding the SYNC_TENANCY replacement token, which appears only in the sync baseline. The recorded sync test generates apps from that changed definition with tenancy on and off, so this does not reopen.

### M8 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:162

Opportunity. A refused or merge-pending Microsoft 365 link and the locked-account redirect (account-lock-circuit-handler-server.cs:31) still end at the platform /Settings and /Login. Impact: the user sees the message or sign-in form on the platform shell, and no tenant data is shown. Fix: build the link result URL from the sanitized return path, and pass /Login through NavigationMatch.AppPath in the circuit handler. Wontfix on this task: neither path can occur until a tenant directory resolves slugs, which this task does not add, and the effect is cosmetic. Follow up with 729-002 or 729-004. Recorded in review/disposition.md. Unchanged in round 4.

### M9 — Severity: nit — Status: wontfix

- Location: skills/tw-architecture-start/SKILL.md:77

Opportunity (documentation drift). The skill lists five flags and says every flag defaults to true, citing template.json. That file now has a sixth flag, tenancy, which defaults to false. Trigger (produced): an agent starts a new app with this skill. Impact: the person is never told that tenancy exists, although the skill says a missing feature must be ported by hand or the app generated again. The command in the skill still generates a correct single-tenant app. Fix: add a --tenancy row with its false default, correct the default sentence and the five-flag wording, and update evals/eval.yaml. Recurrence: a test that compares the skill's flag table with the template.json parameters. Wontfix on this task: a tenancy-on app cannot resolve an organization until 729-002, so offering the flag now would mislead. Follow up in 729-002. Recorded in review/disposition.md.

## Reviewer notes

Reviewed the delta since round 3: fix commit 121694fb6, the kanban commits around it, and the updated Results. Read the failed log of CI run 53289762496 and matched each failure to its fix.

Conformance: the failure was PK010 refusing AspireServiceDefaults -> Identity at aspire-service-defaults.csproj:9. The package model is an allow-list, so a new edge needs an entry with a basis. The added entry uses PlatformBasis, which covers apps consuming platform libraries and is already used for Identity elsewhere. The edge is real, sits inside the tenancy region of the project file, and is explained in work.md. No refusal was removed, so this is a declared change and not a weakened check.

Upgrade tool: followed the inputs through read, generate, plan and baseline write. A release without the tenancy symbol uses the five older flags. A release with it needs a recorded value, except as an upgrade target, where a missing value becomes false. A current baseline missing the value is refused, and so is an unknown future parameter. The input count check catches a generated baseline with extra or missing keys. The version in sync.csproj matches both launcher pins, which the pack also enforces. The test's future-release case now uses a made-up option because tenancy is supported, so it still tests the refusal. sync.md describes the new input.

The earlier fixes are untouched. One documentation gap outside the fix commit is recorded as M9, a wontfix nit. The goal restatement matches the task, and the recorded validation covers this change.

Screenshots: app.png shows the anonymous Home page with a matching title, breadcrumb and highlighted menu item, and readable cards. nav-menu.png shows the Site map page with a fitting subtitle, a correct breadcrumb and links grouped by section. Titles, placement and copy are fine on both. Neither shows a tenant page, because the live directory is empty.
