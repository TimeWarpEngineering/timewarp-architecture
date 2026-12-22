# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 660299265312fefa029238f46ee3e6cb547668c7..55622e6f5ced292911c5a76d8482549be98d5c22
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: readme.md:95

Opportunity (documentation drift). The user-facing descriptions of Diagrams still cover only the Muundo view. readme.md:95-96 says Diagrams 'draws the solution's project dependencies' and updates 'as you edit project references'. source/container-apps/web/projects/web-spa/wwwroot/index.md:22 says 'view project dependencies in Diagrams'. Trigger (produced): a developer follows the readme after this change, and Diagrams opens on the agent-human-links class model with 13 class models listed. Impact: the feature this task adds is undocumented, and the described first view is wrong. Fix: say in both files that Diagrams draws the app's Ramani class models as well as project dependencies. In the readme, add that editing a -model.cs file updates its drawing, and that Reload is needed after editing only the shared domain profile or the avatar limits (work.md records this limit). Recurrence: none worth automating; this is prose.

### M2 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/dev-tools-host/program.cs:16

Opportunity (Design region drift). The Design region of program.cs explains each registered plugin and reader, but for Diagrams it names only Muundo. It does not mention DomainClassModelReader, or why that reader is registered instead of the package's AddRamaniDiagrams. AddRamaniDiagrams would register the plain RamaniClassModelReader, which reports CM010 and CM015 on these models. Trigger (produced): a maintainer who swaps in the package's one-line registration brings the errors back. The Design entry for DevToolsHost_Should_ListAndRenderPlugins in tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs:39-43 likewise says only that each route renders its marker. It omits the new class-model, no-error-badge and first-selection SVG checks. Fix: add one sentence to each Design region. Recurrence: the smoke test already fails on the error badge, so the prose only needs to state the reason.

## Reviewer notes

Reviewed the full diff against the task, the implementer restatement, the 648 trial notes and the recorded results.

Adapter: I checked it against the decompiled TimeWarp.Ramani.DevTools beta.34 and TimeWarp.DevTools.Diagrams readers. RamaniSourceCompilation builds from one source file plus fixed usings, so adding the profile source fixes the actual cause. Replacing the namespace semicolon with an opening brace keeps the text length, and the profile is appended after the model, so spans, line links and diagnostics keep their original lines. The catalog passes its own original text to the entry, and the source pane screenshot shows the original file. The Identity namespace override matches what CompileDomainProfile does. If the profile cannot be read, the reader falls back to Ramani's normal diagnostics, so nothing is hidden.

Template: generated apps read their own renamed namespaces because the profile namespace comes from the file. The postgres-off exclusions keep agent-human-links, roles and profiles, which the smoke test names, and the web-off variant excludes the test file. The host gains only a package reference, so the architecture model, which allows it no project references beyond the analyzers, still holds.

Test: the smoke test runs the real catalog through Aspire. It asserts three models by name, no error badge on any listed model, and a class SVG for the first selection. The no-badge check also covers the Identity path. Test models are hidden by default, so that check does not cover them; the recorded Playwright pass does.

Screenshots: headings, paths, selection and drawings agree in all three. Credentials highlights line 10, the default view opens on a drawn model, and the generated app shows its own namespace and solution name.

Conclusion: no bugs. Two documentation gaps are open, M1 and M2.
