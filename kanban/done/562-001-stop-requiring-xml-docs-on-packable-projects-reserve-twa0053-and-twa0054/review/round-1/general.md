# Round 1 — general
**Date:** 2026-12-03
**Scope reviewed:** branch vs `master` (commit 04a5d12fd), plus call sites that state the CS1591 policy

## Summary

The change does what the task asks. `Directory.Build.targets` adds `1591` to `NoWarn` with no
`IsPackable` condition, so a missing `///` no longer fails a packable project. The root props
still set `GenerateDocumentationFile` to true, so IDE0005 still runs on build. The convention
analyzer header names TWA0053 and TWA0054 as TimeWarp.SourceGenerators ids and TWA0055 as next
free. The implementer's restatement matches the task; no misread. The recorded gates
(`dev build` exit 0, the foundation-domain probe for CS1591 and IDE0005, `ganda repo audit`
exit 0) cover the change. Two comments still describe the old packable rule, and one of them
ships in every generated app.

No commands were run beyond reading the diff and searching the tree (`rg`).

## Issues

### Issue 1 — Severity: suggestion
- File: .editorconfig:300
- Description: The XML documentation block still says "Packable public surface carries real ///
  summaries (CS1591 warning when IsPackable=true)" and "Template/app/tests ... CS1591 stays
  NoWarn there". After this change CS1591 is silenced on every project, so both lines are false.
  `.editorconfig` ships in generated apps, and the policy is now that comments live only in
  Purpose, Design, or Open Questions regions. No sibling task (562-002 to 562-006) edits this
  block; 562-006 only sets the comment rules at the root and removes the per-area sections.
- Suggestion: Rewrite lines 300–302 to say CS1591 is silenced on every project (task 562-001,
  `PackableXmlDocs` in `Directory.Build.targets`) and drop the "packable public surface carries
  real /// summaries" claim. Keep the RCS1141/RCS1228/RCS1263 text.
- Status: open

### Issue 2 — Severity: nit
- File: Directory.Build.targets:6
- Description: The comment says the group "stays in Directory.Build.targets because root
  Directory.Build.props runs before child props and csproj files set IsPackable". The group no
  longer reads `IsPackable`, so that reason is gone. The label `PackableXmlDocs` also names a
  packable split that no longer exists, and the root props comments point readers to that label.
- Suggestion: Either move `1591` into the root `NoWarn` list in `Directory.Build.props` and
  delete the targets group (updating the two props comments), or keep it in targets and state the
  real reason (a targets file runs after every child props and csproj, so a child that resets
  `NoWarn` cannot drop 1591) and rename the label to match (for example `XmlDocsSilenced`),
  updating the references in `Directory.Build.props`.
- Status: open

## Out of scope (not findings)

- `source/container-apps/api/projects/api-server/api-server.csproj:11` adds `1591` to `NoWarn`
  itself. That was already redundant before this change (api-server is not packable). 562-002
  reworks that project's documentation wiring.
- `skills/tw-csharp/SKILL.md` "XML documentation" section still gives guidance for writing `///`.
  The absolute comment rule and the strip belong to the 562 children; no sibling names this
  section. The parent 562 may want to assign it.
