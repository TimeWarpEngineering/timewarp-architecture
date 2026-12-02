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

## Checklist

- [ ] CS1591 is silenced for packable projects
- [ ] `GenerateDocumentationFile` stays on and IDE0005 still fails the build on an unused using
- [ ] The id header reserves TWA0053 and TWA0054 and names TWA0055 as next free
- [ ] `dev build` is 0 warnings, 0 errors

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-02)
