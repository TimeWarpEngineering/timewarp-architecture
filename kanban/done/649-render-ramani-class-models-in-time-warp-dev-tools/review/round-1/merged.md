# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 660299265312fefa029238f46ee3e6cb547668c7..55622e6f5ced292911c5a76d8482549be98d5c22
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: readme.md:95

Opportunity (documentation drift). The user-facing descriptions of Diagrams still cover only the Muundo view. readme.md:95-96 says Diagrams 'draws the solution's project dependencies' and updates 'as you edit project references'. source/container-apps/web/projects/web-spa/wwwroot/index.md:22 says 'view project dependencies in Diagrams'. Trigger (produced): a developer follows the readme after this change, and Diagrams opens on the agent-human-links class model with 13 class models listed. Impact: the feature this task adds is undocumented, and the described first view is wrong. Fix: say in both files that Diagrams draws the app's Ramani class models as well as project dependencies. In the readme, add that editing a -model.cs file updates its drawing, and that Reload is needed after editing only the shared domain profile or the avatar limits (work.md records this limit). Recurrence: none worth automating; this is prose.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/dev-tools-host/program.cs:16

Opportunity (Design region drift). The Design region of program.cs explains each registered plugin and reader, but for Diagrams it names only Muundo. It does not mention DomainClassModelReader, or why that reader is registered instead of the package's AddRamaniDiagrams. AddRamaniDiagrams would register the plain RamaniClassModelReader, which reports CM010 and CM015 on these models. Trigger (produced): a maintainer who swaps in the package's one-line registration brings the errors back. The Design entry for DevToolsHost_Should_ListAndRenderPlugins in tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs:39-43 likewise says only that each route renders its marker. It omits the new class-model, no-error-badge and first-selection SVG checks. Fix: add one sentence to each Design region. Recurrence: the smoke test already fails on the error badge, so the prose only needs to state the reason.

## Evidence

- diagrams.png
- credentials.png
- generated-profiles.png

## Reviewer summary

Round 1 review of task 649 at 55622e6f5. The code does what the task asks. DomainClassModelReader wraps Ramani's published class reader and adds the domain profile source in memory, plus the avatar limits for Profiles. Agent Human Links, Roles, Profiles, Ledger and the identity models then draw from their C# definitions. No diagnostics are suppressed and no model changed.

I found no correctness bugs. Two documentation gaps are open. The readme and the home page's markdown twin still describe Diagrams as project dependencies only (M1). The Design regions in program.cs and the smoke test do not mention the new reader or the new checks (M2).

I read the diff, the call sites, template.json and the decompiled Ramani and DevTools readers, and I opened all three screenshots. I ran no build, test or audit. work.md records passes for check-version, build, the 13 ingress smoke tests, template-smoke and the audit, and that record covers the change. The template flag matrix was not run. I read the postgres-off exclusions instead, and they keep the three models the smoke test names. The implementer's restatement matches the task, so there is no misread to record.

## Reviewer detail

fix pass needed for open findings M1, M2
