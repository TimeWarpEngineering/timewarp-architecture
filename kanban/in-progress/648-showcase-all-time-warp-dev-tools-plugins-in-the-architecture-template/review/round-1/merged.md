# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3dbe240fa8eb23f9814f7406cf301666fd2cdc6e..e3325e9415b632828cbd4d78a5eb46e6569a5a09
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs:212

Opportunity. The test's time budget no longer fits the work it does. Trigger (produced): DevToolsHost_Should_ListAndRenderPlugins now requests /repo-explorer and /diagrams. In DevTools 1.0.0-beta.8 both pages await LoadRepository in OnInitializedAsync with prerender on and no stream rendering, so each first GET blocks until the whole solution has loaded. One two-minute token covers the wait for the resource to reach Running plus all four pages, and HttpClient's default 100 s timeout applies to each request. Evidence (single targeted command, run to check this suspected bug: the built dev-tools-host.dll alone under taskset -c 0-3, then curl of each route): first /repo-explorer 37.97 s, first /diagrams 16.07 s, repeat /repo-explorer 0.02 s. That is 54 s with nothing else running. The implementer's screenshots show 46.4 s and 21.9 s load times. Hypothesis, not observed: ci (integration) runs on a hosted runner with the full AppHost and Postgres beside this host, where the same loads could pass the limit. The measurement that settles it is this test's duration in ci (integration). Impact: a timeout there fails CI for a reason unrelated to the plugins. Fix: give the page loop its own larger budget and set the HttpClient timeout to match, or point the host at a small fixture solution for this test. Update the Design note, which still says the two-minute wait is only for Aspire building the host. Recurrence: the Design note should state that page GETs wait for the solution load.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/648-showcase-all-time-warp-dev-tools-plugins-in-the-architecture-template/work.md:33

Opportunity. The recorded results do not cover the changed test. Trigger (produced): Results says CI runs ingress-smoke-tests.cs and that its inventory and four HTML markers were verified against the running host. It does not record a run of DevToolsHost_Should_ListAndRenderPlugins itself. Impact: the new JSON parsing, the plugin order assertion, the page loop and the time budget in M1 have no recorded pass. Fix: after fixing M1, run ./bin/dev test tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs, or the project with --filter-class IngressSmoke, and record the command, the outcome and this test's duration in Results. If Docker or a port prevents the run, say so there. Recurrence: ci (integration) runs this test on the PR.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: skills/tw-deploy/SKILL.md:280

Opportunity, documentation drift. Trigger (produced): the Never ships table describes this host as the TimeWarp DevTools host with the State inspector, and gives the reason as an unauthenticated UI showing every action and state snapshot. With this change the same host also shows the repository's source and structure, and both repository pages let a visitor browse server-side folders and open another repository. Impact: the skill ships in generated apps, and its stated reason for keeping this host out of publish understates what the host exposes. Fix: name Repo Explorer and Diagrams in that row and add source and server folder browsing to the reason. The enforcement column is still correct. Recurrence: none needed beyond the edit; the publish suites already keep the resource out.

## Evidence

- state.png
- repo-explorer.png
- diagrams.png
- about.png
- readme.md

## Reviewer summary

Reviewed task 648 at e3325e941 against the task and the implementer restatement, which match, so there is no misread to record. The product change is sound: State, Repo Explorer, Diagrams and About are registered, the package pins are compatible, the repository root is the app's own solution at a fixed location and not a search of enclosing directories, both overrides work as upstream beta.8 defines them, and the host stays run-mode only. The smoke output on disk shows the solution filename rewritten for Contoso.Shop and SmokeDefault.

Three findings are open. M1: the extended Aspire smoke test now waits for two full solution loads inside a two-minute budget that also covers the host's startup, so it may time out on the hosted CI runner. M2: the recorded results never say that changed test was run, only that its checks were made against a running host. M3: the shipped tw-deploy skill still describes the DevTools host as exposing only state and actions, though it now also exposes source and folder browsing.

I did not run the build, test suite, audit or hooks. I ran one targeted check for M1: the already built DevTools host alone, limited to 4 cores, with each page requested in turn. The first /repo-explorer request took 38.0 s and the first /diagrams request 16.1 s; a repeat /repo-explorer request took 0.02 s. I did not reproduce a timeout, so the CI failure is a risk and not an observed failure. The host was stopped afterwards. I added a short Review note to Results in work.md; the disposition is pending the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
