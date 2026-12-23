# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a61a557cccbfaf506a7a2086cfa0f3b473a94e17..ecdb1900a0719f7eadbc52ecfd5b95f10353246c
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: Directory.Packages.props:35

Violation, resolved. The recorded validation did not cover the TimeWarp.Nuru and TimeWarp.Nuru.DevCli beta.30 pins, and Results did not mention them. Results now names the bump and its source (the package-pin-currency check in ganda repo audit --fix) and records a new template-smoke. The smoke output supports it: the app was generated at 14:10, after the last pin edit at 14:01, its package pins match the committed file apart from the smoke platform version, and the generated dev CLI's project.assets.json resolves both Nuru packages at 4.0.0-beta.30.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: Directory.Packages.props:231

Opportunity, resolved. The Scalar comment described 3.5.2 while the pin was 3.6.0. The version history is gone and the comment now says only that Scalar.AspNetCore requires .NET 10 or later, which matches the 3.6.0 package's net10.0 and net11.0 targets.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/projects/web-server/web-server.csproj:58

Opportunity. Two comments repeat an old Roslyn version. Trigger (produced): this branch moves both Workspaces pins to 5.13.0, but the comments at web-server.csproj:58 and web-infrastructure.csproj:34 still say 'Roslyn 5.12.0 lift for EF Design'. Impact: the comments, which ship in generated apps, name the wrong version; no behavior changes. Fix: drop the version number from both comments the next time either file is edited. Recurrence: keeping version numbers out of comments removes the duplicated fact. Wontfix rationale: the task limits edits to Directory.Packages.props, and both comments already point there for the current pin.

## Reviewer summary

Round 2 reviewed the fix pass (c28d1d45a, at head ecdb1900a). M1 and M2 are fixed, no finding is open, and the disposition is accepted-exceptions because of one new nit, M3, marked wontfix.

M1: Results now names the Nuru and Nuru.DevCli move to beta.30 and gives its source as the audit's package-pin-currency check. The smoke was rerun after the last pin edit: Directory.Packages.props was last written at 14:01 and the smoke app was generated at 14:10. Every package pin in the smoked app matches the committed file, apart from the smoke's own platform version. The generated dev CLI's restore resolved both Nuru packages at beta.30.

M2: the Scalar comment is now one line stating the .NET 10 minimum, which matches the 3.6.0 package's net10.0 and net11.0 targets.

M3: comments in web-server.csproj and web-infrastructure.csproj still say "Roslyn 5.12.0 lift", although the Workspaces pins are now 5.13.0. The task limits edits to Directory.Packages.props and nothing depends on the text, so it does not hold the walk.

I ran no build, test, smoke or audit; I read the diff, the recorded Results and the existing smoke output. The implementer did not record a full test run, so runtime coverage of the State, Markdig, Scalar and OpenTelemetry bumps rests on CI. The feed's latest is beta.44, so releasing beta.46 skips beta.45, as the task asks. The branch is 4 commits behind master, and those commits touch only the kanban folder. The goal restatement matches the task. I added the review disposition to work.md and wrote review/disposition.md, both left unstaged.
