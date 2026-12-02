# Stop requiring XML docs on packable projects; reserve TWA0053 and TWA0054

## Description

### Summary

Remove the build's demand for `///`, and reserve the two analyzer ids.

### Why

> Decision, Steven 2026-12-02: in C#, a comment is allowed only inside a file's Purpose,
> Design or Open Questions region. The rule is absolute. `///` XML doc comments are not an
> exception, in packed libraries or anywhere else. Text that a tool consumes (OpenAPI, CLI
> help, MCP tool lists) lives in an attribute, so there is one source of truth. Steven:
> "We don't want two sources of truth, we only want one." "yes make it absolute".
> The reader we optimize for is an agent that has the source. Purpose and Design say what a
> file is for and why it is the way it is. A comment beside a line is checked by nothing and
> can only match the code or be wrong.
 Packable projects fail the build on a missing `///` (CS1591), so every public
member gets one whether or not there is anything to say.

### What

- Silence CS1591 for every project. Today `Directory.Build.targets` (`PackableXmlDocs`) keeps
  it as a warning when `IsPackable` is true.
- Keep `GenerateDocumentationFile` on. IDE0005 (unused usings) runs on build only when it is
  on (Roslyn #41640); the comment in the root `Directory.Build.props` explains this. Update
  that comment's packable/non-packable text to match.
- In `source/analyzers/timewarp-architecture-convention-analyzers/AnalyzerReleases.Unshipped.md`,
  record in the header that TWA0053 and TWA0054 are reported by TimeWarp.SourceGenerators
  (comment rules, timewarp-source-generators task 048) and set the next free id to TWA0055.
- Do not remove any `///` here. The strip children do that.

## Goal (implementer restatement)

The build stops demanding `///` on public members. CS1591 is silenced for every project, including packable ones, so a missing XML doc comment is not a warning and not a build failure. `GenerateDocumentationFile` stays on, because that is what lets IDE0005 fail the build on an unused using. The convention-analyzer release header records that TimeWarp.SourceGenerators reports TWA0053 and TWA0054 (the comment rules from timewarp-source-generators task 048) and that the next free id here is TWA0055. Existing `///` comments stay in the tree; later tasks strip them.

Acceptance:

- A packable project builds with a public member that has no `///`, and CS1591 does not appear.
- The root still sets `GenerateDocumentationFile` to true, and an unused `using` still fails the build as IDE0005.
- `AnalyzerReleases.Unshipped.md` names TWA0053 and TWA0054 as SourceGenerators ids and names TWA0055 as the next free id.
- `./bin/dev build` finishes with 0 warnings and 0 errors.

## Checklist

- [x] CS1591 is silenced for packable projects
- [x] `GenerateDocumentationFile` stays on and IDE0005 still fails the build on an unused using
- [x] The id header reserves TWA0053 and TWA0054 and names TWA0055 as next free
- [x] `dev build` is 0 warnings, 0 errors

## Results

`PackableXmlDocs` in `Directory.Build.targets` adds `1591` to `NoWarn` for every project. Root `Directory.Build.props` still sets `GenerateDocumentationFile` to true. The convention-analyzer unshipped header records TWA0053 and TWA0054 as TimeWarp.SourceGenerators comment rules (timewarp-source-generators task 048) and names TWA0055 as the next free id. No `///` comments were removed.

Probe on packable `source/foundation/foundation-domain` (`IsPackable=true`, `GenerateDocumentationFile=true`, `NoWarn` contains `1591`): a public type with no `///` built with 0 warnings and 0 errors. The same file with an unused `using System.Diagnostics.CodeAnalysis` failed the build, and the errors included IDE0005. The probe file was deleted.

### How to validate

Smoke: In `source/foundation/foundation-domain`, add a public type with no `///` and build that project. Then add an unused `using` and build again. Read the header of `source/analyzers/timewarp-architecture-convention-analyzers/AnalyzerReleases.Unshipped.md`.

Expect: The type with no `///` builds and CS1591 does not appear. The unused `using` fails the build with IDE0005. The header names TWA0053 and TWA0054 as TimeWarp.SourceGenerators comment rules and names TWA0055 as the next free id. `./bin/dev build` exits 0.

Gates:

- `./bin/dev build`: passed, exit 0 (105s). `TreatWarningsAsErrors` is on, so a warning fails this build.
- No test file added or edited. No test names `PackableXmlDocs` or CS1591. Probe: `dotnet build source/foundation/foundation-domain/foundation-domain.csproj` with a public type and no `///`: 0 warnings, 0 errors. Same file plus an unused using: failed, error IDE0005.
- `ganda repo audit`: passed, exit 0 (43 passed, 0 failed, 1 warning). The warning is the pre-existing `vscode-window-icon` check (gitignored `.vscode/settings.json` is missing).

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-02)
- Implementation: 2026-12-03
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session d79d646e-445e-4e9f-b26b-a52f3c632d6c, max-turns 500, Done — 2026-12-02T17:13:34Z
