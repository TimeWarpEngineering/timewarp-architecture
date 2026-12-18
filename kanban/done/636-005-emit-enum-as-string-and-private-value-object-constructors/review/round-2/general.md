# Round 2 — general
**Date:** 2026-12-18
**Scope reviewed:** aab9483aa..73ecbf918 (fix commit 2eb68d274; delta since round 1)

## Summary

The fix pass adds `UnmarkedKey_Should_IncludeOnlyRequiredStoredAttributes` to
`domain-model-owned-activity-tests.cs`. It covers an unmarked value object with a required `Sequence`, an optional
`Note` (`0..1`) and a derived `Summary`. The test asserts no generator diagnostics, no
compile errors, the exact `HasKey(ProbeIdColumn, nameof(...Sequence));` line, a bare
`.Property(entry => entry.Note);` and `Ignore(entry => entry.Summary);`. Each assertion is a
full statement ending in `;`, so a regression that put `Note` or `Summary` into the key fails the test.
This closes M1.

The fix pass also rewrites the EF emitter's owned paragraph in its Design region, which closes M2.
The paragraph now names `HasConversion<string>()` for EnumAsString, `Ignore` for derived members on both
mappings, the default key of the required stored attributes, and explicit `Property` calls for
optional and non-key owned members. I checked each clause against
`entity-type-configuration-emitter.cs:131-156`, and each one matches the code. The domain emitter
Design region now says that optional strings run the blank and length checks only when non-null
(`domain-model-emitter.cs:181-185`) and that derived members get a `public partial` getter
(`domain-model-emitter.cs:217`), and both claims match. The «Column» sentence in
`domain-profile-model.cs` now follows the definition sentence.

The recorded `### Fix pass 2` results cover a build, the changed test file and an audit. That
covers this delta. No comment falls outside a Purpose, Design or Open Questions region, and no check was
weakened. I ran no gates.

## Issues

None.
