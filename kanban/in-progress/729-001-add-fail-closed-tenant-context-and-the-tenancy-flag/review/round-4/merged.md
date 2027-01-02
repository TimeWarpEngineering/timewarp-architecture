# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 6a86364bb2e6c837031cff4b79e9051dcf0023f1..528f20eed267b3772b1123c3e017de4cd6a99498
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 2 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/web-server-authentication.cs:106

Violation, fixed in round 2. The identity-session and antiforgery cookies took the tenant PathBase as their path. Both now set Cookie.Path to "/", with an integration test. The round 4 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/fast-endpoint-emitter.cs:62

Violation, fixed in round 2. Generated contract endpoints could not carry the tenant marker. [EndpointTenant] now emits TenantEndpointAttribute metadata, with generator and HTTP tests. The round 4 delta does not touch this code.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.sign-in-with-passkey.cs:81

Opportunity, fixed in round 3. Direct navigation after sign-in, account creation, login redirect, Microsoft 365 returns, the new-role page, the sign-out fallback and the page-load navigate tool keep the document base, and API calls stay at the origin. The round 4 delta does not touch this code.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/tenancy-tests.cs:132

Opportunity, fixed in round 2. Real DPoP proofs on the web and api hosts test bound, unbound and conflicting grants. The round 4 delta does not touch these tests.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: AGENTS.md:52

Opportunity (documentation drift), fixed in round 2. The AGENTS.md row points to tw-tenancy for the template flag and implementation status. Unchanged in round 4.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/configuration/brand-theme-script.cs:9

Opportunity, fixed in round 2. The Design text says plainly which pages write theme storage. Unchanged in round 4.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/729-001-add-fail-closed-tenant-context-and-the-tenancy-flag/work.md:75

Opportunity, fixed in round 3. Results records a nine-variant template smoke that passed after fix pass 3. Fix pass 4 changes template.json only by adding the SYNC_TENANCY replacement token, which appears only in the sync baseline. The recorded sync test generates apps from that changed definition with tenancy on and off, so this does not reopen.

### M8 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:162

Opportunity. A refused or merge-pending Microsoft 365 link and the locked-account redirect (account-lock-circuit-handler-server.cs:31) still end at the platform /Settings and /Login. Impact: the user sees the message or sign-in form on the platform shell, and no tenant data is shown. Fix: build the link result URL from the sanitized return path, and pass /Login through NavigationMatch.AppPath in the circuit handler. Wontfix on this task: neither path can occur until a tenant directory resolves slugs, which this task does not add, and the effect is cosmetic. Follow up with 729-002 or 729-004. Recorded in review/disposition.md. Unchanged in round 4.

### M9 — Severity: nit — Status: wontfix

- Axis: general
- Location: skills/tw-architecture-start/SKILL.md:77

Opportunity (documentation drift). The skill lists five flags and says every flag defaults to true, citing template.json. That file now has a sixth flag, tenancy, which defaults to false. Trigger (produced): an agent starts a new app with this skill. Impact: the person is never told that tenancy exists, although the skill says a missing feature must be ported by hand or the app generated again. The command in the skill still generates a correct single-tenant app. Fix: add a --tenancy row with its false default, correct the default sentence and the five-flag wording, and update evals/eval.yaml. Recurrence: a test that compares the skill's flag table with the template.json parameters. Wontfix on this task: a tenancy-on app cannot resolve an organization until 729-002, so offering the flag now would mislead. Follow up in 729-002. Recorded in review/disposition.md.

## Evidence

- app.png
- nav-menu.png

## Reviewer summary

Round 4 review of task 729-001 at 528f20eed. I reviewed fix pass 4 (commit 121694fb6), which answers the two failures in CI run 53289762496. No findings are open, so the review is done. CI has not yet run on this commit, so the green result still has to come from there.

- Conformance failure: the architecture test refused the new reference from the Aspire service defaults project to TimeWarp.Identity. The fix adds that one reference to the allowed list, with the same documented reason other projects use for platform libraries. The reference is needed by the tenant code and is left out of apps generated without tenancy.
- Upgrade failure: the portable upgrade tool rejected the new tenancy option. TimeWarp.Sync 1.0.2 now accepts it. Apps from releases without the option upgrade with tenancy off, and apps generated with tenancy on keep it. Unknown future options are still refused. The tool version and both launcher pins agree, and the upgrade test covers each case.
- M9 is a new nit, marked wontfix. The tw-architecture-start skill still lists five flags and says every flag defaults to true, so it never mentions tenancy. Its command still generates a correct single-tenant app. Nobody has filed this on another card; 729-002 is the natural place.

M1 through M7 stay fixed and M8 stays wontfix. The disposition is accepted-exceptions. I updated review/disposition.md and added a round 4 line to work.md.

I did not run the build, tests, audit or upgrade test; I relied on the recorded results and read the failed CI log. The full template smoke was not rerun after this small template change. The recorded upgrade test does generate apps from the changed template settings, and CI runs the smoke again. Both screenshots look right as product pages, but they show only the platform shell. The implementer's restatement matches the task.
