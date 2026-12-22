# Narrow XML validation exceptions while preserving the documentation policy

## Description

The root props suppress 17 XML quality and validation diagnostics in addition to the separate CS1591 policy. These include malformed comments, unresolved cref references and invalid parameter tags.

## Propagation

likely

## Checklist

- [ ] Identify which of the shipped 17 IDs can still fire on generated or maintained XML and why. Fix malformed metadata or narrow the matching exception to its necessary scope.
- [ ] Preserve the documented CS1591 decision in task 562-001, build-time IDE0005, and the no hand-authored XML-doc policy.
- [ ] Keep OpenAPI metadata attribute-driven under task 562-002. Add regression evidence with true unused imports and valid generated metadata.
- [ ] Verify dev build, template smoke, and the audit with a reduced or explicitly justified exception set.

## Session

- Created: 01a29d80-08d3-7292-b175-c43a4f8573ff (2026-12-22)

## Notes

Root Directory.Build.props and Directory.Build.targets are authoritative. This card does not revisit whether missing public XML comments are required.

On SDK 11.0.101, use an unused `System.IO` import, a `System.Text` import referenced only by `<see cref="StringBuilder"/>`, and an undocumented public method. With `GenerateDocumentationFile=true` and `NoWarn=1591`, expect IDE0005 only for `System.IO`. Remove the `System.Text` import and expect CS1574 when XML reference validation is enabled. This distinguishes malformed references from missing documentation. See [Roslyn #41640](https://github.com/dotnet/roslyn/issues/41640).
