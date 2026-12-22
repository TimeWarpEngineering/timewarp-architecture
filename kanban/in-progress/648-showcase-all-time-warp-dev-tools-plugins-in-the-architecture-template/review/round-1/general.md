# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3dbe240fa8eb23f9814f7406cf301666fd2cdc6e..e3325e9415b632828cbd4d78a5eb46e6569a5a09
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs:212

Opportunity. The test's time budget no longer fits the work it does. Trigger (produced): DevToolsHost_Should_ListAndRenderPlugins now requests /repo-explorer and /diagrams. In DevTools 1.0.0-beta.8 both pages await LoadRepository in OnInitializedAsync with prerender on and no stream rendering, so each first GET blocks until the whole solution has loaded. One two-minute token covers the wait for the resource to reach Running plus all four pages, and HttpClient's default 100 s timeout applies to each request. Evidence (single targeted command, run to check this suspected bug: the built dev-tools-host.dll alone under taskset -c 0-3, then curl of each route): first /repo-explorer 37.97 s, first /diagrams 16.07 s, repeat /repo-explorer 0.02 s. That is 54 s with nothing else running. The implementer's screenshots show 46.4 s and 21.9 s load times. Hypothesis, not observed: ci (integration) runs on a hosted runner with the full AppHost and Postgres beside this host, where the same loads could pass the limit. The measurement that settles it is this test's duration in ci (integration). Impact: a timeout there fails CI for a reason unrelated to the plugins. Fix: give the page loop its own larger budget and set the HttpClient timeout to match, or point the host at a small fixture solution for this test. Update the Design note, which still says the two-minute wait is only for Aspire building the host. Recurrence: the Design note should state that page GETs wait for the solution load.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/648-showcase-all-time-warp-dev-tools-plugins-in-the-architecture-template/work.md:33

Opportunity. The recorded results do not cover the changed test. Trigger (produced): Results says CI runs ingress-smoke-tests.cs and that its inventory and four HTML markers were verified against the running host. It does not record a run of DevToolsHost_Should_ListAndRenderPlugins itself. Impact: the new JSON parsing, the plugin order assertion, the page loop and the time budget in M1 have no recorded pass. Fix: after fixing M1, run ./bin/dev test tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs, or the project with --filter-class IngressSmoke, and record the command, the outcome and this test's duration in Results. If Docker or a port prevents the run, say so there. Recurrence: ci (integration) runs this test on the PR.

### M3 — Severity: nit — Status: open

- Location: skills/tw-deploy/SKILL.md:280

Opportunity, documentation drift. Trigger (produced): the Never ships table describes this host as the TimeWarp DevTools host with the State inspector, and gives the reason as an unauthenticated UI showing every action and state snapshot. With this change the same host also shows the repository's source and structure, and both repository pages let a visitor browse server-side folders and open another repository. Impact: the skill ships in generated apps, and its stated reason for keeping this host out of publish understates what the host exposes. Fix: name Repo Explorer and Diagrams in that row and add source and server folder browsing to the reason. The enforcement column is still correct. Recurrence: none needed beyond the edit; the publish suites already keep the resource out.

## Reviewer notes

Reviewed the full product diff, the call sites it reaches, the kitchen record, the generated smoke output on disk, and the matching upstream source at tag v1.0.0-beta.8.

Registration: State, Repo Explorer and Diagrams are added in order and the shell appends About. The Muundo provider is needed because Diagrams draws nothing without a reader. Muundo.DevTools 1.0.0-beta.10 depends on DevTools.Diagrams 1.0.0-beta.8, so the pins agree.

Repository root: the path is five levels above the content root and is used only when the app's exact solution file is there, so nothing is inferred from enclosing directories. The template rewrites that filename, confirmed in the Contoso.Shop and SmokeDefault output. The null-coalescing assignment keeps an explicit RepoExplorer setting, and upstream reads Diagrams:RepositoryRoot before falling back to it.

Run mode and flags: the AppHost code is unchanged, so the resource stays in the run-mode block and State telemetry and CORS wiring are untouched. No template symbols changed, and Results records a web-off generation.

Docs: the README and index.md claims match upstream behavior, including the live diagram update on project reference edits. The tw-deploy skill row is now out of date (M3).

Tests: the catalog shape, plugin order and all four data-qa markers match upstream and the live host. The added page requests wait for full solution loads inside an unchanged two-minute budget (M1), and the changed test has no recorded run (M2).

Screenshots, judged as product pages: each title matches its content and the navigation highlights the right entry. Repo Explorer and Diagrams both show this worktree's solution, and About lists four entries at beta.8. The diagram opens at 8 percent zoom for 55 projects, and the State tree wraps one long key badly. Both are upstream viewer behavior and are not findings on this change.

Conclusion: the feature meets the task. The open items concern test reliability, the validation record and one stale skill row.
