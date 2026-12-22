## Goal (implementer restatement)

- The root props suppress 17 XML quality and validation diagnostics in addition to the separate CS1591 policy.
- These include malformed comments, unresolved cref references and invalid parameter tags.
- Identify which of the shipped 17 IDs can still fire on generated or maintained XML and why.
- Fix malformed metadata or narrow the matching exception to its necessary scope.
- Preserve the documented CS1591 decision in task 562-001, build-time IDE0005, and the no hand-authored XML-doc policy.
- Keep OpenAPI metadata attribute-driven under task 562-002.
- Add regression evidence with true unused imports and valid generated metadata.
- Verify dev build, template smoke, and the audit with a reduced or explicitly justified exception set.
- Root Directory.Build.props and Directory.Build.targets are authoritative.
- This card does not revisit whether missing public XML comments are required.
- On SDK 11.0.101, use an unused `System.IO` import, a `System.Text` import referenced only by `<see cref="StringBuilder"/>`, and an undocumented public method.
- With `GenerateDocumentationFile=true` and `NoWarn=1591`, expect IDE0005 only for `System.IO`.
- Remove the `System.Text` import and expect CS1574 when XML reference validation is enabled.
- This distinguishes malformed references from missing documentation.

## Session

- Filed by Codex on 2026-12-22.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29ea4-12f7-7163-ada7-f48690a32a2e, max-turns 500, Done — 2026-12-22T17:24:03Z
- Review oracle: round 1, reviewer (claude, model claude-opus-5-6), roster general, Done, 2026-12-23
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1c56baca-a346-4d28-b910-4074a0060e7d, max-turns 120, artifacts verdict.json — 2026-12-22T17:26:11Z

## Review

- Round 1: Done

## Notes

The work is specified in task.md and comes from dogfooding the published Architecture template with the Ganda factory baseline.

The seventeen silenced ids were 1570, 1571, 1572, 1573, 1574, 1580, 1581, 1584, 1587, 1589, 1590, 1592, 1710, 1711, 1712, 1734, and 0419. A clean `./bin/dev build` with all of them reported is the proof that current generated and maintained XML does not fire them.

These can still fire, because the constructs exist, and they stay unsuppressed: CS1570, CS1571, CS1572, CS1573, CS1574, CS1584, CS1587, CS1734, and CS0419. The action roster was the live CS1573 hit: `ActionRosterEntry` documented only some primary-constructor parameters. It now documents Name, StateType, ActionType, RequiredParameterCount, OptOutReason, and Execute.

These cannot fire on current generated or maintained XML, so they were dropped with the rest rather than left as a dead blanket: CS1580 and CS1581 (no `cref` signatures), CS1589, CS1590, and CS1592 (no `include`), and CS1710, CS1711, and CS1712 (no `typeparam`). A later failure should fix that metadata or narrow that one id.

CS1591 stays the only XML silence (`XmlDocsSilenced` in Directory.Build.targets). IDE0005 stays a build failure. Documentation files stay out of the OpenAPI copy set (`AllowedReferenceRelatedFileExtensions` has no `.xml`, `PublishDocumentationFiles` is false, and `XmlDocsNotCopied` sets `CopyDocumentationFileToOutputDirectory` false). The dev CLI's own IDE0005 silence is unchanged.

## Results

XML validation stays on. The root props drop the seventeen XML quality and validation diagnostics and keep CS1591 as the only XML silence, so a malformed comment, an unresolved cref, or a param tag that does not match the signature fails the build. The action roster now documents every primary-constructor parameter, which was the one generated comment that reported CS1573. IDE0005 still fails the build, documentation files stay out of the OpenAPI copy set, and a regression probe locks unused imports, cref-only imports, valid generated metadata, and a partial param list.

### Review disposition

- Round 1, effort 2, roster `general`: 0 bugs, 0 suggestions, 0 nits. Disposition: `clean`. No wontfix, no escalation.
- Reviewed commit: `349bf54e7161a749fee4d699ab55b3a5d8e81900`. The restatement matches the task, so no misread is recorded.
- Files: `review/review-framework.md`, `review/round-1/merged.md`.

### How to validate

Smoke:

- `./bin/dev build` — PASS, 0 Error(s), 0 Warning(s), 62.7s. Log: `artifacts/dev-logs/build.log`.
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/xml-documentation-validation-tests.cs tests/analyzers/timewarp-architecture-sourcegenerator-tests/action-roster-source-generator-tests.cs` — PASS, 2 passed, 0 failed, 37.4s. Log: `artifacts/dev-logs/test.log`.
- `tests/analyzers/timewarp-architecture-analyzers-tests/xml-documentation-validation-tests.cs` — passed in 10.0s. Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `tests/analyzers/timewarp-architecture-sourcegenerator-tests/action-roster-source-generator-tests.cs` — passed in 10.1s. Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev template-smoke` — SUCCEEDED. Default variant SmokeDefault built with 0 warnings, the generated `dev build` passed, and the generated Jaribu aggregators were web 695/695, api 14/14, and timewarp-testing 18/18.
- `ganda repo audit --fix` — pass, 46 passed, 0 failed, 0 warnings. It changed no files.

Expect:

- With documentation diagnosis on and CS1591 suppressed, an unused `System.IO` import reports IDE0005, a `System.Text` import used only by `<see cref="StringBuilder"/>` does not, and an undocumented public method does not report CS1591. The same source with CS1591 reported does report CS1591 on `Undocumented`.
- Removing the `System.Text` import reports CS1574 for `StringBuilder` and still IDE0005 for `System.IO`.
- Valid generated-shaped metadata (assembly marker, `<see cref="All"/>`, a fully documented record, and a `paramref` on the method that owns the parameter) reports none of the seventeen XML validation ids.
- A record that documents only `Name` and leaves `StateType` undocumented reports CS1573.
- `Directory.Build.props` contains none of the seventeen numeric tokens. `Directory.Build.targets` `XmlDocsSilenced` still appends only 1591, and `XmlDocsNotCopied` keeps documentation files out of the output copy. `AllowedReferenceRelatedFileExtensions` does not include `.xml`.

