# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a61a557cccbfaf506a7a2086cfa0f3b473a94e17..ecdb1900a0719f7eadbc52ecfd5b95f10353246c
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: Directory.Packages.props:35

Violation, resolved. The recorded validation did not cover the TimeWarp.Nuru and TimeWarp.Nuru.DevCli beta.30 pins, and Results did not mention them. Results now names the bump and its source (the package-pin-currency check in ganda repo audit --fix) and records a new template-smoke. The smoke output supports it: the app was generated at 14:10, after the last pin edit at 14:01, its package pins match the committed file apart from the smoke platform version, and the generated dev CLI's project.assets.json resolves both Nuru packages at 4.0.0-beta.30.

### M2 — Severity: nit — Status: fixed

- Location: Directory.Packages.props:231

Opportunity, resolved. The Scalar comment described 3.5.2 while the pin was 3.6.0. The version history is gone and the comment now says only that Scalar.AspNetCore requires .NET 10 or later, which matches the 3.6.0 package's net10.0 and net11.0 targets.

### M3 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/projects/web-server/web-server.csproj:58

Opportunity. Two comments repeat an old Roslyn version. Trigger (produced): this branch moves both Workspaces pins to 5.13.0, but the comments at web-server.csproj:58 and web-infrastructure.csproj:34 still say 'Roslyn 5.12.0 lift for EF Design'. Impact: the comments, which ship in generated apps, name the wrong version; no behavior changes. Fix: drop the version number from both comments the next time either file is edited. Recurrence: keeping version numbers out of comments removes the duplicated fact. Wontfix rationale: the task limits edits to Directory.Packages.props, and both comments already point there for the current pin.

## Reviewer notes

I reviewed the delta since round 1: the Scalar comment in Directory.Packages.props and the updated Results in work.md. I also reread the full product diff against the task.

Both earlier findings are resolved. I compared the smoked app's package pins with the committed file, and the only differences are the smoke's own platform version. The generated dev CLI's restore resolved TimeWarp.Nuru and TimeWarp.Nuru.DevCli at beta.30, so the new smoke record covers the pins that ship. The shortened Scalar comment matches the package's target frameworks.

The fix commit changes no pin and adds no defect. A search for leftover version numbers found two csproj comments that still say Roslyn 5.12.0 (M3). I recorded it as wontfix because the task limits edits to Directory.Packages.props. The restatement matches the task, so there is no misread to record. I ran no gates and no targeted build or test command.
